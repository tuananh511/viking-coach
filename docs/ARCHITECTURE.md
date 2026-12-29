# Kiến trúc

```
KHUNG GỢI Ý (luôn chạy, không cần mạng)

Valheim ──reflection──> GameReader ──> PlayerSnapshot ──┬─> SessionTracker ──> SessionLog (.jsonl) ──> lịch sử chết, Habits
                                                        └─> Coach.Evaluate ──> Tip ──> PanelBuilder ──> Hud
                                                              ^      ^
                                      luật có sẵn trong mã ───┘      └─── CoachProfile (profile.json)
                                                                              ^
CHỈNH LỐI CHƠI (chỉ khi người chơi mở F9)                                     │ Apply: kiểm tra từng giá trị
                                                                              │
Người chơi ──> ChatWindow ──> Agent ──> AiClient ──> API đã chọn ──> update_coach
                                └─ công cụ chỉ đọc: Catalog (ObjectDB), Brief, lịch sử chết
```

| Đường dẫn | Vai trò | Phụ thuộc |
|---|---|---|
| `src/Core/GameReader.cs` | Nơi duy nhất biết tên thành viên của Valheim | Reflection |
| `src/Core/Models.cs` | Kiểu dữ liệu chung | Không |
| `src/Core/Coach.cs`, `FoodPlanner.cs` | Luật gợi ý, hàm thuần | Không |
| `src/Core/Session.cs` | Phát hiện chết, thống kê phiên, nhật ký | File hệ thống |
| `src/Core/Panels.cs` | Nội dung bảng và phép tính vị trí | Không |
| `src/Core/Profile.cs` | `CoachProfile` (cầu nối giữa AI và khung), `Reminder`, `Habits` | Không |
| `src/Core/Ai/Agent.cs` | Vòng suy luận: lời nhắc, công cụ, lỗi. Không biết gì về mạng | Không |
| `src/Core/Ai/Catalog.cs` | Tra cứu và cộng chỉ số món đồ | Không |
| `src/Core/Ai/Brief.cs` | Toàn bộ dữ liệu chơi được phép gửi đi | Không |
| `src/Core/Ai/Providers.cs` | Các bên AI và điều khoản dữ liệu | Không |
| `src/Core/Ai/MiniJson.cs` | JSON | Không |
| `src/Core/Text.cs` | Chuỗi vi/en | Không |
| `src/Plugin/Plugin.cs` | Cấu hình, phím tắt, nhịp đọc | BepInEx, Unity |
| `src/Plugin/Hud.cs` | Vẽ, kéo thả, toàn bộ kích thước và màu | BepInEx, Unity |
| `src/Plugin/Ui.cs` | Màu, kiểu chữ, hình cơ bản dùng chung | Unity |
| `src/Plugin/ChatWindow.cs` | Cửa sổ chỉnh lối chơi: chọn AI, trò chuyện, xem khung đang theo gì | BepInEx, Unity |
| `src/Plugin/AiClient.cs` | Gọi HTTP trên luồng phụ. Nơi duy nhất dùng mạng | .NET |
| `src/Plugin/AiStore.cs` | Key, sự đồng ý, hồ sơ lối chơi | File hệ thống |
| `src/Core/Knowledge.cs`, `World.cs`, `GearPlanner.cs`, `MealPlanner.cs`, `GameData.cs` | Gợi ý chế đồ và nấu ăn, xuất dữ liệu game: bảng kiến thức, công thức và tiến trình, chấm điểm. Xem `docs/KNOWLEDGE.md` | Không |
| `src/Core/TrueType.cs`, `src/Plugin/TextPainter.cs`, `HudFonts.cs` | Đọc file phông, dựng chữ thành ảnh, giữ lại dùng tiếp. Mọi chữ đi qua `Ui.Label` hoặc `Ui.Plain`, đo bằng `Ui.Width`, `Ui.Height` | Unity (trừ `TrueType`) |
| `src/Plugin/InputBlock.cs` | Chặn phím game khi đang gõ | Harmony |
| `src/Plugin/HudFonts.cs`, `Fonts/` | Phông và giấy phép OFL, nhúng trong DLL. Chỉ ô nhập và chữ phông không có (Trung, Nhật...) dùng phông hệ thống | Unity |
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

- **Trường không gửi trong `update_coach` thì giữ nguyên, trường có gửi thì thay cả danh sách.** Đừng đổi thành cộng dồn: AI sẽ không xóa được gì.
- **`Habits` có hai bản**: toàn bộ (gửi cho AI) và từ lần chỉnh gần nhất (để phát hiện lệch). Trộn lẫn thì vừa chỉnh xong sẽ bị báo lệch ngay.
- **Màu chữ phải qua `Ui.TextColor`.** Valheim dùng không gian màu Linear; Unity làm tối màu chữ IMGUI nhưng không làm tối `DrawTexture`. Mô phỏng chạy ở Gamma nên không thấy lỗi này.
- **Mọi bản vá Harmony phải gắn trong `Awake`.** Mono nhúng thẳng các hàm ngắn vào nơi gọi, vá muộn sẽ không báo lỗi mà cũng không có tác dụng.
- **Đọc game chỉ được làm trên luồng chính.** `AiClient` chạy luồng phụ và chỉ trả chuỗi; công cụ của agent chạy trong `ChatWindow.Tick`, tức luồng chính.
- **Gửi lại `tool_calls` nguyên văn.** Gemini kèm chữ ký phải trả lại đúng; Groq thì từ chối trường lạ khác trong tin nhắn, nên các trường còn lại phải bỏ.
- **Lúc chết, game dọn đồ và đồ ăn ngay.** `SessionTracker` vì vậy dùng ảnh chụp cuối khi còn sống. Đừng đọc lại từ player đã chết.
- **Máu tối đa tụt khi món ăn hết hạn** kéo theo máu hiện tại. Trường hợp này không được tính là sát thương.
- **Object Unity đã hủy không phải `null` của C#.** `GameReader` nhận hàm `alive` từ plugin để kiểm tra.
- **Hiệu ứng "poison" và "poisonresist"** cùng chứa chữ "poison". Luôn dùng `Coach.Has`.
- **Vị trí** lưu là tỉ lệ của khoảng trống, không phải của màn hình. Chiều dọc trừ một chiều cao cố định (`AnchorH`) chứ không phải chiều cao thật, nếu không bảng Gợi ý sẽ nhảy mỗi khi số dòng đổi.
- **Mọi tọa độ vẽ phải qua `Px`.** Chữ IMGUI đặt lệch nửa pixel sẽ nhòe.
- **`Sprite.textureRect` có thể văng lỗi.** Kết quả được nhớ trong `IconUv` để không văng lại mỗi khung hình.
- **Khi kéo**, `SaveOnConfigSet` bị tắt để không ghi file mỗi khung hình, thoát chế độ chỉnh mới lưu.
