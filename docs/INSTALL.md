# Cài đặt từng bước

Bạn cần hai thứ: **BepInEx** (bộ nạp mod cho game) và **VikingCoach** (mod này). Chọn **một** trong hai cách dưới đây, đừng làm cả hai.

| | Cách A: chép tay | Cách B: trình quản lý mod |
|---|---|---|
| Hợp với | Chỉ dùng một hai mod | Dùng nhiều mod, hay bật tắt |
| Cần cài thêm chương trình | Không | r2modman, Gale hoặc Thunderstore Mod Manager |
| Mở game | Từ Steam như bình thường | **Luôn** mở từ trình quản lý |

Chơi server chung thì chỉ cài ở máy bạn, chủ server không phải cài gì.

## Cách A: chép tay (Windows)

### 1. Mở thư mục game

Trong Steam: chuột phải **Valheim** > **Manage** > **Browse local files** (tiếng Việt: Quản lý > Duyệt tệp nội bộ). Thư mục hiện ra có file `valheim.exe`. Giữ cửa sổ này mở.

### 2. Cài BepInEx

1. Tắt game.
2. Mở trang [BepInExPack Valheim](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/), bấm **Manual Download**. Phải là gói này, không phải bản BepInEx chung trên GitHub.
3. Giải nén file zip ra **một thư mục khác**, ví dụ Desktop.
4. Mở thư mục vừa giải nén, vào tiếp thư mục con `BepInExPack_Valheim`.
5. Chọn hết **những gì bên trong** thư mục con đó, chép vào thư mục game ở bước 1.

Đúng thì nhìn như sau:

```
Valheim/
├─ valheim.exe
├─ winhttp.dll            <- của BepInEx, nằm cạnh valheim.exe
├─ doorstop_config.ini    <- của BepInEx
└─ BepInEx/
   ├─ core/
   └─ plugins/            <- chưa có thì tự tạo
```

### 3. Kiểm tra BepInEx đã chạy

Mở game từ Steam. Một cửa sổ chữ nền đen hiện cùng game là được. Vào tới menu chính rồi thoát game.

**Chưa thấy cửa sổ đó thì dừng ở đây**, xem mục [Không chạy](#không-chạy). Cài mod lúc này cũng không có tác dụng.

### 4. Cài Viking Coach

1. Tải `VikingCoach.dll` ở trang [Releases](../../../releases).
2. Chép vào `Valheim/BepInEx/plugins/`.

Hoặc tải `VikingCoach-manual.zip` rồi giải nén thẳng vào thư mục game, file sẽ tự vào đúng chỗ.

### 5. Kiểm tra mod đã chạy

Mở game, vào một thế giới. Các bảng hiện trên màn hình. Muốn mod tính cả đồ trong rương thì nhận giường ở nhà rồi đứng gần vài giây. Nhấn **F8** để kéo bảng, **F9** để mở phần AI.

## Cách B: trình quản lý mod

1. Cài [r2modman](https://thunderstore.io/package/ebkr/r2modman/) hoặc Gale, mở lên, chọn **Valheim**, tạo một profile.
2. Trong mục tìm mod, tìm **BepInExPack Valheim** của `denikson` và bấm cài.
3. Mở thư mục của profile. Trong r2modman: **Settings** > **Browse profile folder**. Vào `BepInEx/plugins/`.
4. Tải `VikingCoach.dll` ở trang [Releases](../../../releases), chép vào đó.
5. Bấm **Start modded** trong trình quản lý. Mở thẳng từ Steam thì mod sẽ không chạy.

Thư mục profile **khác** thư mục game trong Steam. Chép DLL vào thư mục game thì trình quản lý không thấy.

## Linux

Cài như Cách A, rồi:

1. Trong thư mục game: `chmod u+x start_game_bepinex.sh`
2. Trong Steam, phần Launch Options của Valheim: `./start_game_bepinex.sh %command%`

Viking Coach chưa được thử trên Linux.

## Cập nhật và gỡ

- **Cập nhật:** tắt game, chép đè `VikingCoach.dll` mới. Vị trí bảng, lối chơi và key được giữ lại.
- **Gỡ Viking Coach:** xóa `BepInEx/plugins/VikingCoach.dll`. Muốn xóa cả cài đặt, nhật ký và key thì xóa thêm các mục nêu ở phần quyền riêng tư trong [README](../README.md).
- **Tắt tạm mọi mod (Cách A):** đổi tên `winhttp.dll` thành `winhttp.dll.off`.

## Không chạy

Mở file `BepInEx/LogOutput.log` bằng Notepad. Bạn dùng Cách B thì file nằm trong thư mục profile.

| Bạn thấy | Nguyên nhân | Làm gì |
|---|---|---|
| Không có cửa sổ đen, không có `LogOutput.log` | BepInEx chưa nạp. Thường do chép thừa một lớp thư mục | `winhttp.dll` phải nằm **ngay cạnh** `valheim.exe`, không nằm trong `Valheim/BepInExPack_Valheim/` |
| Như trên, file đã đúng chỗ | Phần mềm diệt virus xóa `winhttp.dll`, hoặc bạn dùng Cách B mà mở game từ Steam | Khôi phục file trong phần mềm diệt virus. Cách B thì bấm **Start modded** |
| Có log, không có dòng `Viking Coach ... loaded` | DLL sai chỗ | Đặt DLL vào `BepInEx/plugins/`, không phải `core/` hay `patchers/`. Không để nguyên trong file zip |
| Có dòng `Viking Coach ... loaded`, không thấy bảng | Bảng đang ẩn, hoặc chưa vào thế giới | Vào thế giới rồi nhấn **F7** |
| Có dòng `Valheim member not available` | Game vừa cập nhật, mod chưa theo kịp | Tải bản mới, hoặc báo lỗi kèm đúng dòng đó |
| Bị server từ chối | Server chỉ cho phép một số mod | Hỏi admin |

Khi nhờ giúp, chỉ gửi các dòng có chữ `Viking Coach`. **Đừng gửi nguyên file log**, trong đó có thể có Steam ID, IP server và tên tài khoản máy tính.
