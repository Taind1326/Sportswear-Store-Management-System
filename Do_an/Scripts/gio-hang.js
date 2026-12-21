
(function () {
    "use strict";

    document.addEventListener("DOMContentLoaded", function () {

        var forms = document.querySelectorAll(
            ".cart-container .cart-quantity-form"
        );

        forms.forEach(function (form) {

            var input = form.querySelector(
                'input[name="soLuong"]'
            );

            var buttons = form.querySelectorAll(
                "[data-quantity-step]"
            );

            var error = form.querySelector(
                "[data-quantity-error]"
            );

            if (!input || buttons.length === 0) {
                return;
            }

            var min = Number(input.min || 1);

            var max = input.max !== ""
                ? Number(input.max)
                : Number.MAX_SAFE_INTEGER;


            // Cap nhat trang thai nut cong tru.
            function capNhatNut() {

                var soLuong = Number(input.value);

                var hopLe = Number.isSafeInteger(soLuong);

                buttons.forEach(function (button) {

                    var buoc = Number(button.dataset.quantityStep);

                    if (buoc < 0) {
                        button.disabled =
                            !hopLe || soLuong <= min;
                    }
                    else if (buoc > 0) {
                        button.disabled =
                            !hopLe || soLuong >= max;
                    }

                });

            }


            // Kiem tra so luong.
            function kiemTraSoLuong() {

                var giaTri = input.value.trim();
                var soLuong = Number(giaTri);

                var thongBao = "";

                if (!giaTri) {
                    thongBao = "Vui lòng nhập số lượng.";
                }
                else if (
                    !Number.isSafeInteger(soLuong) ||
                    soLuong < min
                ) {
                    thongBao =
                        "Số lượng phải là số nguyên lớn hơn hoặc bằng 1.";
                }
                else if (soLuong > max) {
                    thongBao =
                        "Hiện chỉ còn " + max + " sản phẩm.";
                }

                if (error) {
                    error.textContent = thongBao;
                }

                input.setAttribute(
                    "aria-invalid",
                    String(!!thongBao)
                );

                capNhatNut();

                return !thongBao;

            }


            // Xu ly bam nut cong tru.
            buttons.forEach(function (button) {

                button.addEventListener("click", function () {

                    if (button.disabled) {
                        return;
                    }

                    var buoc = Number(
                        button.dataset.quantityStep
                    );

                    var hienTai = Number(input.value);

                    if (!Number.isSafeInteger(hienTai)) {
                        hienTai = min;
                    }

                    var moi = hienTai + buoc;

                    moi = Math.max(
                        min,
                        Math.min(max, moi)
                    );

                    input.value = String(moi);

                    // Kich hoat kiem tra so luong cua trang.
                    input.dispatchEvent(
                        new Event("input", {
                            bubbles: true
                        })
                    );

                    kiemTraSoLuong();

                });

            });


            // Kiem tra khi nhap truc tiep.
            input.addEventListener(
                "input",
                kiemTraSoLuong
            );

            input.addEventListener(
                "change",
                kiemTraSoLuong
            );


            // Kiem tra truoc khi gui cap nhat.
            form.addEventListener(
                "submit",
                function (event) {

                    if (!kiemTraSoLuong()) {

                        event.preventDefault();

                        input.focus();

                    }

                }
            );

            kiemTraSoLuong();

        });

    });

})();
// =========================================================
// CART TOAST - TU DONG AN THONG BAO
// =========================================================

(function () {
    "use strict";

    document.addEventListener("DOMContentLoaded", function () {

        var toast = document.getElementById("cartToast");

        if (!toast) return;

        var nutDong = toast.querySelector(
            "[data-cart-toast-close]"
        );

        var timer = null;

        function dongThongBao() {
            toast.style.transition =
                "opacity .25s ease, transform .25s ease";

            toast.style.opacity = "0";
            toast.style.transform = "translateY(-8px)";

            window.setTimeout(function () {
                toast.remove();
            }, 260);
        }

        if (nutDong) {
            nutDong.addEventListener(
                "click",
                dongThongBao
            );
        }

        timer = window.setTimeout(
            dongThongBao,
            3500
        );

    });

})();