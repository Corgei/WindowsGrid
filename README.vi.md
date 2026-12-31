# WindowsGrid

[English](README.md) | **Tiếng Việt**

WindowsGrid giúp sắp xếp cửa sổ theo lưới bằng chuột. Chương trình được làm cho Windows 11, lấy cảm hứng từ
[WindowGrid](http://windowgrid.net/) của Joshua Wilding, có bản phát hành cuối cùng từ năm 2016.

WindowsGrid được viết độc lập, không dùng mã nguồn hay hình ảnh nào của WindowGrid, và không liên kết với
tác giả của WindowGrid hay với Microsoft.

## Tải về

Tải `WindowsGrid.exe` từ [bản phát hành mới nhất](https://github.com/Corgei/WindowsGrid/releases/latest) rồi
chạy, không cần cài đặt. Chương trình chưa có chữ ký số nên Windows SmartScreen có thể hiện cảnh báo.

## Yêu cầu hệ thống

| | Yêu cầu |
| --- | --- |
| Hệ điều hành | Windows 11, 64-bit (x64) |
| .NET | Không cần cài; tệp tải về đã có sẵn |
| Dung lượng đĩa | Khoảng 70 MB |
| Quyền | Tài khoản người dùng thường; không cần quyền quản trị |
| Thiết bị nhập | Chuột có nút trái và nút phải; có thể dùng một phím thay cho nút phải |
| Internet | Chỉ cần khi bật kiểm tra bản mới |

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

## Tính năng

- Lưới từ 1 x 1 đến 64 x 64 ô, mặc định 12 x 6, tự đổi chiều trên màn hình dọc
- Hỗ trợ nhiều màn hình với tỷ lệ hiển thị khác nhau
- Lớp phủ tùy chỉnh được màu, độ đậm và độ mờ
- Tùy chọn phím và nút chuột
- Giao diện tiếng Anh và tiếng Việt (từ v1.1), theo ngôn ngữ của Windows hoặc do bạn chọn
- Chạy ngay không cần cài; cũng có thể tự cài cho người dùng hiện tại mà không cần quyền quản trị
- Báo khi có phiên bản mới trên GitHub; không tự động tải về

## Giới hạn

- Chỉ sắp xếp được cửa sổ của chương trình chạy với quyền quản trị khi WindowsGrid cũng chạy với quyền đó.
- Lưới chỉ hoạt động khi kéo cửa sổ bằng nút chuột trái, không hỗ trợ lệnh *Move* bằng bàn phím trong menu hệ
  thống của cửa sổ.

## Quyền riêng tư

WindowsGrid theo dõi chuột và bàn phím ở mức hệ thống để nhận ra thao tác. Dữ liệu này không được lưu lại hay gửi
đi đâu. Kết nối mạng duy nhất là việc kiểm tra bản mới tại `api.github.com`, và có thể tắt.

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
