<!-- SPACE:4 -->
<h1 align="center">LifeVerse Hub</h1>
<h1 align="center">Giải thích contract</h1>
<p align="center">Phiên bản: 0.1 – bản nháp để nhóm review</p>
<!-- SPACE:14 -->
<p align="center"><b>TP.HCM, 12/2026</b></p>
<!-- PAGEBREAK -->

<p align="center"><b>MỤC LỤC</b></p>

<!-- TOC -->

<!-- PAGEBREAK -->

## 1. Tóm tắt

Contract quy định game được gửi gì lên server, server kiểm tra ra sao và trả về gì. Người làm game và người làm server cùng code theo contract nên không phải chờ nhau.

Tài liệu này giải thích năm contract của LifeVerse. File gốc để code dùng nằm trong thư mục `contracts` của repo `lifeverse-sdk`; nếu tài liệu này khác file gốc thì file gốc đúng.

| Contract | File | Ai dùng |
| --- | --- | --- |
| Định dạng chung | schemas/event-envelope.schema.json, schemas/profile-contract.schema.json, platform/v1.json | Server, SDK, mọi game |
| Contract Cơm Tấm | games/comtam/v1.json | Server, game Cơm Tấm |
| API contract | api/openapi.yaml | Server, SDK |
| Danh mục vật phẩm | items/v1.json | Server, SDK, người làm game |
| Character contract | character/v1.json | Designer, SDK, người làm game |

*Bảng 1: Năm contract*

**Ba nguyên tắc chung**

- Game chỉ báo **việc vừa xảy ra** ("bán một dĩa cơm giá 35.000"), không báo con số tổng ("đang có 5 triệu"). Server tự cộng.
- Thứ gì người chơi **kiếm được, mua được hoặc sở hữu** thì gửi lên server. Trạng thái tạm như vị trí bàn ghế, đĩa dơ, nồi cơm thì game tự lưu.
- Backend không viết code riêng cho game nào. Backend đọc file contract của game để biết cần kiểm tra và tính gì.

## 2. Định dạng chung

Định dạng chung gồm hai file mẫu, dùng cho mọi game:

- **Event envelope** (`schemas/event-envelope.schema.json`): mẫu của một sự kiện mà game gửi lên server khi đang chơi. Giải thích ở mục 2.1.
- **Profile contract** (`schemas/profile-contract.schema.json`): mẫu của file contract mà mỗi game phải viết một lần. Giải thích ở mục 2.2 và 2.3.

Hai file nối với nhau qua `gameId`, `schemaVersion` và `type`: nhận một sự kiện, server dùng ba trường này để tìm đúng phần khai báo trong file contract của game rồi kiểm tra `payload`.

### 2.1 Event envelope - Một sự kiện gồm những gì

Mục này giải thích file `schemas/event-envelope.schema.json`.

Sự kiện là một thông báo từ game: người chơi vừa làm gì. Mọi sự kiện của mọi game đều có các trường sau, SDK tự điền gần hết. Người làm game chỉ cung cấp `type` và `payload`.

| Trường | Ý nghĩa | Ví dụ |
| --- | --- | --- |
| eventId | Mã riêng của sự kiện. Gửi lại vẫn giữ mã cũ để server không cộng hai lần | 5f0c1f3e-... |
| type | Loại sự kiện | order.paid |
| gameId | Game nào gửi | comtam |
| schemaVersion | Viết theo phiên bản contract nào | 1 |
| sessionId | Mã của phiên chơi | 0b9f6f0a-... |
| sequence | Số thứ tự trong phiên chơi | 12 |
| occurredAt | Lúc xảy ra, giờ UTC | 2027-01-20T09:15:30Z |
| client | Phiên bản SDK, hệ máy, nơi tải game | 0.1.0, windows, itch |
| payload | Dữ liệu riêng của loại sự kiện | món com_suon, giá 35000 |

*Bảng 2: Các trường của một sự kiện*

Sự kiện không ghi người chơi là ai. Server lấy người chơi từ token đăng nhập, nên không thể gửi sự kiện thay cho người khác.

### 2.2 Profile contract - File contract của một game gồm những gì

Mục này giải thích file `schemas/profile-contract.schema.json`. Đây là mẫu trống; mỗi game có một file contract riêng điền theo mẫu này. File của Cơm Tấm là `games/comtam/v1.json`, giải thích ở mục 3.

