using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using VikingCoach.Core.Ai;

namespace VikingCoach.Core
{
    /// <summary>
    /// Nơi DUY NHẤT biết tên class/field của Valheim. Đọc bằng reflection nên:
    /// build không cần file game, và khi game đổi API thì chỉ phần dữ liệu liên quan bị trống.
    /// Chỉ đọc: không được thêm lệnh ghi field hay gọi hàm làm thay đổi trạng thái game ở đây.
    /// </summary>
    public sealed class GameReader
    {
        const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        readonly Func<string, Type> _type;
        readonly Func<object, bool> _alive;
        readonly Dictionary<string, MemberInfo> _cache = new Dictionary<string, MemberInfo>();
        readonly HashSet<string> _missing = new HashSet<string>();

        /// <summary>Mỗi thành viên thiếu hoặc lỗi được báo đúng một lần.</summary>
        public event Action<string> Problem;
        public IReadOnlyCollection<string> Missing => _missing;

        /// <param name="alive">Unity coi object đã hủy là null dù tham chiếu C# còn, nên plugin phải truyền phép kiểm tra riêng.</param>
        public GameReader(Func<string, Type> typeResolver, Func<object, bool> alive) { _type = typeResolver; _alive = alive; }

        // ---------- tầng truy cập ----------
        void Report(string what) { if (_missing.Add(what)) Problem?.Invoke(what); }

        MemberInfo Find(Type t, string name)
        {
            var key = t.FullName + "." + name;
            if (_cache.TryGetValue(key, out var m)) return m;
            for (var b = t; b != null && m == null; b = b.BaseType)
                m = (MemberInfo)b.GetField(name, All) ?? (MemberInfo)b.GetProperty(name, All)
                    ?? b.GetMethods(All).Where(x => x.Name == name && x.GetParameters().All(a => a.IsOptional))
                        .OrderBy(x => x.GetParameters().Length).FirstOrDefault();
            _cache[key] = m;
            return m;
        }

        /// <summary>Đọc field, property hoặc gọi hàm không cần tham số (kể cả khi mọi tham số đều có giá trị mặc định).</summary>
        object Get(object target, string name) => target == null ? null : Read(target.GetType(), target, name);
        object Static(string type, string name)
        {
            var t = _type(type);
            if (t == null) { Report(type); return null; }
            return Read(t, null, name);
        }

        object Read(Type t, object target, string name)
        {
            var m = Find(t, name);
            if (m == null) { Report(t.Name + "." + name); return null; }
            try
            {
                if (m is FieldInfo f) return f.GetValue(target);
                if (m is PropertyInfo p) return p.GetValue(target, null);
                var method = (MethodInfo)m;
                return method.Invoke(target, method.GetParameters().Select(a => a.DefaultValue).ToArray());
            }
            catch (Exception e) { Report(t.Name + "." + name + " (" + (e.InnerException ?? e).GetType().Name + ")"); return null; }
        }

        static float F(object v) { try { return v == null ? 0 : Convert.ToSingle(v); } catch (Exception) { return 0; } }
        static bool B(object v) => v is bool b && b;
        static string S(object v) => v?.ToString() ?? "";
        static IEnumerable<object> Each(object v) => v is IEnumerable e ? e.Cast<object>().Where(x => x != null) : Enumerable.Empty<object>();

        MethodInfo _localize;
        public string Localize(string token)
        {
            if (string.IsNullOrEmpty(token)) return "";
            var loc = Static("Localization", "instance");
            if (loc == null) return token;
            if (_localize == null) _localize = loc.GetType().GetMethod("Localize", new[] { typeof(string) });
            if (_localize == null) { Report("Localization.Localize(string)"); return token; }
            try { return (string)_localize.Invoke(loc, new object[] { token }) ?? token; }
            catch (Exception e) { Report("Localization.Localize (" + (e.InnerException ?? e).GetType().Name + ")"); return token; }
        }

        // ---------- dữ liệu ----------
        public object LocalPlayer()
        {
            var p = Static("Player", "m_localPlayer");
            return p != null && _alive(p) ? p : null;
        }

        /// <summary>HUD game đang bị người chơi ẩn (chụp ảnh).</summary>
        public bool HudHidden()
        {
            var hud = Static("Hud", "instance");
            return hud != null && B(Get(hud, "m_userHidden"));
        }

        public void ReadVitals(object player, PlayerSnapshot s)
        {
            s.Health = F(Get(player, "GetHealth"));
            s.MaxHealth = F(Get(player, "GetMaxHealth"));
            s.Stamina = F(Get(player, "GetStamina"));
            s.MaxStamina = F(Get(player, "GetMaxStamina"));
            s.Eitr = F(Get(player, "GetEitr"));
            s.MaxEitr = F(Get(player, "GetMaxEitr"));
            s.Dead = B(Get(player, "IsDead"));
        }

