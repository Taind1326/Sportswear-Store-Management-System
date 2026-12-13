using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.EntityClient;
using System.Data.SqlClient;
using System.Runtime.Caching;
using System.Linq;

namespace Do_an.Services
{
    // Người đang dùng chat, lấy từ token (không dùng Session vì SignalR không có Session).
    public class ChatNguoiDung
    {
        public int Ma { get; set; }
        public bool LaAdmin { get; set; }
        public string PhienId { get; set; }
    }

    // Token ngắn hạn để mở kết nối SignalR. Cấp từ ChatTrucTiepController.Token
    // sau khi đã kiểm tra đăng nhập bằng Session (cùng cách ThongBaoService đang làm).
    public static class ChatTokenService
    {
        private static readonly MemoryCache boNho =
            new MemoryCache("sportix-chat-token");

        public static string Tao(int ma, bool laAdmin, string phienId)
        {
            string token = Guid.NewGuid().ToString("N");

            boNho.Set(
                token,
                new ChatNguoiDung { Ma = ma, LaAdmin = laAdmin, PhienId = phienId },
                new CacheItemPolicy { SlidingExpiration = TimeSpan.FromHours(12) });

            return token;
        }

        public static void ThuHoiTaiKhoan(int ma)
        {
            foreach (var token in boNho.Where(x => ((ChatNguoiDung)x.Value).Ma == ma)
                .Select(x => x.Key).ToList()) boNho.Remove(token);
        }

        public static void ThuHoi(string phienId)
        {
            var cacToken = boNho
                .Where(x => ((ChatNguoiDung)x.Value).PhienId == phienId)
                .Select(x => x.Key)
                .ToList();

            foreach (string token in cacToken) boNho.Remove(token);
        }

        public static ChatNguoiDung Lay(string token)
        {
            if (string.IsNullOrEmpty(token)) return null;
            return boNho.Get(token) as ChatNguoiDung;
        }
    }

    public class TaiKhoanChat
    {
        public int Ma { get; set; }
        public string HoTen { get; set; }
        public string VaiTro { get; set; }
        public bool HoatDong { get; set; }
    }

    public class TinNhanChatDto
    {
        public long MaTinNhan { get; set; }
        public int MaKhachHang { get; set; }
        public bool LaAdminGui { get; set; }
        public string NoiDung { get; set; }
        public DateTime NgayGui { get; set; }
        public string TenKhach { get; set; }

        // Dạng gửi xuống trình duyệt (tên thuộc tính viết thường đầu, khớp với JS).
        public object ThanhJs()
        {
            return new
            {
                ma = MaTinNhan,
                maKhachHang = MaKhachHang,
                tuAdmin = LaAdminGui,
                noiDung = NoiDung,
                gio = NgayGui.ToString("HH:mm"),
                ngay = NgayGui.ToString("dd/MM/yyyy"),
                tenKhach = TenKhach
            };
        }
    }

    public class CuocTroChuyenDto
    {
        public int MaKhachHang { get; set; }
        public string HoTen { get; set; }
        public string Email { get; set; }
        public string TinCuoi { get; set; }
        public DateTime NgayTinCuoi { get; set; }
        public int SoChuaDoc { get; set; }

        public object ThanhJs()
        {
            string gio = NgayTinCuoi.Date == Do_an.Services.DongHoHeThong.HomNay
                ? NgayTinCuoi.ToString("HH:mm")
                : NgayTinCuoi.ToString("dd/MM");

            string xem = TinCuoi ?? "";
            if (xem.Length > 60) xem = xem.Substring(0, 60) + "...";

            return new
            {
                maKhachHang = MaKhachHang,
                hoTen = HoTen,
                email = Email,
                tinCuoi = xem,
                gio = gio,
                soChuaDoc = SoChuaDoc
            };
        }
    }

    // Truy cập dữ liệu bằng ADO.NET thuần để KHÔNG phải sửa SPORTIX.edmx khi thêm bảng mới.
    public static class ChatService
    {
        public const int SoTinToiDa = 1000;

        private static SqlConnection MoKetNoi()
        {
            ConnectionStringSettings cauHinh =
                ConfigurationManager.ConnectionStrings["SPORTIXEntities"];

            if (cauHinh == null)
            {
                throw new ConfigurationErrorsException(
                    "Không tìm thấy kết nối SPORTIXEntities.");
            }

            string chuoi = new EntityConnectionStringBuilder(
                cauHinh.ConnectionString).ProviderConnectionString;

            var kn = new SqlConnection(chuoi);
            kn.Open();
            return kn;
        }

