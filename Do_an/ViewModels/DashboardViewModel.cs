using Do_an.Models;
using System;
using System.Collections.Generic;

namespace Do_an.ViewModels
{
    public class DashboardViewModel
    {
        public DashboardViewModel()
        {
            CanhBaos = new List<CanhBaoTonKho>();
            DonHangMoiNhats = new List<DashboardDonHangItemViewModel>();
        }

        public int SoSanPhamDangBan { get; set; }
        public int SoTaiKhoanKhachHang { get; set; }
        public int SoDonChoXacNhan { get; set; }
        public List<CanhBaoTonKho> CanhBaos { get; set; }
        public int SoBienTheCanBoSung { get { return CanhBaos.Count; } }
        public List<DashboardDonHangItemViewModel> DonHangMoiNhats { get; set; }
    }

    public class DashboardDonHangItemViewModel
    {
        public int MaDonHang { get; set; }
        public string HoTenNguoiNhan { get; set; }
        public DateTime NgayDat { get; set; }
        public decimal TongTien { get; set; }
        public string TrangThai { get; set; }
    }
}
