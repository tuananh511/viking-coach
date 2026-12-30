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
| `src/Plugin/Advisor.cs` | Một lượt gợi ý chế đồ và nấu ăn: đọc game từng phần trên luồng chính, tính ở luồng nền | Unity |
| `src/Plugin/CostMeter.cs` | Đo thời gian mod chiếm mỗi khung hình, ghi một dòng log | Không |
| `src/Plugin/InputBlock.cs` | Chặn phím game khi đang gõ | Harmony |
| `stubs/` | Unity và Valheim giả: để biên dịch và để chạy mô phỏng. Không bao giờ cài vào game | |
| `tests/` | Test runner cho Core | .NET 8 |
| `tools/sim/` | Chạy DLL thật với `stubs/`: kiểm tra nhanh và dựng `docs/demo.gif` | .NET 8; riêng GIF cần Python, Playwright, ffmpeg |
| `dashboard/index.html` | Xem lại nhật ký, một file, không thư viện | Trình duyệt |

`VikingCoach.csproj` nhúng thẳng mã `src/Core` nên người dùng chỉ cài một DLL. `tests` cũng nhúng cùng mã đó, còn `tools/sim` nạp DLL đã build.

## Nhịp chạy

| Chu kỳ | Việc |
|---|---|
| Mỗi khung hình | Phím tắt, kéo bảng, vẽ; `Advisor` làm tiếp phần việc dở, tối đa 0,7 ms (2 ms khi đang đọc công thức) |
| 0,1 giây | Máu, thể lực, eitr, trạng thái chết; dựng lại nội dung bảng nếu số hiển thị vừa đổi |
| `RefreshSeconds` (1 giây) | Đọc hết túi đồ, đồ ăn, hiệu ứng, skill; tính lại gợi ý |
| `SampleSeconds` (10 giây) | Ghi một mẫu vào nhật ký, ở luồng nền |
| 10 giây | Đọc tiến trình; tính lại gợi ý chế đồ và nấu ăn ở luồng nền nếu có gì đổi |
| 30 giây, khi gần giường | Đếm đồ trong rương |
| Một lần cho mỗi `ObjectDB` | Đọc món đồ, công thức, bếp. Không đọc lại khi hồi sinh |

## Những chỗ dễ sửa hỏng

- **Việc nặng phải đi qua `Advisor`.** Đo trên Mono với dữ liệu 1.0.21: trước 0.7.2 lượt đầu mất khoảng 430 ms trong một khung hình, rồi 146 ms mỗi 10 giây; nay khung hình tệ nhất là 9 ms lúc tải và dưới 1 ms khi chơi. Thêm việc mới thì chia bằng `yield return null`, hoặc `yield return Task.Run(...)` nếu không đụng tới game.
- **Luồng nền không được đọc object của game**, và luồng chính không được sửa dữ liệu đã đưa cho luồng nền. Cờ `Known` của `CatalogItem` chỉ sửa ở đầu lượt, khi chắc chắn không có tác vụ nào đang chạy. Hồ sơ lối chơi luôn được thay bằng bản mới chứ không sửa tại chỗ.
- **`OnGUI` chạy nhiều lượt mỗi khung hình.** HUD chỉ vẽ ở lượt `Repaint`; `useGUILayout` đã tắt nên không dùng được `GUILayout` hay `GUI.Window`.
- **Đo chữ qua `Ui.Width`, `Ui.Height`** để dùng kết quả đã nhớ, đừng gọi thẳng `CalcSize`, `CalcHeight`.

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
