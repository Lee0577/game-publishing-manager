# Hệ thống quản lý phát hành game online (G1)

Đồ án môn Lập trình hướng đối tượng (C#, WinForms).

Chương trình mô phỏng công việc của một công ty phát hành game: ký hợp đồng với studio, phát hành game,
mở máy chủ, quản lý người chơi và nhân vật, nhận tiền nạp qua các kênh thanh toán, thống kê doanh thu
và lưu toàn bộ dữ liệu ra file Excel.

## Chạy thử nhanh (không cần cài gì)

1. Vào trang **Releases** của repo, tải file `GamePublishing-win-x64.zip`.
2. Giải nén, chạy `GamePublishing.exe` (Windows 10/11, 64-bit).

Bản này đã kèm sẵn .NET nên máy không cần cài .NET.
Lần đầu Windows có thể hiện "Windows protected your PC": bấm **More info** rồi **Run anyway**.

## Chạy từ mã nguồn

Cần Windows 10/11 và [.NET SDK 8](https://dotnet.microsoft.com/download/dotnet/8.0) trở lên.

```
git clone https://github.com/Lee0577/game-publishing-manager.git
cd game-publishing-manager
dotnet run --project GamePublishing
```

Lệnh `dotnet run` tự tải thư viện ClosedXML, build rồi mở cửa sổ chương trình.
Cũng có thể mở `GamePublishing.sln` bằng Visual Studio 2022 rồi bấm F5.

| Việc | Lệnh |
|---|---|
| Chạy chương trình | `dotnet run --project GamePublishing` |
| Chỉ build | `dotnet build GamePublishing.sln` |
| Chạy 31 ca kiểm thử logic | `dotnet run --project Checks` |
| Tự đóng gói bản chạy sẵn | `dotnet publish GamePublishing -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish` |

Giao diện WinForms chỉ chạy trên Windows. Trên macOS/Linux vẫn build được và chạy được `Checks`
(chương trình console), nhưng không mở được cửa sổ.

## Dùng chương trình

Chương trình mở lên với bộ dữ liệu mẫu (3 studio, 4 game, 6 người chơi, 5 máy chủ, 11 nhân vật, 9 giao dịch),
nên thử được ngay mọi chức năng.

| Tab | Làm được gì |
|---|---|
| Game | Thêm, sửa, xóa, phát hành, đóng game, đổi tỷ lệ chia; lọc theo trạng thái, sắp xếp, tìm theo tên; xem bảng hợp đồng và bảng doanh thu |
| Studio | Thêm, sửa, xóa, tìm theo tên, xem game của studio |
| Người chơi | Thêm, sửa, xóa, khóa / mở khóa, tìm theo mã hoặc tên, xem nhân vật của người chơi, danh sách nhận quà VIP |
| Máy chủ và nhân vật | Mở, sửa, gộp, xóa máy chủ; tạo và xóa nhân vật |
| Kênh thanh toán | Nạp tiền cho nhân vật qua 4 kênh, xem lịch sử giao dịch |
| Báo cáo | 9 báo cáo thống kê, xuất ra Excel |
| Dữ liệu | Lưu / nạp toàn bộ dữ liệu, nhập người chơi từ file Excel, khôi phục dữ liệu mẫu |

File sinh ra nằm cạnh file chạy: `Storage/` chứa dữ liệu đã lưu và file mẫu nhập người chơi,
`Output/` chứa báo cáo đã xuất.

Vài tình huống đáng thử:

- Nạp 500.000 đ qua thẻ cào cho nhân vật `HuyLong` (người chơi 16 tuổi): bị từ chối vì vượt hạn mức 1.000.000 đ/tháng của người dưới 18 tuổi.
- Tạo nhân vật cho người chơi `P005` (13 tuổi) ở game 16+: bị chặn vì chưa đủ tuổi.
- Xóa studio `ST01`: bị chặn vì studio còn game.
- Tab Dữ liệu: bấm **Lưu toàn bộ**, đóng chương trình, mở lại: chương trình hỏi nạp file đã lưu.
- Tab Dữ liệu: bấm **Tạo file mẫu** rồi **Nhập người chơi từ Excel** hai lần: lần hai báo dòng trùng mã.

## Đồ án đi qua 4 stage

Mã nguồn trong repo là trạng thái cuối (Stage 04), xây chồng lên ba stage trước.

| Stage | Nội dung | Nằm ở đâu trong mã nguồn |
|---|---|---|
| 01 | Lớp và đối tượng, đóng gói, kiểm tra dữ liệu trong property, xuất Excel | `Models/Game.cs`, `Studio.cs`, `Player.cs`, `Utils/ExcelExporter.cs`, `Data/SampleData.cs` |
| 02 | Kế thừa, lớp trừu tượng, đa hình, interface | `Models/Contracts/` (3 loại hợp đồng), `Models/Channels/` (4 kênh thanh toán, `Process` là template method), `Interfaces/` |
| 03 | Quan hệ giữa các lớp, luật nghiệp vụ | `Models/Server.cs`, `Character.cs`, `Transaction.cs`, `PlayerSummary.cs`, `Services/Publisher.cs` |
| 04 | Generic, delegate và lambda, ngoại lệ tự định nghĩa, LINQ, lưu / nạp file, giao diện WinForms | `Services/Repository.cs`, `Exceptions/`, `Services/StatisticsReport.cs`, `Services/ExcelStorage.cs`, `UI/` |

## Cấu trúc thư mục

```
GamePublishing.sln
GamePublishing/            chương trình WinForms
  Program.cs               điểm vào
  Models/                  các lớp nghiệp vụ
    Contracts/             hợp đồng: chia doanh thu, phí cố định, bảo đảm tối thiểu
    Channels/              kênh thanh toán: thẻ cào, ví điện tử, ngân hàng, chợ ứng dụng
  Interfaces/              IEntity, IRepository<T>, ITableRow
  Exceptions/              PublishingException và 4 lớp con
  Services/                Repository<T>, Publisher, ExcelStorage, StatisticsReport
  Utils/                   ExcelExporter
  Data/                    dữ liệu mẫu
  UI/                      MainForm (7 tab), 6 form nhập liệu, UiHelper
Checks/                    chương trình console chạy 31 ca kiểm thử logic
```

Các form viết thuần bằng code (không dùng trình thiết kế kéo thả), mỗi control đều có `Name`.
Mọi nút bấm chạy qua `UiHelper.Run`, nơi bắt ngoại lệ và hiện thông báo lỗi.

## Kiểm thử

`dotnet run --project Checks` in ra từng ca `[DAT]` / `[SAI]` và dòng tổng kết `KET QUA: 31 DAT, 0 SAI`.
Các ca phủ: luật nghiệp vụ và thông báo lỗi, phí từng kênh thanh toán, lọc và sắp xếp bằng lambda,
số liệu 9 báo cáo, lưu rồi nạp lại file Excel, nhập người chơi từ Excel, nạp file sai định dạng.

## Công nghệ

C# / .NET 8, Windows Forms, [ClosedXML](https://github.com/ClosedXML/ClosedXML) 0.104.2 để đọc ghi Excel.
