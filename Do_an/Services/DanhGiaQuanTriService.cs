using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Do_an.Models;

namespace Do_an.Services
{
    public class DanhGiaQuanTriDong
    {
        public int MaDanhGia { get; set; }
        public int MaSanPham { get; set; }
        public string TenSanPham { get; set; }
        public int MaTaiKhoan { get; set; }
        public string HoTen { get; set; }
        public string Email { get; set; }
        public int SoSao { get; set; }
        public string NoiDung { get; set; }
        public bool HienThi { get; set; }
        public DateTime NgayTao { get; set; }
        public DateTime? NgayCapNhat { get; set; }
    }

    public class TrangDanhGiaQuanTri
    {
        public TrangDanhGiaQuanTri()
        {
            Items = new List<DanhGiaQuanTriDong>();
            Trang = 1;
            TongTrang = 1;
        }

        public List<DanhGiaQuanTriDong> Items { get; set; }
        public int Trang { get; set; }
        public int TongTrang { get; set; }

        // Số dòng khớp bộ lọc hiện tại.
        public int TongLoc { get; set; }

        // Số liệu toàn bộ (không phụ thuộc bộ lọc).
        public int TongTatCa { get; set; }
        public int TongHienThi { get; set; }
        public int TongDaAn { get; set; }
        public double TrungBinh { get; set; }

        public bool Loi { get; set; }
    }

    public enum KetQuaQuanTriDanhGia
    {
        ThanhCong,
        KhongTim,
        Loi
    }

    public static class DanhGiaQuanTriService
    {
        public const int KichThuocTrang = 10;