| Phần | Khai báo gì | Ví dụ ở Cơm Tấm |
| --- | --- | --- |
| catalogs | Danh sách cố định kèm giá hoặc giới hạn | 4 món cơm, 2 nâng cấp, 16 món đồ |
| balances | Số dư do server giữ, có cộng và trừ | Tiền, nợ gốc |
| events | Các sự kiện game được gửi, giới hạn và cách thay đổi số dư | order.paid, upgrade.purchased |
| statistics | Số liệu server tính từ sự kiện | Số khách đã phục vụ |
| collections | Bộ sưu tập | Nâng cấp đã mua, đồ trang trí |

*Bảng 3: Các phần của file contract*

Chỉ `events` và `statistics` là bắt buộc. Game không có tiền thì không cần `balances`.

Thống kê có ba cách tính: **counter** đếm số sự kiện, **sum** cộng dồn một trường, **max** giữ giá trị lớn nhất. Mỗi thống kê ghi **public** (game khác đọc được) hoặc **private**.

### 2.3 Profile contract - Ví dụ khai báo một sự kiện

Sự kiện mua nâng cấp (`upgrade.purchased`) được khai báo trong phần `events` của file `games/comtam/v1.json` như sau:

- Payload có một trường `upgradeId`, phải nằm trong danh sách `upgrades`.
- `rateLimits`: tối đa 10 lần trong 60 giây.
- `rejectIfOwned`: đã mua rồi thì từ chối.
- `balanceChanges`: trừ `money` theo giá ghi trong danh sách `upgrades`.

Giá nằm trong contract ở server. Game không gửi giá, nên sửa giá trên máy không có tác dụng.

### 2.4 Server xử lý một sự kiện theo thứ tự nào

- Tài khoản bị khóa thì trả 403 `ACCOUNT_SUSPENDED` cho cả lô, không ghi gì. SDK ngừng gửi và giữ hàng đợi cho tới khi được mở khóa.
- Mã sự kiện đã có thì trả `duplicate` và không làm gì thêm.
- Kiểm tra vỏ sự kiện, gồm cả `gameId` có khớp với game trong token.
- Kiểm tra thời gian: không ở tương lai quá 5 phút, không quá cũ, và không sớm hơn quá 5 phút so với sự kiện mới nhất đã nhận của người chơi trong game đó.
- Kiểm tra phiên bản contract, loại sự kiện và payload.
- Kiểm tra giới hạn số lần, tính theo `occurredAt`.
- Kiểm tra đã sở hữu chưa, nếu sự kiện có `rejectIfOwned`.
- Tính các thay đổi số dư lần lượt. Một bước không hợp lệ thì bỏ cả sự kiện.
- Ghi sự kiện vào ledger và cập nhật số dư cùng lúc, trả `accepted`.
- Tính thống kê, bộ sưu tập và luật thưởng. Riêng bộ sưu tập dùng trong `rejectIfOwned` phải cập nhật cùng lúc với ledger.

Server trả về lý do của bước sai đầu tiên. Ví dụ một sự kiện vừa khai lùi giờ vừa sai payload thì nhận `OUT_OF_ORDER`, vì thời gian được kiểm tra trước. Hàm `submit()` trong `tools/check_contracts.py` làm đúng thứ tự này.

Ledger là bảng lưu mọi sự kiện đã được chấp nhận, chỉ thêm chứ không sửa hay xóa.

| Lý do từ chối | Khi nào |
| --- | --- |
| INVALID_ENVELOPE | Thiếu hoặc sai trường chung |
| GAME_MISMATCH | gameId không khớp với game trong token |
| UNKNOWN_SCHEMA_VERSION | Phiên bản contract chưa phát hành |
| UNKNOWN_EVENT_TYPE | Loại sự kiện không có trong contract |
| INVALID_PAYLOAD | Dữ liệu thiếu, thừa hoặc vượt giới hạn |
| FUTURE_TIME, EXPIRED | Thời gian ở tương lai quá 5 phút, hoặc quá cũ (quá 7 ngày, hoặc trước khi tạo tài khoản) |
| OUT_OF_ORDER | Khai lùi giờ: sớm hơn quá 5 phút so với sự kiện mới nhất đã nhận |
| RATE_LIMIT | Gửi quá số lần cho phép |
| ALREADY_OWNED | Mua thứ đã có |
| INSUFFICIENT_BALANCE | Không đủ số dư |
| BALANCE_LIMIT | Vượt số dư tối đa |

