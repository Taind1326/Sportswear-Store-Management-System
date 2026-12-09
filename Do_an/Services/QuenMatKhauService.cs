using System;
using System.Collections.Concurrent;
using System.Configuration;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace Do_an.Services
{
    public enum KetQuaOtp { Dung, Sai, HetHan, QuaSoLan }

    // OTP lưu trong bộ nhớ máy chủ (chỉ sống 5 phút). Ứng dụng khởi động lại thì phải xin mã mới.
    public static class QuenMatKhauService
    {
        private const int SoPhutHieuLuc = 5;
        private const int SoLanSaiToiDa = 5;
        private const int GiayChoGuiLai = 60;

        private class MaOtp
        {
            public string Muoi;
            public string Hash;
            public DateTime GuiLuc;
            public DateTime HetHan;
            public int SoLanSai;
        }

        private static readonly ConcurrentDictionary<int, MaOtp> Kho =
            new ConcurrentDictionary<int, MaOtp>();

        private static string Bam(string muoi, string otp)
        {
            using (var sha = SHA256.Create())
            {
                return Convert.ToBase64String(
                    sha.ComputeHash(Encoding.UTF8.GetBytes(muoi + ":" + otp)));
            }
        }

        // Trả về mã OTP mới, hoặc null nếu vừa gửi cách đây chưa đến 60 giây.
        public static string TaoOtp(int maTaiKhoan)
        {
            DonDep();

            MaOtp cu;
            if (Kho.TryGetValue(maTaiKhoan, out cu)
                && (DateTime.UtcNow - cu.GuiLuc).TotalSeconds < GiayChoGuiLai)
                return null;

            byte[] so = new byte[4];
            byte[] muoi = new byte[8];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(so);
                rng.GetBytes(muoi);
            }

            string otp = (BitConverter.ToUInt32(so, 0) % 1000000).ToString("D6");
            string muoiChu = Convert.ToBase64String(muoi);

            Kho[maTaiKhoan] = new MaOtp
            {
                Muoi = muoiChu,
                Hash = Bam(muoiChu, otp),
                GuiLuc = DateTime.UtcNow,
                HetHan = DateTime.UtcNow.AddMinutes(SoPhutHieuLuc),
                SoLanSai = 0
            };

            return otp;
        }

        public static KetQuaOtp KiemTra(int maTaiKhoan, string otp)
        {
            MaOtp o;
            if (!Kho.TryGetValue(maTaiKhoan, out o)) return KetQuaOtp.HetHan;

            lock (o)
            {
                if (DateTime.UtcNow > o.HetHan)
                {
                    Xoa(maTaiKhoan);
                    return KetQuaOtp.HetHan;
                }

                if (o.SoLanSai >= SoLanSaiToiDa) return KetQuaOtp.QuaSoLan;

                if (string.Equals(o.Hash, Bam(o.Muoi, otp), StringComparison.Ordinal))
                {
                    Xoa(maTaiKhoan);
                    return KetQuaOtp.Dung;
                }

                o.SoLanSai++;
                return o.SoLanSai >= SoLanSaiToiDa ? KetQuaOtp.QuaSoLan : KetQuaOtp.Sai;
            }
        }

        // Số giây còn phải chờ trước khi được gửi lại mã (0 = gửi được ngay).
        public static int GiayConLai(int maTaiKhoan)
        {
            MaOtp o;
            if (!Kho.TryGetValue(maTaiKhoan, out o)) return 0;

            int con = GiayChoGuiLai - (int)(DateTime.UtcNow - o.GuiLuc).TotalSeconds;
            return con > 0 ? con : 0;
        }

        public static void Xoa(int maTaiKhoan)
        {
            MaOtp bo;
            Kho.TryRemove(maTaiKhoan, out bo);
        }

        private static void DonDep()
        {
            if (Kho.Count < 1000) return;

            DateTime bayGio = DateTime.UtcNow;
            foreach (var cap in Kho.ToArray())
            {
                if (cap.Value.HetHan < bayGio)
                {
                    MaOtp bo;
                    Kho.TryRemove(cap.Key, out bo);
                }
            }
        }
    }

    public static class SmsService
    {
        // Sms:Mode = Dev -> không gửi SMS thật, OTP hiện trên màn hình (chỉ để demo).
        public static bool CheDoThu
        {
            get
            {
                return string.Equals(
                    (ConfigurationManager.AppSettings["Sms:Mode"] ?? "").Trim(),
                    "Dev",
                    StringComparison.OrdinalIgnoreCase);
            }
        }

        // 0912345678 hoặc +84912345678 -> 84912345678 (định dạng nhiều nhà cung cấp yêu cầu).
        public static string ChuanHoaSoDienThoai(string sdt)
        {
            string s = (sdt ?? "").Trim().Replace(" ", "");
            if (s.StartsWith("+84")) return "84" + s.Substring(3);
            if (s.StartsWith("0")) return "84" + s.Substring(1);
            return s;
        }

        public static bool Gui(string soDienThoai, string noiDung)
        {
            if (CheDoThu)
            {
                Debug.WriteLine("[SMS DEV] " + soDienThoai + ": " + noiDung);
                return true;
            }

            try
            {
                // TODO: gọi API của nhà cung cấp SMS tại đây (dùng ChuanHoaSoDienThoai).
                // Trả về true nếu nhà cung cấp nhận gửi thành công.
                return false;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}