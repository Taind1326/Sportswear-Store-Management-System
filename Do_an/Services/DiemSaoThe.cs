using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Web;
using System.Web.Mvc;

namespace Do_an.Services
{
    // Dòng "★★★★⯨ 4,8" hiển thị trên card sản phẩm (giống Do_An_Shop).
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

            double trungBinh = Math.Min(5, Math.Max(0, t.TrungBinh));
            string diemChu = trungBinh.ToString("0.0", vi);
            string moTa = diemChu + " trên 5 sao, " + t.Tong.ToString(vi) + " đánh giá";

            // Làm tròn tới 0,5 gần nhất: 4,8 -> 5 sao; 4,3 -> 4,5 sao; 4,2 -> 4 sao
            double lamTron = Math.Round(trungBinh * 2, MidpointRounding.AwayFromZero) / 2;
            int saoDay = (int)Math.Floor(lamTron);
            bool coSaoNua = lamTron - saoDay >= 0.5;

            var sb = new StringBuilder();
            sb.Append("<span class=\"catalog-card-stars\" aria-hidden=\"true\">");

            for (int i = 0; i < 5; i++)
            {
                string loai = i < saoDay
                    ? "bi-star-fill"
                    : (i == saoDay && coSaoNua ? "bi-star-half" : "bi-star");

                sb.Append("<i class=\"bi " + loai + "\"></i>");
            }

            sb.Append("</span>");
            sb.Append("<span class=\"catalog-card-score\" aria-hidden=\"true\">");
            sb.Append(HttpUtility.HtmlEncode(diemChu));
            sb.Append("</span>");

            the.MergeAttribute("role", "img");
            the.MergeAttribute("aria-label", moTa);
            the.MergeAttribute("title", moTa); // rê chuột vẫn xem được số lượt đánh giá
            the.InnerHtml = sb.ToString();

            return MvcHtmlString.Create(the.ToString());
        }
    }
}