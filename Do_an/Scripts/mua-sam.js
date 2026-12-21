(function () {
    "use strict";


    // =========================================
    // KIEM TRA VA DIEU CHINH SO LUONG GIO HANG
    // =========================================

    document.querySelectorAll(
        '.cart-container form[action*="CapNhat"]'
    ).forEach(function (form) {

        const input = form.querySelector('[name="soLuong"]');
        const error = form.querySelector('[data-quantity-error]');
        const stepButtons = form.querySelectorAll('[data-quantity-step]');

        if (!input || !error) {
            return;
        }

        const min = Number(input.min || 1);

        const max = input.max !== ""
            ? Number(input.max)
            : Number.MAX_SAFE_INTEGER;


        // Cap nhat trang thai nut tang giam.
        function updateStepButtons() {

            const quantity = Number(input.value);
            const isValidNumber = Number.isSafeInteger(quantity);

            stepButtons.forEach(function (button) {

                const step = Number(button.dataset.quantityStep);
                let disabled = false;

                if (step < 0) {
                    disabled = !isValidNumber || quantity <= min;
                }
                else if (step > 0) {
                    disabled = isValidNumber
                        ? quantity >= max
                        : max <= min;
                }

                button.disabled = disabled;

            });
        }


        // Kiem tra so luong.
        function validate() {

            const rawValue = input.value.trim();
            const number = Number(rawValue);

            let message = "";

            if (!rawValue) {
                message = "Vui lòng nhập số lượng.";
            }
            else if (
                !Number.isSafeInteger(number) ||
                number < min
            ) {
                message =
                    "Số lượng phải là số nguyên lớn hơn hoặc bằng 1.";
            }
            else if (number > max) {
                message =
                    "Hiện chỉ còn " + max + " sản phẩm.";
            }

            error.textContent = message;

            input.setAttribute(
                "aria-invalid",
                String(!!message)
            );

            updateStepButtons();

            return !message;
        }


        // Nut tang va giam so luong.
        stepButtons.forEach(function (button) {

            button.addEventListener("click", function () {

                const step = Number(button.dataset.quantityStep);

                let quantity = Number(input.value);

                if (!Number.isSafeInteger(quantity)) {
                    quantity = min;
                }

                quantity = Math.max(
                    min,
                    Math.min(max, quantity + step)
                );

                input.value = String(quantity);

                validate();

            });

        });


        // Kiem tra khi nguoi dung nhap truc tiep.
        input.addEventListener("input", validate);
        input.addEventListener("change", validate);


        // Kiem tra truoc khi gui form cap nhat.
        form.addEventListener("submit", function (event) {

            if (!validate()) {
                event.preventDefault();
                input.focus();
            }

        });

        validate();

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