using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace LifeVerseHub
{
    /// <summary>
    /// Server giả chạy ngay trong game, nhận và trả JSON đúng như openapi.yaml. Có một người chơi giả, dữ liệu lưu trên máy.
    /// Key thử: "wrong" là key sai, "used" là key người khác đang dùng, key khác đều hợp lệ.
    /// </summary>
    internal sealed class MockBackend : IBackend
    {
        private const string PlayerAccount = "mock-player";
        private const long KeepFor = 7 * GameTime.Day;

        private static readonly HashSet<string> EnvelopeFields =
            new HashSet<string> { "eventId", "type", "gameId", "schemaVersion", "sessionId", "sequence", "occurredAt", "client", "payload" };

        private readonly GameContract contract;
        private readonly Func<long> clock;
        private readonly string path;
        private readonly PlayerState state;
        private readonly Dictionary<string, long> seen = new Dictionary<string, long>();   // eventId đã nhận và lúc xảy ra
        private readonly long createdAt;
        private OwnershipState ownership;
        /// <summary>Trạng thái trong cấu hình, trước khi người chơi nhập key.</summary>
        internal readonly OwnershipState StartOwnership;
        private bool signedIn, discarded;

        internal MockBackend(GameContract contract, OwnershipState ownership, string directory, Func<long> clock)
        {
            this.contract = contract;
            this.ownership = StartOwnership = ownership;
            this.clock = clock;
            Directory.CreateDirectory(directory);
            path = Path.Combine(directory, "server.json");
            JObject saved = Json.ReadFile(path);
            state = saved == null ? new PlayerState(contract) : PlayerState.FromJson(contract, (JObject)saved["state"]);
            createdAt = (long?)saved?["createdAt"] ?? clock();
            signedIn = (bool?)saved?["signedIn"] ?? false;
            if (saved?["seen"] is JObject ids)
                foreach (JProperty id in ids.Properties()) seen[id.Name] = (long)id.Value;
        }

        public string Account => signedIn ? PlayerAccount : null;

        public async Task SignInAsync(CancellationToken cancel)
        {
            // Thay cho lúc người chơi đăng nhập trong trình duyệt.
            TimeSpan wait = TimeSpan.FromTicks(LifeVerseMock.Latency.Ticks * 5);
            if (wait > TimeSpan.Zero) await Task.Delay(wait, cancel);
            cancel.ThrowIfCancellationRequested();
            CheckReachable();
            signedIn = true;
            Save();
        }

        public Task SignOutAsync()
        {
            signedIn = false;
            Save();
            return Task.CompletedTask;
        }

        public async Task<JObject> CallAsync(string method, string path, JObject body)
        {
            if (LifeVerseMock.Latency > TimeSpan.Zero) await Task.Delay(LifeVerseMock.Latency);
            CheckReachable();
            if (!signedIn) throw new LifeVerseException(LifeVerseError.Unauthenticated, "Phiên đã hết");
            // Đi qua chữ như gọi mạng thật, để hai bên không dùng chung đối tượng.
            JObject request = body == null ? null : Json.Parse(Json.Write(body));
            JObject response = $"{method} {path}" switch
            {
                "POST /v1/events" => SubmitEvents(request),
                "GET /v1/me/profile" => GetProfile(),
                "POST /v1/me/ownership/download-key" => VerifyDownloadKey((string)request["downloadKey"]),
                "POST /v1/me/ownership/recheck" => Recheck(),
                _ => throw new LifeVerseException(LifeVerseError.NotFound, $"Server giả chưa có {method} {path}")
            };
            return Json.Parse(Json.Write(response));
        }

        /// <summary>Bỏ server giả này. Lời gọi còn đang chờ sẽ thất bại, không ghi đè dữ liệu mới.</summary>
        internal void Discard() => discarded = true;

        private void CheckReachable()
        {
            if (LifeVerseMock.Offline || discarded) throw new LifeVerseException(LifeVerseError.Offline, "Server giả đang ở chế độ mất mạng");
            if (LifeVerseMock.Suspended) throw new LifeVerseException(LifeVerseError.AccountSuspended, "Tài khoản bị khóa");
        }

        private JObject SubmitEvents(JObject request)
        {
            var events = request["events"] as JArray;
            if (events == null || events.Count < 1 || events.Count > 100) throw new LifeVerseException(LifeVerseError.ValidationError, "Mỗi lô có 1 đến 100 sự kiện");
            var results = new JArray();
            foreach (JToken token in events)
            {
                var e = token as JObject;
                var id = (string)e?["eventId"];
                var result = new JObject { ["eventId"] = id };
                results.Add(result);
                if (id != null && seen.ContainsKey(id))
                {
                    result["status"] = "duplicate";
                    continue;
                }
                Verdict verdict = Submit(e);
                result["status"] = verdict.Accepted ? "accepted" : "rejected";
                if (verdict.Accepted) continue;
                result["reason"] = Json.ToCode(verdict.Reason);
                result["message"] = verdict.Message;
            }
            Save();
            return new JObject { ["results"] = results, ["balances"] = PlayerState.Numbers(state.Balances) };
        }

        /// <summary>Thứ tự kiểm tra theo mục 2.4 của tài liệu contract.</summary>
        private Verdict Submit(JObject e)
        {
            if (LifeVerseMock.RejectNext is RejectReason forced)
            {
                LifeVerseMock.RejectNext = null;
                return new Verdict(forced, "LifeVerseMock.RejectNext");
            }
            if (e == null || !IsEnvelope(e, out long at)) return new Verdict(RejectReason.InvalidEnvelope, "thiếu hoặc sai trường chung");
            if ((string)e["gameId"] != contract.GameId) return new Verdict(RejectReason.GameMismatch, $"game đang chơi là {contract.GameId}");
            long now = clock();
            if (at > now + GameTime.Tolerance) return new Verdict(RejectReason.FutureTime, "ở tương lai quá 5 phút");
            if (at < now - KeepFor || at < createdAt - GameTime.Tolerance) return new Verdict(RejectReason.Expired, "quá 7 ngày hoặc trước lúc tạo tài khoản");
            if (at < state.Last - GameTime.Tolerance) return new Verdict(RejectReason.OutOfOrder, "sớm hơn quá 5 phút so với sự kiện mới nhất");
            if ((int)e["schemaVersion"] != contract.Version) return new Verdict(RejectReason.UnknownSchemaVersion, $"server giả chỉ có phiên bản {contract.Version}");
            Verdict verdict = ContractEngine.Submit(contract, state, (string)e["type"], (JObject)e["payload"], at);
            if (verdict.Accepted) seen[(string)e["eventId"]] = at;
            return verdict;
        }

        private static bool IsEnvelope(JObject e, out long at)
        {
            at = 0;
            return EnvelopeFields.SetEquals(e.Properties().Select(p => p.Name))
                && Guid.TryParse((string)e["eventId"], out _) && Guid.TryParse((string)e["sessionId"], out _)
                && e["type"].Type == JTokenType.String && e["gameId"].Type == JTokenType.String
                && e["schemaVersion"].Type == JTokenType.Integer && e["sequence"].Type == JTokenType.Integer && (long)e["sequence"] >= 0
                && e["client"] is JObject && e["payload"] is JObject
                && GameTime.TryParse((string)e["occurredAt"], out at);
        }

        private JObject GetProfile()
        {
            var profile = new JObject
            {
                ["player"] = new JObject { ["displayName"] = "Minh", ["playerTag"] = "Minh#4821" },
                ["gameId"] = contract.GameId,
                ["contractVersion"] = contract.Version,
                ["inventory"] = new JArray(),
                ["outfit"] = new JObject(),
                ["ownership"] = OwnershipJson(),
                ["lockedFeatures"] = ownership == OwnershipState.NotVerified ? new JArray("crossGameRewards", "sharedItems", "multiplayer") : new JArray()
            };
            state.WriteProfile(profile);
            return profile;
        }

        private JObject VerifyDownloadKey(string key)
        {
            if (string.IsNullOrEmpty(key) || key.Length > 128) throw new LifeVerseException(LifeVerseError.ValidationError, "Key phải có 1 đến 128 ký tự");
            if (key == "wrong") throw new LifeVerseException(LifeVerseError.StoreProofInvalid, "Key không đúng");
            if (key == "used") throw new LifeVerseException(LifeVerseError.DownloadKeyUsed, "Key đang được tài khoản khác dùng");
            if (ownership == OwnershipState.NotVerified) ownership = OwnershipState.Verified;
            return OwnershipJson();
        }

        private JObject Recheck()
        {
            JObject result = OwnershipJson();
            result["storeLinked"] = false;
            return result;
        }

        private JObject OwnershipJson()
        {
            string name = ownership.ToString();
            return new JObject { ["state"] = char.ToLowerInvariant(name[0]) + name.Substring(1) };
        }

        private void Save()
        {
            long oldest = clock() - KeepFor - GameTime.Day;     // cũ hơn nữa thì đã bị từ chối vì quá hạn, không cần nhớ
            foreach (string id in seen.Where(s => s.Value < oldest).Select(s => s.Key).ToArray()) seen.Remove(id);
            Json.ReplaceFile(path, Json.Write(new JObject
            {
                ["signedIn"] = signedIn,
                ["createdAt"] = createdAt,
                ["state"] = state.ToJson(),
                ["seen"] = PlayerState.Numbers(seen)
            }));
        }
    }
}
