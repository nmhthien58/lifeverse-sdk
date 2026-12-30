using System;
using System.Threading.Tasks;
using LifeVerseHub;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Màn hình bấm thử SDK với server giả. Nút và chữ được tạo bằng code để scene không phải kéo thả gì.
/// Cách game thật gọi SDK nằm ở <see cref="ComTamExample"/>.
/// </summary>
[RequireComponent(typeof(ComTamExample))]
public sealed class ComTamDemo : MonoBehaviour
{
    private const int MaxLines = 12;

    private ComTamExample game;
    private Font font;
    private Text status, log;

    private void Awake()
    {
        game = GetComponent<ComTamExample>();
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Application.logMessageReceived += AddLine;
        BuildScreen();
    }

    private void OnDestroy() => Application.logMessageReceived -= AddLine;

    private void Update()
    {
        string text = $"Trạng thái: {LifeVerse.State}\nMạng: {(LifeVerseMock.Offline ? "đang mất" : "có")}\nTài khoản: {(LifeVerseMock.Suspended ? "bị khóa" : "bình thường")}";
        if (LifeVerse.State == SignInState.SignedIn)
            text += $"\n\nNgười chơi: {LifeVerse.Player.PlayerTag}"
                + $"\nTiền: {LifeVerse.Profile.GetBalance("money"):N0}"
                + $"\nKhách đã phục vụ: {LifeVerse.Profile.GetStatistic("customers_served")}"
                + $"\nNâng cấp: {string.Join(", ", LifeVerse.Profile.GetCollection("upgrades"))}"
                + $"\nSở hữu game: {LifeVerse.Ownership.State}, co-op {(LifeVerse.Ownership.IsLocked(LockedFeature.Multiplayer) ? "đang khóa" : "đã mở")}"
                + $"\nSự kiện chưa gửi: {LifeVerse.Events.PendingCount}";
        status.text = text;
    }

    private void BuildScreen()
    {
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);

        Transform buttons = Column(canvas.transform, 0.02f, 0.30f);
        var layout = buttons.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 6;
        layout.childForceExpandHeight = false;
        layout.childControlHeight = false;
        Add(buttons, "Đăng nhập", game.OnSignInClicked);
        Add(buttons, "Hủy đăng nhập", game.OnCancelSignInClicked);
        Add(buttons, "Đăng xuất", Run(LifeVerse.SignOutAsync));
        Add(buttons, "Bán dĩa cơm sườn 35.000", () => game.OnOrderPaid("com_suon", 35000, 0));
        Add(buttons, "Vay 5 triệu", () => LifeVerse.Events.Send("loan.taken", ("amount", 5000000), ("termDays", 7)));
        Add(buttons, "Mua Mở Rộng 1 (2 triệu)", () => game.OnBuyUpgrade("mo_rong_1"));
        Add(buttons, "Chơi mới", () => LifeVerse.Events.Send("save.started"));
        Add(buttons, "Gửi ngay", Run(LifeVerse.Events.FlushAsync));
        Add(buttons, "Bật / tắt mất mạng", () => LifeVerseMock.Offline = !LifeVerseMock.Offline);
        Add(buttons, "Khóa / mở khóa tài khoản", () => LifeVerseMock.Suspended = !LifeVerseMock.Suspended);
        Add(buttons, "Server từ chối sự kiện kế tiếp", () => LifeVerseMock.RejectNext = RejectReason.RateLimit);
        Add(buttons, "Xác minh sở hữu bằng key", Run(() => LifeVerse.Ownership.VerifyDownloadKeyAsync("KEY-THU")));
        Add(buttons, "Xóa người chơi giả", LifeVerseMock.DeletePlayer);

        status = AddText(Column(canvas.transform, 0.33f, 0.62f), 20);
        log = AddText(Column(canvas.transform, 0.65f, 0.98f), 15);
    }

    /// <summary>Game thật xử lý từng mã lỗi; ở đây chỉ cần hiện ra.</summary>
    private static Action Run(Func<Task> call) => async () =>
    {
        try { await call(); }
        catch (LifeVerseException e) { Debug.Log($"Lỗi {e.Code}: {e.Message}"); }
    };

    private void Add(Transform parent, string label, Action onClick)
    {
        var button = new GameObject(label, typeof(Image), typeof(Button));
        button.transform.SetParent(parent, false);
        ((RectTransform)button.transform).sizeDelta = new Vector2(0, 44);
        button.GetComponent<Image>().color = new Color(0.2f, 0.35f, 0.55f);
        button.GetComponent<Button>().onClick.AddListener(() =>
        {
            try { onClick(); }
            catch (LifeVerseException e) { Debug.Log($"Lỗi {e.Code}: {e.Message}"); }
        });
        Text text = AddText(button.transform, 17);
        text.text = label;
        text.alignment = TextAnchor.MiddleCenter;
    }

    private Text AddText(Transform parent, int size)
    {
        var text = new GameObject("Text", typeof(Text)).GetComponent<Text>();
        text.transform.SetParent(parent, false);
        Stretch(text.rectTransform, 0, 1);
        text.font = font;
        text.fontSize = size;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }

    private static Transform Column(Transform parent, float left, float right)
    {
        var rect = (RectTransform)new GameObject("Column", typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        Stretch(rect, left, right);
        rect.offsetMin = new Vector2(0, 16);
        rect.offsetMax = new Vector2(0, -16);
        return rect;
    }

    private static void Stretch(RectTransform rect, float left, float right)
    {
        rect.anchorMin = new Vector2(left, 0);
        rect.anchorMax = new Vector2(right, 1);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private void AddLine(string message, string stack, LogType type)
    {
        if (log == null) return;
        string[] lines = (log.text + "\n" + message).Split('\n');
        log.text = string.Join("\n", lines, Math.Max(0, lines.Length - MaxLines), Math.Min(lines.Length, MaxLines));
    }
}
