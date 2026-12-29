# Viking Coach

HUD cho Valheim: xem chỉ số, đồ ăn, trang bị, và khung gợi ý chỉnh được theo lối chơi của bạn bằng cách nói chuyện với AI.

*A read-only, client-side Valheim HUD (BepInEx) with movable panels, gameplay tips, local session logs and hints you can retune to your playstyle by chatting with an AI (optional, bring your own free API key). Set `Language = English` in the config for an English HUD.*

![Demo mô phỏng](docs/demo.gif)

![Demo chat mô phỏng](docs/demo-chat.gif)

> Hai GIF trên là **mô phỏng**: giao diện vẽ bằng đúng mã của mod, còn cảnh nền và icon tự vẽ. Trong game, icon là của Valheim. Lời AI là viết sẵn, chỉ số món đồ là số giả. Chưa phải ảnh quay trong game.

**Trạng thái: 0.7.1, thử nghiệm.** Nhắm tới Valheim 1.0.21 trên PC. Đã qua test tự động, đã nạp được trong game, còn nhiều phần chưa thử kỹ. Xem [PROGRESS.md](PROGRESS.md).

## Có gì

| Bảng | Nội dung |
|---|---|
| Chỉ số | Máu, thể lực, eitr, sức nặng, vùng |
| Đồ ăn | Icon, món đang có tác dụng, thời gian còn lại, ô trống |
| Gợi ý | Tối đa 4 dòng, việc gấp nằm trên |
| Trang bị | Icon đồ đang mặc, cấp, độ bền, tổng giáp. Đồ sắp hỏng có viền màu |
| Phiên chơi | Thời gian, số lần chết, máu đã mất, lần chết cuối |
| Chế đồ tiếp theo | Tối đa 3 món nên chế hoặc nâng, tính theo tiến trình của nhóm và đồ trong rương nhà |
| Bếp | Món nên nấu cho bạn và cả nhóm, còn thiếu nguyên liệu gì, cần trồng thêm gì |

Gợi ý dựa trên tình huống hiện tại (máu thấp, trúng độc, lạnh cóng, sắp hỏng đồ, quá nặng), đồ trong túi (nên ăn món nào, giáp nào tốt hơn, vũ khí nào hợp skill) và lịch sử chết (quái nào ở vùng này hay giết bạn, có hay chết khi đói không).

### Gợi ý chế đồ

Bảng này so mọi công thức trong game với đồ bạn đang mặc, rồi nói luôn còn thiếu gì: "Giáp sắt: đủ đồ. Làm ở Lò rèn cấp 2", "Áo phép: còn thiếu 6 Linen Thread". Nó biết nhóm đã hạ boss nào nên không gợi ý đồ ngoài tầm.

- **Rương nhà:** nhận giường ở nhà rồi đứng gần đó vài giây. Mod nhớ số đồ khi bạn đi xa. Chỉ đọc rương bạn được phép mở, không động vào đồ.
- **Đổi lối chơi:** nhấn **F9**, bấm **Khung gợi ý** rồi chọn Đỡ đòn, Cân bằng, Né hoặc Phép. Không cần AI.

### Bếp cho cả nhóm

Dành cho người thích trồng trọt, nấu nướng: "Xúc xích x9 (55 máu): đủ nguyên liệu", "Trồng thêm: 15 Củ cải".

- Chọn món theo tiến trình hiện tại của server. Mỗi người có đủ món máu và món thể lực; lối phép có thêm món eitr; nhóm từ 2 người có thêm một mâm tiệc.
- Đếm ngược về nguyên liệu gốc (bánh mì tính thành lúa mạch) và trừ đồ đang có trong túi, trong rương nhà.
- Số người lấy theo số người đang online, mỗi người 3 bữa. Đổi trong **F9**, **Khung gợi ý**. Ở đó có thêm lối chơi **Nông dân**.

Cả hai bảng không gọi AI lần nào. Chỉ số và công thức đọc thẳng từ game nên game chỉnh số thì gợi ý tự theo. Thứ tự vùng và nơi có vật liệu là bảng viết tay.

