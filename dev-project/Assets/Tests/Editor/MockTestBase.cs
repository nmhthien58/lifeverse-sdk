using System.IO;
using LifeVerseHub;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

/// <summary>Chạy SDK với server giả, không có độ trễ, giờ do test đặt, dữ liệu nằm trong thư mục tạm.</summary>
public abstract class MockTestBase
{
    protected static readonly string Contracts = Path.Combine(Application.dataPath, "../../contracts");
    internal GameContract Contract;
    internal MockBackend Server;
    protected string Dir;
    protected long Now;

    protected static string Read(string path) => File.ReadAllText(Path.Combine(Contracts, path));

    internal static GameContract Load(string path) => GameContract.Parse(Read(path), Read("platform/v1.json"), Read("character/v1.json"));

    [SetUp]
    public void SetUp()
    {
        LifeVerse.ResetForNewRun();
        LifeVerseMock.Latency = System.TimeSpan.Zero;
        Dir = Path.Combine(Path.GetTempPath(), "lifeverse-test-" + System.Guid.NewGuid());
        Now = 1800000000000;
        Contract = Load("games/comtam/v1.json");
    }

    [TearDown]
    public void TearDown()
    {
        LifeVerse.ResetForNewRun();
        if (Directory.Exists(Dir)) Directory.Delete(Dir, true);
    }

    /// <summary>Mở game. Gọi lại lần nữa là tắt game rồi mở lại.</summary>
    protected bool StartGame(OwnershipState ownership = OwnershipState.Free)
    {
        LifeVerse.Shutdown();
        Server = new MockBackend(Contract, ownership, Dir, () => Now);
        return StartWith(Server);
    }

    internal bool StartWith(IBackend backend) => LifeVerse.StartAsync(Contract, backend, Dir, () => Now).GetAwaiter().GetResult();

    protected void SignIn(OwnershipState ownership = OwnershipState.Free)
    {
        StartGame(ownership);
        LifeVerse.SignInAsync().GetAwaiter().GetResult();
    }

    protected static void Flush() => LifeVerse.Events.FlushAsync().GetAwaiter().GetResult();

    /// <summary>Bán một dĩa cơm 35.000, sau lần trước 10 giây.</summary>
    protected SendResult Sell()
    {
        Now += 10000;
        return LifeVerse.Events.Send("order.paid", ("dishId", "com_suon"), ("price", 35000), ("tip", 0));
    }

    /// <summary>Tiền mà server giả đang giữ.</summary>
    protected long ServerMoney() => (long)Server.CallAsync("GET", "/v1/me/profile", null).GetAwaiter().GetResult()["balances"]["money"];
}
