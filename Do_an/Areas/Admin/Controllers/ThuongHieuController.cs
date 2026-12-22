using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace Do_an.Areas.Admin.Controllers
{
    [Do_an.Services.YeuCauAdmin]
    public class ThuongHieuController : Controller
    {
        // GET: Admin/ThuongHieu
        public ActionResult Index()
        {
            return View();
        }
    }
}