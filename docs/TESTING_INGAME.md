# Thử trong game

Sao lưu nhân vật và thế giới trước. Thử ở thế giới riêng trên máy trước, rồi mới vào server chung.

1. **Nạp:** `BepInEx/LogOutput.log` có dòng `Viking Coach 0.2.0 loaded`. Ghi lại mọi dòng `Valheim member not available`.
2. **HUD:** vào thế giới, thấy 5 bảng. So máu, giáp, sức nặng với màn hình túi đồ của game. Kiểm tra dấu tiếng Việt, góc bo và icon. Log có `Bundled font` nghĩa là đang dùng phông dự phòng.
3. **Vị trí:** F8, Esc, kéo từng bảng ra bốn góc. Thử cả phím mũi tên. F8 để lưu, tắt mở game, vị trí phải còn. Đổi độ phân giải, bảng phải nằm trong màn hình.
4. **Đồ ăn:** ăn một món, thời gian phải khớp với game. Còn ô trống và trong túi có đồ ăn thì phải có gợi ý.
5. **Trang bị:** mặc, tháo, đổi vũ khí, độ bền cập nhật trong khoảng 1 giây.
6. **Chết:** để một con quái giết. Bảng phiên chơi tăng đúng 1, "lần chết cuối" đúng tên. Dòng `death` trong file `.jsonl` có đúng đồ và món ăn trước khi chết.
7. **Chết do trúng độc hoặc rơi:** xem `hitType`, `killer` ghi gì.
8. **FPS:** so khi bật và tắt bằng F7 ở cùng một chỗ.
9. **Riêng tư:** mở file `.jsonl`, chắc chắn không có tên nhân vật, tên người chơi khác hay server.
10. **Server chung:** hỏi admin rồi mới thử. Bị từ chối kết nối thì ghi lại thông báo.

Khi báo lỗi, gửi phiên bản game, phiên bản mod và các dòng log có chữ `Viking Coach`. **Đừng đăng nguyên `LogOutput.log`** vì file này có thể chứa Steam ID, IP server và tên tài khoản máy tính.
