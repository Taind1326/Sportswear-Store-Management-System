
using System;
using System.Data;
using System.Data.Common;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Globalization;
using System.Linq;
using System.Web.Mvc;
using Do_an.Models;
using Do_an.Services;
using Do_an.ViewModels;

namespace Do_an.Controllers
{
    public class GioHangController : Controller
    {
        private int? LayMaTaiKhoanHienTai()
        {
            object giaTri = Session["MaTaiKhoan"];

            int maTaiKhoan;

            if (giaTri == null ||
                !int.TryParse(Convert.ToString(giaTri), out maTaiKhoan))
            {
                return null;
            }

            return maTaiKhoan;
        }

        // Chuyen den dang nhap va quay lai trang gio hang.
        private ActionResult ChuyenDenDangNhap()
        {
            string returnUrl = Url.Action("Index", "GioHang");

            return RedirectToAction(
                "DangNhap",
                "TaiKhoan",
                new { returnUrl = returnUrl }
            );
        }

        // Mo ket noi truoc khi tao transaction EF5.
        private DbTransaction TaoGiaoDichSerializable(
            SPORTIXEntities db)
        {
            var ketNoi = ((IObjectContextAdapter)db)
                .ObjectContext.Connection;

            if (ketNoi.State != ConnectionState.Open)
            {
                ketNoi.Open();
            }

            return ketNoi.BeginTransaction(
                IsolationLevel.Serializable
            );
        }

        // GET: GioHang/SoLuongHienTai
        [ChildActionOnly]
        public ActionResult SoLuongHienTai()
        {
            int? maTaiKhoan = LayMaTaiKhoanHienTai();

            if (!maTaiKhoan.HasValue ||
                Convert.ToString(Session["VaiTro"]) != XacThucService.VaiTroUser)
            {
                return Content("0");
            }

            using (var db = new SPORTIXEntities())
            {
                long soLuong = db.ChiTietGioHangs
                    .Where(x => x.GioHang.MaTaiKhoan == maTaiKhoan.Value)
                    .Sum(x => (long?)x.SoLuong) ?? 0;

                return Content(
                    soLuong.ToString(CultureInfo.InvariantCulture)
                );
            }
        }

        // GET: GioHang
        [YeuCauKhachHang]
        public ActionResult Index()
        {
            int? maTaiKhoan = LayMaTaiKhoanHienTai();

            if (!maTaiKhoan.HasValue)
            {
                return ChuyenDenDangNhap();
            }

            using (var db = new SPORTIXEntities())
            {
                var model = new GioHangViewModel();

                var gioHang = db.GioHangs.FirstOrDefault(
                    x => x.MaTaiKhoan == maTaiKhoan.Value
                );

                if (gioHang == null)
                {
                    return View(model);
                }

                var danhSachChiTiet = db.ChiTietGioHangs
                    .Include("BienTheSanPham.SanPham.HinhAnhSanPhams")
                    .Where(x => x.MaGioHang == gioHang.MaGioHang)
                    .ToList();

                foreach (var chiTiet in danhSachChiTiet)
                {
                    var bienThe = chiTiet.BienTheSanPham;

                    if (bienThe == null || bienThe.SanPham == null)
                    {
                        continue;
                    }

                    var sanPham = bienThe.SanPham;

                    int phanTramGiam = sanPham.PhanTramGiam;

                    decimal giaGoc = bienThe.GiaBan;

                    decimal donGia = QuyTacSanPham.GiaSauGiam(
                        giaGoc,
                        phanTramGiam
                    );

                    var hinhAnh = sanPham.HinhAnhSanPhams
                        .OrderByDescending(x => x.AnhDaiDien)
                        .ThenBy(x => x.ThuTu)
                        .FirstOrDefault();

                    bool conTheMua =
                        bienThe.DangBan &&
                        sanPham.DangBan &&
                        bienThe.SoLuongTon >= chiTiet.SoLuong;

                    var dongHang = new GioHangDongViewModel
                    {
                        MaChiTietGioHang = chiTiet.MaChiTietGioHang,
                        MaBienThe = bienThe.MaBienThe,
                        TenSanPham = sanPham.TenSanPham,
                        SKU = bienThe.SKU,
                        MauSac = bienThe.MauSac,
                        KichThuoc = bienThe.KichThuoc,

                        DuongDanAnh = hinhAnh == null
                            ? null
                            : hinhAnh.DuongDanAnh,

                        GiaGoc = giaGoc,
                        DonGia = donGia,
                        PhanTramGiam = phanTramGiam,
                        SoLuong = chiTiet.SoLuong,
                        SoLuongTon = bienThe.SoLuongTon,
                        ConTheMua = conTheMua
                    };

                    model.DongHang.Add(dongHang);

                    model.TongSoLuong += chiTiet.SoLuong;

                    model.TienHang += dongHang.ThanhTien;
                }

                return View(model);
            }
        }

