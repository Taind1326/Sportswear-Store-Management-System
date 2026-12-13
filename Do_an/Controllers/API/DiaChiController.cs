
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Http;
using System.Web.Script.Serialization;

namespace Do_an.Controllers.Api
{
    [RoutePrefix("api/diachi")]
    public class DiaChiController : ApiController
    {
        private const string ApiNguon =
            "https://diachiviet.com/api/v1/";

        private static readonly HttpClient httpClient =
            TaoHttpClient();

        private static readonly SemaphoreSlim khoaTaiTinh =
            new SemaphoreSlim(1, 1);

        private static readonly SemaphoreSlim khoaTaiXa =
            new SemaphoreSlim(1, 1);

        private static List<DiaChiTinhNguon> cacheTinh;

        private static DateTime hetHanCacheTinh;

        private static readonly Dictionary<string, CachePhuongXa>
            cachePhuongXa =
                new Dictionary<string, CachePhuongXa>(
                    StringComparer.OrdinalIgnoreCase
                );

        // 6 thanh pho truc thuoc Trung uong.
        private static readonly HashSet<string> MaThanhPho =
            new HashSet<string>
            {
                "01",
                "31",
                "46",
                "48",
                "79",
                "92"
            };

        // =====================================================
        // HTTP CLIENT
        // =====================================================

        private static HttpClient TaoHttpClient()
        {
            ServicePointManager.SecurityProtocol |=
                SecurityProtocolType.Tls12;

            HttpClient client = new HttpClient();

            client.Timeout = TimeSpan.FromSeconds(20);

            client.DefaultRequestHeaders.Accept.ParseAdd(
                "application/json"
            );

            return client;
        }

        // =====================================================
        // GET: api/diachi/tinh-thanh
        // LAY DANH SACH 34 TINH / THANH PHO
        // =====================================================

        [HttpGet]
        [Route("tinh-thanh")]
        public async Task<IHttpActionResult> LayTinhThanh()
        {
            try
            {
                List<DiaChiTinhNguon> danhSach =
                    await LayDanhSachTinhNguon();

                var ketQua = danhSach
                    .Where(x =>
                        !string.IsNullOrWhiteSpace(x.ma_tinh) &&
                        !string.IsNullOrWhiteSpace(x.ten))
                    .OrderBy(x => x.ten)
                    .Select(x =>
                    {
                        bool laThanhPho =
                            MaThanhPho.Contains(x.ma_tinh);

                        string loai =
                            laThanhPho ? "Thành phố" : "Tỉnh";

                        string tenDayDu;

                        if (x.ma_tinh == "79")
                        {
                            tenDayDu =
                                "Thành phố Hồ Chí Minh";
                        }
                        else
                        {
                            tenDayDu =
                                loai + " " + x.ten;
                        }

                        return new DiaChiTinhDto
                        {
                            ma = x.ma_tinh,
                            ten = x.ten,
                            tenDayDu = tenDayDu,
                            loai = loai,
                            soDonViCapXa = x.so_don_vi_cap_xa
                        };
                    })
                    .ToList();

                return Ok(ketQua);
            }
            catch (Exception ex)
            {
                Trace.TraceError(ex.ToString());

                return Content(
                    HttpStatusCode.BadGateway,
                    new DiaChiLoiDto
                    {
                        thanhCong = false,
                        thongBao =
                            "Không thể tải danh sách tỉnh/thành. Vui lòng thử lại sau."
                    }
                );
            }
        }

        // =====================================================
        // GET: api/diachi/phuong-xa/79
        // LAY DANH SACH XA / PHUONG / DAC KHU
        // =====================================================

