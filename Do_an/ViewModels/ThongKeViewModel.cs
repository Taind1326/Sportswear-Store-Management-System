using System;
using System.Collections.Generic;
using System.Linq;
using Do_an.Services;

namespace Do_an.ViewModels
{
    public class ThongKeViewModel
    {
        public string TuNgay { get; set; }
        public string DenNgay { get; set; }
        public string Thang { get; set; }
        public string Khoang { get; set; }      // homnay, 7ngay, 30ngay, thangnay, thangtruoc, namnay
        public string NhanKhoang { get; set; }  // "01/12/2026 – 20/12/2026"
        public bool TheoNgay { get; set; }
        public int SoNgay { get; set; }

        public List<ThongKeKyViewModel> CacKy { get; } = new List<ThongKeKyViewModel>();
        public List<ThongKeTrangThaiViewModel> TrangThaiDon { get; set; } = new List<ThongKeTrangThaiViewModel>();
        public List<ThongKeSanPhamViewModel> SanPhamBanChay { get; set; } = new List<ThongKeSanPhamViewModel>();
        public List<ThongKeNhomViewModel> PhuongThuc { get; set; } = new List<ThongKeNhomViewModel>();
        public List<ThongKeNhomViewModel> DanhMuc { get; set; } = new List<ThongKeNhomViewModel>();
        public List<ThongKeKhachHangViewModel> KhachHangMuaNhieu { get; set; } = new List<ThongKeKhachHangViewModel>();

        public decimal TienThu => CacKy.Sum(x => x.TienThu);
        public decimal TienHoan => CacKy.Sum(x => x.TienHoan);
        public decimal ThucThu => TienThu - TienHoan;

        public decimal ThucThuKyTruoc { get; set; }
        public int SoDonKyTruoc { get; set; }

        public int TongSoDon => TrangThaiDon.Sum(x => x.SoDon);

        public int SoDonTheo(string ma)
        {
            return TrangThaiDon
                .Where(x => string.Equals(x.TrangThai, ma, StringComparison.OrdinalIgnoreCase))
                .Sum(x => x.SoDon);
        }

        public double TyLeHuy => TongSoDon == 0 ? 0 : SoDonTheo(TrangThaiDonHang.DaHuy) * 100.0 / TongSoDon;
        public double TyLeGiao => TongSoDon == 0 ? 0 : SoDonTheo(TrangThaiDonHang.DaGiao) * 100.0 / TongSoDon;

        public decimal GiaTriTrungBinh { get; set; }
        public int KhachMoi { get; set; }
        public int SoDonDungMa { get; set; }
        public decimal TongTienGiam { get; set; }
    }

    public class ThongKeKyViewModel
    {
        public DateTime BatDau { get; set; }
        public decimal TienThu { get; set; }
        public decimal TienHoan { get; set; }
        public decimal ThucThu => TienThu - TienHoan;
    }

    public class ThongKeTrangThaiViewModel
    {
        public string TrangThai { get; set; }
        public int SoDon { get; set; }
    }

    public class ThongKeSanPhamViewModel
    {
        public int MaSanPham { get; set; }
        public string TenSanPham { get; set; }
        public long SoLuong { get; set; }
        public decimal DoanhThu { get; set; }
        public string AnhDaiDien { get; set; }
    }

    public class ThongKeNhomViewModel
    {
        public string Ten { get; set; }
        public long SoLuong { get; set; }
        public decimal SoTien { get; set; }
    }

    public class ThongKeKhachHangViewModel
    {
        public int MaTaiKhoan { get; set; }
        public string HoTen { get; set; }
        public int SoDon { get; set; }
        public decimal TongTien { get; set; }
    }
}