*Bảng 4: Các lý do từ chối sự kiện*

### 2.5 Định dạng này có dùng được cho game khác không

Hai contract nháp cho game câu cá và đá cầu đã được viết thử (thư mục `drafts`) và khai báo được mà không phải sửa định dạng. Câu cá dùng bộ sưu tập loài cá, cá nặng nhất và bán cá theo gram. Đá cầu không có tiền, chỉ có số trận thắng và chuỗi tâng dài nhất.

Nếu sau này một game cần loại dữ liệu chưa có, định dạng sẽ được bổ sung và backend phải sửa theo. Contract đã phát hành vẫn dùng được.

### 2.6 Sự kiện dùng chung cho mọi game

File `platform/v1.json` khai báo các sự kiện mà SDK của mọi game đều gửi được. Game không khai báo lại trong contract của mình.

- `session.started`: bắt đầu phiên chơi. Payload rỗng, tối đa 100 lần mỗi ngày.
- `avatar.updated`: tạo hoặc đổi ngoại hình. Payload gồm đủ 7 trường của nhân vật, mã lấy từ `character/v1.json`, tối đa 30 lần mỗi giờ.

Các sự kiện như `item.equipped`, `game.ownership.verified` do server tự ghi. Game gửi lên thì bị từ chối với `UNKNOWN_EVENT_TYPE`.

### 2.7 Thời gian và chống khai lùi giờ

Người chơi được chơi offline rồi gửi dồn, nên giới hạn số lần phải tính theo `occurredAt` do game gửi. Có ba lớp để không lợi dụng được điều này:

- **Không khai lùi:** `occurredAt` không được sớm hơn quá 5 phút so với sự kiện mới nhất đã nhận của người chơi trong game đó. Muốn khai 40 phút chơi thì phải có 40 phút trôi qua thật. Khoảng 5 phút để bù chênh lệch đồng hồ giữa các máy.
- **Giới hạn theo ngày:** sự kiện dùng cho luật thưởng phải có thêm một giới hạn theo ngày trong contract.
- **Đếm thưởng theo giờ server:** mỗi luật thưởng ghi số sự kiện tối đa được tính trong một ngày, đếm theo lúc server nhận. Phần vượt vẫn vào ledger và thống kê, chỉ không được tính thưởng.

Hệ quả cần biết: chơi offline cùng một game trên hai máy thì sự kiện của máy đồng bộ sau có thể bị từ chối. Chơi offline nhiều ngày rồi đồng bộ một lần thì phần thưởng chỉ tính tới mức tối đa của một ngày.

### 2.8 Khi ra phiên bản contract mới

- **Đổi số dư ban đầu:** người chơi cũ giữ số dư đang có. Số mới áp dụng cho người mới, hoặc khi bấm Chơi mới trên bản game dùng phiên bản mới.
- **Thêm một loại số dư:** người chơi cũ nhận giá trị ban đầu ghi trong phiên bản đó.
- **Bỏ hoặc đổi tên một loại số dư:** không được, vì bản game cũ còn dùng. Phiên bản mới giữ khai báo và ngừng dùng nó trong sự kiện.
- **Bản game cũ:** vẫn gửi theo phiên bản cũ và được kiểm tra theo phiên bản ghi trong `schemaVersion`. Hai phiên bản dùng chung một số dư nếu cùng tên.
- **Dựng lại số dư từ ledger:** giá trị ban đầu của một số dư lấy từ phiên bản của sự kiện đầu tiên có khai báo số dư đó, hoặc của lần Chơi mới gần nhất.

## 3. Contract Cơm Tấm

Giá và giới hạn được lấy từ code và scene `SampleScene` của game. Các giới hạn số lần là đề xuất, cần chơi thử để điều chỉnh.

### 3.1 Số dư

| Số dư | Bắt đầu | Để làm gì |
| --- | --- | --- |
| money | 1.000.000 | Tiền của người chơi |
| loan | 0 | Nợ gốc, tối đa 50.000.000, để không vay mãi mà không trả |
| goods_value | 2.000.000 | Tổng giá trị hàng đã mua, để không hoàn tiền hoặc bán lại thứ chưa từng mua |

*Bảng 5: Số dư của Cơm Tấm*

Mức khởi đầu 2.000.000 của `goods_value` dành cho bàn ghế có sẵn trong quán.

### 3.2 Sự kiện

