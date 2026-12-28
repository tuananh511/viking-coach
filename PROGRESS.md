# Tiến độ

Cập nhật: 2026-12-28. Phiên bản: 0.2.0. Game mục tiêu: Valheim 1.0.21 (Unity 6000.0), PC, BepInEx 5.

## Tình trạng một câu

Mã đã đủ tính năng cho bản đầu và qua test tự động. **Bước tiếp theo bắt buộc là chạy trong game** theo `docs/TESTING_INGAME.md`.

## Đã kiểm chứng

| Điều | Bằng cách nào |
|---|---|
| Plugin build 0 lỗi, 0 cảnh báo | `dotnet build`, với BepInEx.dll 5.4.23.6 thật và stub Unity trong `stubs/` |
| Luật gợi ý, chọn đồ ăn, phát hiện chết, đọc/ghi nhật ký, tính vị trí bảng | 21 test trong `tests/` |
| `GameReader` đọc đúng khi API có dạng như dự kiến, và không văng lỗi khi thiếu | Test với `stubs/assembly_valheim/FakeGame.cs`, là bản giả tự viết |
| DLL thật chạy trọn vòng: nạp, vẽ, F8, kéo chuột, phím mũi tên, ẩn bảng, lưu cấu hình, ghi lần chết; bảng không đè nhau ở 720p, 1080p, 1440p, 3440x1440 | `dotnet run --project tools/sim`, với Unity và game **giả lập**. Không thay được việc thử trong game |
| Giao diện HUD | Xem ảnh dựng từ lệnh vẽ thật của `Hud.cs`. Cách khử răng cưa của Unity có thể khác đôi chút |
| Tên thành viên Valheim | Đối chiếu mã nguồn các mod đã cập nhật sau bản 1.0, chi tiết trong `docs/VALHEIM_API.md` |
| Trang xem lại | Mở bằng Chromium với dữ liệu mẫu, khổ rộng và khổ điện thoại |

## Chưa kiểm chứng

- [ ] DLL nạp được và HUD hiện trong game thật.
- [ ] Phông đi kèm nạp được bằng `new Font(đường dẫn)` trong bản game đã build. Dự phòng tự động: Segoe UI, và log có cảnh báo `Bundled font`.
- [ ] Icon món đồ hiện đúng hình (sprite nằm trong ảnh gộp, vẽ theo `textureRect`). Nếu không đọc được thì ô trang bị hiện hai chữ đầu của tên.
- [ ] Góc bo của `GUI.DrawTexture` hiển thị đúng.
- [ ] Con trỏ chuột kéo được bảng khi mở menu Esc, và không bấm nhầm nút menu bên dưới.
- [ ] Vị trí mặc định không đè HUD gốc của game ở 1080p, 1440p, màn hình siêu rộng.
- [ ] `m_lastHit` còn giữ kẻ tấn công ở thời điểm đọc. Nếu không, lần chết ghi kẻ giết "không rõ".
- [ ] `Hud.m_userHidden` còn tồn tại ở 1.0. Nếu không, HUD mod vẫn hiện khi ẩn HUD game, log có một cảnh báo.
- [ ] Ảnh hưởng tới FPS.
- [ ] GitHub Actions: lần chạy đầu hỏng vì runner dùng SDK 10 với C# 14. Đã tái hiện và sửa trên máy với SDK 10; chờ lần chạy tiếp theo xác nhận. Bước tạo release khi đẩy tag chưa từng chạy.
- [ ] Hoạt động trên server có chống mod: tùy cấu hình từng server.

## Hạn chế đã biết

- Đổi nhân vật hoặc thế giới mà không tắt game thì số liệu vẫn cộng chung một phiên. Lịch sử chết cũng gộp mọi nhân vật.
- Vùng hiện bằng tên tiếng Anh gốc của game (Swamp, Mountain...).
- Gợi ý giáp chỉ so chỉ số giáp, chưa tính hiệu ứng bộ và kháng sát thương.
- Gợi ý vũ khí chỉ so cấp skill, chưa so sát thương.
- Không đọc đồ trong rương.
- Trang bị đang dùng ở slot do mod khác thêm chỉ hiện nếu mod đó vẫn đánh dấu `m_equipped`.
- Chưa hỗ trợ tay cầm trong chế độ chỉnh vị trí.

## Việc tiếp theo, theo thứ tự

1. **Thử trong game**, sửa những gì vỡ, đánh dấu danh sách trên.
2. Thay GIF mô phỏng bằng GIF quay thật. Che tên nhân vật, tên server, khung chat trước khi đăng.
3. Tách phiên và lịch sử chết theo nhân vật, dùng mã băm có muối cục bộ thay cho tên.
4. So sánh vũ khí theo sát thương thật, gợi ý kháng theo vùng.
5. Dịch tên vùng.
6. Đóng gói cho Thunderstore: `manifest.json`, `icon.png` 256x256.
7. Tùy chọn: dashboard trực tiếp trên màn hình thứ hai qua `localhost`, tắt sẵn. Cần xem lại nguyên tắc "không mã mạng".

## Quyết định đã chốt

| Quyết định | Vì sao |
|---|---|
| Mod chạy trong game, không đọc bộ nhớ từ ngoài hay đọc file save | Có dữ liệu trực tiếp; file save chỉ ghi định kỳ và đọc bộ nhớ ngoài rất dễ hỏng |
| Chỉ client, không cần server cài | Người dùng là khách trên server chung |
| Truy cập Valheim bằng reflection | Build không cần file game, và game đổi API thì chỉ mất phần dữ liệu đó. Cái giá là trình biên dịch không bắt lỗi gõ sai tên |
| Không dùng Harmony | Chỉ đọc theo chu kỳ là đủ, ít xung đột với mod khác |
| Vẽ bằng IMGUI | Không cần asset bundle hay TextMeshPro. Đổi sang uGUI nếu FPS bị ảnh hưởng |
| Kéo bảng khi mở menu Esc, không tự giải phóng chuột | Từ 1.0 game tự khóa chuột mỗi khung hình; can thiệp phải vá `GameCamera` |
| Nhúng phông vào DLL | Phông mặc định của Unity trông thô và phông hệ thống mỗi máy một khác. Giữ nguyên file gốc để đúng giấy phép OFL |
| Test runner tự viết, không xUnit | Repo không phụ thuộc gói NuGet nào |
