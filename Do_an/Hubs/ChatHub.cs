using System;
using System.Threading.Tasks;
using Do_an.Services;
using Microsoft.AspNet.SignalR;
using Microsoft.AspNet.SignalR.Hubs;
using System.Collections.Concurrent;

namespace Do_an.Hubs
{
    // Chỉ cho kết nối có token hợp lệ (token cấp từ ChatTrucTiepController.Token).
    public class XacThucChatAttribute : AuthorizeAttribute
    {
        public override bool AuthorizeHubConnection(
            HubDescriptor hubDescriptor,
            IRequest request)
        {
            return ChatTokenService.Lay(request.QueryString["token"]) != null;
        }

        public override bool AuthorizeHubMethodInvocation(
            IHubIncomingInvokerContext context,
            bool appliesToMethod)
        {
            return ChatTokenService.Lay(
                context.Hub.Context.QueryString["token"]) != null;
        }
    }

    // Mô hình nhóm:
    //   chat-khach-{maKhach}: mọi tab của MỘT khách hàng.
    //   chat-admin          : mọi tab của MỌI admin (hộp thư chung).
    // Tin nhắn luôn được lưu DB trước rồi mới phát tới 2 nhóm liên quan,
    // người gửi cũng nhận lại tin qua nhóm của mình nên mọi tab đều đồng bộ.
    [XacThucChat]
    public class ChatHub : Hub
    {
        public const string NhomAdmin = "chat-admin";

        public static string NhomKhach(int maKhach)
        {
            return "chat-khach-" + maKhach;
        }

        private ChatNguoiDung NguoiGoi()
        {
            return ChatTokenService.Lay(Context.QueryString["token"]);
        }

        private static readonly ConcurrentDictionary<string, ChatNguoiDung> KetNoi =
    new ConcurrentDictionary<string, ChatNguoiDung>();

        private Task VaoNhom()
        {
            ChatNguoiDung nguoi = NguoiGoi();

            if (nguoi == null) return Task.FromResult(0);

            KetNoi[Context.ConnectionId] = nguoi;

            return Groups.Add(
                Context.ConnectionId,
                nguoi.LaAdmin ? NhomAdmin : NhomKhach(nguoi.Ma));
        }

        public override Task OnDisconnected(bool stopCalled)
        {
            ChatNguoiDung bo;
            KetNoi.TryRemove(Context.ConnectionId, out bo);
            return base.OnDisconnected(stopCalled);
        }

        public static void NgatTaiKhoan(int maTaiKhoan)
        {
            ChatTokenService.ThuHoiTaiKhoan(maTaiKhoan);
            foreach (var kn in KetNoi)
                if (kn.Value.Ma == maTaiKhoan) NgatPhien(kn.Value.PhienId);
        }

        public static void NgatPhien(string phienId)
        {
            ChatTokenService.ThuHoi(phienId);

            var hub = GlobalHost.ConnectionManager.GetHubContext<ChatHub>();

            foreach (var kn in KetNoi)
            {
                if (kn.Value.PhienId != phienId) continue;

                ChatNguoiDung bo;
                KetNoi.TryRemove(kn.Key, out bo);

                hub.Groups.Remove(kn.Key,
                    kn.Value.LaAdmin ? NhomAdmin : NhomKhach(kn.Value.Ma));
                hub.Clients.Client(kn.Key).dangXuat();
            }
        }

        public override async Task OnConnected()
        {
            await VaoNhom();
            await base.OnConnected();
        }

        public override async Task OnReconnected()
        {
            await VaoNhom();
            await base.OnReconnected();
        }