        // trangThai: "hien" | "an" | rỗng (tất cả). soSao: 1..5, ngoài khoảng = tất cả.
        public static TrangDanhGiaQuanTri LayTrang(
            string tuKhoa,
            int soSao,
            string trangThai,
            int trang)
        {
            var kq = new TrangDanhGiaQuanTri();

            tuKhoa = (tuKhoa ?? "").Trim();

            try
            {
                using (var db = new SPORTIXEntities())
                using (var ctx = new DanhGiaContext())
                {
                    kq.TongTatCa = ctx.DanhGias.Count();
                    kq.TongHienThi = ctx.DanhGias.Count(x => x.HienThi);
                    kq.TongDaAn = kq.TongTatCa - kq.TongHienThi;

                    if (kq.TongHienThi > 0)
                    {
                        kq.TrungBinh = ctx.DanhGias
                            .Where(x => x.HienThi)
                            .Average(x => (double)x.SoSao);
                    }

                    IQueryable<DanhGia> q = ctx.DanhGias.AsNoTracking();

                    if (soSao >= 1 && soSao <= 5)
                        q = q.Where(x => x.SoSao == soSao);

                    if (trangThai == "hien")
                        q = q.Where(x => x.HienThi);
                    else if (trangThai == "an")
                        q = q.Where(x => !x.HienThi);

                    if (tuKhoa.Length > 0)
                    {
                        // DanhGia nằm ở context riêng nên không join được:
                        // tìm mã sản phẩm / tài khoản khớp từ khóa trước.
                        List<int> maSp = db.SanPhams
                            .Where(s => s.TenSanPham.Contains(tuKhoa))
                            .Select(s => s.MaSanPham)
                            .Take(1000)
                            .ToList();

                        List<int> maTk = db.TaiKhoans
                            .Where(t =>
                                t.HoTen.Contains(tuKhoa) ||
                                t.Email.Contains(tuKhoa) ||
                                t.TenDangNhap.Contains(tuKhoa))
                            .Select(t => t.MaTaiKhoan)
                            .Take(1000)
                            .ToList();

                        q = q.Where(x =>
                            maSp.Contains(x.MaSanPham) ||
                            maTk.Contains(x.MaTaiKhoan) ||
                            (x.NoiDung != null && x.NoiDung.Contains(tuKhoa)));
                    }

                    kq.TongLoc = q.Count();

                    kq.TongTrang = Math.Max(1,
                        (int)Math.Ceiling(kq.TongLoc / (double)KichThuocTrang));

                    kq.Trang = Math.Max(1, Math.Min(trang, kq.TongTrang));

                    List<DanhGia> dong = q
                        .OrderByDescending(x => x.NgayTao)
                        .ThenByDescending(x => x.MaDanhGia)
                        .Skip((kq.Trang - 1) * KichThuocTrang)
                        .Take(KichThuocTrang)
                        .ToList();

                    List<int> dsSp = dong.Select(x => x.MaSanPham).Distinct().ToList();
                    List<int> dsTk = dong.Select(x => x.MaTaiKhoan).Distinct().ToList();

                    Dictionary<int, string> tenSp = db.SanPhams
                        .Where(s => dsSp.Contains(s.MaSanPham))
                        .Select(s => new { s.MaSanPham, s.TenSanPham })
                        .ToList()
                        .ToDictionary(s => s.MaSanPham, s => s.TenSanPham);

                    var taiKhoans = db.TaiKhoans
                        .Where(t => dsTk.Contains(t.MaTaiKhoan))
                        .Select(t => new { t.MaTaiKhoan, t.HoTen, t.Email })
                        .ToList()
                        .ToDictionary(t => t.MaTaiKhoan, t => t);

                    foreach (DanhGia d in dong)
                    {
                        string ten;
                        tenSp.TryGetValue(d.MaSanPham, out ten);

                        string hoTen = null, email = null;
                        var tk = taiKhoans.ContainsKey(d.MaTaiKhoan)
                            ? taiKhoans[d.MaTaiKhoan]
                            : null;

                        if (tk != null)
                        {
                            hoTen = tk.HoTen;
                            email = tk.Email;
                        }

                        kq.Items.Add(new DanhGiaQuanTriDong
                        {
                            MaDanhGia = d.MaDanhGia,
                            MaSanPham = d.MaSanPham,
                            TenSanPham = ten ?? ("Sản phẩm #" + d.MaSanPham),
                            MaTaiKhoan = d.MaTaiKhoan,
                            HoTen = hoTen ?? "Tài khoản đã xóa",
                            Email = email,
                            SoSao = d.SoSao,
                            NoiDung = d.NoiDung,
                            HienThi = d.HienThi,
                            NgayTao = d.NgayTao,
                            NgayCapNhat = d.NgayCapNhat
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError("DanhGiaQuanTriService.LayTrang: " + ex);
                kq.Items.Clear();
                kq.Loi = true;
            }

            return kq;
        }

        public static KetQuaQuanTriDanhGia DatHienThi(int maDanhGia, bool hienThi)
        {
            try
            {
                using (var ctx = new DanhGiaContext())
                {
                    DanhGia d = ctx.DanhGias.FirstOrDefault(x => x.MaDanhGia == maDanhGia);

                    if (d == null) return KetQuaQuanTriDanhGia.KhongTim;

                    if (d.HienThi != hienThi)
                    {
                        d.HienThi = hienThi;
                        ctx.SaveChanges();
                    }

                    return KetQuaQuanTriDanhGia.ThanhCong;
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError("DanhGiaQuanTriService.DatHienThi: " + ex);
                return KetQuaQuanTriDanhGia.Loi;
            }
        }

        public static KetQuaQuanTriDanhGia Xoa(int maDanhGia)
        {
            try
            {
                using (var ctx = new DanhGiaContext())
                {
                    DanhGia d = ctx.DanhGias.FirstOrDefault(x => x.MaDanhGia == maDanhGia);

                    if (d == null) return KetQuaQuanTriDanhGia.KhongTim;

                    ctx.DanhGias.Remove(d);
                    ctx.SaveChanges();

                    return KetQuaQuanTriDanhGia.ThanhCong;
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError("DanhGiaQuanTriService.Xoa: " + ex);
                return KetQuaQuanTriDanhGia.Loi;
            }
        }
    }
}