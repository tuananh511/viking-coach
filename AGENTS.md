# Hướng dẫn cho người (hoặc AI) tiếp quản repo

Đọc theo thứ tự: file này, `PROGRESS.md`, `docs/ARCHITECTURE.md`. Ba file là đủ để bắt đầu; các tài liệu khác mở khi cần.

## Dự án là gì

Mod BepInEx cho Valheim (C#), chạy phía client trên server chung mà người dùng không làm chủ. Mục tiêu ban đầu, theo thứ tự ưu tiên:

1. Đọc nhân vật theo thời gian thực: máu, đồ mặc, túi đồ, đồ ăn, số lần chết.
2. HUD nổi khi đang chơi, từng bảng tự kéo đi chỗ khác khi bị che.
3. Phân tích xu hướng chơi, gợi ý build và ăn uống.
4. Repo công khai, ai clone về cũng làm tiếp được mà không cần hỏi lại.

## Kiểm tra trước khi sửa

```sh
dotnet run --project tests            # phải "đạt" hết
dotnet build src/Plugin -c Release    # phải 0 lỗi, 0 cảnh báo
dotnet run --project tools/sim        # chạy DLL với Unity giả lập, phải "đạt"; build plugin trước
```

## Nguyên tắc bắt buộc

- **Chỉ đọc.** Không ghi field game, không gọi hàm làm đổi trạng thái, không gửi RPC. Đây là lời hứa với người chơi và admin server.
- **Không mã mạng.** Muốn thêm thì phải là tùy chọn tắt sẵn và sửa mục quyền riêng tư trong README.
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
| Thêm bảng mới | Thêm id vào `PanelBuilder.Ids`, `Build`, `PanelLayout.Defaults` và khóa `panel.<id>` |
| Đọc thêm dữ liệu game | Thêm vào `stubs/assembly_valheim/FakeGame.cs` trước, rồi `GameReader.cs`, rồi `docs/VALHEIM_API.md` |
| Đổi định dạng nhật ký | Tăng `SessionLog.SchemaVersion`, sửa `docs/DATA_FORMAT.md` và `dashboard/index.html` |
| Dựng lại GIF | Có ffmpeg, `pip install playwright`, `playwright install chromium`, chạy `python tools/sim/render.py` |
| Dùng thêm Unity API | Thêm vào `stubs/` đúng chữ ký và đúng module của Unity 6000.0, kèm phần thân chạy được để `tools/sim` dùng |

## Phát hành

1. Sửa phiên bản ở **hai chỗ**: `Plugin.Version` trong `src/Plugin/Plugin.cs` và `<Version>` trong `src/Plugin/VikingCoach.csproj`.
2. Cập nhật `CHANGELOG.md` và `PROGRESS.md`.
3. Đẩy tag `vX.Y.Z`. GitHub Actions build rồi tạo release kèm DLL.

Đóng gói mã nguồn để chuyển sang phiên làm việc khác: `git archive --format=zip -o viking-coach.zip HEAD` (chỉ gồm file đã commit, không lẫn file riêng tư).

## Khi kết thúc một phiên làm việc

Cập nhật `PROGRESS.md`: việc đã xong, điều đã **kiểm chứng** (bằng cách nào) và điều mới chỉ **suy đoán**. Không ghi "chạy được trong game" nếu chưa ai chạy.
