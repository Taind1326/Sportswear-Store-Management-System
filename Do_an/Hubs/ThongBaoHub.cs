using System.Threading.Tasks;
using Do_an.Services;
using Microsoft.AspNet.SignalR;
using Microsoft.AspNet.SignalR.Hubs;

namespace Do_an.Hubs
{
    // Token được cấp từ trang Admin để xác thực kết nối SignalR.
    public class AdminHubAttribute : AuthorizeAttribute
    {
        public override bool AuthorizeHubConnection(
            HubDescriptor hubDescriptor,
            IRequest request)
        {
            return ThongBaoService.LayMaAdminTuToken(
                request.QueryString["token"]).HasValue;
        }

        public override bool AuthorizeHubMethodInvocation(
            IHubIncomingInvokerContext context,
            bool appliesToMethod)
        {
            return ThongBaoService.LayMaAdminTuToken(
                context.Hub.Context.QueryString["token"])
                .HasValue;
        }
    }

    [AdminHub]
    public class ThongBaoHub : Hub
    {
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, int> KetNoi =
            new System.Collections.Concurrent.ConcurrentDictionary<string, int>();

        public static void NgatTaiKhoan(int ma)
        {
            var hub = GlobalHost.ConnectionManager.GetHubContext<ThongBaoHub>();
            foreach (var kn in KetNoi)
            {
                if (kn.Value != ma) continue;
                int bo;
                KetNoi.TryRemove(kn.Key, out bo);
                hub.Groups.Remove(kn.Key, TenNhom(ma));
            }
        }

        public override Task OnDisconnected(bool stopCalled)
        {
            int bo;
            KetNoi.TryRemove(Context.ConnectionId, out bo);
            return base.OnDisconnected(stopCalled);
        }

        public static string TenNhom(int maTaiKhoan)
        {
            return "admin-" + maTaiKhoan;
        }

        public override async Task OnConnected()
        {
            int? maAdmin =
                ThongBaoService.LayMaAdminTuToken(
                    Context.QueryString["token"]);

            if (maAdmin.HasValue)
            {
                KetNoi[Context.ConnectionId] = maAdmin.Value;
                await Groups.Add(
                    Context.ConnectionId,
                    TenNhom(maAdmin.Value));
            }

            await base.OnConnected();
        }

        public override async Task OnReconnected()
        {
            int? maAdmin =
                ThongBaoService.LayMaAdminTuToken(
                    Context.QueryString["token"]);

            if (maAdmin.HasValue)
            {
                KetNoi[Context.ConnectionId] = maAdmin.Value;
                await Groups.Add(
                    Context.ConnectionId,
                    TenNhom(maAdmin.Value));
            }

            await base.OnReconnected();
        }
    }
}