        public static TaiKhoanChat LayTaiKhoan(int ma)
        {
            using (SqlConnection kn = MoKetNoi())
            using (var lenh = new SqlCommand(
                "SELECT MaTaiKhoan, HoTen, VaiTro, HoatDong " +
                "FROM dbo.TaiKhoan WHERE MaTaiKhoan = @ma", kn))
            {
                lenh.Parameters.AddWithValue("@ma", ma);

                using (SqlDataReader r = lenh.ExecuteReader())
                {
                    if (!r.Read()) return null;

                    return new TaiKhoanChat
                    {
                        Ma = r.GetInt32(0),
                        HoTen = r.GetString(1),
                        VaiTro = r.GetString(2),
                        HoatDong = r.GetBoolean(3)
                    };
                }
            }
        }

        public static bool CoCuocTroChuyen(int maKhachHang)
        {
            using (SqlConnection kn = MoKetNoi())
            using (var lenh = new SqlCommand(
                "SELECT 1 FROM dbo.CuocTroChuyen WHERE MaKhachHang = @kh", kn))
            {
                lenh.Parameters.AddWithValue("@kh", maKhachHang);
                return lenh.ExecuteScalar() != null;
            }
        }

        // Lưu tin nhắn. Tự tạo cuộc trò chuyện nếu khách nhắn lần đầu.
        // UPDLOCK + HOLDLOCK để 2 tin đầu tiên gửi cùng lúc không tạo trùng cuộc trò chuyện.
        public static TinNhanChatDto LuuTinNhan(
            int maKhachHang, int maNguoiGui, bool laAdminGui, string noiDung)
        {
            const string sql = @"
SET XACT_ABORT ON;
BEGIN TRAN;

DECLARE @cuoc INT;
SELECT @cuoc = MaCuocTroChuyen
FROM dbo.CuocTroChuyen WITH (UPDLOCK, HOLDLOCK)
WHERE MaKhachHang = @kh;

IF @cuoc IS NULL
BEGIN
    INSERT INTO dbo.CuocTroChuyen (MaKhachHang) VALUES (@kh);
    SET @cuoc = SCOPE_IDENTITY();
END;

DECLARE @bayGio DATETIME2 = DATEADD(HOUR, 7, SYSUTCDATETIME());

INSERT INTO dbo.TinNhanChat
    (MaCuocTroChuyen, MaNguoiGui, LaAdminGui, NoiDung, NgayGui)
VALUES
    (@cuoc, @gui, @admin, @noiDung, @bayGio);

DECLARE @ma BIGINT = SCOPE_IDENTITY();

UPDATE dbo.CuocTroChuyen
SET NgayTinNhanCuoi = @bayGio
WHERE MaCuocTroChuyen = @cuoc;

COMMIT;

SELECT @ma AS MaTinNhan,
       @bayGio AS NgayGui,
       (SELECT HoTen FROM dbo.TaiKhoan WHERE MaTaiKhoan = @kh) AS TenKhach;";

            using (SqlConnection kn = MoKetNoi())
            using (var lenh = new SqlCommand(sql, kn))
            {
                lenh.Parameters.AddWithValue("@kh", maKhachHang);
                lenh.Parameters.AddWithValue("@gui", maNguoiGui);
                lenh.Parameters.AddWithValue("@admin", laAdminGui);
                lenh.Parameters.Add("@noiDung",
                    System.Data.SqlDbType.NVarChar, SoTinToiDa).Value = noiDung;

                using (SqlDataReader r = lenh.ExecuteReader())
                {
                    r.Read();

                    return new TinNhanChatDto
                    {
                        MaTinNhan = r.GetInt64(0),
                        NgayGui = r.GetDateTime(1),
                        TenKhach = r.IsDBNull(2) ? "" : r.GetString(2),
                        MaKhachHang = maKhachHang,
                        LaAdminGui = laAdminGui,
                        NoiDung = noiDung
                    };
                }
            }
        }

        // Lấy tối đa soLuong tin mới nhất của một khách, xếp từ cũ đến mới.
        public static List<TinNhanChatDto> LayLichSu(
            int maKhachHang, int soLuong)
        {
            const string sql = @"
SELECT x.MaTinNhan, x.LaAdminGui, x.NoiDung, x.NgayGui
FROM (
    SELECT TOP (@n) t.MaTinNhan, t.LaAdminGui, t.NoiDung, t.NgayGui
    FROM dbo.TinNhanChat t
    JOIN dbo.CuocTroChuyen c ON c.MaCuocTroChuyen = t.MaCuocTroChuyen
    WHERE c.MaKhachHang = @kh
    ORDER BY t.MaTinNhan DESC
) x
ORDER BY x.MaTinNhan;";

            var ketQua = new List<TinNhanChatDto>();

            using (SqlConnection kn = MoKetNoi())
            using (var lenh = new SqlCommand(sql, kn))
            {
                lenh.Parameters.AddWithValue("@n", soLuong);
                lenh.Parameters.AddWithValue("@kh", maKhachHang);

                using (SqlDataReader r = lenh.ExecuteReader())
                {
                    while (r.Read())
                    {
                        ketQua.Add(new TinNhanChatDto
                        {
                            MaTinNhan = r.GetInt64(0),
                            LaAdminGui = r.GetBoolean(1),
                            NoiDung = r.GetString(2),
                            NgayGui = r.GetDateTime(3),
                            MaKhachHang = maKhachHang
                        });
                    }
                }
            }

            return ketQua;
        }