        [HttpGet]
        [Route("phuong-xa/{maTinh}")]
        public async Task<IHttpActionResult> LayPhuongXa(
            string maTinh)
        {
            if (string.IsNullOrWhiteSpace(maTinh))
            {
                return BadRequest(
                    "Vui lòng cung cấp mã tỉnh/thành."
                );
            }

            maTinh = maTinh.Trim();

            if (maTinh.Length != 2 ||
                maTinh.Any(c => c < '0' || c > '9'))
            {
                return BadRequest(
                    "Mã tỉnh/thành không hợp lệ."
                );
            }

            try
            {
                List<DiaChiTinhNguon> danhSachTinh =
                    await LayDanhSachTinhNguon();

                DiaChiTinhNguon tinh = danhSachTinh
                    .FirstOrDefault(x =>
                        string.Equals(
                            x.ma_tinh,
                            maTinh,
                            StringComparison.Ordinal
                        )
                    );

                if (tinh == null)
                {
                    return NotFound();
                }

                string slug = LaySlug(tinh.url);

                if (string.IsNullOrWhiteSpace(slug))
                {
                    return Content(
                        HttpStatusCode.BadGateway,
                        new DiaChiLoiDto
                        {
                            thanhCong = false,
                            thongBao =
                                "Không xác định được dữ liệu địa giới của tỉnh."
                        }
                    );
                }

                List<DiaChiXaNguon> danhSachXa =
                    await LayDanhSachXaNguon(slug);

                var ketQua = danhSachXa
                    .Where(x =>
                        string.Equals(
                            x.ma_tinh,
                            maTinh,
                            StringComparison.Ordinal
                        ) &&
                        !string.IsNullOrWhiteSpace(x.ma_xa) &&
                        !string.IsNullOrWhiteSpace(x.ten))
                    .OrderBy(x => x.ten)
                    .Select(x => new DiaChiXaDto
                    {
                        ma = x.ma_xa,
                        ten = x.ten,
                        loai = x.loai,
                        maTinh = x.ma_tinh,
                        tenTinh = x.ten_tinh,
                        maBuuChinh = x.ma_buu_chinh
                    })
                    .ToList();

                return Ok(ketQua);
            }
            catch (Exception ex)
            {
                Trace.TraceError(ex.ToString());

                return Content(
                    HttpStatusCode.BadGateway,
                    new DiaChiLoiDto
                    {
                        thanhCong = false,
                        thongBao =
                            "Không thể tải danh sách phường/xã. Vui lòng thử lại sau."
                    }
                );
            }
        }

        // =====================================================
        // DOC DANH SACH TINH
        // CACHE 12 GIO
        // =====================================================

        private static async Task<List<DiaChiTinhNguon>>
            LayDanhSachTinhNguon()
        {
            await khoaTaiTinh.WaitAsync();

            try
            {
                if (cacheTinh != null &&
                    DateTime.UtcNow < hetHanCacheTinh)
                {
                    return cacheTinh;
                }

                string json = await TaiJson(
                    ApiNguon + "tinh.json"
                );

                DiaChiNguonResponse<DiaChiTinhNguon> duLieu =
                    DocJson<DiaChiTinhNguon>(json);

                if (duLieu == null ||
                    duLieu.dong == null ||
                    duLieu.dong.Count == 0)
                {
                    throw new InvalidOperationException(
                        "Dữ liệu tỉnh/thành không hợp lệ."
                    );
                }

                cacheTinh = duLieu.dong;

                hetHanCacheTinh =
                    DateTime.UtcNow.AddHours(12);

                return cacheTinh;
            }
            finally
            {
                khoaTaiTinh.Release();
            }
        }

        // =====================================================
        // DOC DANH SACH PHUONG XA THEO TINH
        // CACHE RIENG TUNG TINH
        // =====================================================

        private static async Task<List<DiaChiXaNguon>>
            LayDanhSachXaNguon(string slug)
        {
            await khoaTaiXa.WaitAsync();

            try
            {
                CachePhuongXa cache;

                if (cachePhuongXa.TryGetValue(
                    slug,
                    out cache))
                {
                    if (cache != null &&
                        cache.HetHan > DateTime.UtcNow)
                    {
                        return cache.DanhSach;
                    }
                }

                string url =
                    ApiNguon +
                    "xa/" +
                    Uri.EscapeDataString(slug) +
                    ".json";

                string json = await TaiJson(url);

                DiaChiNguonResponse<DiaChiXaNguon> duLieu =
                    DocJson<DiaChiXaNguon>(json);

                if (duLieu == null ||
                    duLieu.dong == null)
                {
                    throw new InvalidOperationException(
                        "Dữ liệu phường/xã không hợp lệ."
                    );
                }

                cache = new CachePhuongXa
                {
                    DanhSach = duLieu.dong,
                    HetHan = DateTime.UtcNow.AddHours(12)
                };

                cachePhuongXa[slug] = cache;

                return cache.DanhSach;
            }
            finally
            {
                khoaTaiXa.Release();
            }
        }

