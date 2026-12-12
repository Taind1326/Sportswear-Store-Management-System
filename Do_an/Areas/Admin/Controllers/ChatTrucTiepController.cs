using System.Linq;
using System.Web;
using System.Web.Mvc;
using Do_an.Services;

namespace Do_an.Areas.Admin.Controllers
{
    // Trang Admin trả lời chat của khách. Chỉ Admin truy cập được.
    [YeuCauAdmin]
    public class ChatTrucTiepController : Controller
    {
        private const int SoTinLichSu = 100;

        [HttpGet]
        public ActionResult Index()
        {
            ViewBag.Title = "Chat khách hàng";
            return View();
        }

        [HttpGet]
        public ActionResult DanhSach()
        {
            Response.Cache.SetCacheability(HttpCacheability.NoCache);

            return Json(new
            {
                chuaDoc = ChatService.DemChuaDocAdmin(),
                danhSach = ChatService.LayDanhSachAdmin()
                    .Select(x => x.ThanhJs())
                    .ToList()
            }, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public ActionResult LichSu(int maKhachHang)
        {
            Response.Cache.SetCacheability(HttpCacheability.NoCache);

            return Json(new
            {
                tin = ChatService.LayLichSu(maKhachHang, SoTinLichSu)
                    .Select(x => x.ThanhJs())
                    .ToList()
            }, JsonRequestBehavior.AllowGet);
        }
    }
}