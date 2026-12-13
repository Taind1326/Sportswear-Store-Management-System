/*
 * Kết nối chat trực tiếp cho khu Admin. Được nạp ở _AdminLayout nên chạy trên MỌI trang Admin:
 *  - giữ 1 kết nối SignalR tới ChatHub (riêng với kết nối thông báo đơn hàng);
 *  - cập nhật huy hiệu số tin chưa đọc ở menu bên trái;
 *  - phát sự kiện jQuery để trang "Chat khách hàng" vẽ tin nhắn.
 *
 * Sự kiện (trên document):  sportix-chat:tin | sportix-chat:dang-go | sportix-chat:da-doc | sportix-chat:trang-thai
 * API:                      window.SportixChatAdmin.{ dangXem, gui, dangGo, danhDauDaDoc, chuaDoc }
 */
(function ($) {
    "use strict";

    var cfg = window.SPORTIX_CHAT;
    if (!cfg || !$ || !$.hubConnection) return;

    var conn = null;
    var proxy = null;
    var chuaDoc = 0;
    var dangKetNoi = false;
    var badge = document.getElementById("chatAdminBadge");

    function phat(ten, du) {
        $(document).trigger("sportix-chat:" + ten, [du]);
    }

    function capNhatBadge(n) {
        chuaDoc = n > 0 ? n : 0;

        if (!badge) return;

        badge.textContent = chuaDoc > 99 ? "99+" : String(chuaDoc);
        badge.hidden = chuaDoc <= 0;
    }

    function daKetNoi() {
        return !!(proxy && conn && conn.state === 1);
    }

    var api = {
        // Mã khách hàng đang mở trong trang Chat (0 = không xem cuộc nào).
        dangXem: 0,

        chuaDoc: function () { return chuaDoc; },

        trangThai: function () { return daKetNoi() ? "connected" : "disconnected"; },

        gui: function (maKhachHang, noiDung) {
            if (!daKetNoi()) {
                return $.Deferred().reject({
                    message: "Chưa kết nối được. Vui lòng đợi giây lát rồi gửi lại."
                }).promise();
            }

            return proxy.invoke("guiTinNhan", noiDung, maKhachHang);
        },

        dangGo: function (maKhachHang) {
            if (daKetNoi()) proxy.invoke("dangGo", maKhachHang).fail(function () { });
        },

        danhDauDaDoc: function (maKhachHang) {
            if (daKetNoi()) proxy.invoke("danhDauDaDoc", maKhachHang).fail(function () { });
        }
    };

    window.SportixChatAdmin = api;

    function layToken() {
        return fetch(cfg.token, {
            credentials: "same-origin",
            headers: { "X-Requested-With": "XMLHttpRequest" }
        }).then(function (r) {
            if (!r.ok) throw new Error("token");
            return r.json();
        });
    }

    function ketNoi() {
        if (dangKetNoi) return;
        dangKetNoi = true;

        layToken().then(function (d) {
            if (!d || !d.token || !d.laAdmin) {
                dangKetNoi = false;
                return;
            }

            capNhatBadge(d.chuaDoc);

            conn = $.hubConnection(cfg.hub);
            conn.qs = { token: d.token };

            proxy = conn.createHubProxy("chatHub");

            proxy.on("nhanTinNhan", function (t) {
                // Khách nhắn mà admin không đang mở đúng cuộc đó -> tăng huy hiệu.
                if (!t.tuAdmin && t.maKhachHang !== api.dangXem) {
                    capNhatBadge(chuaDoc + 1);
                }

                phat("tin", t);
            });

            proxy.on("dangGo", function (d2) { phat("dang-go", d2); });
            var dangRoiTrang = false;
            window.addEventListener("beforeunload", function () { dangRoiTrang = true; });
            proxy.on("dangXuat", function () {
                if (!dangRoiTrang) window.location.reload();
            });

            proxy.on("capNhatDaDoc", function (d2) {
                capNhatBadge(d2.chuaDoc);
                phat("da-doc", d2);
            });

            conn.reconnecting(function () { phat("trang-thai", "reconnecting"); });

            conn.reconnected(function () { phat("trang-thai", "connected"); });

            conn.disconnected(function () {
                proxy = null;
                dangKetNoi = false;
                phat("trang-thai", "disconnected");
                setTimeout(ketNoi, 5000);
            });

            return conn.start().then(function () {
                phat("trang-thai", "connected");
            });
        }).catch(function () {
            dangKetNoi = false;
            phat("trang-thai", "disconnected");
            setTimeout(ketNoi, 8000);
        });
    }

    ketNoi();
})(window.jQuery);