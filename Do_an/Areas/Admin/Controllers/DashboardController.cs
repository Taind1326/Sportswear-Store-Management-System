using Do_an.Models;
using Do_an.Services;
using Do_an.ViewModels;
using System;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Web.Mvc;

namespace Do_an.Areas.Admin.Controllers
{
    public class DashboardController : Controller
    {
        private readonly SPORTIXEntities db = new SPORTIXEntities();

        protected override void OnActionExecuting(
            ActionExecutingContext filterContext)
        {
            int maTaiKhoan;

            bool daDangNhap = int.TryParse(
                Convert.ToString(Session["MaTaiKhoan"]),
                out maTaiKhoan);

            if (!daDangNhap || maTaiKhoan <= 0)
            {
                filterContext.Result = new HttpStatusCodeResult(
                    HttpStatusCode.Unauthorized);

                return;
            }

            bool coQuyen = db.TaiKhoans
                .AsNoTracking()
                .Any(x =>
                    x.MaTaiKhoan == maTaiKhoan &&
                    x.VaiTro == "Admin" &&
                    x.HoatDong);

            if (!coQuyen)
            {
                filterContext.Result = new HttpStatusCodeResult(
                    HttpStatusCode.Forbidden);

                return;
            }

            base.OnActionExecuting(filterContext);
        }

        [HttpGet]
        public ActionResult Index()
        {
            var svc = new ThongKeService();

            var bayGio = DongHoHeThong.BayGio;
            var homNay = bayGio.Date;
            var homQua = homNay.AddDays(-1);
            var ngayMai = homNay.AddDays(1);
            var dauThang = new DateTime(homNay.Year, homNay.Month, 1);
            var dauThangTruoc = dauThang.AddMonths(-1);
            var bayNgayTruoc = homNay.AddDays(-6);
            var baMuoiNgayTruoc = homNay.AddDays(-29);

            // So sánh công bằng: tháng trước chỉ tính đến cùng ngày trong tháng.
            var denCungKyThangTruoc = dauThangTruoc.AddDays(homNay.Day);
            if (denCungKyThangTruoc > dauThang) denCungKyThangTruoc = dauThang;

            var canhBaos = db.CanhBaoTonKhoes
                .AsNoTracking()
                .Include(x => x.BienTheSanPham.SanPham)
                .Where(x =>
                    x.DangCanhBao &&
                    x.BienTheSanPham.DangBan &&
                    x.BienTheSanPham.SanPham.DangBan
                    )
                .OrderBy(x => x.BienTheSanPham.SoLuongTon)
                .ThenBy(x => x.BienTheSanPham.SanPham.TenSanPham)
                .ThenBy(x => x.MaBienThe)
                .ToList();
            var nguong = CanhBaoTonKhoService.LayNguong(db);
            canhBaos = canhBaos
                .Where(x => x.BienTheSanPham.SoLuongTon == 0 ||
                            x.BienTheSanPham.SoLuongTon <= nguong[x.BienTheSanPham.MaSanPham])
                .ToList();
            var donHang = db.DonHangs.AsNoTracking();

            var model = new DashboardViewModel
            {
                TenAdmin = Convert.ToString(Session["HoTen"]),
                BayGio = bayGio,

                DoanhThuHomNay = svc.TinhThucThu(db, homNay, ngayMai),
                DoanhThuHomQua = svc.TinhThucThu(db, homQua, homNay),
                DoanhThuThangNay = svc.TinhThucThu(db, dauThang, ngayMai),
                DoanhThuCungKyThangTruoc = svc.TinhThucThu(db, dauThangTruoc, denCungKyThangTruoc),

                SoDonHomNay = donHang.Count(x => x.NgayDat >= homNay && x.NgayDat < ngayMai),
                SoDonHomQua = donHang.Count(x => x.NgayDat >= homQua && x.NgayDat < homNay),

                // Cùng điều kiện sản phẩm đang hiển thị trong danh mục khách hàng.
                SoSanPhamDangBan = db.SanPhams.AsNoTracking().Count(x =>
                    x.DangBan && x.BienTheSanPhams.Any(bt => bt.DangBan)),
                SoTaiKhoanKhachHang = db.TaiKhoans.AsNoTracking().Count(x =>
                    x.VaiTro == XacThucService.VaiTroUser),
                KhachMoi7Ngay = db.TaiKhoans.AsNoTracking().Count(x =>
                    x.VaiTro == XacThucService.VaiTroUser && x.NgayTao >= bayNgayTruoc),
                SoDonChoXacNhan = donHang.Count(x => x.TrangThai == TrangThaiDonHang.ChoXacNhan),
                SoDonChoHoanTien = db.ThanhToans.AsNoTracking().Count(x =>
                    x.TrangThai == TrangThaiThanhToan.ChoHoanTien),
                SoMaDangChay = db.MaGiamGias.AsNoTracking().Count(x =>
                    x.HoatDong && x.NgayBatDau <= bayGio && x.NgayKetThuc >= bayGio),

                Cac30Ngay = svc.TinhCacKy(db, baMuoiNgayTruoc, ngayMai, true),
                TrangThaiDon30Ngay = donHang
                    .Where(x => x.NgayDat >= baMuoiNgayTruoc && x.NgayDat < ngayMai)
                    .GroupBy(x => x.TrangThai)
                    .Select(g => new ThongKeTrangThaiViewModel { TrangThai = g.Key, SoDon = g.Count() })
                    .ToList(),
                SanPhamBanChay = svc.SanPhamBanChay(db, dauThang, ngayMai, 5),
                CanhBaos = canhBaos,

                DonHangMoiNhats = donHang
                    .OrderByDescending(x => x.NgayDat)
                    .ThenByDescending(x => x.MaDonHang)
                    .Take(8)
                    .Select(x => new DashboardDonHangItemViewModel
                    {
                        MaDonHang = x.MaDonHang,
                        HoTenNguoiNhan = x.HoTenNguoiNhan,
                        NgayDat = x.NgayDat,
                        TongTien = x.TongTien ?? 0m,
                        TrangThai = x.TrangThai,
                        PhuongThuc = x.ThanhToans
                            .OrderByDescending(t => t.MaThanhToan)
                            .Select(t => t.PhuongThuc).FirstOrDefault(),
                        TrangThaiThanhToan = x.ThanhToans
                            .OrderByDescending(t => t.MaThanhToan)
                            .Select(t => t.TrangThai).FirstOrDefault()
                    })
                    .ToList()
            };

            try
            {
                using (var ctx = new DanhGiaContext())
                {
                    var danhGia = ctx.DanhGias.AsNoTracking().Where(x => x.HienThi);
                    model.SoDanhGia = danhGia.Count();
                    model.DiemDanhGia = model.SoDanhGia == 0
                        ? 0
                        : danhGia.Average(x => (double)x.SoSao);
                }
            }
            catch
            {
                // Không để lỗi bảng đánh giá làm hỏng cả trang tổng quan.
                model.SoDanhGia = 0;
                model.DiemDanhGia = 0;
            }

            return View(model);
        }

