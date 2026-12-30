# Tiến độ

Cập nhật: 2026-12-30. Phiên bản: 0.7.2. Game mục tiêu: Valheim 1.0.21 (Unity 6000.0), PC, BepInEx 5.

## Tình trạng một câu

Mã đã đủ tính năng cho bản đầu và qua test tự động. **Bước tiếp theo bắt buộc là chạy trong game** theo `docs/TESTING_INGAME.md`.

## Đã kiểm chứng

| Điều | Bằng cách nào |
|---|---|
| Plugin build 0 lỗi, 0 cảnh báo | `dotnet build`, với BepInEx.dll 5.4.23.6 thật và stub Unity trong `stubs/` |
| Luật gợi ý, chọn đồ ăn, phát hiện chết, đọc/ghi nhật ký, tính vị trí bảng | Các test trong `tests/` |
| `GameReader` đọc đúng khi API có dạng như dự kiến, và không văng lỗi khi thiếu | Test với `stubs/assembly_valheim/FakeGame.cs`, là bản giả tự viết |
| DLL thật chạy trọn vòng: nạp, vẽ, F8, kéo chuột, phím mũi tên, ẩn bảng, lưu cấu hình, ghi lần chết; bảng không đè nhau ở 720p, 1080p, 1440p, 3440x1440 | `dotnet run --project tools/sim`, với Unity và game **giả lập**. Không thay được việc thử trong game |
| Chat AI trọn luồng: chọn bên, đồng ý, nhập key, tải model, hỏi, tra công cụ, trả lời, báo lỗi | `tools/sim` với máy chủ AI **giả** trên localhost, qua đúng mã mạng của mod |
| Chặn phím và thả chuột bằng Harmony | Chạy trên Mono 6.8 với class game giả, gọi trực tiếp (không qua reflection) trước và sau khi bật. Không chạy được trên .NET 8 nên `tools/sim` bỏ qua phần này |
| Điều khoản dữ liệu của các bên AI | Đọc trang gốc ngày 2026-12-28, xem `docs/AI_PROVIDERS.md` |
| Giao diện HUD | Xem ảnh dựng từ lệnh vẽ thật của `Hud.cs`. Cách khử răng cưa của Unity có thể khác đôi chút |
| Tên thành viên Valheim | Đối chiếu mã nguồn các mod đã cập nhật sau bản 1.0, chi tiết trong `docs/VALHEIM_API.md` |
| Trang xem lại | Mở bằng Chromium với dữ liệu mẫu, khổ rộng và khổ điện thoại |

| Tốc độ: khung hình tệ nhất 9 ms lúc tải, dưới 1 ms khi chơi | Chạy `Advisor` thật trên Mono 6.8 với 898 món, 428 công thức của 1.0.21, 4000 prefab, 80 rương giả. Không tính phần vẽ và phần bên trong Unity |
| Gợi ý không đổi sau khi tối ưu ở 0.7.2 | So kết quả trước và sau với dữ liệu 1.0.21, 8 vùng, 3 lối chơi: giống hệt |
| Gợi ý chế đồ ra món hợp lý | Chạy với 306 công thức thật của bản 1.0.7 (danh sách của Jotunn), 7 giai đoạn, 4 lối chơi. Tốc độ và hồi eitr là số xấp xỉ |
| Món ăn được chọn hợp lý | 170 công thức thật (1.0.7) với chỉ số từ wiki, 8 vùng, 4 lối chơi. Đọc bằng mắt và so với món người chơi hay dùng |

## Chưa kiểm chứng

