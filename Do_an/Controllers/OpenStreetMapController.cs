
using System;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using Do_an.Services;

namespace Do_an.Controllers
{
    [YeuCauKhachHang]
    public class OpenStreetMapController : Controller
    {
        private static readonly SemaphoreSlim NominatimSemaphore =
            new SemaphoreSlim(1, 1);

        private static DateTime LastNominatimRequestUtc =
            DateTime.MinValue;

        private const int MinRequestIntervalMilliseconds = 1100;

        [HttpGet]
        public async Task<ActionResult> Search(string q)
        {
            string truyVan = (q ?? string.Empty).Trim();

            if (truyVan.Length < 3)
            {
                return new HttpStatusCodeResult(
                    400,
                    "Vui lòng nhập ít nhất 3 ký tự để tìm địa chỉ."
                );
            }

            if (truyVan.Length > 250)
            {
                return new HttpStatusCodeResult(
                    400,
                    "Nội dung tìm kiếm không được vượt quá 250 ký tự."
                );
            }

            string cacheKey = TaoCacheKey(truyVan);

            string ketQuaCache =
                HttpRuntime.Cache[cacheKey] as string;

            if (!string.IsNullOrWhiteSpace(ketQuaCache))
            {
                return Content(
                    ketQuaCache,
                    "application/json",
                    Encoding.UTF8
                );
            }

            await NominatimSemaphore.WaitAsync();

            try
            {
                // Kiểm tra lại cache sau khi lấy khóa để tránh gọi trùng.
                ketQuaCache =
                    HttpRuntime.Cache[cacheKey] as string;

                if (!string.IsNullOrWhiteSpace(ketQuaCache))
                {
                    return Content(
                        ketQuaCache,
                        "application/json",
                        Encoding.UTF8
                    );
                }

                // Nominatim public yêu cầu tối đa 1 request/giây.
                TimeSpan daTroiQua =
                    DateTime.UtcNow - LastNominatimRequestUtc;

                TimeSpan thoiGianCho =
                    TimeSpan.FromMilliseconds(
                        MinRequestIntervalMilliseconds
                    ) - daTroiQua;

                if (thoiGianCho > TimeSpan.Zero)
                {
                    await Task.Delay(thoiGianCho);
                }

                string url =
                    "https://nominatim.openstreetmap.org/search" +
                    "?format=jsonv2" +
                    "&limit=5" +
                    "&countrycodes=vn" +
                    "&accept-language=vi" +
                    "&q=" + HttpUtility.UrlEncode(truyVan);

                string json;

                using (var client = new WebClient())
                {
                    client.Encoding = Encoding.UTF8;

                    client.Headers[HttpRequestHeader.UserAgent] =
                        "SPORTIX-Checkout/1.0 (ASP.NET MVC student project)";

                    client.Headers[HttpRequestHeader.Accept] =
                        "application/json";

                    LastNominatimRequestUtc = DateTime.UtcNow;

                    json = await client.DownloadStringTaskAsync(
                        new Uri(url)
                    );
                }

                if (string.IsNullOrWhiteSpace(json))
                {
                    return new HttpStatusCodeResult(
                        502,
                        "Dịch vụ tìm kiếm địa chỉ không trả về dữ liệu."
                    );
                }

                // Cache 7 ngày để hạn chế gửi lại truy vấn giống nhau.
                HttpRuntime.Cache.Insert(
                    cacheKey,
                    json,
                    null,
                    DateTime.Now.AddDays(7),
                    System.Web.Caching.Cache.NoSlidingExpiration
                );

                return Content(
                    json,
                    "application/json",
                    Encoding.UTF8
                );
            }
            catch (WebException ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);

                return new HttpStatusCodeResult(
                    502,
                    "Không thể kết nối dịch vụ tìm kiếm OpenStreetMap. Vui lòng thử lại sau."
                );
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);

                return new HttpStatusCodeResult(
                    500,
                    "Có lỗi khi tìm kiếm địa chỉ."
                );
            }
            finally
            {
                NominatimSemaphore.Release();
            }
        }

        private static string TaoCacheKey(string truyVan)
        {
            string noiDung = (truyVan ?? string.Empty)
                .Trim()
                .ToLowerInvariant();

            using (SHA256 sha = SHA256.Create())
            {
                byte[] duLieu =
                    Encoding.UTF8.GetBytes(noiDung);

                byte[] bam =
                    sha.ComputeHash(duLieu);

                var ketQua = new StringBuilder();

                foreach (byte giaTri in bam)
                {
                    ketQua.Append(giaTri.ToString("x2"));
                }

                return "SPORTIX_NOMINATIM_" + ketQua;
            }
        }
    }
}
