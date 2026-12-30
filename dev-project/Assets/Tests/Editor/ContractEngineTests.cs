using System.Collections.Generic;
using System.IO;
using System.Linq;
using LifeVerseHub;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

/// <summary>Phần tính toán của SDK phải ra đúng kết quả như contracts/tools/check_contracts.py.</summary>
public sealed class ContractEngineTests : MockTestBase
{
    private static IEnumerable<TestCaseData> Scenarios() =>
        Json.Parse(Read("games/comtam/v1.tests.json"))["scenarios"].Select(s => new TestCaseData(s.ToString()).SetName((string)s["name"]));

    [TestCaseSource(nameof(Scenarios))]
    public void Scenario(string text)
    {
        JObject scenario = Json.Parse(text);
        SignIn();
        long start = Now, seconds = 0;
        var ids = new Dictionary<string, string>();
        int index = 0;
        foreach (JToken e in scenario["events"])
        {
            seconds = (long?)e["at"] ?? seconds + 10;
            string name = (string)e["id"] ?? "#" + index;
            if (!ids.TryGetValue(name, out string id)) ids[name] = id = System.Guid.NewGuid().ToString();
            long at = start + seconds * 1000;
            Now = System.Math.Max(Now, at);
            JObject response = Server.CallAsync("POST", "/v1/events", new JObject { ["events"] = new JArray(Envelope(id, index++, at, e)) }).GetAwaiter().GetResult();
            JToken result = response["results"][0];
            Assert.AreEqual((string)e["result"], (string)result["status"], $"sự kiện {index}: {result}");
            Assert.AreEqual((string)e["reason"], (string)result["reason"], $"sự kiện {index}");
        }
        JObject profile = Server.CallAsync("GET", "/v1/me/profile", null).GetAwaiter().GetResult();
        foreach (JProperty group in ((JObject)scenario["expect"]).Properties())
            foreach (JProperty value in ((JObject)group.Value).Properties())
                Assert.AreEqual(Json.Write(value.Value), Json.Write(profile[group.Name][value.Name]).Replace(".0", ""), $"{group.Name}.{value.Name}");
    }

    private static JObject Envelope(string id, int sequence, long at, JToken e) => new JObject
    {
        ["eventId"] = id, ["type"] = e["type"], ["gameId"] = "comtam", ["schemaVersion"] = 1,
        ["sessionId"] = "0b9f6f0a-1c2d-4e5f-8a9b-1c2d3e4f5a6b", ["sequence"] = sequence, ["occurredAt"] = GameTime.ToText(at),
        ["client"] = new JObject { ["sdkVersion"] = "0.1.0", ["platform"] = "editor", ["channel"] = "direct" }, ["payload"] = e["payload"]
    };

    [TestCase("drafts/cauca.v1.json")]
    [TestCase("drafts/dacau.v1.json")]
    public void DraftContractsLoad(string path) => Assert.IsNotEmpty(Load(path).Events);

    [Test]
    public void EnvelopeAndTimeChecks()
    {
        SignIn();
        Now += GameTime.Day * 10;
        JToken day = Json.Parse("{\"type\": \"day.started\", \"payload\": {}}");
        string Reason(System.Action<JObject> change)
        {
            JObject e = Envelope(System.Guid.NewGuid().ToString(), 0, Now, day);
            change(e);
            return (string)Server.CallAsync("POST", "/v1/events", new JObject { ["events"] = new JArray(e) }).GetAwaiter().GetResult()["results"][0]["reason"];
        }
        Assert.AreEqual("INVALID_ENVELOPE", Reason(e => e.Remove("client")));
        Assert.AreEqual("INVALID_ENVELOPE", Reason(e => e["money"] = 1));
        Assert.AreEqual("GAME_MISMATCH", Reason(e => e["gameId"] = "cauca"));
        Assert.AreEqual("UNKNOWN_SCHEMA_VERSION", Reason(e => e["schemaVersion"] = 2));
        Assert.AreEqual("FUTURE_TIME", Reason(e => e["occurredAt"] = GameTime.ToText(Now + 301000)));
        Assert.AreEqual("EXPIRED", Reason(e => e["occurredAt"] = GameTime.ToText(Now - GameTime.Day * 7 - 1000)));
        Assert.IsNull(Reason(e => { }));
    }

    /// <summary>contracts/ là bản gốc. Hỏng test này thì chép lại file.</summary>
    [TestCase("platform/v1.json", "../../packages/com.lifeverse.core/Runtime/Resources/LifeVerse/platform.json")]
    [TestCase("character/v1.json", "../../packages/com.lifeverse.core/Runtime/Resources/LifeVerse/character.json")]
    [TestCase("games/comtam/v1.json", "Contracts/comtam.v1.json")]
    public void CopiesMatchContracts(string original, string copy) =>
        Assert.AreEqual(Read(original).Replace("\r\n", "\n"), File.ReadAllText(Path.Combine(Application.dataPath, copy)).Replace("\r\n", "\n"));
}
