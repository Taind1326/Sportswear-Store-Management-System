(function () {
    "use strict";

    var DO_TRE_HIEN_MS = 1200;

    function khoiTao() {
        var popup = document.getElementById("sportixPromotion");

        if (!popup || !window.bootstrap || !window.bootstrap.Modal) {
            return;
        }

        var taiKhoan = popup.getAttribute("data-account-id");

        function ghiNhanTaiKhoan(lanThu) {
            var form = popup.querySelector(".promotion-seen-form");

            if (!taiKhoan || !form || !window.jQuery) {
                return;
            }

            window.jQuery.ajax({
                url: form.action,
                type: "POST",
                data: window.jQuery(form).serialize(),
                error: function () {
                    if (lanThu < 2) {
                        window.setTimeout(function () {
                            ghiNhanTaiKhoan(lanThu + 1);
                        }, 1000);
                    }
                }
            });
        }

        popup.addEventListener("shown.bs.modal", function () {
            ghiNhanTaiKhoan(0);
        });

        var soLanCho = 0;

        function hienKhiSanSang() {
            var splash = document.getElementById("sportixSplash");

            var dangSplash = splash &&
                !splash.hidden &&
                splash.getClientRects().length > 0;

            if (dangSplash || document.querySelector(".modal.show")) {
                if (++soLanCho < 100) {
                    window.setTimeout(hienKhiSanSang, 100);
                }

                return;
            }

            window.bootstrap.Modal
                .getOrCreateInstance(popup)
                .show();
        }

        window.setTimeout(hienKhiSanSang, DO_TRE_HIEN_MS);
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", khoiTao);
    } else {
        khoiTao();
    }
})();