| Sự kiện | Khi nào | Dữ liệu gửi | Tiền thay đổi |
| --- | --- | --- | --- |
| save.started | Bấm Chơi mới, ghi đè bản cũ | – | Về 1.000.000 |
| day.started | Sang ngày mới | – | – |
| order.paid | Thu tiền một dĩa | món, giá, tip | + giá + tip |
| review.received | Khách đánh giá | số sao | – |
| thief.caught | Bắt được kẻ ăn quỵt | món, giá | + giá |
| inspection.completed | Thanh tra xong | clean, warning, fined | +500.000 hoặc −2.000.000 |
| ingredient.purchased | Mua nguyên liệu | nguyên liệu, số lượng | − giá × số lượng |
| shop.ordered | Đặt bàn ghế, đèn, xe | món đồ | − giá |
| shop.refunded | Hoàn tiền thùng chưa mở | món đồ | + giá |
| shop.resold | Bán lại đồ cũ | món đồ | + 70% giá |
| upgrade.purchased | Mua nâng cấp quán | nâng cấp | − giá |
| decor.purchased | Mua sàn, tường | món trang trí | − giá |
| staff.hired | Thuê nhân viên | nhân viên | – |
| staff.wage_paid | Trả lương ngày | nhân viên | − lương |
| loan.taken | Vay tiền | số tiền, số ngày | + số tiền |
| loan.repaid | Trả nợ | gốc, lãi | − gốc − lãi |
| bills.paid | Trả hóa đơn | số tiền | − số tiền |
| protection.paid | Nộp tiền bảo kê | số tiền | − số tiền |
| player.knocked_out | Bị đánh gục | số tiền mất | − số tiền |
| bet.settled | Xong ván xì dách, tài xỉu | game, tiền cược, kết quả | thắng + cược, thua − cược |
| relief.received | Nhận trợ cấp khi hết tiền | – | +50.000 |
| investment.bought | Mua coin, cổ phiếu | loại, số tiền | − số tiền |
| investment.sold | Bán coin, cổ phiếu | loại, số tiền thu về | + số tiền |
| pool.won | Thắng bi-a | – | – |

*Bảng 6: Các sự kiện của Cơm Tấm*

### 3.3 Thống kê và bộ sưu tập

| Tên | Cách tính | Công khai |
| --- | --- | --- |
| days_played – số ngày mở quán | Đếm day.started | Có |
| customers_served – số khách đã phục vụ | Đếm order.paid | Có |
| total_revenue – tổng tiền bán cơm | Cộng giá món, không gồm tip | Có |
| highest_order_price – dĩa cơm giá cao nhất | Lớn nhất | Có |
| reviews_received – số lượt đánh giá | Đếm review.received | Có |
| review_score_total – tổng số sao | Cộng số sao | Không |
| five_star_reviews – số đánh giá 5 sao | Đếm lượt có 5 sao | Có |
| inspections_passed – số lần đạt thanh tra | Đếm kết quả clean | Có |
| thieves_caught – số kẻ ăn quỵt bắt được | Đếm thief.caught | Có |
| pool_wins – số ván bi-a thắng | Đếm pool.won | Có |
| upgrades, decor, staff | Bộ sưu tập: nâng cấp, trang trí, nhân viên | Có |

*Bảng 7: Thống kê và bộ sưu tập của Cơm Tấm*

Điểm trung bình của quán = `review_score_total` chia cho `reviews_received`.

### 3.4 Chống sửa tiền

| Người chơi thử | Kết quả |
| --- | --- |
| Sửa tiền trên máy thành 999 triệu rồi mua nâng cấp | Server vẫn giữ 1 triệu, từ chối; game lấy lại số tiền của server |
| Sửa giá một dĩa cơm thành 5 triệu | Vượt giá trần của món, từ chối |
| Gửi lại một sự kiện nhiều lần | Chỉ tính lần đầu |
| Hoàn tiền xe Honda chưa từng mua | Vượt giá trị hàng đã mua, từ chối |
| Gửi liên tục kết quả thanh tra đạt | Tối đa 3 lần trong 10 phút và 100 lần mỗi ngày |
| Khai lùi giờ để gửi dồn nhiều lần thanh tra đạt | Sớm hơn sự kiện mới nhất quá 5 phút, từ chối |

*Bảng 8: Các cách gian lận đã thử với contract*

