using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Do_an.Models;

namespace Do_an.Services
{
    public enum KetQuaGuiDanhGia
    {
        DaThem,
        DaCapNhat,
        ChuaMuaHang,
        SoSaoKhongHopLe,
        NoiDungQuaDai,
        Loi
    }

    public class TomTatDanhGia
    {
        public TomTatDanhGia()
        {
            SoLuongTheoSao = new int[6];
        }

        public int Tong { get; set; }
        public double TrungBinh { get; set; }
        public int[] SoLuongTheoSao { get; private set; }
    }

    public class DanhGiaHienThi
    {
        public int MaDanhGia { get; set; }
        public string TenHienThi { get; set; }
        public string ChuCaiDau { get; set; }
        public int SoSao { get; set; }
        public string NoiDung { get; set; }
        public DateTime NgayTao { get; set; }
        public bool DaChinhSua { get; set; }
    }

    public class TrangDanhGia
    {
        public TrangDanhGia()
        {
            Items = new List<DanhGiaHienThi>();
            Trang = 1;
            TongTrang = 1;
        }

        public int MaSanPham { get; set; }
        public List<DanhGiaHienThi> Items { get; set; }
        public int Trang { get; set; }
        public int TongTrang { get; set; }
        public int Tong { get; set; }
    }

    public class TrangThaiDanhGiaCuaToi
    {
        public bool DaMuaVaNhanHang { get; set; }
        public DanhGia DanhGia { get; set; }
    }

    public class DanhGiaDongDonHang
    {
        public int MaSanPham { get; set; }
        public string TenSanPham { get; set; }
        public DanhGia DanhGia { get; set; }
    }

    public static class DanhGiaService
    {
        public const int KichThuocTrang = 5;
        public const int DoDaiToiDa = 1000;

