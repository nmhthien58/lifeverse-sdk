using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using LifeVerseHub;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>Đăng nhập, gửi sự kiện và hồ sơ khi chạy với server giả.</summary>
public sealed class MockSessionTests : MockTestBase
{
    private static LifeVerseError CodeOf(TestDelegate call) => Assert.Throws<LifeVerseException>(call).Code;

    [Test]
    public void SignInOnceThenReuseSession()
    {
        Assert.IsFalse(StartGame());
        Assert.AreEqual(SignInState.SignedOut, LifeVerse.State);
        Assert.AreEqual(LifeVerseError.NotSignedIn, CodeOf(() => LifeVerse.Profile.GetBalance("money")));
        Assert.AreEqual(LifeVerseError.NotSignedIn, CodeOf(() => LifeVerse.Events.Send("day.started")));

        var states = new List<SignInState>();
        LifeVerse.StateChanged += states.Add;
        LifeVerse.SignInAsync().GetAwaiter().GetResult();
        CollectionAssert.AreEqual(new[] { SignInState.SigningIn, SignInState.SignedIn }, states);
        Assert.AreEqual("Minh#4821", LifeVerse.Player.PlayerTag);
        Assert.AreEqual(1000000, LifeVerse.Profile.GetBalance("money"));

        Assert.IsTrue(StartGame(), "mở lại game thì vào thẳng");
        LifeVerse.SignOutAsync().GetAwaiter().GetResult();
        Assert.IsNull(LifeVerse.Player);
        Assert.IsFalse(StartGame(), "đã đăng xuất thì phải đăng nhập lại");
    }

    [Test]
    public void SignInCanBeCancelled()
    {
        StartGame();
        using var cancel = new CancellationTokenSource();
        cancel.Cancel();
        Assert.AreEqual(LifeVerseError.Cancelled, CodeOf(() => LifeVerse.SignInAsync(cancel.Token).GetAwaiter().GetResult()));
        Assert.AreEqual(SignInState.SignedOut, LifeVerse.State);
    }

    [Test]
    public void SendUpdatesProfileBeforeServerKnows()
    {
        SignIn();
        Flush();
        int changed = 0;
        LifeVerse.Profile.Changed += () => changed++;
        Assert.IsTrue(Sell().Ok);
        Assert.AreEqual(1035000, LifeVerse.Profile.GetBalance("money"));
        Assert.AreEqual(1, LifeVerse.Profile.GetStatistic("customers_served"));
        Assert.AreEqual(1, changed);
        Assert.AreEqual(1, LifeVerse.Events.PendingCount);
        Assert.AreEqual(1000000, ServerMoney());
        Flush();
        Assert.AreEqual(0, LifeVerse.Events.PendingCount);
        Assert.AreEqual(1035000, ServerMoney());
    }

    [Test]
    public void SendRejectsWhatPlayerCannotAfford()
    {
        SignIn();
        Flush();
        SendResult result = LifeVerse.Events.Send("upgrade.purchased", ("upgradeId", "mo_rong_2"));
        Assert.IsFalse(result.Ok);
        Assert.AreEqual(RejectReason.InsufficientBalance, result.Reason);
        Assert.AreEqual(0, LifeVerse.Events.PendingCount);
        Assert.IsFalse(LifeVerse.Profile.Has("upgrades", "mo_rong_2"));
    }

    [Test]
    public void MistakesInGameCodeAreLogged()
    {
        SignIn();
        LogAssert.Expect(LogType.Error, new Regex("thiếu trường tip"));
        Assert.AreEqual(RejectReason.InvalidPayload, LifeVerse.Events.Send("order.paid", ("dishId", "com_suon"), ("price", 35000)).Reason);
        LogAssert.Expect(LogType.Error, new Regex("money.added"));
        Assert.AreEqual(RejectReason.UnknownEventType, LifeVerse.Events.Send("money.added").Reason);
        LogAssert.Expect(LogType.Error, new Regex("stars"));
        Assert.AreEqual(RejectReason.InvalidPayload, LifeVerse.Events.Send("review.received", ("stars", null)).Reason);
        Assert.Throws<System.ArgumentException>(() => LifeVerse.Profile.GetBalance("monney"));
        Assert.IsTrue(LifeVerse.Events.Send("review.received", ("stars", 4.1f)).Ok);
        Assert.AreEqual(4.1, LifeVerse.Profile.GetStatistic("review_score_total"));
    }

