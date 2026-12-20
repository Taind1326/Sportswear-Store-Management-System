using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Configuration;
using System.Data.Entity;
using System.Data.EntityClient;
using System.Data.SqlClient;

namespace Do_an.Models
{
    [Table("DanhGia", Schema = "dbo")]
    public class DanhGia
    {
        [Key]
        public int MaDanhGia { get; set; }
        public int MaSanPham { get; set; }
        public int MaTaiKhoan { get; set; }
        public int SoSao { get; set; }
        public string NoiDung { get; set; }
        public bool HienThi { get; set; }
        public DateTime NgayTao { get; set; }
        public DateTime? NgayCapNhat { get; set; }
    }

    public class DanhGiaContext : DbContext
    {
        static DanhGiaContext()
        {
            Database.SetInitializer<DanhGiaContext>(null);
        }

        public DanhGiaContext()
            : base(new SqlConnection(LayChuoiKetNoiSql()), true)
        {
        }

        public DbSet<DanhGia> DanhGias { get; set; }

        private static string LayChuoiKetNoiSql()
        {
            string chuoiEf = ConfigurationManager
                .ConnectionStrings["SPORTIXEntities"].ConnectionString;

            return new EntityConnectionStringBuilder(chuoiEf)
                .ProviderConnectionString;
        }
    }
}