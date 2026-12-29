using System.Collections.Generic;
using System.Globalization;

namespace VikingCoach.Core
{
    public enum HudLanguage { Vietnamese, English }

    /// <summary>Mọi chuỗi hiển thị trên HUD. Thêm khóa mới thì phải có đủ [vi, en]; test sẽ kiểm tra.</summary>
    public static class Text
    {
        public static HudLanguage Language = HudLanguage.Vietnamese;

        public static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            ["panel.vitals"] = new[] { "Chỉ số", "Vitals" },
            ["panel.food"] = new[] { "Đồ ăn", "Food" },
            ["panel.gear"] = new[] { "Trang bị", "Gear" },
            ["panel.coach"] = new[] { "Gợi ý", "Coach" },
            ["panel.session"] = new[] { "Phiên chơi", "Session" },
            ["panel.craft"] = new[] { "Chế đồ tiếp theo", "Craft next" },
            ["panel.meal"] = new[] { "Bếp", "Kitchen" },
            ["meal.aside"] = new[] { "{0} người, {1} bữa", "{0} people, {1} meals" }, ["meal.mine"] = new[] { "Bạn nên ăn: {0}.", "You should eat: {0}." },
            ["meal.none"] = new[] { "Chưa mở được món nào để nấu.", "No recipe within reach yet." }, ["meal.name"] = new[] { "{0} x{1} ({2})", "{0} x{1} ({2})" },
            ["meal.feast"] = new[] { "Tiệc {0}, {1} suất ({2})", "Feast {0}, {1} portions ({2})" }, ["meal.ready"] = new[] { "{0}: đủ nguyên liệu.", "{0}: ingredients ready." },
            ["meal.plant"] = new[] { "Trồng thêm: {0}.", "Plant more: {0}." }, ["meal.hp"] = new[] { "{0} máu", "{0} hp" }, ["meal.st"] = new[] { "{0} thể lực", "{0} stamina" }, ["meal.ei"] = new[] { "{0} eitr", "{0} eitr" },
            ["src.farm"] = new[] { "trồng", "grow" }, ["src.fish"] = new[] { "câu cá", "fishing" }, ["src.sea"] = new[] { "ngoài biển", "at sea" }, ["src.keep"] = new[] { "nuôi", "keep" }, ["src.trade"] = new[] { "Bog Witch bán", "Bog Witch" },
            ["pick.Farmer"] = new[] { "Nông dân", "Farmer" }, ["prof.team"] = new[] { "Nấu cho: {0}", "Cook for: {0}" }, ["prof.team.auto"] = new[] { "tự đếm người online ({0})", "players online ({0})" }, ["prof.team.n"] = new[] { "{0} người", "{0} people" }, ["prof.meals"] = new[] { "Mỗi người {0} bữa", "{0} meals each" },
            ["craft.wait"] = new[] { "Đang xem công thức...", "Reading recipes..." },
            ["craft.none"] = new[] { "Chưa có món nào đáng làm hơn đồ đang mặc.", "Nothing craftable beats your current gear." },
            ["craft.nohome"] = new[] { "Chưa tính đồ trong rương. Ngủ ở giường nhà, rồi đứng gần đó vài giây.", "Chests not counted yet. Claim your bed at home and stand near it for a few seconds." },
            ["craft.old"] = new[] { "Rương nhà xem lần cuối {0} trước.", "Home chests last seen {0} ago." },
            ["craft.version"] = new[] { "Game bản {0}, dữ liệu gốc của mod là bản {1}. Chỉ số vẫn đúng; nơi có vật liệu có thể đã đổi, nên cập nhật mod.", "Game is {0}, mod data is based on {1}. Stats are still right; material sources may have moved, so update the mod." },
            ["ai.waiting"] = new[] { "Chạm giới hạn lượt gọi, tự gửi tiếp sau vài giây...", "Rate limit hit, resuming in a few seconds..." },
            ["craft.resist"] = new[] { "{0} cần kháng {1}, bạn chưa có áo hay thuốc nào.", "{0} needs {1} resistance and you have no gear or potion for it." },
            ["resist.Poison"] = new[] { "độc", "poison" },
            ["resist.Frost"] = new[] { "lạnh", "frost" },
            ["resist.Fire"] = new[] { "lửa", "fire" },
            ["gear.upgrade"] = new[] { "{0} lên cấp {1}", "{0} to level {1}" },
            ["gear.home"] = new[] { "{0}: có sẵn trong rương nhà.", "{0}: already in a home chest." },
            ["gear.ready"] = new[] { "{0}: đủ đồ, làm được ngay.", "{0}: ready to craft." },
            ["gear.ready.at"] = new[] { "{0}: đủ đồ. Làm ở {1} cấp {2}.", "{0}: ready. Craft at {1} level {2}." },
            ["gear.station"] = new[] { "{0}: đủ đồ, nhưng cần {1} cấp {2} (đang có cấp {3}).", "{0}: materials ready, but needs {1} level {2} (you have {3})." },
            ["gear.station.none"] = new[] { "{0}: đủ đồ, nhưng cần dựng {1} cấp {2}.", "{0}: materials ready, but needs a {1} at level {2}." },
            ["gear.touch"] = new[] { "{0}: đủ đồ. Nhặt {1} trong rương một lần để mở công thức.", "{0}: materials ready. Pick up {1} from the chest once to unlock it." },
            ["gear.short"] = new[] { "{0}: còn thiếu {1}.", "{0}: missing {1}." },
            ["gear.switch.later"] = new[] { "{0} mở từ {1}, nhóm đang ở {2}. Trước mắt nâng đồ đang có.", "{0} opens in {1}; your group is at {2}. Improve what you have for now." },
            ["ago.min"] = new[] { "{0} phút", "{0} min" },
            ["ago.hour"] = new[] { "{0} giờ", "{0} h" },
            ["ago.day"] = new[] { "{0} ngày", "{0} d" },
            ["prof.pick"] = new[] { "Chọn nhanh lối chơi, không cần AI:", "Pick a playstyle, no AI needed:" },
            ["pick.Auto"] = new[] { "Tự động", "Auto" },
            ["pick.Tank"] = new[] { "Đỡ đòn", "Tank" },
            ["pick.Balanced"] = new[] { "Cân bằng", "Balanced" },
            ["pick.Stamina"] = new[] { "Né, bắn", "Agile" },
            ["pick.Mage"] = new[] { "Phép", "Mage" },
            ["ai.tool.plan"] = new[] { "Đang tính đồ nên chế...", "Working out what to craft..." },
            ["ai.zdr.on"] = new[] { "[x] Chỉ dùng nơi không lưu log", "[x] Only hosts that keep no logs" },
            ["ai.zdr.off"] = new[] { "[  ] Chỉ dùng nơi không lưu log", "[  ] Only hosts that keep no logs" },
            ["hp"] = new[] { "Máu", "Health" },
            ["stamina"] = new[] { "Thể lực", "Stamina" },
            ["eitr"] = new[] { "Eitr", "Eitr" },
            ["armor"] = new[] { "Giáp {0}", "Armor {0}" },
            ["weight"] = new[] { "Sức nặng", "Weight" },
            ["food.empty"] = new[] { "Ô trống", "Empty slot" },
            ["gear.none"] = new[] { "Chưa mặc gì", "Nothing equipped" },
            ["deaths.session"] = new[] { "Số lần chết", "Deaths" },
            ["deaths.value"] = new[] { "{0} (tổng {1})", "{0} ({1} total)" },
            ["damage"] = new[] { "Máu đã mất", "Health lost" },
            ["life"] = new[] { "Mạng hiện tại", "Current life" },
            ["last.killer"] = new[] { "Lần chết cuối", "Last death" },
            ["coach.ok"] = new[] { "Ổn cả, đi tiếp thôi.", "All good. Carry on." },
            ["killer.player"] = new[] { "người chơi khác", "another player" },
            ["killer.unknown"] = new[] { "không rõ", "unknown" },

