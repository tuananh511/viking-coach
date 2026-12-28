# Thử trong game

Sao lưu nhân vật và thế giới trước. Thử ở thế giới riêng trên máy trước, rồi mới vào server chung.

1. **Nạp:** `BepInEx/LogOutput.log` có dòng `Viking Coach 0.5.0 loaded`. Ghi lại mọi dòng `Valheim member not available`.
2. **HUD:** vào thế giới, thấy 5 bảng. So máu, giáp, sức nặng với màn hình túi đồ của game. Kiểm tra dấu tiếng Việt, góc bo và icon. Dòng `Bundled font` trong log cho biết phông có nạp được không.
3. **Vị trí:** F8, kéo từng bảng ra bốn góc. Thử cả phím mũi tên. F8 để lưu, tắt mở game, vị trí phải còn. Đổi độ phân giải, bảng phải nằm trong màn hình.
4. **Đồ ăn:** ăn một món, thời gian phải khớp với game. Còn ô trống và trong túi có đồ ăn thì phải có gợi ý.
5. **Trang bị:** mặc, tháo, đổi vũ khí, độ bền cập nhật trong khoảng 1 giây.
6. **Chết:** để một con quái giết. Bảng phiên chơi tăng đúng 1, "lần chết cuối" đúng tên. Dòng `death` trong file `.jsonl` có đúng đồ và món ăn trước khi chết.
7. **Chết do trúng độc hoặc rơi:** xem `hitType`, `killer` ghi gì.
8. **FPS:** so khi bật và tắt bằng F7 ở cùng một chỗ.
9. **Riêng tư:** mở file `.jsonl`, chắc chắn không có tên nhân vật, tên người chơi khác hay server.
10. **Server chung:** hỏi admin rồi mới thử. Bị từ chối kết nối thì ghi lại thông báo.

## Chỉnh lối chơi bằng AI

1. F9: con trỏ hiện (log có `Cursor check: patches 4, lock None, visible True`), nhân vật không chạy khi gõ W A S D. Gõ tiếng Việt có dấu, dán key bằng Ctrl+V.
2. Chọn một bên, bấm **Xem model**. Ra danh sách nghĩa là mạng và key đều ổn. Với OpenRouter, thử cả bốn cách cuộn: lăn chuột, kéo thanh bên phải, nút Trước/Sau, PgUp/PgDn. Ghi lại cách nào không chạy.
   Dán một key sai rồi gửi câu hỏi: dòng lỗi phải nói key sai và có nút **Nhập lại key**.
3. Ghi lại khung gợi ý đang nhắc gì. Nói một lối chơi khác hẳn hiện tại. AI nên hỏi tối đa một câu rồi chỉnh.
4. Thẻ xanh **Đã chỉnh khung gợi ý** phải hiện. Đóng chat: tên lối chơi nằm cạnh tiêu đề bảng Gợi ý, gợi ý đổi theo.
5. Tạo đúng tình huống của một nhắc riêng (ví dụ để eitr cạn): nhắc phải hiện. **Ngắt mạng** rồi thử lại: vẫn phải hiện.
6. Mở lại, bấm **Hoàn tác**: khung về như cũ. Màn **Khung gợi ý**: xóa một nhắc riêng, rồi về mặc định.
7. So chỉ số AI nói với mô tả món đồ trong game.
8. Tắt mở game: lối chơi vẫn còn.
9. Đóng chat: di chuyển, đánh, mở túi đồ bình thường.

Khi báo lỗi, gửi phiên bản game, phiên bản mod và các dòng log có chữ `Viking Coach`. **Đừng đăng nguyên `LogOutput.log`** vì file này có thể chứa Steam ID, IP server và tên tài khoản máy tính.
