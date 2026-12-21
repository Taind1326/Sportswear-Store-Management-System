
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.Common;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Linq;
using System.Globalization;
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

        // TP. Ho Chi Minh mien phi van chuyen; cac tinh/thanh khac 30.000 dong.
        private const decimal TV3PhiVanChuyenNgoaiSaiGon = 30000m;

        // =====================================================
        // TV3: CHUAN HOA TINH THANH
        // =====================================================

        private static string TV3ChuanHoaTinhThanh(string tinhThanh)
        {
            if (string.IsNullOrWhiteSpace(tinhThanh))
                return string.Empty;

            string chuoi = tinhThanh.Trim().Normalize(NormalizationForm.FormD);
            var ketQua = new StringBuilder();

            foreach (char kyTu in chuoi)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(kyTu) != UnicodeCategory.NonSpacingMark)
                    ketQua.Append(kyTu);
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
        // TV3: TINH PHI VAN CHUYEN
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
        // TV3: TAO GIAO DICH SERIALIZABLE
        // =====================================================

        private DbTransaction TV3TaoGiaoDichSerializable(SPORTIXEntities db)
        {
            var ketNoi = ((IObjectContextAdapter)db)
                .ObjectContext.Connection;

            if (ketNoi.State != ConnectionState.Open)
                ketNoi.Open();

            return ketNoi.BeginTransaction(IsolationLevel.Serializable);
        }

        // =====================================================
        // TV3: KIEM TRA VA DOC TOA DO
        // ViDo va KinhDo trong DatHangViewModel la chuoi.
        // Cho phep bo trong ca hai neu khach khong chon ghim.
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

            // Xu ly null an toan khi khach chua chon ghim ban do.
            string rawViDo = (model.ViDo ?? string.Empty).Trim();
            string rawKinhDo = (model.KinhDo ?? string.Empty).Trim();

            bool coViDo = !string.IsNullOrWhiteSpace(rawViDo);
            bool coKinhDo = !string.IsNullOrWhiteSpace(rawKinhDo);

            // Khong chon ban do: cho phep dat hang.
            if (!coViDo && !coKinhDo)
                return true;

            // Khong chap nhan chi co mot toa do.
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
        // TV4: DANH SÁCH VÀ LỊCH SỬ ĐƠN HÀNG
        // =====================================================

        [HttpGet]
        public ActionResult Index(string trangThai, int trang = 1)
        {
            return LichSu(trangThai, trang);
        }

        [HttpGet]
        public ActionResult LichSu(string trangThai, int trang = 1)
        {
            int? maTaiKhoan = XacThucService.LayMaTaiKhoanHienTai();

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

                // Nap thanh toan cung danh sach truoc khi DbContext dong.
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
        // TV4: CHI TIẾT ĐƠN HÀNG
        // =====================================================

        [HttpGet]
        public ActionResult ChiTiet(int id)
        {
            int? maTaiKhoan = XacThucService.LayMaTaiKhoanHienTai();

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
                        model.Dong);
                }

                return View(model);
            }
        }

        // =====================================================
        // TV4: KHACH HANG HUY DON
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
            int? maTaiKhoan = XacThucService.LayMaTaiKhoanHienTai();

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
        // TV3: KIEM TRA MA GIAM GIA
        // Tien hang luon duoc tinh lai tu database.
        // =====================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult KiemTraMa(string maCode, decimal tienHang)
        {
            int? maTaiKhoan = XacThucService.LayMaTaiKhoanHienTai();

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

                KetQuaMaGiamGia kq = KhuyenMaiService.KiemTraVaTinh(
                    db,
                    maCode,
                    tienHangThucTe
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
        // TV3: TRANG DAT HANG GET
        // =====================================================

        [HttpGet]
        public ActionResult DatHang()
        {
            int? maTaiKhoan = XacThucService.LayMaTaiKhoanHienTai();

            if (!maTaiKhoan.HasValue)
                return RedirectToAction("DangNhap", "TaiKhoan");

            using (var db = new SPORTIXEntities())
            {
                var model = TV3NapLaiDanhSach(
                    db,
                    maTaiKhoan.Value,
                    new DatHangViewModel()
                );

                if (model.DongHang.Count == 0)
                {
                    int maDonVuaTao;

                    if (int.TryParse(
                        Convert.ToString(Session["MaDonHangVuaTao"]),
                        out maDonVuaTao))
                    {
                        var donVuaTao = db.DonHangs
                            .AsNoTracking()
                            .FirstOrDefault(x =>
                                x.MaDonHang == maDonVuaTao &&
                                x.MaTaiKhoan == maTaiKhoan.Value);

                        if (donVuaTao != null)
                        {
                            return RedirectToAction(
                                "ChiTiet",
                                new { id = donVuaTao.MaDonHang });
                        }

                        Session.Remove("MaDonHangVuaTao");
                    }

                    TempData["ThongBaoLoi"] = "Giỏ hàng đang trống.";

                    return RedirectToAction("Index", "GioHang");
                }

                model.PhuongThucThanhToan = "COD";

                // Chi nap dia chi cua tai khoan dang dang nhap.
                var danhSachDiaChi = ViewBag.DanhSachDiaChiDaLuu
                    as List<DiaChi>
                    ?? new List<DiaChi>();

                // Chi tu dong chon dia chi duoc danh dau mac dinh.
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
        // TV3: XU LY DAT HANG COD / CHUYEN KHOAN
        // =====================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DatHang(DatHangViewModel model)
        {
            int? maTaiKhoan = XacThucService.LayMaTaiKhoanHienTai();

            if (!maTaiKhoan.HasValue)
                return RedirectToAction("DangNhap", "TaiKhoan");

            if (model == null)
                model = new DatHangViewModel();

            string phuongThuc = (model.PhuongThucThanhToan ?? "")
                .Trim();

            if (phuongThuc != "COD" && phuongThuc != "ChuyenKhoan")
            {
                ModelState.AddModelError(
                    "PhuongThucThanhToan",
                    "Phương thức thanh toán không hợp lệ."
                );
            }

            // Kiem tra toa do truoc khi tao don.
            // Ca hai toa do trong thi van cho phep dat hang.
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
                    var gioHang = db.GioHangs.FirstOrDefault(
                        x => x.MaTaiKhoan == maTaiKhoan.Value
                    );

                    if (gioHang == null)
                        throw new InvalidOperationException(
                            "Không tìm thấy giỏ hàng."
                        );

                    var danhSachGioHang = db.ChiTietGioHangs
                        .Include("BienTheSanPham.SanPham")
                        .Where(x => x.MaGioHang == gioHang.MaGioHang)
                        .ToList();

                    if (danhSachGioHang.Count == 0)
                        throw new InvalidOperationException(
                            "Giỏ hàng đang trống."
                        );

                    decimal tienHang = 0m;

                    // 1. KIEM TRA SAN PHAM, TRANG THAI VA SO LUONG.

                    foreach (var dong in danhSachGioHang)
                    {
                        var bienThe = dong.BienTheSanPham;

                        if (bienThe == null || bienThe.SanPham == null)
                            throw new InvalidOperationException(
                                "Có sản phẩm trong giỏ không còn tồn tại."
                            );

                        var sanPham = bienThe.SanPham;

                        if (!bienThe.DangBan || !sanPham.DangBan)
                            throw new InvalidOperationException(
                                "Sản phẩm " + sanPham.TenSanPham +
                                " hiện không còn được kinh doanh."
                            );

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

                    // 2. KIEM TRA MA GIAM GIA BANG SERVICE.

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
                                tienHang
                            );

                        if (!kq.HopLe)
                            throw new InvalidOperationException(
                                kq.LoiHienThi
                            );

                        tienGiam = kq.TienGiam;
                        maGiamGia = kq.MaGiamGia;
                        maCodeDaDung = kq.MaCode;

                        // UPDATE co dieu kien de tranh vuot luot dung.
                        int soDongCapNhat = db.Database.ExecuteSqlCommand(
                            @"UPDATE dbo.MaGiamGia
                              SET SoLuotDaDung = SoLuotDaDung + 1
                              WHERE MaGiamGia = @p0
                                AND HoatDong = 1
                                AND SoLuotDaDung < SoLuotToiDa
                                AND NgayBatDau <= @p1
                                AND NgayKetThuc >= @p1
                                AND DonToiThieu <= @p2",
                            maGiamGia.Value,
                            Do_an.Services.DongHoHeThong.BayGio,
                            tienHang
                        );

                        if (soDongCapNhat != 1)
                            throw new InvalidOperationException(
                                "Mã giảm giá vừa hết lượt hoặc không còn hiệu lực."
                            );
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

                    // Don 0 dong khong can chuyen khoan.
                    if (phuongThuc == "ChuyenKhoan" && tongTien <= 0)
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

                        HoTenNguoiNhan = model.HoTenNguoiNhan.Trim(),
                        SoDienThoai = model.SoDienThoai.Trim(),
                        TinhThanh = model.TinhThanh.Trim(),
                        PhuongXa = model.PhuongXa.Trim(),
                        DiaChiCuThe = model.DiaChiCuThe.Trim(),

                        // Luu toa do neu khach da chon ghim.
                        // Neu khong chon thi ca hai gia tri la null.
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

                    // Ma tham chieu duy nhat theo ma don hang.
                    // SePay va bo doi soat deu su dung cung ma nay.
                    string maThanhToan = phuongThuc == "ChuyenKhoan"
                        ? "SPX" + donHang.MaDonHang.ToString("D8")
                        : null;

                    // 5. TAO CHI TIET DON HANG VA TRU TON KHO.

                    foreach (var dong in danhSachGioHang)
                    {
                        var bienThe = dong.BienTheSanPham;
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

                        // UPDATE co dieu kien de tranh ban vuot ton kho.
                        int soDongCapNhat = db.Database.ExecuteSqlCommand(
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
                            throw new InvalidOperationException(
                                "Tồn kho của sản phẩm " +
                                sanPham.TenSanPham +
                                " vừa thay đổi. Vui lòng thử lại."
                            );
                    }

                    // 6. TAO BAN GHI THANH TOAN.

                    db.ThanhToans.Add(new ThanhToan
                    {
                        MaDonHang = donHang.MaDonHang,
                        PhuongThuc = phuongThuc,
                        SoTien = tongTien,
                        TrangThai = "ChuaThanhToan",

                        // Dung ma SPX theo ma don hang.
                        // Khong tao GUID khac voi ma SePay.
                        MaThamChieu = maThanhToan,

                        NgayTao = Do_an.Services.DongHoHeThong.BayGio,

                        GhiChu = phuongThuc == "ChuyenKhoan"
                            ? "Chờ xác nhận chuyển khoản SePay."
                            : null
                    });

                    // 7. XOA GIO HANG.

                    foreach (var dong in danhSachGioHang)
                    {
                        db.ChiTietGioHangs.Remove(dong);
                    }

                    db.SaveChanges();

                    maDonHangMoi = donHang.MaDonHang;

                    giaoDich.Commit();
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
                    "Không thể tạo đơn hàng. Vui lòng kiểm tra giỏ hàng, tồn kho và mã giảm giá."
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
        // TV3: TRANG THANH TOAN SEPAY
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

                // Thoi diem het han dem nguoc.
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

                // Khong tao VA cho don da huy.
                if (donHang.TrangThai == "DaHuy")
                {
                    ViewBag.LoiSePay =
                        "Đơn hàng đã bị hủy, không thể tiếp tục thanh toán.";
                }
                // Chi tao VA khi chua co metadata SePay.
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

                // Doc metadata da luu.
                var metadata =
                    SePayApiService.DocThongTinThanhToan(
                        thanhToan.GhiChu
                    );

                // Chi hien thi QR khi khoan thanh toan con cho.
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
        // TV3: KIEM TRA TRANG THAI THANH TOAN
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
        // TV3: TRANG DAT HANG THANH CONG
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
                // Chi xem don hang cua tai khoan dang dang nhap.
                var donHang = db.DonHangs
                    .AsNoTracking()
                    .FirstOrDefault(x =>
                        x.MaDonHang == id &&
                        x.MaTaiKhoan == maTaiKhoan.Value
                    );

                if (donHang == null)
                    return HttpNotFound();

                // Lay thanh toan gan voi don hang.
                ViewBag.ThanhToan = db.ThanhToans
                    .AsNoTracking()
                    .Where(x => x.MaDonHang == id)
                    .OrderByDescending(x => x.MaThanhToan)
                    .FirstOrDefault();

                // Lay toan bo san pham da luu trong don hang.
                ViewBag.ChiTietDonHang = db.ChiTietDonHangs
                    .AsNoTracking()
                    .Where(x => x.MaDonHang == id)
                    .OrderBy(x => x.MaChiTietDonHang)
                    .ToList();

                return View("ThanhCong", donHang);
            }
        }


        // =====================================================
        // TV3: TINH TIEN HANG TU GIO HANG
        // =====================================================

        private decimal TV3TinhTienHang(
            SPORTIXEntities db,
            int maTaiKhoan)
        {
            var gioHang = db.GioHangs.FirstOrDefault(
                x => x.MaTaiKhoan == maTaiKhoan
            );

            if (gioHang == null)
                return 0m;

            var danhSach = db.ChiTietGioHangs
                .Include("BienTheSanPham.SanPham")
                .Where(x => x.MaGioHang == gioHang.MaGioHang)
                .ToList();

            decimal tong = 0m;

            foreach (var dong in danhSach)
            {
                if (dong.BienTheSanPham == null ||
                    dong.BienTheSanPham.SanPham == null)
                    continue;

                decimal donGia = QuyTacSanPham.GiaSauGiam(
                    dong.BienTheSanPham.GiaBan,
                    dong.BienTheSanPham.SanPham.PhanTramGiam
                );

                tong += donGia * dong.SoLuong;
            }

            return tong;
        }

        // =====================================================
        // TV3: NAP DU LIEU GIO HANG VAO VIEWMODEL
        // =====================================================

        private DatHangViewModel TV3NapLaiDanhSach(
            SPORTIXEntities db,
            int maTaiKhoan,
            DatHangViewModel model)
        {
            if (model == null)
                model = new DatHangViewModel();

            // Nap dia chi da luu cua dung tai khoan.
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

            var gioHang = db.GioHangs.FirstOrDefault(
                x => x.MaTaiKhoan == maTaiKhoan
            );

            if (gioHang == null)
                return model;

            var danhSach = db.ChiTietGioHangs
                .Include("BienTheSanPham.SanPham.HinhAnhSanPhams")
                .Where(x => x.MaGioHang == gioHang.MaGioHang)
                .ToList();

            foreach (var dong in danhSach)
            {
                var bienThe = dong.BienTheSanPham;

                if (bienThe == null || bienThe.SanPham == null)
                    continue;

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
                        model.TienHang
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
