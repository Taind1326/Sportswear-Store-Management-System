
        (function () {
            const statusBox = document.getElementById("trangThaiThanhToan");
            if (!statusBox) return;
            const statusUrl = statusBox.dataset.statusUrl;
            const successUrl = statusBox.dataset.successUrl;

            let dangKiemTra = false;

            async function kiemTraThanhToan() {
                if (dangKiemTra) return;

                dangKiemTra = true;

                try {
                    const response = await fetch(statusUrl, {
                        method: "GET",
                        cache: "no-store",
                        credentials: "same-origin"
                    });

                    if (!response.ok) {
                        throw new Error(
                            "Không kiểm tra được trạng thái."
                        );
                    }

                    const data = await response.json();

                    if (data.daThanhToan) {
                        statusBox.className =
                            "alert alert-success mt-4";

                        statusBox.textContent =
                            "Thanh toán thành công!";

                        window.location.href = successUrl;
                        return;
                    }

                    statusBox.className = "shopping-payment-status mt-4";
                    statusBox.textContent =
                        "Đang chờ SePay xác nhận giao dịch...";

                } catch (error) {
                    statusBox.className = "shopping-field-error mt-4";
                    statusBox.textContent =
                        "Chưa kiểm tra được trạng thái. Hệ thống sẽ thử lại.";
                } finally {
                    dangKiemTra = false;
                }

                window.setTimeout(kiemTraThanhToan, 3000);
            }

            kiemTraThanhToan();
        })();


(function () {
    "use strict";
    const button = document.getElementById("saoChepMa");
    const feedback = document.getElementById("ketQuaSaoChep");
    if (!button || !feedback) return;
    button.addEventListener("click", async function () {
        try {
            await navigator.clipboard.writeText(document.getElementById("maChuyenKhoan").textContent.trim());
            feedback.className = "small text-success mt-2";
            feedback.textContent = "Đã sao chép mã đơn hàng.";
        } catch (_) {
            feedback.className = "shopping-field-error";
            feedback.textContent = "Không sao chép được. Vui lòng chọn và sao chép mã phía trên.";
        }
    });
})();
