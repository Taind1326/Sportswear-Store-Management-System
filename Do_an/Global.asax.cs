
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Http;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;
using Do_an.Services;

namespace Do_an
{
    public class MvcApplication : System.Web.HttpApplication
    {
        protected void Application_Start()
        {
            AreaRegistration.RegisterAllAreas();

            GlobalConfiguration.Configure(
                WebApiConfig.Register
            );

            FilterConfig.RegisterGlobalFilters(
                GlobalFilters.Filters
            );

            RouteConfig.RegisterRoutes(
                RouteTable.Routes
            );

            BundleConfig.RegisterBundles(
                BundleTable.Bundles
            );

            // Khoi tao tai khoan Admin mac dinh.
            XacThucService.TaoAdminMacDinh();

            // Khoi dong SePay API Polling moi 5 giay.
            SePayPollingService.Start();
        }

        // AcquireRequestState là lúc Session đã sẵn sàng cho từng request.
        protected void Application_AcquireRequestState(object sender, EventArgs e)
        {
            if (Context != null && Context.Session != null)
                XacThucService.KhoiPhucTuCookie();
        }

        protected void Application_End()
        {
            // Dung SePay API Polling khi ung dung ket thuc.
            SePayPollingService.Stop();
        }
    }
}