        // GET: GioHang/Them
        // Tranh loi 404 khi trinh duyet truy cap action Them bang GET.
        [HttpGet]
        public ActionResult Them()
        {
            return RedirectToAction("Index");
        }

        // POST: GioHang/Them
        [HttpPost]
        [ValidateAntiForgeryToken]
        [YeuCauKhachHang]
        public ActionResult Them(int maBienThe, int soLuong = 1)
        {
            int? maTaiKhoan = LayMaTaiKhoanHienTai();

            if (!maTaiKhoan.HasValue)
            {
                return ChuyenDenDangNhap();
            }

            if (maBienThe <= 0 || soLuong <= 0)
            {
                TempData["ThongBaoLoi"] =
                    "Thông tin sản phẩm không hợp lệ.";

                return RedirectToAction("Index");
            }

            using (var db = new SPORTIXEntities())
            using (var giaoDich = TaoGiaoDichSerializable(db))
            {
                var bienThe = db.BienTheSanPhams
                    .Include("SanPham")
                    .FirstOrDefault(x => x.MaBienThe == maBienThe);

                if (bienThe == null || bienThe.SanPham == null)
                {
                    TempData["ThongBaoLoi"] =
                        "Không tìm thấy sản phẩm.";

                    return RedirectToAction("Index");
                }

                if (!bienThe.DangBan || !bienThe.SanPham.DangBan)
                {
                    TempData["ThongBaoLoi"] =
                        "Sản phẩm hiện không được kinh doanh.";

                    return RedirectToAction("Index");
                }

                var gioHang = db.GioHangs.FirstOrDefault(
                    x => x.MaTaiKhoan == maTaiKhoan.Value
                );

                if (gioHang == null)
                {
                    gioHang = new GioHang
                    {
                        MaTaiKhoan = maTaiKhoan.Value,
                        NgayTao = Do_an.Services.DongHoHeThong.BayGio
                    };

                    db.GioHangs.Add(gioHang);

                    db.SaveChanges();
                }

                var chiTiet = db.ChiTietGioHangs.FirstOrDefault(
                    x => x.MaGioHang == gioHang.MaGioHang &&
                         x.MaBienThe == maBienThe
                );

                int soLuongHienTai = chiTiet == null
                    ? 0
                    : chiTiet.SoLuong;

                // Kiem tra truoc khi cong de tranh tran so nguyen.
                if (soLuongHienTai > bienThe.SoLuongTon ||
                    soLuong > bienThe.SoLuongTon - soLuongHienTai)
                {
                    TempData["ThongBaoLoi"] =
                        "Số lượng trong kho không đủ. Hiện chỉ còn " +
                        bienThe.SoLuongTon + " sản phẩm.";

                    return RedirectToAction("Index");
                }

                int tongSoLuong = soLuongHienTai + soLuong;

                if (chiTiet == null)
                {
                    chiTiet = new ChiTietGioHang
                    {
                        MaGioHang = gioHang.MaGioHang,
                        MaBienThe = maBienThe,
                        SoLuong = tongSoLuong
                    };

                    db.ChiTietGioHangs.Add(chiTiet);
                }
                else
                {
                    chiTiet.SoLuong = tongSoLuong;
                }

                db.SaveChanges();

                giaoDich.Commit();

                TempData["ThongBao"] =
                    "Đã thêm sản phẩm vào giỏ hàng.";

                return RedirectToAction("Index");
            }
        }

