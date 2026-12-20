using System;
using System.Globalization;
using System.Web;
using Do_an.Services;

namespace Do_an.ViewModels
{
    public static class SoSanhKy
    {
        // Trả về null khi kỳ trước bằng 0 (không so sánh được).
        public static double? PhanTram(decimal hienTai, decimal truoc)
        {
            if (truoc == 0m) return null;
            return (double)((hienTai - truoc) / Math.Abs(truoc) * 100m);
        }
    }

    public static class BaoCaoHelper
    {
        private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

        public static string Tien(decimal soTien)
        {
            return soTien.ToString("N0", Vi) + " đ";
        }

        // Dùng cho thuộc tính style="width:..%"
        public static string Pct(double giaTri)
        {
            if (double.IsNaN(giaTri) || double.IsInfinity(giaTri)) giaTri = 0;
            giaTri = Math.Max(0, Math.Min(100, giaTri));
            return giaTri.ToString("0.#", CultureInfo.InvariantCulture);
        }

        public static IHtmlString XuHuong(double? phanTram, string ghiChu)
        {
            if (phanTram == null)
            {
                return new HtmlString("<span class=\"bc-trend flat\">Chưa có dữ liệu so sánh</span>");
            }

            double v = phanTram.Value;
            string lop = Math.Abs(v) < 0.05 ? "flat" : (v > 0 ? "up" : "down");
            string icon = lop == "up" ? "bi-arrow-up-right"
                        : lop == "down" ? "bi-arrow-down-right" : "bi-dash";

            return new HtmlString(
                "<span class=\"bc-trend " + lop + "\"><i class=\"bi " + icon + "\" aria-hidden=\"true\"></i>"
                + Math.Abs(v).ToString("N1", Vi) + "%</span>"
                + "<span class=\"bc-trend-note\">" + HttpUtility.HtmlEncode(ghiChu) + "</span>");
        }

        public static string MauTrangThai(string ma)
        {
            switch (ma)
            {
                case TrangThaiDonHang.ChoXacNhan: return "#F59E0B";
                case TrangThaiDonHang.DaXacNhan: return "#38BDF8";
                case TrangThaiDonHang.DangGiao: return "#2563EB";
                case TrangThaiDonHang.DaGiao: return "#16A34A";
                case TrangThaiDonHang.DaHuy: return "#94A3B8";
                default: return "#CBD5E1";
            }
        }

        public static string TenPhuongThuc(string ma)
        {
            if (ma == TrangThaiThanhToan.PhuongThucCod) return "Thanh toán khi nhận (COD)";
            if (ma == TrangThaiThanhToan.PhuongThucChuyenKhoan) return "Chuyển khoản";
            return string.IsNullOrWhiteSpace(ma) ? "Chưa có" : ma;
        }
    }
}