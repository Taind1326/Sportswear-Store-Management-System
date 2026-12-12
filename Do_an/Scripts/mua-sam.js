(function () {
    "use strict";


    // =========================================
    // KIEM TRA SO LUONG GIO HANG
    // =========================================

    document.querySelectorAll(
        '.cart-container form[action*="CapNhat"]'
    ).forEach(function (form) {

        const input =
            form.querySelector('[name="soLuong"]');

        const error =
            form.querySelector('[data-quantity-error]');

        if (!input || !error) {
            return;
        }

        function validate() {

            const number = Number(input.value);

            let message = "";

            if (!input.value.trim()) {

                message = "Vui lòng nhập số lượng.";

            }
            else if (
                !Number.isSafeInteger(number) ||
                number < 1
            ) {

                message =
                    "Số lượng phải là số nguyên lớn hơn 0.";

            }
            else if (
                input.max &&
                number > Number(input.max)
            ) {

                message =
                    "Hiện chỉ còn " + input.max + " sản phẩm.";
            }

            error.textContent = message;

            input.setAttribute(
                "aria-invalid",
                String(!!message)
            );

            return !message;
        }

        input.addEventListener(
            "input",
            validate
        );

        form.addEventListener(
            "submit",
            function (event) {

                if (!validate()) {

                    event.preventDefault();

                    input.focus();
                }
            }
        );

    });


    // =========================================
    // XAC NHAN XOA SAN PHAM
    // =========================================

    document.querySelectorAll(
        '[data-confirm-delete]'
    ).forEach(function (button) {

        const form = button.closest("form");

        if (!form) {
            return;
        }

        form.addEventListener(
            "submit",
            function (event) {

                if (!window.confirm(
                    "Bạn có chắc muốn xóa sản phẩm này?"
                )) {

                    event.preventDefault();
                }
            }
        );

    });


    // =========================================
    // MODAL XAC NHAN HUY DON SPORTIX
    // =========================================

    const modalElement =
        document.getElementById(
            "sportixCancelOrderModal"
        );

    const confirmButton =
        document.getElementById(
            "sportixCancelOrderSubmit"
        );

    const messageElement =
        document.getElementById(
            "sportixCancelOrderDescription"
        );

    let formDangCho = null;

    let modal = null;


    // Kiem tra Bootstrap Modal.
    if (
        modalElement &&
        window.bootstrap &&
        window.bootstrap.Modal
    ) {

        modal = window.bootstrap.Modal.getOrCreateInstance(
            modalElement
        );
    }


    // Bat su kien form huy don.
    document.querySelectorAll(
        "form[data-cancel-confirm]"
    ).forEach(function (form) {

        form.addEventListener(
            "submit",
            function (event) {

                event.preventDefault();

                formDangCho = form;

                const noiDung =
                    form.getAttribute("data-cancel-confirm") ||
                    "Bạn chắc chắn muốn hủy đơn hàng này?";

                // Co Bootstrap Modal thi dung giao dien SPORTIX.
                if (modal && messageElement) {

                    messageElement.textContent = noiDung;

                    modal.show();

                    return;
                }

                // Du phong neu Bootstrap khong duoc tai.
                if (window.confirm(noiDung)) {

                    HTMLFormElement.prototype.submit.call(form);
                }
                else {

                    formDangCho = null;
                }

            }
        );

    });


    // Nhan nut xac nhan huy.
    if (confirmButton) {

        confirmButton.addEventListener(
            "click",
            function () {

                if (!formDangCho) {
                    return;
                }

                const form = formDangCho;

                formDangCho = null;

                if (modal) {
                    modal.hide();
                }

                // Gui POST va giu AntiForgeryToken.
                HTMLFormElement.prototype.submit.call(form);

            }
        );

    }


    // Dong modal thi bo form dang cho.
    if (modalElement) {

        modalElement.addEventListener(
            "hidden.bs.modal",
            function () {

                formDangCho = null;

            }
        );

    }


    // =========================================
    // CAC FORM DATA-CONFIRM KHAC
    // =========================================

    document.querySelectorAll(
        'form[data-confirm]:not([data-cancel-confirm])'
    ).forEach(function (form) {

        form.addEventListener(
            "submit",
            function (event) {

                if (!window.confirm(form.dataset.confirm)) {

                    event.preventDefault();
                }
            }
        );

    });

})();