using System;
using System.Collections.Generic;
using System.Linq;

namespace VikingCoach.Core.Ai
{
    public enum Training { No, Yes, Local, Unknown }

    /// <summary>Everything: key miễn phí dùng được mọi model bên đó liệt kê. KnownOnly: chỉ các model trong Free. ZeroPrice: theo giá trong danh sách.</summary>
    public enum FreeRule { Everything, KnownOnly, ZeroPrice }

    /// <summary>
    /// Nhà cung cấp AI, đều dùng chuẩn OpenAI chat completions.
    /// Điều khoản dữ liệu là lời hứa với người dùng: chỉ sửa sau khi đọc trang gốc, và cập nhật Checked cùng docs/AI_PROVIDERS.md.
    /// Đổi Checked thì người dùng phải đọc và đồng ý lại.
    /// </summary>
    public sealed class Provider
    {
        public string Id = "", Name = "", BaseUrl = "", Model = "", KeyUrl = "", PolicyUrl = "", Checked = "", KeyHint = "";
        public Training Training;
        public string[] Policy = { "", "" };
        public bool NeedsKey = true;
        /// <summary>Model đã biết là có gói miễn phí tại ngày Checked. Hiện được cả khi chưa có key hoặc tải danh sách bị lỗi.</summary>
        public string[] Free = new string[0];
        /// <summary>Chỗ lấy danh sách model nếu khác BaseUrl + "/models". "none" = bên này không có.</summary>
        public string ModelsUrl = "";
        /// <summary>Tên header chứa key khi lấy danh sách, trống = Authorization: Bearer.</summary>
        public string ModelsKeyHeader = "";

        /// <summary>Cách nhận ra model miễn phí của bên này.</summary>
        public FreeRule Rule;

        /// <summary>Dùng cho tên người chơi tự gõ, để cảnh báo trước khi tốn tiền.</summary>
        public bool MayCost(string model) => Rule != FreeRule.Everything && model.Length > 0 && !Free.Contains(model) && !_seenFree.Contains(model)
            && !model.EndsWith(":free", StringComparison.Ordinal) && !(Rule == FreeRule.KnownOnly && model.StartsWith("gemma-", StringComparison.Ordinal));

        readonly HashSet<string> _seenFree = new HashSet<string>();

        /// <summary>
        /// Đọc danh sách model kiểu OpenAI ("data"/"id") và kiểu gốc của Gemini ("models"/"name"), CHỈ GIỮ MODEL MIỄN PHÍ.
        /// Ném FormatException nếu không phải JSON.
        /// </summary>
        public List<string> ParseModels(string json)
        {
            var root = MiniJson.Parse(json);
            var result = new List<string>();
            foreach (var m in MiniJson.List(root, "data").Concat(MiniJson.List(root, "models").Where(m => MiniJson.List(m, "supportedGenerationMethods").Contains("generateContent"))))
            {
                var id = new[] { "model_id", "id", "name" }.Select(k => MiniJson.Str(m, k)).FirstOrDefault(v => v.Length > 0) ?? "";
                // Danh sách nơi không lưu log (endpoints/zdr) gồm cả nơi giữ lại câu bị bộ lọc an toàn đánh dấu, và model không dùng được công cụ.
                if (MiniJson.Get(m, "safety_retention") is bool kept && kept) continue;
                if (MiniJson.Str(m, "model_id").Length > 0 && !MiniJson.Strings(m, "supported_parameters").Contains("tools")) continue;
                if (id.StartsWith("models/")) id = id.Substring(7);
                if (id.Length == 0 || !LooksLikeChat(id) || result.Contains(id)) continue;
                var price = MiniJson.Get(m, "pricing");
                if (Rule == FreeRule.ZeroPrice && MiniJson.Str(price, "prompt") == "0" && MiniJson.Str(price, "completion") == "0") _seenFree.Add(id);
                if (!MayCost(id)) result.Add(id);
            }
            return Sort(result);
        }

        public List<string> Sort(IEnumerable<string> models) =>
            models.OrderBy(m => { var i = Array.IndexOf(Free, m); return i >= 0 ? i : 100; }).ThenBy(m => m, StringComparer.Ordinal).ToList();

        public string PolicyText => Policy[(int)Text.Language];
        public string TrainingLabel => Text.Get("ai.training." + Training);

