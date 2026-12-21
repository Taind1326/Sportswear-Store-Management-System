using Do_an.Models;
using System;
using System.Collections.Generic;

namespace Do_an.ViewModels
{
    public class DashboardViewModel
    {
        public string TenAdmin { get; set; }
        public DateTime BayGio { get; set; }

        // Doanh thu (thực thu = tiền thu - tiền hoàn)
        public decimal DoanhThuHomNay { get; set; }
        public decimal DoanhThuHomQua { get; set; }
        public decimal DoanhThuThangNay { get; set; }
        public decimal DoanhThuCungKyThangTruoc { get; set; }

        public int SoDonHomNay { get; set; }
        public int SoDonHomQua { get; set; }

        public int SoSanPhamDangBan { get; set; }
        public int SoTaiKhoanKhachHang { get; set; }
        public int KhachMoi7Ngay { get; set; }
        public int SoDonChoXacNhan { get; set; }
        public int SoDonChoHoanTien { get; set; }
        public int SoMaDangChay { get; set; }
        public int SoDanhGia { get; set; }
        public double DiemDanhGia { get; set; }

        public List<ThongKeKyViewModel> Cac30Ngay { get; set; } = new List<ThongKeKyViewModel>();
        public List<ThongKeTrangThaiViewModel> TrangThaiDon30Ngay { get; set; } = new List<ThongKeTrangThaiViewModel>();
        public List<ThongKeSanPhamViewModel> SanPhamBanChay { get; set; } = new List<ThongKeSanPhamViewModel>();
        public List<CanhBaoTonKho> CanhBaos { get; set; } = new List<CanhBaoTonKho>();
        public List<DashboardDonHangItemViewModel> DonHangMoiNhats { get; set; } = new List<DashboardDonHangItemViewModel>();

        public int SoBienTheCanBoSung { get { return CanhBaos.Count; } }
    }

    public class DashboardDonHangItemViewModel
    {
        public int MaDonHang { get; set; }
        public string HoTenNguoiNhan { get; set; }
        public DateTime NgayDat { get; set; }
        public decimal TongTien { get; set; }
        public string TrangThai { get; set; }
        public string PhuongThuc { get; set; }
        public string TrangThaiThanhToan { get; set; }
    }
}