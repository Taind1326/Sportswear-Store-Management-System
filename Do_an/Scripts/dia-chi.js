
(function () {
    "use strict";

    document.addEventListener("DOMContentLoaded", function () {

        var picker = document.getElementById("sportixDiaChiPicker");

        if (!picker) {
            return;
        }

        var urlTinh = picker.getAttribute("data-api-tinh");
        var urlPhuongXa = picker.getAttribute("data-api-phuong-xa");

        var inputTinh = document.getElementById("TinhThanh");
        var inputPhuongXa = document.getElementById("PhuongXa");

        var danhSachTinhElement =
            document.getElementById("DanhSachTinhThanh");

        var danhSachXaElement =
            document.getElementById("DanhSachPhuongXa");

        var danhSachTinh = [];
        var danhSachXa = [];

        var tinhDaChon = null;
        var xaDaChon = null;

        var dangTaiTinh = false;
        var dangTaiXa = false;

        var duLieuTinhSanSang = false;

        var giaTriTinhBanDau = inputTinh.value.trim();
        var giaTriXaBanDau = inputPhuongXa.value.trim();

        var form = picker.closest("form");

        // =================================================
        // BO DAU DE TIM KIEM
        // Ho tro ca tim kiem khong dau.
        // =================================================

        function chuanHoaTimKiem(value) {
            return String(value || "")
                .toLowerCase()
                .normalize("NFD")
                .replace(/[\u0300-\u036f]/g, "")
                .replace(/đ/g, "d")
                .trim();
        }

        // =================================================
        // THONG BAO CHO BAN DO OSM
        // =================================================

        function thongBaoMapChuyenKhuVuc(query, zoom) {

            document.dispatchEvent(
                new CustomEvent("sportix:region-selected", {
                    detail: {
                        query: query,
                        zoom: zoom
                    }
                })
            );
        }

        // =================================================
        // TAO NUT TRONG DROPDOWN
        // =================================================

        function hienThiDanhSach(
            element,
            danhSach,
            tuKhoa,
            layTen,
            khiChon
        ) {
            element.innerHTML = "";

            var tuKhoaChuanHoa =
                chuanHoaTimKiem(tuKhoa);

            var ketQua = danhSach.filter(function (item) {
                return chuanHoaTimKiem(layTen(item))
                    .includes(tuKhoaChuanHoa);
            });

            if (ketQua.length === 0) {
                var thongBao = document.createElement("div");

                thongBao.className =
                    "list-group-item text-secondary small";

                thongBao.textContent =
                    "Không tìm thấy kết quả phù hợp.";

                element.appendChild(thongBao);
                element.classList.add("diachi-open");

                return;
            }

            ketQua.slice(0, 100).forEach(function (item) {

                var button = document.createElement("button");

                button.type = "button";

                button.className =
                    "list-group-item list-group-item-action";

                button.textContent = layTen(item);

                button.addEventListener("mousedown", function (event) {
                    event.preventDefault();
                });

                button.addEventListener("click", function () {
                    khiChon(item);
                });

                element.appendChild(button);
            });

            element.classList.add("diachi-open");
        }

        function dongDropdown(element) {
            element.classList.remove("diachi-open");
        }

        // =================================================
        // TAI DANH SACH TINH
        // =================================================

        async function taiDanhSachTinh() {

            if (duLieuTinhSanSang) {
                return danhSachTinh;
            }

            if (dangTaiTinh) {
                while (dangTaiTinh) {
                    await new Promise(function (resolve) {
                        setTimeout(resolve, 100);
                    });
                }

                return danhSachTinh;
            }

            dangTaiTinh = true;

            try {

                var response = await fetch(urlTinh, {
                    method: "GET",
                    headers: {
                        "Accept": "application/json"
                    }
                });

                if (!response.ok) {
                    throw new Error("Không tải được tỉnh/thành.");
                }

                var data = await response.json();

                if (!Array.isArray(data)) {
                    throw new Error("Dữ liệu tỉnh/thành không hợp lệ.");
                }

                danhSachTinh = data;

                duLieuTinhSanSang = true;

                return danhSachTinh;

            } finally {
                dangTaiTinh = false;
            }
        }

        // =================================================
        // TAI DANH SACH XA THEO TINH
        // =================================================

        async function taiDanhSachXa(maTinh) {

            dangTaiXa = true;

            inputPhuongXa.disabled = true;

            inputPhuongXa.value = "";

            inputPhuongXa.placeholder =
                "Đang tải danh sách phường/xã...";

            danhSachXa = [];

            xaDaChon = null;

            try {

                var response = await fetch(
                    urlPhuongXa +
                    encodeURIComponent(maTinh),
                    {
                        method: "GET",
                        headers: {
                            "Accept": "application/json"
                        }
                    }
                );

                if (!response.ok) {
                    throw new Error("Không tải được phường/xã.");
                }

                var data = await response.json();

                if (!Array.isArray(data)) {
                    throw new Error("Dữ liệu phường/xã không hợp lệ.");
                }

                danhSachXa = data;

                inputPhuongXa.disabled = false;

                inputPhuongXa.placeholder =
                    "Nhập để tìm phường/xã...";

            } finally {
                dangTaiXa = false;
            }
        }

        // =================================================
        // CHON TINH
        // =================================================

        async function chonTinh(tinh, tuDongFocus) {

            tinhDaChon = tinh;

            inputTinh.value =
                tinh.tenDayDu || tinh.ten;

            inputTinh.setCustomValidity("");

            dongDropdown(danhSachTinhElement);

            // Chuyen ban do den tinh/thanh pho da chon.
            thongBaoMapChuyenKhuVuc(
                inputTinh.value + ", Việt Nam",
                8
            );

            inputPhuongXa.value = "";

            inputPhuongXa.disabled = true;

            inputPhuongXa.setCustomValidity("");

            danhSachXa = [];

            xaDaChon = null;

            try {

                await taiDanhSachXa(tinh.ma);

                if (tuDongFocus) {
                    inputPhuongXa.focus();
                    hienThiDanhSachXa("");
                }

            } catch (error) {

                inputPhuongXa.disabled = true;

                inputPhuongXa.placeholder =
                    "Không tải được phường/xã. Vui lòng thử lại.";

                console.error(error);

            }
        }

        // =================================================
        // CHON XA
        // =================================================

        function chonXa(xa) {

            xaDaChon = xa;

            inputPhuongXa.value = xa.ten;

            inputPhuongXa.setCustomValidity("");

            dongDropdown(danhSachXaElement);

            var tenTinh = tinhDaChon
                ? (tinhDaChon.tenDayDu || tinhDaChon.ten)
                : inputTinh.value;

            // Chuyen ban do den phuong/xa da chon.
            thongBaoMapChuyenKhuVuc(
                xa.ten + ", " + tenTinh + ", Việt Nam",
                13
            );
        }

        // =================================================
        // HIEN THI DROPDOWN TINH
        // =================================================

        function hienThiDanhSachTinh(tuKhoa) {

            hienThiDanhSach(
                danhSachTinhElement,
                danhSachTinh,
                tuKhoa,
                function (item) {
                    return item.tenDayDu || item.ten;
                },
                function (item) {
                    chonTinh(item, true);
                }
            );
        }

        // =================================================
        // HIEN THI DROPDOWN XA
        // =================================================

        function hienThiDanhSachXa(tuKhoa) {

            hienThiDanhSach(
                danhSachXaElement,
                danhSachXa,
                tuKhoa,
                function (item) {
                    return item.ten;
                },
                chonXa
            );
        }

        // =================================================
        // TINH: FOCUS
        // =================================================

        inputTinh.addEventListener("focus", async function () {

            try {
                await taiDanhSachTinh();

                hienThiDanhSachTinh(inputTinh.value);

            } catch (error) {
                console.error(error);

                danhSachTinhElement.innerHTML =
                    '<div class="list-group-item text-danger">' +
                    'Không tải được tỉnh/thành. Vui lòng thử lại.' +
                    '</div>';

                danhSachTinhElement.classList.add("diachi-open");
            }

        });

        // =================================================
        // TINH: INPUT / LOC
        // =================================================

        inputTinh.addEventListener("input", async function () {

            tinhDaChon = null;

            xaDaChon = null;

            inputTinh.setCustomValidity("");

            inputPhuongXa.value = "";

            inputPhuongXa.disabled = true;

            inputPhuongXa.placeholder =
                "Vui lòng chọn tỉnh/thành trước";

            danhSachXa = [];

            dongDropdown(danhSachXaElement);

            try {

                await taiDanhSachTinh();

                hienThiDanhSachTinh(inputTinh.value);

            } catch (error) {
                console.error(error);
            }

        });

        // =================================================
        // XA: FOCUS
        // =================================================

        inputPhuongXa.addEventListener("focus", function () {

            if (!tinhDaChon || dangTaiXa) {
                return;
            }

            hienThiDanhSachXa(inputPhuongXa.value);
        });

        // =================================================
        // XA: INPUT / LOC
        // =================================================

        inputPhuongXa.addEventListener("input", function () {

            xaDaChon = null;

            inputPhuongXa.setCustomValidity("");

            if (tinhDaChon) {
                hienThiDanhSachXa(inputPhuongXa.value);
            }

        });

        // =================================================
        // VALIDATE KHI GUI FORM
        // =================================================

        inputTinh.addEventListener("invalid", function () {

            if (!tinhDaChon) {
                inputTinh.setCustomValidity(
                    "Vui lòng chọn tỉnh/thành từ danh sách."
                );
            }

        });

        inputPhuongXa.addEventListener("invalid", function () {

            if (!xaDaChon) {
                inputPhuongXa.setCustomValidity(
                    "Vui lòng chọn phường/xã từ danh sách."
                );
            }

        });

        if (form) {

            form.addEventListener("submit", function (event) {

                if (!tinhDaChon) {

                    event.preventDefault();

                    inputTinh.setCustomValidity(
                        "Vui lòng chọn tỉnh/thành từ danh sách."
                    );

                    inputTinh.reportValidity();

                    return;
                }

                if (!xaDaChon) {

                    event.preventDefault();

                    inputPhuongXa.setCustomValidity(
                        "Vui lòng chọn phường/xã từ danh sách."
                    );

                    inputPhuongXa.reportValidity();

                }

            });

        }

        // =================================================
        // DONG DROPDOWN KHI CLICK BEN NGOAI
        // =================================================

        document.addEventListener("click", function (event) {

            if (!picker.contains(event.target)) {
                dongDropdown(danhSachTinhElement);
                dongDropdown(danhSachXaElement);
            }

        });

        // =================================================
        // KHOI PHUC GIA TRI KHI TAI LAI TRANG
        // =================================================

        async function khoiPhucDiaChi() {

            if (!giaTriTinhBanDau) {
                return;
            }

            try {

                await taiDanhSachTinh();

                var tinh = danhSachTinh.find(function (item) {

                    return item.tenDayDu === giaTriTinhBanDau ||
                        item.ten === giaTriTinhBanDau;

                });

                if (!tinh) {
                    return;
                }

                await chonTinh(tinh, false);

                if (!giaTriXaBanDau) {
                    return;
                }

                var xa = danhSachXa.find(function (item) {

                    return item.ten === giaTriXaBanDau;

                });

                if (xa) {
                    chonXa(xa);
                }

            } catch (error) {

                console.error(
                    "Không thể khôi phục địa chỉ:",
                    error
                );

            }

        }

        khoiPhucDiaChi();

    });

})();
