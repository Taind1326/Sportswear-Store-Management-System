
using System.Web.Http;

namespace Do_an
{
    public static class WebApiConfig
    {
        public static void Register(HttpConfiguration config)
        {
            // Cho phep su dung Attribute Routing.
            config.MapHttpAttributeRoutes();

            // Route mac dinh cua Web API.
            config.Routes.MapHttpRoute(
                name: "DefaultApi",
                routeTemplate: "api/{controller}/{id}",
                defaults: new
                {
                    id = RouteParameter.Optional
                }
            );

            // Chi su dung JSON, khong su dung XML.
            // Tranh loi serialize anonymous type khi tra ve API.
            config.Formatters.Remove(
                config.Formatters.XmlFormatter
            );
        }
    }
}
