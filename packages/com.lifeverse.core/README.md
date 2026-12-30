# LifeVerse Core

Đăng nhập, gửi sự kiện, hồ sơ người chơi, quyền sở hữu, vật phẩm, bạn bè và thông báo.

**Trạng thái:** đăng nhập, gửi sự kiện, hồ sơ và quyền sở hữu chạy được với server giả. Phần còn lại mới có tên hàm; chưa kết nối server thật. Cách dùng: `docs/SDK_Core_API_v0.1.md` trong repo `lifeverse-sdk`.

## Cài vào game

Máy cần có Git. Thêm dòng này vào `dependencies` trong `Packages/manifest.json` của game (dùng được khi đã có tag `v0.1.0`):

```json
"com.lifeverse.core": "https://github.com/nmhthien58/lifeverse-sdk.git?path=/packages/com.lifeverse.core#v0.1.0"
```

Module Multiplayer và Avatar cần Core, nên phải thêm cả dòng của Core. Unity không tự tải package phụ thuộc nằm trên GitHub.

## Cấu hình

1. Tạo thư mục `Resources` trong `Assets/_Game`.
2. Menu **Assets > Create > LifeVerse > Settings**, giữ nguyên tên file `LifeVerseSettings`.
3. Điền mã game và kéo file contract của game vào.
