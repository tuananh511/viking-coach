# Các bên AI và dữ liệu của bạn

Đọc từ trang gốc ngày **2026-12-28**. Điều khoản có thể đổi bất cứ lúc nào, hãy mở link để xem bản mới nhất. Đây không phải tư vấn pháp lý.

## So sánh (gói miễn phí)

| Bên | Dùng để train? | Lưu lại? | Lưu ý | Nguồn |
|---|---|---|---|---|
| **Groq** | Không, trừ khi bạn cho phép | Mặc định không. Có thể giữ log tới 30 ngày để xử lý sự cố hoặc nghi lạm dụng; tắt được trong Data Controls | Từ 18 tuổi | [Hợp đồng](https://console.groq.com/docs/legal/services-agreement), [Your Data](https://console.groq.com/docs/your-data) |
| **Cloudflare** | Không | Không, chỉ giữ trong lúc trả lời | 10.000 neuron mỗi ngày. Key dán theo dạng `Account ID:API token` | [Data usage](https://developers.cloudflare.com/workers-ai/platform/data-usage/), [Giá](https://developers.cloudflare.com/workers-ai/platform/pricing/) |
| **OpenRouter** | Tùy bên chạy model, một số model miễn phí có thể. Mod gửi `data_collection: deny` trong mọi yêu cầu để loại các bên đó | Tùy bên chạy model | 20 lượt/phút, 50 lượt/ngày. Lọc như vậy có lúc không còn model nào | [Chính sách từng bên](https://openrouter.ai/docs/guides/privacy/provider-logging), [data_collection](https://openrouter.ai/docs/guides/routing/provider-selection) |
| **Google AI Studio** | **Có.** Dùng để cải thiện sản phẩm và công nghệ học máy | Có, người thật có thể đọc sau khi gỡ khỏi tài khoản | Google dặn không gửi thông tin nhạy cảm hay cá nhân. Bật thanh toán cho project thì không dùng nữa. Người dùng ở EEA, Thụy Sĩ, Anh được áp dụng điều khoản như gói trả phí. Từ 18 tuổi | [Điều khoản Gemini API](https://ai.google.dev/gemini-api/terms) |
| **NVIDIA NIM** | **Có.** Ghi lại để cải thiện sản phẩm, gồm cả model AI | Có | Chỉ dành để dùng thử, không gửi thông tin cá nhân hay bí mật | [Điều khoản dùng thử](https://assets.ngc.nvidia.com/products/api-catalog/legal/NVIDIA%20API%20Trial%20Terms%20of%20Service.pdf) |
| **Mistral** | **Có** theo mặc định ở gói miễn phí. Tắt trong Admin, Privacy, "Anonymous improvement data" | 30 ngày, để chống lạm dụng | Không công bố hạn mức | [Trợ giúp Mistral](https://help.mistral.ai/en/articles/455207-can-i-opt-out-of-my-input-or-output-data-being-used-for-training) |
| **Z.ai (GLM)** | **Chưa rõ.** Nói không train với dịch vụ API nếu chưa đồng ý, nhưng cũng giữ quyền với nội dung của người dùng cá nhân | Nói không lưu với dịch vụ API | Chỉ các model Flash miễn phí | [Điều khoản](https://docs.z.ai/legal-agreement/terms-of-use) |
| **Ollama** | Không, chạy trên máy bạn | Trên máy bạn | Tốn RAM hoặc VRAM | [Ollama](https://ollama.com) |
| **Địa chỉ khác** | Không biết, bạn tự kiểm tra | | Phải là https, hoặc http trên chính máy bạn | |

Ngại dữ liệu bị dùng để train thì chọn **Groq** hoặc **Cloudflare**, hoặc **Ollama** nếu máy đủ mạnh.

Điều khoản của Groq và Google viết cho nhà phát triển, không phải dịch vụ cho người dùng phổ thông. Bạn đăng ký và chịu trách nhiệm với key của chính mình.

### Các bên khác

Mod chỉ đưa vào danh sách những bên có gói miễn phí lâu dài, tự cấp key và công bố điều khoản dữ liệu. Những bên dưới đây không có trong danh sách chọn, nhưng bên nào tương thích OpenAI thì vẫn dùng được qua `AI / CustomUrl`.

| Bên | Lý do |
|---|---|
| Cerebras | Chỉ có 5 USD dùng thử trong 30 ngày và cần thẻ |
| SambaNova | 20 lượt mỗi ngày, không đủ cho agent tra cứu nhiều bước |
| Cohere | 1.000 lượt mỗi tháng; chưa rõ key dùng thử có bị train không |
| Ollama Cloud | Nói không lưu, không train, nhưng chưa rõ còn phần miễn phí nào |
| LM Studio, llama.cpp | Chạy trên máy bạn, đặt vào `CustomUrl`, ví dụ `http://localhost:1234/v1` |
| ChatGPT, GitHub Copilot, ClinePass, Kimi Code, Z.ai Coding Plan... | Là gói đăng ký gắn với ứng dụng của họ. Mượn đăng nhập cho ứng dụng khác dễ vi phạm điều khoản và mất tài khoản |
| OpenAI, Anthropic, xAI, DeepSeek, Together, Fireworks, Bedrock, Vertex, Azure... | Chủ yếu trả phí |
| Các cổng trung gian nhỏ (xKiro, NaraRoute, TokenRouter, OrcaRouter, LLM7...) | Chưa xác minh được họ lưu gì và chuyển dữ liệu cho ai. Hãy tự đọc điều khoản trước khi dùng |

### Vì sao không có OpenCode

[Tài liệu OpenCode](https://opencode.ai/docs/zen) ghi model chat miễn phí chỉ dùng được bên trong OpenCode, ứng dụng khác phải dùng model trả phí. Mod không giả làm OpenCode để lách. Nếu có gói trả phí, bạn đặt địa chỉ API của họ vào `AI / CustomUrl`. Dù dùng ở đâu, cũng nên biết một số model miễn phí của họ có dùng dữ liệu để cải thiện model.

## Mod gửi những gì

Chỉ khi bạn bấm gửi, và chỉ tới bên đang chọn:

- Lời bạn gõ và tối đa 10 tin gần nhất trong lần chat này.
- Chỉ số, trang bị, đồ ăn, vũ khí và giáp trong túi, hiệu ứng, skill, vùng đang đứng.
- Tóm tắt lịch sử chết. Người chơi khác chỉ ghi là "player".
- Khung gợi ý đang theo gì và đang nhắc gì.
- Món nên nấu và số người nấu cho (từ 0.7.0).
- Boss nhóm đã hạ, tối đa 20 loại vật liệu trong rương nhà và số lượng (từ 0.6.0). Không gửi vị trí nhà hay rương.
- Thói quen chơi: tỉ lệ thời gian cầm từng loại vũ khí, ở từng vùng, có đủ 3 món ăn, có Rested; giáp và máu trung bình.
- Kết quả agent tra cứu: chỉ số món đồ, chi tiết các lần chết.

**Không gửi:** tên nhân vật, tên người chơi khác, tên hay địa chỉ server, tọa độ, nội dung chat trong game, file nhật ký. Bên nhận vẫn thấy địa chỉ IP và tài khoản gắn với key, như mọi dịch vụ mạng.

Danh sách này nằm trong `src/Core/Ai/Brief.cs`.

## API key

Lưu dạng chữ thường ở `%LOCALAPPDATA%\VikingCoach\<bên>.key` (Linux: `~/.local/share/VikingCoach`). Ai đọc được tài khoản máy bạn thì đọc được key, nên hãy tạo key riêng cho mod và xóa trên trang của họ khi không dùng. Không muốn lưu ra đĩa thì đặt biến môi trường, ví dụ `VIKINGCOACH_GROQ_KEY`.

## Agent hoạt động ra sao

1. Mod gửi câu hỏi kèm bản tóm tắt nhân vật.
2. Model yêu cầu công cụ; mod chạy trên máy bạn và gửi kết quả lại. Tối đa 5 vòng, nên một câu hỏi có thể tốn 2 tới 6 lượt trong hạn mức miễn phí.
3. Model gọi `update_coach` để chỉnh khung, rồi trả lời ngắn.
4. Đóng chat là xong. Khung gợi ý chạy bằng luật trên máy bạn, **không gọi AI**.

| Công cụ | Việc |
|---|---|
| `search_items` | Tra chỉ số thật của món đồ trong bản game đang chạy, kèm việc bạn đã mở khóa chưa |
| `evaluate_loadout` | Cộng giáp, tốc độ, hồi eitr, máu mất mỗi đòn, kháng, hiệu ứng bộ |
| `get_recent_deaths` | Chi tiết các lần chết |
| `plan_gear` | Danh sách món nên chế, đã xếp hạng và đếm vật liệu bằng mã. AI chọn trong đó chứ không tự tính |
| `update_coach` | Sửa hồ sơ lối chơi trên máy bạn. Mọi giá trị được kiểm tra, người chơi thấy danh sách thay đổi và hoàn tác được |

Agent không điều khiển được nhân vật. Model không hỗ trợ công cụ thì mod nhét sẵn dữ liệu cơ bản vào câu hỏi và nhận thay đổi dưới dạng văn bản, nhưng kết quả sẽ kém hơn.

Tên model mặc định nằm trong `src/Core/Ai/Providers.cs`. Model miễn phí hay bị thay; báo lỗi model thì bấm nút **Chọn model khác** ngay ở dòng lỗi.

## Tốn bao nhiêu lượt gọi

| Việc | Lượt gọi |
|---|---|
| HUD, khung gợi ý, chế đồ, bếp, đếm rương, chọn nhanh lối chơi | **0** |
| Bấm Xem model | 1 |
| Một câu hỏi trong chat | 1 tới 6, dự kiến 2 tới 3 (chưa đo với AI thật): tra cứu, chỉnh khung, trả lời |

- Kết quả chế đồ cho lối chơi hiện tại được gửi kèm sẵn, để AI khỏi tốn một lượt hỏi riêng.
- **Giới hạn theo phút** (lỗi 429, máy chủ bảo chờ tối đa khoảng một phút): mod tự chờ rồi gửi tiếp, giữ lại những gì đã tra. Tối đa hai lần mỗi câu.
- **Hết lượt theo ngày:** báo ngay, có nút Thử lại và Đổi AI.

## Danh sách chỉ hiện model miễn phí

| Bên | Cách lọc (`Provider.Rule`) |
|---|---|
| OpenRouter | `ZeroPrice`: máy chủ ghi giá vào và ra đều bằng `"0"`, hoặc tên có đuôi `:free`. Giá `"-1"` là router tự chọn model, có thể tính tiền, nên bị loại. Chỉ lấy model dùng được công cụ |
| Gemini, Cloudflare, Z.ai | `KnownOnly`: danh sách của họ không ghi giá, nên chỉ hiện model đã kiểm tra tay trong `Provider.Free` (Gemini thêm họ `gemma-`). **Phải cập nhật tay** khi họ đổi model |
| Groq, NVIDIA, Mistral, Ollama, Custom | `Everything`: key gói miễn phí dùng được các model họ liệt kê, giới hạn bằng số lượt |

**Công tắc "Chỉ dùng nơi không lưu log" (OpenRouter):** gửi thêm `zdr: true`, và lấy danh sách từ [endpoints/zdr](https://openrouter.ai/docs/guides/features/zdr), bỏ những nơi giữ lại câu bị bộ lọc an toàn đánh dấu. Còn rất ít model miễn phí. `data_collection: deny` loại nơi có thể train, còn `zdr` loại cả nơi có lưu log.

Model nào đã bị chặn một lần thì mod ẩn tới hết tháng (`blocked.txt`), vì OpenRouter không cho biết trước model miễn phí nào chỉ có nơi train.

Tên model vẫn gõ tay được. Tên không nằm trong danh sách miễn phí thì có dòng cảnh báo có thể mất tiền.
