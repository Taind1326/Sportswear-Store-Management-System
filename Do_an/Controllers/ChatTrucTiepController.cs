using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Do_an.Models;
using Do_an.Services;

namespace Do_an.Controllers
{
    // Endpoint cho khung "Chat với nhân viên" ở góc phải dưới.
    // Việc gửi/nhận tin thời gian thực đi qua ChatHub, controller này chỉ lo
    // xác thực bằng Session (cấp token) và tải lịch sử.
    public class ChatTrucTiepController : Controller
    {
        private const int SoTinLichSu = 50;

        // Cấp token để trình duyệt mở kết nối SignalR. Chưa đăng nhập -> 401.
        [HttpGet]
        public ActionResult Token()
        {
            TaiKhoan tk = LayTaiKhoan();

            if (tk == null) return ChuaDangNhap();

            Response.Cache.SetCacheability(HttpCacheability.NoCache);

            bool laAdmin = tk.VaiTro == XacThucService.VaiTroAdmin;

            return Json(new
            {
                token = ChatTokenService.Tao(tk.MaTaiKhoan, laAdmin, Session.SessionID),
                laAdmin = laAdmin,
                hoTen = tk.HoTen,
                chuaDoc = laAdmin
                    ? ChatService.DemChuaDocAdmin()
                    : ChatService.DemChuaDocKhach(tk.MaTaiKhoan)
            }, JsonRequestBehavior.AllowGet);
        }

        // Lịch sử chat của chính khách đang đăng nhập.
        [HttpGet]
        public ActionResult LichSu()
        {
            TaiKhoan tk = LayTaiKhoan();

            if (tk == null) return ChuaDangNhap();

            Response.Cache.SetCacheability(HttpCacheability.NoCache);

            List<object> tin = tk.VaiTro == XacThucService.VaiTroAdmin
                ? new List<object>()
                : ChatService.LayLichSu(tk.MaTaiKhoan, SoTinLichSu)
                    .Select(x => x.ThanhJs())
                    .ToList();

            return Json(new { tin = tin }, JsonRequestBehavior.AllowGet);
        }

        private static TaiKhoan LayTaiKhoan()
        {
            using (var db = new SPORTIXEntities())
            {
                return XacThucService.LayTaiKhoanHienTai(db);
            }
        }

        private ActionResult ChuaDangNhap()
        {
            Response.StatusCode = 401;
            Response.TrySkipIisCustomErrors = true;
            return Json(new { dangNhap = false }, JsonRequestBehavior.AllowGet);
        }
    }
}