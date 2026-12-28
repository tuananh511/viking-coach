// Bản giả của các class Valheim, giữ đúng tên thành viên mà GameReader cần.
// Tự viết, không chép mã của game. Khi game đổi API: sửa ở đây trước, chạy test cho đỏ, rồi sửa GameReader.
using System.Collections.Generic;

public class Localization { public static readonly Dictionary<string, string> FakeWords = new Dictionary<string, string>(); public static Localization instance = new Localization(); public string Localize(string t) => FakeWords.TryGetValue(t, out var w) ? w : t.Replace("$item_", "").Replace("$enemy_", "").Replace("$se_", ""); public string Localize(string t, params string[] w) => t; }
public class Hud { public static Hud instance = new Hud(); bool m_userHidden = false; public void Hide() => m_userHidden = !m_userHidden; }
public enum ItemType { None, OneHandedWeapon, Bow, Shield, Helmet, Chest, Legs, Shoulder, Utility, Consumable, TwoHandedWeapon }
public enum SkillType { None, Swords, Bows, ElementalMagic }
public enum Biome { None, Meadows, Swamp }
public enum HitType { Undefined, EnemyHit, Poisoned }
public class SharedData { public string m_name = ""; public ItemType m_itemType; public SkillType m_skillType; public bool m_useDurability; public float m_food, m_foodStamina, m_foodEitr, m_foodBurnTime;
    public UnityEngine.Sprite[] m_icons = new UnityEngine.Sprite[0]; public int m_maxQuality = 1, m_setSize; public float m_weight, m_movementModifier, m_eitrRegenModifier, m_armor, m_armorPerLevel, m_blockPower;
    public string m_setName = ""; public DamageTypes m_damages; public Attack m_attack = new Attack(); public List<DamageModPair> m_damageModifiers = new List<DamageModPair>();
    public StatusEffect m_setStatusEffect, m_equipStatusEffect, m_consumeStatusEffect;
}
public struct DamageTypes { public float m_damage, m_blunt, m_slash, m_pierce, m_chop, m_fire, m_frost; }
public class Attack { public float m_attackStamina, m_attackEitr; }
public struct DamageModPair { public string m_type, m_modifier; }
public class ItemDrop : UnityEngine.Component { public ItemData m_itemData; }
public class ObjectDB { public static ObjectDB instance; public List<UnityEngine.GameObject> m_items = new List<UnityEngine.GameObject>(); }
public static class ZCursor { public static UnityEngine.CursorLockMode LockState { get => UnityEngine.Cursor.lockState; set => UnityEngine.Cursor.lockState = value; } public static void Show() => UnityEngine.Cursor.visible = true; }
public class TextInput { public static bool IsVisible() => false; }
public class PlayerController { public bool TakeInput(bool look = false) => !TextInput.IsVisible(); }
/// <summary>Mỗi khung hình game khóa lại chuột, nên chỉ mở khóa một lần là không đủ.</summary>
public class GameCamera { public static GameCamera instance = new GameCamera(); void UpdateMouseCapture() { UnityEngine.Cursor.lockState = UnityEngine.CursorLockMode.Locked; UnityEngine.Cursor.visible = false; } public void LateUpdate() => UpdateMouseCapture(); }
public class ItemData
{
    public SharedData m_shared = new SharedData(); public int m_stack = 1, m_quality = 1; public bool m_equipped; public float m_durability = 100;
    public float armor; public UnityEngine.Sprite icon;
    public UnityEngine.Sprite GetIcon() => icon;
    public float GetMaxDurability() => 200; public float GetMaxDurability(int q) => 0;
    public float GetArmor() => armor; public float GetArmor(int q, float w) => 0;
}
public class Inventory { public List<ItemData> items = new List<ItemData>(); public List<ItemData> GetAllItems() => items; public float GetTotalWeight(bool extra = true) => extra ? 120 : 0; }
public class Food { public ItemData m_item; public float m_time, m_health, m_stamina, m_eitr; }
public class StatusEffect { public string name = "", m_name = ""; public string tooltip = ""; public float GetRemaningTime() => 42; public virtual string GetTooltipString() => tooltip; }
public class SEMan { public List<StatusEffect> list = new List<StatusEffect>(); public List<StatusEffect> GetStatusEffects() => list; }
public class SkillDef { public SkillType m_skill; }
public class Skill { public SkillDef m_info = new SkillDef(); public float m_level; }
public class Skills { public List<Skill> list = new List<Skill>(); public List<Skill> GetSkillList() => list; }
public class HitData { public HitType m_hitType; public Character attacker; public Character GetAttacker() => attacker; }
public class Character
{
    public string m_name = ""; protected HitData m_lastHit; public float health = 80, maxHealth = 100;
    public float GetHealth() => health; public float GetMaxHealth() => maxHealth; public virtual bool IsPlayer() => false; public virtual bool IsDead() => health <= 0;
    public void Hit(HitData h) => m_lastHit = h;
}
public class Player : Character
{
    public static Player m_localPlayer; public HashSet<string> m_knownRecipes = new HashSet<string>(), m_knownMaterial = new HashSet<string>();
    public Inventory inv = new Inventory(); public List<Food> foods = new List<Food>(); public SEMan se = new SEMan(); public Skills skills = new Skills(); public Biome biome = Biome.Swamp;
    public override bool IsPlayer() => true; public bool TakeInput() => !TextInput.IsVisible();
    public float stamina = 50, maxStamina = 120, bodyArmor = 33;
    public float GetStamina() => stamina; public float GetMaxStamina() => maxStamina; public float GetEitr() => eitr; public float GetMaxEitr() => maxEitr; public float eitr, maxEitr;
    public float GetBodyArmor() => bodyArmor; public float GetMaxCarryWeight() => 300; public Biome GetCurrentBiome() => biome;
    public List<Food> GetFoods() => foods; public Inventory GetInventory() => inv; public SEMan GetSEMan() => se; public Skills GetSkills() => skills;
}
public enum PlayerStatType { Deaths, EnemyKills }
public class PlayerStats { public Dictionary<PlayerStatType, float> m_stats = new Dictionary<PlayerStatType, float> { [PlayerStatType.EnemyKills] = 9, [PlayerStatType.Deaths] = 7 }; }
public class PlayerProfile { public const int c_RawStats = 1; public object m_playerStats = new[] { null, new PlayerStats() }; }
public class Game { public static Game instance = new Game(); public PlayerProfile profile = new PlayerProfile(); public PlayerProfile GetPlayerProfile() => profile; }
