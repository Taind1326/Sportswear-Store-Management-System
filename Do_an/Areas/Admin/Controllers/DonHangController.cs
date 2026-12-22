
using System;
using System.Linq;
using System.Data.Entity;
using System.Web.Mvc;
using Do_an.Models;
using Do_an.Services;
using Do_an.ViewModels;
using System.Text;

namespace Do_an.Areas.Admin.Controllers
{
    [YeuCauAdmin]
    public class DonHangController : Controller
    {
        private readonly DonHangService dichVu =
            new DonHangService();
        private IQueryable<DonHang> LocDon(SPORTIXEntities db, string trangThai,
    string tuKhoa, DateTime? tuNgay, DateTime? denNgay)
        {
            var q = dichVu.TruyVan(db, null, trangThai, tuKhoa);

            if (tuNgay.HasValue)
            {
                var tu = tuNgay.Value.Date;
                q = q.Where(x => x.NgayDat >= tu);
            }
            if (denNgay.HasValue)
            {
                var den = denNgay.Value.Date.AddDays(1);
                q = q.Where(x => x.NgayDat < den);
            }
            return q.OrderByDescending(x => x.NgayDat);
        }

        private static string O(string s)
        {
            s = s ?? "";
            // Chặn Excel hiểu nội dung khách nhập thành công thức
            if (s.Length > 0 && "=+-@".IndexOf(s[0]) >= 0) s = "'" + s;
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }

        [HttpGet]
        public ActionResult XuatCsv(string trangThai, string tuKhoa,
            DateTime? tuNgay, DateTime? denNgay)
        {
            using (var db = new SPORTIXEntities())
            {
                var csv = new StringBuilder();
                csv.AppendLine("Mã đơn;Ngày đặt;Người nhận;Số điện thoại;Địa chỉ;Tiền hàng;Giảm giá;Phí vận chuyển;Tổng tiền;Trạng thái");

                foreach (var d in LocDon(db, trangThai, tuKhoa, tuNgay, denNgay).ToList())
                {
                    csv.AppendLine(string.Join(";",
                        d.MaDonHang,
                        O(d.NgayDat.ToString("dd/MM/yyyy HH:mm")),
                        O(d.HoTenNguoiNhan),
                        O("\t" + d.SoDienThoai),
                        O(d.DiaChiCuThe + ", " + d.PhuongXa + ", " + d.TinhThanh),
                        d.TienHang.ToString("0"),
                        d.TienGiam.ToString("0"),
                        d.PhiVanChuyen.ToString("0"),
                        (d.TongTien ?? 0).ToString("0"),
                        O(TrangThaiDonHang.Ten(d.TrangThai))));
                }

                // Có BOM để Excel đọc đúng tiếng Việt
                var bytes = Encoding.UTF8.GetPreamble()
                    .Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();

                return File(bytes, "text/csv",
                    "don-hang-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".csv");
            }
        }

        [HttpGet]
        public ActionResult BaoCao(string trangThai, string tuKhoa,
            DateTime? tuNgay, DateTime? denNgay)
        {
            using (var db = new SPORTIXEntities())
            {
                return View(LocDon(db, trangThai, tuKhoa, tuNgay, denNgay).ToList());
            }
        }

        [HttpGet]
        public ActionResult Phieu(int id)
        {
            using (var db = new SPORTIXEntities())
            {
                var don = db.DonHangs.AsNoTracking().FirstOrDefault(x => x.MaDonHang == id);
                if (don == null) return HttpNotFound();

                return View(new ChiTietDonHangViewModel
                {
                    Don = don,
                    Dong = db.ChiTietDonHangs.AsNoTracking().Where(x => x.MaDonHang == id).ToList(),
                    ThanhToans = db.ThanhToans.AsNoTracking().Where(x => x.MaDonHang == id).ToList()
                });
            }
        }
        [HttpGet]
        public ActionResult Index(
                            string trangThai,
                            string tuKhoa,
                            DateTime? tuNgay,
                            DateTime? denNgay,
                            int trang = 1)
        {
            using (var db = new SPORTIXEntities())
            {
                var q = LocDon(db, trangThai, tuKhoa, tuNgay, denNgay);

                int tong = q.Count();
                int tongTrang = Math.Max(1,
                    (int)Math.Ceiling(tong / (double)DonHangService.KichThuocTrang));
                trang = Math.Max(1, Math.Min(trang, tongTrang));

                var ds = q
                    .OrderByDescending(x => x.NgayDat)
                    .ThenByDescending(x => x.MaDonHang)
                    .Skip((trang - 1) * DonHangService.KichThuocTrang)
                    .Take(DonHangService.KichThuocTrang)
                    .ToList();

                ViewBag.TuNgay = tuNgay.HasValue ? tuNgay.Value.ToString("yyyy-MM-dd") : null;
                ViewBag.DenNgay = denNgay.HasValue ? denNgay.Value.ToString("yyyy-MM-dd") : null;

                return View(new DanhSachDonHangViewModel
                {
                    DonHangs = ds,
                    TrangThai = trangThai,
                    TuKhoa = tuKhoa,
                    Trang = trang,
                    TongTrang = tongTrang,
                    TongSo = tong
                });
            }
        }

        [HttpGet]
        public ActionResult ChiTiet(int id)
        {
            using (var db = new SPORTIXEntities())
            {
                DonHang don = db.DonHangs
                    .AsNoTracking()
                    .FirstOrDefault(x =>
                        x.MaDonHang == id
                    );

                if (don == null)
                {
                    return HttpNotFound();
                }

                return View(new ChiTietDonHangViewModel
                {
                    Don = don,

                    Dong = db.ChiTietDonHangs
                        .AsNoTracking()
                        .Where(x => x.MaDonHang == id)
                        .OrderBy(x => x.MaChiTietDonHang)
                        .ToList(),

                    ThanhToans = db.ThanhToans
                        .AsNoTracking()
                        .Where(x => x.MaDonHang == id)
                        .ToList()
                });
            }
        }

        // Xac nhan don COD / chuyen dang giao / da giao.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CapNhatTrangThai(
            int id,
            string trangThaiHienTai)
        {
            string tb;

            bool ok = dichVu.ChuyenBuocKeTiep(
                id,
                trangThaiHienTai,
                out tb
            );

            TempData[ok ? "ThanhCong" : "Loi"] = tb;

            return RedirectToAction(
                "ChiTiet",
                new { id }
            );
        }

        // Xac nhan da thu tien COD.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XacNhanThuTien(int id)
        {
            string tb;

            int admin =
                XacThucService.LayMaTaiKhoanHienTai().Value;

            bool ok = dichVu.XacNhanThuTienCod(
                id,
                admin,
                out tb
            );

            TempData[ok ? "ThanhCong" : "Loi"] = tb;

            return RedirectToAction(
                "ChiTiet",
                new { id }
            );
        }

        // Admin xac nhan da hoan tien thuc te.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XacNhanHoanTien(
            int id,
            string maGiaoDichHoanTien)
        {
            string tb;

            int admin =
                XacThucService.LayMaTaiKhoanHienTai().Value;

            bool ok = dichVu.XacNhanHoanTien(
                id,
                admin,
                maGiaoDichHoanTien,
                out tb
            );

            TempData[ok ? "ThanhCong" : "Loi"] = tb;

            return RedirectToAction(
                "ChiTiet",
                new { id }
            );
        }
    }
}
