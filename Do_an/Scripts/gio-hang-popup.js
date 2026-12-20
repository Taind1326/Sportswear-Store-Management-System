(function () {
    "use strict";

    var el = document.getElementById("miniCart");
    if (!el || !window.bootstrap) return;

    var body = document.getElementById("miniCartBody");
    var alertBox = document.getElementById("miniCartAlert");
    var badge = document.getElementById("szCartCount");

    var urls = {
        mini: el.dataset.urlMini,
        them: el.dataset.urlThem,
        capNhat: el.dataset.urlCapNhat,
        xoa: el.dataset.urlXoa,
        gio: el.dataset.urlGioHang
    };

    var timerThongBao = null;

    function layToken() {
        var o = document.querySelector("#miniCartToken input[name='__RequestVerificationToken']");
        return o ? o.value : "";
    }

    function goi(url, method, data) {
        var opt = {
            method: method,
            credentials: "same-origin",
            headers: { "X-Requested-With": "XMLHttpRequest" }
        };

        if (method === "POST") {
            var p = new URLSearchParams();
            p.append("__RequestVerificationToken", layToken());
            Object.keys(data || {}).forEach(function (k) { p.append(k, data[k]); });
            opt.body = p;
            opt.headers["Content-Type"] = "application/x-www-form-urlencoded; charset=UTF-8";
        }

        return fetch(url, opt).then(function (r) {
            if (r.status === 401) {
                // Chưa đăng nhập: chuyển sang trang giỏ hàng, hệ thống tự đưa tới đăng nhập.
                window.location.href = urls.gio;
                throw new Error("401");
            }
            if (!r.ok) throw new Error(String(r.status));
            return r;
        });
    }

    function thongBao(noiDung, thanhCong) {
        if (!alertBox) return;
        alertBox.textContent = noiDung;
        alertBox.classList.toggle("mc-alert-error", !thanhCong);
        alertBox.hidden = false;
        clearTimeout(timerThongBao);
        timerThongBao = setTimeout(function () { alertBox.hidden = true; }, 3500);
    }

    function capNhatBadge(tong) {
        if (badge && typeof tong === "number") badge.textContent = String(tong);
    }

    function taiGio() {
        return goi(urls.mini + "?_=" + Date.now(), "GET")
            .then(function (r) { return r.text(); })
            .then(function (html) { body.innerHTML = html; })
            .catch(function (err) {
                if (err && err.message === "401") return;
                body.innerHTML = '<div class="mc-loading">Không tải được giỏ hàng. Vui lòng thử lại.</div>';
            });
    }

    function moGio() {
        var oc = bootstrap.Offcanvas.getOrCreateInstance(el);
        if (el.classList.contains("show")) {
            taiGio();
        } else {
            oc.show(); // sự kiện show.bs.offcanvas sẽ tự tải dữ liệu
        }
    }

    // Mỗi lần mở pop-up đều tải dữ liệu mới nhất.
    el.addEventListener("show.bs.offcanvas", function () {
        taiGio();
    });

    // Tăng / giảm / xóa trong pop-up.
    body.addEventListener("click", function (e) {
        var nut = e.target.closest("[data-mc]");
        if (!nut || nut.disabled) return;

        var hanhDong = nut.dataset.mc;
        var id = nut.dataset.id;
        var yeuCau;

        if (hanhDong === "xoa") {
            yeuCau = goi(urls.xoa, "POST", { id: id });
        } else {
            var soLuongMoi = Number(nut.dataset.qty) + (hanhDong === "tang" ? 1 : -1);
            yeuCau = goi(urls.capNhat, "POST", { id: id, soLuong: soLuongMoi });
        }

        nut.disabled = true;

        yeuCau
            .then(function (r) { return r.json(); })
            .then(function (kq) {
                capNhatBadge(kq.tong);
                thongBao(kq.message, kq.ok);
                return taiGio();
            })
            .catch(function (err) {
                if (err && err.message === "401") return;
                thongBao("Có lỗi xảy ra. Vui lòng thử lại.", false);
                nut.disabled = false;
            });
    });

    // Thêm vào giỏ ở trang chi tiết sản phẩm: ở lại trang, mở pop-up.
    // Gắn ở document (giai đoạn bubble) để chạy SAU phần kiểm tra hợp lệ có sẵn
    // trong chi-tiet-san-pham.js; nếu form không hợp lệ thì dừng lại.
    document.addEventListener("submit", function (e) {
        var form = e.target;
        if (!form || form.id !== "formThemGioHang" || e.defaultPrevented) return;

        e.preventDefault();

        var nutGui = form.querySelector("[type=submit]");
        var loi = document.getElementById("loiSoLuongSanPham");
        if (nutGui) nutGui.disabled = true;

        goi(urls.them, "POST", {
            maBienThe: form.elements["maBienThe"].value,
            soLuong: form.elements["soLuong"].value
        })
            .then(function (r) { return r.json(); })
            .then(function (kq) {
                capNhatBadge(kq.tong);

                if (kq.ok) {
                    if (loi) loi.textContent = "";
                    thongBao(kq.message, true);
                    moGio();
                } else if (loi) {
                    loi.textContent = kq.message;
                }
            })
            .catch(function (err) {
                if (err && err.message === "401") return;
                if (loi) loi.textContent = "Không thể thêm vào giỏ hàng. Vui lòng thử lại.";
            })
            .then(function () {
                if (nutGui) nutGui.disabled = false;
            });
    });
})();