    [Test]
    public void PlayOfflineAndRestartKeepsEverything()
    {
        SignIn();
        Flush();
        LifeVerseMock.Offline = true;
        Sell();
        Sell();
        Assert.AreEqual(LifeVerseError.Offline, CodeOf(Flush));
        Assert.IsTrue(StartGame(), "mất mạng vẫn vào được bằng phiên cũ");
        Assert.AreEqual(1070000, LifeVerse.Profile.GetBalance("money"));
        Assert.AreEqual("Minh", LifeVerse.Player.DisplayName);

        LifeVerseMock.Offline = false;
        Assert.AreEqual(1000000, ServerMoney());
        Flush();
        Assert.AreEqual(1070000, ServerMoney());
        Assert.AreEqual(1070000, LifeVerse.Profile.GetBalance("money"));
    }

    [Test]
    public void HalfWrittenLineIsIgnored()
    {
        SignIn();
        Flush();
        LifeVerseMock.Offline = true;
        Sell();
        LifeVerse.Shutdown();
        string file = Directory.GetFiles(Dir, "events.jsonl", SearchOption.AllDirectories).Single();
        File.AppendAllText(file, "{\"eventId\": \"5f0c");
        LifeVerseMock.Offline = false;
        Assert.IsTrue(StartGame());
        Assert.AreEqual(1035000, ServerMoney());
    }

    /// <summary>Server đã nhận nhưng câu trả lời bị mất giữa đường: gửi lại không được cộng hai lần.</summary>
    [Test]
    public void LostReplyDoesNotCountTwice()
    {
        SignIn();
        Flush();
        LifeVerse.Shutdown();
        Server = new MockBackend(Contract, OwnershipState.Free, Dir, () => Now);
        var network = new LossyNetwork(Server);
        StartWith(network);
        Flush();
        Sell();
        network.LoseNextReply = true;
        Assert.AreEqual(LifeVerseError.Offline, CodeOf(Flush));
        Assert.AreEqual(1035000, ServerMoney());
        Assert.AreEqual(1, LifeVerse.Events.PendingCount);
        Flush();
        Assert.AreEqual(1035000, ServerMoney());
        Assert.AreEqual(1035000, LifeVerse.Profile.GetBalance("money"));
        Assert.AreEqual(1, LifeVerse.Profile.GetStatistic("customers_served"));
    }

    [Test]
    public void ServerRejectionRestoresServerNumbers()
    {
        SignIn();
        Flush();
        RejectedEvent rejected = null;
        long moneyWhenTold = 0;
        LifeVerse.Events.Rejected += e =>
        {
            rejected = e;
            moneyWhenTold = LifeVerse.Profile.GetBalance("money");
        };
        Sell();
        LifeVerseMock.RejectNext = RejectReason.RateLimit;
        Flush();
        LifeVerse.Tick(0);
        Assert.AreEqual("order.paid", rejected.Type);
        Assert.AreEqual(RejectReason.RateLimit, rejected.Reason);
        Assert.AreEqual(1000000, moneyWhenTold);
        Assert.AreEqual(0, LifeVerse.Events.PendingCount);
    }

    [Test]
    public void SendsByItselfOnTime()
    {
        SignIn();
        LifeVerse.Tick(0);
        LifeVerse.Tick(1);
        Assert.AreEqual(0, LifeVerse.Events.PendingCount);
        Sell();
        LifeVerse.Tick(5);
        Assert.AreEqual(1, LifeVerse.Events.PendingCount, "chưa tới 10 giây");
        LifeVerse.Tick(12);
        Assert.AreEqual(0, LifeVerse.Events.PendingCount);
        LifeVerse.Events.Send("ingredient.purchased", ("ingredientId", "trung_vi_10"), ("quantity", 1));
        LifeVerse.Tick(12.1);
        Assert.AreEqual(0, LifeVerse.Events.PendingCount, "sự kiện quan trọng gửi ngay");
        for (int i = 0; i < 20; i++) Sell();
        LifeVerse.Tick(12.2);
        Assert.AreEqual(0, LifeVerse.Events.PendingCount, "đủ 20 sự kiện thì gửi");

        LifeVerseMock.Offline = true;
        Sell();
        LifeVerse.Tick(30);
        LifeVerseMock.Offline = false;
        LifeVerse.Tick(34);
        Assert.AreEqual(1, LifeVerse.Events.PendingCount, "vừa lỗi thì chờ 5 giây");
        LifeVerse.Tick(35.1);
        Assert.AreEqual(0, LifeVerse.Events.PendingCount);
    }

