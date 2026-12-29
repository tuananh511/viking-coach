# Gợi ý chế đồ và nấu ăn: kiến thức và cách tính

**Dữ liệu gốc: Valheim 1.0.21** (`Knowledge.GameVersion`). Đã soi ngày 2026-12-29 bằng dữ liệu mod xuất ra từ game 1.0.21 thật: 898 món, 428 công thức, 92 bước chế biến. Vài nguyên liệu lẻ (đầu rìu cổ, tim Ymir, chitin...) chưa có nguồn trong bảng; món cần chúng chỉ hiện khi người chơi đã nhặt được.

Phần này chạy hoàn toàn trên máy, không cần AI. AI chỉ được chọn trong kết quả đã tính sẵn (công cụ `plan_gear`).

| Lớp | Nằm ở | Nguồn |
|---|---|---|
| Chỉ số món đồ, công thức, cấp bàn, bậc | `GameReader.ReadCatalog`, `ReadRecipes` | Đọc từ game lúc chạy. **Không chép tay vào repo** |
| Thứ tự vùng, vật liệu ở đâu, vùng cần kháng gì | `src/Core/Knowledge.cs` | Bảng dưới đây |
| Chỉ số món ăn, chuỗi nướng, xay, ủ | `GameReader.ReadCatalog`, `ReadConversions` | Đọc từ game |
| Nguyên liệu nấu ăn trồng, săn, câu hay mua ở đâu | `Knowledge.Ingredients` | Bảng dưới đây |
| Chấm điểm, đếm thiếu, xếp hạng | `src/Core/GearPlanner.cs`, `MealPlanner.cs` | Tự viết, có test |

## Nguồn của bảng viết tay

Tra ngày 2026-12-29, cho bản 1.0.