        // Danh sách cuộc trò chuyện cho Admin, mới nhất lên đầu.
        public static List<CuocTroChuyenDto> LayDanhSachAdmin()
        {
            const string sql = @"
SELECT c.MaKhachHang,
       tk.HoTen,
       tk.Email,
       c.NgayTinNhanCuoi,
       (SELECT TOP 1 NoiDung FROM dbo.TinNhanChat
         WHERE MaCuocTroChuyen = c.MaCuocTroChuyen
         ORDER BY MaTinNhan DESC) AS TinCuoi,
       (SELECT COUNT(*) FROM dbo.TinNhanChat
         WHERE MaCuocTroChuyen = c.MaCuocTroChuyen
           AND LaAdminGui = 0 AND DaDoc = 0) AS SoChuaDoc
FROM dbo.CuocTroChuyen c
JOIN dbo.TaiKhoan tk ON tk.MaTaiKhoan = c.MaKhachHang
ORDER BY c.NgayTinNhanCuoi DESC;";

            var ketQua = new List<CuocTroChuyenDto>();

            using (SqlConnection kn = MoKetNoi())
            using (var lenh = new SqlCommand(sql, kn))
            using (SqlDataReader r = lenh.ExecuteReader())
            {
                while (r.Read())
                {
                    ketQua.Add(new CuocTroChuyenDto
                    {
                        MaKhachHang = r.GetInt32(0),
                        HoTen = r.GetString(1),
                        Email = r.GetString(2),
                        NgayTinCuoi = r.GetDateTime(3),
                        TinCuoi = r.IsDBNull(4) ? "" : r.GetString(4),
                        SoChuaDoc = r.GetInt32(5)
                    });
                }
            }

            return ketQua;
        }

        // Tổng số tin khách gửi mà chưa admin nào mở xem.
        public static int DemChuaDocAdmin()
        {
            using (SqlConnection kn = MoKetNoi())
            using (var lenh = new SqlCommand(
                "SELECT COUNT(*) FROM dbo.TinNhanChat " +
                "WHERE LaAdminGui = 0 AND DaDoc = 0", kn))
            {
                return Convert.ToInt32(lenh.ExecuteScalar());
            }
        }

        // Số tin admin trả lời mà khách chưa xem.
        public static int DemChuaDocKhach(int maKhachHang)
        {
            using (SqlConnection kn = MoKetNoi())
            using (var lenh = new SqlCommand(
                "SELECT COUNT(*) FROM dbo.TinNhanChat t " +
                "JOIN dbo.CuocTroChuyen c " +
                "  ON c.MaCuocTroChuyen = t.MaCuocTroChuyen " +
                "WHERE c.MaKhachHang = @kh " +
                "  AND t.LaAdminGui = 1 AND t.DaDoc = 0", kn))
            {
                lenh.Parameters.AddWithValue("@kh", maKhachHang);
                return Convert.ToInt32(lenh.ExecuteScalar());
            }
        }

        // nguoiDocLaAdmin = true: admin đã xem tin của khách; false: khách đã xem tin của admin.
        public static void DanhDauDaDoc(int maKhachHang, bool nguoiDocLaAdmin)
        {
            using (SqlConnection kn = MoKetNoi())
            using (var lenh = new SqlCommand(
                "UPDATE t SET DaDoc = 1 " +
                "FROM dbo.TinNhanChat t " +
                "JOIN dbo.CuocTroChuyen c " +
                "  ON c.MaCuocTroChuyen = t.MaCuocTroChuyen " +
                "WHERE c.MaKhachHang = @kh " +
                "  AND t.LaAdminGui = @loai AND t.DaDoc = 0", kn))
            {
                lenh.Parameters.AddWithValue("@kh", maKhachHang);
                lenh.Parameters.AddWithValue("@loai", !nguoiDocLaAdmin);
                lenh.ExecuteNonQuery();
            }
        }
    }
}