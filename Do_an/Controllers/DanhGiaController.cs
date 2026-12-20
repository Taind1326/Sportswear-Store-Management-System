using System.Web.Mvc;
using Do_an.Services;

namespace Do_an.Controllers
{
    public class DanhGiaController : Controller
    {
        [HttpGet]
        public ActionResult DanhSach(int id, int trang = 1)
        {
            TrangDanhGia model = DanhGiaService.LayTrang(id, trang);

            return PartialView("_DanhSachDanhGia", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [YeuCauKhachHang]
        public ActionResult Gui(
            int maSanPham,
            int soSao,
            string noiDung,
            string returnUrl)
        {
            int? maTaiKhoan = XacThucService.LayMaTaiKhoanHienTai();

            if (!maTaiKhoan.HasValue)
            {
                return RedirectToAction("DangNhap", "TaiKhoan");
            }

            KetQuaGuiDanhGia kq = DanhGiaService.Gui(
                maTaiKhoan.Value,
                maSanPham,
                soSao,
                noiDung);

            switch (kq)
            {
                case KetQuaGuiDanhGia.DaThem:
                    TempData["DanhGiaThanhCong"] =
                        "Cảm ơn bạn đã đánh giá sản phẩm!";
                    break;

                case KetQuaGuiDanhGia.DaCapNhat:
                    TempData["DanhGiaThanhCong"] =
                        "Đã cập nhật đánh giá của bạn.";
                    break;

                case KetQuaGuiDanhGia.ChuaMuaHang:
                    TempData["DanhGiaLoi"] =
                        "Bạn chỉ có thể đánh giá sản phẩm sau khi đã nhận hàng.";
                    break;

                case KetQuaGuiDanhGia.SoSaoKhongHopLe:
                    TempData["DanhGiaLoi"] =
                        "Vui lòng chọn số sao từ 1 đến 5.";
                    break;

                case KetQuaGuiDanhGia.NoiDungQuaDai:
                    TempData["DanhGiaLoi"] =
                        "Nhận xét tối đa " + DanhGiaService.DoDaiToiDa +
                        " ký tự.";
                    break;

                default:
                    TempData["DanhGiaLoi"] =
                        "Không thể lưu đánh giá lúc này. Vui lòng thử lại sau.";
                    break;
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return Redirect(
                Url.Action("ChiTiet", "SanPham",
                    new { area = "", id = maSanPham }) + "#danh-gia");
        }
    }
}