            ["tip.hp"] = new[] { "Máu còn {0}%. Lùi lại hồi máu.", "Health at {0}%. Back off and heal." },
            ["tip.food.eat"] = new[] { "Trống {0} ô đồ ăn. Ăn {1}.", "{0} food slot(s) empty. Eat {1}." },
            ["tip.food.none"] = new[] { "Trống {0} ô đồ ăn, trong túi không có món nào khác để ăn.", "{0} food slot(s) empty and no other food in your bag." },
            ["tip.food.refresh"] = new[] { "{0} còn {1}. Ăn lại được rồi.", "{0} has {1} left. You can eat it again." },
            ["tip.food.expiring"] = new[] { "{0} còn {1}, trong túi không có để ăn lại.", "{0} has {1} left and there is none in your bag." },
            ["tip.freezing"] = new[] { "Đang bị lạnh cóng. Uống thuốc kháng lạnh hoặc mặc đồ chống lạnh.", "You are freezing. Drink a frost resistance mead or wear cold-proof gear." },
            ["tip.poisoned"] = new[] { "Đang trúng độc. Đừng đánh tiếp khi máu thấp.", "You are poisoned. Don't keep fighting on low health." },
            ["tip.swamp.drink"] = new[] { "Đang ở Swamp: trong túi có thuốc kháng độc, uống đi.", "In the Swamp: you carry a poison resistance mead, drink it." },
            ["tip.swamp.none"] = new[] { "Đang ở Swamp mà không có thuốc kháng độc.", "In the Swamp without a poison resistance mead." },
            ["tip.repair"] = new[] { "{0} còn {1}% độ bền. Sửa sớm.", "{0} is at {1}% durability. Repair it soon." },
            ["tip.weight"] = new[] { "Túi đồ đầy {0}% sức nặng. Quá tải là không chạy được.", "Carrying {0}% of your limit. Over it you can't run." },
            ["tip.rested"] = new[] { "Chưa có buff Rested. Nghỉ cạnh lửa trong nhà để hồi thể lực nhanh hơn.", "No Rested buff. Rest by a sheltered fire for faster stamina regen." },
            ["tip.armor"] = new[] { "{0} trong túi giáp {1}, cao hơn {2} đang mặc ({3}). Cân nhắc cả hiệu ứng bộ.", "{0} in your bag has {1} armor versus {2} worn ({3}). Weigh set bonuses too." },
            ["tip.skill"] = new[] { "Skill {0} của bạn là {1}, còn {2} đang cầm chỉ {3}. Trận khó nên dùng {4}.", "Your {0} skill is {1} but the {2} in hand is only {3}. Use {4} for hard fights." },
            ["tip.death.killer"] = new[] { "{0} đã giết bạn {1} lần trong {2} lần chết gần nhất. {3}", "{0} killed you {1} times in your last {2} deaths. {3}" },
            ["tip.death.food"] = new[] { "{0}/{1} lần chết gần nhất bạn không ăn đủ 3 món. Ăn đủ trước khi đi.", "In {0} of your last {1} deaths you had fewer than 3 foods. Fill up before leaving." },