| Điều | Nguồn |
|---|---|
| Thứ tự 8 vùng và boss | [valheim-guides.com](https://valheim-guides.com/biomes/progression-guide), [allthings.how](https://allthings.how/valheim-1-0-biome-progression-meadows-to-deep-north-order/) |
| Global key của từng boss | [Valheim Wiki, Global Keys](https://valheim.weirdgloop.org/w/Global_Keys) |
| Vật liệu từng vùng | [valheim-guides.com](https://valheim-guides.com/biomes/progression-guide), đối chiếu với nguyên liệu giáp ở [Valheim Wiki, Armor](https://valheim.weirdgloop.org/w/Armor) |
| Kháng: Mountain và Deep North cần lạnh, Ashlands cần lửa | [valheim-guides.com](https://valheim-guides.com/biomes/progression-guide) |
| Kháng: Swamp cần độc | [boostroom.com](https://boostroom.com/blog/valheim-10-boss-order-guide-how-to-summon-beat-every-boss), và luật có sẵn từ bản đầu của mod |
| Món ăn thuộc vùng nào, mâm tiệc 10 suất | [Valheim Wiki, Food](https://valheim.weirdgloop.org/w/Food) |
| Cây trồng được | [valheim.maxdps.com](https://valheim.maxdps.com/farming), [valheimmap.com](https://valheimmap.com/guides/farming/) |
| Gia vị của Bog Witch bán sau boss nào | [Valheim Wiki, The Bog Witch](https://valheim.weirdgloop.org/w/The_Bog_Witch), [timesaver.gg](https://timesaver.gg/blog/valheim-feasts-guide-all-recipes-serving-tray) |
| Thay đổi ở 1.0.21 (ba món chuyển từ Cauldron sang Food Preparation table) | [valheimgame.com](https://www.valheimgame.com/news/patch-1-0-21/). Mod đọc bàn chế tạo từ game nên không phải sửa |
| Token của vật liệu và thuốc | [Danh sách món của Jotunn](https://valheim-modding.github.io/Jotunn/data/objects/item-list.html) |

## Bậc của món đồ

Từ 1.0, công thức đồ mặc và vũ khí có kèm một "idol" bậc 0 tới 7, ứng với 8 vùng. Idol chỉ bị thu ở bàn nâng cấp đặc biệt, nên mod **không đếm nó là vật liệu**, chỉ lấy số bậc.

Kiểm tra trên 306 công thức của bản 1.0.7 thì 19 món có idol lệch với vật liệu, ví dụ Nord Axe gắn bậc 4 nhưng cần Bloodgold ở Deep North. Vì vậy `CraftRecipe.Stage` lấy số cao hơn giữa hai bên.

## Chấm điểm

- **Giáp:** điểm = giáp, cộng hoặc trừ theo tốc độ và hồi eitr. Trọng số tùy lối chơi, xem `ArmorScore`. So với món đang mặc ở cấp hiện tại.
- **Kháng:** món có kháng mà vùng đang nhắm tới cần được cộng 12 điểm, nếu chưa mặc món nào có kháng đó.
- **Gậy phép:** so theo bậc. Sát thương game ghi là của từng viên đạn, từ 24 tới 240, nên không so được.
- **Vũ khí khác:** so tổng sát thương, chỉ giữa các món cùng skill và cùng kiểu cầm. Chưa có vũ khí của lối chơi mới thì món đầu tiên được đưa lên đầu.
- **Xếp hạng:** có sẵn trong rương, rồi đủ đồ, rồi thiếu ít, rồi vật liệu chưa từng thấy. Mỗi ô tối đa một gợi ý.
- **Giới hạn:** không gợi ý món vượt quá vùng nhóm đang nhắm tới, trừ khi nhân vật đã mở công thức.

## Bếp

- **Ba ô ăn theo lối chơi:** đỡ đòn 2 máu + 1 thể lực; cân bằng 1 máu + 2 thể lực; né và nông dân 2 thể lực + 1 máu; phép 2 eitr + 1 máu. Nhóm chưa mở được món eitr thì lối phép ăn như cân bằng.
- **Cho nhóm:** một món máu, một món thể lực tốt nhất trong tầm, và một mâm tiệc nếu có.
- **Đồ sống không tính là món ăn:** game có chỉ số ăn cho thịt sống và bánh chưa nướng, nhưng loại của chúng là Material, không ăn được.
- **Trong tầm:** mọi nguyên liệu gốc đều đã từng nhặt, đang có, hoặc thuộc vùng nhóm đã tới.
- **Bớt điểm:** nguyên liệu chưa từng thấy (x0,75), khó gặp như thịt rắn biển (x0,8), nồi chưa đủ cấp (x0,8), và bớt tối đa 15% theo số loại còn thiếu.
- **Số suất:** số người x số bữa. Đếm ngược tới nguyên liệu gốc, trừ kho dần từng món nên không đếm trùng.

Chưa tính: tốc độ hồi máu của món ăn, thời gian cây lớn, cá cụ thể (mọi loại cá tươi phải được xẻ thành cá sống trước), hạt giống, thuốc.

## Khi game cập nhật hoặc chỉnh chỉ số

| Game thay đổi | Gợi ý có sai không |
|---|---|
| Giáp, sát thương, tốc độ, hồi eitr, kháng của món đồ | **Không.** Đọc từ game mỗi lần vào thế giới |
| Công thức, số vật liệu, cấp bàn, món mới | **Không.** Cũng đọc từ game |
| Vật liệu mới, vùng mới, boss mới | **Có thể.** Mod không biết vật liệu mới ở đâu, và không biết vùng sau Deep North |
| Vật liệu chuyển sang vùng khác, vùng đổi loại kháng cần có | **Có.** Bảng viết tay phải sửa |
| Cách game tính giáp, lượng vật liệu mỗi cấp (`Need.At`), cấp bàn theo cấp đồ | **Có.** Ba công thức này nằm trong mã của mod |
| Game cân bằng lại hẳn, ví dụ giáp nhẹ mạnh hơn trước | **Có thể.** Chỉ số vẫn đúng, nhưng trọng số trong `ArmorScore` là do người viết mod chọn |
| Đổi tên class hoặc field | Phần liên quan bị trống, log có dòng `Valheim member not available` |

Mod khác hoặc server có chỉnh chỉ số thì vẫn đúng, miễn là chúng sửa `ObjectDB` của máy bạn trước khi vào thế giới.

`Knowledge.GameVersion` ghi bản game làm gốc. Phiên bản game khác số này thì bảng chế đồ, log và AI đều được báo.

## Rương nhà

Nhà là quanh **giường đã nhận** của nhân vật. Chỉ đọc khi đứng trong 20 m, và chỉ tính rương trong `HomeRadius` (mặc định 40 m), vì xa hơn game có thể chưa tải đủ. Bỏ qua: rương riêng của người khác, rương trong ward không có quyền, xe kéo, thuyền, rương không do người chơi dựng.

Đi xa thì dùng số đếm lần cuối, lưu ở `%LOCALAPPDATA%\VikingCoach\home-<mã băm>.json`. Mỗi thế giới một file, không có tên hay vị trí.

## Chưa tính

- Khiên, đồ trang sức, hiệu ứng bộ đồ, điểm yếu của quái.
- Độ khó kiếm vật liệu: thiếu 1 vật liệu hiếm và 1 gỗ được coi như nhau.
- Bàn chế tạo: dùng cấp cao nhất nhân vật từng thấy, có thể là của nhà khác.
- Chỉ sát thương ghi trên vũ khí. Gậy khiên và gậy gọi quái không có sát thương nên không được gợi ý.

## Cập nhật cho phiên bản khác

1. Chạy game với mod, vào một thế giới. Mod ghi `BepInEx/VikingCoach/gamedata-<phiên bản>.json`, mỗi phiên bản một lần. File chỉ có dữ liệu của game, không có gì của bạn. **Đừng commit nó**, `.gitignore` đã chặn.
2. Soi:

   ```sh
   dotnet run --project tests -- đường/dẫn/gamedata-X.Y.Z.json
   ```

   Lệnh liệt kê vật liệu và nguyên liệu mà bảng chưa biết, rồi in món ăn được chọn ở từng vùng để bạn đọc xem có hợp lý không.
3. Bổ sung `Materials` và `Ingredients` trong `src/Core/Knowledge.cs`, tra nguồn rồi ghi vào bảng ở trên. Lệnh này không phát hiện được vật liệu đã **chuyển** vùng, phải đọc ghi chú bản vá.
4. Chạy `dotnet run --project tests`, rồi mới đổi `Knowledge.GameVersion`.

Sửa trọng số trong `ArmorScore`, `Value` hay `Fit` thì chạy lại test. Các test "số liệu thật" giữ cho mỗi lối chơi vẫn ra đúng loại đồ và món.
