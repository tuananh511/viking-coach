# Nhật ký thay đổi

Phiên bản theo [SemVer](https://semver.org/lang/vi/).

## 0.7.2 - 2026-12-30

Sửa tụt FPS và khựng sau khi vào thế giới, theo phản hồi khi chơi 0.7.1.

- Đọc món đồ, công thức và bếp rải ra nhiều khung hình thay vì dồn vào một. Chết rồi hồi sinh không phải đọc lại.
- Tính đồ nên chế và món nên nấu ở luồng nền, và chỉ khi có gì đó thay đổi. Kết quả gợi ý không đổi.
- Nhớ lại class và thành viên đã tìm được của game thay vì tìm lại ở mỗi lần đọc.
- Bảng chỉ vẽ một lượt mỗi khung hình, nhớ kích thước chữ, bỏ bóng chữ khi nền đủ đậm.
- Ghi nhật ký và kho nhà ở luồng nền.
- Trở lại phông Segoe UI. Bỏ hai phông đi kèm và phần tự dựng chữ.
- Log có dòng `Cost per frame` sau hai phút chơi, cho biết mod chiếm bao nhiêu thời gian mỗi khung hình.

## 0.7.1 - 2026-12-29

Sửa theo log và dữ liệu lấy từ game 1.0.21 thật.

- Hai phông đi kèm nay hiện đúng. Unity trong game không nạp được phông từ file, nên mod tự dựng chữ (`TrueType.cs`, `TextPainter.cs`).
- Không còn khuyên ăn thịt sống, bột bánh hay bánh chưa nướng.
- Gậy phép so theo bậc thay vì sát thương từng viên đạn.
- Lối phép khi nhóm chưa tới Mistlands: chọn giáp như lối cân bằng.
- Món cần vật liệu mod chưa rõ nguồn thì chỉ gợi ý sau khi người chơi đã nhặt được vật liệu đó.
- Bổ sung vật liệu còn thiếu. Lệnh soi dữ liệu in thêm đồ nên chế ở từng vùng.

## 0.7.0 - 2026-12-29

Chưa chạy thử trong game.

- Bảng mới **Bếp**: món nên nấu cho bản thân và cả nhóm theo tiến trình hiện tại, thiếu gì, kiếm ở đâu, cần trồng thêm bao nhiêu. Không gọi AI.
- Lối chơi **Nông dân**, nút chỉnh số người và số bữa trong màn Khung gợi ý.
- Dữ liệu gốc của mod là Valheim 1.0.21. Phiên bản khác thì mod báo và nhắc cập nhật.
- Mod xuất dữ liệu của bản game đang chạy ra `gamedata-<phiên bản>.json`, kèm lệnh soi bảng viết tay.

## 0.6.0 - 2026-12-29

Chưa chạy thử trong game.

- Bảng mới **Chế đồ tiếp theo**: món nên chế hoặc nâng, còn thiếu gì, làm ở bàn nào. Tính trên máy từ công thức của game, tiến trình boss của thế giới và đồ trong rương quanh giường.
- Báo khi vùng nhóm đang nhắm tới cần loại kháng bạn chưa có.
- Chọn nhanh lối chơi trong màn Khung gợi ý, không cần AI.
- Đang chuyển lối chơi mà chưa có vũ khí mới thì không còn báo "chơi lệch". Đổi lối chơi thì AI được nhắc dọn nhắc nhở và đồ nhắm tới cũ.
- AI có công cụ `plan_gear`, chỉ chọn trong danh sách đã tính sẵn. Dữ liệu gửi đi có thêm boss đã hạ và vật liệu trong rương nhà, nên mod hỏi lại sự đồng ý.
- Game khác phiên bản đã kiểm tra thì bảng chế đồ và log báo rõ phần nào có thể sai.
- Chạm giới hạn lượt gọi theo phút thì chat tự chờ rồi gửi tiếp, không mất câu hỏi.
- OpenRouter: công tắc "Chỉ dùng nơi không lưu log" (`zdr`). Model từng bị chặn vì điều khoản dữ liệu thì ẩn khỏi danh sách tới hết tháng.

## 0.5.0 - 2026-12-28

- Báo lỗi AI nói ngắn gọn lý do và việc cần làm, kèm nút bấm ngay tại chỗ: Nhập lại key, Chọn model khác, Thử lại, Đổi AI.
- Danh sách model chỉ còn model miễn phí. Gõ tay tên khác thì có cảnh báo có thể mất tiền.
- Cuộn danh sách dài bằng lăn chuột, kéo thanh cuộn, nút Trước/Sau hoặc PgUp/PgDn. Lăn chuột đọc thêm từ `ZInput` của game.
- Hướng dẫn cài BepInEx và mod từng bước: `docs/INSTALL.md`. Bản phát hành có thêm `VikingCoach-manual.zip`, giải nén thẳng vào thư mục game.

## 0.4.2 - 2026-12-28

Sửa theo ảnh chụp trong game đầu tiên.

- Xem model của Google AI Studio không còn báo lỗi 404: dùng địa chỉ danh sách gốc của Gemini. Chưa có key thì hiện các model miễn phí đã biết; tải lỗi thì nói đúng lý do máy chủ đưa ra.
- Danh sách model đánh dấu "miễn phí", xếp lên đầu và lăn chuột được.
- Model mặc định của Gemini đổi sang `gemini-3.5-flash-lite`, vì `gemini-3.5-flash` đã ngừng.
- Màu chữ đúng trong game: bù phần Unity làm tối chữ ở không gian màu Linear.
- Kiểm tra phông đi kèm bằng cách dựng thử chữ thật, log ghi rõ kết quả.

## 0.4.1 - 2026-12-28

- Sửa lỗi F8 và F9 không hiện con trỏ chuột trong game. Bản vá trước được gắn sau khi game đã biên dịch chỗ gọi, nên không có tác dụng; nay gắn ngay lúc khởi động, vá đúng nơi game khóa chuột và có đường dự phòng.
- Khi mở F9 hoặc F8, nhân vật không nhận phím di chuyển, đánh, mở túi đồ.
- Log có dòng `Cursor check` ở lần mở đầu tiên để chẩn đoán.

## 0.4.0 - 2026-12-28

Đổi hướng phần AI: từ hỏi đáp sang chỉnh khung gợi ý. Chưa chạy thử trong game, chưa gọi thử máy chủ AI thật.

- Hồ sơ lối chơi: mục tiêu, kiểu đồ ăn, vũ khí chính, đồ nhắm tới, ngưỡng báo máu, luật được tắt, tối đa 8 nhắc riêng có điều kiện. Khung gợi ý kết hợp hồ sơ này với các luật có sẵn và chạy không cần AI.
- AI thấy thêm thói quen chơi thật và những gì khung đang nhắc.
- Thẻ thay đổi trong chat, nút Hoàn tác, màn "Khung gợi ý" để xem, xóa từng nhắc riêng hoặc về mặc định.
- Khung tự mời chỉnh lại khi cách chơi lệch hẳn lối chơi đã đặt.
- Thêm Cloudflare, Mistral, Z.ai.
- Nhật ký mẫu có thêm trường `skill`.

## 0.3.0 - 2026-12-28

Thêm chat AI trong game. Chưa chạy thử trong game, chưa gọi thử máy chủ AI thật.

- F9 mở chat. Agent xem trạng thái, lịch sử chết, tra chỉ số món đồ trong game, so sánh bộ đồ, ghi nhớ mục tiêu lối chơi.
- Hỗ trợ Groq, OpenRouter, Google AI Studio, NVIDIA NIM, Ollama và địa chỉ tự chọn. Nhãn cho biết bên nào dùng dữ liệu để train; phải đồng ý trước khi gửi.
- Khi chat hoặc chỉnh vị trí, con trỏ tự hiện và game không nhận phím.
- Sửa lỗi build với .NET SDK 10: ghim C# 12 và gọi rõ `Enumerable.Reverse`.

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