**Phần chưa chặn được:** người có kỹ thuật vẫn có thể giả sự kiện với giá trị hợp lý, ví dụ luôn báo thắng cược hoặc bán coin có lời, vì kết quả do máy người chơi quyết định. Cơm Tấm là game để thử nên contract không giới hạn phần này, chỉ kiểm tra người chơi có đủ tiền cược hoặc tiền mua. Mức trần 2 tỷ mỗi lần chỉ vì định dạng bắt buộc mọi số phải có trần. Vì vậy phần thưởng chéo game nên dựa trên số khách, số ngày, số lần đạt thanh tra, không dựa trên tiền.

### 3.5 Việc phải sửa trong game Cơm Tấm khi gắn SDK

- Khi vào game, dùng tiền, nâng cấp, trang trí và nhân viên từ server, không dùng số trong file save.
- Khi server từ chối một sự kiện, tải lại hồ sơ và cập nhật màn hình.
- Lưu file save cả khi thoát game. Hiện game chỉ lưu khi sang ngày mới; nếu thoát giữa ngày thì tiền trên server đã đổi nhưng nguyên liệu trên máy trở về buổi sáng.
- Nút Trò chơi mới hiện xóa bản cũ ngay, không hỏi lại. Cần thêm hộp thoại xác nhận trước khi ghi đè.
- Sửa mã trang trí: mã `wall_8` đang dùng cho hai loại tường khác nhau, loại "Tường Gỗ 2" cần đổi thành `wall_9`; mã `floor_2` đang thừa một dấu cách ở cuối.
- Tiền phạt thanh tra: hiện nếu có ít hơn 2 triệu thì game không trừ đồng nào. Contract quy định trừ hết số đang có.
- File save cũ không được đưa lên server vì không kiểm tra được. Người chơi cũ bắt đầu hồ sơ mới.

### 3.6 Khi chơi multiplayer

- Tiền của phòng là tiền của chủ phòng trên server. Khách không mang tiền vào hoặc ra khỏi phòng.
- Máy chủ phòng gửi các sự kiện về tiền. Khách muốn mua đồ thì gửi yêu cầu cho máy chủ phòng.
- Khách muốn có tiến trình riêng khi chơi trong phòng người khác thì game cần thêm sự kiện không ảnh hưởng tiền. Phần này để phiên bản sau.

## 4. API contract

API là các địa chỉ trên server mà SDK gọi tới. Danh sách này chỉ gồm phần SDK và game dùng. API của trang web do nhóm backend tự viết vì nhóm làm cả hai đầu.

Đăng nhập không có trong danh sách vì dùng đúng chuẩn OpenID Connect: chuẩn này đã quy định sẵn các địa chỉ và cách gọi.

| API | Để làm gì |
| --- | --- |
| **Tiến trình và hồ sơ** | |
| POST /v1/events | Gửi một lô 1–100 sự kiện, nhận kết quả từng sự kiện và số dư mới |
| GET /v1/me/profile | Tải hồ sơ: tiền, thống kê, bộ sưu tập, vật phẩm, trang phục, nhân vật |
| GET /v1/me/games/{gameId}/statistics | Đọc thống kê công khai của người chơi ở game khác |
| **Vật phẩm** | |
| GET /v1/items | Danh mục vật phẩm và cách hiển thị trong game này |
| PUT, DELETE /v1/me/outfit/{slot} | Mặc hoặc cởi vật phẩm |
| **Sở hữu game** | |
| POST /v1/me/ownership/download-key | Xác minh bằng download key của itch.io |
| POST /v1/me/ownership/store-proof | Xác minh tự động qua itch app |
| POST /v1/me/ownership/recheck | Hỏi lại itch.io xem tài khoản đã liên kết có mua game này chưa |
| **Bạn bè** | |
| GET /v1/friends | Danh sách bạn và trạng thái online |
| DELETE /v1/friends/{friendshipId} | Xóa bạn |
| GET, POST /v1/friend-requests | Xem hoặc gửi lời mời kết bạn |
| DELETE /v1/friend-requests/{requestId} | Hủy lời mời đã gửi |
| POST .../{requestId}/accept, /decline | Đồng ý hoặc từ chối kết bạn |
| **Phòng chơi** | |
| POST /v1/rooms | Đăng ký phòng vừa mở, nhận mã phòng 6 ký tự |
| POST /v1/rooms/join | Xin vào phòng; đủ điều kiện mới nhận mã kết nối |
| PATCH, DELETE /v1/rooms/{roomId} | Báo số người hoặc đóng phòng |
| GET, POST /v1/invitations | Xem hoặc gửi lời mời vào phòng |
| POST .../{invitationId}/accept, /decline | Nhận hoặc từ chối lời mời |
| **Thông báo** | |
| GET /v1/notifications | Các thông báo trong 30 ngày |
| POST /v1/notifications/{notificationId}/read | Đánh dấu đã đọc |
| GET /v1/realtime | Mở WebSocket để server đẩy tin ngay |