        // POST: GioHang/CapNhat
        [HttpPost]
        [ValidateAntiForgeryToken]
        [YeuCauKhachHang]
        public ActionResult CapNhat(int id, int soLuong)
        {
            int? maTaiKhoan = LayMaTaiKhoanHienTai();

            if (!maTaiKhoan.HasValue)
            {
                return ChuyenDenDangNhap();
            }

            if (id <= 0 || soLuong <= 0)
            {
                TempData["ThongBaoLoi"] =
                    "Số lượng cập nhật không hợp lệ.";

                return RedirectToAction("Index");
            }

            using (var db = new SPORTIXEntities())
            {
                var gioHang = db.GioHangs.FirstOrDefault(
                    x => x.MaTaiKhoan == maTaiKhoan.Value
                );

                if (gioHang == null)
                {
                    return RedirectToAction("Index");
                }

                var chiTiet = db.ChiTietGioHangs
                    .Include("BienTheSanPham.SanPham")
                    .FirstOrDefault(
                        x => x.MaChiTietGioHang == id &&
                             x.MaGioHang == gioHang.MaGioHang
                    );

                if (chiTiet == null ||
                    chiTiet.BienTheSanPham == null)
                {
                    TempData["ThongBaoLoi"] =
                        "Không tìm thấy sản phẩm trong giỏ.";

                    return RedirectToAction("Index");
                }

                var bienThe = chiTiet.BienTheSanPham;

                if (bienThe.SanPham == null ||
                    !bienThe.DangBan ||
                    !bienThe.SanPham.DangBan)
                {
                    TempData["ThongBaoLoi"] =
                        "Sản phẩm hiện không thể mua.";

                    return RedirectToAction("Index");
                }

                if (soLuong > bienThe.SoLuongTon)
                {
                    TempData["ThongBaoLoi"] =
                        "Số lượng vượt quá tồn kho. Hiện chỉ còn " +
                        bienThe.SoLuongTon + " sản phẩm.";

                    return RedirectToAction("Index");
                }

                chiTiet.SoLuong = soLuong;

                db.SaveChanges();

                TempData["ThongBao"] =
                    "Đã cập nhật giỏ hàng.";

                return RedirectToAction("Index");
            }
        }

        // POST: GioHang/Xoa
        [HttpPost]
        [ValidateAntiForgeryToken]
        [YeuCauKhachHang]
        public ActionResult Xoa(int id)
        {
            int? maTaiKhoan = LayMaTaiKhoanHienTai();

            if (!maTaiKhoan.HasValue)
            {
                return ChuyenDenDangNhap();
            }

            if (id <= 0)
            {
                return RedirectToAction("Index");
            }

            using (var db = new SPORTIXEntities())
            {
                var gioHang = db.GioHangs.FirstOrDefault(
                    x => x.MaTaiKhoan == maTaiKhoan.Value
                );

                if (gioHang == null)
                {
                    return RedirectToAction("Index");
                }

                var chiTiet = db.ChiTietGioHangs.FirstOrDefault(
                    x => x.MaChiTietGioHang == id &&
                         x.MaGioHang == gioHang.MaGioHang
                );

                if (chiTiet == null)
                {
                    TempData["ThongBaoLoi"] =
                        "Không tìm thấy sản phẩm cần xóa.";

                    return RedirectToAction("Index");
                }

                db.ChiTietGioHangs.Remove(chiTiet);

                db.SaveChanges();

                TempData["ThongBao"] =
                    "Đã xóa sản phẩm khỏi giỏ hàng.";

                return RedirectToAction("Index");
            }
        }
        // ===================== GIỎ HÀNG POP-UP (AJAX) =====================

        private JsonResult TraJson(bool ok, string message, long tong)
        {
            return Json(new { ok = ok, message = message, tong = tong });
        }

        private static long DemSoLuongGio(SPORTIXEntities db, int maTaiKhoan)
        {
            return db.ChiTietGioHangs
                .Where(x => x.GioHang.MaTaiKhoan == maTaiKhoan)
                .Sum(x => (long?)x.SoLuong) ?? 0;
        }

