# Định dạng nhật ký

Thư mục `BepInEx/VikingCoach/`, mỗi lần chạy game một file `session-YYYYMMDD-HHMMSS.jsonl` (giờ UTC). Mỗi dòng là một object JSON phẳng, trường `t` cho biết loại. Phiên bản hiện tại: `v = 1`.

| `t` | Khi nào | Trường |
|---|---|---|
| `session` | Dòng đầu | `v`, `ts`, `mod` (phiên bản mod) |
| `skills` | Khi vào thế giới, khi nhân vật biến mất (rời thế giới, chờ hồi sinh) và khi tắt game | `ts`, `skills`: tên skill tới cấp |
| `sample` | Mỗi `SampleSeconds` khi còn sống | `ts`, `hp`, `hpMax`, `st`, `stMax`, `ei`, `eiMax`, `armor`, `weight`, `biome`, `weapon`, `skill` (từ 0.4.0), `foods`, `rested` |
| `death` | Mỗi lần chết | `ts`, `killer`, `killerName`, `hitType`, `biome`, `armor`, `hpMax`, `life` (giây), `foodCount`, `rested`, `foods`, `gear` |

- `weapon`, `foods`, `gear` dùng token của game (`$item_...`), nhiều món cách nhau bằng `|`.
- `killer` là token quái (`$enemy_...`), `player` nếu là người chơi khác, hoặc rỗng.
- `killerName` theo ngôn ngữ game tại lúc đó.
- Trường của `death` là đồ và món ăn ngay **trước** khi chết.

```json
{"v":1,"t":"session","ts":"2026-01-02T03:04:05Z","mod":"0.7.2"}
{"t":"death","ts":"2026-01-02T03:20:11Z","killer":"$enemy_blob","killerName":"Blob","hitType":"Poisoned","biome":"Swamp","armor":42,"hpMax":110,"life":966,"foodCount":2,"rested":true,"foods":"$item_sausages|$item_turnipstew","gear":"$item_sword_iron|$item_chest_iron"}
```

Trình đọc phải bỏ qua dòng hỏng và trường lạ. Thêm trường mới không cần tăng `v`; đổi nghĩa hoặc xóa trường thì phải tăng.

# Hồ sơ lối chơi

`profile.json` trong thư mục người dùng (`%LOCALAPPDATA%\VikingCoach`), do `CoachProfile` đọc và ghi. Sửa tay được; giá trị sai bị bỏ qua.

```json
{"name":"Pháp sư đánh xa","goal":"Đứng xa bắn phép","food_style":"Mage","skills":["ElementalMagic"],"items":["chest_robe"],"mute":["rested"],"hp_warning":45,
 "reminders":[{"text":"Eitr sắp cạn, lùi ra xa.","weapon_skill":"ElementalMagic","eitr_below":40,"important":true}],"updated":"2026-01-02T03:04:05Z"}
```

# Kho nhà

`home-<mã băm>.json` cùng thư mục, mỗi thế giới một file: `ts` là lần cuối đứng gần giường, `items` là token tới số lượng. Xóa lúc nào cũng được, mod sẽ đếm lại.
