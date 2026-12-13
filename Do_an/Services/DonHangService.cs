
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Data.Entity;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Do_an.Models;

namespace Do_an.Services
{
    public enum KetQuaHuyDon
    {
        ThanhCong,
        KhongTimThay,
        KhongCoQuyen,
        KhongTheHuy,
        DaHuyTruocDo,
        ThieuThongTinHoanTien,
        ThongTinHoanTienKhongHopLe
    }

    public class DonHangService
    {
        public const int KichThuocTrang = 10;

        public const int SoPhutGiuHang = 5;

        // Job chạy mỗi phút. Mỗi đơn là một transaction riêng; không hủy COD/đơn đã trả tiền.
        public void HuyDonChuyenKhoanHetHan()
        {
            List<int> ids;
            using (var db = new SPORTIXEntities())
            {
                var moc = DongHoHeThong.BayGio.AddMinutes(-SoPhutGiuHang);
                ids = db.DonHangs.AsNoTracking()
                    .Where(d => d.TrangThai == TrangThaiDonHang.ChoXacNhan &&
                        d.ThanhToans.Any(t => t.PhuongThuc == TrangThaiThanhToan.PhuongThucChuyenKhoan &&
                            t.TrangThai == TrangThaiThanhToan.ChuaThanhToan && t.NgayTao <= moc))
                    .OrderBy(d => d.MaDonHang).Select(d => d.MaDonHang).Take(100).ToList();
            }
            foreach (int id in ids) HuyDonChuyenKhoanHetHan(id);
        }

