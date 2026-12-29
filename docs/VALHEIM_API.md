# Phần Valheim mà mod dựa vào

Valheim không có API mod chính thức. Bảng này để biết sửa ở đâu khi game cập nhật. Mọi truy cập nằm trong `src/Core/GameReader.cs`.

Độ chắc chắn:
- **A**: thấy trong mã nguồn mod đã cập nhật sau bản 1.0 (Jotunn, EpicLoot, các mod của shudnal và aedenthorn).
- **B**: theo hiểu biết từ các bản trước, chưa tìm thấy bằng chứng cho 1.0.

| Dữ liệu | Thành viên | Mức |
|---|---|---|
| Người chơi | `Player.m_localPlayer` | A |
| Chỉ số | `GetHealth`, `GetMaxHealth`, `GetStamina`, `GetEitr`, `GetMaxEitr`, `IsDead`, `GetBodyArmor` | A |
| | `GetMaxStamina` | B |
| Đồ ăn | `Player.GetFoods()`; `Player.Food.m_item`, `m_time` | A |
| | `Player.Food.m_health`, `m_stamina`, `m_eitr` | B |
| Túi đồ | `GetInventory()`, `GetAllItems()`, `GetTotalWeight()`, `GetMaxCarryWeight()` | A |
| Món đồ | `m_shared`, `m_stack`, `m_quality`, `m_equipped`, `m_durability`, `GetMaxDurability()`, `GetArmor()`, `GetIcon()` | A |
| Chỉ số gốc | `m_shared.m_name`, `m_itemType`, `m_skillType`, `m_useDurability`, `m_food`, `m_foodStamina`, `m_foodEitr`, `m_foodBurnTime` | A |
| Hiệu ứng | `GetSEMan().GetStatusEffects()`, `StatusEffect.m_name`, `GetRemaningTime()` (game viết sai chính tả) | A |
| Skill | `GetSkills().GetSkillList()`, `Skill.m_info.m_skill`, `Skill.m_level` | A |
| Vùng | `Player.GetCurrentBiome()` | A |
| Số lần chết | `Game.instance.GetPlayerProfile().m_playerStats[PlayerProfile.c_RawStats].m_stats[Deaths]` | A |
| Cú đánh cuối | `Character.m_lastHit`, `HitData.m_hitType`, `HitData.GetAttacker()` | A |
| Tên quái | `Character.m_name` | B |
| Dịch tên | `Localization.instance.Localize(string)` | A |
| HUD bị ẩn | `Hud.instance.m_userHidden` | B |

### Chỉ dùng cho chat AI

| Dữ liệu | Thành viên | Mức |
|---|---|---|
| Mọi món đồ | `ObjectDB.instance.m_items`, `ItemDrop.m_itemData` | A |
| Giáp, tốc độ, eitr, bộ | `m_armor`, `m_armorPerLevel`, `m_maxQuality`, `m_movementModifier`, `m_eitrRegenModifier`, `m_setName`, `m_setSize`, `m_setStatusEffect`, `m_equipStatusEffect`, `m_damageModifiers`, `m_weight`, `m_icons` | A |
| Vũ khí | `m_damages`, `m_attack.m_attackStamina`, `m_attack.m_attackEitr`, `m_blockPower` | B |
| Mô tả hiệu ứng | `StatusEffect.GetTooltipString()`, `m_consumeStatusEffect` | B |
| Đã mở khóa | `Player.m_knownRecipes` | A |
| | `Player.m_knownMaterial` | B |
| Công thức giảm sát thương | Trong `Catalog.DamageTaken`, không đọc từ game | B |
| Thả chuột (vá) | `GameCamera.UpdateMouseCapture()`; `ZCursor.LockState`, `ZCursor.Show()` | A |
| Chặn phím (vá) | `PlayerController.TakeInput`, `Player.TakeInput`, `TextInput.IsVisible` | A |

### Gợi ý chế đồ

| Dữ liệu | Thành viên | Mức |
|---|---|---|
| Công thức | `ObjectDB.m_recipes`; `Recipe.m_item`, `m_enabled`, `m_craftingStation`, `m_minStationLevel`, `m_resources`, `m_requireOnlyOneIngredient` | A |
| Nguyên liệu | `Piece.Requirement.m_resItem`, `m_amount`, `m_amountPerLevel`, `m_upgraderResource` (mới ở 1.0) | A |
| Nướng, xay, ủ | `ZNetScene.instance.m_prefabs`; `CookingStation`, `Smelter`, `Fermenter`: `m_name`, `m_conversion[].m_from`, `m_to`, `m_producedItems` | A |
| Số người online | `ZNet.instance.GetPlayerList()`, chỉ đếm | A |
| Boss đã hạ | `ZoneSystem.instance.GetGlobalKeys()` | B |
| Bàn đã biết | `Player.m_knownStations` | A |
| Rương | `Container.GetInventory()`, `CheckAccess(long)`, `m_checkGuardStone`, `m_wagon`; `Piece.IsPlacedByPlayer()`; `PrivateArea.CheckAccess(điểm, bán kính, flash, wardCheck)` | A |
| Giường | `PlayerProfile.HaveCustomSpawnPoint()`, `GetCustomSpawnPoint()` | B |
| Phiên bản game | `Version.CurrentVersion.m_major`, `m_minor`, `m_patch` | A |
| Thế giới | `ZNet.instance.GetWorldUID()` | B |

`PrivateArea.CheckAccess` phải gọi với `flash = false`, nếu không ward sẽ nháy sáng. Gọi lỗi thì coi như không có quyền.

## Thay đổi ở bản 1.0 cần nhớ

- `PlayerProfile.m_playerStats` trước là một object, nay là tập hợp, dữ liệu gốc ở chỉ số `c_RawStats`. Nhiều hướng dẫn cũ sẽ sai. Mod nhận cả hai dạng.
- Game khóa lại chuột mỗi khung hình trong `GameCamera.UpdateMouseCapture` và quản lý con trỏ qua `ZCursor`. Đặt `Cursor.lockState` một lần là không đủ.

## Khi game cập nhật

1. Chạy game, tìm trong `BepInEx/LogOutput.log` dòng `Valheim member not available: <Class.member>`. Mỗi thành viên hỏng báo một lần.
2. Mở `valheim_Data/Managed/assembly_valheim.dll` trong game của bạn bằng ILSpy hoặc dnSpyEx để xem tên mới. Đừng chép mã dịch ngược vào repo.
3. Sửa `stubs/assembly_valheim/FakeGame.cs` theo dạng mới, rồi `GameReader.cs`, rồi bảng trên.