- [ ] **Bảng Bếp trong game thật:** đọc được lò nướng, cối xay từ `ZNetScene.m_prefabs` (log `cooking steps`), mâm tiệc có chỉ số ăn, số người online đúng.
- [x] Soi bảng viết tay bằng `gamedata-1.0.21.json` từ game thật. Đọc công thức, chỉ số, nướng, xay, ủ đều chạy trong game.
- [x] DLL nạp được trong game thật (người dùng xác nhận với 0.4.0).
- [x] `new Font(đường dẫn)` **không dùng được** trong Unity 6000.0 của game (log 0.7.0: `has False, advance 0, dynamic False`). 0.7.1 tự dựng chữ và hiện đúng, nhưng người dùng thích Segoe UI hơn nên 0.7.2 bỏ phần đó.
- [ ] Màu chữ sau khi bù Linear khớp với màu trong mã.
- [ ] Icon món đồ hiện đúng hình (sprite nằm trong ảnh gộp, vẽ theo `textureRect`). Nếu không đọc được thì ô trang bị hiện hai chữ đầu của tên.
- [x] Góc bo của `GUI.DrawTexture` hiển thị đúng (ảnh chụp 0.4.1).
- [ ] **Gọi AI thật**: chưa thử với bên nào. Cần xem HTTPS có chạy trong Mono của game không, tên model mặc định còn dùng được không, model có dùng công cụ tốt không.
- [ ] Chất lượng chỉnh khung: chưa đánh giá với model thật. Cần xem AI có hỏi quá nhiều không, nhắc riêng có đúng tình huống không, có tắt nhầm luật hữu ích không. Lời nhắc trong `Agent.SystemPrompt` nên chỉnh sau khi đọc vài chục câu trả lời.
- [x] Mở F9 thì con trỏ hiện và bấm được (ảnh chụp 0.4.1).
- [ ] F8 kéo bảng, nhân vật đứng yên khi mở F9, đóng lại thì điều khiển bình thường.
- [ ] **Bảng chế đồ trong game thật:** số công thức đọc được (log `Item catalog: ... recipes`), đếm rương đúng, `HaveCustomSpawnPoint`, `GetCustomSpawnPoint`, `GetWorldUID`, `m_knownStations` còn tồn tại.
- [ ] Máy khách nhận đủ global key từ server.
- [ ] Danh sách `endpoints/zdr` của OpenRouter tải được không cần key.
- [ ] Lăn chuột trong danh sách model và khung chat (đọc `UnityInput` rồi tới `ZInput.GetMouseScrollWheel`). Đã có nút và thanh kéo dự phòng.
- [ ] Lọc model miễn phí với dữ liệu OpenRouter thật; mới thử bằng dữ liệu mẫu theo tài liệu của họ.
- [ ] Các bước trong `docs/INSTALL.md` chưa có người mới làm theo từ đầu.
- [ ] Gõ tiếng Việt bằng Unikey/EVKey và dán key bằng Ctrl+V trong ô nhập.
- [ ] Đọc `ObjectDB`: số món hợp lý (log có dòng `Item catalog`), không khựng lâu ở câu hỏi đầu.
- [ ] Vị trí mặc định không đè HUD gốc của game ở 1080p, 1440p, màn hình siêu rộng.
- [ ] `m_lastHit` còn giữ kẻ tấn công ở thời điểm đọc. Nếu không, lần chết ghi kẻ giết "không rõ".
- [ ] `Hud.m_userHidden` còn tồn tại ở 1.0. Nếu không, HUD mod vẫn hiện khi ẩn HUD game, log có một cảnh báo.
- [ ] **FPS của 0.7.2 trong game.** 0.7.1 hay tụt FPS và khựng khoảng 2 giây sau khi vào thế giới (người dùng báo). Xem dòng `Cost per frame` trong log. Nếu phần `drawing` vẫn cao thì chuyển HUD sang uGUI.
- [ ] GitHub Actions: lần chạy đầu hỏng vì runner dùng SDK 10 với C# 14. Đã tái hiện và sửa trên máy với SDK 10; chờ lần chạy tiếp theo xác nhận. Bước tạo release khi đẩy tag chưa từng chạy.
- [ ] Hoạt động trên server có chống mod: tùy cấu hình từng server.

## Hạn chế đã biết

- Đổi nhân vật hoặc thế giới mà không tắt game thì số liệu vẫn cộng chung một phiên. Lịch sử chết cũng gộp mọi nhân vật.
- Vùng hiện bằng tên tiếng Anh gốc của game (Swamp, Mountain...).
- Gợi ý giáp chỉ so chỉ số giáp, chưa tính hiệu ứng bộ và kháng sát thương.
- Gợi ý vũ khí chỉ so cấp skill, chưa so sát thương.
- Chỉ đọc rương quanh giường, và chỉ khi đang ở nhà. Giới hạn khác của phần chế đồ: `docs/KNOWLEDGE.md`.
- Trang bị đang dùng ở slot do mod khác thêm chỉ hiện nếu mod đó vẫn đánh dấu `m_equipped`.
- Chưa hỗ trợ tay cầm trong chế độ chỉnh vị trí.