            ["tip.plan.wear"] = new[] { "{0} trong túi hợp lối chơi của bạn, mặc vào đi.", "{0} in your bag fits your plan. Put it on." },
            ["tip.plan.weapon"] = new[] { "Đang cầm {0}. Theo lối chơi của bạn thì dùng {1}.", "You are holding {0}. Your plan calls for {1}." },
            ["tip.plan.drift"] = new[] { "Bạn đặt lối chơi {0} nhưng gần đây chủ yếu dùng {1}. Nhấn {2} để chỉnh lại gợi ý.", "Your plan says {0} but lately you mostly use {1}. Press {2} to retune the hints." },

            ["style.Auto"] = new[] { "tự động", "automatic" }, ["style.Tank"] = new[] { "ưu tiên máu", "health first" }, ["style.Balanced"] = new[] { "cân bằng", "balanced" },
            ["style.Stamina"] = new[] { "ưu tiên thể lực", "stamina first" }, ["style.Mage"] = new[] { "ưu tiên eitr", "eitr first" },
            ["mute.rested"] = new[] { "chưa có Rested", "no Rested buff" }, ["mute.weight"] = new[] { "túi nặng", "heavy bag" }, ["mute.armor_upgrade"] = new[] { "giáp dày hơn trong túi", "thicker armor in bag" },
            ["mute.weapon_skill"] = new[] { "vũ khí lệch skill", "weapon and skill mismatch" }, ["mute.food_refresh"] = new[] { "ăn lại món", "refresh food" }, ["mute.food_empty"] = new[] { "ô đồ ăn trống", "empty food slot" },
            ["mute.death_food"] = new[] { "hay chết khi thiếu món ăn", "deaths with empty food slots" }, ["mute.death_killer"] = new[] { "quái hay giết bạn", "repeat killers" },
            ["mute.swamp_poison"] = new[] { "kháng độc ở Swamp", "Swamp poison resistance" }, ["mute.repair"] = new[] { "đồ sắp hỏng", "worn-out gear" },
            ["chg.goal"] = new[] { "Mục tiêu: {0}", "Goal: {0}" }, ["chg.food"] = new[] { "Đồ ăn: {0}", "Food: {0}" }, ["chg.skills"] = new[] { "Vũ khí chính: {0}", "Main weapons: {0}" },
            ["chg.items"] = new[] { "Đồ nhắm tới: {0}", "Target gear: {0}" }, ["chg.mute"] = new[] { "Tắt nhắc: {0}", "Muted: {0}" }, ["chg.unmute"] = new[] { "Bật lại: {0}", "Unmuted: {0}" },
            ["chg.hp"] = new[] { "Báo máu thấp khi dưới {0}%", "Low health warning below {0}%" }, ["chg.add"] = new[] { "Nhắc mới: {0} (khi {1})", "New reminder: {0} (when {1})" }, ["chg.remove"] = new[] { "Bỏ nhắc: {0}", "Removed: {0}" },
            ["when.weapon"] = new[] { "cầm {0}", "holding {0}" }, ["when.wearing"] = new[] { "đang mặc {0}", "wearing {0}" }, ["when.notwearing"] = new[] { "chưa mặc {0}", "not wearing {0}" }, ["when.inbag"] = new[] { "có {0} trong túi", "{0} in bag" },