*Bảng 9: Các API cho SDK và game*

**Điều backend cần chú ý nhất:** kiểm tra số dư, ghi ledger và cập nhật số dư phải nằm trong cùng một transaction và khóa theo từng người chơi và game. Transaction là nhóm thao tác database hoặc thành công hết, hoặc hủy hết. Nếu tách ra, hai lô gửi cùng lúc có thể tiêu một khoản tiền hai lần.

**Kiểm tra lại quyền sở hữu:** người chơi có thể mua thêm game sau khi đã liên kết itch.io. Khi mở game đó, hồ sơ đang ghi `notVerified`, nên SDK tự gọi `POST /v1/me/ownership/recheck` để server hỏi lại itch.io. Nút "Check again" trong game cũng gọi API này. Kết quả gồm hai trường:

```json
{ "state": "notVerified", "storeLinked": true }
```

| state | storeLinked | Nghĩa là | SDK làm gì |
| --- | --- | --- | --- |
| verified | true hoặc false | Đã sở hữu game | Tải lại hồ sơ, mở các tính năng bị khóa |
| notVerified | true | Đã liên kết itch.io nhưng không tìm thấy lượt mua | Nếu người chơi tự bấm nút thì báo không tìm thấy và gợi ý nhập download key |
| notVerified | false | Chưa liên kết itch.io | Nếu người chơi tự bấm nút thì mời liên kết itch.io |
| free | true hoặc false | Game miễn phí | Không cần làm gì |

*Bảng 9a: Kết quả kiểm tra lại quyền sở hữu*

Khi SDK tự gọi lúc bắt đầu phiên chơi thì không hiện lỗi hay thông báo "không tìm thấy", người chơi vẫn vào game bình thường. Với client Sandbox, game trả phí luôn được trả về `verified`, nên người làm game không cần mua game của mình để thử; trạng thái `notVerified` được thử bằng mock mode của SDK.

Chặn và báo cáo người chơi (UC-30) thuộc phạm vi mở rộng nên chưa có API.

## 5. Danh mục vật phẩm

Danh mục liệt kê những món đồ dùng chung giữa các game. Đồ chỉ dùng trong một game, như bàn ghế của Cơm Tấm, thì nằm trong contract của game đó, không nằm ở đây.

### 5.1 Mỗi món ghi những gì

- **Mã:** `<game>.<tên>`, ví dụ `comtam.conical-hat`. Đồ có sẵn cho mọi người dùng `lifeverse.<tên>`; đây là đồ của nền tảng, không thuộc game nào. Mã đã phát hành thì không đổi.
- **Loại:** đồ mặc (cosmetic), vật sưu tập (collectible) hoặc huy hiệu (badge).
- **Vị trí mặc** và **tên file model** cho nhân vật nam, nữ.
- **Các vùng thân bị che**, để game ẩn da ở đó, da không lòi ra ngoài áo.
- **Đổi màu được không** và màu mặc định.

### 5.2 Danh sách nháp

| Mã | Tên | Vị trí | Cách có |
| --- | --- | --- | --- |
| lifeverse.short-hair | Tóc ngắn | Tóc | Tặng khi tạo tài khoản |
| lifeverse.tshirt | Áo thun | Áo | Tặng khi tạo tài khoản |
| lifeverse.jeans | Quần jean | Quần | Tặng khi tạo tài khoản |
| lifeverse.honeycomb-sandals | Dép tổ ong | Giày dép | Tặng khi tạo tài khoản |
| comtam.conical-hat | Nón lá | Mũ | Phục vụ 100 khách ở Cơm Tấm |
| comtam.ba-ba-shirt | Áo bà ba | Áo | Đạt thanh tra 10 lần |
| comtam.helmet | Nón bảo hiểm | Mũ | Bắt 20 kẻ ăn quỵt |
| comtam.rice-master | Huy hiệu Vua Cơm Tấm | – | Mở quán 30 ngày |

*Bảng 10: Các vật phẩm đầu tiên*

