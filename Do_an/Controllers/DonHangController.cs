
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.Common;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using Do_an.Models;
using Do_an.Services;
using Do_an.ViewModels;

namespace Do_an.Controllers
{
    [YeuCauKhachHang]
    public partial class DonHangController : Controller
    {
        private readonly DonHangService dichVu = new DonHangService();

        private const decimal TV3PhiVanChuyenNgoaiSaiGon = 30000m;

        // Session rieng cho luong Mua ngay.
        private const string TV3SessionMuaNgay = "SPORTIX_MUA_NGAY";
        private const string TV3SessionMaBienThe = "SPORTIX_MA_BIEN_THE_MUA_NGAY";
        private const string TV3SessionSoLuong = "SPORTIX_SO_LUONG_MUA_NGAY";

        // =====================================================
        // DU LIEU DONG HANG NOI BO
        // Dung chung cho gio hang va Mua ngay.
        // Khong tao ChiTietGioHang gia.
        // =====================================================

        private sealed class TV3DongDatHang
        {
            public BienTheSanPham BienThe { get; set; }

            public int SoLuong { get; set; }
        }

        // =====================================================
        // KIEM TRA SESSION MUA NGAY
        // =====================================================

        private bool TV3DangMuaNgay()
        {
            return Session != null &&
                   object.Equals(Session[TV3SessionMuaNgay], true);
        }

        private bool TV3LayThongTinMuaNgay(
            out int maBienThe,
            out int soLuong)
        {
            maBienThe = 0;
            soLuong = 0;

            if (!TV3DangMuaNgay() || Session == null)
                return false;

            bool maHopLe = int.TryParse(
                Convert.ToString(
                    Session[TV3SessionMaBienThe],
                    CultureInfo.InvariantCulture
                ),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out maBienThe
            );

            bool soLuongHopLe = int.TryParse(
                Convert.ToString(
                    Session[TV3SessionSoLuong],
                    CultureInfo.InvariantCulture
                ),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out soLuong
            );

            return maHopLe &&
                   soLuongHopLe &&
                   maBienThe > 0 &&
                   soLuong > 0;
        }

        private void TV3LuuMuaNgay(int maBienThe, int soLuong)
        {
            Session[TV3SessionMuaNgay] = true;
            Session[TV3SessionMaBienThe] = maBienThe;
            Session[TV3SessionSoLuong] = soLuong;
        }

        private void TV3XoaMuaNgay()
        {
            if (Session == null)
                return;

            Session.Remove(TV3SessionMuaNgay);
            Session.Remove(TV3SessionMaBienThe);
            Session.Remove(TV3SessionSoLuong);
        }

        // =====================================================
        // LAY DANH SACH DONG HANG
        //
        // Mua ngay: lay 1 bien the + so luong trong Session.
        // Gio hang: lay cac dong trong ChiTietGioHang.
        //
        // Ca hai luong deu doc lai du lieu tu database.
        // =====================================================

        private List<TV3DongDatHang> TV3LayDanhSachDongHang(
            SPORTIXEntities db,
            int maTaiKhoan)
        {
            var ketQua = new List<TV3DongDatHang>();

            // LUONG MUA NGAY.
            if (TV3DangMuaNgay())
            {
                int maBienThe;
                int soLuong;

                if (!TV3LayThongTinMuaNgay(
                    out maBienThe,
                    out soLuong))
                {
                    return ketQua;
                }

                var bienThe = db.BienTheSanPhams
                    .Include("SanPham.HinhAnhSanPhams")
                    .FirstOrDefault(x =>
                        x.MaBienThe == maBienThe
                    );

                if (bienThe == null)
                    return ketQua;

                ketQua.Add(new TV3DongDatHang
                {
                    BienThe = bienThe,
                    SoLuong = soLuong
                });

                return ketQua;
            }

            // LUONG GIO HANG THONG THUONG.
            var gioHang = db.GioHangs.FirstOrDefault(
                x => x.MaTaiKhoan == maTaiKhoan
            );

            if (gioHang == null)
                return ketQua;

            var danhSachGioHang = db.ChiTietGioHangs
                .Include("BienTheSanPham.SanPham.HinhAnhSanPhams")
                .Where(x => x.MaGioHang == gioHang.MaGioHang)
                .ToList();

            foreach (var dong in danhSachGioHang)
            {
                if (dong.BienTheSanPham == null ||
                    dong.BienTheSanPham.SanPham == null)
                {
                    continue;
                }

                ketQua.Add(new TV3DongDatHang
                {
                    BienThe = dong.BienTheSanPham,
                    SoLuong = dong.SoLuong
                });
            }

            return ketQua;
        }

        // =====================================================
        // CHUAN HOA TINH THANH
        // =====================================================

        private static string TV3ChuanHoaTinhThanh(string tinhThanh)
        {
            if (string.IsNullOrWhiteSpace(tinhThanh))
                return string.Empty;

            string chuoi = tinhThanh.Trim().Normalize(
                NormalizationForm.FormD
            );

            var ketQua = new StringBuilder();

            foreach (char kyTu in chuoi)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(kyTu) !=
                    UnicodeCategory.NonSpacingMark)
                {
                    ketQua.Append(kyTu);
                }
            }