            ["advice.Poisoned"] = new[] { "Mang thuốc kháng độc.", "Bring poison resistance." },
            ["advice.Freezing"] = new[] { "Mang thuốc kháng lạnh hoặc áo choàng chống lạnh.", "Bring frost resistance or a warm cape." },
            ["advice.Burning"] = new[] { "Mang thuốc kháng lửa và tránh vũng cháy.", "Bring fire resistance and avoid burning ground." },
            ["advice.Drowning"] = new[] { "Giữ thể lực khi bơi.", "Save stamina when swimming." },
            ["advice.Fall"] = new[] { "Cẩn thận dốc cao.", "Watch out for drops." },
            ["advice.Tree"] = new[] { "Đứng lệch hướng cây đổ.", "Stand clear of falling trees." },
            ["advice.default"] = new[] { "Vào trận với máu đầy, đủ 3 món ăn và chừa thể lực để né.", "Start fights at full health, with 3 foods and stamina left to dodge." },

            ["edit.title"] = new[] { "Chỉnh vị trí: {0}", "Edit layout: {0}" },
            ["edit.mouse"] = new[] { "Kéo bảng bằng chuột trái, chuột phải để ẩn/hiện.", "Drag panels with the left button, right-click to hide or show." },
            ["edit.nomouse"] = new[] { "Nhấn Esc mở menu game để hiện con trỏ, rồi kéo bảng.", "Press Esc to open the game menu and free the cursor, then drag." },
            ["edit.keys"] = new[] { "PgUp/PgDn chọn, mũi tên dịch (Shift nhanh), Delete ẩn/hiện, Home về mặc định, {0} lưu và thoát.", "PgUp/PgDn select, arrows nudge (Shift faster), Delete hide or show, Home reset, {0} save and exit." },
            ["edit.hidden"] = new[] { "(đang ẩn)", "(hidden)" },