**Dữ liệu gốc: Valheim 1.0.21.** Chơi bản khác thì mod vẫn chạy và báo trên bảng. Nếu bạn dùng bộ khung này cho phiên bản khác, hãy cập nhật lại bảng: mod tự xuất dữ liệu của bản game bạn đang chơi và có lệnh soi chỗ còn thiếu, xem [docs/KNOWLEDGE.md](docs/KNOWLEDGE.md#cập-nhật-cho-phiên-bản-khác).

Cách tính và nguồn: [docs/KNOWLEDGE.md](docs/KNOWLEDGE.md).

## Chỉnh khung gợi ý theo lối chơi của bạn (tùy chọn)

Khung gợi ý có sẵn luật chung và chạy được ngay, không cần AI. Khi thấy nó lệch so với cách bạn muốn chơi, nhấn **F9** và nói chuyện: "mình chán kiếm rồi, muốn chơi phép", "mình hay chết, chỉnh giúp", "bớt nhắc mấy thứ lặt vặt".

1. AI đối chiếu **điều bạn nói**, **cách bạn chơi thật** (vũ khí hay cầm, lịch sử chết, có ăn đủ không) và **khung đang nhắc gì**. Nó tra chỉ số món đồ thật trong game để nói rõ được gì, mất gì.
2. AI chỉnh khung: đổi kiểu đồ ăn ưu tiên, vũ khí chính, đồ nhắm tới, tắt nhắc nhở không hợp, thêm nhắc riêng cho tình huống của bạn. Bạn thấy đúng danh sách thay đổi và hoàn tác được.
3. Đóng chat. Khung chạy theo lối chơi mới **ngay trên máy, không gọi AI nữa**, cho tới khi bạn muốn chỉnh tiếp.

Nếu bạn chơi khác hẳn lối chơi đã đặt trong khoảng nửa giờ, khung sẽ hỏi bạn có muốn chỉnh lại không. Cảnh báo nguy hiểm (máu thấp, trúng độc, lạnh cóng) không bao giờ bị tắt.

Bạn dùng API key miễn phí của chính mình. **Không có gì được gửi đi** cho tới khi bạn chọn bên cung cấp, đồng ý và bấm gửi.

| Bên cung cấp | Dữ liệu gói miễn phí có bị dùng để train? |
|---|---|
| Groq | Không, theo hợp đồng dịch vụ |
| Cloudflare | Không, theo cam kết của Workers AI |
| OpenRouter | Tùy model; mod luôn yêu cầu chỉ dùng bên không thu thập dữ liệu |
| Google AI Studio | **Có**, và người thật có thể đọc |
| NVIDIA NIM | **Có**, chỉ dành để dùng thử |
| Mistral | **Có** theo mặc định, tự tắt được |
| Z.ai | Chưa rõ với key cá nhân |
| Ollama | Chạy trên máy bạn, không gửi đi đâu |

Điều khoản đọc ngày 2026-12-28 và có thể thay đổi. Chi tiết, nguồn và lý do không có các bên khác: [docs/AI_PROVIDERS.md](docs/AI_PROVIDERS.md).

## Cài đặt

Mod cần **BepInEx** để chạy. Tóm tắt cách chép tay trên Windows, không cần trình quản lý mod:

1. **Mở thư mục game:** Steam > chuột phải Valheim > Manage > Browse local files.
2. **Cài BepInEx:** tải [BepInExPack Valheim](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/) (nút Manual Download), giải nén ra chỗ khác, rồi chép **những gì bên trong** thư mục con `BepInExPack_Valheim` vào thư mục game. File `winhttp.dll` phải nằm ngay cạnh `valheim.exe`.
3. **Thử:** mở game. Có cửa sổ chữ nền đen hiện cùng game là BepInEx đã chạy. Thoát game.
4. **Cài mod:** tải `VikingCoach.dll` ở [Releases](../../releases), chép vào `BepInEx/plugins/`.
5. Mở game, vào thế giới. **F8** kéo bảng, **F9** mở phần AI.

**Hướng dẫn đầy đủ, cách dùng r2modman/Gale, Linux và cách xử lý khi không chạy: [docs/INSTALL.md](docs/INSTALL.md).**

**Chơi server chung:** chỉ cần cài ở máy bạn, chủ server không phải cài gì. Mod không gửi gói tin nào tới server game và không đọc dữ liệu người chơi khác. Một số server chặn mọi mod lạ bằng danh sách cho phép, nên hãy hỏi admin trước.

## Phím

| Phím | Tác dụng |
|---|---|
| F7 | Ẩn/hiện HUD |
| F8 | Vào/thoát chế độ chỉnh vị trí |
| F9 | Mở/đóng cửa sổ chỉnh lối chơi. Câu trả lời vẫn về khi bạn đóng cửa sổ chơi tiếp |

Trong chế độ chỉnh, con trỏ tự hiện (nếu không, nhấn **Esc**). **Kéo** bảng bằng chuột trái, **chuột phải** để ẩn/hiện. Bảng tự hút vào lề và thẳng hàng với bảng khác. Không dùng chuột thì PgUp/PgDn chọn bảng, phím mũi tên dịch (giữ Shift để nhanh), Delete ẩn/hiện, Home về mặc định. Nhấn F8 lần nữa để lưu.

Vị trí lưu theo tỉ lệ màn hình, nên đổi độ phân giải thì bảng vẫn nằm trong màn hình.

## Cấu hình

File `BepInEx/config/vikingcoach.client.cfg` được tạo sau lần chạy đầu.

| Mục | Mặc định | Ý nghĩa |
|---|---|---|
| `General / Language` | Vietnamese | Hoặc `English`. Tên món đồ theo ngôn ngữ của game |
| `Display / Scale` | 1 | Cỡ HUD, 0.5 đến 2.5 |
| `Display / Background` | 0.72 | Độ đậm của nền |
| `Display / Font` | trống | Dùng phông trong máy, ví dụ `Segoe UI`, thay cho phông đi kèm |
| `Coach / PlayStyle` | Auto | Dùng khi lối chơi đã chỉnh không nói gì về đồ ăn. `Tank`, `Balanced`, `Stamina`, `Mage` để ưu tiên loại đồ ăn |
| `Coach / MaxTips` | 4 | Số gợi ý cùng lúc |
| `AI / Enabled` | true | Đặt false để tắt hẳn chat AI |
| `AI / CustomUrl` | trống | Địa chỉ API tương thích OpenAI của riêng bạn |
| `Performance / RefreshSeconds` | 1 | Giãn ra nếu máy yếu |
| `Log / Enabled` | true | Tắt nếu không muốn ghi nhật ký |
| `Log / KeepSessions` | 50 | Số phiên giữ lại, 0 là giữ hết |

## Xem lại các phiên

Mở `dashboard/index.html` bằng trình duyệt rồi thả các file trong `BepInEx/VikingCoach/` vào. Trang chạy offline. Nút **Chép tóm tắt để hỏi AI** gom số liệu thành một đoạn văn để dán vào Claude hoặc công cụ khác.

## Quyền riêng tư

- HUD, gợi ý và nhật ký chạy hoàn toàn trên máy bạn. Chỉ chat AI dùng mạng, và chỉ khi bạn bấm gửi.
- Chat gửi cho bên AI bạn chọn: lời bạn gõ, chỉ số, trang bị, túi đồ, skill, thói quen chơi, lịch sử chết, khung gợi ý hiện tại, boss nhóm đã hạ, vật liệu trong rương nhà, món nên nấu, số người online (chỉ con số). Đừng gõ thông tin cá nhân vào chat.
- API key nằm ở thư mục người dùng (`%LOCALAPPDATA%\VikingCoach` trên Windows), dạng chữ thường, tách khỏi thư mục config để không lọt ra khi bạn chia sẻ profile mod.
- Số đồ trong rương nhà lưu cùng thư mục đó, không kèm tên server hay vị trí. Mod chỉ đọc rương bạn được phép mở.
- Nhật ký **không** ghi tên nhân vật, tên người chơi khác, tên hay địa chỉ server, tọa độ, Steam ID.
- Nhật ký có ghi giờ chơi. Hãy cân nhắc trước khi đăng file `.jsonl` công khai. `.gitignore` đã chặn loại file này.

## Build

Cần .NET SDK 8. Không cần file của game.

```sh
dotnet run --project tests
dotnet build src/Plugin -c Release
dotnet run --project tools/sim      # chạy thử DLL với Unity giả lập
```

Kết quả ở `src/Plugin/bin/Release/netstandard2.1/VikingCoach.dll`. Thêm `-p:PluginDir="<đường dẫn BepInEx/plugins>"` để chép thẳng vào game. Lần build đầu tải BepInEx từ release chính thức trên GitHub.

## Phát triển tiếp

Bắt đầu từ [AGENTS.md](AGENTS.md): dùng được cho cả người mới lẫn AI ở phiên làm việc khác.

| Tài liệu | Trả lời câu hỏi |
|---|---|
| [PROGRESS.md](PROGRESS.md) | Đang ở đâu, còn gì chưa kiểm chứng, làm gì tiếp |
| [docs/INSTALL.md](docs/INSTALL.md) | Cài BepInEx và mod từng bước, xử lý khi không chạy |
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | Mã chia thế nào và vì sao |
| [docs/AI_PROVIDERS.md](docs/AI_PROVIDERS.md) | Bên AI nào làm gì với dữ liệu, agent hoạt động ra sao |
| [docs/KNOWLEDGE.md](docs/KNOWLEDGE.md) | Gợi ý chế đồ tính thế nào, kiến thức lấy từ đâu |
| [docs/VALHEIM_API.md](docs/VALHEIM_API.md) | Mod dựa vào phần nào của game, độ chắc chắn từng phần |
| [docs/DATA_FORMAT.md](docs/DATA_FORMAT.md) | Định dạng nhật ký |
| [docs/TESTING_INGAME.md](docs/TESTING_INGAME.md) | Các bước thử trong game |
| [docs/RELEASING.md](docs/RELEASING.md) | Action làm gì, lấy DLL ở đâu, cách phát hành |

## Giấy phép

Mã nguồn: [MIT](LICENSE). Phông [Be Vietnam Pro](https://github.com/bettergui/BeVietnamPro) và [Alegreya SC](https://github.com/huertatipografica/Alegreya) nhúng trong DLL theo SIL Open Font License 1.1, giấy phép nằm ở `src/Plugin/Fonts/`. Lúc build có dùng [BepInEx](https://github.com/BepInEx/BepInEx) (LGPL-2.1), không kèm trong repo. Đây là dự án của người hâm mộ, không liên quan tới Iron Gate hay Coffee Stain.
