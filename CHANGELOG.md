# Nhật ký thay đổi

Phiên bản theo [SemVer](https://semver.org/lang/vi/).

## Chưa phát hành

- Sửa lỗi build với .NET SDK 10 (GitHub Actions): ghim C# 12 và gọi rõ `Enumerable.Reverse`. DLL không đổi hành vi.

## 0.2.0 - 2026-12-28

Làm lại giao diện HUD. Chưa chạy thử trong game.

- Phông đi kèm, đủ dấu tiếng Việt: Be Vietnam Pro cho nội dung, Alegreya SC cho tiêu đề. Có phông dự phòng nếu nạp hỏng.
- Chữ và icon đặt đúng pixel nên không còn nhòe, thêm bóng mờ để đọc được trên nền sáng.
- Bảng bo góc, viền mảnh, bảng màu ấm. Thông tin phụ gom lên cạnh tiêu đề nên bảng gọn hơn.
- Icon của game cho đồ ăn và trang bị. Bảng trang bị chuyển sang dạng ô.
- Gợi ý dùng chữ sáng với vạch màu theo mức gấp, thay cho cả đoạn chữ màu.
- Kéo bảng có hút lề và thẳng hàng. Mép trên của bảng không còn nhảy khi số dòng thay đổi.
- Cách tính `Y` trong cấu hình thay đổi: ai từng dùng 0.1.0 nên nhấn Home trong chế độ chỉnh để đặt lại.
- Thêm `tools/sim`: chạy DLL thật với Unity giả lập, dùng cả để kiểm tra lẫn dựng GIF.

## 0.1.0 - 2026-12-28

Bản đầu, chưa chạy thử trong game.

- HUD năm bảng: chỉ số, đồ ăn, gợi ý, trang bị, phiên chơi.
- Chế độ chỉnh vị trí: kéo chuột hoặc dùng phím, lưu theo tỉ lệ màn hình.
- Gợi ý theo tình huống, túi đồ, skill và lịch sử chết. Tiếng Việt và tiếng Anh.
- Nhật ký JSONL cục bộ và trang xem lại offline.
