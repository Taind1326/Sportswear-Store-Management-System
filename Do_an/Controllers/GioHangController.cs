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

        private ActionResult ChuyenDenDangNhap()
        {
            string returnUrl = Url.Action("Index", "GioHang");

            return RedirectToAction(
                "DangNhap",
                "TaiKhoan",
                new { returnUrl = returnUrl }
            );
        }

        private DbTransaction TaoGiaoDichSerializable(SPORTIXEntities db)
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

        private ActionResult TraLoiThemGioHang(
            bool laAjax,
            string thongBao)
        {
            if (laAjax)
            {
                return Json(new
                {
                    success = false,
                    message = thongBao
                });
            }

            TempData["ThongBaoLoi"] = thongBao;

            return RedirectToAction("Index");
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
        [HttpGet]
        public ActionResult Them()
        {
            return RedirectToAction("Index");
        }

        // POST: GioHang/Them
        // ThemGioHang: them bang AJAX, khong chuyen trang.
        // MuaNgay: them san pham va chuyen den trang dat hang.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [YeuCauKhachHang]
        public ActionResult Them(
            int maBienThe,
            int soLuong = 1,
            string hanhDong = "ThemGioHang")
        {
            bool laAjax = Request.IsAjaxRequest();

            bool muaNgay = string.Equals(
                hanhDong,
                "MuaNgay",
                StringComparison.OrdinalIgnoreCase
            );

            int? maTaiKhoan = LayMaTaiKhoanHienTai();

            if (!maTaiKhoan.HasValue)
            {
                if (laAjax)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Vui lòng đăng nhập để thêm sản phẩm vào giỏ hàng.",
                        redirectUrl = Url.Action("DangNhap", "TaiKhoan")
                    });
                }

                return ChuyenDenDangNhap();
            }

            if (maBienThe <= 0 || soLuong <= 0)
            {
                return TraLoiThemGioHang(
                    laAjax,
                    "Thông tin sản phẩm hoặc số lượng không hợp lệ."
                );
            }

            try
            {
                using (var db = new SPORTIXEntities())
                using (var giaoDich = TaoGiaoDichSerializable(db))
                {
                    var bienThe = db.BienTheSanPhams
                        .Include("SanPham")
                        .FirstOrDefault(x => x.MaBienThe == maBienThe);

                    if (bienThe == null || bienThe.SanPham == null)
                    {
                        return TraLoiThemGioHang(
                            laAjax,
                            "Không tìm thấy phân loại sản phẩm."
                        );
                    }

                    if (!bienThe.DangBan || !bienThe.SanPham.DangBan)
                    {
                        return TraLoiThemGioHang(
                            laAjax,
                            "Sản phẩm hiện không được kinh doanh."
                        );
                    }

                    var gioHang = db.GioHangs.FirstOrDefault(
                        x => x.MaTaiKhoan == maTaiKhoan.Value
                    );

                    if (gioHang == null)
                    {
                        gioHang = new GioHang
                        {
                            MaTaiKhoan = maTaiKhoan.Value,
                            NgayTao = DateTime.Now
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

                    if (soLuongHienTai > bienThe.SoLuongTon ||
                        soLuong > bienThe.SoLuongTon - soLuongHienTai)
                    {
                        return TraLoiThemGioHang(
                            laAjax,
                            "Số lượng trong kho không đủ. Hiện chỉ còn " +
                            bienThe.SoLuongTon + " sản phẩm."
                        );
                    }

                    int tongSoLuongBienThe = soLuongHienTai + soLuong;

                    if (chiTiet == null)
                    {
                        chiTiet = new ChiTietGioHang
                        {
                            MaGioHang = gioHang.MaGioHang,
                            MaBienThe = maBienThe,
                            SoLuong = tongSoLuongBienThe
                        };

                        db.ChiTietGioHangs.Add(chiTiet);
                    }
                    else
                    {
                        chiTiet.SoLuong = tongSoLuongBienThe;
                    }

                    db.SaveChanges();

                    long tongSoLuongTrongGio = db.ChiTietGioHangs
                        .Where(x => x.MaGioHang == gioHang.MaGioHang)
                        .Sum(x => (long?)x.SoLuong) ?? 0;

                    giaoDich.Commit();

                    if (laAjax)
                    {
                        return Json(new
                        {
                            success = true,
                            message = "Đã thêm sản phẩm vào giỏ hàng.",
                            soLuong = tongSoLuongTrongGio
                        });
                    }
                }

                if (muaNgay)
                {
                    return RedirectToAction("DatHang", "DonHang");
                }

                TempData["ThongBao"] =
                    "Đã thêm sản phẩm vào giỏ hàng.";

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);

                return TraLoiThemGioHang(
                    laAjax,
                    "Không thể thêm sản phẩm vào giỏ hàng. Vui lòng thử lại."
                );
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
    }
}