        // =====================================================
        // TAI JSON TU API NGUON
        // =====================================================

        private static async Task<string> TaiJson(string url)
        {
            using (HttpResponseMessage response =
                await httpClient.GetAsync(url))
            {
                if (!response.IsSuccessStatusCode)
                {
                    throw new HttpRequestException(
                        "API nguồn trả về HTTP " +
                        (int)response.StatusCode
                    );
                }

                string json =
                    await response.Content.ReadAsStringAsync();

                if (string.IsNullOrWhiteSpace(json))
                {
                    throw new InvalidOperationException(
                        "API nguồn không trả về dữ liệu."
                    );
                }

                return json;
            }
        }

        // =====================================================
        // DOC JSON
        // =====================================================

        private static DiaChiNguonResponse<T>
            DocJson<T>(string json)
        {
            JavaScriptSerializer serializer =
                new JavaScriptSerializer();

            serializer.MaxJsonLength =
                10 * 1024 * 1024;

            return serializer.Deserialize<
                DiaChiNguonResponse<T>
            >(json);
        }

        // =====================================================
        // LAY SLUG TU URL TINH
        // =====================================================

        private static string LaySlug(string url)
        {
            Uri uri;

            if (!Uri.TryCreate(
                url,
                UriKind.Absolute,
                out uri))
            {
                return null;
            }

            string[] cacPhan =
                uri.AbsolutePath.Split(
                    new[] { '/' },
                    StringSplitOptions.RemoveEmptyEntries
                );

            if (cacPhan.Length == 0)
                return null;

            return Uri.UnescapeDataString(
                cacPhan[cacPhan.Length - 1]
            );
        }
    }

    // =====================================================
    // CAU TRUC JSON TU API NGUON
    // =====================================================

    public class DiaChiNguonResponse<T>
    {
        public string nguon { get; set; }

        public string giay_phep { get; set; }

        public string ngay { get; set; }

        public string du_lieu_den { get; set; }

        public List<string> cot { get; set; }

        public List<T> dong { get; set; }
    }

    // =====================================================
    // DU LIEU TINH NGUON
    // =====================================================

    public class DiaChiTinhNguon
    {
        public string ma_tinh { get; set; }

        public string ten { get; set; }

        public string ten_day_du { get; set; }

        public string loai { get; set; }

        public int? so_don_vi_cap_xa { get; set; }

        public string url { get; set; }
    }

    // =====================================================
    // DU LIEU XA NGUON
    // =====================================================

    public class DiaChiXaNguon
    {
        public string ma_xa { get; set; }

        public string ten { get; set; }

        public string loai { get; set; }

        public string ma_tinh { get; set; }

        public string ten_tinh { get; set; }

        public string ma_buu_chinh { get; set; }

        public string url { get; set; }
    }

    // =====================================================
    // DTO TRA VE CHO CLIENT
    // =====================================================

    public class DiaChiTinhDto
    {
        public string ma { get; set; }

        public string ten { get; set; }

        public string tenDayDu { get; set; }

        public string loai { get; set; }

        public int? soDonViCapXa { get; set; }
    }

    public class DiaChiXaDto
    {
        public string ma { get; set; }

        public string ten { get; set; }

        public string loai { get; set; }

        public string maTinh { get; set; }

        public string tenTinh { get; set; }

        public string maBuuChinh { get; set; }
    }

    public class DiaChiLoiDto
    {
        public bool thanhCong { get; set; }

        public string thongBao { get; set; }
    }

    // =====================================================
    // CACHE PHUONG XA
    // =====================================================

    public class CachePhuongXa
    {
        public List<DiaChiXaNguon> DanhSach { get; set; }

        public DateTime HetHan { get; set; }
    }
}
