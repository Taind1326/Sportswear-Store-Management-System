(function () {
    "use strict";
    document.querySelectorAll('.cart-container form[action*="CapNhat"]').forEach(function (form) {
        const input = form.querySelector('[name="soLuong"]');
        const error = form.querySelector('[data-quantity-error]');
        if (!input || !error) return;
        function validate() {
            const number = Number(input.value);
            let message = "";
            if (!input.value.trim()) message = "Vui lòng nhập số lượng.";
            else if (!Number.isSafeInteger(number) || number < 1) message = "Số lượng phải là số nguyên lớn hơn 0.";
            else if (input.max && number > Number(input.max)) message = "Hiện chỉ còn " + input.max + " sản phẩm.";
            error.textContent = message;
            input.setAttribute("aria-invalid", String(!!message));
            return !message;
        }
        input.addEventListener("input", validate);
        form.addEventListener("submit", function (event) { if (!validate()) { event.preventDefault(); input.focus(); } });
    });
    document.querySelectorAll('[data-confirm-delete]').forEach(function (button) {
        button.closest('form').addEventListener('submit', function (event) {
            if (!window.confirm('Bạn có chắc muốn xóa sản phẩm này?')) event.preventDefault();
        });
    });
    document.querySelectorAll('form[data-confirm]').forEach(function (form) {
        form.addEventListener('submit', function (event) { if (!window.confirm(form.dataset.confirm)) event.preventDefault(); });
    });
})();
