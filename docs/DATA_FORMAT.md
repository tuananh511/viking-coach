# Định dạng nhật ký

Thư mục `BepInEx/VikingCoach/`, mỗi lần chạy game một file `session-YYYYMMDD-HHMMSS.jsonl` (giờ UTC). Mỗi dòng là một object JSON phẳng, trường `t` cho biết loại. Phiên bản hiện tại: `v = 1`.

| `t` | Khi nào | Trường |
|---|---|---|
| `session` | Dòng đầu | `v`, `ts`, `mod` (phiên bản mod) |
| `skills` | Khi vào thế giới, khi nhân vật biến mất (rời thế giới, chờ hồi sinh) và khi tắt game | `ts`, `skills`: tên skill tới cấp |
| `sample` | Mỗi `SampleSeconds` khi còn sống | `ts`, `hp`, `hpMax`, `st`, `stMax`, `ei`, `eiMax`, `armor`, `weight`, `biome`, `weapon`, `foods`, `rested` |
| `death` | Mỗi lần chết | `ts`, `killer`, `killerName`, `hitType`, `biome`, `armor`, `hpMax`, `life` (giây), `foodCount`, `rested`, `foods`, `gear` |

- `weapon`, `foods`, `gear` dùng token của game (`$item_...`), nhiều món cách nhau bằng `|`.
- `killer` là token quái (`$enemy_...`), `player` nếu là người chơi khác, hoặc rỗng.
- `killerName` theo ngôn ngữ game tại lúc đó.
- Trường của `death` là đồ và món ăn ngay **trước** khi chết.

```json
{"v":1,"t":"session","ts":"2026-01-02T03:04:05Z","mod":"0.2.0"}
{"t":"death","ts":"2026-01-02T03:20:11Z","killer":"$enemy_blob","killerName":"Blob","hitType":"Poisoned","biome":"Swamp","armor":42,"hpMax":110,"life":966,"foodCount":2,"rested":true,"foods":"$item_sausages|$item_turnipstew","gear":"$item_sword_iron|$item_chest_iron"}
```

Trình đọc phải bỏ qua dòng hỏng và trường lạ. Thêm trường mới không cần tăng `v`; đổi nghĩa hoặc xóa trường thì phải tăng.