            ["ai.title"] = new[] { "Chỉnh lối chơi", "Tune the coach" },
            ["ai.setup"] = new[] { "Chọn AI", "Choose an AI" },
            ["ai.training.No"] = new[] { "Không train", "No training" },
            ["ai.training.Yes"] = new[] { "Có train", "May train" },
            ["ai.training.Local"] = new[] { "Chạy trên máy", "On your PC" },
            ["ai.training.Unknown"] = new[] { "Chưa rõ", "Unclear" },
            ["ai.checked"] = new[] { "Điều khoản đọc ngày {0}, có thể đã đổi.", "Terms read on {0}; they may have changed." },
            ["ai.sent"] = new[] { "Mỗi câu hỏi gửi đi: lời bạn gõ, chỉ số, trang bị, đồ ăn, túi đồ, skill, thói quen chơi, lịch sử chết, khung gợi ý, boss nhóm đã hạ, vật liệu trong rương nhà, món nên nấu, số người đang online. Không gửi: tên nhân vật, người chơi khác, server, tọa độ.", "Each question sends: what you type, stats, gear, food, bag, skills, play habits, death history, hint setup, bosses your group defeated and materials in home chests, meals to cook and how many players are online. Not sent: character name, other players, server, coordinates." },
            ["ai.key"] = new[] { "API key", "API key" },
            ["ai.key.saved"] = new[] { "Đã lưu key. Dán key mới để thay.", "Key saved. Paste a new one to replace it." },
            ["ai.key.hint"] = new[] { "Dán key vào đây (Ctrl+V)", "Paste your key here (Ctrl+V)" },
            ["ai.key.none"] = new[] { "Không cần key", "No key needed" },
            ["ai.model"] = new[] { "Model", "Model" },
            ["ai.btn.getkey"] = new[] { "Lấy key", "Get a key" },
            ["ai.btn.policy"] = new[] { "Đọc điều khoản", "Read the terms" },
            ["ai.btn.models"] = new[] { "Xem model", "List models" },
            ["ai.btn.agree"] = new[] { "Đồng ý gửi dữ liệu trên tới {0}", "I agree to send this data to {0}" },
            ["ai.btn.settings"] = new[] { "Đổi AI", "Change AI" },
            ["ai.btn.clear"] = new[] { "Xóa chat", "Clear" },
            ["ai.btn.close"] = new[] { "Đóng", "Close" },
            ["ai.btn.send"] = new[] { "Gửi", "Send" },
            ["ai.btn.stop"] = new[] { "Dừng", "Stop" },
            ["ai.btn.profile"] = new[] { "Khung gợi ý", "Hint setup" },
            ["ai.btn.back"] = new[] { "Quay lại", "Back" },
            ["ai.btn.undo"] = new[] { "Hoàn tác", "Undo" },
            ["ai.btn.reset"] = new[] { "Đưa khung gợi ý về mặc định", "Reset hints to default" },
            ["ai.changed"] = new[] { "Đã chỉnh khung gợi ý", "Hint panel updated" },
            ["ai.undone"] = new[] { "Đã trả khung gợi ý về như trước.", "Hint panel restored." },
            ["ai.following"] = new[] { "Đang theo: {0}", "Following: {0}" },
            ["ai.following.none"] = new[] { "Đang dùng gợi ý mặc định", "Using default hints" },
            ["prof.title"] = new[] { "Khung gợi ý đang theo", "What the hints follow" },
            ["prof.empty"] = new[] { "Chưa chỉnh gì, khung đang chạy theo luật mặc định. Trò chuyện để chỉnh theo lối chơi của bạn.", "Nothing tuned yet, default rules apply. Chat to tune it to your playstyle." },
            ["prof.note"] = new[] { "Khung chạy ngay trên máy bạn, không gọi AI. Bấm một dòng nhắc riêng để xóa.", "This runs on your PC without calling the AI. Click a reminder to delete it." },
            ["prof.reminder"] = new[] { "{0} (khi {1})", "{0} (when {1})" },
            ["ai.input"] = new[] { "Bạn muốn chơi kiểu nào?", "How do you want to play?" },
            ["ai.intro"] = new[] { "Khung gợi ý đang lệch so với cách bạn muốn chơi? Kể mình nghe, mình sẽ chỉnh lại. Chỉnh xong thì khung tự chạy theo đó, không cần hỏi AI nữa.", "Hints not matching how you want to play? Tell me and I will retune them. After that the panel runs on its own, no AI needed." },
            ["ai.ask.1"] = new[] { "Gợi ý đang không hợp với mình", "The hints don't fit me" },
            ["ai.ask.2"] = new[] { "Mình muốn chuyển sang chơi phép", "I want to play a mage" },
            ["ai.ask.3"] = new[] { "Mình hay chết, chỉnh gợi ý giúp mình", "I keep dying, retune the hints" },
            ["ai.ask.4"] = new[] { "Bớt nhắc mấy thứ lặt vặt", "Fewer minor reminders" },
            ["ai.thinking"] = new[] { "Đang nghĩ...", "Thinking..." },
            ["ai.tool.items"] = new[] { "Đang tra chỉ số món đồ...", "Looking up item stats..." },
            ["ai.tool.loadout"] = new[] { "Đang so sánh bộ đồ...", "Comparing loadouts..." },
            ["ai.tool.deaths"] = new[] { "Đang xem lại các lần chết...", "Reviewing your deaths..." },
            ["ai.tool.update"] = new[] { "Đang chỉnh khung gợi ý...", "Updating the hints..." },
            ["ai.ready"] = new[] { "Coach đã trả lời. Nhấn {0} để xem.", "Coach has answered. Press {0} to read." },
            ["ai.models.loading"] = new[] { "Đang tải danh sách...", "Loading models..." },
            ["ai.models.nokey"] = new[] { "Chưa có key, nên đây chỉ là các model miễn phí đã biết. Chọn một model, rồi dán key ở bước sau.", "No key yet, so these are just the known free models. Pick one, then paste your key." },
            ["ai.models.known"] = new[] { "Các model miễn phí đã biết. Bấm để chọn.", "Known free models. Click to pick." },
            ["ai.models.pick"] = new[] { "Chỉ hiện model miễn phí. Bấm để chọn, gõ vào ô dưới để lọc.", "Free models only. Click to pick, type below to filter." },
            ["ai.disclaimer"] = new[] { "AI có thể sai. Chỉ số món đồ lấy từ game.", "AI can be wrong. Item stats come from the game." },
            ["ai.models.custom"] = new[] { "Mod không biết giá ở địa chỉ này, hãy tự kiểm tra model có miễn phí không.", "The mod cannot see prices at this address; check for yourself whether a model is free." },
            ["ai.models.none"] = new[] { "Không có model miễn phí nào khớp.", "No free model matches." },
            ["ai.models.paid"] = new[] { "Model này không nằm trong danh sách miễn phí, dùng có thể mất tiền.", "This model is not on the free list and may cost money." },
            ["ai.models.range"] = new[] { "{0}-{1} / {2}", "{0}-{1} / {2}" },
            ["ai.btn.prev"] = new[] { "Trước", "Previous" },
            ["ai.btn.next"] = new[] { "Sau", "Next" },
            ["ai.err.nokey"] = new[] { "Chưa có key. Bấm Lấy key, tạo key trên trang của {0}, rồi dán vào ô trên.", "No key yet. Use Get a key, create one on the {0} site, then paste it above." },
            ["ai.err.policy"] = new[] { "Model này chỉ chạy ở nơi có thể dùng dữ liệu để train, nên mod đã chặn. Chọn model khác.", "This model only runs on hosts that may train on your data, so the mod blocked it. Pick another." },
            ["ai.err.said"] = new[] { " Máy chủ báo: {0}", " Server says: {0}" },
            ["fix.key"] = new[] { "Nhập lại key", "Re-enter key" },
            ["fix.model"] = new[] { "Chọn model khác", "Pick a model" },
            ["fix.retry"] = new[] { "Thử lại", "Retry" },
            ["fix.provider"] = new[] { "Đổi AI", "Change AI" },
            ["ai.err.network"] = new[] { "Không kết nối được tới máy chủ AI. Kiểm tra mạng hoặc tường lửa đang chặn game.", "Could not reach the AI server. Check your connection, or a firewall blocking the game." },
            ["ai.err.key"] = new[] { "Key sai, hết hạn hoặc chưa được cấp quyền (lỗi {0}). Tạo key mới rồi dán lại.", "The key is wrong, expired or lacks access (error {0}). Create a new one and paste it." },
            ["ai.err.limit"] = new[] { "Hết lượt miễn phí lúc này (lỗi {0}). Chờ vài phút, hoặc đổi sang AI khác.", "Free limit reached for now (error {0}). Wait a few minutes or switch AI." },
            ["ai.err.credit"] = new[] { "Model này tính phí hoặc tài khoản hết tiền (lỗi {0}). Chọn model miễn phí.", "This model is paid or the account is out of credit (error {0}). Pick a free model." },
            ["ai.err.model"] = new[] { "Model này đã ngừng hoặc không tồn tại (lỗi {0}). Chọn model khác.", "This model is gone or does not exist (error {0}). Pick another." },
            ["ai.err.server"] = new[] { "Máy chủ AI đang trục trặc (lỗi {0}), không phải do bạn. Thử lại sau ít phút.", "The AI server is having trouble (error {0}); not your fault. Try again in a few minutes." },
            ["ai.err.list"] = new[] { "Không tải được danh sách (lỗi {0}). Dưới đây là các model miễn phí đã biết, chọn một model là dùng được.", "Could not load the list (error {0}). These known free models still work, pick one." },
            ["ai.err.other"] = new[] { "AI từ chối yêu cầu (lỗi {0}). Thử lại, hoặc chọn model khác.", "The AI rejected the request (error {0}). Retry or pick another model." },
            ["ai.err.format"] = new[] { "Câu trả lời của AI bị lỗi. Thử lại, hoặc chọn model khác.", "The AI's reply was broken. Retry or pick another model." },
            ["ai.err.empty"] = new[] { "AI không trả lời gì. Thử lại, hoặc chọn model khác.", "The AI returned nothing. Retry or pick another model." },
            ["ai.err.url"] = new[] { "Địa chỉ phải là https, hoặc http trên chính máy này. Đặt ở AI / CustomUrl.", "The address must be https, or http on this PC. Set it in AI / CustomUrl." },
        };

