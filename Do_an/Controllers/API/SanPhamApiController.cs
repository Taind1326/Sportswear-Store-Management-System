using Do_an.Models;
using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Http;

namespace Do_an.Controllers.Api
{
    // API công khai chỉ trả dữ liệu sản phẩm đang bán cho khách hàng.
    [AllowAnonymous]
    [RoutePrefix("api/sanpham")]
    public class SanPhamApiController : ApiController
    {
        [HttpGet]
        [Route("")]
        public IHttpActionResult Get(
            string tuKhoa = null,
            int? loaiHang = null,
            int? thuongHieu = null,
            long? giaTu = null,
            long? giaDen = null,
            string sapXep = null,
            int trang = 1)
        {
            const int kichThuocTrang = 12;
            tuKhoa = (tuKhoa ?? "").Trim();
            sapXep = (sapXep ?? "").Trim();

            // Trả lỗi theo tên trường để JS đặt thông báo dưới ô tương ứng.
            if (tuKhoa.Length > 200)
                ModelState.AddModelError("tuKhoa", "Từ khóa không được vượt quá 200 ký tự.");
            if (loaiHang.HasValue && loaiHang.Value <= 0)
                ModelState.AddModelError("loaiHang", "Vui lòng chọn loại hàng hợp lệ.");
            if (thuongHieu.HasValue && thuongHieu.Value <= 0)
                ModelState.AddModelError("thuongHieu", "Vui lòng chọn thương hiệu hợp lệ.");
            if (giaTu.HasValue && giaTu.Value < 0)
                ModelState.AddModelError("giaTu", "Giá từ không được âm.");
            if (giaDen.HasValue && giaDen.Value < 0)
                ModelState.AddModelError("giaDen", "Giá đến không được âm.");
            if (giaTu.HasValue && giaDen.HasValue && giaTu.Value > giaDen.Value)
                ModelState.AddModelError("giaDen", "Giá đến phải lớn hơn hoặc bằng giá từ.");
            if (sapXep != "" && sapXep != "gia-tang" && sapXep != "gia-giam")
                ModelState.AddModelError("sapXep", "Vui lòng chọn cách sắp xếp hợp lệ.");
            if (trang < 1)
                ModelState.AddModelError("trang", "Số trang phải lớn hơn hoặc bằng 1.");
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            using (var db = new SPORTIXEntities())
            {
                db.Configuration.LazyLoadingEnabled = false;
                db.Configuration.ProxyCreationEnabled = false;

                var query = db.SanPhams.AsNoTracking().Where(x =>
                    x.DangBan && x.BienTheSanPhams.Any(bt => bt.DangBan));

                if (tuKhoa.Length > 0)
                    query = query.Where(x => x.TenSanPham.Contains(tuKhoa));
                if (loaiHang.HasValue)
                    query = query.Where(x => x.MaLoaiHang == loaiHang.Value);
                if (thuongHieu.HasValue)
                    query = query.Where(x => x.MaThuongHieu == thuongHieu.Value);

                var bangGia = query.Select(x => new
                {
                    x.MaSanPham,
                    x.TenSanPham,
                    x.MaLoaiHang,
                    TenLoaiHang = x.LoaiHang.TenLoaiHang,
                    x.MaThuongHieu,
                    TenThuongHieu = x.ThuongHieu.TenThuongHieu,
                    x.NgayTao,
                    x.NoiBat,
                    x.PhanTramGiam,
                    GiaGoc = x.BienTheSanPhams.Where(bt => bt.DangBan).Min(bt => bt.GiaBan),
                    GiaSauGiam = Math.Floor(
                        x.BienTheSanPhams.Where(bt => bt.DangBan).Min(bt => bt.GiaBan)
                        * (100 - x.PhanTramGiam) / 100m + 0.5m),
                    SoLuongTon = x.BienTheSanPhams.Where(bt => bt.DangBan)
                        .Sum(bt => (long)bt.SoLuongTon),
                    DuongDanAnh = x.HinhAnhSanPhams
                        .OrderByDescending(a => a.AnhDaiDien)
                        .ThenBy(a => a.ThuTu)
                        .ThenBy(a => a.MaHinhAnh)
                        .Select(a => a.DuongDanAnh).FirstOrDefault()
                });

                if (giaTu.HasValue)
                    bangGia = bangGia.Where(x => x.GiaSauGiam >= giaTu.Value);
                if (giaDen.HasValue)
                    bangGia = bangGia.Where(x => x.GiaSauGiam <= giaDen.Value);

                int tongSanPham = bangGia.Count();
                int tongTrang = Math.Max(1,
                    (int)Math.Ceiling(tongSanPham / (double)kichThuocTrang));
                trang = Math.Min(trang, tongTrang);

                var thuTu = sapXep == "gia-tang"
                    ? bangGia.OrderBy(x => x.GiaSauGiam)
                    : sapXep == "gia-giam"
                        ? bangGia.OrderByDescending(x => x.GiaSauGiam)
                        : bangGia.OrderByDescending(x => x.NgayTao);

                // Lọc và phân trang tại SQL Server; không trả entity EF trực tiếp.
                var danhSach = thuTu.ThenByDescending(x => x.MaSanPham)
                    .Skip((trang - 1) * kichThuocTrang)
                    .Take(kichThuocTrang).ToList();

                return Ok(new
                {
                    Trang = trang,
                    KichThuocTrang = kichThuocTrang,
                    TongSanPham = tongSanPham,
                    TongTrang = tongTrang,
                    SanPhams = danhSach
                });
            }
        }
    }
}