        public PlayerSnapshot ReadAll(object player)
        {
            var s = new PlayerSnapshot();
            ReadVitals(player, s);
            s.Armor = F(Get(player, "GetBodyArmor"));
            s.MaxWeight = F(Get(player, "GetMaxCarryWeight"));
            s.Biome = S(Get(player, "GetCurrentBiome"));

            foreach (var f in Each(Get(player, "GetFoods")))
            {
                var shared = Get(Get(f, "m_item"), "m_shared");
                var id = S(Get(shared, "m_name"));
                s.Foods.Add(new FoodInfo
                {
                    Id = id, Name = Localize(id), Icon = Get(Get(f, "m_item"), "GetIcon"), Remaining = F(Get(f, "m_time")), BurnTime = F(Get(shared, "m_foodBurnTime")),
                    Health = F(Get(f, "m_health")), Stamina = F(Get(f, "m_stamina")), Eitr = F(Get(f, "m_eitr"))
                });
            }

            var inv = Get(player, "GetInventory");
            s.Weight = F(Get(inv, "GetTotalWeight"));
            foreach (var item in Each(Get(inv, "GetAllItems")))
            {
                var shared = Get(item, "m_shared");
                if (shared == null) continue;
                var id = S(Get(shared, "m_name"));
                var i = new ItemInfo
                {
                    Id = id, Name = Localize(id), Type = S(Get(shared, "m_itemType")), Skill = S(Get(shared, "m_skillType")),
                    Stack = (int)F(Get(item, "m_stack")), Quality = (int)F(Get(item, "m_quality")), Equipped = B(Get(item, "m_equipped")),
                    UsesDurability = B(Get(shared, "m_useDurability")), Durability = F(Get(item, "m_durability")),
                    FoodHealth = F(Get(shared, "m_food")), FoodStamina = F(Get(shared, "m_foodStamina")),
                    FoodEitr = F(Get(shared, "m_foodEitr")), FoodBurnTime = F(Get(shared, "m_foodBurnTime"))
                };
                if (i.UsesDurability) i.MaxDurability = F(Get(item, "GetMaxDurability"));
                if (i.Equipped) i.Icon = Get(item, "GetIcon");
                if (i.IsArmorPiece) i.Armor = F(Get(item, "GetArmor"));
                s.Items.Add(i);
            }

            foreach (var e in Each(Get(Get(player, "GetSEMan"), "GetStatusEffects")))
            {
                var token = S(Get(e, "m_name"));
                s.Effects.Add(new EffectInfo { Id = S(Get(e, "name")) + " " + token, Name = Localize(token), Remaining = F(Get(e, "GetRemaningTime")) });
            }

            foreach (var sk in Each(Get(Get(player, "GetSkills"), "GetSkillList")))
            {
                var id = S(Get(Get(sk, "m_info"), "m_skill"));
                if (id.Length > 0) s.Skills[id] = F(Get(sk, "m_level"));
            }

            s.TotalDeaths = ReadTotalDeaths();
            return s;
        }

        /// <summary>
        /// 1.0 đổi PlayerProfile.m_playerStats từ một object thành tập hợp, phần gốc nằm ở chỉ số PlayerProfile.c_RawStats.
        /// Nhận cả hai dạng.
        /// </summary>
        int ReadTotalDeaths()
        {
            var profile = Get(Static("Game", "instance"), "GetPlayerProfile");
            var stats = Get(profile, "m_playerStats");
            if (stats == null) return -1;
            try
            {
                if (stats is IDictionary d) stats = d[Read(profile.GetType(), null, "c_RawStats")];
                else if (stats is IList l) stats = l[Convert.ToInt32(Read(profile.GetType(), null, "c_RawStats"))];
            }
            catch (Exception e) { Report("PlayerProfile.m_playerStats (" + e.GetType().Name + ")"); return -1; }
            if (!(Get(stats, "m_stats") is IDictionary map)) return -1;
            foreach (DictionaryEntry kv in map)
                if (kv.Key.ToString() == "Deaths") return (int)F(kv.Value);
            return 0;
        }

        // ---------- toàn bộ món đồ trong game, cho phần chat AI ----------

