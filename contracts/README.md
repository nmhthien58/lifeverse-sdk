# LifeVerse contracts

| File | Là gì |
| --- | --- |
| `schemas/event-envelope.schema.json` | Mẫu chung của một sự kiện gửi lên server |
| `schemas/profile-contract.schema.json` | Mẫu của file contract mà mỗi game phải viết |
| `platform/v1.json` | Sự kiện dùng chung mà mọi game gửi được: `session.started`, `avatar.updated` |
| `games/comtam/v1.json` | Contract của Cơm Tấm, dùng làm ví dụ |
| `games/comtam/v1.tests.json` | Tình huống thử và kết quả đúng; backend phải cho ra cùng kết quả |
| `character/v1.json` | Character contract: bộ xương, vùng thân, vị trí mặc đồ, màu, lựa chọn khuôn mặt |
| `items/v1.json` | Danh mục vật phẩm dùng chung (mẫu: `schemas/item-catalogue.schema.json`) |
| `drafts/` | Hai contract nháp (câu cá, đá cầu) để thử mẫu chung, không phải game thật |
| `api/openapi.yaml` | Các API mà SDK và game gọi (xem bằng https://editor.swagger.io) |
| `tools/check_contracts.py` | Kiểm tra contract; hàm `submit()` cho thấy cách xử lý một sự kiện |

Kiểm tra sau mỗi lần sửa:

    pip install jsonschema
    python tools/check_contracts.py

Thêm game mới: tạo `games/<gameId>/v1.json` theo Cơm Tấm, chạy lệnh trên, rồi tạo pull request.
Phiên bản đã phát hành thì không sửa; muốn đổi phải tạo `v2.json`.
