using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using Do_an.Models;
using Do_an.ViewModels;

namespace Do_an.Services
{
    public class ThongKeService
    {
        // ===== Dòng tiền theo ngày hoặc theo tháng (giữ nguyên quy tắc cũ) =====
        public List<ThongKeKyViewModel> TinhCacKy(
            SPORTIXEntities db, DateTime batDau, DateTime denTruoc, bool theoNgay)
        {
            var thanhToans = db.ThanhToans.AsNoTracking();

            // DaThanhToan, ChoHoanTien và DaHoanTien đều là khoản đã nhận.
            var cacKhoanThu = thanhToans
                .Where(x =>
                    (x.TrangThai == TrangThaiThanhToan.DaThanhToan ||
                     x.TrangThai == TrangThaiThanhToan.ChoHoanTien ||
                     x.TrangThai == TrangThaiThanhToan.DaHoanTien) &&
                    x.NgayThanhToan >= batDau && x.NgayThanhToan < denTruoc)
                .Select(x => new { Ngay = x.NgayThanhToan.Value, TienThu = x.SoTien, TienHoan = 0m });

            // Chỉ ghi nhận tiền hoàn khi đã hoàn thực tế.
            var cacKhoanHoan = thanhToans
                .Where(x =>
                    x.TrangThai == TrangThaiThanhToan.DaHoanTien &&
                    x.NgayHoanTien >= batDau && x.NgayHoanTien < denTruoc)
                .Select(x => new { Ngay = x.NgayHoanTien.Value, TienThu = 0m, TienHoan = x.SoTien });

            var cacKyCoGiaoDich = cacKhoanThu
                .Concat(cacKhoanHoan)
                .GroupBy(x => new { x.Ngay.Year, x.Ngay.Month, Ngay = theoNgay ? x.Ngay.Day : 1 })
                .Select(x => new
                {
                    x.Key.Year,
                    x.Key.Month,
                    x.Key.Ngay,
                    TienThu = x.Sum(k => k.TienThu),
                    TienHoan = x.Sum(k => k.TienHoan)
                })
                .ToList()
                .ToDictionary(x => new DateTime(x.Year, x.Month, x.Ngay));

            var ngayDauKy = theoNgay ? batDau : new DateTime(batDau.Year, batDau.Month, 1);
            var ngayCuoi = denTruoc.AddDays(-1);
            var ngayDauKyCuoi = theoNgay ? ngayCuoi : new DateTime(ngayCuoi.Year, ngayCuoi.Month, 1);

            var ketQua = new List<ThongKeKyViewModel>();
            for (var ky = ngayDauKy; ; ky = theoNgay ? ky.AddDays(1) : ky.AddMonths(1))
            {
                var giaoDich = cacKyCoGiaoDich.ContainsKey(ky) ? cacKyCoGiaoDich[ky] : null;
                ketQua.Add(new ThongKeKyViewModel
                {
                    BatDau = ky,
                    TienThu = giaoDich?.TienThu ?? 0m,
                    TienHoan = giaoDich?.TienHoan ?? 0m
                });
                if (ky == ngayDauKyCuoi) break;
            }
            return ketQua;
        }

        // Thực thu của một khoảng [batDau, denTruoc) — dùng cho thẻ số liệu và so sánh kỳ trước.
        public decimal TinhThucThu(SPORTIXEntities db, DateTime batDau, DateTime denTruoc)
        {
            var thanhToans = db.ThanhToans.AsNoTracking();

            decimal thu = thanhToans
                .Where(x =>
                    (x.TrangThai == TrangThaiThanhToan.DaThanhToan ||
                     x.TrangThai == TrangThaiThanhToan.ChoHoanTien ||
                     x.TrangThai == TrangThaiThanhToan.DaHoanTien) &&
                    x.NgayThanhToan >= batDau && x.NgayThanhToan < denTruoc)
                .Sum(x => (decimal?)x.SoTien) ?? 0m;

            decimal hoan = thanhToans
                .Where(x =>
                    x.TrangThai == TrangThaiThanhToan.DaHoanTien &&
                    x.NgayHoanTien >= batDau && x.NgayHoanTien < denTruoc)
                .Sum(x => (decimal?)x.SoTien) ?? 0m;

            return thu - hoan;
        }

        public Dictionary<int, string> LayAnhDaiDien(SPORTIXEntities db, List<int> maSanPhams)
        {
            if (maSanPhams == null || maSanPhams.Count == 0)
            {
                return new Dictionary<int, string>();
            }

            return db.HinhAnhSanPhams
                .AsNoTracking()
                .Where(h => maSanPhams.Contains(h.MaSanPham))
                .OrderByDescending(h => h.AnhDaiDien)
                .ThenBy(h => h.ThuTu)
                .ThenBy(h => h.MaHinhAnh)
                .Select(h => new { h.MaSanPham, h.DuongDanAnh })
                .ToList()
                .GroupBy(h => h.MaSanPham)
                .ToDictionary(g => g.Key, g => g.First().DuongDanAnh);
        }

