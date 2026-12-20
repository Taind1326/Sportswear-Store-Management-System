using System;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web.Mvc;
using Do_an.Models;
using Do_an.Services;
using Do_an.ViewModels;

namespace Do_an.Areas.Admin.Controllers
{
    [YeuCauAdmin]
    public class ThongKeController : Controller
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        [HttpGet]
        public ActionResult Index(string tuNgay, string denNgay, string thang, string khoang)
        {
            var model = new ThongKeViewModel();
            DateTime batDau, ketThuc;

            if (!PhanTichKhoang(tuNgay, denNgay, thang, khoang, model, out batDau, out ketThuc))
            {
                return View(model);
            }

            using (var db = new SPORTIXEntities())
            {
                new ThongKeService().TongHop(db, batDau, ketThuc.AddDays(1), model);
            }

            return View(model);
        }

        [HttpGet]
        public ActionResult XuatCsv(string tuNgay, string denNgay, string thang, string khoang)
        {
            var model = new ThongKeViewModel();
            DateTime batDau, ketThuc;

            if (!PhanTichKhoang(tuNgay, denNgay, thang, khoang, model, out batDau, out ketThuc))
            {
                return RedirectToAction("Index");
            }

            using (var db = new SPORTIXEntities())
            {
                new ThongKeService().TongHop(db, batDau, ketThuc.AddDays(1), model);
            }

            string dinhDang = model.TheoNgay ? "dd/MM/yyyy" : "MM/yyyy";
            var sb = new StringBuilder();
            sb.AppendLine("Kỳ,Tiền thu,Hoàn tiền,Thực thu");
            foreach (var ky in model.CacKy)
            {
                sb.AppendLine(string.Join(",",
                    ky.BatDau.ToString(dinhDang, Inv),
                    ky.TienThu.ToString("0.##", Inv),
                    ky.TienHoan.ToString("0.##", Inv),
                    ky.ThucThu.ToString("0.##", Inv)));
            }
            sb.AppendLine(string.Join(",", "Tổng",
                model.TienThu.ToString("0.##", Inv),
                model.TienHoan.ToString("0.##", Inv),
                model.ThucThu.ToString("0.##", Inv)));

            // BOM để Excel đọc đúng tiếng Việt.
            var bytes = new UTF8Encoding(true).GetPreamble()
                .Concat(new UTF8Encoding(false).GetBytes(sb.ToString()))
                .ToArray();

            string ten = "thong-ke_" + batDau.ToString("yyyyMMdd", Inv)
                       + "_" + ketThuc.ToString("yyyyMMdd", Inv) + ".csv";
            return File(bytes, "text/csv", ten);
        }

        // Xác định khoảng ngày từ preset, tháng hoặc từ ngày – đến ngày.
        private bool PhanTichKhoang(
            string tuNgay, string denNgay, string thang, string khoang,
            ThongKeViewModel model, out DateTime batDau, out DateTime ketThuc)
        {
            var homNay = DongHoHeThong.HomNay;
            var dauThang = new DateTime(homNay.Year, homNay.Month, 1);

            batDau = dauThang;
            ketThuc = homNay;

            model.TuNgay = tuNgay ?? dauThang.ToString("yyyy-MM-dd", Inv);
            model.DenNgay = denNgay ?? homNay.ToString("yyyy-MM-dd", Inv);
            model.Thang = thang ?? homNay.ToString("yyyy-MM", Inv);

            if (string.IsNullOrEmpty(khoang) && thang == null && tuNgay == null && denNgay == null)
            {
                khoang = "thangnay";
            }

            if (!string.IsNullOrEmpty(khoang))
            {
                switch (khoang)
                {
                    case "homnay": batDau = homNay; break;
                    case "7ngay": batDau = homNay.AddDays(-6); break;
                    case "30ngay": batDau = homNay.AddDays(-29); break;
                    case "thangnay": batDau = dauThang; break;
                    case "thangtruoc":
                        batDau = dauThang.AddMonths(-1);
                        ketThuc = dauThang.AddDays(-1);
                        break;
                    case "namnay": batDau = new DateTime(homNay.Year, 1, 1); break;
                    default:
                        ModelState.AddModelError("", "Khoảng thời gian không hợp lệ.");
                        return false;
                }
                model.Khoang = khoang;
            }
            else if (thang != null)
            {
                if (!DateTime.TryParseExact(thang, "yyyy-MM", Inv, DateTimeStyles.None, out batDau) ||
                    (batDau.Year == 9999 && batDau.Month == 12))
                {
                    ModelState.AddModelError("", "Vui lòng chọn tháng và năm hợp lệ.");
                    return false;
                }
                ketThuc = batDau.AddMonths(1).AddDays(-1);
            }
            else if (!DateTime.TryParseExact(model.TuNgay, "yyyy-MM-dd", Inv, DateTimeStyles.None, out batDau) ||
                     !DateTime.TryParseExact(model.DenNgay, "yyyy-MM-dd", Inv, DateTimeStyles.None, out ketThuc) ||
                     ketThuc == DateTime.MaxValue.Date)
            {
                ModelState.AddModelError("", "Vui lòng nhập ngày bắt đầu và ngày kết thúc hợp lệ.");
                return false;
            }

            if (batDau > ketThuc || (ketThuc - batDau).Days >= 366)
            {
                ModelState.AddModelError("", "Chọn khoảng thời gian từ 1 đến 366 ngày, theo thứ tự từ ngày đến ngày.");
                return false;
            }

            model.TuNgay = batDau.ToString("yyyy-MM-dd", Inv);
            model.DenNgay = ketThuc.ToString("yyyy-MM-dd", Inv);
            model.Thang = batDau.ToString("yyyy-MM", Inv);
            model.NhanKhoang = batDau.ToString("dd/MM/yyyy", Inv) + " – " + ketThuc.ToString("dd/MM/yyyy", Inv);
            return true;
        }
    }
}