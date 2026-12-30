using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using VikingCoach.Core.Ai;

namespace VikingCoach.Core
{
    /// <summary>Vài phép của Unity mà Core không tự làm được. Plugin cung cấp.</summary>
    public interface IUnity
    {
        IEnumerable<object> All(Type type);
        object InParent(object component, Type type);
        object Position(object component);
    }

    /// <summary>
    /// Nơi DUY NHẤT biết tên class/field của Valheim. Đọc bằng reflection nên:
    /// build không cần file game, và khi game đổi API thì chỉ phần dữ liệu liên quan bị trống.
    /// Chỉ đọc: không được thêm lệnh ghi field hay gọi hàm làm thay đổi trạng thái game ở đây.
    /// </summary>
    public sealed class GameReader
    {
        const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        readonly Func<string, Type> _resolve;
        readonly Func<object, bool> _alive;
        // Tìm class và thành viên rất chậm so với đọc giá trị, mà mỗi giây đọc hàng nghìn lần, nên kết quả tìm được nhớ lại.
        readonly Dictionary<string, Type> _types = new Dictionary<string, Type>();
        readonly Dictionary<(Type, string), Member> _cache = new Dictionary<(Type, string), Member>();
        readonly Dictionary<(Type, Type, bool), MethodInfo> _access = new Dictionary<(Type, Type, bool), MethodInfo>();
        readonly HashSet<string> _missing = new HashSet<string>();

        /// <summary>Mỗi thành viên thiếu hoặc lỗi được báo đúng một lần.</summary>
        public event Action<string> Problem;
        public IReadOnlyCollection<string> Missing => _missing;

        /// <param name="alive">Unity coi object đã hủy là null dù tham chiếu C# còn, nên plugin phải truyền phép kiểm tra riêng.</param>
        public GameReader(Func<string, Type> typeResolver, Func<object, bool> alive) { _resolve = typeResolver; _alive = alive; }

        // ---------- tầng truy cập ----------
        void Report(string what) { if (_missing.Add(what)) Problem?.Invoke(what); }

        sealed class Member { public FieldInfo Field; public PropertyInfo Property; public MethodInfo Method; public object[] Defaults; }

        /// <summary>Không nhớ lần tìm hụt: assembly của game có thể được nạp muộn hơn.</summary>
        Type _type(string name)
        {
            if (_types.TryGetValue(name, out var t)) return t;
            t = _resolve(name);
            if (t != null) _types[name] = t;
            return t;
        }

