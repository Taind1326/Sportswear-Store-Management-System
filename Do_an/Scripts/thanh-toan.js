(function () {
    "use strict";

    function khoiTaoThanhToan() {

        // =========================================
        // DEM NGUOC 5 PHUT
        // =========================================

        const countdownBox =
            document.getElementById("demNguocThanhToan");

        const countdownText =
            document.getElementById("thoiGianConLai");

        const expiredMessage =
            document.getElementById("thongBaoHetHan");

        let countdownInterval = null;
        let daHetHan = false;

        function capNhatDemNguoc() {

            if (!countdownBox || !countdownText) {
                return;
            }

            const expireAt = Number(
                countdownBox.getAttribute("data-expire-at-ms")
            );

            if (!Number.isFinite(expireAt) || expireAt <= 0) {

                countdownText.textContent = "--:--";

                console.error(
                    "Khong co PaymentExpiresAtMs. Kiem tra DonHangController."
                );

                return;
            }

            const remainingSeconds = Math.max(
                0,
                Math.ceil((expireAt - Date.now()) / 1000)
            );

            const minutes = Math.floor(
                remainingSeconds / 60
            );

            const seconds = remainingSeconds % 60;

            countdownText.textContent =
                String(minutes).padStart(2, "0") +
                ":" +
                String(seconds).padStart(2, "0");

            if (remainingSeconds <= 0 && !daHetHan) {

                daHetHan = true;
                const qr = document.getElementById("qrThanhToan");
                if (qr) qr.hidden = true;

                clearInterval(countdownInterval);

                countdownBox.classList.remove("alert-warning");

                countdownBox.classList.add("alert-danger");

                if (expiredMessage) {
                    expiredMessage.hidden = false;
                }
            }
        }

        if (countdownBox && countdownText) {

            capNhatDemNguoc();

            countdownInterval = window.setInterval(
                capNhatDemNguoc,
                1000
            );
        }


        // =========================================
        // TU DONG KIEM TRA THANH TOAN
        // =========================================

        const statusBox =
            document.getElementById("trangThaiThanhToan");

        if (statusBox) {

            const statusUrl =
                statusBox.getAttribute("data-status-url");

            const successUrl =
                statusBox.getAttribute("data-success-url");

            const detailUrl =
                statusBox.getAttribute("data-detail-url");

            let dangKiemTra = false;
            let daThanhToan = false;
            let daDieuHuong = false;

            async function kiemTraThanhToan() {

                if (dangKiemTra || daThanhToan || daDieuHuong) {
                    return;
                }

                dangKiemTra = true;

                try {

                    const response = await fetch(statusUrl, {
                        method: "GET",
                        cache: "no-store",
                        credentials: "same-origin"
                    });

                    if (!response.ok) {
                        throw new Error(
                            "Khong kiem tra duoc trang thai thanh toan."
                        );
                    }

                    const data = await response.json();

                    // Da nhan tien va don chua bi huy.
                    if (
                        data.hopLe &&
                        data.daThanhToan &&
                        !data.donDaHuy
                    ) {

                        daThanhToan = true;

                        clearInterval(countdownInterval);

                        statusBox.className =
                            "alert alert-success mt-4";

                        statusBox.textContent =
                            "Thanh toán thành công! Hệ thống đã nhận được tiền.";

                        if (successUrl) {
                            window.location.replace(successUrl);
                        }

                        return;
                    }

                    // Don da huy va khoan tien dang cho hoan.
                    if (
                        data.hopLe &&
                        data.choHoanTien
                    ) {

                        daDieuHuong = true;

                        clearInterval(countdownInterval);

                        statusBox.className =
                            "alert alert-warning mt-4";

                        statusBox.textContent =
                            "Đơn hàng đã hủy. Hệ thống đã nhận tiền và đang chờ hoàn tiền.";

                        if (detailUrl) {
                            window.location.replace(detailUrl);
                        }

                        return;
                    }

                    // Da hoan tien hoac don da huy.
                    if (
                        data.hopLe &&
                        (data.daHoanTien || data.donDaHuy)
                    ) {

                        daDieuHuong = true;

                        clearInterval(countdownInterval);

                        statusBox.className =
                            "alert alert-warning mt-4";

                        statusBox.textContent = data.daHoanTien
                            ? "Khoản thanh toán đã được hoàn tiền."
                            : "Đơn hàng đã bị hủy và không thể tiếp tục thanh toán.";

                        if (detailUrl) {
                            window.location.replace(detailUrl);
                        }

                        return;
                    }

                    statusBox.className =
                        "shopping-payment-status mt-4";

                    statusBox.textContent =
                        "Đang chờ SePay xác nhận giao dịch...";

                } catch (error) {

                    console.error(
                        "Loi kiem tra thanh toan:",
                        error
                    );

                    statusBox.className =
                        "shopping-field-error mt-4";

                    statusBox.textContent =
                        "Chưa kiểm tra được trạng thái. Hệ thống sẽ thử lại.";

                } finally {

                    dangKiemTra = false;
                }

                if (!daThanhToan && !daDieuHuong && statusUrl) {

                    window.setTimeout(
                        kiemTraThanhToan,
                        3000
                    );
                }
            }

            if (statusUrl) {
                kiemTraThanhToan();
            }
        }


        // =========================================
        // SAO CHEP MA DON HANG
        // =========================================

        const copyButton =
            document.getElementById("saoChepMa");

        const copyFeedback =
            document.getElementById("ketQuaSaoChep");

        const paymentCode =
            document.getElementById("maChuyenKhoan");

        if (copyButton && copyFeedback && paymentCode) {

            copyButton.addEventListener(
                "click",
                async function () {

                    try {

                        const code =
                            paymentCode.textContent.trim();

                        await navigator.clipboard.writeText(code);

                        copyFeedback.className =
                            "small text-success mt-2";

                        copyFeedback.textContent =
                            "Đã sao chép mã đơn hàng.";

                    } catch (error) {

                        copyFeedback.className =
                            "shopping-field-error mt-2";

                        copyFeedback.textContent =
                            "Không sao chép được. Vui lòng sao chép thủ công.";
                    }
                }
            );
        }
    }

    if (document.readyState === "loading") {

        document.addEventListener(
            "DOMContentLoaded",
            khoiTaoThanhToan
        );

    } else {

        khoiTaoThanhToan();
    }

})();