    [Test]
    public void SuspendedAccountKeepsQueue()
    {
        SignIn();
        Flush();
        Sell();
        LifeVerseMock.Suspended = true;
        Assert.AreEqual(LifeVerseError.AccountSuspended, CodeOf(Flush));
        Assert.AreEqual(SignInState.Suspended, LifeVerse.State);
        Assert.AreEqual(1035000, LifeVerse.Profile.GetBalance("money"), "vẫn đọc được số cũ");
        Assert.AreEqual(LifeVerseError.NotSignedIn, CodeOf(() => Sell()));
        Assert.IsFalse(StartGame());
        Assert.AreEqual(SignInState.Suspended, LifeVerse.State);

        LifeVerseMock.Suspended = false;
        LifeVerse.SignInAsync().GetAwaiter().GetResult();
        Assert.AreEqual(1035000, ServerMoney());
    }

    [Test]
    public void OwnershipUnlocksWithKey()
    {
        SignIn(OwnershipState.NotVerified);
        Assert.IsTrue(LifeVerse.Ownership.IsLocked(LockedFeature.Multiplayer));
        OwnershipState? told = null;
        LifeVerse.Ownership.Changed += s => told = s;
        Assert.IsFalse(LifeVerse.Ownership.CheckAgainAsync().GetAwaiter().GetResult().StoreLinked);
        Assert.AreEqual(LifeVerseError.StoreProofInvalid, CodeOf(() => LifeVerse.Ownership.VerifyDownloadKeyAsync("wrong").GetAwaiter().GetResult()));
        Assert.AreEqual(LifeVerseError.DownloadKeyUsed, CodeOf(() => LifeVerse.Ownership.VerifyDownloadKeyAsync("used").GetAwaiter().GetResult()));
        Assert.AreEqual(OwnershipState.Verified, LifeVerse.Ownership.VerifyDownloadKeyAsync(" ABC ").GetAwaiter().GetResult());
        Assert.AreEqual(OwnershipState.Verified, told);
        Assert.IsFalse(LifeVerse.Ownership.IsLocked(LockedFeature.Multiplayer));
    }

    [Test]
    public void AvatarIsSaved()
    {
        SignIn();
        Assert.IsNull(LifeVerse.Profile.Avatar);
        var avatar = new AvatarData { BodyType = "f", FaceId = "face_01", EyesId = "eyes_02", BrowsId = "brows_01", MouthId = "mouth_03", SkinColorId = "skin_3", HairColorId = "hair_black" };
        Assert.IsTrue(LifeVerse.Profile.SaveAvatar(avatar).Ok);
        Flush();
        StartGame();
        Assert.AreEqual("eyes_02", LifeVerse.Profile.Avatar.EyesId);
    }

    [Test]
    public void FullQueueDropsOldNormalEventsFirst()
    {
        var queue = new EventQueue(Path.Combine(Directory.CreateDirectory(Dir).FullName, "q.jsonl"), Contract);
        JObject Event(int i, string type) => new JObject { ["eventId"] = i.ToString(), ["type"] = type };
        queue.Add(Event(0, "loan.taken"));
        for (int i = 1; i < EventQueue.Limit; i++) Assert.IsTrue(queue.Add(Event(i, "order.paid")));
        Assert.IsFalse(queue.Add(Event(EventQueue.Limit, "order.paid")));
        Assert.AreEqual("0", (string)queue.Events[0]["eventId"], "giữ sự kiện quan trọng");
        Assert.AreEqual("101", (string)queue.Events[1]["eventId"]);
        queue.Dispose();
        using var again = new EventQueue(Path.Combine(Dir, "q.jsonl"), Contract);
        Assert.AreEqual(EventQueue.Limit - 99, again.Count);
    }

    [Test]
    public void DeletePlayerStartsOver()
    {
        SignIn();
        Sell();
        Flush();
        LifeVerseMock.DeletePlayer();
        Assert.AreEqual(SignInState.SignedOut, LifeVerse.State);
        LifeVerse.SignInAsync().GetAwaiter().GetResult();
        Assert.AreEqual(1000000, LifeVerse.Profile.GetBalance("money"));
    }

    private sealed class LossyNetwork : IBackend
    {
        private readonly IBackend server;
        internal bool LoseNextReply;
        internal LossyNetwork(IBackend server) => this.server = server;
        public string Account => server.Account;
        public Task SignInAsync(CancellationToken cancel) => server.SignInAsync(cancel);
        public Task SignOutAsync() => server.SignOutAsync();

        public async Task<JObject> CallAsync(string method, string path, JObject body)
        {
            JObject reply = await server.CallAsync(method, path, body);
            if (!LoseNextReply) return reply;
            LoseNextReply = false;
            throw new LifeVerseException(LifeVerseError.Offline, "mất câu trả lời");
        }
    }
}