        /// <summary>null nếu class không có thành viên này.</summary>
        Member Find(Type t, string name)
        {
            if (_cache.TryGetValue((t, name), out var found)) return found;
            MemberInfo m = null;
            for (var b = t; b != null && m == null; b = b.BaseType)
                m = (MemberInfo)b.GetField(name, All) ?? (MemberInfo)b.GetProperty(name, All)
                    ?? b.GetMethods(All).Where(x => x.Name == name && x.GetParameters().All(a => a.IsOptional))
                        .OrderBy(x => x.GetParameters().Length).FirstOrDefault();
            if (m != null)
            {
                found = new Member { Field = m as FieldInfo, Property = m as PropertyInfo, Method = m as MethodInfo };
                if (found.Method != null) found.Defaults = found.Method.GetParameters().Select(a => a.DefaultValue).ToArray();
            }
            _cache[(t, name)] = found;
            return found;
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
                if (m.Field != null) return m.Field.GetValue(target);
                return m.Property != null ? m.Property.GetValue(target, null) : m.Method.Invoke(target, m.Defaults);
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

        // Ba danh sách lớn dưới đây dài cả nghìn phần tử. Mỗi bước của vòng lặp chỉ xử lý một phần tử (null nếu phần tử đó không dùng được),
        // để plugin rải việc đọc ra nhiều khung hình thay vì làm game đứng lại.

        /// <summary>ObjectDB đang dùng. Đổi sang object khác nghĩa là game đã nạp lại, phải đọc lại danh sách.</summary>
        public object Database() { var db = Static("ObjectDB", "instance"); return Alive(db) ? db : null; }

        public List<CatalogItem> ReadCatalog(object player) => CatalogSteps(player).Where(x => x != null).ToList();
        public List<CraftRecipe> ReadRecipes() => RecipeSteps().Where(x => x != null).ToList();
        public List<Conversion> ReadConversions() => ConversionSteps().Where(x => x != null).ToList();

        /// <summary>Chỉ số mọi món đồ trong ObjectDB.</summary>
        public IEnumerable<CatalogItem> CatalogSteps(object player)
        {
            var known = KnownItems(player);
            var dropType = _type("ItemDrop");
            if (dropType == null) { Report("ItemDrop"); yield break; }
            MethodInfo getComponent = null;
            foreach (var prefab in Each(Get(Static("ObjectDB", "instance"), "m_items")).ToList())
            {
                if (!_alive(prefab)) { yield return null; continue; }
                if (getComponent == null) getComponent = prefab.GetType().GetMethod("GetComponent", new[] { typeof(Type) });
                if (getComponent == null) { Report("GameObject.GetComponent(Type)"); break; }
                var data = Get(getComponent.Invoke(prefab, new object[] { dropType }), "m_itemData");
                var sh = Get(data, "m_shared");
                var id = S(Get(sh, "m_name"));
                // Đòn đánh của quái cũng nằm trong ObjectDB nhưng không có icon.
                if (!id.StartsWith("$item_") || !Each(Get(sh, "m_icons")).Any()) { yield return null; continue; }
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
                yield return item;
            }
        }

        HashSet<string> KnownItems(object player) => new HashSet<string>(Each(Get(player, "m_knownRecipes")).Concat(Each(Get(player, "m_knownMaterial"))).Select(S));

        // ---------- công thức, tiến trình, rương nhà ----------

        /// <summary>Đọc ObjectDB.m_recipes. Bỏ vật liệu "idol" vì chỉ bàn nâng cấp đặc biệt mới thu, nhưng giữ lại bậc của nó.</summary>
        public IEnumerable<CraftRecipe> RecipeSteps()
        {
            foreach (var raw in Each(Get(Static("ObjectDB", "instance"), "m_recipes")).ToList())
            {
                if (!_alive(raw) || !B(Get(raw, "m_enabled"))) { yield return null; continue; }
                var r = new CraftRecipe { ItemId = Drop(Get(raw, "m_item")), StationLevel = Math.Max(1, (int)F(Get(raw, "m_minStationLevel"))), Amount = Math.Max(1, (int)F(Get(raw, "m_amount"))) };
                // Công thức chỉ cần một trong nhiều loại nguyên liệu (cá, trứng...) không phải đồ mặc.
                if (r.ItemId.Length == 0 || B(Get(raw, "m_requireOnlyOneIngredient"))) { yield return null; continue; }
                var station = Get(raw, "m_craftingStation");
                if (station != null && _alive(station)) { r.Station = S(Get(station, "m_name")); r.StationName = Localize(r.Station); }
                foreach (var need in Each(Get(raw, "m_resources")))
                {
                    var id = Drop(Get(need, "m_resItem"));
                    const string idol = "upgrader_tier";
                    var at = id.IndexOf(idol, StringComparison.Ordinal) + idol.Length;
                    if (at >= idol.Length && at < id.Length && char.IsDigit(id[at])) { r.IdolTier = id[at] - '0'; continue; }
                    if (id.Length == 0 || B(Get(need, "m_upgraderResource"))) continue;
                    r.Needs.Add(new Need { Id = id, Name = Localize(id), Amount = (int)F(Get(need, "m_amount")), PerLevel = (int)F(Get(need, "m_amountPerLevel")) });
                }
                yield return r;
            }
        }

        /// <summary>Nướng, xay, ủ: đọc từ các prefab bếp, lò nướng, cối xay, thùng ủ.</summary>
        public IEnumerable<Conversion> ConversionSteps()
        {
            var made = new HashSet<string>();
            var kinds = new[] { "CookingStation", "Smelter", "Fermenter" }.Select(_type).Where(t => t != null).ToList();
            if (kinds.Count < 3) Report("CookingStation, Smelter or Fermenter");
            MethodInfo getComponent = null;
            foreach (var prefab in Each(Get(Static("ZNetScene", "instance"), "m_prefabs")).ToList())
            {
                yield return null;
                if (!_alive(prefab)) continue;
                if (getComponent == null) getComponent = prefab.GetType().GetMethod("GetComponent", new[] { typeof(Type) });
                if (getComponent == null) { Report("GameObject.GetComponent(Type)"); break; }
                foreach (var kind in kinds)
                {
                    var station = getComponent.Invoke(prefab, new object[] { kind });
                    if (!Alive(station)) continue;
                    foreach (var c in Each(Get(station, "m_conversion")))
                    {
                        string from = Drop(Get(c, "m_from")), to = Drop(Get(c, "m_to"));
                        if (from.Length > 0 && to.Length > 0 && made.Add(to))
                            yield return new Conversion { From = from, To = to, FromName = Localize(from), ToName = Localize(to), StationName = Localize(S(Get(station, "m_name"))), Produced = kind.Name == "Fermenter" ? Math.Max(1, (int)F(Get(c, "m_producedItems"))) : 1 };
                    }
                }
            }
        }

        string Drop(object drop) => Alive(drop) ? S(Get(Get(Get(drop, "m_itemData"), "m_shared"), "m_name")) : "";

        /// <summary>Chỉ đếm số người đang trên server, không đọc tên hay bất cứ thứ gì khác của họ. 1 nếu không biết.</summary>
        public int PlayersOnline() => Math.Max(1, Each(Get(Static("ZNet", "instance"), "GetPlayerList")).Count());

        /// <summary>Ví dụ "1.0.21"; rỗng nếu không đọc được.</summary>
        public string GameVersion()
        {
            var version = Static("Version", "CurrentVersion");
            return version == null ? "" : (int)F(Get(version, "m_major")) + "." + (int)F(Get(version, "m_minor")) + "." + (int)F(Get(version, "m_patch"));
        }

        public WorldState ReadWorld(object player)
        {
            var w = new WorldState { Known = KnownItems(player) };
            w.Keys.AddRange(Each(Get(Static("ZoneSystem", "instance"), "GetGlobalKeys")).Select(S));
            w.GameVersion = GameVersion();
            if (Get(player, "m_knownStations") is IDictionary stations)
                foreach (DictionaryEntry kv in stations) w.Stations[S(kv.Key)] = (int)F(kv.Value);
            return w;
        }

        /// <summary>Mã nhận ra thế giới, để kho nhà của server này không lẫn sang server khác. Rỗng nếu không đọc được.</summary>
        public string WorldId() { var id = S(Get(Static("ZNet", "instance"), "GetWorldUID")); return id == "0" ? "" : id; }

        /// <summary>
        /// Đếm đồ trong các rương quanh giường của người chơi. null nếu đang không đứng gần giường, lúc đó game có thể chưa tải đủ rương.
        /// Chỉ tính rương do người chơi dựng mà nhân vật này mở được: rương riêng của người khác và rương trong ward không có quyền đều bị bỏ.
        /// </summary>
        public Dictionary<string, int> ReadHome(object player, IUnity unity, float near, float radius)
        {
            Dictionary<string, int> total = null;
            foreach (var t in HomeSteps(player, unity, near, radius)) total = t;
            return total;
        }

        /// <summary>Như ReadHome, mỗi bước một rương. Mọi bước trả về cùng một bảng đang cộng dở; không có bước nào nghĩa là không ở gần giường.</summary>
        public IEnumerable<Dictionary<string, int>> HomeSteps(object player, IUnity unity, float near, float radius)
        {
            var profile = Get(Static("Game", "instance"), "GetPlayerProfile");
            if (!B(Get(profile, "HaveCustomSpawnPoint"))) yield break;
            var bed = Get(profile, "GetCustomSpawnPoint");
            float Away(object position)
            {
                if (position == null || bed == null) return float.MaxValue;
                float x = F(Get(position, "x")) - F(Get(bed, "x")), y = F(Get(position, "y")) - F(Get(bed, "y")), z = F(Get(position, "z")) - F(Get(bed, "z"));
                return (float)Math.Sqrt(x * x + y * y + z * z);
            }
            if (Away(unity.Position(player)) > near) yield break;
            Type container = _type("Container"), piece = _type("Piece"), ship = _type("Ship"), ward = _type("PrivateArea");
            if (container == null || piece == null || ward == null) { Report("Container, Piece or PrivateArea"); yield break; }
            var id = Get(player, "GetPlayerID");
            var total = new Dictionary<string, int>();
            yield return total;
            foreach (var chest in unity.All(container).ToList())
            {
                yield return total;
                if (!_alive(chest)) continue; // rương bị phá trong lúc đang đếm dở
                var at = unity.Position(chest);
                if (Away(at) > radius || Alive(Get(chest, "m_wagon")) || (ship != null && unity.InParent(chest, ship) != null)) continue;
                var built = unity.InParent(chest, piece);
                if (built == null || !B(Get(built, "IsPlacedByPlayer")) || !Allowed(container, chest, id)) continue;
                if (B(Get(chest, "m_checkGuardStone")) && !Allowed(ward, null, at)) continue;
                foreach (var item in Each(Get(Get(chest, "GetInventory"), "GetAllItems")))
                {
                    var name = S(Get(Get(item, "m_shared"), "m_name"));
                    if (name.Length > 0) total[name] = (total.TryGetValue(name, out var n) ? n : 0) + Math.Max(1, (int)F(Get(item, "m_stack")));
                }
            }
        }

        bool Alive(object o) => o != null && _alive(o);

        /// <summary>
        /// Gọi CheckAccess: tham số đầu là điều cần hỏi, mọi bool còn lại là false. Quan trọng với ward, vì flash = true sẽ làm ward nháy sáng.
        /// Không gọi được thì coi như KHÔNG có quyền.
        /// </summary>
        bool Allowed(Type type, object target, object ask)
        {
            var key = (type, ask?.GetType(), target == null);
            if (!_access.TryGetValue(key, out var m))
                _access[key] = m = type.GetMethods(All).Where(x => x.Name == "CheckAccess" && x.ReturnType == typeof(bool) && x.IsStatic == (target == null))
                    .FirstOrDefault(x => x.GetParameters().Length > 0 && x.GetParameters()[0].ParameterType.IsInstanceOfType(ask));
            if (m == null) { Report(type.Name + ".CheckAccess"); return false; }
            var args = m.GetParameters().Select((a, i) => i == 0 ? ask : a.ParameterType == typeof(bool) ? false : a.HasDefaultValue ? a.DefaultValue : a.ParameterType.IsValueType ? Activator.CreateInstance(a.ParameterType) : null).ToArray();
            try { return (bool)m.Invoke(target, args); }
            catch (Exception e) { Report(type.Name + ".CheckAccess (" + (e.InnerException ?? e).GetType().Name + ")"); return false; }
        }

        /// <summary>Tên và mô tả hiệu ứng, một dòng ngắn, bỏ thẻ màu.</summary>
        static readonly System.Text.RegularExpressions.Regex Tags = new System.Text.RegularExpressions.Regex("<[^>]*>");
        string Describe(object effect)
        {
            if (effect == null || !_alive(effect)) return "";
            var text = Localize(S(Get(effect, "m_name"))) + ": " + Localize(S(Get(effect, "GetTooltipString")));
            text = Tags.Replace(text, "").Replace("\r", "").Trim().Replace("\n", ", ").Trim(' ', ':', ',');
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