        // Khách: maKhachHang bỏ trống (luôn là chính mình).
        // Admin: bắt buộc truyền maKhachHang của cuộc trò chuyện đang trả lời.
        public async Task GuiTinNhan(string noiDung, int? maKhachHang)
        {
            ChatNguoiDung nguoi = NguoiGoi();

            if (nguoi == null)
                throw new HubException("Phiên chat đã hết hạn. Vui lòng tải lại trang.");

            noiDung = (noiDung ?? "").Trim();

            if (noiDung.Length == 0)
                throw new HubException("Bạn chưa nhập nội dung.");

            if (noiDung.Length > ChatService.SoTinToiDa)
                throw new HubException("Tin nhắn tối đa " + ChatService.SoTinToiDa + " ký tự.");

            if (!GioiHanTanSuat.ChoPhep(
                    "chat-live:" + nguoi.Ma, 20, TimeSpan.FromMinutes(1)))
                throw new HubException("Bạn nhắn quá nhanh. Vui lòng đợi một chút.");

            TinNhanChatDto tin;

            try
            {
                // Kiểm tra lại DB mỗi lần gửi: bắt được tài khoản bị khóa/đổi vai trò sau khi cấp token.
                TaiKhoanChat tk = ChatService.LayTaiKhoan(nguoi.Ma);

                if (tk == null || !tk.HoatDong)
                    throw new HubException("Tài khoản không còn khả dụng.");

                bool laAdmin = tk.VaiTro == XacThucService.VaiTroAdmin;

                if (laAdmin != nguoi.LaAdmin)
                    throw new HubException("Phiên chat không còn hợp lệ. Vui lòng tải lại trang.");

                int maKhach;

                if (laAdmin)
                {
                    // Admin chỉ trả lời cuộc trò chuyện đã có, không tự nhắn cho khách bất kỳ.
                    if (!maKhachHang.HasValue ||
                        !ChatService.CoCuocTroChuyen(maKhachHang.Value))
                        throw new HubException("Không tìm thấy cuộc trò chuyện.");

                    maKhach = maKhachHang.Value;
                }
                else
                {
                    maKhach = nguoi.Ma;
                }

                tin = ChatService.LuuTinNhan(maKhach, nguoi.Ma, laAdmin, noiDung);
            }
            catch (HubException)
            {
                throw;
            }
            catch (Exception)
            {
                throw new HubException("Không gửi được tin nhắn. Vui lòng thử lại.");
            }

            object goi = tin.ThanhJs();

            await Clients.Group(NhomKhach(tin.MaKhachHang)).nhanTinNhan(goi);
            await Clients.Group(NhomAdmin).nhanTinNhan(goi);
        }

        // Báo "đang nhập..." cho bên kia. Client tự giới hạn tần suất, server chặn thêm lớp nữa.
        public async Task DangGo(int? maKhachHang)
        {
            ChatNguoiDung nguoi = NguoiGoi();

            if (nguoi == null) return;

            if (!GioiHanTanSuat.ChoPhep(
                    "chat-go:" + nguoi.Ma, 30, TimeSpan.FromMinutes(1)))
                return;

            if (nguoi.LaAdmin)
            {
                if (!maKhachHang.HasValue) return;

                await Clients.Group(NhomKhach(maKhachHang.Value)).dangGo(
                    new { tuAdmin = true, maKhachHang = maKhachHang.Value });
            }
            else
            {
                await Clients.Group(NhomAdmin).dangGo(
                    new { tuAdmin = false, maKhachHang = nguoi.Ma });
            }
        }

        // Gọi khi người dùng mở khung chat hoặc đang xem đúng cuộc trò chuyện đó.
        public async Task DanhDauDaDoc(int? maKhachHang)
        {
            ChatNguoiDung nguoi = NguoiGoi();

            if (nguoi == null) return;

            int maKhach = nguoi.LaAdmin ? (maKhachHang ?? 0) : nguoi.Ma;

            if (maKhach <= 0) return;

            try
            {
                ChatService.DanhDauDaDoc(maKhach, nguoi.LaAdmin);

                if (nguoi.LaAdmin)
                {
                    // Để badge của mọi tab admin cùng cập nhật.
                    await Clients.Group(NhomAdmin).capNhatDaDoc(new
                    {
                        maKhachHang = maKhach,
                        chuaDoc = ChatService.DemChuaDocAdmin()
                    });
                }
            }
            catch (Exception)
            {
                // Đánh dấu đã đọc thất bại không ảnh hưởng việc chat.
            }
        }
    }
}