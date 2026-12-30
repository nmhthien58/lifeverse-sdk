using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace LifeVerseHub
{
    internal readonly struct Verdict
    {
        internal readonly RejectReason? Reason;
        /// <summary>Chi tiết cho lập trình viên.</summary>
        internal readonly string Message;

        internal Verdict(RejectReason reason, string message)
        {
            Reason = reason;
            Message = message;
        }

        internal bool Accepted => Reason == null;
    }

    /// <summary>
    /// Kiểm tra và tính một sự kiện theo contract, cùng thứ tự với hàm submit() trong contracts/tools/check_contracts.py.
    /// SDK dùng để tính trước trên máy, server giả dùng để tính thật.
    /// </summary>
    internal static class ContractEngine
    {
        /// <summary>Hợp lệ thì cập nhật <paramref name="state"/>. Không hợp lệ thì state giữ nguyên.</summary>
        internal static Verdict Submit(GameContract contract, PlayerState state, string type, JObject payload, long at)
        {
            if (at < state.Last - GameTime.Tolerance) return new Verdict(RejectReason.OutOfOrder, "sớm hơn quá 5 phút so với sự kiện mới nhất");
            if (type == null || !contract.Events.TryGetValue(type, out EventSpec spec))
                return new Verdict(RejectReason.UnknownEventType, $"contract không có sự kiện \"{type}\"");
            string wrong = CheckPayload(contract, spec, payload);
            if (wrong != null) return new Verdict(RejectReason.InvalidPayload, wrong);

            if (!state.Times.TryGetValue(type, out List<long> times)) times = new List<long>();
            foreach (RateLimit limit in spec.RateLimits)
                if (times.Count(t => at - t < limit.Window) >= limit.Max)
                    return new Verdict(RejectReason.RateLimit, $"quá {limit.Max} lần trong {limit.Window / GameTime.Second} giây");
            if (spec.RejectIfOwned != null)
            {
                var element = (string)payload[contract.Collections[spec.RejectIfOwned].Field];
                if (state.Collections[spec.RejectIfOwned].Contains(element)) return new Verdict(RejectReason.AlreadyOwned, $"{spec.RejectIfOwned} đã có {element}");
            }

            // Tính trên bản sao: chỉ ghi khi mọi bước đều hợp lệ.
            var balances = new Dictionary<string, long>(state.Balances);
            foreach (string name in spec.ResetBalances) balances[name] = contract.Balances[name].Start;
            foreach (BalanceChange change in spec.BalanceChanges)
            {
                if (!Matches(change.When, payload)) continue;
                BalanceSpec limits = contract.Balances[change.Balance];
                long current = balances[change.Balance], amount = AmountOf(contract, change, payload);
                if (change.Add)
                {
                    if (amount > limits.Max - current) return new Verdict(RejectReason.BalanceLimit, $"{change.Balance}: có {current}, thêm {amount} thì vượt {limits.Max}");
                    balances[change.Balance] = current + amount;
                }
                else if (current - amount >= limits.Min) balances[change.Balance] = current - amount;
                else if (change.TakeAvailable) balances[change.Balance] = limits.Min;
                else return new Verdict(RejectReason.InsufficientBalance, $"{change.Balance}: có {current}, cần {amount}");
            }

            state.Last = Math.Max(state.Last ?? at, at);
            state.Balances = balances;
            state.Times[type] = times;
            long longest = spec.RateLimits.Length == 0 ? 0 : spec.RateLimits.Max(r => r.Window);
            times.RemoveAll(t => at - t >= longest + GameTime.Tolerance);
            times.Add(at);
            foreach (string name in spec.ResetCollections) state.Collections[name].Clear();
            foreach (KeyValuePair<string, StatisticSpec> s in contract.Statistics)
            {
                if (s.Value.Event != type || !Matches(s.Value.When, payload)) continue;
                double old = state.Statistics[s.Key];
                state.Statistics[s.Key] = s.Value.Aggregation switch
                {
                    "counter" => old + 1,
                    "sum" => old + (double)payload[s.Value.Field],
                    _ => Math.Max(old, (double)payload[s.Value.Field])
                };
            }
            foreach (KeyValuePair<string, CollectionSpec> c in contract.Collections)
            {
                if (c.Value.Event != type || !Matches(c.Value.When, payload)) continue;
                var element = (string)payload[c.Value.Field];
                if (!state.Collections[c.Key].Contains(element)) state.Collections[c.Key].Add(element);
            }
            if (type == PlatformEvents.AvatarUpdated) state.Avatar = (JObject)payload.DeepClone();
            return default;
        }

        /// <summary>Trả về chỗ sai; null khi đúng.</summary>
        private static string CheckPayload(GameContract contract, EventSpec spec, JObject payload)
        {
            foreach (JProperty p in payload.Properties())
                if (!spec.Payload.ContainsKey(p.Name)) return $"thừa trường {p.Name}";
            foreach (KeyValuePair<string, FieldSpec> f in spec.Payload)
            {
                JToken value = payload[f.Key];
                if (value == null) return $"thiếu trường {f.Key}";
                bool ok = f.Value.Type switch
                {
                    "string" => value.Type == JTokenType.String && f.Value.Allowed.Contains((string)value),
                    "boolean" => value.Type == JTokenType.Boolean,
                    _ => IsNumberIn(value, f.Value)
                };
                if (!ok) return $"{f.Key} không được là {Json.Write(value)}";
            }
            // Kiểm tra sau cùng, vì cần mã phần tử đã hợp lệ.
            foreach (KeyValuePair<string, FieldSpec> f in spec.Payload)
            {
                if (f.Value.MaximumFrom == null) continue;
                double max = Lookup(contract, f.Value.MaximumFrom, payload);
                if ((double)payload[f.Key] > max) return $"{f.Key} vượt mức tối đa {max}";
            }
            return null;
        }

        private static bool IsNumberIn(JToken value, FieldSpec spec)
        {
            if (value.Type != JTokenType.Integer && value.Type != JTokenType.Float) return false;
            var number = (double)value;
            return number >= spec.Min && number <= spec.Max && (spec.Type != "integer" || number == Math.Floor(number));
        }

        private static bool Matches(Condition condition, JObject payload)
        {
            if (condition == null) return true;
            JToken value = payload[condition.Field];
            if (condition.EqualTo == null) return (double)value >= condition.AtLeast;
            bool number = value.Type == JTokenType.Integer || value.Type == JTokenType.Float;
            return number ? (double)value == (double)condition.EqualTo : JToken.DeepEquals(value, condition.EqualTo);
        }

        private static double Lookup(GameContract contract, CatalogValue from, JObject payload) =>
            contract.Catalogs[from.Catalog][(string)payload[from.Key]][from.Property];

        private static long AmountOf(GameContract contract, BalanceChange change, JObject payload)
        {
            double amount = change.Value ?? (change.Field != null ? (double)payload[change.Field] : Lookup(contract, change.From, payload));
            if (change.Times != null) amount *= (double)payload[change.Times];
            return (long)Math.Floor(amount * change.Factor + 0.5);
        }
    }

    internal static class PlatformEvents
    {
        internal const string SessionStarted = "session.started";
        internal const string AvatarUpdated = "avatar.updated";
    }
}