        public void HuyDonChuyenKhoanHetHan(int maDonHang)
        {
            using (var db = new SPORTIXEntities())
            {
                var kn = (SqlConnection)db.Database.Connection;
                kn.Open();
                using (var gd = kn.BeginTransaction(IsolationLevel.Serializable))
                {
                    int? chuDon = null;
                    using (var lenh = TaoLenh(kn, gd,
                        @"SELECT MaTaiKhoan FROM dbo.DonHang WITH (UPDLOCK, HOLDLOCK)
                          WHERE MaDonHang = @ma"))
                    {
                        lenh.Parameters.Add("@ma", SqlDbType.Int).Value = maDonHang;
                        var value = lenh.ExecuteScalar();
                        if (value != null && value != DBNull.Value) chuDon = Convert.ToInt32(value);
                    }
                    if (!chuDon.HasValue) { gd.Rollback(); return; }
                    var kq = ThucHienHuy(kn, gd, maDonHang,
                        "Hết thời gian giữ hàng chờ chuyển khoản (5 phút).",
                        chuDon.Value, chuDon, null, null, null, true);
                    if (kq == KetQuaHuyDon.ThanhCong) gd.Commit();
                    else gd.Rollback();
                }
            }
        }

        // =========================================================
        // DANH SACH / CHI TIET
        // =========================================================

        public IQueryable<DonHang> TruyVan(
            SPORTIXEntities db,
            int? maTaiKhoan,
            string trangThai,
            string tuKhoa)
        {
            IQueryable<DonHang> q =
                db.DonHangs.AsNoTracking();

            if (maTaiKhoan.HasValue)
            {
                q = q.Where(x =>
                    x.MaTaiKhoan == maTaiKhoan.Value);
            }

            if (!string.IsNullOrEmpty(trangThai) &&
                TrangThaiDonHang.TatCa.Contains(trangThai))
            {
                q = q.Where(x =>
                    x.TrangThai == trangThai);
            }

            tuKhoa = (tuKhoa ?? "").Trim().TrimStart('#');

            int ma;

            if (tuKhoa.Length > 0 &&
                int.TryParse(tuKhoa, out ma))
            {
                q = q.Where(x =>
                    x.MaDonHang == ma);
            }
            else if (tuKhoa.Length > 0)
            {
                q = q.Where(x => false);
            }

            return q;
        }

        // =========================================================
        // CAP NHAT TRANG THAI DON HANG
        // =========================================================

        // Chuyen khoan:
        // Chi duoc xu ly khi SePay da xac nhan DaThanhToan.
        //
        // COD:
        // Duoc xu ly khi ChuaThanhToan hoac DaThanhToan.
        //
        // Su dung transaction SERIALIZABLE de tranh cap nhat dong thoi.
        public bool ChuyenBuocKeTiep(
            int maDonHang,
            string trangThaiHienTai,
            out string thongBao)
        {
            string tiepTheo =
                TrangThaiDonHang.TiepTheo(trangThaiHienTai);

            if (tiepTheo == null)
            {
                thongBao =
                    "Đơn hàng không thể chuyển sang bước tiếp theo.";

                return false;
            }

            using (var db = new SPORTIXEntities())
            {
                var ketNoi =
                    db.Database.Connection as SqlConnection;

                if (ketNoi == null)
                {
                    throw new InvalidOperationException(
                        "Không kết nối được SQL Server.");
                }

                ketNoi.Open();

                using (var giaoDich =
                    ketNoi.BeginTransaction(
                        IsolationLevel.Serializable))
                {
                    try
                    {
                        string trangThaiTrongDb = null;

                        // Khoa dong don hang.
                        using (var lenh = TaoLenh(
                            ketNoi,
                            giaoDich,
                            @"SELECT TrangThai
                              FROM dbo.DonHang
                                   WITH (UPDLOCK, HOLDLOCK)
                              WHERE MaDonHang = @ma"))
                        {
                            lenh.Parameters.Add(
                                "@ma",
                                SqlDbType.Int).Value = maDonHang;

                            object ketQua =
                                lenh.ExecuteScalar();

                            trangThaiTrongDb =
                                ketQua == null ||
                                ketQua == DBNull.Value
                                    ? null
                                    : Convert.ToString(ketQua);
                        }

                        if (trangThaiTrongDb == null)
                        {
                            giaoDich.Rollback();

                            thongBao =
                                "Không tìm thấy đơn hàng.";

                            return false;
                        }

                        if (!string.Equals(
                            trangThaiTrongDb,
                            trangThaiHienTai,
                            StringComparison.OrdinalIgnoreCase))
                        {
                            giaoDich.Rollback();

                            thongBao =
                                "Trạng thái đơn đã thay đổi. " +
                                "Vui lòng tải lại trang.";

                            return false;
                        }

                        string phuongThuc = null;
                        string trangThaiThanhToan = null;

                        // Lay trang thai thanh toan.
                        using (var lenh = TaoLenh(
                            ketNoi,
                            giaoDich,
                            @"SELECT TOP (1)
                                  PhuongThuc,
                                  TrangThai
                              FROM dbo.ThanhToan
                                   WITH (UPDLOCK, HOLDLOCK)
                              WHERE MaDonHang = @ma
                              ORDER BY MaThanhToan DESC"))
                        {
                            lenh.Parameters.Add(
                                "@ma",
                                SqlDbType.Int).Value = maDonHang;

                            using (var doc =
                                lenh.ExecuteReader())
                            {
                                if (doc.Read())
                                {
                                    phuongThuc =
                                        doc.IsDBNull(0)
                                            ? null
                                            : doc.GetString(0);

                                    trangThaiThanhToan =
                                        doc.IsDBNull(1)
                                            ? null
                                            : doc.GetString(1);
                                }
                            }
                        }

                        if (string.IsNullOrWhiteSpace(phuongThuc))
                        {
                            giaoDich.Rollback();

                            thongBao =
                                "Đơn hàng chưa có bản ghi thanh toán hợp lệ.";

                            return false;
                        }

                        bool laCod = string.Equals(
                            phuongThuc,
                            TrangThaiThanhToan.PhuongThucCod,
                            StringComparison.OrdinalIgnoreCase);

                        bool laChuyenKhoan = string.Equals(
                            phuongThuc,
                            TrangThaiThanhToan.PhuongThucChuyenKhoan,
                            StringComparison.OrdinalIgnoreCase);

                        // Chuyen khoan phai duoc SePay xac nhan.
                        if (laChuyenKhoan &&
                            !string.Equals(
                                trangThaiThanhToan,
                                TrangThaiThanhToan.DaThanhToan,
                                StringComparison.OrdinalIgnoreCase))
                        {
                            giaoDich.Rollback();

                            thongBao =
                                "Chưa thể xác nhận hoặc giao đơn chuyển khoản. " +
                                "Chỉ được xử lý tiếp sau khi SePay xác nhận đã nhận tiền.";

                            return false;
                        }

                        // COD duoc xu ly khi chua thu tien hoac da thu tien.
                        if (laCod &&
                            !string.Equals(
                                trangThaiThanhToan,
                                TrangThaiThanhToan.ChuaThanhToan,
                                StringComparison.OrdinalIgnoreCase) &&
                            !string.Equals(
                                trangThaiThanhToan,
                                TrangThaiThanhToan.DaThanhToan,
                                StringComparison.OrdinalIgnoreCase))
                        {
                            giaoDich.Rollback();

                            thongBao =
                                "Trạng thái thanh toán COD không hợp lệ để tiếp tục xử lý đơn.";

                            return false;
                        }

                        if (!laCod && !laChuyenKhoan)
                        {
                            giaoDich.Rollback();

                            thongBao =
                                "Phương thức thanh toán của đơn hàng không được hỗ trợ.";

                            return false;
                        }

                        // Cap nhat trang thai don hang.
                        using (var lenh = TaoLenh(
                            ketNoi,
                            giaoDich,
                            @"UPDATE dbo.DonHang
                              SET TrangThai = @moi,
                                  NgayCapNhat = DATEADD(HOUR, 7, SYSUTCDATETIME())
                              WHERE MaDonHang = @ma
                                AND TrangThai = @cu"))
                        {
                            lenh.Parameters.Add(
                                "@moi",
                                SqlDbType.VarChar,
                                20).Value = tiepTheo;

                            lenh.Parameters.Add(
                                "@ma",
                                SqlDbType.Int).Value = maDonHang;

                            lenh.Parameters.Add(
                                "@cu",
                                SqlDbType.VarChar,
                                20).Value = trangThaiHienTai;

                            if (lenh.ExecuteNonQuery() != 1)
                            {
                                giaoDich.Rollback();

                                thongBao =
                                    "Trạng thái đơn đã thay đổi. " +
                                    "Vui lòng tải lại trang.";

                                return false;
                            }
                        }

                        giaoDich.Commit();
                    }
                    catch
                    {
                        giaoDich.Rollback();
                        throw;
                    }
                }
            }

            thongBao =
                "Đã chuyển đơn #" + maDonHang +
                " sang \"" +
                TrangThaiDonHang.Ten(tiepTheo) + "\".";

            return true;
        }

        // =========================================================
        // XAC NHAN THU TIEN COD
        // =========================================================

        // Chi xac nhan thu tien COD khi don da giao.
        public bool XacNhanThuTienCod(
            int maDonHang,
            int maAdmin,
            out string thongBao)
        {
            using (var db = new SPORTIXEntities())
            {
                DonHang don =
                    db.DonHangs.FirstOrDefault(
                        x => x.MaDonHang == maDonHang);

                if (don == null)
                {
                    thongBao =
                        "Không tìm thấy đơn hàng.";

                    return false;
                }

                if (don.TrangThai != TrangThaiDonHang.DaGiao)
                {
                    thongBao =
                        "Chỉ xác nhận thu tiền COD khi đơn đã giao.";

                    return false;
                }

                ThanhToan tt =
                    db.ThanhToans.FirstOrDefault(
                        x =>
                            x.MaDonHang == maDonHang &&
                            x.PhuongThuc ==
                                TrangThaiThanhToan.PhuongThucCod &&
                            x.TrangThai ==
                                TrangThaiThanhToan.ChuaThanhToan);

                if (tt == null)
                {
                    thongBao =
                        "Đơn này không có khoản COD nào đang chờ thu tiền.";

                    return false;
                }

                tt.TrangThai =
                    TrangThaiThanhToan.DaThanhToan;

                tt.NgayThanhToan = Do_an.Services.DongHoHeThong.BayGio;

                tt.MaNguoiXacNhan = maAdmin;

                db.SaveChanges();
            }

            thongBao =
                "Đã xác nhận thu tiền COD cho đơn #" +
                maDonHang + ".";

            return true;
        }

        // =========================================================
        // CAP NHAT THONG TIN TAI KHOAN NHAN HOAN TIEN
        // =========================================================

        // Phuong thuc cu, giu lai de cac action hien tai khong bi loi bien dich.
        // Luong moi: khach nhap thong tin ngay trong yeu cau huy don.
        public bool CapNhatThongTinHoanTien(
            int maDonHang,
            string nganHang,
            string soTaiKhoan,
            string chuTaiKhoan,
            out string thongBao)
        {
            nganHang = (nganHang ?? "").Trim();
            soTaiKhoan = (soTaiKhoan ?? "").Trim();
            chuTaiKhoan = (chuTaiKhoan ?? "").Trim();

            if (string.IsNullOrWhiteSpace(nganHang) ||
                string.IsNullOrWhiteSpace(soTaiKhoan) ||
                string.IsNullOrWhiteSpace(chuTaiKhoan))
            {
                thongBao =
                    "Vui lòng nhập đầy đủ thông tin tài khoản nhận hoàn tiền.";

                return false;
            }

            if (nganHang.Length > 100 ||
                soTaiKhoan.Length > 50 ||
                chuTaiKhoan.Length > 150)
            {
                thongBao =
                    "Thông tin tài khoản vượt quá độ dài cho phép.";

                return false;
            }

            using (var db = new SPORTIXEntities())
            {
                DonHang donHang =
                    db.DonHangs.FirstOrDefault(
                        x => x.MaDonHang == maDonHang);

                if (donHang == null)
                {
                    thongBao =
                        "Không tìm thấy đơn hàng.";

                    return false;
                }

                if (donHang.TrangThai != TrangThaiDonHang.DaHuy)
                {
                    thongBao =
                        "Chỉ lưu thông tin hoàn tiền cho đơn đã hủy.";

                    return false;
                }

                ThanhToan thanhToan =
                    db.ThanhToans.FirstOrDefault(
                        x =>
                            x.MaDonHang == maDonHang &&
                            x.TrangThai ==
                                TrangThaiThanhToan.ChoHoanTien);

                if (thanhToan == null)
                {
                    thongBao =
                        "Đơn hàng không có khoản thanh toán đang chờ hoàn tiền.";

                    return false;
                }

                thanhToan.NganHangHoanTien = nganHang;
                thanhToan.SoTaiKhoanHoanTien = soTaiKhoan;
                thanhToan.ChuTaiKhoanHoanTien = chuTaiKhoan;

                db.SaveChanges();
            }

            thongBao =
                "Đã lưu thông tin tài khoản nhận hoàn tiền.";

            return true;
        }

        // =========================================================
        // XAC NHAN HOAN TIEN THUC TE
        // =========================================================

        // Chi chuyen sang DaHoanTien khi:
        // 1. Don hang da huy.
        // 2. Thanh toan dang ChoHoanTien.
        // 3. Da co day du thong tin ngan hang nhan hoan tien.
        // 4. Admin cung cap ma giao dich hoan tien thuc te.
        //
        // Ham nay KHONG tu dong chuyen tien.
        public bool XacNhanHoanTien(
            int maDonHang,
            int maAdmin,
            string maGiaoDichHoanTien,
            out string thongBao)
        {
            maGiaoDichHoanTien =
                (maGiaoDichHoanTien ?? "").Trim();

            if (maGiaoDichHoanTien.Length == 0)
            {
                thongBao =
                    "Vui lòng nhập mã tham chiếu giao dịch hoàn tiền thực tế.";

                return false;
            }

            if (maGiaoDichHoanTien.Length > 100)
            {
                thongBao =
                    "Mã giao dịch hoàn tiền không được vượt quá 100 ký tự.";

                return false;
            }

            string ghiChuHoanTien =
                "Đã hoàn tiền thực tế. Mã giao dịch hoàn tiền: " +
                maGiaoDichHoanTien;

            using (var db = new SPORTIXEntities())
            {
                var ketNoi =
                    db.Database.Connection as SqlConnection;

                if (ketNoi == null)
                {
                    throw new InvalidOperationException(
                        "Không kết nối được SQL Server.");
                }

                ketNoi.Open();

                using (var giaoDich =
                    ketNoi.BeginTransaction(
                        IsolationLevel.Serializable))
                {
                    try
                    {
                        int? maThanhToan = null;
                        string trangThaiDon = null;
                        int doDaiGhiChu = 0;
                        bool daCoThongTinNganHang = false;

                        // Khoa dong thanh toan va don hang.
                        using (var lenh = TaoLenh(
                            ketNoi,
                            giaoDich,
                            @"SELECT TOP (1)
                                  tt.MaThanhToan,
                                  dh.TrangThai,
                                  LEN(ISNULL(tt.GhiChu, N'')),
                                  CASE
                                      WHEN NULLIF(
                                          LTRIM(RTRIM(tt.NganHangHoanTien)),
                                          N''
                                      ) IS NOT NULL
                                       AND NULLIF(
                                          LTRIM(RTRIM(tt.SoTaiKhoanHoanTien)),
                                          ''
                                      ) IS NOT NULL
                                       AND NULLIF(
                                          LTRIM(RTRIM(tt.ChuTaiKhoanHoanTien)),
                                          N''
                                      ) IS NOT NULL
                                      THEN 1
                                      ELSE 0
                                  END
                              FROM dbo.ThanhToan AS tt
                                   WITH (UPDLOCK, HOLDLOCK)
                              INNER JOIN dbo.DonHang AS dh
                                   WITH (UPDLOCK, HOLDLOCK)
                                  ON dh.MaDonHang = tt.MaDonHang
                              WHERE tt.MaDonHang = @maDonHang
                                AND tt.TrangThai = @choHoanTien
                              ORDER BY tt.MaThanhToan DESC"))
                        {
                            lenh.Parameters.Add(
                                "@maDonHang",
                                SqlDbType.Int).Value = maDonHang;

                            lenh.Parameters.Add(
                                "@choHoanTien",
                                SqlDbType.VarChar,
                                20).Value =
                                    TrangThaiThanhToan.ChoHoanTien;

                            using (var doc =
                                lenh.ExecuteReader())
                            {
                                if (doc.Read())
                                {
                                    maThanhToan =
                                        doc.GetInt32(0);

                                    trangThaiDon =
                                        doc.IsDBNull(1)
                                            ? null
                                            : doc.GetString(1);

                                    doDaiGhiChu =
                                        doc.IsDBNull(2)
                                            ? 0
                                            : doc.GetInt32(2);

                                    daCoThongTinNganHang =
                                        !doc.IsDBNull(3) &&
                                        doc.GetInt32(3) == 1;
                                }
                            }
                        }

                        if (!maThanhToan.HasValue)
                        {
                            giaoDich.Rollback();

                            thongBao =
                                "Không tìm thấy khoản thanh toán đang chờ hoàn tiền.";

                            return false;
                        }

                        if (!string.Equals(
                            trangThaiDon,
                            TrangThaiDonHang.DaHuy,
                            StringComparison.OrdinalIgnoreCase))
                        {
                            giaoDich.Rollback();

                            thongBao =
                                "Chỉ hoàn tiền cho khoản thanh toán thuộc đơn đã hủy.";

                            return false;
                        }

                        if (!daCoThongTinNganHang)
                        {
                            giaoDich.Rollback();

                            thongBao =
                                "Vui lòng lưu đầy đủ ngân hàng, số tài khoản " +
                                "và tên chủ tài khoản trước khi xác nhận hoàn tiền.";

                            return false;
                        }

                        // Bao dam khong ghi de metadata SePay trong GhiChu.
                        int doDaiThem =
                            ghiChuHoanTien.Length +
                            (doDaiGhiChu > 0 ? 3 : 0);

                        if (doDaiGhiChu + doDaiThem > 1000)
                        {
                            giaoDich.Rollback();

                            thongBao =
                                "Ghi chú thanh toán không còn đủ chỗ lưu mã hoàn tiền. " +
                                "Chưa thay đổi trạng thái thanh toán.";

                            return false;
                        }

                        // Cap nhat trang thai sau khi da kiem tra.
                        using (var lenh = TaoLenh(
                            ketNoi,
                            giaoDich,
                            @"UPDATE dbo.ThanhToan
                              SET TrangThai = @daHoanTien,
                                  NgayHoanTien = DATEADD(HOUR, 7, SYSUTCDATETIME()),
                                  MaNguoiXacNhan = @maAdmin,
                                  GhiChu = CASE
                                      WHEN ISNULL(GhiChu, N'') = N''
                                          THEN @ghiChu
                                      ELSE GhiChu + N' | ' + @ghiChu
                                  END
                              WHERE MaThanhToan = @maThanhToan
                                AND TrangThai = @choHoanTien"))
                        {
                            lenh.Parameters.Add(
                                "@daHoanTien",
                                SqlDbType.VarChar,
                                20).Value =
                                    TrangThaiThanhToan.DaHoanTien;

                            lenh.Parameters.Add(
                                "@maAdmin",
                                SqlDbType.Int).Value = maAdmin;

                            lenh.Parameters.Add(
                                "@ghiChu",
                                SqlDbType.NVarChar,
                                200).Value = ghiChuHoanTien;

                            lenh.Parameters.Add(
                                "@maThanhToan",
                                SqlDbType.Int).Value =
                                    maThanhToan.Value;

                            lenh.Parameters.Add(
                                "@choHoanTien",
                                SqlDbType.VarChar,
                                20).Value =
                                    TrangThaiThanhToan.ChoHoanTien;

                            if (lenh.ExecuteNonQuery() != 1)
                            {
                                giaoDich.Rollback();

                                thongBao =
                                    "Khoản thanh toán đã thay đổi. " +
                                    "Vui lòng tải lại trang.";

                                return false;
                            }
                        }

                        giaoDich.Commit();
                    }
                    catch
                    {
                        giaoDich.Rollback();
                        throw;
                    }
                }
            }

            thongBao =
                "Đã ghi nhận hoàn tiền thực tế cho đơn #" +
                maDonHang + ".";

            return true;
        }

        // =========================================================
        // HUY DON - CHI KHACH HANG SO HUU DON MOI DUOC HUY
        // =========================================================

        // Chi khach hang so huu don moi duoc huy.
        //
        // Neu la ChuyenKhoan + DaThanhToan:
        // - Bat buoc nhap du 3 thong tin nhan hoan tien.
        // - Luu thong tin vao ThanhToan.
        // - Chuyen TrangThai thanh toan sang ChoHoanTien.
        //
        // Neu la ChuyenKhoan + ChuaThanhToan hoac COD:
        // - Khong bat buoc nhap thong tin hoan tien.
        //
        // Tat ca thay doi nam trong mot transaction SERIALIZABLE.
        public KetQuaHuyDon HuyDon(
            int maDonHang,
            string lyDo,
            int maNguoiThucHien,
            int? maTaiKhoanSoHuu,
            string nganHangHoanTien = null,
            string soTaiKhoanHoanTien = null,
            string chuTaiKhoanHoanTien = null)
        {
            // Khong cho Admin hoac nguoi khong co tai khoan so huu huy don.
            if (!maTaiKhoanSoHuu.HasValue)
            {
                return KetQuaHuyDon.KhongCoQuyen;
            }

            // Nguoi thuc hien phai dung la tai khoan so huu don.
            if (maNguoiThucHien != maTaiKhoanSoHuu.Value)
            {
                return KetQuaHuyDon.KhongCoQuyen;
            }

            lyDo = (lyDo ?? "").Trim();

            if (lyDo.Length == 0)
            {
                lyDo = "Không nêu lý do";
            }

            if (lyDo.Length > 500)
            {
                lyDo = lyDo.Substring(0, 500);
            }

            nganHangHoanTien =
                (nganHangHoanTien ?? "").Trim();

            soTaiKhoanHoanTien =
                (soTaiKhoanHoanTien ?? "").Trim();

            chuTaiKhoanHoanTien =
                (chuTaiKhoanHoanTien ?? "").Trim();

            using (var db = new SPORTIXEntities())
            {
                var ketNoi =
                    db.Database.Connection as SqlConnection;

                if (ketNoi == null)
                {
                    throw new InvalidOperationException(
                        "Không kết nối được SQL Server.");
                }

                ketNoi.Open();

                using (var giaoDich =
                    ketNoi.BeginTransaction(
                        IsolationLevel.Serializable))
                {
                    try
                    {
                        KetQuaHuyDon ketQua = ThucHienHuy(
                            ketNoi,
                            giaoDich,
                            maDonHang,
                            lyDo,
                            maNguoiThucHien,
                            maTaiKhoanSoHuu,
                            nganHangHoanTien,
                            soTaiKhoanHoanTien,
                            chuTaiKhoanHoanTien
                        );

                        if (ketQua == KetQuaHuyDon.ThanhCong)
                        {
                            giaoDich.Commit();
                        }
                        else
                        {
                            giaoDich.Rollback();
                        }

                        return ketQua;
                    }
                    catch
                    {
                        giaoDich.Rollback();
                        throw;
                    }
                }
            }
        }

        private static KetQuaHuyDon ThucHienHuy(
            SqlConnection kn,
            SqlTransaction gd,
            int maDonHang,
            string lyDo,
            int maNguoiThucHien,
            int? maTaiKhoanSoHuu,
            string nganHangHoanTien,
            string soTaiKhoanHoanTien,
            string chuTaiKhoanHoanTien,
            bool chiHuyHetHan = false)
        {
            int maChuDon;
            string trangThai;
            int? maGiamGia;

            // Khoa dong don hang.
            using (var lenh = TaoLenh(
                kn,
                gd,
                @"SELECT MaTaiKhoan, TrangThai, MaGiamGia
                  FROM dbo.DonHang WITH (UPDLOCK, HOLDLOCK)
                  WHERE MaDonHang = @ma"))
            {
                lenh.Parameters.Add(
                    "@ma",
                    SqlDbType.Int).Value = maDonHang;

                using (var rd = lenh.ExecuteReader())
                {
                    if (!rd.Read())
                    {
                        return KetQuaHuyDon.KhongTimThay;
                    }

                    maChuDon = rd.GetInt32(0);
                    trangThai = rd.GetString(1);

                    maGiamGia = rd.IsDBNull(2)
                        ? (int?)null
                        : rd.GetInt32(2);
                }
            }

            // Kiem tra quyen so huu.
            if (!maTaiKhoanSoHuu.HasValue ||
                maTaiKhoanSoHuu.Value != maChuDon ||
                maNguoiThucHien != maChuDon)
            {
                return KetQuaHuyDon.KhongCoQuyen;
            }

            // Da huy truoc do.
            if (trangThai == TrangThaiDonHang.DaHuy)
            {
                return KetQuaHuyDon.DaHuyTruocDo;
            }

            // Khach chi duoc huy khi don dang ChoXacNhan.
            if (trangThai != TrangThaiDonHang.ChoXacNhan)
            {
                return KetQuaHuyDon.KhongTheHuy;
            }

            // Khoa va doc trang thai thanh toan truoc khi huy.
            // Can truy van trong transaction de khong tin du lieu tu trinh duyet.
            string phuongThucThanhToan = null;
            string trangThaiThanhToan = null;

            using (var lenh = TaoLenh(
                kn,
                gd,
                @"SELECT TOP (1)
                      PhuongThuc,
                      TrangThai
                  FROM dbo.ThanhToan WITH (UPDLOCK, HOLDLOCK)
                  WHERE MaDonHang = @ma
                  ORDER BY MaThanhToan DESC"))
            {
                lenh.Parameters.Add(
                    "@ma",
                    SqlDbType.Int).Value = maDonHang;

                using (var rd = lenh.ExecuteReader())
                {
                    if (rd.Read())
                    {
                        phuongThucThanhToan =
                            rd.IsDBNull(0)
                                ? null
                                : rd.GetString(0);

                        trangThaiThanhToan =
                            rd.IsDBNull(1)
                                ? null
                                : rd.GetString(1);
                    }
                }
            }

            if (chiHuyHetHan)
            {
                // Recheck dưới khóa: đối soát đã ghi nhận tiền thì không được hủy/hoàn kho.
                if (phuongThucThanhToan != TrangThaiThanhToan.PhuongThucChuyenKhoan ||
                    trangThaiThanhToan != TrangThaiThanhToan.ChuaThanhToan)
                    return KetQuaHuyDon.KhongTheHuy;
                using (var lenh = TaoLenh(kn, gd,
                    @"SELECT COUNT(*) FROM dbo.ThanhToan
                      WHERE MaDonHang = @ma AND PhuongThuc = 'ChuyenKhoan'
                        AND TrangThai = 'ChuaThanhToan' AND NgayTao <= @moc"))
                {
                    lenh.Parameters.Add("@ma", SqlDbType.Int).Value = maDonHang;
                    lenh.Parameters.Add("@moc", SqlDbType.DateTime2).Value =
                        DongHoHeThong.BayGio.AddMinutes(-SoPhutGiuHang);
                    if (Convert.ToInt32(lenh.ExecuteScalar()) != 1)
                        return KetQuaHuyDon.KhongTheHuy;
                }
            }

            bool laChuyenKhoanDaThanhToan =
                string.Equals(
                    phuongThucThanhToan,
                    TrangThaiThanhToan.PhuongThucChuyenKhoan,
                    StringComparison.OrdinalIgnoreCase
                ) &&
                string.Equals(
                    trangThaiThanhToan,
                    TrangThaiThanhToan.DaThanhToan,
                    StringComparison.OrdinalIgnoreCase
                );

            // Chi don chuyen khoan da duoc SePay xac nhan nhan tien
            // moi bat buoc cung cap thong tin nhan hoan tien.
            if (laChuyenKhoanDaThanhToan)
            {
                if (string.IsNullOrWhiteSpace(nganHangHoanTien) ||
                    string.IsNullOrWhiteSpace(soTaiKhoanHoanTien) ||
                    string.IsNullOrWhiteSpace(chuTaiKhoanHoanTien))
                {
                    return KetQuaHuyDon.ThieuThongTinHoanTien;
                }

                if (nganHangHoanTien.Length > 100 ||
                    soTaiKhoanHoanTien.Length > 50 ||
                    chuTaiKhoanHoanTien.Length > 150)
                {
                    return KetQuaHuyDon.ThongTinHoanTienKhongHopLe;
                }
            }

            // 1-2. Cap nhat trang thai va ly do huy.
            using (var lenh = TaoLenh(
                kn,
                gd,
                @"UPDATE dbo.DonHang
                  SET TrangThai = @tt,
                      LyDoHuy = @lydo,
                      NgayCapNhat = DATEADD(HOUR, 7, SYSUTCDATETIME())
                  WHERE MaDonHang = @ma
                    AND TrangThai = @trangThaiCu"))
            {
                lenh.Parameters.Add(
                    "@tt",
                    SqlDbType.VarChar,
                    20).Value = TrangThaiDonHang.DaHuy;

                lenh.Parameters.Add(
                    "@lydo",
                    SqlDbType.NVarChar,
                    500).Value = lyDo;

                lenh.Parameters.Add(
                    "@ma",
                    SqlDbType.Int).Value = maDonHang;

                lenh.Parameters.Add(
                    "@trangThaiCu",
                    SqlDbType.VarChar,
                    20).Value = trangThai;

                if (lenh.ExecuteNonQuery() != 1)
                {
                    throw new InvalidOperationException(
                        "Không thể cập nhật trạng thái hủy đơn.");
                }
            }

            // 3. Hoan ton kho theo tung bien the.
            // Gop so luong theo MaBienThe.
            var dong = new List<Tuple<int, int>>();

            using (var lenh = TaoLenh(
                kn,
                gd,
                @"SELECT MaBienThe, SUM(SoLuong)
                  FROM dbo.ChiTietDonHang
                  WHERE MaDonHang = @ma
                  GROUP BY MaBienThe
                  ORDER BY MaBienThe"))
            {
                lenh.Parameters.Add(
                    "@ma",
                    SqlDbType.Int).Value = maDonHang;

                using (var rd = lenh.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        dong.Add(
                            Tuple.Create(
                                rd.GetInt32(0),
                                rd.GetInt32(1)
                            )
                        );
                    }
                }
            }

            foreach (var d in dong)
            {
                int tonTruoc;

                // Khoa bien the de tranh cap nhat ton kho dong thoi.
                using (var lenh = TaoLenh(
                    kn,
                    gd,
                    @"SELECT SoLuongTon
                      FROM dbo.BienTheSanPham
                           WITH (UPDLOCK, HOLDLOCK)
                      WHERE MaBienThe = @bt"))
                {
                    lenh.Parameters.Add(
                        "@bt",
                        SqlDbType.Int).Value = d.Item1;

                    object ketQua =
                        lenh.ExecuteScalar();

                    if (ketQua == null ||
                        ketQua == DBNull.Value)
                    {
                        throw new InvalidOperationException(
                            "Không tìm thấy biến thể #" +
                            d.Item1 +
                            " để hoàn tồn kho.");
                    }

                    tonTruoc = Convert.ToInt32(ketQua);
                }

                using (var lenh = TaoLenh(
                    kn,
                    gd,
                    @"UPDATE dbo.BienTheSanPham
                      SET SoLuongTon = SoLuongTon + @sl
                      WHERE MaBienThe = @bt;

                      INSERT INTO dbo.LichSuTonKho
                      (
                          YeuCauId,
                          MaBienThe,
                          MaTaiKhoan,
                          SoLuongThem,
                          TonTruoc,
                          TonSau,
                          LyDo,
                          NgayTao
                      )
                      VALUES
                      (
                          @yc,
                          @bt,
                          @tk,
                          @sl,
                          @truoc,
                          @truoc + @sl,
                          @lydo,
                          DATEADD(HOUR, 7, SYSUTCDATETIME())
                      );"))
                {
                    lenh.Parameters.Add(
                        "@sl",
                        SqlDbType.Int).Value = d.Item2;

                    lenh.Parameters.Add(
                        "@bt",
                        SqlDbType.Int).Value = d.Item1;

                    lenh.Parameters.Add(
                        "@yc",
                        SqlDbType.UniqueIdentifier).Value =
                            YeuCauHoanKho(maDonHang, d.Item1);

                    lenh.Parameters.Add(
                        "@tk",
                        SqlDbType.Int).Value = maNguoiThucHien;

                    lenh.Parameters.Add(
                        "@truoc",
                        SqlDbType.Int).Value = tonTruoc;

                    lenh.Parameters.Add(
                        "@lydo",
                        SqlDbType.NVarChar,
                        500).Value =
                            "Hoàn tồn do hủy đơn #" + maDonHang;

                    lenh.ExecuteNonQuery();
                }
            }

            // 4. Tra lai mot luot dung ma giam gia.
            if (maGiamGia.HasValue)
            {
                using (var lenh = TaoLenh(
                    kn,
                    gd,
                    @"UPDATE dbo.MaGiamGia
                      SET SoLuotDaDung = SoLuotDaDung - 1
                      WHERE MaGiamGia = @mg
                        AND SoLuotDaDung > 0"))
                {
                    lenh.Parameters.Add(
                        "@mg",
                        SqlDbType.Int).Value = maGiamGia.Value;

                    lenh.ExecuteNonQuery();
                }
            }

            // 5. Chi chuyen thanh ChoHoanTien neu chuyen khoan da nhan tien.
            // Luu thong tin tai khoan nhan hoan trong cung transaction.
            //
            // Khong sua GhiChu tai day vi GhiChu dang duoc dung de luu
            // metadata QR/VA cua SePay.
            if (laChuyenKhoanDaThanhToan)
            {
                using (var lenh = TaoLenh(
                    kn,
                    gd,
                    @"UPDATE dbo.ThanhToan
                      SET TrangThai = @moi,
                          NgayHoanTien = NULL,
                          NganHangHoanTien = @nganHang,
                          SoTaiKhoanHoanTien = @soTaiKhoan,
                          ChuTaiKhoanHoanTien = @chuTaiKhoan
                      WHERE MaDonHang = @ma
                        AND PhuongThuc = @phuongThuc
                        AND TrangThai = @cu"))
                {
                    lenh.Parameters.Add(
                        "@moi",
                        SqlDbType.VarChar,
                        20).Value =
                            TrangThaiThanhToan.ChoHoanTien;

                    lenh.Parameters.Add(
                        "@nganHang",
                        SqlDbType.NVarChar,
                        100).Value = nganHangHoanTien;

                    lenh.Parameters.Add(
                        "@soTaiKhoan",
                        SqlDbType.VarChar,
                        50).Value = soTaiKhoanHoanTien;

                    lenh.Parameters.Add(
                        "@chuTaiKhoan",
                        SqlDbType.NVarChar,
                        150).Value = chuTaiKhoanHoanTien;

                    lenh.Parameters.Add(
                        "@ma",
                        SqlDbType.Int).Value = maDonHang;

                    lenh.Parameters.Add(
                        "@phuongThuc",
                        SqlDbType.VarChar,
                        20).Value =
                            TrangThaiThanhToan.PhuongThucChuyenKhoan;

                    lenh.Parameters.Add(
                        "@cu",
                        SqlDbType.VarChar,
                        20).Value =
                            TrangThaiThanhToan.DaThanhToan;

                    if (lenh.ExecuteNonQuery() != 1)
                    {
                        throw new InvalidOperationException(
                            "Không thể cập nhật trạng thái chờ hoàn tiền. " +
                            "Toàn bộ thao tác hủy đơn đã được hoàn tác.");
                    }
                }
            }

            return KetQuaHuyDon.ThanhCong;
        }

        // =========================================================
        // SQL COMMAND DUNG CHUNG
        // =========================================================

        private static SqlCommand TaoLenh(
            SqlConnection kn,
            SqlTransaction gd,
            string sql)
        {
            var lenh = kn.CreateCommand();

            lenh.Transaction = gd;
            lenh.CommandText = sql;

            return lenh;
        }

        // Guid xac dinh theo (don hang, bien the).
        // Neu chay lai, YeuCauId trung se ngan cong ton kho hai lan.
        private static Guid YeuCauHoanKho(
            int maDonHang,
            int maBienThe)
        {
            using (var md5 = MD5.Create())
            {
                byte[] h = md5.ComputeHash(
                    Encoding.UTF8.GetBytes(
                        "huy-don:" +
                        maDonHang +
                        ":" +
                        maBienThe
                    )
                );

                return new Guid(h);
            }
        }
    }
}