        // Dựng dữ liệu giỏ hàng (cùng cách tính với action Index).
        private GioHangViewModel XayDungGioHang(SPORTIXEntities db, int maTaiKhoan)
        {
            var model = new GioHangViewModel();

            var gioHang = db.GioHangs.FirstOrDefault(
                x => x.MaTaiKhoan == maTaiKhoan
            );

            if (gioHang == null)
            {
                return model;
            }

            var danhSachChiTiet = db.ChiTietGioHangs
                .Include("BienTheSanPham.SanPham.HinhAnhSanPhams")
                .Where(x => x.MaGioHang == gioHang.MaGioHang)
                .ToList();

            foreach (var chiTiet in danhSachChiTiet)
            {
                var bienThe = chiTiet.BienTheSanPham;

                if (bienThe == null || bienThe.SanPham == null)
                {
                    continue;
                }

                var sanPham = bienThe.SanPham;
                int phanTramGiam = sanPham.PhanTramGiam;
                decimal giaGoc = bienThe.GiaBan;
                decimal donGia = QuyTacSanPham.GiaSauGiam(giaGoc, phanTramGiam);

                var hinhAnh = sanPham.HinhAnhSanPhams
                    .OrderByDescending(x => x.AnhDaiDien)
                    .ThenBy(x => x.ThuTu)
                    .FirstOrDefault();

                bool conTheMua =
                    bienThe.DangBan &&
                    sanPham.DangBan &&
                    bienThe.SoLuongTon >= chiTiet.SoLuong;

                var dongHang = new GioHangDongViewModel
                {
                    MaChiTietGioHang = chiTiet.MaChiTietGioHang,
                    MaBienThe = bienThe.MaBienThe,
                    TenSanPham = sanPham.TenSanPham,
                    SKU = bienThe.SKU,
                    MauSac = bienThe.MauSac,
                    KichThuoc = bienThe.KichThuoc,
                    DuongDanAnh = hinhAnh == null ? null : hinhAnh.DuongDanAnh,
                    GiaGoc = giaGoc,
                    DonGia = donGia,
                    PhanTramGiam = phanTramGiam,
                    SoLuong = chiTiet.SoLuong,
                    SoLuongTon = bienThe.SoLuongTon,
                    ConTheMua = conTheMua
                };

                model.DongHang.Add(dongHang);
                model.TongSoLuong += chiTiet.SoLuong;
                model.TienHang += dongHang.ThanhTien;
            }

            return model;
        }

        // GET: GioHang/MiniCart  (HTML của pop-up)
        [HttpGet]
        [YeuCauKhachHang]
        [OutputCache(NoStore = true, Duration = 0, VaryByParam = "*")]
        public ActionResult MiniCart()
        {
            int? maTaiKhoan = LayMaTaiKhoanHienTai();

            if (!maTaiKhoan.HasValue)
            {
                return new HttpStatusCodeResult(401, "Cần đăng nhập.");
            }

            using (var db = new SPORTIXEntities())
            {
                return PartialView("_MiniCart", XayDungGioHang(db, maTaiKhoan.Value));
            }
        }

        // POST: GioHang/ThemAjax
        [HttpPost]
        [ValidateAntiForgeryToken]
        [YeuCauKhachHang]
        public ActionResult ThemAjax(int maBienThe, int soLuong = 1)
        {
            int? maTaiKhoan = LayMaTaiKhoanHienTai();

            if (!maTaiKhoan.HasValue)
            {
                return new HttpStatusCodeResult(401, "Cần đăng nhập.");
            }

            if (maBienThe <= 0 || soLuong <= 0)
            {
                return TraJson(false, "Thông tin sản phẩm không hợp lệ.", 0);
            }

            using (var db = new SPORTIXEntities())
            using (var giaoDich = TaoGiaoDichSerializable(db))
            {
                var bienThe = db.BienTheSanPhams
                    .Include("SanPham")
                    .FirstOrDefault(x => x.MaBienThe == maBienThe);

                if (bienThe == null || bienThe.SanPham == null)
                {
                    return TraJson(false, "Không tìm thấy sản phẩm.",
                        DemSoLuongGio(db, maTaiKhoan.Value));
                }

                if (!bienThe.DangBan || !bienThe.SanPham.DangBan)
                {
                    return TraJson(false, "Sản phẩm hiện không được kinh doanh.",
                        DemSoLuongGio(db, maTaiKhoan.Value));
                }

                var gioHang = db.GioHangs.FirstOrDefault(
                    x => x.MaTaiKhoan == maTaiKhoan.Value
                );

                if (gioHang == null)
                {
                    gioHang = new GioHang
                    {
                        MaTaiKhoan = maTaiKhoan.Value,
                        NgayTao = Do_an.Services.DongHoHeThong.BayGio
                    };

                    db.GioHangs.Add(gioHang);
                    db.SaveChanges();
                }

                var chiTiet = db.ChiTietGioHangs.FirstOrDefault(
                    x => x.MaGioHang == gioHang.MaGioHang &&
                         x.MaBienThe == maBienThe
                );

                int soLuongHienTai = chiTiet == null ? 0 : chiTiet.SoLuong;

                if (soLuongHienTai > bienThe.SoLuongTon ||
                    soLuong > bienThe.SoLuongTon - soLuongHienTai)
                {
                    return TraJson(false,
                        "Số lượng trong kho không đủ. Hiện chỉ còn " +
                        bienThe.SoLuongTon + " sản phẩm.",
                        DemSoLuongGio(db, maTaiKhoan.Value));
                }

                int tongSoLuong = soLuongHienTai + soLuong;

                if (chiTiet == null)
                {
                    db.ChiTietGioHangs.Add(new ChiTietGioHang
                    {
                        MaGioHang = gioHang.MaGioHang,
                        MaBienThe = maBienThe,
                        SoLuong = tongSoLuong
                    });
                }
                else
                {
                    chiTiet.SoLuong = tongSoLuong;
                }

                db.SaveChanges();
                giaoDich.Commit();

                return TraJson(true, "Đã thêm sản phẩm vào giỏ hàng.",
                    DemSoLuongGio(db, maTaiKhoan.Value));
            }
        }

