<!-- SPACE:4 -->
<h1 align="center">LifeVerse Hub</h1>
<h1 align="center">Danh sách hàm của SDK Core</h1>
<p align="center">Phiên bản: 0.1 – bản nháp để duyệt</p>
<!-- SPACE:14 -->
<p align="center"><b>TP.HCM, 12/2026</b></p>
<!-- PAGEBREAK -->

<p align="center"><b>MỤC LỤC</b></p>

<!-- TOC -->

<!-- PAGEBREAK -->

## 1. Tài liệu này để làm gì

Đây là danh sách những hàm mà code của game sẽ gọi. Các hàm này đã có trong code và biên dịch được, nhưng **chưa viết phần bên trong**: gọi vào sẽ báo lỗi `NotImplementedException`.

Cần duyệt danh sách trước vì các game sẽ gọi những hàm này ở nhiều chỗ. Sau này đổi tên hay cách dùng thì game nào cũng phải sửa theo. Phần bên trong hàm thì sửa lúc nào cũng được.

## 2. Game gọi SDK như thế nào

Mọi thứ đi qua một lớp tên `LifeVerse`. Đầu file cần có `using LifeVerseHub;`.

### 2.1 Mở game và đăng nhập

```csharp
if (await LifeVerse.StartAsync())
    EnterGame();            // đã có phiên trên máy, vào luôn
else
    ShowSignInButton();     // chưa đăng nhập

// khi người chơi bấm nút
await LifeVerse.SignInAsync();   // mở trình duyệt, chờ đăng nhập xong
EnterGame();
```

### 2.2 Hiện tiền

```csharp
long money = LifeVerse.Profile.GetBalance("money");

LifeVerse.Profile.Changed += UpdateMoneyText;   // tiền đổi thì cập nhật màn hình
```

### 2.3 Khách trả tiền một dĩa cơm

```csharp
LifeVerse.Events.Send("order.paid", ("dishId", "com_suon"), ("price", 35000), ("tip", 0));
```

Game không tự cộng tiền. SDK làm lần lượt:

- Kiểm tra sự kiện theo contract của Cơm Tấm.
- Ghi sự kiện xuống máy, để mất mạng hay tắt game cũng không mất.
- Cộng tạm 35.000 vào hồ sơ trên máy và báo `Profile.Changed`, nên màn hình đổi ngay.
- Gửi lên server sau. Server tính lại, số của server là số đúng.

### 2.4 Mua nâng cấp

```csharp
SendResult result = LifeVerse.Events.Send("upgrade.purchased", ("upgradeId", "mo_rong_2"));

if (result.Ok)
    OpenNewArea();
else if (result.Reason == RejectReason.InsufficientBalance)
    ShowMessage("Không đủ tiền");
```

`Send` trả lời ngay, không chờ mạng, nên game chỉ mở khu vực mới khi `Ok` là `true`.

Có trường hợp hiếm là SDK đồng ý nhưng server từ chối, ví dụ người chơi chơi offline trên hai máy. Khi đó SDK tải lại hồ sơ rồi báo `Events.Rejected`, game dựng lại theo số liệu mới.

File `dev-project/Assets/Scripts/ComTamExample.cs` có ví dụ đầy đủ.

## 3. Danh sách hàm

### 3.1 Đăng nhập – LifeVerse

| Hàm | Để làm gì |
| --- | --- |
| StartAsync() | Gọi một lần khi mở game. Trả về true nếu đã đăng nhập sẵn |
| SignInAsync() | Mở trình duyệt để đăng nhập |
| SignOutAsync() | Đăng xuất mọi game LifeVerse trên máy |
| State, StateChanged | Đang ở bước nào: chưa đăng nhập, đang chờ, đã đăng nhập, bị khóa |
| Player | Tên và player tag |

*Bảng 1: Đăng nhập*

### 3.2 Gửi sự kiện – LifeVerse.Events

| Hàm | Để làm gì |
| --- | --- |
| Send(loại, dữ liệu) | Ghi một việc vừa xảy ra, trả lời ngay |
| FlushAsync() | Gửi hết ngay, dùng trước khi thoát game |
| PendingCount | Còn bao nhiêu sự kiện server chưa nhận |
| Rejected | Báo khi server từ chối một sự kiện |

*Bảng 2: Gửi sự kiện*

SDK tự gửi `session.started`, game không cần gửi.

### 3.3 Hồ sơ – LifeVerse.Profile

| Hàm | Để làm gì |
| --- | --- |
| GetBalance(tên) | Số dư, ví dụ `money` |
| GetStatistic(tên) | Thống kê, ví dụ `customers_served` |
| GetCollection(tên) | Các phần tử đã có trong bộ sưu tập |
| Has(bộ sưu tập, phần tử) | Đã có phần tử này chưa |
| Avatar, SaveAvatar() | Đọc và lưu ngoại hình |
| Changed | Báo khi có số liệu đổi |
| RefreshAsync() | Tải lại từ server, bình thường không cần gọi |

*Bảng 3: Hồ sơ*

### 3.4 Quyền sở hữu – LifeVerse.Ownership