        // Chỉ tính đơn đặt trong kỳ và đã giao.
        public List<ThongKeSanPhamViewModel> SanPhamBanChay(
            SPORTIXEntities db, DateTime batDau, DateTime denTruoc, int soLuong)
        {
            var ds = db.ChiTietDonHangs
                .AsNoTracking()
                .Where(x =>
                    x.DonHang.NgayDat >= batDau &&
                    x.DonHang.NgayDat < denTruoc &&
                    x.DonHang.TrangThai == TrangThaiDonHang.DaGiao)
                .GroupBy(x => new { x.BienTheSanPham.MaSanPham, x.BienTheSanPham.SanPham.TenSanPham })
                .Select(x => new ThongKeSanPhamViewModel
                {
                    MaSanPham = x.Key.MaSanPham,
                    TenSanPham = x.Key.TenSanPham,
                    SoLuong = x.Sum(d => (long)d.SoLuong),
                    DoanhThu = x.Sum(d => d.ThanhTien ?? 0m)
                })
                .OrderByDescending(x => x.SoLuong)
                .ThenBy(x => x.TenSanPham)
                .ThenBy(x => x.MaSanPham)
                .Take(soLuong)
                .ToList();

            var anh = LayAnhDaiDien(db, ds.Select(x => x.MaSanPham).ToList());
            foreach (var sp in ds)
            {
                string duongDan;
                if (anh.TryGetValue(sp.MaSanPham, out duongDan)) sp.AnhDaiDien = duongDan;
            }
            return ds;
        }

        // ===== Tổng hợp cho trang Thống kê =====
        public void TongHop(SPORTIXEntities db, DateTime batDau, DateTime denTruoc, ThongKeViewModel model)
        {
            int soNgay = (denTruoc - batDau).Days;
            model.SoNgay = soNgay;
            model.TheoNgay = soNgay <= 31;
            model.CacKy.AddRange(TinhCacKy(db, batDau, denTruoc, model.TheoNgay));

            // Kỳ trước có cùng độ dài để so sánh.
            if (batDau > DateTime.MinValue.AddDays(soNgay))
            {
                var batDauTruoc = batDau.AddDays(-soNgay);
                model.ThucThuKyTruoc = TinhThucThu(db, batDauTruoc, batDau);
                model.SoDonKyTruoc = db.DonHangs.AsNoTracking()
                    .Count(x => x.NgayDat >= batDauTruoc && x.NgayDat < batDau);
            }

            var donTrongKy = db.DonHangs.AsNoTracking()
                .Where(x => x.NgayDat >= batDau && x.NgayDat < denTruoc);

            model.TrangThaiDon = donTrongKy
                .GroupBy(x => x.TrangThai)
                .Select(x => new ThongKeTrangThaiViewModel { TrangThai = x.Key, SoDon = x.Count() })
                .ToList();

            var donHopLe = donTrongKy.Where(x => x.TrangThai != TrangThaiDonHang.DaHuy);
            model.GiaTriTrungBinh = donHopLe.Average(x => x.TongTien) ?? 0m;

            var dungMa = donHopLe.Where(x => x.MaGiamGia != null);
            model.SoDonDungMa = dungMa.Count();
            model.TongTienGiam = dungMa.Sum(x => (decimal?)x.TienGiam) ?? 0m;

            model.KhachMoi = db.TaiKhoans.AsNoTracking().Count(x =>
                x.VaiTro == XacThucService.VaiTroUser &&
                x.NgayTao >= batDau && x.NgayTao < denTruoc);

            model.PhuongThuc = db.ThanhToans.AsNoTracking()
                .Where(x =>
                    (x.TrangThai == TrangThaiThanhToan.DaThanhToan ||
                     x.TrangThai == TrangThaiThanhToan.ChoHoanTien ||
                     x.TrangThai == TrangThaiThanhToan.DaHoanTien) &&
                    x.NgayThanhToan >= batDau && x.NgayThanhToan < denTruoc)
                .GroupBy(x => x.PhuongThuc)
                .Select(g => new ThongKeNhomViewModel
                {
                    Ten = g.Key,
                    SoLuong = g.Count(),
                    SoTien = g.Sum(x => x.SoTien)
                })
                .OrderByDescending(x => x.SoTien)
                .ToList();

            model.DanhMuc = db.ChiTietDonHangs.AsNoTracking()
                .Where(x =>
                    x.DonHang.NgayDat >= batDau && x.DonHang.NgayDat < denTruoc &&
                    x.DonHang.TrangThai == TrangThaiDonHang.DaGiao)
                .GroupBy(x => x.BienTheSanPham.SanPham.LoaiHang.TenLoaiHang)
                .Select(g => new ThongKeNhomViewModel
                {
                    Ten = g.Key,
                    SoLuong = g.Sum(d => (long)d.SoLuong),
                    SoTien = g.Sum(d => d.ThanhTien ?? 0m)
                })
                .OrderByDescending(x => x.SoTien)
                .Take(6)
                .ToList();

            model.KhachHangMuaNhieu = db.DonHangs.AsNoTracking()
                .Where(x =>
                    x.NgayDat >= batDau && x.NgayDat < denTruoc &&
                    x.TrangThai == TrangThaiDonHang.DaGiao)
                .GroupBy(x => new { x.MaTaiKhoan, x.TaiKhoan.HoTen })
                .Select(g => new ThongKeKhachHangViewModel
                {
                    MaTaiKhoan = g.Key.MaTaiKhoan,
                    HoTen = g.Key.HoTen,
                    SoDon = g.Count(),
                    TongTien = g.Sum(d => d.TongTien ?? 0m)
                })
                .OrderByDescending(x => x.TongTien)
                .ThenBy(x => x.MaTaiKhoan)
                .Take(5)
                .ToList();

            model.SanPhamBanChay = SanPhamBanChay(db, batDau, denTruoc, 10);
        }
    }
}