        // POST: GioHang/CapNhatAjax
        [HttpPost]
        [ValidateAntiForgeryToken]
        [YeuCauKhachHang]
        public ActionResult CapNhatAjax(int id, int soLuong)
        {
            int? maTaiKhoan = LayMaTaiKhoanHienTai();

            if (!maTaiKhoan.HasValue)
            {
                return new HttpStatusCodeResult(401, "Cần đăng nhập.");
            }

            using (var db = new SPORTIXEntities())
            {
                if (id <= 0 || soLuong <= 0)
                {
                    return TraJson(false, "Số lượng cập nhật không hợp lệ.",
                        DemSoLuongGio(db, maTaiKhoan.Value));
                }

                var gioHang = db.GioHangs.FirstOrDefault(
                    x => x.MaTaiKhoan == maTaiKhoan.Value
                );

                if (gioHang == null)
                {
                    return TraJson(false, "Giỏ hàng trống.", 0);
                }

                var chiTiet = db.ChiTietGioHangs
                    .Include("BienTheSanPham.SanPham")
                    .FirstOrDefault(
                        x => x.MaChiTietGioHang == id &&
                             x.MaGioHang == gioHang.MaGioHang
                    );

                if (chiTiet == null || chiTiet.BienTheSanPham == null)
                {
                    return TraJson(false, "Không tìm thấy sản phẩm trong giỏ.",
                        DemSoLuongGio(db, maTaiKhoan.Value));
                }

                var bienThe = chiTiet.BienTheSanPham;

                if (bienThe.SanPham == null || !bienThe.DangBan || !bienThe.SanPham.DangBan)
                {
                    return TraJson(false, "Sản phẩm hiện không thể mua.",
                        DemSoLuongGio(db, maTaiKhoan.Value));
                }

                if (soLuong > bienThe.SoLuongTon)
                {
                    return TraJson(false,
                        "Số lượng vượt quá tồn kho. Hiện chỉ còn " +
                        bienThe.SoLuongTon + " sản phẩm.",
                        DemSoLuongGio(db, maTaiKhoan.Value));
                }

                chiTiet.SoLuong = soLuong;
                db.SaveChanges();

                return TraJson(true, "Đã cập nhật giỏ hàng.",
                    DemSoLuongGio(db, maTaiKhoan.Value));
            }
        }

        // POST: GioHang/XoaAjax
        [HttpPost]
        [ValidateAntiForgeryToken]
        [YeuCauKhachHang]
        public ActionResult XoaAjax(int id)
        {
            int? maTaiKhoan = LayMaTaiKhoanHienTai();

            if (!maTaiKhoan.HasValue)
            {
                return new HttpStatusCodeResult(401, "Cần đăng nhập.");
            }

            using (var db = new SPORTIXEntities())
            {
                var gioHang = db.GioHangs.FirstOrDefault(
                    x => x.MaTaiKhoan == maTaiKhoan.Value
                );

                if (gioHang == null || id <= 0)
                {
                    return TraJson(false, "Không tìm thấy sản phẩm cần xóa.", 0);
                }

                var chiTiet = db.ChiTietGioHangs.FirstOrDefault(
                    x => x.MaChiTietGioHang == id &&
                         x.MaGioHang == gioHang.MaGioHang
                );

                if (chiTiet == null)
                {
                    return TraJson(false, "Không tìm thấy sản phẩm cần xóa.",
                        DemSoLuongGio(db, maTaiKhoan.Value));
                }

                db.ChiTietGioHangs.Remove(chiTiet);
                db.SaveChanges();

                return TraJson(true, "Đã xóa sản phẩm khỏi giỏ hàng.",
                    DemSoLuongGio(db, maTaiKhoan.Value));
            }
        }
    }
}
