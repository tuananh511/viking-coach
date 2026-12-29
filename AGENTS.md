# Hướng dẫn cho người (hoặc AI) tiếp quản repo

Đọc theo thứ tự: file này, `PROGRESS.md`, `docs/ARCHITECTURE.md`. Ba file là đủ để bắt đầu; các tài liệu khác mở khi cần.

## Dự án là gì

Mod BepInEx cho Valheim (C#), chạy phía client trên server chung mà người dùng không làm chủ. Mục tiêu ban đầu, theo thứ tự ưu tiên:

1. Đọc nhân vật theo thời gian thực: máu, đồ mặc, túi đồ, đồ ăn, số lần chết.
2. HUD nổi khi đang chơi, từng bảng tự kéo đi chỗ khác khi bị che.
3. Phân tích xu hướng chơi, gợi ý build và ăn uống.
4. Khung gợi ý là chính. Chat với AI chỉ để thỉnh thoảng chỉnh lại khung khi nó lệch: AI hiểu lối chơi, khung kết hợp luật có sẵn với dữ liệu mới đó. **Đây không phải công cụ hỏi đáp.** Dùng API miễn phí của chính người dùng và nói rõ dữ liệu có bị train hay không.
5. Repo công khai, ai clone về cũng làm tiếp được mà không cần hỏi lại.

## Kiểm tra trước khi sửa

```sh
dotnet run --project tests            # phải "đạt" hết
dotnet build src/Plugin -c Release    # phải 0 lỗi, 0 cảnh báo
dotnet run --project tools/sim        # chạy DLL với Unity giả lập, phải "đạt"; build plugin trước
```

## Nguyên tắc bắt buộc

- **Chỉ đọc.** Không ghi field game, không gọi hàm làm đổi trạng thái, không gửi RPC. Đây là lời hứa với người chơi và admin server.
- **Mạng chỉ nằm trong `src/Plugin/AiClient.cs`**, chỉ gửi khi người chơi đã đồng ý với bên đang chọn và bấm gửi. Không tự động gửi, không thống kê, không kiểm tra cập nhật.
- **Điều khoản dữ liệu là lời hứa.** Sửa `Providers.cs` thì phải đọc trang gốc, đổi `Checked` và cập nhật `docs/AI_PROVIDERS.md`. Không chắc thì ghi là không chắc.
- **Khung gợi ý phải chạy được khi không có AI.** AI chỉ tác động qua `CoachProfile.Apply`, nơi mọi giá trị bị kiểm tra. Không gọi AI theo chu kỳ hay cho từng gợi ý.
- **Cảnh báo nguy hiểm không tắt được**: máu thấp, lạnh cóng, trúng độc.
- **Danh sách thay đổi do mã viết ra**, không lấy theo lời AI kể.
- **Agent không được tự tính hay nhớ chỉ số.** Số liệu phải đến từ `Catalog`. Công cụ mới cho agent chỉ được đọc.
- **API key** không được vào log, thông báo lỗi, file cấu hình hay test.
- **Harmony chỉ dùng trong `InputBlock.cs`**, để chặn phím khi đang gõ.
- **Không ghi dữ liệu định danh** vào nhật ký, tài liệu, test hay commit: tên nhân vật, tên người chơi khác, server, IP, tọa độ, Steam ID, đường dẫn máy cá nhân.
- **Không đưa file game** (`assembly_*.dll`, mã dịch ngược, hình ảnh, âm thanh) vào repo.
- Tên class/field Valheim chỉ xuất hiện trong `src/Core/GameReader.cs`, trừ việc gỡ Unity object ở plugin.
- `src/Core` không tham chiếu Unity hay BepInEx, để test chạy được không cần game.
- Không nhúng cứng chỉ số món ăn hay trang bị: đọc từ game lúc chạy.

## Việc thường gặp

| Muốn | Làm |
|---|---|
| Thêm gợi ý | Thêm khóa `tip.*` vào `src/Core/Text.cs` (đủ vi, en), thêm luật vào `Coach.cs`, thêm test |
| Thêm dòng vào bảng | Sửa `PanelBuilder` trong `Panels.cs` |
| Sửa giao diện | Sửa `src/Plugin/Hud.cs`, rồi `python tools/sim/render.py <thư mục>` để xuất vài ảnh PNG và **nhìn bằng mắt** |
| Cho AI tắt được một luật mới | Thêm vào `CoachProfile.Mutable`, chuỗi `mute.*`, và danh sách enum trong `Agent.ToolSchema` |
| Thêm điều kiện cho nhắc riêng | `Reminder` trong `Profile.cs`: field, `Matches`, `From`, `ToJson`, `When`, rồi `ToolSchema` |
| Thêm bảng mới | Thêm id vào `PanelBuilder.Ids`, `Build`, `PanelLayout.Defaults` và khóa `panel.<id>` |
| Đọc thêm dữ liệu game | Thêm vào `stubs/assembly_valheim/FakeGame.cs` trước, rồi `GameReader.cs`, rồi `docs/VALHEIM_API.md` |
| Game lên bản lớn | Tra lại bảng trong `Knowledge.cs` theo `docs/KNOWLEDGE.md`, rồi mới tăng `Knowledge.GameVersion` |
| Gợi ý món ăn sai | Như dòng dưới, với `MealPlanner.cs` |
| Gợi ý chế đồ sai | Đọc `docs/KNOWLEDGE.md`. Sửa `Knowledge.cs` hoặc `GearPlanner.cs`, không chép chỉ số món đồ vào mã |
| Thêm bên AI | Thêm vào `Providers.cs` (chuẩn OpenAI chat completions) và `docs/AI_PROVIDERS.md` |
| Thêm công cụ cho agent | `Agent.cs`: khai báo trong `ToolSchema`, xử lý trong `Run`, thêm test với `FakeTools` |
| Đổi dữ liệu gửi cho AI | `Brief.cs`, tăng `AiStore.DataVersion` để hỏi lại đồng ý, chuỗi `ai.sent` trong `Text.cs`, `docs/AI_PROVIDERS.md`, mục quyền riêng tư README |
| Đổi định dạng nhật ký | Tăng `SessionLog.SchemaVersion`, sửa `docs/DATA_FORMAT.md` và `dashboard/index.html` |
| Dựng lại GIF | Có ffmpeg, `pip install playwright`, `playwright install chromium`, chạy `python tools/sim/render.py` |
| Dùng thêm Unity API | Thêm vào `stubs/` đúng chữ ký và đúng module của Unity 6000.0, kèm phần thân chạy được để `tools/sim` dùng |

## Phát hành và đóng gói

Theo [docs/RELEASING.md](docs/RELEASING.md). DLL do GitHub Actions build, không commit vào repo.

Đóng gói mã nguồn để chuyển sang phiên làm việc khác: `git archive --format=zip -o viking-coach.zip HEAD` (chỉ gồm file đã commit, không lẫn file riêng tư).

## Khi kết thúc một phiên làm việc

Cập nhật `PROGRESS.md`: việc đã xong, điều đã **kiểm chứng** (bằng cách nào) và điều mới chỉ **suy đoán**. Không ghi "chạy được trong game" nếu chưa ai chạy.