        public static readonly Provider[] All =
        {
            new Provider
            {
                Id = "groq", Name = "Groq", BaseUrl = "https://api.groq.com/openai/v1", Model = "openai/gpt-oss-120b", Free = new[] { "openai/gpt-oss-120b", "openai/gpt-oss-20b", "qwen/qwen3.8-27b" }, Training = Training.No, Checked = "2026-12-28",
                KeyUrl = "https://console.groq.com/keys", PolicyUrl = "https://console.groq.com/docs/legal/services-agreement",
                Policy = new[]
                {
                    "Hợp đồng dịch vụ cấm Groq dùng nội dung của bạn để train, trừ khi bạn cho phép. Mặc định không lưu; có thể giữ log tới 30 ngày khi xử lý sự cố hoặc nghi lạm dụng. Tắt hẳn được trong Data Controls. Yêu cầu từ 18 tuổi.",
                    "The services agreement bars Groq from training on your content unless you allow it. Not retained by default; logs may be kept up to 30 days for reliability or abuse checks. You can turn that off in Data Controls. 18+ only."
                }
            },
            new Provider
            {
                Id = "cloudflare", Name = "Cloudflare", BaseUrl = "https://api.cloudflare.com/client/v4/accounts/{account}/ai/v1", Model = "@cf/openai/gpt-oss-120b", Free = new[] { "@cf/openai/gpt-oss-120b", "@cf/openai/gpt-oss-20b" }, ModelsUrl = "none", Rule = FreeRule.KnownOnly, Training = Training.No, Checked = "2026-12-28",
                KeyUrl = "https://dash.cloudflare.com/?to=/:account/ai/workers-ai", PolicyUrl = "https://developers.cloudflare.com/workers-ai/platform/data-usage/", KeyHint = "Account ID:API token",
                Policy = new[]
                {
                    "Cloudflare cam kết không lưu nội dung lâu hơn mức cần để trả lời và không dùng để train. Miễn phí 10.000 neuron mỗi ngày. Dán theo dạng Account ID:API token (hai phần ngăn bằng dấu hai chấm).",
                    "Cloudflare commits to keeping content only as long as needed to answer and to not training on it. 10,000 free neurons a day. Paste it as Account ID:API token, separated by a colon."
                }
            },
            new Provider
            {
                Id = "openrouter", Name = "OpenRouter", BaseUrl = "https://openrouter.ai/api/v1", Model = "openrouter/free", Free = new[] { "openrouter/free" }, Rule = FreeRule.ZeroPrice, ModelsUrl = "https://openrouter.ai/api/v1/models?supported_parameters=tools", Training = Training.No, Checked = "2026-12-28",
                KeyUrl = "https://openrouter.ai/settings/keys", PolicyUrl = "https://openrouter.ai/docs/guides/privacy/provider-logging",
                Policy = new[]
                {
                    "OpenRouter chuyển tiếp tới nhiều bên, và một số model miễn phí có thể train. Mod luôn gửi kèm yêu cầu data_collection=deny để chỉ dùng bên không thu thập dữ liệu, nên đôi khi báo hết model phù hợp. Miễn phí 50 lượt/ngày.",
                    "OpenRouter forwards to many hosts and some free models may train. This mod always sends data_collection=deny so only hosts that do not collect data are used, which can sometimes leave no model available. 50 free requests a day."
                }
            },
            new Provider
            {
                Id = "gemini", Name = "Google AI Studio", BaseUrl = "https://generativelanguage.googleapis.com/v1beta/openai", Model = "gemini-3.5-flash-lite",
                Free = new[] { "gemini-3.5-flash-lite", "gemini-3.1-flash-lite", "gemini-3.8-flash", "gemini-4-hydrogen", "gemini-3.6-flash" }, ModelsUrl = "https://generativelanguage.googleapis.com/v1beta/models?pageSize=1000", ModelsKeyHeader = "x-goog-api-key", Rule = FreeRule.KnownOnly, Training = Training.Yes, Checked = "2026-12-28",
                KeyUrl = "https://aistudio.google.com/apikey", PolicyUrl = "https://ai.google.dev/gemini-api/terms",
                Policy = new[]
                {
                    "Gói miễn phí: Google dùng nội dung bạn gửi và câu trả lời để cải thiện sản phẩm và công nghệ học máy, người thật có thể đọc (đã gỡ khỏi tài khoản). Bật thanh toán cho project thì không dùng nữa. Yêu cầu từ 18 tuổi.",
                    "Free tier: Google uses your prompts and the replies to improve its products and machine learning, and human reviewers may read them (detached from your account). Not used once the project has billing enabled. 18+ only."
                }
            },
            new Provider
            {
                Id = "nvidia", Name = "NVIDIA NIM", BaseUrl = "https://integrate.api.nvidia.com/v1", Model = "openai/gpt-oss-120b", Training = Training.Yes, Checked = "2026-12-28",
                KeyUrl = "https://build.nvidia.com/settings/api-keys", PolicyUrl = "https://assets.ngc.nvidia.com/products/api-catalog/legal/NVIDIA%20API%20Trial%20Terms%20of%20Service.pdf",
                Policy = new[]
                {
                    "Chỉ dành để dùng thử. NVIDIA ghi lại nội dung gửi và câu trả lời để cải thiện sản phẩm, gồm cả model AI. NVIDIA yêu cầu không gửi thông tin cá nhân hay bí mật.",
                    "Trial use only. NVIDIA records prompts and replies to improve its products, including AI models, and asks you not to send personal or confidential information."
                }
            },
            new Provider
            {
                Id = "mistral", Name = "Mistral", BaseUrl = "https://api.mistral.ai/v1", Model = "mistral-small-latest", Training = Training.Yes, Checked = "2026-12-28",
                KeyUrl = "https://console.mistral.ai/", PolicyUrl = "https://help.mistral.ai/en/articles/455207-can-i-opt-out-of-my-input-or-output-data-being-used-for-training",
                Policy = new[]
                {
                    "Gói miễn phí: mặc định Mistral được dùng nội dung gửi và câu trả lời để train. Tắt được trong Admin, mục Privacy, công tắc Anonymous improvement data. Lưu 30 ngày để chống lạm dụng.",
                    "Free mode: by default Mistral may train on your prompts and the replies. You can switch it off in Admin, Privacy, Anonymous improvement data. Kept 30 days for abuse monitoring."
                }
            },
            new Provider
            {
                Id = "zai", Name = "Z.ai (GLM)", BaseUrl = "https://api.z.ai/api/paas/v4", Model = "glm-4.7-flash", Free = new[] { "glm-4.7-flash", "glm-4.5-flash" }, Rule = FreeRule.KnownOnly, Training = Training.Unknown, Checked = "2026-12-28",
                KeyUrl = "https://z.ai/manage-apikey/apikey-list", PolicyUrl = "https://docs.z.ai/legal-agreement/terms-of-use",
                Policy = new[]
                {
                    "Điều khoản nói không dùng nội dung gửi qua API để train nếu chưa được đồng ý, nhưng cùng văn bản lại giữ quyền dùng nội dung của người dùng cá nhân. Không rõ key cá nhân thuộc bên nào, nên hãy coi như có thể bị dùng.",
                    "The terms say API content is not used for training without consent, yet the same document reserves rights over individual users' content. It is unclear which applies to a personal key, so assume it may be used."
                }
            },
            new Provider
            {
                Id = "ollama", Name = "Ollama (máy bạn)", BaseUrl = "http://localhost:11434/v1", Model = "qwen3:8b", Training = Training.Local, Checked = "2026-12-28", NeedsKey = false,
                KeyUrl = "https://ollama.com/download", PolicyUrl = "https://ollama.com/download",
                Policy = new[]
                {
                    "Model chạy trên máy bạn, dữ liệu không rời khỏi máy và không cần key. Phải tự cài Ollama và tải model; tốn RAM hoặc VRAM nên có thể làm game chậm.",
                    "The model runs on your PC, nothing leaves it and no key is needed. You install Ollama and pull a model yourself; it uses RAM or VRAM and may slow the game."
                }
            },
            new Provider
            {
                Id = "custom", Name = "Địa chỉ khác", Training = Training.Unknown, Checked = "2026-12-28", NeedsKey = false,
                Policy = new[]
                {
                    "Dịch vụ tương thích OpenAI do bạn chọn, đặt ở AI / CustomUrl trong file cấu hình, ví dụ LM Studio trên máy: http://localhost:1234/v1. Mod không biết bên đó xử lý dữ liệu ra sao, hãy tự đọc điều khoản của họ.",
                    "An OpenAI-compatible service of your choice, set in AI / CustomUrl, e.g. LM Studio on this PC: http://localhost:1234/v1. This mod does not know how it handles data, so read its terms yourself."
                }
            }
        };