        [HttpGet]
        public ActionResult MoBoSungHang(int id, int maBienThe)
        {
            if (id <= 0 || maBienThe <= 0)
            {
                return new HttpStatusCodeResult(
                    HttpStatusCode.BadRequest);
            }

            var phanLoai = db.BienTheSanPhams
                .AsNoTracking()
                .Include(x => x.SanPham)
                .SingleOrDefault(x =>
                    x.MaBienThe == maBienThe &&
                    x.MaSanPham == id);

            if (phanLoai == null)
            {
                return HttpNotFound(
                    "Không tìm thấy phân loại thuộc sản phẩm này.");
            }

            var danhSach = db.BienTheSanPhams
                .AsNoTracking()
                .Where(x => x.MaSanPham == id)
                .OrderBy(x => x.MauSac)
                .ThenBy(x => x.KichThuoc)
                .ToList();

            var vi = CultureInfo.GetCultureInfo("vi-VN");

            var model = new BoSungHangViewModel
            {
                MaSanPham = id,
                TenSanPham = phanLoai.SanPham.TenSanPham,
                MaBienThe = maBienThe,
                YeuCauId = Guid.NewGuid(),

                DanhSachPhanLoai = danhSach
                    .Select(x => new SelectListItem
                    {
                        Value = x.MaBienThe.ToString(),
                        Text = x.MauSac
                            + " / "
                            + x.KichThuoc
                            + " — đang còn "
                            + x.SoLuongTon.ToString("N0", vi)
                            + (x.DangBan ? "" : " (ngừng bán)"),
                        Selected = x.MaBienThe == maBienThe
                    })
                    .ToList()
            };

            return View(
                "~/Areas/Admin/Views/SanPham/BoSungHang.cshtml",
                model);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}