        public static TomTatDanhGia LayTomTat(int maSanPham)
        {
            var kq = new TomTatDanhGia();

            try
            {
                using (var ctx = new DanhGiaContext())
                {
                    var nhom = ctx.DanhGias
                        .Where(x => x.MaSanPham == maSanPham && x.HienThi)
                        .GroupBy(x => x.SoSao)
                        .Select(g => new { Sao = g.Key, SoLuong = g.Count() })
                        .ToList();

                    int tongSao = 0;

                    foreach (var n in nhom)
                    {
                        if (n.Sao < 1 || n.Sao > 5) continue;

                        kq.SoLuongTheoSao[n.Sao] = n.SoLuong;
                        kq.Tong += n.SoLuong;
                        tongSao += n.Sao * n.SoLuong;
                    }

                    if (kq.Tong > 0)
                    {
                        kq.TrungBinh = (double)tongSao / kq.Tong;
                    }
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError("DanhGiaService.LayTomTat: " + ex);
            }

            return kq;
        }

        // Điểm trung bình của nhiều sản phẩm trong một lần truy vấn (dùng cho card danh sách).
        // Sản phẩm chưa có đánh giá hiển thị sẽ không có trong kết quả.
        public static Dictionary<int, TomTatDanhGia> LayTomTatNhieu(IEnumerable<int> maSanPhams)
        {
            var kq = new Dictionary<int, TomTatDanhGia>();

            if (maSanPhams == null) return kq;

            List<int> ds = maSanPhams.Distinct().ToList();

            if (ds.Count == 0) return kq;

            try
            {
                using (var ctx = new DanhGiaContext())
                {
                    var nhom = ctx.DanhGias
                        .Where(x =>
                            x.HienThi &&
                            x.SoSao >= 1 &&
                            x.SoSao <= 5 &&
                            ds.Contains(x.MaSanPham))
                        .GroupBy(x => x.MaSanPham)
                        .Select(g => new
                        {
                            MaSanPham = g.Key,
                            Tong = g.Count(),
                            TongSao = g.Sum(x => x.SoSao)
                        })
                        .ToList();

                    foreach (var n in nhom)
                    {
                        kq[n.MaSanPham] = new TomTatDanhGia
                        {
                            Tong = n.Tong,
                            TrungBinh = (double)n.TongSao / n.Tong
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError("DanhGiaService.LayTomTatNhieu: " + ex);
            }

            return kq;
        }

        public static TrangDanhGia LayTrang(int maSanPham, int trang)
        {
            var kq = new TrangDanhGia { MaSanPham = maSanPham };

            try
            {
                using (var ctx = new DanhGiaContext())
                {
                    var truyVan = ctx.DanhGias
                        .Where(x => x.MaSanPham == maSanPham && x.HienThi);

                    kq.Tong = truyVan.Count();

                    kq.TongTrang = Math.Max(1,
                        (int)Math.Ceiling(kq.Tong / (double)KichThuocTrang));

                    kq.Trang = Math.Max(1, trang);

                    if (kq.Trang > kq.TongTrang)
                    {
                        return kq;
                    }

                    var dong = truyVan
                        .OrderByDescending(x => x.NgayTao)
                        .ThenByDescending(x => x.MaDanhGia)
                        .Skip((kq.Trang - 1) * KichThuocTrang)
                        .Take(KichThuocTrang)
                        .ToList();

                    var maTaiKhoans = dong
                        .Select(x => x.MaTaiKhoan)
                        .Distinct()
                        .ToList();

                    Dictionary<int, string> hoTen;

                    using (var db = new SPORTIXEntities())
                    {
                        hoTen = db.TaiKhoans
                            .Where(t => maTaiKhoans.Contains(t.MaTaiKhoan))
                            .Select(t => new { t.MaTaiKhoan, t.HoTen })
                            .ToList()
                            .ToDictionary(t => t.MaTaiKhoan, t => t.HoTen);
                    }

                    foreach (var d in dong)
                    {
                        string ten;
                        hoTen.TryGetValue(d.MaTaiKhoan, out ten);

                        kq.Items.Add(new DanhGiaHienThi
                        {
                            MaDanhGia = d.MaDanhGia,
                            TenHienThi = AnTen(ten),
                            ChuCaiDau = ChuCaiDau(ten),
                            SoSao = d.SoSao,
                            NoiDung = d.NoiDung,
                            NgayTao = d.NgayTao,
                            DaChinhSua = d.NgayCapNhat.HasValue
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError("DanhGiaService.LayTrang: " + ex);
                kq.Items.Clear();
            }

            return kq;
        }

        public static TrangThaiDanhGiaCuaToi LayTrangThaiCuaToi(
            int maTaiKhoan,
            int maSanPham)
        {
            var kq = new TrangThaiDanhGiaCuaToi();

            try
            {
                kq.DaMuaVaNhanHang = DaNhanHang(maTaiKhoan, maSanPham);

                if (kq.DaMuaVaNhanHang)
                {
                    using (var ctx = new DanhGiaContext())
                    {
                        kq.DanhGia = ctx.DanhGias.AsNoTracking()
                            .FirstOrDefault(x =>
                                x.MaTaiKhoan == maTaiKhoan &&
                                x.MaSanPham == maSanPham);
                    }
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError("DanhGiaService.LayTrangThaiCuaToi: " + ex);
                kq.DaMuaVaNhanHang = false;
                kq.DanhGia = null;
            }

            return kq;
        }

        public static List<DanhGiaDongDonHang> LayChoDonHang(
            SPORTIXEntities db,
            int maTaiKhoan,
            IList<ChiTietDonHang> dong)
        {
            var kq = new List<DanhGiaDongDonHang>();

            try
            {
                var maBienThes = dong
                    .Select(x => x.MaBienThe)
                    .Distinct()
                    .ToList();

                var bienThes = db.BienTheSanPhams
                    .AsNoTracking()
                    .Where(b => maBienThes.Contains(b.MaBienThe))
                    .Select(b => new { b.MaBienThe, b.MaSanPham })
                    .ToList()
                    .ToDictionary(b => b.MaBienThe, b => b.MaSanPham);

                var maSanPhams = new List<int>();

                foreach (var d in dong)
                {
                    int maSanPham;

                    if (!bienThes.TryGetValue(d.MaBienThe, out maSanPham))
                        continue;

                    if (maSanPhams.Contains(maSanPham))
                        continue;

                    maSanPhams.Add(maSanPham);

                    kq.Add(new DanhGiaDongDonHang
                    {
                        MaSanPham = maSanPham,
                        TenSanPham = d.TenSanPham
                    });
                }

                if (kq.Count == 0) return kq;

                Dictionary<int, DanhGia> cuaToi;

                using (var ctx = new DanhGiaContext())
                {
                    cuaToi = ctx.DanhGias.AsNoTracking()
                        .Where(x =>
                            x.MaTaiKhoan == maTaiKhoan &&
                            maSanPhams.Contains(x.MaSanPham))
                        .ToList()
                        .ToDictionary(x => x.MaSanPham, x => x);
                }

                foreach (var k in kq)
                {
                    DanhGia dg;
                    if (cuaToi.TryGetValue(k.MaSanPham, out dg))
                        k.DanhGia = dg;
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError("DanhGiaService.LayChoDonHang: " + ex);
            }

            return kq;
        }

        public static KetQuaGuiDanhGia Gui(
            int maTaiKhoan,
            int maSanPham,
            int soSao,
            string noiDung)
        {
            if (soSao < 1 || soSao > 5)
                return KetQuaGuiDanhGia.SoSaoKhongHopLe;

            noiDung = (noiDung ?? "").Trim();

            if (noiDung.Length > DoDaiToiDa)
                return KetQuaGuiDanhGia.NoiDungQuaDai;

            try
            {
                if (!DaNhanHang(maTaiKhoan, maSanPham))
                    return KetQuaGuiDanhGia.ChuaMuaHang;

                DateTime bayGio = DongHoHeThong.BayGio;

                using (var ctx = new DanhGiaContext())
                {
                    DanhGia cu = ctx.DanhGias.FirstOrDefault(x =>
                        x.MaTaiKhoan == maTaiKhoan &&
                        x.MaSanPham == maSanPham);

                    if (cu == null)
                    {
                        ctx.DanhGias.Add(new DanhGia
                        {
                            MaSanPham = maSanPham,
                            MaTaiKhoan = maTaiKhoan,
                            SoSao = soSao,
                            NoiDung = noiDung.Length == 0 ? null : noiDung,
                            HienThi = true,
                            NgayTao = bayGio
                        });

                        ctx.SaveChanges();
                        return KetQuaGuiDanhGia.DaThem;
                    }

                    cu.SoSao = soSao;
                    cu.NoiDung = noiDung.Length == 0 ? null : noiDung;
                    cu.NgayCapNhat = bayGio;

                    ctx.SaveChanges();
                    return KetQuaGuiDanhGia.DaCapNhat;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("========== LOI GUI DANH GIA ==========");
                Debug.WriteLine(ex.ToString());

                if (ex.InnerException != null)
                {
                    Debug.WriteLine("INNER EXCEPTION:");
                    Debug.WriteLine(ex.InnerException.ToString());
                }

                Debug.WriteLine("======================================");

                Trace.TraceError("DanhGiaService.Gui: " + ex);

                return KetQuaGuiDanhGia.Loi;
            }
        }

        private static bool DaNhanHang(int maTaiKhoan, int maSanPham)
        {
            using (var db = new SPORTIXEntities())
            {
                return db.ChiTietDonHangs.Any(c =>
                    c.DonHang.MaTaiKhoan == maTaiKhoan &&
                    c.DonHang.TrangThai == TrangThaiDonHang.DaGiao &&
                    c.BienTheSanPham.MaSanPham == maSanPham);
            }
        }

        // "Nguyễn Văn An" -> "Nguyễn A***"
        public static string AnTen(string hoTen)
        {
            string[] tu = TachTu(hoTen);

            if (tu.Length == 0) return "Khách hàng";

            if (tu.Length == 1) return tu[0].Substring(0, 1) + "***";

            return tu[0] + " " + tu[tu.Length - 1].Substring(0, 1) + "***";
        }

        public static string ChuCaiDau(string hoTen)
        {
            string[] tu = TachTu(hoTen);

            if (tu.Length == 0) return "K";

            return tu[tu.Length - 1].Substring(0, 1).ToUpperInvariant();
        }

        private static string[] TachTu(string hoTen)
        {
            return (hoTen ?? "")
                .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        }
    }
}