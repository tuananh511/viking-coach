# Viking Coach

HUD cho Valheim: xem chỉ số, đồ ăn, trang bị và nhận gợi ý ngay khi đang chơi, kèm nhật ký để xem lại vì sao mình hay chết.

*A read-only, client-side Valheim HUD (BepInEx) with movable panels, gameplay tips and local session logs. Set `Language = English` in the config for an English HUD.*

![Demo mô phỏng](docs/demo.gif)

> GIF trên là **mô phỏng**: HUD vẽ bằng đúng mã của mod, còn cảnh nền và icon tự vẽ. Trong game, icon là của Valheim. Chưa phải ảnh quay trong game.

**Trạng thái: 0.2.0, thử nghiệm.** Nhắm tới Valheim 1.0.21 trên PC. Đã qua test tự động, **chưa được chạy trong game**. Xem [PROGRESS.md](PROGRESS.md).

## Có gì

| Bảng | Nội dung |
|---|---|
| Chỉ số | Máu, thể lực, eitr, sức nặng, vùng |
| Đồ ăn | Icon, món đang có tác dụng, thời gian còn lại, ô trống |
| Gợi ý | Tối đa 4 dòng, việc gấp nằm trên |
| Trang bị | Icon đồ đang mặc, cấp, độ bền, tổng giáp. Đồ sắp hỏng có viền màu |
| Phiên chơi | Thời gian, số lần chết, máu đã mất, lần chết cuối |

Gợi ý dựa trên tình huống hiện tại (máu thấp, trúng độc, lạnh cóng, sắp hỏng đồ, quá nặng), đồ trong túi (nên ăn món nào, giáp nào tốt hơn, vũ khí nào hợp skill) và lịch sử chết (quái nào ở vùng này hay giết bạn, có hay chết khi đói không).

## Cài đặt

1. Cài [BepInExPack Valheim](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/), dễ nhất là qua r2modman hoặc Gale. Chạy game một lần rồi thoát.
2. Lấy `VikingCoach.dll` ở trang Releases, hoặc tự build theo mục bên dưới.
3. Chép vào `BepInEx/plugins/` của profile đang dùng.

**Chơi server chung:** chỉ cần cài ở máy bạn, chủ server không phải cài gì. Mod không gửi gói tin nào tới server và không đọc dữ liệu người chơi khác. Một số server chặn mọi mod lạ bằng danh sách cho phép, nên hãy hỏi admin trước.

## Phím

| Phím | Tác dụng |
|---|---|
| F7 | Ẩn/hiện HUD |
| F8 | Vào/thoát chế độ chỉnh vị trí |

Trong chế độ chỉnh: nhấn **Esc** mở menu game để hiện con trỏ, rồi **kéo** bảng bằng chuột trái, **chuột phải** để ẩn/hiện. Bảng tự hút vào lề và thẳng hàng với bảng khác. Không dùng chuột thì PgUp/PgDn chọn bảng, phím mũi tên dịch (giữ Shift để nhanh), Delete ẩn/hiện, Home về mặc định. Nhấn F8 lần nữa để lưu.

Vị trí lưu theo tỉ lệ màn hình, nên đổi độ phân giải thì bảng vẫn nằm trong màn hình.

## Cấu hình

File `BepInEx/config/vikingcoach.client.cfg` được tạo sau lần chạy đầu.

| Mục | Mặc định | Ý nghĩa |
|---|---|---|
| `General / Language` | Vietnamese | Hoặc `English`. Tên món đồ theo ngôn ngữ của game |
| `Display / Scale` | 1 | Cỡ HUD, 0.5 đến 2.5 |
| `Display / Background` | 0.72 | Độ đậm của nền |
| `Display / Font` | trống | Dùng phông trong máy, ví dụ `Segoe UI`, thay cho phông đi kèm |
| `Coach / PlayStyle` | Auto | `Tank`, `Balanced`, `Stamina`, `Mage` để ưu tiên loại đồ ăn |
| `Coach / MaxTips` | 4 | Số gợi ý cùng lúc |
| `Performance / RefreshSeconds` | 1 | Giãn ra nếu máy yếu |
| `Log / Enabled` | true | Tắt nếu không muốn ghi nhật ký |
| `Log / KeepSessions` | 50 | Số phiên giữ lại, 0 là giữ hết |

## Xem lại các phiên

Mở `dashboard/index.html` bằng trình duyệt rồi thả các file trong `BepInEx/VikingCoach/` vào. Trang chạy offline. Nút **Chép tóm tắt để hỏi AI** gom số liệu thành một đoạn văn để dán vào Claude hoặc công cụ khác.

## Quyền riêng tư

- Mod không có mã mạng, nhật ký chỉ nằm trên máy bạn.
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
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | Mã chia thế nào và vì sao |
| [docs/VALHEIM_API.md](docs/VALHEIM_API.md) | Mod dựa vào phần nào của game, độ chắc chắn từng phần |
| [docs/DATA_FORMAT.md](docs/DATA_FORMAT.md) | Định dạng nhật ký |
| [docs/TESTING_INGAME.md](docs/TESTING_INGAME.md) | Các bước thử trong game |
| [docs/RELEASING.md](docs/RELEASING.md) | Action làm gì, lấy DLL ở đâu, cách phát hành |

## Giấy phép

Mã nguồn: [MIT](LICENSE). Phông [Be Vietnam Pro](https://github.com/bettergui/BeVietnamPro) và [Alegreya SC](https://github.com/huertatipografica/Alegreya) nhúng trong DLL theo SIL Open Font License 1.1, giấy phép nằm ở `src/Plugin/Fonts/`. Lúc build có dùng [BepInEx](https://github.com/BepInEx/BepInEx) (LGPL-2.1), không kèm trong repo. Đây là dự án của người hâm mộ, không liên quan tới Iron Gate hay Coffee Stain.