        /// <summary>Cloudflare cần mã tài khoản trong địa chỉ, nên key dán vào gồm hai phần "tài khoản:token".</summary>
        public static void Resolve(ref string url, ref string key)
        {
            if (!url.Contains("{account}")) return;
            var i = key.IndexOf(':');
            var account = i < 0 ? "" : key.Substring(0, i).Trim();
            url = url.Replace("{account}", System.Text.RegularExpressions.Regex.IsMatch(account, "^[0-9a-fA-F]{32}$") ? account : "unknown");
            key = i < 0 ? key : key.Substring(i + 1).Trim();
        }

        public static Provider Find(string id) => All.FirstOrDefault(p => p.Id == id) ?? All[0];

        /// <summary>Key và dữ liệu chỉ được đi qua kênh mã hóa, trừ khi máy chủ nằm ngay trên máy này.</summary>
        public static bool IsSafeUrl(string url) =>
            Uri.TryCreate(url, UriKind.Absolute, out var u) && u.UserInfo.Length == 0 && (u.Scheme == "https" || (u.Scheme == "http" && u.IsLoopback));

        /// <summary>Model không phải để trò chuyện, bỏ khỏi danh sách chọn.</summary>
        public static bool LooksLikeChat(string id) =>
            !new[] { "whisper", "tts", "embed", "guard", "image", "banana", "veo", "imagen", "audio", "rerank", "ocr", "aqa", "live", "robotics", "lyria", "computer-use", "omni" }
                .Any(x => id.IndexOf(x, StringComparison.OrdinalIgnoreCase) >= 0);
    }
}
