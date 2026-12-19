using System.Collections.Generic;
using System.Globalization;
using System.Web;
using System.Web.Mvc;

namespace Do_an.Services
{
    // Dòng "★ 4,5 (12)" hiển thị trên card sản phẩm.
    // Markup phải khớp với hàm taoDiemSao trong Scripts/san-pham.js.
    public static class DiemSaoThe
    {
        public static IHtmlString Tao(
            IDictionary<int, TomTatDanhGia> diem,
            int maSanPham)
        {
            TomTatDanhGia t = null;

            if (diem != null) diem.TryGetValue(maSanPham, out t);

            return Tao(t);
        }

        public static IHtmlString Tao(TomTatDanhGia t)
        {
            var vi = CultureInfo.GetCultureInfo("vi-VN");
            var the = new TagBuilder("div");
            the.AddCssClass("catalog-card-rating");

            if (t == null || t.Tong <= 0)
            {
                the.AddCssClass("is-empty");
                the.SetInnerText("Chưa có đánh giá");
                return MvcHtmlString.Create(the.ToString());
            }

            string diemChu = t.TrungBinh.ToString("0.0", vi);

            the.MergeAttribute("role", "img");
            the.MergeAttribute(
                "aria-label",
                diemChu + " trên 5 sao, " + t.Tong.ToString(vi) + " đánh giá");

            the.InnerHtml =
                "<span class=\"catalog-card-star\" aria-hidden=\"true\">\u2605</span>" +
                "<span class=\"catalog-card-score\" aria-hidden=\"true\">" +
                HttpUtility.HtmlEncode(diemChu) + "</span>" +
                "<span class=\"catalog-card-count\" aria-hidden=\"true\">(" +
                t.Tong.ToString(vi) + ")</span>";

            return MvcHtmlString.Create(the.ToString());
        }
    }
}