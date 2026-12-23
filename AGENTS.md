# lifeverse-sdk

SDK Unity và các contract của LifeVerse Hub. LifeVerse Hub là server dùng chung cho nhiều game: game gửi những việc người chơi làm, server kiểm tra, ghi lại, tính tiền và số liệu, rồi trao thưởng dùng được ở mọi game.

## Thư mục
- `contracts/`: **nơi duy nhất chứa contract**. Xem `contracts/README.md`.
- `docs/`: giải thích contract, sau này có hướng dẫn gắn SDK.
- `packages/` (tạo khi bắt đầu viết SDK): ba Unity package `com.lifeverse.core`, `com.lifeverse.multiplayer`, `com.lifeverse.avatar`.
- `dev-project/` (tạo khi bắt đầu viết SDK): project Unity để viết và chạy thử các package.

## Lệnh
    pip install jsonschema
    python contracts/tools/check_contracts.py

Chạy sau mỗi lần sửa contract.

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