        /// <summary>Đọc ObjectDB. Tốn vài chục mili giây nên chỉ gọi khi agent cần, rồi giữ lại dùng.</summary>
        public List<CatalogItem> ReadCatalog(object player)
        {
            var known = new HashSet<string>(Each(Get(player, "m_knownRecipes")).Concat(Each(Get(player, "m_knownMaterial"))).Select(S));
            var dropType = _type("ItemDrop");
            var result = new List<CatalogItem>();
            if (dropType == null) { Report("ItemDrop"); return result; }
            MethodInfo getComponent = null;
            foreach (var prefab in Each(Get(Static("ObjectDB", "instance"), "m_items")))
            {
                if (!_alive(prefab)) continue;
                if (getComponent == null) getComponent = prefab.GetType().GetMethod("GetComponent", new[] { typeof(Type) });
                if (getComponent == null) { Report("GameObject.GetComponent(Type)"); break; }
                var data = Get(getComponent.Invoke(prefab, new object[] { dropType }), "m_itemData");
                var sh = Get(data, "m_shared");
                var id = S(Get(sh, "m_name"));
                // Đòn đánh của quái cũng nằm trong ObjectDB nhưng không có icon.
                if (!id.StartsWith("$item_") || !Each(Get(sh, "m_icons")).Any()) continue;
                var item = new CatalogItem
                {
                    Id = id, Name = Localize(id), Type = S(Get(sh, "m_itemType")), Skill = S(Get(sh, "m_skillType")), Known = known.Contains(id),
                    MaxQuality = Math.Max(1, (int)F(Get(sh, "m_maxQuality"))), Weight = F(Get(sh, "m_weight")), Move = F(Get(sh, "m_movementModifier")),
                    EitrRegen = F(Get(sh, "m_eitrRegenModifier")), Food = F(Get(sh, "m_food")), FoodStamina = F(Get(sh, "m_foodStamina")),
                    FoodEitr = F(Get(sh, "m_foodEitr")), FoodMinutes = F(Get(sh, "m_foodBurnTime")) / 60f,
                    SetId = S(Get(sh, "m_setName")), SetSize = (int)F(Get(sh, "m_setSize"))
                };
                if (item.IsArmor) { item.Armor = F(Get(sh, "m_armor")); item.ArmorPerLevel = F(Get(sh, "m_armorPerLevel")); }
                if (item.IsWeapon || item.Type == "Shield") item.Block = F(Get(sh, "m_blockPower"));
                if (item.IsWeapon)
                {
                    var dmg = Get(sh, "m_damages");
                    if (dmg != null)
                        foreach (var f in dmg.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance).Where(f => f.FieldType == typeof(float)))
                            if ((float)f.GetValue(dmg) > 0) item.Damage[f.Name.Replace("m_", "")] = (float)f.GetValue(dmg);
                    var attack = Get(sh, "m_attack");
                    item.AttackStamina = F(Get(attack, "m_attackStamina"));
                    item.AttackEitr = F(Get(attack, "m_attackEitr"));
                }
                foreach (var r in Each(Get(sh, "m_damageModifiers"))) item.Resist.Add(S(Get(r, "m_type")) + ":" + S(Get(r, "m_modifier")));
                if (item.SetSize > 0) item.SetEffect = Describe(Get(sh, "m_setStatusEffect"));
                item.Effect = Describe(Get(sh, "m_equipStatusEffect"));
                if (item.Effect.Length == 0 && item.Type == "Consumable") item.Effect = Describe(Get(sh, "m_consumeStatusEffect"));
                result.Add(item);
            }
            return result;
        }

        /// <summary>Tên và mô tả hiệu ứng, một dòng ngắn, bỏ thẻ màu.</summary>
        string Describe(object effect)
        {
            if (effect == null || !_alive(effect)) return "";
            var text = Localize(S(Get(effect, "m_name"))) + ": " + Localize(S(Get(effect, "GetTooltipString")));
            text = System.Text.RegularExpressions.Regex.Replace(text, "<[^>]*>", "").Replace("\r", "").Trim().Replace("\n", ", ").Trim(' ', ':', ',');
            return text.Length > 140 ? text.Substring(0, 140) + "..." : text;
        }

        /// <summary>Cú đánh cuối người chơi nhận. Người chơi khác chỉ được ghi là "player", không ghi tên.</summary>
        public HitInfo ReadLastHit(object player)
        {
            var hit = Get(player, "m_lastHit");
            if (hit == null) return new HitInfo();
            var info = new HitInfo { HitType = S(Get(hit, "m_hitType")) };
            var attacker = Get(hit, "GetAttacker");
            if (attacker == null || !_alive(attacker) || ReferenceEquals(attacker, player)) return info;
            if (B(Get(attacker, "IsPlayer"))) { info.KillerId = "player"; return info; }
            info.KillerId = S(Get(attacker, "m_name"));
            info.KillerName = Localize(info.KillerId);
            return info;
        }
    }
}
