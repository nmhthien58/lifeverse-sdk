using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace LifeVerseHub
{
    /// <summary>Số liệu của một người chơi trong một game, tính từ các sự kiện.</summary>
    internal sealed class PlayerState
    {
        /// <summary>Thời gian lớn nhất trong các sự kiện đã nhận.</summary>
        internal long? Last;
        /// <summary>Lúc xảy ra của các sự kiện gần đây theo loại, để kiểm tra giới hạn số lần.</summary>
        internal Dictionary<string, List<long>> Times = new Dictionary<string, List<long>>();
        internal Dictionary<string, long> Balances = new Dictionary<string, long>();
        internal Dictionary<string, double> Statistics = new Dictionary<string, double>();
        internal Dictionary<string, List<string>> Collections = new Dictionary<string, List<string>>();
        internal JObject Avatar;

        internal PlayerState(GameContract contract)
        {
            foreach (KeyValuePair<string, BalanceSpec> b in contract.Balances) Balances[b.Key] = b.Value.Start;
            foreach (string name in contract.Statistics.Keys) Statistics[name] = 0;
            foreach (string name in contract.Collections.Keys) Collections[name] = new List<string>();
        }

        private PlayerState() { }

        internal PlayerState Clone() => new PlayerState
        {
            Last = Last,
            Times = Times.ToDictionary(t => t.Key, t => new List<long>(t.Value)),
            Balances = new Dictionary<string, long>(Balances),
            Statistics = new Dictionary<string, double>(Statistics),
            Collections = Collections.ToDictionary(c => c.Key, c => new List<string>(c.Value)),
            Avatar = Avatar
        };

        /// <summary>
        /// Chép số liệu từ JSON có dạng Profile trong openapi.yaml. Tên không có trong contract thì bỏ qua,
        /// tên JSON không có thì giữ giá trị cũ, nên bản game mới vẫn đọc được số liệu của bản cũ.
        /// </summary>
        internal void ReadProfile(JObject json)
        {
            foreach (string name in Balances.Keys.ToArray()) Balances[name] = (long?)json["balances"]?[name] ?? Balances[name];
            foreach (string name in Statistics.Keys.ToArray()) Statistics[name] = (double?)json["statistics"]?[name] ?? Statistics[name];
            foreach (string name in Collections.Keys.ToArray())
                if (json["collections"]?[name] is JArray elements) Collections[name] = elements.Values<string>().ToList();
            Avatar = json["avatar"] as JObject;
        }

        internal void WriteProfile(JObject json)
        {
            json["balances"] = Numbers(Balances);
            json["statistics"] = Numbers(Statistics);
            json["collections"] = new JObject(Collections.Select(c => new JProperty(c.Key, new JArray(c.Value))));
            if (Avatar != null) json["avatar"] = Avatar.DeepClone();
        }

        internal static JObject Numbers<T>(Dictionary<string, T> values) => new JObject(values.Select(v => new JProperty(v.Key, v.Value)));

        /// <summary>Dạng lưu xuống máy: như Profile, thêm phần thời gian.</summary>
        internal JObject ToJson()
        {
            var json = new JObject
            {
                ["last"] = Last,
                ["times"] = new JObject(Times.Select(t => new JProperty(t.Key, new JArray(t.Value))))
            };
            WriteProfile(json);
            return json;
        }

        internal static PlayerState FromJson(GameContract contract, JObject json)
        {
            var state = new PlayerState(contract) { Last = (long?)json["last"] };
            if (json["times"] is JObject times)
                foreach (JProperty t in times.Properties()) state.Times[t.Name] = t.Value.Values<long>().ToList();
            state.ReadProfile(json);
            return state;
        }
    }
}
