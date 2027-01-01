# WindowsGrid

[English](README.md) | **Tiếng Việt**

WindowsGrid giúp sắp xếp cửa sổ theo lưới bằng chuột, và đưa cả bố cục cửa sổ đã lưu trở lại bằng một phím
tắt. Chương trình được làm cho Windows 11, lấy cảm hứng từ
[WindowGrid](http://windowgrid.net/) của Joshua Wilding, có bản phát hành cuối cùng từ năm 2016.

WindowsGrid được viết độc lập, không dùng mã nguồn hay hình ảnh nào của WindowGrid, và không liên kết với
tác giả của WindowGrid hay với Microsoft.

[![WindowsGrid xếp ba cửa sổ lên lưới bằng chuột, lưu bố cục, rồi khôi phục bằng một phím tắt](docs/demo.gif)](https://youtu.be/5nOPmcgZ9Vg)

*WindowsGrid v1.3, quay trên Windows Server 2025.* **[Xem video của bản v1.2 trên YouTube](https://youtu.be/5nOPmcgZ9Vg)**

## Tải về

Tải `WindowsGrid.exe` từ [bản phát hành mới nhất](https://github.com/Corgei/WindowsGrid/releases/latest) rồi
chạy, không cần cài đặt. Từ v1.3, tệp tải về lớn hơn, khoảng 150 MB, vì không còn được nén. Đổi lại, WindowsGrid
dùng ít RAM hơn nhiều: khoảng 50 MB thay vì 130 MB khi để yên, đo trên Windows 11. Chương trình chưa có chữ ký số nên Windows SmartScreen có thể hiện cảnh báo.

## Yêu cầu hệ thống

| | Yêu cầu |
| --- | --- |
| Hệ điều hành | Windows 11, 64-bit (x64) |
| .NET | Không cần cài; tệp tải về đã có sẵn |
| Dung lượng đĩa | Khoảng 150 MB (70 MB với bản v1.2 trở về trước); khi cập nhật cần thêm tạm thời tối đa 450 MB |
| Quyền | Tài khoản người dùng thường; không cần quyền quản trị |
| Thiết bị nhập | Chuột có nút trái và nút phải; có thể dùng một phím thay cho nút phải |
| Internet | Chỉ cần cho việc cập nhật, không bắt buộc |

Những gì đã và chưa được kiểm tra:

| Hệ thống | Tình trạng |
| --- | --- |
| Windows 11 x64 | Đã kiểm tra trên máy tính thật, build 26300, hai màn hình ở tỷ lệ 100% |
| Windows Server 2025 x64 | Đạt bài kiểm tra tự động toàn bộ thao tác |
| Windows 10 x64, từ phiên bản 1607 | Dự kiến chạy được, chưa kiểm tra |
| Windows 11 trên máy Arm | Dự kiến chạy được qua lớp giả lập x64, chưa kiểm tra |
| Windows 32-bit, Windows 8.1 trở về trước | Không hỗ trợ |

Trên Windows 10, Microsoft [chỉ hỗ trợ .NET 10](https://learn.microsoft.com/dotnet/core/install/windows) cho
các bản Enterprise và LTSC. Các bản Windows 10 khác đã
[hết hạn hỗ trợ](https://learn.microsoft.com/lifecycle/products/windows-10-home-and-pro) từ ngày 14/10/2025.

## Cách dùng

1. Kéo cửa sổ bằng cách giữ nút chuột trái trên thanh tiêu đề.
2. Trong khi kéo, giữ nút chuột phải và trỏ vào ô đầu tiên.
3. Thả nút phải rồi kéo để chọn kích thước cửa sổ.
4. Thả nút trái.

| Thao tác trong khi kéo | Phím hoặc nút mặc định |
| --- | --- |
| Chọn ô đầu tiên, sau đó đổi kích thước | Nút phải, phím cách (Space) |
| Di chuyển theo lưới, giữ nguyên kích thước | Nút giữa, Ctrl trái |
| Hủy và đưa cửa sổ về như cũ | Esc |

Có thể đổi tất cả các phím và nút trên trong phần cài đặt, trừ Esc. Khi không dùng đến chúng, việc kéo cửa sổ
vẫn như bình thường, kể cả Windows Snap.

### Đưa cửa sổ về kích thước ban đầu

Từ v1.2, nhấn **Ctrl+Alt+Backspace** để đưa cửa sổ đang dùng về kích thước và vị trí mà ứng dụng tự chọn lúc
đầu. Lệnh này cũng có trong menu của biểu tượng ở khay hệ thống, mục *Đưa cửa sổ về kích thước ban đầu*, cho
mọi cửa sổ đang mở.

- WindowsGrid ghi lại kích thước và vị trí khi lần đầu thấy cửa sổ của một ứng dụng mở ra, rồi giữ nguyên giá
  trị đó, vì nhiều ứng dụng mở lại với kích thước bạn dùng lần cuối. Để chọn giá trị khác, hãy sắp xếp cửa sổ
  rồi chọn nó trong mục *Lấy kích thước hiện tại làm ban đầu*.
- Cửa sổ đã mở trước WindowsGrid sẽ trở về kích thước trước khi bị lưới hoặc Windows Snap thay đổi. Nếu bạn chỉ
  kéo tay để đổi kích thước thì không biết được giá trị ban đầu, và cửa sổ được giữ nguyên.
- Có thể đổi hoặc bỏ phím tắt này trong phần cài đặt.

### Lưu và khôi phục bố cục cửa sổ

Từ v1.3, WindowsGrid có thể đưa mọi cửa sổ đang mở về đúng chỗ cùng một lúc.

1. Sắp xếp các cửa sổ theo ý bạn.
2. Trong menu của biểu tượng ở khay hệ thống, chọn *Bố cục cửa sổ* > *Lưu bố cục hiện tại...* Đặt tên và bỏ chọn
   những cửa sổ bạn không muốn lưu.
3. Khi cần, nhấn **Ctrl+Alt+Home** hoặc chọn tên bố cục trong menu đó. *Hoàn tác lần xếp vừa rồi* đưa các cửa sổ
   về chỗ trước khi xếp.

- Có thể lưu nhiều bố cục, ví dụ một cho văn phòng và một cho riêng laptop. Mục *Bố cục cho phím tắt* chọn bố cục
  mà phím tắt sẽ dùng. Có thể đổi phím tắt trong phần cài đặt; khi chưa lưu bố cục nào, phím này vẫn để cho
  chương trình khác dùng.
- Chỉ những cửa sổ đang mở được di chuyển. WindowsGrid không tự mở ứng dụng, chỉ báo ứng dụng nào chưa mở.
- Nhiều cửa sổ của cùng một ứng dụng được phân biệt bằng tiêu đề. Nếu tiêu đề đã đổi, ví dụ trình duyệt sau khi
  khởi động lại, hai cửa sổ có thể đổi chỗ cho nhau.
- Khi độ phân giải hoặc tỷ lệ hiển thị thay đổi, cửa sổ giữ nguyên tỷ lệ trên màn hình. Cửa sổ thuộc màn hình chưa
  kết nối được giữ nguyên.
- Không bao gồm cửa sổ trên desktop ảo khác. Cửa sổ xếp bằng Windows Snap trở về đúng chỗ nhưng không còn thuộc
  nhóm Snap.

## Tính năng

- Lưới từ 1 x 1 đến 64 x 64 ô, mặc định 12 x 6, tự đổi chiều trên màn hình dọc
- Hỗ trợ nhiều màn hình với tỷ lệ hiển thị khác nhau
- Lớp phủ tùy chỉnh được màu, độ đậm và độ mờ
- Tùy chọn phím và nút chuột
- Giao diện tiếng Anh và tiếng Việt (từ v1.1), theo ngôn ngữ của Windows hoặc do bạn chọn
- Chạy ngay không cần cài; cũng có thể tự cài cho người dùng hiện tại mà không cần quyền quản trị
- Đưa cửa sổ về kích thước ban đầu (từ v1.2)
- Lưu bố cục cửa sổ và khôi phục bằng một phím tắt (từ v1.3)
- Báo khi có phiên bản mới trên GitHub. Từ v1.2 có thể tự cài bản mới, và luôn hỏi bạn trước

## Giới hạn

- Chỉ sắp xếp được cửa sổ của chương trình chạy với quyền quản trị khi WindowsGrid cũng chạy với quyền đó.
- Lưới chỉ hoạt động khi kéo cửa sổ bằng nút chuột trái, không hỗ trợ lệnh *Move* bằng bàn phím trong menu hệ
  thống của cửa sổ.

## Cập nhật

Từ v1.2, WindowsGrid có thể tự cập nhật. Bản 1.0 và 1.1 chỉ mở được trang tải về, nên bạn cần tự thay tệp chương
trình một lần.

1. Chọn *Kiểm tra bản mới* trong menu của biểu tượng ở khay hệ thống, hoặc nhấp vào thông báo.
2. Chọn *Cập nhật ngay*. WindowsGrid tải bản mới về và so với mã kiểm tra SHA-256 mà GitHub công bố.
3. Bản mới khởi động và thay thế bản cũ. Nếu bản mới không chạy được, bản cũ sẽ được khôi phục.

Cài đặt của bạn được giữ nguyên. Bản cũ nằm cạnh chương trình với tên `WindowsGrid.exe.old` cho đến lần khởi động
kế tiếp. Mã kiểm tra giúp phát hiện tệp tải về bị hỏng, nhưng không chứng minh ai đã tạo ra tệp, vì chương trình
chưa có chữ ký số. Nếu thư mục chứa chương trình không cho ghi, WindowsGrid sẽ mở trang tải về để bạn tự tải.

## Quyền riêng tư

WindowsGrid theo dõi chuột và bàn phím ở mức hệ thống để nhận ra thao tác. Dữ liệu này không được lưu lại hay gửi
đi đâu. Để đưa cửa sổ về kích thước ban đầu, WindowsGrid lưu đường dẫn của các ứng dụng cùng kích thước và vị trí
cửa sổ của chúng trong tệp `original-sizes.json` cạnh tệp cài đặt. Bố cục đã lưu nằm trong `layouts.json` ở cùng thư mục,
và chỉ chứa tiêu đề cửa sổ khi một ứng dụng có nhiều cửa sổ trong bố cục; tiêu đề được mã hóa theo tài khoản
Windows của bạn. Các tệp này không rời khỏi máy của bạn. Chỉ có hai loại kết nối mạng: kiểm tra bản mới tại `api.github.com`, có thể tắt, và tải bản mới từ `github.com` khi bạn yêu cầu.

## Đóng góp

Bạn có thể [báo lỗi hoặc góp ý](https://github.com/Corgei/WindowsGrid/issues/new/choose) bằng tiếng Việt hoặc
tiếng Anh. Khi gửi thay đổi mã nguồn, vui lòng dùng tiếng Anh. Xem
[CONTRIBUTING.md](CONTRIBUTING.md). Cách biên dịch chương trình có trong [README tiếng Anh](README.md#build).
Nếu có câu hỏi hoặc góp ý chung, vui lòng dùng mục
[Discussions](https://github.com/Corgei/WindowsGrid/discussions).

## Ủng hộ dự án

WindowsGrid miễn phí. Nếu thấy hữu ích, bạn có thể ủng hộ dự án
[qua PayPal](https://paypal.me/Corgei).

## Lời cảm ơn

Cảm ơn Joshua Wilding, tác giả của WindowGrid, người đã giới thiệu cách sắp xếp cửa sổ này.

## Giấy phép

Bản quyền (C) 2026 Corgei và những người đóng góp.

WindowsGrid là phần mềm tự do theo [Giấy phép Công cộng GNU phiên bản 3.0](LICENSE).
