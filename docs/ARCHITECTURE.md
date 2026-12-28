# Kiến trúc

```
Valheim ──reflection──> GameReader ──> PlayerSnapshot ──┬─> SessionTracker ──> DeathRecord ──> SessionLog (.jsonl)
                                                        ├─> Coach + lịch sử chết ──> Tip
                                                        └─> PanelBuilder ──> Panel ──> Hud (vẽ IMGUI)
```

| Đường dẫn | Vai trò | Phụ thuộc |
|---|---|---|
| `src/Core/GameReader.cs` | Nơi duy nhất biết tên thành viên của Valheim | Reflection |
| `src/Core/Models.cs` | Kiểu dữ liệu chung | Không |
| `src/Core/Coach.cs`, `FoodPlanner.cs` | Luật gợi ý, hàm thuần | Không |
| `src/Core/Session.cs` | Phát hiện chết, thống kê phiên, nhật ký | File hệ thống |
| `src/Core/Panels.cs` | Nội dung bảng và phép tính vị trí | Không |
| `src/Core/Text.cs` | Chuỗi vi/en | Không |
| `src/Plugin/Plugin.cs` | Cấu hình, phím tắt, nhịp đọc | BepInEx, Unity |
| `src/Plugin/Hud.cs` | Vẽ, kéo thả, toàn bộ kích thước và màu | BepInEx, Unity |
| `src/Plugin/HudFonts.cs`, `Fonts/` | Phông nhúng trong DLL, chép ra `BepInEx/cache/VikingCoach` rồi nạp | Unity |
| `stubs/` | Unity và Valheim giả: để biên dịch và để chạy mô phỏng. Không bao giờ cài vào game | |
| `tests/` | Test runner cho Core | .NET 8 |
| `tools/sim/` | Chạy DLL thật với `stubs/`: kiểm tra nhanh và dựng `docs/demo.gif` | .NET 8; riêng GIF cần Python, Playwright, ffmpeg |
| `dashboard/index.html` | Xem lại nhật ký, một file, không thư viện | Trình duyệt |

`VikingCoach.csproj` nhúng thẳng mã `src/Core` nên người dùng chỉ cài một DLL. `tests` cũng nhúng cùng mã đó, còn `tools/sim` nạp DLL đã build.

## Nhịp chạy

| Chu kỳ | Việc |
|---|---|
| Mỗi khung hình | Phím tắt, kéo bảng, vẽ |
| 0,1 giây | Máu, thể lực, eitr, trạng thái chết; dựng lại nội dung bảng |
| `RefreshSeconds` (1 giây) | Đọc hết túi đồ, đồ ăn, hiệu ứng, skill; tính lại gợi ý |
| `SampleSeconds` (10 giây) | Ghi một mẫu vào nhật ký |

## Những chỗ dễ sửa hỏng

- **Lúc chết, game dọn đồ và đồ ăn ngay.** `SessionTracker` vì vậy dùng ảnh chụp cuối khi còn sống. Đừng đọc lại từ player đã chết.
- **Máu tối đa tụt khi món ăn hết hạn** kéo theo máu hiện tại. Trường hợp này không được tính là sát thương.
- **Object Unity đã hủy không phải `null` của C#.** `GameReader` nhận hàm `alive` từ plugin để kiểm tra.
- **Hiệu ứng "poison" và "poisonresist"** cùng chứa chữ "poison". Luôn dùng `Coach.Has`.
- **Vị trí** lưu là tỉ lệ của khoảng trống, không phải của màn hình. Chiều dọc trừ một chiều cao cố định (`AnchorH`) chứ không phải chiều cao thật, nếu không bảng Gợi ý sẽ nhảy mỗi khi số dòng đổi.
- **Mọi tọa độ vẽ phải qua `Px`.** Chữ IMGUI đặt lệch nửa pixel sẽ nhòe.
- **`Sprite.textureRect` có thể văng lỗi.** Kết quả được nhớ trong `IconUv` để không văng lại mỗi khung hình.
- **Khi kéo**, `SaveOnConfigSet` bị tắt để không ghi file mỗi khung hình, thoát chế độ chỉnh mới lưu.
