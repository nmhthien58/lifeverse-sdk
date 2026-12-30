using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace LifeVerseHub
{
    /// <summary>File contract của game (gộp thêm các sự kiện dùng chung của nền tảng), đọc một lần khi mở game.</summary>
    internal sealed class GameContract
    {
        internal string GameId;
        internal int Version;
        /// <summary>Danh sách → phần tử → các thuộc tính kiểu số, ví dụ dishes → com_suon → maxPrice.</summary>
        internal Dictionary<string, Dictionary<string, Dictionary<string, double>>> Catalogs;
        internal Dictionary<string, BalanceSpec> Balances;
        internal Dictionary<string, EventSpec> Events;
        internal Dictionary<string, StatisticSpec> Statistics;
        internal Dictionary<string, CollectionSpec> Collections;

        internal static GameContract Parse(string contract, string platform, string character)
        {
            JObject json = Json.Parse(contract);
            var result = new GameContract
            {
                GameId = (string)json["gameId"],
                Version = (int)json["version"],
                Catalogs = Map(json["catalogs"], catalog => Map(catalog, element => Map(
                    new JObject(((JObject)element).Properties().Where(p => IsNumber(p.Value))), v => (double)v))),
                Balances = Map(json["balances"], b => new BalanceSpec
                {
                    Start = (long)b["start"], Min = (long)b["min"], Max = (long?)b["max"] ?? long.MaxValue
                }),
                Statistics = Map(json["statistics"], s => new StatisticSpec
                {
                    Event = (string)s["event"], Aggregation = (string)s["aggregation"], Field = (string)s["field"], When = ReadCondition(s["when"])
                }),
                Collections = Map(json["collections"], c => new CollectionSpec
                {
                    Event = (string)c["event"], Field = (string)c["field"], When = ReadCondition(c["when"])
                })
            };
            JObject characterJson = Json.Parse(character);
            result.Events = Map(json["events"], e => ReadEvent(e, f => result.Catalogs[(string)f["catalog"]].Keys));
            foreach (KeyValuePair<string, EventSpec> e in Map(Json.Parse(platform)["events"], e => ReadEvent(e, f => CharacterValues(characterJson, (string)f["characterOption"]))))
                result.Events.TryAdd(e.Key, e.Value);
            return result;
        }

        private static EventSpec ReadEvent(JToken e, Func<JToken, IEnumerable<string>> listed) => new EventSpec
        {
            Priority = (bool?)e["priority"] ?? false,
            Payload = Map(e["payload"], f => new FieldSpec
            {
                Type = (string)f["type"],
                Allowed = (string)f["type"] != "string" ? null : new HashSet<string>(f["enum"] != null ? f["enum"].Values<string>() : listed(f)),
                Min = (double?)f["minimum"] ?? 0,
                Max = (double?)f["maximum"] ?? 0,
                MaximumFrom = ReadCatalogValue(f["maximumFrom"])
            }),
            RateLimits = List(e["rateLimits"], r => new RateLimit { Max = (int)r["max"], Window = (long)r["perSeconds"] * GameTime.Second }),
            RejectIfOwned = (string)e["rejectIfOwned"],
            ResetBalances = List(e["resets"]?["balances"], b => (string)b),
            ResetCollections = List(e["resets"]?["collections"], c => (string)c),
            BalanceChanges = List(e["balanceChanges"], c => new BalanceChange
            {
                Balance = (string)c["balance"],
                Add = (string)c["op"] == "add",
                TakeAvailable = (string)c["ifInsufficient"] == "takeAvailable",
                When = ReadCondition(c["when"]),
                Value = (double?)c["amount"]["value"],
                Field = (string)c["amount"]["field"],
                From = ReadCatalogValue(c["amount"]["from"]),
                Times = (string)c["amount"]["times"],
                Factor = (double?)c["amount"]["factor"] ?? 1
            })
        };

        private static IEnumerable<string> CharacterValues(JObject character, string option)
        {
            JToken values = option == "bodyType" ? character["bodyTypes"] : character["avatarOptions"][option];
            return values is JObject map ? map.Properties().Select(p => p.Name) : values.Values<string>();
        }

        private static Condition ReadCondition(JToken c) =>
            c == null ? null : new Condition { Field = (string)c["field"], EqualTo = c["equals"], AtLeast = (double?)c["atLeast"] };

        private static CatalogValue ReadCatalogValue(JToken c) =>
            c == null ? null : new CatalogValue { Catalog = (string)c["catalog"], Key = (string)c["key"], Property = (string)c["property"] };

        private static bool IsNumber(JToken t) => t.Type == JTokenType.Integer || t.Type == JTokenType.Float;

        private static Dictionary<string, T> Map<T>(JToken json, Func<JToken, T> read) =>
            json is JObject o ? o.Properties().ToDictionary(p => p.Name, p => read(p.Value)) : new Dictionary<string, T>();

        private static T[] List<T>(JToken json, Func<JToken, T> read) => json == null ? Array.Empty<T>() : json.Select(read).ToArray();
    }

    internal sealed class BalanceSpec
    {
        internal long Start, Min, Max;
    }

    internal sealed class EventSpec
    {
        /// <summary>Gửi ngay, không chờ gom lô.</summary>
        internal bool Priority;
        internal Dictionary<string, FieldSpec> Payload;
        internal RateLimit[] RateLimits;
        internal string RejectIfOwned;
        internal string[] ResetBalances, ResetCollections;
        internal BalanceChange[] BalanceChanges;
    }

    internal sealed class FieldSpec
    {
        internal string Type;
        /// <summary>Các giá trị được phép của trường kiểu chuỗi.</summary>
        internal HashSet<string> Allowed;
        internal double Min, Max;
        internal CatalogValue MaximumFrom;
    }

    internal sealed class RateLimit
    {
        internal int Max;
        internal long Window;
    }

    /// <summary>Số tiền là Value, hoặc trường Field, hoặc giá trị From trong danh sách; rồi nhân Times và Factor.</summary>
    internal sealed class BalanceChange
    {
        internal string Balance;
        internal bool Add, TakeAvailable;
        internal Condition When;
        internal double? Value;
        internal string Field, Times;
        internal CatalogValue From;
        internal double Factor;
    }

    internal sealed class Condition
    {
        internal string Field;
        internal JToken EqualTo;
        internal double? AtLeast;
    }

    /// <summary>Thuộc tính Property của phần tử mà trường Key trong payload trỏ tới.</summary>
    internal sealed class CatalogValue
    {
        internal string Catalog, Key, Property;
    }

    internal sealed class StatisticSpec
    {
        internal string Event, Aggregation, Field;
        internal Condition When;
    }

    internal sealed class CollectionSpec
    {
        internal string Event, Field;
        internal Condition When;
    }
}
