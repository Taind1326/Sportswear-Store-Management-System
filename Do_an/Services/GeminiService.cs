using System;
using System.Collections.Generic;
using System.Configuration;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Do_an.Services
{
    // Lỗi có thông báo thân thiện, hiển thị thẳng cho khách.
    public class GeminiException : Exception
    {
        public GeminiException(string thongBao) : base(thongBao) { }
    }

    public class GeminiService
    {
        private static readonly HttpClient Http;

        // Đã thử mức suy nghĩ mà model từ chối -> các lần sau bỏ qua luôn.
        private static volatile bool boMucSuyNghi;

        static GeminiService()
        {
            Http = new HttpClient { Timeout = TimeSpan.FromSeconds(25) };

            // Không gửi "Expect: 100-continue" để đỡ mất thêm một lượt chờ mạng mỗi request.
            Http.DefaultRequestHeaders.ExpectContinue = false;
        }

        private class KetQuaGui
        {
            public int Ma;
            public string NoiDung;
        }

        private readonly string apiKey;
        private readonly string model;
        private readonly string mucSuyNghi;

        public GeminiService()
        {
            apiKey = ConfigurationManager.AppSettings["Gemini:ApiKey"];
            model = ConfigurationManager.AppSettings["Gemini:Model"];
            mucSuyNghi = (ConfigurationManager.AppSettings["Gemini:ThinkingLevel"] ?? "")
                .Trim().ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(model)) model = "gemini-2.5-flash";
        }

        // luot: danh sách (role, text) với role là "user" hoặc "model".
        public async Task<string> TaoNoiDungAsync(
            string huongDan,
            IList<KeyValuePair<string, string>> luot)
        {
            if (string.IsNullOrWhiteSpace(apiKey) || apiKey.StartsWith("DAN_API_KEY"))
                throw new GeminiException("Trợ lý AI chưa được cấu hình. Vui lòng quay lại sau.");

            string url = "https://generativelanguage.googleapis.com/v1beta/models/"
                + Uri.EscapeDataString(model) + ":generateContent";

            bool dungMucSuyNghi = mucSuyNghi.Length > 0
                && mucSuyNghi != "off"
                && !boMucSuyNghi;

            bool daBoVi400 = false;
            KetQuaGui kq = null;

            for (int lan = 1; lan <= 3; lan++)
            {
                kq = await GuiAsync(url, TaoBody(huongDan, luot, dungMucSuyNghi))
                    .ConfigureAwait(false);

                if (kq.Ma >= 200 && kq.Ma < 300)
                {
                    if (daBoVi400) boMucSuyNghi = true;
                    return TrichVanBan(kq.NoiDung);
                }

                // Model không nhận cấu hình mức suy nghĩ: thử lại không kèm cấu hình.
                if (kq.Ma == 400 && dungMucSuyNghi)
                {
                    Trace.TraceWarning("Gemini từ chối thinkingConfig, thử lại không kèm.");
                    dungMucSuyNghi = false;
                    daBoVi400 = true;
                    continue;
                }

                // Máy chủ Google bận: chờ ngắn rồi thử lại.
                if ((kq.Ma == 500 || kq.Ma == 503) && lan < 3)
                {
                    await Task.Delay(800).ConfigureAwait(false);
                    continue;
                }

                break;
            }

            string noiDung = kq == null ? "" : (kq.NoiDung ?? "");
            Trace.TraceError("Gemini lỗi {0}: {1}", kq == null ? 0 : kq.Ma,
                noiDung.Length > 300 ? noiDung.Substring(0, 300) : noiDung);

            if (kq != null && kq.Ma == 429)
                throw new GeminiException(
                    "Trợ lý AI đang quá tải. Bạn vui lòng thử lại sau ít phút.");

            throw new GeminiException(
                "Trợ lý AI đang gặp sự cố. Bạn vui lòng thử lại sau nhé.");
        }

        private JObject TaoBody(
            string huongDan,
            IList<KeyValuePair<string, string>> luot,
            bool kemMucSuyNghi)
        {
            var cauHinh = new JObject
            {
                ["temperature"] = 0.4,
                ["maxOutputTokens"] = 1024
            };

            if (kemMucSuyNghi)
            {
                // Gemini 2.5 dùng thinkingBudget (0 = tắt); Gemini 3 trở lên dùng thinkingLevel.
                cauHinh["thinkingConfig"] =
                    model.StartsWith("gemini-2.5", StringComparison.OrdinalIgnoreCase)
                        ? new JObject { ["thinkingBudget"] = 0 }
                        : new JObject { ["thinkingLevel"] = mucSuyNghi };
            }

            return new JObject
            {
                ["system_instruction"] = new JObject
                {
                    ["parts"] = new JArray(new JObject { ["text"] = huongDan })
                },
                ["contents"] = new JArray(luot.Select(l => new JObject
                {
                    ["role"] = l.Key,
                    ["parts"] = new JArray(new JObject { ["text"] = l.Value })
                })),
                ["generationConfig"] = cauHinh
            };
        }

        private async Task<KetQuaGui> GuiAsync(string url, JObject body)
        {
            using (var yeuCau = new HttpRequestMessage(HttpMethod.Post, url))
            {
                // Khóa API đặt trong header, không đưa lên URL.
                yeuCau.Headers.Add("x-goog-api-key", apiKey);
                yeuCau.Content = new StringContent(
                    body.ToString(Formatting.None), Encoding.UTF8, "application/json");

                try
                {
                    using (HttpResponseMessage phanHoi =
                        await Http.SendAsync(yeuCau).ConfigureAwait(false))
                    {
                        return new KetQuaGui
                        {
                            Ma = (int)phanHoi.StatusCode,
                            NoiDung = await phanHoi.Content.ReadAsStringAsync()
                                .ConfigureAwait(false)
                        };
                    }
                }
                catch (TaskCanceledException)
                {
                    throw new GeminiException(
                        "Trợ lý AI phản hồi quá lâu. Bạn vui lòng thử lại sau nhé.");
                }
                catch (HttpRequestException)
                {
                    throw new GeminiException(
                        "Không kết nối được tới trợ lý AI. Bạn vui lòng thử lại sau nhé.");
                }
            }
        }

        private static string TrichVanBan(string json)
        {
            JObject goc;
            try
            {
                goc = JObject.Parse(json);
            }
            catch (JsonException)
            {
                throw new GeminiException("Trợ lý AI trả về dữ liệu không hợp lệ. Vui lòng thử lại.");
            }

            var cacPhan = goc.SelectToken("candidates[0].content.parts") as JArray;

            string text = cacPhan == null
                ? ""
                : string.Join("", cacPhan.Select(p => (string)p["text"]));

            if (string.IsNullOrWhiteSpace(text))
                throw new GeminiException(
                    "Trợ lý AI chưa thể trả lời câu hỏi này. Bạn thử diễn đạt khác nhé.");

            return text.Trim();
        }
    }
}