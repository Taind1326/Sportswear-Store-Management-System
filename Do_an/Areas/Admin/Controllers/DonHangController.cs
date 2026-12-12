
using System;
using System.Linq;
using System.Data.Entity;
using System.Web.Mvc;
using Do_an.Models;
using Do_an.Services;
using Do_an.ViewModels;

namespace Do_an.Areas.Admin.Controllers
{
    [YeuCauAdmin]
    public class DonHangController : Controller
    {
        private readonly DonHangService dichVu =
            new DonHangService();

        [HttpGet]
        public ActionResult Index(
            string trangThai,
            string tuKhoa,
            int trang = 1)
        {
            using (var db = new SPORTIXEntities())
            {
                var q = dichVu.TruyVan(
                    db,
                    null,
                    trangThai,
                    tuKhoa
                );

                int tong = q.Count();

                int tongTrang = Math.Max(
                    1,
                    (int)Math.Ceiling(
                        tong / (double)DonHangService.KichThuocTrang
                    )
                );

                trang = Math.Max(
                    1,
                    Math.Min(trang, tongTrang)
                );

                var ds = q
                    .OrderByDescending(x => x.NgayDat)
                    .ThenByDescending(x => x.MaDonHang)
                    .Skip(
                        (trang - 1) *
                        DonHangService.KichThuocTrang
                    )
                    .Take(DonHangService.KichThuocTrang)
                    .ToList();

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
