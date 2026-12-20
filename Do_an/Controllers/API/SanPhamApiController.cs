using Do_an.Models;
using Do_an.Services;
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
                    ConHang = x.BienTheSanPhams.Any(bt =>
                        bt.DangBan && bt.SoLuongTon > 0),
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

                // Gắn điểm trung bình (chỉ tính đánh giá đang hiển thị) bằng 1 truy vấn.
                var diemSao = DanhGiaService.LayTomTatNhieu(
                    danhSach.Select(x => x.MaSanPham));

                var sanPhams = danhSach.Select(x =>
                {
                    TomTatDanhGia d;
                    diemSao.TryGetValue(x.MaSanPham, out d);

                    return new
                    {
                        x.MaSanPham,
                        x.TenSanPham,
                        x.MaLoaiHang,
                        x.TenLoaiHang,
                        x.MaThuongHieu,
                        x.TenThuongHieu,
                        x.NgayTao,
                        x.NoiBat,
                        x.PhanTramGiam,
                        x.GiaGoc,
                        x.GiaSauGiam,
                        x.ConHang,
                        x.DuongDanAnh,
                        DiemTrungBinh = d == null ? 0d : Math.Round(d.TrungBinh, 1),
                        SoDanhGia = d == null ? 0 : d.Tong
                    };
                }).ToList();

                return Ok(new
                {
                    Trang = trang,
                    KichThuocTrang = kichThuocTrang,
                    TongSanPham = tongSanPham,
                    TongTrang = tongTrang,
                    SanPhams = sanPhams
                });
            }
        }
        // Giữ nguyên điều kiện và dữ liệu của action MVC BienThe.
        // Route dùng query string để JS cũ chỉ cần đổi data-api trong view.
        [HttpGet]
        [Route("{id:int}/phanloai")]
        [Route("{id:int}/phanloai/{maBienThe:int}")]
        public IHttpActionResult PhanLoai(int id, int maBienThe)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            using (var db = new SPORTIXEntities())
            {
                var bienThe = db.BienTheSanPhams.AsNoTracking()
                    .Where(x => x.MaSanPham == id && x.MaBienThe == maBienThe
                        && x.DangBan && x.SanPham.DangBan)
                    .Select(x => new
                    {
                        x.MaBienThe,
                        x.MauSac,
                        x.KichThuoc,
                        x.GiaBan,
                        x.SoLuongTon,
                        x.SanPham.PhanTramGiam
                    }).SingleOrDefault();

                if (bienThe == null) return NotFound();
                return Ok(new
                {
                    bienThe.MaBienThe,
                    MauSac = QuyTacSanPham.ChuanHoa(bienThe.MauSac),
                    KichThuoc = QuyTacSanPham.ChuanHoa(bienThe.KichThuoc),
                    GiaGoc = bienThe.GiaBan,
                    GiaSauGiam = QuyTacSanPham.GiaSauGiam(
                        bienThe.GiaBan, bienThe.PhanTramGiam),
                    bienThe.SoLuongTon,
                    ConHang = bienThe.SoLuongTon > 0
                });
            }
        }

        [HttpGet]
        [Route("{id:int}")]
        public IHttpActionResult ChiTiet(int id)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            using (var db = new SPORTIXEntities())
            {
                // Cùng điều kiện với trang chi tiết MVC: sản phẩm phải đang bán.
                var sp = db.SanPhams.AsNoTracking()
                    .Include(x => x.HinhAnhSanPhams)
                    .Include(x => x.BienTheSanPhams)
                    .Include(x => x.ThuongHieu)
                    .SingleOrDefault(x => x.MaSanPham == id && x.DangBan);
                if (sp == null) return NotFound();

                // Chọn rõ trường trả về, tránh serialize quan hệ EF vòng lặp.
                return Ok(new
                {
                    sp.MaSanPham,
                    sp.TenSanPham,
                    sp.MoTa,
                    sp.MaLoaiHang,
                    sp.MaThuongHieu,
                    TenThuongHieu = sp.ThuongHieu == null
                        ? null : sp.ThuongHieu.TenThuongHieu,
                    sp.PhanTramGiam,
                    sp.NoiBat,
                    sp.NgayTao,
                    HinhAnhs = sp.HinhAnhSanPhams
                        .Where(x => !string.IsNullOrWhiteSpace(x.DuongDanAnh))
                        .OrderByDescending(x => x.AnhDaiDien)
                        .ThenBy(x => x.ThuTu).ThenBy(x => x.MaHinhAnh)
                        .Select(x => new
                        {
                            x.MaHinhAnh,
                            x.DuongDanAnh,
                            x.MoTaAnh,
                            x.AnhDaiDien,
                            x.ThuTu
                        }).ToList(),
                    PhanLoais = sp.BienTheSanPhams.Where(x => x.DangBan)
                        .OrderBy(x => x.MauSac).ThenBy(x => x.KichThuoc)
                        .Select(x => new
                        {
                            x.MaBienThe,
                            MauSac = QuyTacSanPham.ChuanHoa(x.MauSac),
                            KichThuoc = QuyTacSanPham.ChuanHoa(x.KichThuoc),
                            GiaGoc = x.GiaBan,
                            GiaSauGiam = QuyTacSanPham.GiaSauGiam(
                                x.GiaBan, sp.PhanTramGiam),
                            x.SoLuongTon,
                            ConHang = x.SoLuongTon > 0
                        }).ToList()
                });
            }
        }
    }
}