        static readonly Dictionary<string, string[]> Skills = new Dictionary<string, string[]>
        {
            ["Swords"] = new[] { "Kiếm", "Swords" }, ["Knives"] = new[] { "Dao", "Knives" },
            ["Clubs"] = new[] { "Chùy", "Clubs" }, ["Polearms"] = new[] { "Atgeir", "Polearms" },
            ["Spears"] = new[] { "Giáo", "Spears" }, ["Axes"] = new[] { "Rìu", "Axes" },
            ["Bows"] = new[] { "Cung", "Bows" }, ["Crossbows"] = new[] { "Nỏ", "Crossbows" },
            ["ElementalMagic"] = new[] { "Phép nguyên tố", "Elemental magic" },
            ["BloodMagic"] = new[] { "Phép máu", "Blood magic" }, ["Unarmed"] = new[] { "Tay không", "Unarmed" },
        };

        public static string Get(string key, params object[] args)
        {
            if (!Table.TryGetValue(key, out var row)) return key;
            var s = row[(int)Language];
            return args.Length == 0 ? s : string.Format(CultureInfo.InvariantCulture, s, args);
        }

        public static string Skill(string id) => Skills.TryGetValue(id, out var row) ? row[(int)Language] : id;

        public static string Advice(string hitType) =>
            Table.ContainsKey("advice." + hitType) ? Get("advice." + hitType) : Get("advice.default");

        public static string Killer(string id, string name, string hitType)
        {
            if (id == "player") return Get("killer.player");
            if (!string.IsNullOrEmpty(name)) return name;
            return string.IsNullOrEmpty(hitType) || hitType == "Undefined" ? Get("killer.unknown") : hitType;
        }

        public static string Num(float v) => v.ToString("0", CultureInfo.InvariantCulture);

        public static string Ago(float minutes) => minutes < 90 ? Get("ago.min", Num(minutes)) : minutes < 48 * 60 ? Get("ago.hour", Num(minutes / 60)) : Get("ago.day", Num(minutes / 1440));

        public static string Duration(float seconds)
        {
            var s = seconds < 0 ? 0 : (int)seconds;
            return s >= 3600 ? $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}" : $"{s / 60}:{s % 60:00}";
        }
    }
}
