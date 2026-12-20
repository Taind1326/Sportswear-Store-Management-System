(function () {
    "use strict";

    let observer = null;
    let daKhoiTao = false;
    const hangDoi = [];

    function danhDau(goc) {
        if (!observer || !goc) {
            return;
        }

        goc.querySelectorAll("[data-reveal]")
            .forEach(function (phanTu) {
                phanTu.classList.add("reveal-pending");
                observer.observe(phanTu);
            });
    }

    // Cho script khác (vd: danh sách sản phẩm tải bằng API)
    // đăng ký reveal cho phần tử vừa được tạo.
    window.sportixReveal = function (goc) {
        if (!daKhoiTao) {
            hangDoi.push(goc);
            return;
        }

        danhDau(goc);
    };

    function khoiTao() {
        daKhoiTao = true;

        const noiDung = document.querySelector(
            ".sportix-public #mainContent"
        );

        if (!noiDung) {
            return;
        }

        const duongDan = window.location.pathname
            .replace(/\/+$/, "")
            .replace(/\/index$/i, "")
            .toLowerCase() || "/";

        try {
            const trangTruoc = sessionStorage.getItem(
                "sportixTrangReveal"
            );

            sessionStorage.setItem(
                "sportixTrangReveal",
                duongDan
            );

            if (trangTruoc === duongDan) {
                return;
            }
        } catch (error) {
            return;
        }

        if (!("IntersectionObserver" in window) ||
            window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
            return;
        }

        observer = new IntersectionObserver(function (entries) {
            entries.forEach(function (entry) {
                if (!entry.isIntersecting) {
                    return;
                }

                entry.target.classList.remove("reveal-pending");
                observer.unobserve(entry.target);
            });
        }, {
            threshold: 0.1,
            rootMargin: "0px 0px -24px 0px"
        });

        danhDau(noiDung);

        while (hangDoi.length) {
            danhDau(hangDoi.shift());
        }
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", khoiTao);
    } else {
        khoiTao();
    }
})();