            return ketQua.ToString()
                .Normalize(NormalizationForm.FormC)
                .Replace("đ", "d")
                .Replace("Đ", "D")
                .ToLowerInvariant()
                .Replace(" ", string.Empty)
                .Replace("-", string.Empty)
                .Replace(".", string.Empty);
        }

        // =====================================================
        // TINH PHI VAN CHUYEN
        // =====================================================

        private static decimal TV3TinhPhiVanChuyen(string tinhThanh)
        {
            string tenTinh = TV3ChuanHoaTinhThanh(tinhThanh);

            if (tenTinh == "thanhphohochiminh" ||
                tenTinh == "tphochiminh" ||
                tenTinh == "tphcm")
            {
                return 0m;
            }

            return TV3PhiVanChuyenNgoaiSaiGon;
        }

        // =====================================================
        // TAO GIAO DICH SERIALIZABLE
        // =====================================================

        private DbTransaction TV3TaoGiaoDichSerializable(
            SPORTIXEntities db)
        {
            var ketNoi = ((IObjectContextAdapter)db)
                .ObjectContext.Connection;

            if (ketNoi.State != ConnectionState.Open)
                ketNoi.Open();

            return ketNoi.BeginTransaction(
                IsolationLevel.Serializable
            );
        }

        // =====================================================
        // KIEM TRA VA DOC TOA DO
        // =====================================================

        private bool TV3DocToaDo(
            DatHangViewModel model,
            out decimal? viDo,
            out decimal? kinhDo)
        {
            viDo = null;
            kinhDo = null;

            if (model == null)
                return true;

            string rawViDo = (model.ViDo ?? string.Empty).Trim();
            string rawKinhDo = (model.KinhDo ?? string.Empty).Trim();

            bool coViDo = !string.IsNullOrWhiteSpace(rawViDo);
            bool coKinhDo = !string.IsNullOrWhiteSpace(rawKinhDo);

            if (!coViDo && !coKinhDo)
                return true;

            if (!coViDo || !coKinhDo)
            {
                ModelState.AddModelError(
                    "",
                    "Tọa độ giao hàng chưa đầy đủ. Vui lòng chọn lại vị trí trên bản đồ."
                );

                return false;
            }

            decimal viDoTam;
            decimal kinhDoTam;

            bool viDoHopLe = decimal.TryParse(
                rawViDo,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out viDoTam
            );

            bool kinhDoHopLe = decimal.TryParse(
                rawKinhDo,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out kinhDoTam
            );

            if (!viDoHopLe ||
                !kinhDoHopLe ||
                viDoTam < -90m ||
                viDoTam > 90m ||
                kinhDoTam < -180m ||
                kinhDoTam > 180m)
            {
                ModelState.AddModelError(
                    "",
                    "Tọa độ giao hàng không hợp lệ. Vui lòng chọn lại vị trí trên bản đồ."
                );

                return false;
            }

            viDo = viDoTam;
            kinhDo = kinhDoTam;

            return true;
        }

        // =====================================================
        // DANH SACH VA LICH SU DON HANG
        // =====================================================

        [HttpGet]
        public ActionResult Index(string trangThai, int trang = 1)
        {
            return LichSu(trangThai, trang);
        }

        [HttpGet]
        public ActionResult LichSu(string trangThai, int trang = 1)
        {
            int? maTaiKhoan =
                XacThucService.LayMaTaiKhoanHienTai();

            if (!maTaiKhoan.HasValue)
                return RedirectToAction("DangNhap", "TaiKhoan");

            using (var db = new SPORTIXEntities())
            {
                var q = dichVu.TruyVan(
                    db,
                    maTaiKhoan.Value,
                    trangThai,
                    null
                );

                int tong = q.Count();

                int tongTrang = Math.Max(
                    1,
                    (int)Math.Ceiling(
                        tong / (double)DonHangService.KichThuocTrang
                    )
                );

                trang = Math.Max(1, Math.Min(trang, tongTrang));

                var ds = q
                    .Include(x => x.ThanhToans)
                    .OrderByDescending(x => x.NgayDat)
                    .ThenByDescending(x => x.MaDonHang)
                    .Skip(
                        (trang - 1) * DonHangService.KichThuocTrang
                    )
                    .Take(DonHangService.KichThuocTrang)
                    .ToList();

                return View("LichSu", new DanhSachDonHangViewModel
                {
                    DonHangs = ds,
                    TrangThai = trangThai,
                    Trang = trang,
                    TongTrang = tongTrang,
                    TongSo = tong
                });
            }
        }

        // =====================================================
        // CHI TIET DON HANG
        // =====================================================

        [HttpGet]
        public ActionResult ChiTiet(int id)
        {
            int? maTaiKhoan =
                XacThucService.LayMaTaiKhoanHienTai();

            if (!maTaiKhoan.HasValue)
                return RedirectToAction("DangNhap", "TaiKhoan");

            using (var db = new SPORTIXEntities())
            {
                DonHang don = db.DonHangs
                    .AsNoTracking()
                    .FirstOrDefault(x =>
                        x.MaDonHang == id &&
                        x.MaTaiKhoan == maTaiKhoan.Value
                    );

                if (don == null)
                    return HttpNotFound();

                var model = new ChiTietDonHangViewModel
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
                };

                if (don.TrangThai == TrangThaiDonHang.DaGiao)
                {
                    model.DanhGiaSanPham = DanhGiaService.LayChoDonHang(
                        db,
                        maTaiKhoan.Value,
                        model.Dong
                    );
                }

                return View(model);
            }
        }

        // =====================================================
        // KHACH HANG HUY DON
        // =====================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Huy(
            int id,
            string lyDo,
            string nganHangHoanTien,
            string soTaiKhoanHoanTien,
            string chuTaiKhoanHoanTien)
        {
            int? maTaiKhoan =
                XacThucService.LayMaTaiKhoanHienTai();

            if (!maTaiKhoan.HasValue)
                return RedirectToAction("DangNhap", "TaiKhoan");

            KetQuaHuyDon kq = dichVu.HuyDon(
                id,
                lyDo,
                maTaiKhoan.Value,
                maTaiKhoan.Value,
                nganHangHoanTien,
                soTaiKhoanHoanTien,
                chuTaiKhoanHoanTien
            );

            switch (kq)
            {
                case KetQuaHuyDon.ThanhCong:
                    TempData["ThanhCong"] =
                        "Đã hủy đơn #" + id + ".";
                    break;

                case KetQuaHuyDon.DaHuyTruocDo:
                    TempData["Loi"] =
                        "Đơn hàng này đã được hủy trước đó.";
                    break;

                case KetQuaHuyDon.KhongTheHuy:
                    TempData["Loi"] =
                        "Chỉ hủy được đơn đang ở trạng thái Chờ xác nhận.";
                    break;

                case KetQuaHuyDon.ThieuThongTinHoanTien:
                    TempData["Loi"] =
                        "Bạn đã thanh toán chuyển khoản. " +
                        "Vui lòng nhập đầy đủ ngân hàng, số tài khoản " +
                        "và tên chủ tài khoản để nhận hoàn tiền.";
                    break;

                case KetQuaHuyDon.ThongTinHoanTienKhongHopLe:
                    TempData["Loi"] =
                        "Thông tin nhận hoàn tiền vượt quá độ dài cho phép. " +
                        "Vui lòng kiểm tra lại.";
                    break;

                case KetQuaHuyDon.KhongCoQuyen:
                    return new HttpStatusCodeResult(403);

                default:
                    return HttpNotFound();
            }

            return RedirectToAction("ChiTiet", new { id = id });
        }

        // =====================================================
        // MUA NGAY
        //
        // Nhan maBienThe va soLuong tu form ChiTiet.cshtml.
        // Luu rieng vao Session.
        // KHONG them vao ChiTietGioHang.
        // =====================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult MuaNgay(FormCollection form)
        {
            // Xoa lua chon mua nhanh cu neu co.
            TV3XoaMuaNgay();

            Session.Remove("MaDonHangVuaTao");

            int? maTaiKhoan =
                XacThucService.LayMaTaiKhoanHienTai();

            if (!maTaiKhoan.HasValue)
                return RedirectToAction("DangNhap", "TaiKhoan");

            int maBienThe;
            int soLuong;

            bool maHopLe = int.TryParse(
                form == null ? null : form["maBienThe"],
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out maBienThe
            );

            bool soLuongHopLe = int.TryParse(
                form == null ? null : form["soLuong"],
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out soLuong
            );

            if (!maHopLe ||
                !soLuongHopLe ||
                maBienThe <= 0 ||
                soLuong <= 0)
            {
                TempData["ThongBaoLoi"] =
                    "Vui lòng chọn màu, kích cỡ và số lượng hợp lệ.";

                return RedirectToAction("Index", "SanPham");
            }

            using (var db = new SPORTIXEntities())
            {
                var bienThe = db.BienTheSanPhams
                    .Include("SanPham")
                    .FirstOrDefault(x =>
                        x.MaBienThe == maBienThe
                    );

                if (bienThe == null ||
                    bienThe.SanPham == null)
                {
                    TempData["ThongBaoLoi"] =
                        "Phân loại sản phẩm không còn tồn tại.";

                    return RedirectToAction("Index", "SanPham");
                }

                if (!bienThe.DangBan ||
                    !bienThe.SanPham.DangBan)
                {
                    TempData["ThongBaoLoi"] =
                        "Sản phẩm hiện không còn được kinh doanh.";

                    return RedirectToAction("Index", "SanPham");
                }

                if (bienThe.SoLuongTon <= 0 ||
                    soLuong > bienThe.SoLuongTon)
                {
                    TempData["ThongBaoLoi"] =
                        "Số lượng sản phẩm không đủ trong kho. Vui lòng chọn lại.";

                    return RedirectToAction(
                        "ChiTiet",
                        "SanPham",
                        new { id = bienThe.SanPham.MaSanPham }
                    );
                }
            }

            // Luu rieng lua chon mua ngay, khong dong cham gio hang.
            TV3LuuMuaNgay(maBienThe, soLuong);

            return RedirectToAction(
                "DatHang",
                new { muaNgay = true }
            );
        }

        // =====================================================
        // KIEM TRA MA GIAM GIA
        // Tien hang duoc tinh lai tren server.
        // =====================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult KiemTraMa(string maCode, decimal tienHang)
        {
            int? maTaiKhoan =
                XacThucService.LayMaTaiKhoanHienTai();

            if (!maTaiKhoan.HasValue)
            {
                return Json(new
                {
                    hopLe = false,
                    loi = "Vui lòng đăng nhập lại.",
                    tienGiam = 0,
                    tienSauGiam = 0
                });
            }

            using (var db = new SPORTIXEntities())
            {
                decimal tienHangThucTe = TV3TinhTienHang(
                    db,
                    maTaiKhoan.Value
                );

                KetQuaMaGiamGia kq =
                    KhuyenMaiService.KiemTraVaTinh(
                        db,
                        maCode,
                        tienHangThucTe,
                        maTaiKhoan.Value
                    );

                if (!kq.HopLe)
                {
                    return Json(new
                    {
                        hopLe = false,
                        loi = kq.LoiHienThi,
                        tienGiam = 0,
                        tienSauGiam = tienHangThucTe
                    });
                }

                var voucher = db.MaGiamGias
                    .AsNoTracking()
                    .FirstOrDefault(x => x.MaCode == kq.MaCode);

                if (voucher == null)
                {
                    return Json(new
                    {
                        hopLe = false,
                        loi = "Không tìm thấy thông tin mã giảm giá.",
                        tienGiam = 0,
                        tienSauGiam = tienHangThucTe
                    });
                }

                return Json(new
                {
                    hopLe = true,
                    loi = "",
                    tienGiam = kq.TienGiam,
                    tienSauGiam = kq.TienSauGiam,

                    tenKhuyenMai = voucher.TenKhuyenMai,
                    loaiGiam = voucher.LoaiGiam,
                    giaTriGiam = voucher.GiaTriGiam,
                    giamToiDa = voucher.GiamToiDa
                });
            }
        }

        // =====================================================
        // TRANG DAT HANG GET
        //
        // muaNgay = true: giu Session Mua ngay.
        // muaNgay = false: xoa Session Mua ngay va dung gio hang.
        // =====================================================

        [HttpGet]
        public ActionResult DatHang(bool muaNgay = false)
        {
            int? maTaiKhoan =
                XacThucService.LayMaTaiKhoanHienTai();

            if (!maTaiKhoan.HasValue)
                return RedirectToAction("DangNhap", "TaiKhoan");

            if (!muaNgay)
            {
                TV3XoaMuaNgay();
            }
            else if (!TV3DangMuaNgay())
            {
                TempData["ThongBaoLoi"] =
                    "Phiên mua ngay đã hết hạn. Vui lòng chọn sản phẩm lại.";

                return RedirectToAction("Index", "SanPham");
            }

            using (var db = new SPORTIXEntities())
            {
                var model = TV3NapLaiDanhSach(
                    db,
                    maTaiKhoan.Value,
                    new DatHangViewModel()
                );

                if (model.DongHang.Count == 0)
                {
                    // Khong chuyen sang gio hang neu dang mua nhanh.
                    if (muaNgay)
                    {
                        TV3XoaMuaNgay();

                        TempData["ThongBaoLoi"] =
                            "Không tìm thấy sản phẩm cần mua. Vui lòng thử lại.";

                        return RedirectToAction("Index", "SanPham");
                    }

                    int maDonVuaTao;

                    if (int.TryParse(
                        Convert.ToString(
                            Session["MaDonHangVuaTao"],
                            CultureInfo.InvariantCulture
                        ),
                        out maDonVuaTao))
                    {
                        var donVuaTao = db.DonHangs
                            .AsNoTracking()
                            .FirstOrDefault(x =>
                                x.MaDonHang == maDonVuaTao &&
                                x.MaTaiKhoan == maTaiKhoan.Value
                            );

                        if (donVuaTao != null)
                        {
                            return RedirectToAction(
                                "ChiTiet",
                                new { id = donVuaTao.MaDonHang }
                            );
                        }

                        Session.Remove("MaDonHangVuaTao");
                    }

                    TempData["ThongBaoLoi"] =
                        "Giỏ hàng đang trống.";

                    return RedirectToAction("Index", "GioHang");
                }

                model.PhuongThucThanhToan = "COD";

                var danhSachDiaChi = ViewBag.DanhSachDiaChiDaLuu
                    as List<DiaChi>
                    ?? new List<DiaChi>();

                var diaChiMacDinh = danhSachDiaChi
                    .FirstOrDefault(x => x.MacDinh);

                if (diaChiMacDinh != null)
                {
                    model.MaDiaChiDaChon = diaChiMacDinh.MaDiaChi;
                    model.HoTenNguoiNhan = diaChiMacDinh.HoTenNguoiNhan;
                    model.SoDienThoai = diaChiMacDinh.SoDienThoai;
                    model.TinhThanh = diaChiMacDinh.TinhThanh;
                    model.PhuongXa = diaChiMacDinh.PhuongXa;
                    model.DiaChiCuThe = diaChiMacDinh.DiaChiCuThe;
                }

                model.PhiVanChuyen =
                    TV3TinhPhiVanChuyen(model.TinhThanh);

                model.TongTien =
                    model.TienHang -
                    model.TienGiam +
                    model.PhiVanChuyen;

                return View("DatHang", model);
            }
        }

        // =====================================================
        // XU LY DAT HANG COD / CHUYEN KHOAN
        // =====================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DatHang(DatHangViewModel model)
        {
            int? maTaiKhoan =
                XacThucService.LayMaTaiKhoanHienTai();

            if (!maTaiKhoan.HasValue)
                return RedirectToAction("DangNhap", "TaiKhoan");

            if (model == null)
                model = new DatHangViewModel();

            bool laMuaNgay = TV3DangMuaNgay();

            string phuongThuc =
                (model.PhuongThucThanhToan ?? "").Trim();

            if (phuongThuc != "COD" &&
                phuongThuc != "ChuyenKhoan")
            {
                ModelState.AddModelError(
                    "PhuongThucThanhToan",
                    "Phương thức thanh toán không hợp lệ."
                );
            }

            decimal? viDo;
            decimal? kinhDo;

            TV3DocToaDo(
                model,
                out viDo,
                out kinhDo
            );

            if (!ModelState.IsValid)
            {
                using (var db = new SPORTIXEntities())
                {
                    TV3NapLaiDanhSach(
                        db,
                        maTaiKhoan.Value,
                        model
                    );

                    return View("DatHang", model);
                }
            }

            int maDonHangMoi = 0;

            try
            {
                using (var db = new SPORTIXEntities())
                using (var giaoDich = TV3TaoGiaoDichSerializable(db))
                {
                    if (!string.IsNullOrWhiteSpace(model.MaCode))
                    {
                        // Giữ khóa tài khoản đến khi commit/rollback trước khi đọc giỏ.
                        // Hai yêu cầu có voucher của cùng tài khoản phải xử lý lần lượt.
                        int taiKhoanDaKhoa = db.Database.SqlQuery<int>(
                            @"SELECT MaTaiKhoan FROM dbo.TaiKhoan WITH (UPDLOCK, HOLDLOCK)
                              WHERE MaTaiKhoan = @p0",
                            maTaiKhoan.Value).SingleOrDefault();

                        if (taiKhoanDaKhoa == 0)
                            throw new InvalidOperationException("Không tìm thấy tài khoản đặt hàng.");
                    }

                    // Lay danh sach theo dung luong dang thuc hien.
                    // Mua ngay khong doc ChiTietGioHang.
                    var danhSachDatHang = TV3LayDanhSachDongHang(
                        db,
                        maTaiKhoan.Value
                    );

                    if (danhSachDatHang.Count == 0)
                    {
                        throw new InvalidOperationException(
                            laMuaNgay
                                ? "Không tìm thấy sản phẩm cần mua ngay."
                                : "Giỏ hàng đang trống."
                        );
                    }

                    decimal tienHang = 0m;

                    // 1. KIEM TRA SAN PHAM, TRANG THAI VA TON KHO.

                    foreach (var dong in danhSachDatHang)
                    {
                        var bienThe = dong.BienThe;

                        if (bienThe == null ||
                            bienThe.SanPham == null)
                        {
                            throw new InvalidOperationException(
                                "Có sản phẩm không còn tồn tại."
                            );
                        }

                        var sanPham = bienThe.SanPham;

                        if (!bienThe.DangBan ||
                            !sanPham.DangBan)
                        {
                            throw new InvalidOperationException(
                                "Sản phẩm " + sanPham.TenSanPham +
                                " hiện không còn được kinh doanh."
                            );
                        }

                        if (dong.SoLuong <= 0 ||
                            dong.SoLuong > bienThe.SoLuongTon)
                        {
                            throw new InvalidOperationException(
                                "Sản phẩm " + sanPham.TenSanPham +
                                " không đủ số lượng tồn kho."
                            );
                        }

                        decimal donGia = QuyTacSanPham.GiaSauGiam(
                            bienThe.GiaBan,
                            sanPham.PhanTramGiam
                        );

                        tienHang += donGia * dong.SoLuong;
                    }

                    // 2. KIEM TRA MA GIAM GIA.

                    decimal tienGiam = 0m;
                    int? maGiamGia = null;
                    string maCodeDaDung = null;

                    string maCode = (model.MaCode ?? "")
                        .Trim()
                        .ToUpperInvariant();

                    if (maCode.Length > 0)
                    {
                        KetQuaMaGiamGia kq =
                            KhuyenMaiService.KiemTraVaTinh(
                                db,
                                maCode,
                                tienHang,
                                maTaiKhoan.Value
                            );

                        if (!kq.HopLe)
                        {
                            giaoDich.Rollback();
                            ModelState.AddModelError("MaCode", kq.LoiHienThi);
                            TV3NapLaiDanhSach(db, maTaiKhoan.Value, model);
                            return View("DatHang", model);
                        }

                        tienGiam = kq.TienGiam;
                        maGiamGia = kq.MaGiamGia;
                        maCodeDaDung = kq.MaCode;

                        int soDongCapNhat =
                            db.Database.ExecuteSqlCommand(
                                @"UPDATE dbo.MaGiamGia
                                  SET SoLuotDaDung = SoLuotDaDung + 1
                                  WHERE MaGiamGia = @p0
                                    AND HoatDong = 1
                                    AND SoLuotDaDung < SoLuotToiDa
                                    AND NgayBatDau <= @p1
                                    AND NgayKetThuc >= @p1
                                    AND DonToiThieu <= @p2
                                    AND NOT EXISTS (
                                        SELECT 1 FROM dbo.DonHang AS d
                                        WHERE d.MaTaiKhoan = @p3
                                          AND d.TrangThai <> @p4
                                          AND (d.MaGiamGia = @p0 OR d.MaCodeDaDung = @p5)
                                    )",
                                maGiamGia.Value,
                                Do_an.Services.DongHoHeThong.BayGio,
                                tienHang,
                                maTaiKhoan.Value,
                                TrangThaiDonHang.DaHuy,
                                maCodeDaDung
                            );

                        if (soDongCapNhat != 1)
                        {
                            throw new InvalidOperationException(
                                "Mã giảm giá vừa hết lượt hoặc không còn hiệu lực."
                            );
                        }
                    }

                    if (tienGiam < 0)
                        tienGiam = 0;

                    if (tienGiam > tienHang)
                        tienGiam = tienHang;

                    // 3. TINH PHI VAN CHUYEN TREN SERVER.

                    decimal phiVanChuyen =
                        TV3TinhPhiVanChuyen(model.TinhThanh);

                    decimal tongTien =
                        tienHang - tienGiam + phiVanChuyen;

                    if (phuongThuc == "ChuyenKhoan" &&
                        tongTien <= 0)
                    {
                        ModelState.AddModelError(
                            "PhuongThucThanhToan",
                            "Đơn 0 đồng không cần chuyển khoản. Vui lòng chọn COD để đặt hàng."
                        );

                        giaoDich.Rollback();

                        TV3NapLaiDanhSach(
                            db,
                            maTaiKhoan.Value,
                            model
                        );

                        return View("DatHang", model);
                    }

                    // 4. TAO DON HANG.

                    var donHang = new DonHang
                    {
                        MaTaiKhoan = maTaiKhoan.Value,
                        MaGiamGia = maGiamGia,
                        MaCodeDaDung = maCodeDaDung,
                        NgayDat = Do_an.Services.DongHoHeThong.BayGio,

                        HoTenNguoiNhan =
                            (model.HoTenNguoiNhan ?? "").Trim(),

                        SoDienThoai =
                            (model.SoDienThoai ?? "").Trim(),

                        TinhThanh =
                            (model.TinhThanh ?? "").Trim(),

                        PhuongXa =
                            (model.PhuongXa ?? "").Trim(),

                        DiaChiCuThe =
                            (model.DiaChiCuThe ?? "").Trim(),

                        ViDo = viDo,
                        KinhDo = kinhDo,

                        TienHang = tienHang,
                        TienGiam = tienGiam,
                        PhiVanChuyen = phiVanChuyen,

                        TrangThai = "ChoXacNhan",

                        GhiChu = string.IsNullOrWhiteSpace(model.GhiChu)
                            ? null
                            : model.GhiChu.Trim()
                    };

                    db.DonHangs.Add(donHang);
                    db.SaveChanges();

                    string maThanhToan =
                        phuongThuc == "ChuyenKhoan"
                            ? "SPX" + donHang.MaDonHang.ToString("D8")
                            : null;

                    // 5. TAO CHI TIET DON HANG VA TRU TON KHO.

                    foreach (var dong in danhSachDatHang)
                    {
                        var bienThe = dong.BienThe;
                        var sanPham = bienThe.SanPham;

                        decimal donGia = QuyTacSanPham.GiaSauGiam(
                            bienThe.GiaBan,
                            sanPham.PhanTramGiam
                        );

                        db.ChiTietDonHangs.Add(new ChiTietDonHang
                        {
                            MaDonHang = donHang.MaDonHang,
                            MaBienThe = bienThe.MaBienThe,

                            TenSanPham = sanPham.TenSanPham,
                            SKU = bienThe.SKU,
                            KichThuoc = bienThe.KichThuoc,
                            MauSac = bienThe.MauSac,

                            SoLuong = dong.SoLuong,

                            GiaGoc = bienThe.GiaBan,
                            PhanTramGiam = sanPham.PhanTramGiam,
                            DonGia = donGia
                        });

                        int soDongCapNhat =
                            db.Database.ExecuteSqlCommand(
                                @"UPDATE bt
                                  SET bt.SoLuongTon = bt.SoLuongTon - @p0
                                  FROM dbo.BienTheSanPham AS bt
                                  INNER JOIN dbo.SanPham AS sp
                                      ON sp.MaSanPham = bt.MaSanPham
                                  WHERE bt.MaBienThe = @p1
                                    AND bt.SoLuongTon >= @p0
                                    AND bt.DangBan = 1
                                    AND sp.DangBan = 1",
                                dong.SoLuong,
                                bienThe.MaBienThe
                            );

                        if (soDongCapNhat != 1)
                        {
                            throw new InvalidOperationException(
                                "Tồn kho của sản phẩm " +
                                sanPham.TenSanPham +
                                " vừa thay đổi. Vui lòng thử lại."
                            );
                        }
                    }

                    // 6. TAO BAN GHI THANH TOAN.

                    db.ThanhToans.Add(new ThanhToan
                    {
                        MaDonHang = donHang.MaDonHang,
                        PhuongThuc = phuongThuc,
                        SoTien = tongTien,
                        TrangThai = "ChuaThanhToan",
                        MaThamChieu = maThanhToan,
                        NgayTao = Do_an.Services.DongHoHeThong.BayGio,

                        GhiChu = phuongThuc == "ChuyenKhoan"
                            ? "Chờ xác nhận chuyển khoản SePay."
                            : null
                    });

                    // 7. CHI XOA GIO HANG KHI DAT HANG TU GIO HANG.
                    //
                    // Mua ngay tuyet doi khong xoa ChiTietGioHang.
                    // Vi vay cac san pham dang co trong gio van duoc giu.

                    if (!laMuaNgay)
                    {
                        var gioHang = db.GioHangs.FirstOrDefault(
                            x => x.MaTaiKhoan == maTaiKhoan.Value
                        );

                        if (gioHang != null)
                        {
                            var danhSachGioHangCanXoa =
                                db.ChiTietGioHangs
                                    .Where(x =>
                                        x.MaGioHang == gioHang.MaGioHang
                                    )
                                    .ToList();

                            foreach (var dong in danhSachGioHangCanXoa)
                            {
                                db.ChiTietGioHangs.Remove(dong);
                            }
                        }
                    }

                    db.SaveChanges();

                    maDonHangMoi = donHang.MaDonHang;

                    giaoDich.Commit();
                }

                // Chi xoa Session mua nhanh sau khi tao don thanh cong.
                if (laMuaNgay)
                {
                    TV3XoaMuaNgay();
                }

                Session["MaDonHangVuaTao"] = maDonHangMoi;

                TempData["ThongBao"] =
                    "Đã tạo đơn hàng #" + maDonHangMoi + ".";

                if (phuongThuc == "ChuyenKhoan")
                {
                    return RedirectToAction(
                        "ThanhToanSePay",
                        new { id = maDonHangMoi }
                    );
                }

                return RedirectToAction(
                    "ThanhCong",
                    new { id = maDonHangMoi }
                );
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);

                ModelState.AddModelError(
                    "",
                    "Không thể tạo đơn hàng. Vui lòng kiểm tra sản phẩm, tồn kho và mã giảm giá."
                );
            }

            using (var dbTaiLai = new SPORTIXEntities())
            {
                TV3NapLaiDanhSach(
                    dbTaiLai,
                    maTaiKhoan.Value,
                    model
                );
            }

            return View("DatHang", model);
        }

        // =====================================================
        // TRANG THANH TOAN SEPAY
        // =====================================================

        [HttpGet]
        public async Task<ActionResult> ThanhToanSePay(int id)
        {
            int? maTaiKhoan =
                XacThucService.LayMaTaiKhoanHienTai();

            if (!maTaiKhoan.HasValue)
                return RedirectToAction("DangNhap", "TaiKhoan");

            using (var db = new SPORTIXEntities())
            {
                var donHang = db.DonHangs
                    .AsNoTracking()
                    .FirstOrDefault(x =>
                        x.MaDonHang == id &&
                        x.MaTaiKhoan == maTaiKhoan.Value
                    );

                if (donHang == null)
                    return HttpNotFound();

                dichVu.HuyDonChuyenKhoanHetHan(id);

                donHang = db.DonHangs
                    .AsNoTracking()
                    .FirstOrDefault(x => x.MaDonHang == id);

                if (donHang == null)
                    return HttpNotFound();

                var thanhToan = db.ThanhToans
                    .FirstOrDefault(x =>
                        x.MaDonHang == id &&
                        x.PhuongThuc == "ChuyenKhoan"
                    );

                if (thanhToan == null)
                    return HttpNotFound();

                DateTime ngayTaoThanhToan = DateTime.SpecifyKind(
                    thanhToan.NgayTao,
                    DateTimeKind.Unspecified
                );

                ViewBag.PaymentExpiresAtMs =
                    DongHoHeThong.UnixMilliseconds(
                        ngayTaoThanhToan.AddMinutes(
                            DonHangService.SoPhutGiuHang
                        )
                    );

                if (donHang.TrangThai == "DaHuy")
                {
                    ViewBag.LoiSePay =
                        "Đơn hàng đã bị hủy, không thể tiếp tục thanh toán.";
                }
                else if (
                    thanhToan.TrangThai == "ChuaThanhToan" &&
                    !SePayApiService.CoMetadata(thanhToan.GhiChu))
                {
                    try
                    {
                        var sePayService = new SePayApiService();

                        SePayTaoDonHangResult ketQua =
                            await sePayService.TaoDonHangAsync(
                                thanhToan.MaThamChieu,
                                thanhToan.SoTien
                            );

                        thanhToan.GhiChu =
                            SePayApiService.MaHoaThongTinThanhToan(
                                ketQua
                            );

                        db.SaveChanges();
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine(ex);

                        ViewBag.LoiSePay =
                            "Không thể tạo mã thanh toán Sacombank. " +
                            "Vui lòng thử tải lại trang hoặc liên hệ quản trị viên.";
                    }
                }

                var metadata =
                    SePayApiService.DocThongTinThanhToan(
                        thanhToan.GhiChu
                    );

                if (donHang.TrangThai != "DaHuy" &&
                    thanhToan.TrangThai == "ChuaThanhToan")
                {
                    if (metadata != null)
                    {
                        bool metadataHopLe =
                            string.Equals(
                                metadata.OrderCode,
                                thanhToan.MaThamChieu,
                                StringComparison.OrdinalIgnoreCase
                            ) &&
                            metadata.Amount > 0 &&
                            (decimal)metadata.Amount == thanhToan.SoTien &&
                            !string.IsNullOrWhiteSpace(metadata.QrCodeUrl) &&
                            !string.IsNullOrWhiteSpace(metadata.VaNumber);

                        if (metadataHopLe)
                        {
                            ViewBag.QRUrl = metadata.QrCodeUrl;
                            ViewBag.BankName = metadata.BankName;
                            ViewBag.VaNumber = metadata.VaNumber;
                            ViewBag.AccountNumber = metadata.AccountNumber;
                            ViewBag.AccountHolderName =
                                metadata.AccountHolderName;
                            ViewBag.ExpiredAt = metadata.ExpiredAt;
                        }
                        else
                        {
                            ViewBag.LoiSePay =
                                "Thông tin thanh toán SePay không khớp với đơn hàng.";
                        }
                    }
                    else if (ViewBag.LoiSePay == null)
                    {
                        ViewBag.LoiSePay =
                            "Chưa có thông tin VA thanh toán. Vui lòng thử tải lại trang.";
                    }
                }

                ViewBag.KiemTraUrl = Url.Action(
                    "KiemTraThanhToan",
                    "DonHang",
                    new { id = id }
                );

                ViewBag.ThanhCongUrl = Url.Action(
                    "ThanhCong",
                    "DonHang",
                    new { id = id }
                );

                ViewBag.ChiTietUrl = Url.Action(
                    "ChiTiet",
                    "DonHang",
                    new { id = id }
                );

                return View("ThanhToanSePay", thanhToan);
            }
        }

        // =====================================================
        // KIEM TRA TRANG THAI THANH TOAN
        // =====================================================

        [HttpGet]
        public ActionResult KiemTraThanhToan(int id)
        {
            int? maTaiKhoan =
                XacThucService.LayMaTaiKhoanHienTai();

            if (!maTaiKhoan.HasValue)
            {
                return Json(new
                {
                    hopLe = false,
                    daThanhToan = false
                }, JsonRequestBehavior.AllowGet);
            }

            using (var db = new SPORTIXEntities())
            {
                var donHang = db.DonHangs
                    .AsNoTracking()
                    .FirstOrDefault(x =>
                        x.MaDonHang == id &&
                        x.MaTaiKhoan == maTaiKhoan.Value
                    );

                if (donHang == null)
                    return HttpNotFound();

                dichVu.HuyDonChuyenKhoanHetHan(id);

                donHang = db.DonHangs
                    .AsNoTracking()
                    .FirstOrDefault(x => x.MaDonHang == id);

                if (donHang == null)
                    return HttpNotFound();

                var thanhToan = db.ThanhToans
                    .AsNoTracking()
                    .Where(x =>
                        x.MaDonHang == id &&
                        x.PhuongThuc ==
                            TrangThaiThanhToan.PhuongThucChuyenKhoan
                    )
                    .OrderByDescending(x => x.MaThanhToan)
                    .FirstOrDefault();

                if (thanhToan == null)
                    return HttpNotFound();

                return Json(new
                {
                    hopLe = true,

                    daThanhToan =
                        thanhToan.TrangThai ==
                        TrangThaiThanhToan.DaThanhToan,

                    choHoanTien =
                        thanhToan.TrangThai ==
                        TrangThaiThanhToan.ChoHoanTien,

                    daHoanTien =
                        thanhToan.TrangThai ==
                        TrangThaiThanhToan.DaHoanTien,

                    donDaHuy =
                        donHang.TrangThai ==
                        TrangThaiDonHang.DaHuy,

                    trangThai = thanhToan.TrangThai

                }, JsonRequestBehavior.AllowGet);
            }
        }

        // =====================================================
        // TRANG DAT HANG THANH CONG
        // =====================================================

        [HttpGet]
        public ActionResult ThanhCong(int id)
        {
            int? maTaiKhoan =
                XacThucService.LayMaTaiKhoanHienTai();

            if (!maTaiKhoan.HasValue)
                return RedirectToAction("DangNhap", "TaiKhoan");

            using (var db = new SPORTIXEntities())
            {
                var donHang = db.DonHangs
                    .AsNoTracking()
                    .FirstOrDefault(x =>
                        x.MaDonHang == id &&
                        x.MaTaiKhoan == maTaiKhoan.Value
                    );

                if (donHang == null)
                    return HttpNotFound();

                ViewBag.ThanhToan = db.ThanhToans
                    .AsNoTracking()
                    .Where(x => x.MaDonHang == id)
                    .OrderByDescending(x => x.MaThanhToan)
                    .FirstOrDefault();

                ViewBag.ChiTietDonHang = db.ChiTietDonHangs
                    .AsNoTracking()
                    .Where(x => x.MaDonHang == id)
                    .OrderBy(x => x.MaChiTietDonHang)
                    .ToList();

                return View("ThanhCong", donHang);
            }
        }

        // =====================================================
        // TINH TIEN HANG
        //
        // Mua ngay: chi tinh bien the dang chon.
        // Gio hang: tinh toan bo gio hang.
        // =====================================================

        private decimal TV3TinhTienHang(
            SPORTIXEntities db,
            int maTaiKhoan)
        {
            var danhSach = TV3LayDanhSachDongHang(
                db,
                maTaiKhoan
            );

            decimal tong = 0m;

            foreach (var dong in danhSach)
            {
                if (dong.BienThe == null ||
                    dong.BienThe.SanPham == null ||
                    dong.SoLuong <= 0)
                {
                    continue;
                }

                decimal donGia = QuyTacSanPham.GiaSauGiam(
                    dong.BienThe.GiaBan,
                    dong.BienThe.SanPham.PhanTramGiam
                );

                tong += donGia * dong.SoLuong;
            }

            return tong;
        }

        // =====================================================
        // NAP DU LIEU DONG HANG VAO VIEWMODEL
        //
        // Mua ngay: hien thi duy nhat san pham da chon.
        // Gio hang: hien thi cac san pham trong gio.
        // =====================================================

        private DatHangViewModel TV3NapLaiDanhSach(
            SPORTIXEntities db,
            int maTaiKhoan,
            DatHangViewModel model)
        {
            if (model == null)
                model = new DatHangViewModel();

            ViewBag.DanhSachDiaChiDaLuu = db.DiaChis
                .AsNoTracking()
                .Where(x => x.MaTaiKhoan == maTaiKhoan)
                .OrderByDescending(x => x.MacDinh)
                .ThenByDescending(x => x.MaDiaChi)
                .ToList();

            model.DongHang = new List<DatHangDongViewModel>();
            model.TongSoLuong = 0;
            model.TienHang = 0m;
            model.TienGiam = 0m;

            model.PhiVanChuyen =
                TV3TinhPhiVanChuyen(model.TinhThanh);

            model.TongTien = 0m;

            var danhSach = TV3LayDanhSachDongHang(
                db,
                maTaiKhoan
            );

            foreach (var dong in danhSach)
            {
                var bienThe = dong.BienThe;

                if (bienThe == null ||
                    bienThe.SanPham == null)
                {
                    continue;
                }

                var sanPham = bienThe.SanPham;

                var hinhAnh = sanPham.HinhAnhSanPhams
                    .OrderByDescending(x => x.AnhDaiDien)
                    .ThenBy(x => x.ThuTu)
                    .FirstOrDefault();

                decimal donGia = QuyTacSanPham.GiaSauGiam(
                    bienThe.GiaBan,
                    sanPham.PhanTramGiam
                );

                var item = new DatHangDongViewModel
                {
                    MaBienThe = bienThe.MaBienThe,
                    TenSanPham = sanPham.TenSanPham,
                    SKU = bienThe.SKU,
                    MauSac = bienThe.MauSac,
                    KichThuoc = bienThe.KichThuoc,

                    DuongDanAnh = hinhAnh == null
                        ? null
                        : hinhAnh.DuongDanAnh,

                    SoLuong = dong.SoLuong,
                    SoLuongTon = bienThe.SoLuongTon,

                    GiaGoc = bienThe.GiaBan,
                    DonGia = donGia,
                    PhanTramGiam = sanPham.PhanTramGiam
                };

                model.DongHang.Add(item);
                model.TongSoLuong += dong.SoLuong;
                model.TienHang += item.ThanhTien;
            }

            // Tinh lai voucher tu database.
            if (!string.IsNullOrWhiteSpace(model.MaCode) &&
                model.TienHang > 0)
            {
                KetQuaMaGiamGia kq =
                    KhuyenMaiService.KiemTraVaTinh(
                        db,
                        model.MaCode,
                        model.TienHang,
                        maTaiKhoan
                    );

                if (kq.HopLe)
                    model.TienGiam = kq.TienGiam;
            }

            model.TongTien =
                model.TienHang -
                model.TienGiam +
                model.PhiVanChuyen;

            return model;
        }
    }
}