Cột "Cách có" là các luật thưởng mẫu. Luật thật do Live-Ops Designer tạo trên trang web nên không nằm trong file danh mục. Khi có ý tưởng, mỗi game mới thêm 2–3 món của mình.

### 5.3 Mỗi game hiển thị ra sao

- Game dùng nhân vật chung: hiện model của món đồ.
- Game không dùng nhân vật chung: hiện biểu tượng. Cơm Tấm thuộc nhóm này để không phải thay hệ thống nhân vật cũ; món nhận ở Cơm Tấm được mặc ở hai game mới.
- Muốn khác mặc định thì khai báo `displayOverrides`: dùng model của món khác, hoặc chỉ hiện biểu tượng.
- Bản game cũ chưa có model của món mới thì hiện biểu tượng cho tới khi người chơi cập nhật game.

Nhờ vậy người làm game không phải khai báo từng món cho từng game.

## 6. Character contract

Character contract quy định những điểm phải giống nhau để một nhân vật và quần áo dùng được ở mọi game. Nội dung lấy từ Art Brief và hai bản mẫu avatar; cách dựng model vẫn theo Art Brief.

| Phần | Quy định |
| --- | --- |
| Bộ xương | Unity Humanoid, 52 xương tên chuẩn Mixamo, có ngón tay. Quần áo không được thêm, bớt hay đổi tên xương |
| Giới | Nam cao 1,70 m, nữ cao 1,60 m; mỗi giới một bộ xương, cùng danh sách tên xương |
| Vùng thân | Head, Torso, Pelvis, UpperArms, LowerArms, Hands, UpperLegs, LowerLegs, Feet |
| Vị trí mặc | Tóc, áo, quần, giày dép, mũ, phụ kiện |
| Giới hạn tam giác | Thân 10.000; tóc 3.000; áo, quần 4.000; giày, mũ, phụ kiện 2.000; mặc đủ đồ dưới 25.000 |
| Tên file | Loại_Giới_Tên_Số, ví dụ Top_M_TShirt_01 |
| Lựa chọn khuôn mặt | 2 khuôn mặt, 6 kiểu mắt, 6 lông mày, 6 miệng |
| Màu | 6 màu da, 6 màu tóc, 13 màu đồ |

*Bảng 11: Nội dung chính của Character contract*

Dữ liệu ngoại hình lưu trên server chỉ gồm các mã, ví dụ `skin_3`, `eyes_01`. Mỗi game đã có sẵn model và ảnh trong gói `lifeverse-avatar-assets`, đọc mã rồi tự ghép nhân vật.

**Bốn chỗ hai nguồn đang khác nhau, contract chọn như sau:**

- **Tên xương:** Art Brief ghi `Hips`, file tải từ Mixamo và bản mẫu MPFB ghi `mixamorig:Hips`. Contract dùng tên ngắn, SDK tự bỏ phần `mixamorig:` khi so sánh.
- **Xương thừa:** bản mẫu MPFB có thêm các xương mắt, hàm, ngực, mông. Thân gốc chính thức phải bỏ các xương này.
- **Vùng hông (Pelvis):** Art Brief gộp hông vào Torso, bản mẫu MPFB tách riêng. Contract tách riêng, vì áo và quần đều chạm vùng này. Art Brief cần sửa theo.
- **Chiều cao và số tam giác:** bản mẫu MPFB cao 1,76 m và thân 27.036 tam giác, vượt mức cho phép. Đây chỉ là bản thử, thân gốc chính thức phải theo contract.

## 7. Các điểm cần chốt

| # | Câu hỏi | Đề xuất hiện tại |
| --- | --- | --- |
| 1 | Các giới hạn số lần có vừa với cách chơi thật không? | Dùng số trong contract, chơi thử rồi điều chỉnh |
| 2 | Người chơi thoát game giữa ngày thì sao? | Game lưu cả khi thoát |
| 3 | Designer có làm được bản nữ và áo bà ba không? | Làm bản nam trước như giai đoạn thử của Art Brief |

*Bảng 12: Các điểm cần chốt*

**Đã chốt:** mỗi người chơi có một bản chơi; bấm Chơi mới thì bản cũ bị ghi đè. Coin, cổ phiếu, xì dách và tài xỉu tính vào tiền trên server, không giới hạn. Bắt đầu với 8 vật phẩm ở mục 5.2. Cơm Tấm không dùng nhân vật chung, chỉ hiện biểu tượng.
