using System;
using System.Collections.Generic;
using System.Configuration;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace Do_an.Services
{
    // Thông tin người dùng lấy từ Google sau khi đăng nhập thành công.
    public class GoogleUser
    {
        public string Sub { get; set; }      // mã định danh cố định của tài khoản Google
        public string Email { get; set; }
        public string HoTen { get; set; }
    }

    // Lỗi có thông báo thân thiện, hiển thị thẳng cho khách.
    public class GoogleAuthException : Exception
    {
        public GoogleAuthException(string thongBao) : base(thongBao) { }
    }

    // Đăng nhập Google theo OAuth 2.0 "Authorization Code" + OpenID Connect.
    // Không cần thêm gói NuGet nào.
    public static class GoogleAuthService
    {
        private const string UrlXacThuc = "https://accounts.google.com/o/oauth2/v2/auth";
        private const string UrlToken = "https://oauth2.googleapis.com/token";

        private static readonly HttpClient Http;

        static GoogleAuthService()
        {
            // Đảm bảo gọi được Google bằng TLS 1.2.
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

            Http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            Http.DefaultRequestHeaders.ExpectContinue = false;
        }

        private static string ClientId
        {
            get { return (ConfigurationManager.AppSettings["Google:ClientId"] ?? "").Trim(); }
        }

        private static string ClientSecret
        {
            get { return (ConfigurationManager.AppSettings["Google:ClientSecret"] ?? "").Trim(); }
        }

        // Cho phép ghi đè Redirect URI trong cấu hình (dùng khi chạy sau proxy / domain thật).
        public static string RedirectUriCauHinh
        {
            get { return (ConfigurationManager.AppSettings["Google:RedirectUri"] ?? "").Trim(); }
        }

        public static bool DaCauHinh
        {
            get
            {
                return ClientId.Length > 0 && ClientSecret.Length > 0
                    && !ClientId.StartsWith("DAN_")
                    && !ClientSecret.StartsWith("DAN_");
            }
        }

        // Chuỗi ngẫu nhiên an toàn dùng cho state / nonce.
        public static string TaoChuoiNgauNhien()
        {
            byte[] b = new byte[24];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(b);
            }

            return Convert.ToBase64String(b)
                .Replace('+', '-').Replace('/', '_').TrimEnd('=');
        }

        public static string TaoUrlDangNhap(string redirectUri, string state, string nonce)
        {
            var tham = new Dictionary<string, string>
            {
                { "client_id", ClientId },
                { "redirect_uri", redirectUri },
                { "response_type", "code" },
                { "scope", "openid email profile" },
                { "state", state },
                { "nonce", nonce },
                { "prompt", "select_account" }
            };

            var sb = new StringBuilder(UrlXacThuc);
            bool dau = true;
            foreach (var kv in tham)
            {
                sb.Append(dau ? '?' : '&');
                sb.Append(Uri.EscapeDataString(kv.Key));
                sb.Append('=');
                sb.Append(Uri.EscapeDataString(kv.Value));
                dau = false;
            }

            return sb.ToString();
        }

        // Đổi "code" lấy id_token rồi kiểm tra và đọc thông tin người dùng.
        public static async Task<GoogleUser> LayNguoiDungAsync(
            string code, string redirectUri, string nonceDung)
        {
            if (!DaCauHinh)
                throw new GoogleAuthException(
                    "Đăng nhập Google chưa được cấu hình. Vui lòng dùng email.");

            var noiDung = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                { "code", code },
                { "client_id", ClientId },
                { "client_secret", ClientSecret },
                { "redirect_uri", redirectUri },
                { "grant_type", "authorization_code" }
            });

            string chuoi;
            try
            {
                using (var phanHoi = await Http.PostAsync(UrlToken, noiDung).ConfigureAwait(false))
                {
                    chuoi = await phanHoi.Content.ReadAsStringAsync().ConfigureAwait(false);

                    if (!phanHoi.IsSuccessStatusCode)
                        throw new GoogleAuthException(
                            "Google từ chối yêu cầu đăng nhập. Vui lòng thử lại.");
                }
            }
            catch (GoogleAuthException)
            {
                throw;
            }
            catch (Exception)
            {
                throw new GoogleAuthException(
                    "Không kết nối được tới Google. Vui lòng thử lại sau.");
            }

            string idToken;
            try
            {
                idToken = (string)JObject.Parse(chuoi)["id_token"];
            }
            catch (Exception)
            {
                idToken = null;
            }

            if (string.IsNullOrEmpty(idToken))
                throw new GoogleAuthException("Google không trả về thông tin tài khoản.");

            // id_token nhận trực tiếp từ Google qua HTTPS bằng client_secret của mình,
            // nên theo chuẩn OpenID Connect không cần kiểm tra chữ ký; chỉ cần kiểm tra nội dung.
            JObject nd = GiaiMaPayload(idToken);

            string iss = (string)nd["iss"];
            if (iss != "https://accounts.google.com" && iss != "accounts.google.com")
                throw new GoogleAuthException("Phản hồi từ Google không hợp lệ.");

            if ((string)nd["aud"] != ClientId)
                throw new GoogleAuthException("Phản hồi từ Google không hợp lệ.");

            long exp = nd["exp"] == null ? 0 : (long)nd["exp"];
            if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() >= exp)
                throw new GoogleAuthException("Phiên đăng nhập Google đã hết hạn. Vui lòng thử lại.");

            if (string.IsNullOrEmpty(nonceDung) || (string)nd["nonce"] != nonceDung)
                throw new GoogleAuthException("Phản hồi từ Google không hợp lệ.");

            string email = (string)nd["email"];
            bool emailDaXacMinh = nd["email_verified"] != null
                && (bool)nd["email_verified"];

            if (string.IsNullOrWhiteSpace(email) || !emailDaXacMinh)
                throw new GoogleAuthException(
                    "Email của tài khoản Google này chưa được xác minh.");

            return new GoogleUser
            {
                Sub = (string)nd["sub"],
                Email = email.Trim().ToLowerInvariant(),
                HoTen = ((string)nd["name"] ?? "").Trim()
            };
        }

        private static JObject GiaiMaPayload(string jwt)
        {
            try
            {
                string[] phan = jwt.Split('.');
                if (phan.Length != 3) throw new FormatException();

                string b64 = phan[1].Replace('-', '+').Replace('_', '/');
                switch (b64.Length % 4)
                {
                    case 2: b64 += "=="; break;
                    case 3: b64 += "="; break;
                }

                return JObject.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(b64)));
            }
            catch (Exception)
            {
                throw new GoogleAuthException("Phản hồi từ Google không hợp lệ.");
            }
        }
    }
}