using Do_an.Models;
using Hangfire;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;

namespace Do_an.Services
{
    public class CanhBaoTonKhoService
    {
        private class DongNguong
        {
            public int MaSanPham { get; set; }
            public int TonToiThieu { get; set; }
        }

        public static Dictionary<int, int> LayNguong(SPORTIXEntities db)
        {
            return db.Database
                .SqlQuery<DongNguong>("SELECT MaSanPham, TonToiThieu FROM dbo.SanPham")
                .ToDictionary(x => x.MaSanPham, x => x.TonToiThieu);
        }

        public static int LayTonToiThieu(int maSanPham)
        {
            using (var db = new SPORTIXEntities())
            {
                int nguong;
                return LayNguong(db).TryGetValue(maSanPham, out nguong) ? nguong : NguongSapHet;
            }
        }
        public const int NguongSapHet = 5;

        [DisableConcurrentExecution(60)]
        [AutomaticRetry(Attempts = 3)]
        public void KiemTra()
        {
            using (var db = new SPORTIXEntities())
            {
                var thoiDiem = Do_an.Services.DongHoHeThong.BayGio;

                var nguong = LayNguong(db);

                var phanLoaiCanNhap = db.BienTheSanPhams
                    .AsNoTracking()
                    .Where(x => x.DangBan && x.SanPham.DangBan)
                    .Select(x => new { x.MaBienThe, x.MaSanPham, x.SoLuongTon })
                    .ToList()
                    .Where(x => x.SoLuongTon == 0 || x.SoLuongTon <= nguong[x.MaSanPham])
                    .ToList();

                var canhBaos = db.CanhBaoTonKhoes
                    .ToDictionary(x => x.MaBienThe);

                var cacMaCanNhap = new HashSet<int>(
                    phanLoaiCanNhap.Select(x => x.MaBienThe));

                foreach (var phanLoai in phanLoaiCanNhap)
                {
                    CanhBaoTonKho canhBao;

                    if (!canhBaos.TryGetValue(
                        phanLoai.MaBienThe,
                        out canhBao))
                    {
                        canhBao = new CanhBaoTonKho
                        {
                            MaBienThe = phanLoai.MaBienThe
                        };

                        db.CanhBaoTonKhoes.Add(canhBao);

                        canhBaos.Add(
                            phanLoai.MaBienThe,
                            canhBao);
                    }

                    string mucDo = phanLoai.SoLuongTon == 0
                        ? "HetHang"
                        : "SapHet";

                    bool dotCanhBaoMoi =
                        !canhBao.DangCanhBao ||
                        canhBao.MucDo != mucDo;

                    bool coThayDoi =
                        dotCanhBaoMoi ||
                        canhBao.SoLuong != phanLoai.SoLuongTon;

                    if (!coThayDoi)
                    {
                        continue;
                    }

                    if (dotCanhBaoMoi)
                    {
                        canhBao.NgayPhatHien = thoiDiem;
                    }

                    canhBao.MucDo = mucDo;
                    canhBao.SoLuong = phanLoai.SoLuongTon;
                    canhBao.DangCanhBao = true;
                    canhBao.NgayCapNhat = thoiDiem;
                }

                foreach (var canhBao in canhBaos.Values)
                {
                    if (canhBao.DangCanhBao &&
                        !cacMaCanNhap.Contains(canhBao.MaBienThe))
                    {
                        canhBao.DangCanhBao = false;
                        canhBao.NgayCapNhat = thoiDiem;
                    }
                }

                db.SaveChanges();
            }
        }
    }
}