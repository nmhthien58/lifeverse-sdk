# lifeverse-sdk

SDK Unity và các contract của LifeVerse Hub. LifeVerse Hub là server dùng chung cho nhiều game: game gửi những việc người chơi làm, server kiểm tra, ghi lại, tính tiền và số liệu, rồi trao thưởng dùng được ở mọi game.

## Thư mục
- `contracts/`: **nơi duy nhất chứa contract**. Xem `contracts/README.md`.
- `docs/`: giải thích contract, danh sách hàm của SDK Core.
- `packages/`: ba Unity package `com.lifeverse.core`, `com.lifeverse.multiplayer`, `com.lifeverse.avatar`.
- `dev-project/`: project Unity để viết và chạy thử các package, trỏ thẳng vào `packages/`. Mở bằng Unity Hub; bấm thử SDK trong scene `ComTamDemo`.

## Lệnh
    pip install jsonschema
    python contracts/tools/check_contracts.py

Chạy sau mỗi lần sửa contract. SDK giữ bản chép của `platform/v1.json` và `character/v1.json` trong `packages/com.lifeverse.core/Runtime/Resources/LifeVerse/`; sửa bản gốc thì chép lại, test sẽ báo nếu quên.

Test của SDK: mở `dev-project`, menu **Window > General > Test Runner**, tab EditMode, **Run All**.

## Quy tắc cho contract
- Sửa contract phải qua pull request do chủ repo duyệt. Phiên bản đã phát hành thì không sửa, tạo phiên bản mới.
- Contract khác tài liệu giải thích thì file trong `contracts/` đúng.
- Sự kiện chỉ báo việc vừa xảy ra, không gửi con số tổng.
- Payload không chứa dữ liệu cá nhân và không có chuỗi tự do.

## Quy tắc cho SDK
- Unity 6000.4.6f1, URP, Input System mới. Chạy được trên Windows và Android.
- `core` không phụ thuộc thư viện mạng multiplayer. `multiplayer` và `avatar` được phụ thuộc `core`, không ngược lại.
- Không để client secret, mật khẩu hay token trong code, log hoặc repo.
- Đăng nhập bằng trình duyệt hệ thống (OIDC + PKCE). Game không bao giờ nhận mật khẩu LifeVerse.
- Sự kiện phải ghi xuống máy trước khi gửi, và giữ nguyên `eventId` khi gửi lại.
- Số liệu của server là đúng. Số trên máy chỉ là tạm tính lúc offline.
- `ContractEngine.cs` phải ra kết quả giống hàm `submit()` trong `check_contracts.py`. Sửa một bên thì sửa cả hai.
