
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Do_an.ViewModels
{
    public class DatHangViewModel
    {
        public DatHangViewModel()
        {
            DongHang = new List<DatHangDongViewModel>();
            PhuongThucThanhToan = "COD";
        }

        // =====================================================
        // DIA CHI DA LUU
        // =====================================================

        public int? MaDiaChiDaChon { get; set; }

        // =====================================================
        // THONG TIN NGUOI NHAN
        // =====================================================

        [Required(ErrorMessage = "Vui lòng nhập họ tên người nhận.")]
        [StringLength(
            100,
            ErrorMessage = "Họ tên không được vượt quá 100 ký tự."
        )]
        public string HoTenNguoiNhan { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
        [RegularExpression(
            @"^[0-9+\s().-]{9,20}$",
            ErrorMessage = "Số điện thoại không hợp lệ."
        )]
        public string SoDienThoai { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tỉnh/thành phố.")]
        [StringLength(
            100,
            ErrorMessage = "Tỉnh/thành phố không được vượt quá 100 ký tự."
        )]
        public string TinhThanh { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập phường/xã.")]
        [StringLength(
            100,
            ErrorMessage = "Phường/xã không được vượt quá 100 ký tự."
        )]
        public string PhuongXa { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ cụ thể.")]
        [StringLength(
            255,
            ErrorMessage = "Địa chỉ cụ thể không được vượt quá 255 ký tự."
        )]
        public string DiaChiCuThe { get; set; }

        // =====================================================
        // GHI CHU DON HANG
        // =====================================================

        [StringLength(
            1000,
            ErrorMessage = "Ghi chú không được vượt quá 1000 ký tự."
        )]
        public string GhiChu { get; set; }

        // =====================================================
        // MA GIAM GIA
        // =====================================================

        [StringLength(
            30,
            ErrorMessage = "Mã giảm giá không được vượt quá 30 ký tự."
        )]
        public string MaCode { get; set; }

        // =====================================================
        // PHUONG THUC THANH TOAN
        // COD / ChuyenKhoan
        // =====================================================

        public string PhuongThucThanhToan { get; set; }

        // =====================================================
        // TOA DO OPENSTREETMAP
        // Khong bat buoc.
        // De dang string de nhan du lieu tu HiddenFor.
        // Controller se kiem tra va chuyen sang decimal.
        // =====================================================

        public string ViDo { get; set; }

        public string KinhDo { get; set; }

        // =====================================================
        // DANH SACH SAN PHAM TRONG DON HANG
        // =====================================================

        public List<DatHangDongViewModel> DongHang { get; set; }

        // =====================================================
        // THONG TIN SO LUONG VA THANH TOAN
        // =====================================================

        public int TongSoLuong { get; set; }

        public decimal TienHang { get; set; }

        public decimal TienGiam { get; set; }

        public decimal PhiVanChuyen { get; set; }

        public decimal TongTien { get; set; }
    }

    // =========================================================
    // CHI TIET SAN PHAM TRONG TRANG DAT HANG
    // =========================================================

    public class DatHangDongViewModel
    {
        public int MaBienThe { get; set; }

        public string TenSanPham { get; set; }

        public string SKU { get; set; }

        public string MauSac { get; set; }

        public string KichThuoc { get; set; }

        public string DuongDanAnh { get; set; }

        public int SoLuong { get; set; }

        public int SoLuongTon { get; set; }

        public decimal GiaGoc { get; set; }

        public decimal DonGia { get; set; }

        public int PhanTramGiam { get; set; }

        // Thanh tien cua mot dong san pham.
        public decimal ThanhTien
        {
            get
            {
                return DonGia * SoLuong;
            }
        }
    }
}