## Việc tiếp theo, theo thứ tự

1. **Thử trong game**, sửa những gì vỡ, đánh dấu danh sách trên.
2. Thay GIF mô phỏng bằng GIF quay thật. Che tên nhân vật, tên server, khung chat trước khi đăng.
3. Tách phiên và lịch sử chết theo nhân vật, dùng mã băm có muối cục bộ thay cho tên.
4. Tự tổng kết mỗi ngày (bản sau): tắt sẵn, hỏi đồng ý riêng, chỉ tính dữ liệu sau lần đổi lối chơi gần nhất, không đề xuất đổi mục tiêu người chơi đã nói, người chơi bấm đồng ý thì khung mới đổi.
5. Dịch tên vùng.
6. Đóng gói cho Thunderstore: `manifest.json`, `icon.png` 256x256.
7. Cho agent biết điểm yếu của quái và nguyên liệu công thức (`ObjectDB.m_recipes`), để gợi ý theo vùng và theo độ khó kiếm đồ.
8. Hồ sơ lối chơi riêng cho từng nhân vật (đi cùng việc 3).

## Quyết định đã chốt

| Quyết định | Vì sao |
|---|---|
| Mod chạy trong game, không đọc bộ nhớ từ ngoài hay đọc file save | Có dữ liệu trực tiếp; file save chỉ ghi định kỳ và đọc bộ nhớ ngoài rất dễ hỏng |
| Chỉ client, không cần server cài | Người dùng là khách trên server chung |
| Truy cập Valheim bằng reflection | Build không cần file game, và game đổi API thì chỉ mất phần dữ liệu đó. Cái giá là trình biên dịch không bắt lỗi gõ sai tên |
| Chỉ dùng Harmony để chặn phím và thả chuột, vá ngay trong `Awake` | Đọc dữ liệu theo chu kỳ là đủ. Vá muộn thì vô hiệu vì Mono nhúng thẳng hàm ngắn vào nơi gọi |
| Agent tự viết, gọi công cụ, không nhúng kiến thức Valheim | Model nhớ sai số liệu và không biết đồ mới của 1.0. Đọc `ObjectDB` luôn đúng bản đang chạy |
| AI sinh ra hồ sơ và luật, không sinh ra từng gợi ý | Khung phải phản ứng tức thì, chạy được khi hết hạn mức, và không gửi dữ liệu liên tục. Người dùng yêu cầu rõ: khung gợi ý là chính, chat chỉ để chỉnh khi lệch |
| Nhắc riêng dùng điều kiện có sẵn, không cho AI viết mã | Kiểm tra được, không thể làm hỏng game |
| Người dùng tự mang key | Không có máy chủ trung gian, không tốn chi phí, mỗi người tự chọn điều khoản dữ liệu |
| Không hỗ trợ model miễn phí của OpenCode | Tài liệu của họ ghi chỉ dùng được trong OpenCode; giả làm OpenCode là lách quy định |
| OpenRouter luôn gửi `data_collection: deny` | Một số model miễn phí được phép train; chặn ở từng yêu cầu chắc hơn là nhờ người dùng tự chỉnh |
| Key để ngoài thư mục config | Trình quản lý mod xuất cả config khi chia sẻ profile |
| Vẽ bằng IMGUI | Không cần asset bundle hay TextMeshPro. Đổi sang uGUI nếu FPS bị ảnh hưởng |
| Segoe UI của hệ thống, không kèm phông | Người dùng đã thử cả hai và chọn Segoe UI. Unity trong game không nạp được phông từ file, còn tự dựng chữ thì tốn thêm thời gian mỗi khi số đổi |
| Đọc game từng phần, tính ở luồng nền | Đọc và tính dồn vào một khung hình làm game đứng lại |
| Test runner tự viết, không xUnit | Repo không phụ thuộc gói NuGet nào |