| Hàm | Để làm gì |
| --- | --- |
| State, Changed | Miễn phí, đã xác minh hoặc chưa xác minh |
| IsLocked(tính năng) | Multiplayer, vật phẩm dùng chung hoặc thưởng chéo game có bị khóa không |
| VerifyDownloadKeyAsync(key) | Xác minh bằng download key |
| CheckAgainAsync() | Hỏi lại itch.io |

*Bảng 4: Quyền sở hữu*

Việc kiểm tra qua itch app và tài khoản đã liên kết do SDK tự làm khi vào game.

### 3.5 Vật phẩm – LifeVerse.Items

| Hàm | Để làm gì |
| --- | --- |
| Catalogue | Mọi vật phẩm và cách hiển thị trong game này |
| Owned | Vật phẩm đang có |
| Outfit | Đồ đang mặc |
| EquipAsync(), UnequipAsync() | Mặc, cởi. Cần có mạng |

*Bảng 5: Vật phẩm*

### 3.6 Game khác – LifeVerse.OtherGames

| Hàm | Để làm gì |
| --- | --- |
| GetStatisticsAsync(game, phiên bản, tên...) | Đọc thống kê công khai của người chơi ở game khác |

*Bảng 6: Đọc thống kê game khác*

### 3.7 Bạn bè – LifeVerse.Friends

| Hàm | Để làm gì |
| --- | --- |
| All, Incoming, Outgoing, Changed | Bạn bè kèm trạng thái online, lời mời nhận và gửi |
| SendRequestAsync(tag) | Gửi lời mời kết bạn |
| AcceptAsync(), DeclineAsync(), CancelAsync(), RemoveAsync() | Đồng ý, từ chối, hủy lời mời, xóa bạn |

*Bảng 7: Bạn bè*

### 3.8 Thông báo – LifeVerse.Notifications

| Hàm | Để làm gì |
| --- | --- |
| UnreadCount, Received | Số tin chưa đọc, báo khi có tin mới |
| GetPageAsync(), MarkReadAsync() | Xem lại tin cũ, đánh dấu đã đọc |

*Bảng 8: Thông báo*

### 3.9 Bảng có sẵn – LifeVerse.Panels

| Hàm | Để làm gì |
| --- | --- |
| OpenAccount(), OpenFriends(), OpenOwnership(), Close() | Mở, đóng các bảng của SDK |
| IsOpen, OpenChanged | Để game hiện chuột và ngừng điều khiển nhân vật khi bảng đang mở |

*Bảng 9: Bảng có sẵn*

Game dùng các bảng này thì không cần gọi trực tiếp phần bạn bè và thông báo.

## 4. Khi có lỗi

Hàm có đuôi `Async` thất bại thì ném `LifeVerseException`. Xem `Code` để biết lỗi gì:

```csharp
try
{
    await LifeVerse.Ownership.VerifyDownloadKeyAsync(key);
}
catch (LifeVerseException e) when (e.Code == LifeVerseError.DownloadKeyUsed)
{
    ShowMessage("Key này đã được tài khoản khác dùng");
}
```

Mất mạng khi đang chơi không gây lỗi cho `Send`: sự kiện vẫn được ghi trên máy và gửi sau.

## 5. Cấu hình của mỗi game

Mỗi game có một file `LifeVerseSettings`, tạo trong Unity bằng menu **Assets > Create > LifeVerse > Settings**.

| Mục | Ý nghĩa |
| --- | --- |
| Game Id, Contract | Mã game và file contract của game |
| Mode | Mock: server giả trên máy. Online: server thật |
| Server Url | Địa chỉ server staging hoặc production |
| Environment | Sandbox: dữ liệu thử. Production: dữ liệu thật |
| Sandbox, Production Client Id | Mã đăng nhập của game, backend cấp |
| Mock Ownership | Trạng thái sở hữu mà server giả trả về |

*Bảng 10: Cấu hình*

## 6. Những điểm cần duyệt

| # | Câu hỏi | Đang chọn | Vì sao |
| --- | --- | --- | --- |
| 1 | `Send` có kiểm tra ngay trên máy không? | Có | Game biết liền mua được hay không, kể cả khi mất mạng. Server giả của mock mode dùng lại đúng phần tính toán này |
| 2 | Chưa đăng nhập có chơi được không? | Không | SRS quy định sự kiện chỉ ghi sau khi đăng nhập. Đã đăng nhập một lần thì các lần sau mất mạng vẫn chơi được |
| 3 | Dữ liệu sự kiện viết thành từng cặp tên và giá trị | Có | Không phải tạo lớp riêng cho từng sự kiện. Tên sai hoặc thiếu thì SDK báo ngay khi chạy thử |
| 4 | Bảng tài khoản, bạn bè do SDK làm sẵn | Có | Giống nhau ở mọi game, mỗi game không phải tự làm lại |

*Bảng 11: Các điểm cần duyệt*

## 7. Chưa có trong danh sách

Phòng chơi, lời mời vào phòng và mở game bằng link thuộc module Multiplayer. Ghép nhân vật, tủ đồ, màn hình tạo nhân vật và camera thuộc module Avatar. Hai module đó có danh sách hàm riêng khi bắt đầu làm.
