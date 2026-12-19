using System.Web.Mvc;
using Do_an.Services;

namespace Do_an.Areas.Admin.Controllers
{
    [YeuCauAdmin]
    public class DanhGiaController : Controller
    {
        [HttpGet]
        public ActionResult Index(
            string tuKhoa,
            int soSao = 0,
            string trangThai = "",
            int trang = 1)
        {
            tuKhoa = (tuKhoa ?? "").Trim();
            trangThai = (trangThai ?? "").Trim().ToLowerInvariant();

            if (trangThai != "hien" && trangThai != "an") trangThai = "";
            if (soSao < 1 || soSao > 5) soSao = 0;

            TrangDanhGiaQuanTri model =
                DanhGiaQuanTriService.LayTrang(tuKhoa, soSao, trangThai, trang);

            ViewBag.TuKhoa = tuKhoa;
            ViewBag.SoSao = soSao;
            ViewBag.TrangThai = trangThai;

            return View(model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult AnHien(int id, bool hienThi, string returnUrl)
        {
            KetQuaQuanTriDanhGia kq = DanhGiaQuanTriService.DatHienThi(id, hienThi);

            switch (kq)
            {
                case KetQuaQuanTriDanhGia.ThanhCong:
                    TempData["ThanhCong"] = hienThi
                        ? "Đã hiển thị lại đánh giá trên trang sản phẩm."
                        : "Đã ẩn đánh giá khỏi trang sản phẩm.";
                    break;

                case KetQuaQuanTriDanhGia.KhongTim:
                    TempData["Loi"] = "Không tìm thấy đánh giá này (có thể đã bị xóa).";
                    break;

                default:
                    TempData["Loi"] = "Không thể cập nhật đánh giá lúc này. Vui lòng thử lại.";
                    break;
            }

            return QuayLai(returnUrl);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Xoa(int id, string returnUrl)
        {
            KetQuaQuanTriDanhGia kq = DanhGiaQuanTriService.Xoa(id);

            switch (kq)
            {
                case KetQuaQuanTriDanhGia.ThanhCong:
                    TempData["ThanhCong"] = "Đã xóa đánh giá.";
                    break;

                case KetQuaQuanTriDanhGia.KhongTim:
                    TempData["Loi"] = "Không tìm thấy đánh giá này (có thể đã bị xóa).";
                    break;

                default:
                    TempData["Loi"] = "Không thể xóa đánh giá lúc này. Vui lòng thử lại.";
                    break;
            }

            return QuayLai(returnUrl);
        }

        private ActionResult QuayLai(string returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index");
        }
    }
}