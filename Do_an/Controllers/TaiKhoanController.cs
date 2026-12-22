using System;
using System.Data.Entity.Infrastructure;
using System.Linq;
using System.Web.Mvc;
using Do_an.Models;
using Do_an.Services;
using Do_an.ViewModels;
using System.Threading.Tasks;
using System.Text.RegularExpressions;

namespace Do_an.Controllers
{
    public class TaiKhoanController : Controller
    {
        private const int ToiDaDiaChi = 10;

        private readonly SPORTIXEntities db = new SPORTIXEntities();

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }

        public ActionResult Index()
        {
            return RedirectToAction("HoSo");
        }

        // ===================== ĐĂNG KÝ =====================

        [HttpGet]
        public ActionResult DangKy(string returnUrl)
        {
            TaiKhoan daDangNhap = XacThucService.LayTaiKhoanHienTai(db);
            if (daDangNhap != null)
                return ChuyenSauDangNhap(returnUrl, daDangNhap.VaiTro);

            return View(new DangKyViewModel { ReturnUrl = LamSachReturnUrl(returnUrl) });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DangKy(DangKyViewModel model)
        {
            model.ReturnUrl = LamSachReturnUrl(model.ReturnUrl);

            string email = (model.Email ?? "").Trim();
            string hoTen = ((model.Ho ?? "").Trim() + " " + (model.Ten ?? "").Trim()).Trim();

            if (!model.DongYDieuKhoan)
                ModelState.AddModelError("DongYDieuKhoan", "Bạn cần đồng ý với điều khoản để tiếp tục.");

            if (ModelState.IsValid && db.TaiKhoans.Any(x => x.Email == email))
                ModelState.AddModelError("Email", "Email đã được sử dụng.");
            
            if (ModelState.IsValidField("SoDienThoai")
                && !string.IsNullOrWhiteSpace(model.SoDienThoai)
                && TrungSoDienThoai(model.SoDienThoai))
            {
                ModelState.AddModelError("SoDienThoai", "Số điện thoại đã được sử dụng.");
            }
            if (!ModelState.IsValid) return View(model);

            var tk = new TaiKhoan
            {
                TenDangNhap = TaoTenDangNhap(email),
                MatKhauHash = MatKhauHelper.BamMatKhau(model.MatKhau),
                HoTen = hoTen,
                Email = email,
                SoDienThoai = model.SoDienThoai.Trim(),
                VaiTro = XacThucService.VaiTroUser, // luôn là User, không nhận từ form
                HoatDong = true,
                NgayTao = Do_an.Services.DongHoHeThong.BayGio
            };

            db.TaiKhoans.Add(tk);

            try
            {
                db.SaveChanges();
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError("Email",
                    "Không thể tạo tài khoản. Email có thể đã được sử dụng, vui lòng thử lại.");
                return View(model);
            }



            TempData["ThanhCong"] = "Đăng ký thành công. Chào mừng " + tk.HoTen + " đến với SPORTIX!";

            return RedirectToAction("DangNhap", new { returnUrl = model.ReturnUrl });
        }
        // 0987654321 và +84987654321 là cùng một số
        private bool TrungSoDienThoai(string soDienThoai, int boQuaMaTaiKhoan = 0)
        {
            string so = soDienThoai.Trim();
            if (so.StartsWith("+84")) so = "0" + so.Substring(3);
            string soQuocTe = "+84" + so.Substring(1);

            return db.TaiKhoans.Any(x =>
                (x.SoDienThoai == so || x.SoDienThoai == soQuocTe)
                && x.MaTaiKhoan != boQuaMaTaiKhoan);
        }

        // Sinh tên đăng nhập duy nhất từ phần trước @ của email.
        private string TaoTenDangNhap(string email)
        {
            string goc = Regex.Replace(email.Split('@')[0], "[^A-Za-z0-9._]", "");
            if (goc.Length == 0) goc = "user";
            if (goc.Length > 40) goc = goc.Substring(0, 40);

            string ung = goc;
            int so = 1;

            while (db.TaiKhoans.Any(x => x.TenDangNhap == ung))
            {
                ung = goc + so;
                so++;
            }

            return ung;
        }

        // ===================== ĐĂNG NHẬP / ĐĂNG XUẤT =====================

        [HttpGet]
        public ActionResult DangNhap(string returnUrl)
        {
            TaiKhoan daDangNhap = XacThucService.LayTaiKhoanHienTai(db);
            if (daDangNhap != null)
                return ChuyenSauDangNhap(returnUrl, daDangNhap.VaiTro);

            return View(new DangNhapViewModel { ReturnUrl = LamSachReturnUrl(returnUrl) });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DangNhap(DangNhapViewModel model)
        {
            model.ReturnUrl = LamSachReturnUrl(model.ReturnUrl);

            if (!ModelState.IsValid) return View(model);

            string dinhDanh = model.TenDangNhap.Trim();

            string khoa = "dangnhap:" + Request.UserHostAddress + ":" + dinhDanh.ToLowerInvariant();
            if (!GioiHanTanSuat.ChoPhep(khoa, 10, TimeSpan.FromMinutes(5)))
            {
                ModelState.AddModelError("",
                    "Bạn thử đăng nhập quá nhiều lần. Vui lòng thử lại sau vài phút.");
                return View(model);
            }

            TaiKhoan tk = db.TaiKhoans.FirstOrDefault(
                x => x.TenDangNhap == dinhDanh || x.Email == dinhDanh);

            if (tk == null || !MatKhauHelper.KiemTra(model.MatKhau, tk.MatKhauHash))
            {
                ModelState.AddModelError("", "Email hoặc mật khẩu không đúng.");
                return View(model);
            }

            if (!tk.HoatDong)
            {
                ModelState.AddModelError("",
                    "Tài khoản của bạn đã bị khóa. Vui lòng liên hệ cửa hàng.");
                return View(model);
            }

            XacThucService.DangNhap(tk);

            if (model.GhiNho) XacThucService.GhiNhoDangNhap(tk.MaTaiKhoan);
            else XacThucService.XoaCookieGhiNho();

            return ChuyenSauDangNhap(model.ReturnUrl, tk.VaiTro);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DangXuat()
        {
            XacThucService.DangXuat();
            return RedirectToAction("Index", "Home", new { area = "" });
        }

        // ===================== ĐĂNG NHẬP GOOGLE =====================

        private const string KhoaGgState = "GG.State";
        private const string KhoaGgNonce = "GG.Nonce";
        private const string KhoaGgReturn = "GG.ReturnUrl";
        private const string KhoaGgGhiNho = "GG.GhiNho";

        // Redirect URI phải khớp CHÍNH XÁC với giá trị khai báo trong Google Cloud Console.
        private string LayRedirectUriGoogle()
        {
            string cauHinh = GoogleAuthService.RedirectUriCauHinh;
            if (cauHinh.Length > 0) return cauHinh;

            return Url.Action("GoogleCallback", "TaiKhoan",
                new { area = "" }, Request.Url.Scheme);
        }

        // Bước 1: chuyển khách sang trang đăng nhập của Google.
        [HttpGet]
        public ActionResult DangNhapGoogle(string returnUrl, bool ghiNho = false)
        {
            if (XacThucService.LayTaiKhoanHienTai(db) != null)
                return ChuyenSauDangNhap(returnUrl, XacThucService.LayTaiKhoanHienTai(db).VaiTro);

            if (!GoogleAuthService.DaCauHinh)
            {
                TempData["Loi"] = "Đăng nhập Google chưa được cấu hình. Vui lòng dùng email.";
                return RedirectToAction("DangNhap", new { returnUrl = LamSachReturnUrl(returnUrl) });
            }

            if (!GioiHanTanSuat.ChoPhep(
                "gg-ip:" + Request.UserHostAddress, 20, TimeSpan.FromMinutes(5)))
            {
                TempData["Loi"] = "Bạn thử quá nhiều lần. Vui lòng thử lại sau vài phút.";
                return RedirectToAction("DangNhap");
            }

            string state = GoogleAuthService.TaoChuoiNgauNhien();
            string nonce = GoogleAuthService.TaoChuoiNgauNhien();

            Session[KhoaGgState] = state;
            Session[KhoaGgNonce] = nonce;
            Session[KhoaGgReturn] = LamSachReturnUrl(returnUrl);
            Session[KhoaGgGhiNho] = ghiNho;

            return Redirect(GoogleAuthService.TaoUrlDangNhap(
                LayRedirectUriGoogle(), state, nonce));
        }

        // Bước 2: Google chuyển khách về đây kèm "code".
        [HttpGet]
        public async Task<ActionResult> GoogleCallback(string code, string state, string error)
        {
            string stateDung = Session[KhoaGgState] as string;
            string nonce = Session[KhoaGgNonce] as string;
            string returnUrl = Session[KhoaGgReturn] as string;
            bool ghiNho = Session[KhoaGgGhiNho] is bool && (bool)Session[KhoaGgGhiNho];

            // state chỉ dùng được một lần.
            Session.Remove(KhoaGgState);
            Session.Remove(KhoaGgNonce);
            Session.Remove(KhoaGgReturn);
            Session.Remove(KhoaGgGhiNho);

            if (!string.IsNullOrEmpty(error))
            {
                // Khách bấm "Hủy" ở màn hình Google -> error=access_denied.
                TempData["Loi"] = "Bạn đã hủy đăng nhập bằng Google.";
                return RedirectToAction("DangNhap", new { returnUrl });
            }

            if (string.IsNullOrEmpty(code) || string.IsNullOrEmpty(stateDung)
                || string.IsNullOrEmpty(state) || state != stateDung)
            {
                TempData["Loi"] = "Phiên đăng nhập Google không hợp lệ hoặc đã hết hạn. Vui lòng thử lại.";
                return RedirectToAction("DangNhap", new { returnUrl });
            }

            GoogleUser gg;
            try
            {
                gg = await GoogleAuthService.LayNguoiDungAsync(
                    code, LayRedirectUriGoogle(), nonce);
            }
            catch (GoogleAuthException ex)
            {
                TempData["Loi"] = ex.Message;
                return RedirectToAction("DangNhap", new { returnUrl });
            }

            string email = gg.Email;
            TaiKhoan tk = db.TaiKhoans.FirstOrDefault(x => x.Email == email);

            if (tk == null)
            {
                string hoTen = string.IsNullOrWhiteSpace(gg.HoTen)
                    ? email.Split('@')[0]
                    : gg.HoTen;
                if (hoTen.Length > 100) hoTen = hoTen.Substring(0, 100);

                tk = new TaiKhoan
                {
                    TenDangNhap = TaoTenDangNhap(email),
                    // Tài khoản Google không có mật khẩu: lưu mật khẩu ngẫu nhiên không ai biết.
                    // Muốn dùng mật khẩu, khách dùng chức năng "Quên mật khẩu".
                    MatKhauHash = MatKhauHelper.BamMatKhau(GoogleAuthService.TaoChuoiNgauNhien()),
                    HoTen = hoTen,
                    Email = email,
                    SoDienThoai = null,
                    VaiTro = XacThucService.VaiTroUser,
                    HoatDong = true,
                    NgayTao = Do_an.Services.DongHoHeThong.BayGio
                };

                db.TaiKhoans.Add(tk);

                try
                {
                    db.SaveChanges();
                }
                catch (DbUpdateException)
                {
                    TempData["Loi"] = "Không thể tạo tài khoản từ Google. Vui lòng thử lại.";
                    return RedirectToAction("DangNhap", new { returnUrl });
                }
            }
            else if (!tk.HoatDong)
            {
                TempData["Loi"] = "Tài khoản của bạn đã bị khóa. Vui lòng liên hệ cửa hàng.";
                return RedirectToAction("DangNhap", new { returnUrl });
            }

            XacThucService.DangNhap(tk);

            if (ghiNho) XacThucService.GhiNhoDangNhap(tk.MaTaiKhoan);
            else XacThucService.XoaCookieGhiNho();

            return ChuyenSauDangNhap(returnUrl, tk.VaiTro);
        }

        // ===================== QUÊN MẬT KHẨU (OTP QUA SMS) =====================

        private const string KhoaQmkMaTk = "QMK.MaTaiKhoan";
        private const string KhoaQmkDaXacMinh = "QMK.DaXacMinh";
        private const string KhoaQmkHan = "QMK.HanXacMinh";

        // Bước 1: nhập email / tên đăng nhập.
        [HttpGet]
        public ActionResult QuenMatKhau()
        {
            if (XacThucService.LayTaiKhoanHienTai(db) != null)
                return RedirectToAction("DoiMatKhau");

            return View(new QuenMatKhauViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult QuenMatKhau(QuenMatKhauViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            if (!GioiHanTanSuat.ChoPhep(
                "quenmk-ip:" + Request.UserHostAddress, 10, TimeSpan.FromMinutes(15)))
            {
                ModelState.AddModelError("",
                    "Bạn thử quá nhiều lần. Vui lòng thử lại sau vài phút.");
                return View(model);
            }

            string dinhDanh = model.TenDangNhap.Trim();

            TaiKhoan tk = db.TaiKhoans.AsNoTracking().FirstOrDefault(
                x => x.TenDangNhap == dinhDanh || x.Email == dinhDanh);

            // Chế độ thử (Sms:Mode = Dev) không gửi SMS thật nên tài khoản chưa có số điện thoại
            // (ví dụ tài khoản đăng nhập bằng Google/Facebook) vẫn nhận được mã hiện trên màn hình.
            bool coTheGui = tk != null && tk.HoatDong
                && (SmsService.CheDoThu || !string.IsNullOrWhiteSpace(tk.SoDienThoai));

            if (coTheGui)
            {
                string loiGui;
                if (!GuiOtp(tk, out loiGui))
                {
                    ModelState.AddModelError("", loiGui);
                    return View(model);
                }
            }

            // Luôn sang bước nhập OTP dù tài khoản có tồn tại hay không,
            // để người lạ không dò được email nào đã đăng ký.
            Session[KhoaQmkMaTk] = coTheGui ? tk.MaTaiKhoan : 0;
            Session.Remove(KhoaQmkDaXacMinh);
            Session.Remove(KhoaQmkHan);

            return RedirectToAction("XacNhanOtp");
        }

        // Bước 2: nhập mã OTP.
        [HttpGet]
        public ActionResult XacNhanOtp()
        {
            if (!(Session[KhoaQmkMaTk] is int)) return RedirectToAction("QuenMatKhau");

            return View(new XacNhanOtpViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XacNhanOtp(XacNhanOtpViewModel model)
        {
            if (!(Session[KhoaQmkMaTk] is int)) return RedirectToAction("QuenMatKhau");
            int ma = (int)Session[KhoaQmkMaTk];

            if (!ModelState.IsValid) return View(model);

            if (!GioiHanTanSuat.ChoPhep(
                "otp-ip:" + Request.UserHostAddress, 30, TimeSpan.FromMinutes(15)))
            {
                ModelState.AddModelError("",
                    "Bạn thử quá nhiều lần. Vui lòng thử lại sau vài phút.");
                return View(model);
            }

            KetQuaOtp kq = ma == 0
                ? KetQuaOtp.Sai
                : QuenMatKhauService.KiemTra(ma, model.Otp.Trim());

            if (kq == KetQuaOtp.QuaSoLan)
            {
                ModelState.AddModelError("",
                    "Bạn đã nhập sai quá nhiều lần. Vui lòng bấm gửi lại mã để nhận mã mới.");
                return View(model);
            }

            if (kq != KetQuaOtp.Dung)
            {
                ModelState.AddModelError("Otp", "Mã OTP không đúng hoặc đã hết hạn.");
                return View(model);
            }

            Session[KhoaQmkDaXacMinh] = ma;
            Session[KhoaQmkHan] = Do_an.Services.DongHoHeThong.BayGio.AddMinutes(10);
            Session.Remove(KhoaQmkMaTk);

            return RedirectToAction("DatLaiMatKhau");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult GuiLaiOtp()
        {
            if (!(Session[KhoaQmkMaTk] is int)) return RedirectToAction("QuenMatKhau");
            int ma = (int)Session[KhoaQmkMaTk];

            TaiKhoan tk = db.TaiKhoans.AsNoTracking()
                .FirstOrDefault(x => x.MaTaiKhoan == ma && x.HoatDong);

            if (tk == null
    || (!SmsService.CheDoThu && string.IsNullOrWhiteSpace(tk.SoDienThoai)))
                return RedirectToAction("QuenMatKhau");

            string loi;
            if (GuiOtp(tk, out loi))
                TempData["ThanhCong"] = "Đã gửi lại mã OTP. Mã cũ không còn hiệu lực.";
            else
                TempData["Loi"] = loi;

            return RedirectToAction("XacNhanOtp");
        }

        // Bước 3: đặt mật khẩu mới (chỉ vào được sau khi OTP đúng).
        [HttpGet]
        public ActionResult DatLaiMatKhau()
        {
            if (LayMaDaXacMinhOtp() == null) return RedirectToAction("QuenMatKhau");

            return View(new DatLaiMatKhauViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DatLaiMatKhau(DatLaiMatKhauViewModel model)
        {
            int? ma = LayMaDaXacMinhOtp();
            if (ma == null)
            {
                TempData["Loi"] = "Phiên đặt lại mật khẩu đã hết hạn. Vui lòng thử lại.";
                return RedirectToAction("QuenMatKhau");
            }

            if (!ModelState.IsValid) return View(model);

            int maTk = ma.Value;
            TaiKhoan tk = db.TaiKhoans.FirstOrDefault(
                x => x.MaTaiKhoan == maTk && x.HoatDong);

            if (tk == null)
            {
                XoaPhienQuenMatKhau();
                TempData["Loi"] = "Không thể đặt lại mật khẩu cho tài khoản này.";
                return RedirectToAction("QuenMatKhau");
            }

            tk.MatKhauHash = MatKhauHelper.BamMatKhau(model.MatKhauMoi);
            db.SaveChanges();

            XoaPhienQuenMatKhau();
            XacThucService.XoaCookieGhiNho();
            Do_an.Hubs.ChatHub.NgatTaiKhoan(maTk);
            ThongBaoService.ThuHoiTokenTaiKhoan(maTk);

            TempData["ThanhCong"] =
                "Đặt lại mật khẩu thành công. Hãy đăng nhập bằng mật khẩu mới.";

            return RedirectToAction("DangNhap");
        }

        // true = đã gửi mã; false = chưa gửi, lý do nằm trong "loi".
        private bool GuiOtp(TaiKhoan tk, out string loi)
        {
            loi = null;

            int con = QuenMatKhauService.GiayConLai(tk.MaTaiKhoan);
            if (con > 0)
            {
                loi = "Vui lòng đợi " + con + " giây nữa để gửi lại mã.";
                return false;
            }

            // Tối đa 5 mã mỗi giờ cho một tài khoản.
            if (!GioiHanTanSuat.ChoPhep(
                "quenmk-tk:" + tk.MaTaiKhoan, 5, TimeSpan.FromHours(1)))
            {
                loi = "Bạn đã yêu cầu mã quá nhiều lần. Vui lòng thử lại sau 1 giờ.";
                return false;
            }

            string otp = QuenMatKhauService.TaoOtp(tk.MaTaiKhoan);
            if (otp == null)
            {
                loi = "Vui lòng đợi ít giây rồi thử lại.";
                return false;
            }

            string noiDung = "SPORTIX: Ma OTP dat lai mat khau cua ban la " + otp
                + ". Ma co hieu luc 5 phut, khong chia se cho bat ky ai.";

            if (!SmsService.Gui(tk.SoDienThoai, noiDung))
            {
                QuenMatKhauService.Xoa(tk.MaTaiKhoan);
                loi = "Chưa gửi được tin nhắn SMS. Vui lòng thử lại sau.";
                return false;
            }

            if (SmsService.CheDoThu) TempData["OtpDemo"] = otp;

            return true;
        }

        private int? LayMaDaXacMinhOtp()
        {
            if (!(Session[KhoaQmkDaXacMinh] is int) || !(Session[KhoaQmkHan] is DateTime))
                return null;

            if (Do_an.Services.DongHoHeThong.BayGio > (DateTime)Session[KhoaQmkHan])
            {
                XoaPhienQuenMatKhau();
                return null;
            }

            return (int)Session[KhoaQmkDaXacMinh];
        }

        private void XoaPhienQuenMatKhau()
        {
            Session.Remove(KhoaQmkMaTk);
            Session.Remove(KhoaQmkDaXacMinh);
            Session.Remove(KhoaQmkHan);
        }

        // ===================== HỒ SƠ =====================

        [HttpGet]
        [YeuCauDangNhap]
        public ActionResult HoSo()
        {
            int ma = XacThucService.LayMaTaiKhoanHienTai().Value;

            TaiKhoan tk = db.TaiKhoans.AsNoTracking().First(x => x.MaTaiKhoan == ma);

            return View(new HoSoViewModel
            {
                TenDangNhap = tk.TenDangNhap,
                HoTen = tk.HoTen,
                Email = tk.Email,
                SoDienThoai = tk.SoDienThoai
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [YeuCauDangNhap]
        public ActionResult HoSo(HoSoViewModel model)
        {
            int ma = XacThucService.LayMaTaiKhoanHienTai().Value;

            TaiKhoan tk = db.TaiKhoans.First(x => x.MaTaiKhoan == ma);
            model.TenDangNhap = tk.TenDangNhap;

            string email = (model.Email ?? "").Trim();

            if (ModelState.IsValid &&
                db.TaiKhoans.Any(x => x.Email == email && x.MaTaiKhoan != ma))
            {
                ModelState.AddModelError("Email", "Email đã được sử dụng bởi tài khoản khác.");
            }

            if (ModelState.IsValidField("SoDienThoai")
                && !string.IsNullOrWhiteSpace(model.SoDienThoai)
                && TrungSoDienThoai(model.SoDienThoai, ma))
            {
                ModelState.AddModelError("SoDienThoai",
                    "Số điện thoại đã được sử dụng bởi tài khoản khác.");
            }
            if (!ModelState.IsValid) return View(model);

            tk.HoTen = model.HoTen.Trim();
            tk.Email = email;
            tk.SoDienThoai = string.IsNullOrWhiteSpace(model.SoDienThoai)
                ? null
                : model.SoDienThoai.Trim();

            try
            {
                db.SaveChanges();
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError("Email", "Không thể lưu. Email có thể đã được sử dụng.");
                return View(model);
            }

            XacThucService.CapNhatHoTen(tk.HoTen);
            TempData["ThanhCong"] = "Đã cập nhật hồ sơ.";

            return RedirectToAction("HoSo");
        }

        // ===================== ĐỔI MẬT KHẨU =====================

        [HttpGet]
        [YeuCauDangNhap]
        public ActionResult DoiMatKhau()
        {
            return View(new DoiMatKhauViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [YeuCauDangNhap]
        public ActionResult DoiMatKhau(DoiMatKhauViewModel model)
        {
            int ma = XacThucService.LayMaTaiKhoanHienTai().Value;

            if (!ModelState.IsValid) return View(model);

            if (!GioiHanTanSuat.ChoPhep("doimk:" + ma, 10, TimeSpan.FromMinutes(15)))
            {
                ModelState.AddModelError("",
                    "Bạn thao tác quá nhiều lần. Vui lòng thử lại sau ít phút.");
                return View(model);
            }

            TaiKhoan tk = db.TaiKhoans.First(x => x.MaTaiKhoan == ma);

            if (!MatKhauHelper.KiemTra(model.MatKhauCu, tk.MatKhauHash))
            {
                ModelState.AddModelError("MatKhauCu", "Mật khẩu hiện tại không đúng.");
                return View(model);
            }

            if (model.MatKhauCu == model.MatKhauMoi)
            {
                ModelState.AddModelError("MatKhauMoi", "Mật khẩu mới phải khác mật khẩu hiện tại.");
                return View(model);
            }

            tk.MatKhauHash = MatKhauHelper.BamMatKhau(model.MatKhauMoi);
            db.SaveChanges();

            XacThucService.CapNhatDauVanTayPhien(tk.MatKhauHash);
            XacThucService.XoaCookieGhiNho();
            Do_an.Hubs.ChatHub.NgatTaiKhoan(ma);
            ThongBaoService.ThuHoiTokenTaiKhoan(ma);

            TempData["ThanhCong"] = "Đổi mật khẩu thành công.";
            return RedirectToAction("HoSo");
        }

        // ===================== ĐỊA CHỈ =====================

        // Dùng ActionName để URL là /TaiKhoan/DiaChi nhưng tránh trùng tên với class DiaChi.
        [HttpGet]
        [ActionName("DiaChi")]
        [YeuCauDangNhap]
        public ActionResult DanhSachDiaChi(int? sua)
        {
            int ma = XacThucService.LayMaTaiKhoanHienTai().Value;

            var form = new DiaChiViewModel();

            if (sua.HasValue)
            {
                int maSua = sua.Value;
                DiaChi dc = db.DiaChis.AsNoTracking()
                    .FirstOrDefault(x => x.MaDiaChi == maSua && x.MaTaiKhoan == ma);

                if (dc == null) return HttpNotFound();

                form = new DiaChiViewModel
                {
                    MaDiaChi = dc.MaDiaChi,
                    HoTenNguoiNhan = dc.HoTenNguoiNhan,
                    SoDienThoai = dc.SoDienThoai,
                    TinhThanh = dc.TinhThanh,
                    PhuongXa = dc.PhuongXa,
                    DiaChiCuThe = dc.DiaChiCuThe,
                    MacDinh = dc.MacDinh
                };
            }

            NapDanhSachDiaChi(ma);
            return View("DiaChi", form);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [YeuCauDangNhap]
        public ActionResult LuuDiaChi(DiaChiViewModel model)
        {
            int ma = XacThucService.LayMaTaiKhoanHienTai().Value;

            if (!ModelState.IsValid)
            {
                NapDanhSachDiaChi(ma);
                return View("DiaChi", model);
            }

            DiaChi dc;
            bool laMoi = model.MaDiaChi == 0;

            if (laMoi)
            {
                int soDiaChi = db.DiaChis.Count(x => x.MaTaiKhoan == ma);

                if (soDiaChi >= ToiDaDiaChi)
                {
                    ModelState.AddModelError("",
                        "Bạn chỉ có thể lưu tối đa " + ToiDaDiaChi + " địa chỉ.");
                    NapDanhSachDiaChi(ma);
                    return View("DiaChi", model);
                }

                dc = new DiaChi { MaTaiKhoan = ma };

                if (soDiaChi == 0) model.MacDinh = true; // địa chỉ đầu tiên là mặc định
            }
            else
            {
                int maSua = model.MaDiaChi;
                dc = db.DiaChis.FirstOrDefault(x => x.MaDiaChi == maSua && x.MaTaiKhoan == ma);

                if (dc == null) return HttpNotFound(); // địa chỉ của người khác -> 404
            }

            dc.HoTenNguoiNhan = model.HoTenNguoiNhan.Trim();
            dc.SoDienThoai = model.SoDienThoai.Trim();
            dc.TinhThanh = model.TinhThanh.Trim();
            dc.PhuongXa = model.PhuongXa.Trim();
            dc.DiaChiCuThe = model.DiaChiCuThe.Trim();
            dc.MacDinh = model.MacDinh;

            if (model.MacDinh)
            {
                int maHienTai = dc.MaDiaChi;
                var khac = db.DiaChis
                    .Where(x => x.MaTaiKhoan == ma && x.MacDinh && x.MaDiaChi != maHienTai)
                    .ToList();

                foreach (var d in khac) d.MacDinh = false;
            }

            if (laMoi) db.DiaChis.Add(dc);

            db.SaveChanges(); // một lần SaveChanges = một transaction

            TempData["ThanhCong"] = laMoi ? "Đã thêm địa chỉ mới." : "Đã cập nhật địa chỉ.";
            return RedirectToAction("DiaChi");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [YeuCauDangNhap]
        public ActionResult XoaDiaChi(int id)
        {
            int ma = XacThucService.LayMaTaiKhoanHienTai().Value;

            DiaChi dc = db.DiaChis.FirstOrDefault(x => x.MaDiaChi == id && x.MaTaiKhoan == ma);
            if (dc == null) return HttpNotFound();

            db.DiaChis.Remove(dc);
            db.SaveChanges();

            TempData["ThanhCong"] = "Đã xóa địa chỉ.";
            return RedirectToAction("DiaChi");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [YeuCauDangNhap]
        public ActionResult DatMacDinh(int id)
        {
            int ma = XacThucService.LayMaTaiKhoanHienTai().Value;

            var cacDiaChi = db.DiaChis.Where(x => x.MaTaiKhoan == ma).ToList();
            DiaChi chon = cacDiaChi.FirstOrDefault(x => x.MaDiaChi == id);

            if (chon == null) return HttpNotFound();

            foreach (var d in cacDiaChi) d.MacDinh = (d.MaDiaChi == id);

            db.SaveChanges();

            TempData["ThanhCong"] = "Đã đặt làm địa chỉ mặc định.";
            return RedirectToAction("DiaChi");
        }

        // ===================== HÀM PHỤ =====================

        private void NapDanhSachDiaChi(int ma)
        {
            ViewBag.DanhSach = db.DiaChis.AsNoTracking()
                .Where(x => x.MaTaiKhoan == ma)
                .OrderByDescending(x => x.MacDinh)
                .ThenByDescending(x => x.MaDiaChi)
                .ToList();
        }

        // Chỉ chấp nhận đường dẫn nội bộ để tránh open redirect.
        private string LamSachReturnUrl(string returnUrl)
        {
            if (string.IsNullOrWhiteSpace(returnUrl) || returnUrl.Length > 2000)
                return null;

            return Url.IsLocalUrl(returnUrl) ? returnUrl : null;
        }

        private ActionResult ChuyenSauDangNhap(string returnUrl, string vaiTro)
        {
            string url = LamSachReturnUrl(returnUrl);
            if (url != null) return Redirect(url);

            if (vaiTro == XacThucService.VaiTroAdmin)
                return RedirectToAction("Index", "Dashboard", new { area = "Admin" });

            return RedirectToAction("Index", "Home", new { area = "" });
        }
    }
}