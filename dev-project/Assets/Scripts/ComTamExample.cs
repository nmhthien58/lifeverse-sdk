using System.Threading;
using LifeVerseHub;
using UnityEngine;

/// <summary>
/// Ví dụ một game gọi SDK, lấy tình huống của Cơm Tấm. Hiện chỉ để kiểm tra tên hàm có dễ dùng không;
/// chưa chạy được vì các hàm của SDK chưa viết phần bên trong.
/// </summary>
public sealed class ComTamExample : MonoBehaviour
{
    private CancellationTokenSource signIn;

    private async void Start()
    {
        LifeVerse.Profile.Changed += ShowMoney;
        LifeVerse.Events.Rejected += OnRejected;
        LifeVerse.Panels.OpenChanged += OnPanelChanged;
        try
        {
            if (await LifeVerse.StartAsync()) EnterGame();
            else Debug.Log("Hiện nút Đăng nhập");
        }
        catch (LifeVerseException e)
        {
            Debug.LogError($"Không mở được LifeVerse: {e.Code}");
        }
    }

    private void OnDestroy()
    {
        LifeVerse.Profile.Changed -= ShowMoney;
        LifeVerse.Events.Rejected -= OnRejected;
        LifeVerse.Panels.OpenChanged -= OnPanelChanged;
        signIn?.Cancel();
    }

    public async void OnSignInClicked()
    {
        signIn = new CancellationTokenSource();
        try
        {
            await LifeVerse.SignInAsync(signIn.Token);
            EnterGame();
        }
        catch (LifeVerseException e) when (e.Code == LifeVerseError.Cancelled)
        {
            Debug.Log("Hiện lại nút Đăng nhập");
        }
        catch (LifeVerseException e)
        {
            Debug.Log($"Đăng nhập không được: {e.Code}");
        }
    }

    public void OnCancelSignInClicked() => signIn?.Cancel();

    /// <summary>Khách trả tiền một dĩa cơm.</summary>
    public void OnOrderPaid(string dishId, int price, int tip)
    {
        LifeVerse.Events.Send("order.paid", ("dishId", dishId), ("price", price), ("tip", tip));
    }

    /// <summary>Mua nâng cấp: chỉ mở khu vực mới khi SDK trả lời Ok.</summary>
    public void OnBuyUpgrade(string upgradeId)
    {
        SendResult result = LifeVerse.Events.Send("upgrade.purchased", ("upgradeId", upgradeId));
        if (result.Ok) Debug.Log($"Mở khu vực {upgradeId}");
        else if (result.Reason == RejectReason.InsufficientBalance) Debug.Log("Không đủ tiền");
        else Debug.Log($"Không mua được: {result.Reason}");
    }

    public void OnCoopClicked()
    {
        if (LifeVerse.Ownership.IsLocked(LockedFeature.Multiplayer)) LifeVerse.Panels.OpenOwnership();
        else Debug.Log("Mở phòng chơi");
    }

    private void EnterGame()
    {
        Debug.Log($"Chào {LifeVerse.Player.DisplayName}");
        foreach (string upgradeId in LifeVerse.Profile.GetCollection("upgrades")) Debug.Log($"Dựng lại {upgradeId}");
        ShowMoney();
    }

    private void ShowMoney() => Debug.Log($"Tiền: {LifeVerse.Profile.GetBalance("money")}");

    private void OnRejected(RejectedEvent e) => Debug.Log($"Server từ chối {e.Type}: {e.Reason}. Dựng lại quán theo hồ sơ mới");

    private void OnPanelChanged(bool open) => Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
}
