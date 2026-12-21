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
        // CAC TRUONG TREN CHECKOUT
        // =================================================

        var selectDiaChiDaLuu =
            document.getElementById("MaDiaChiDaChon");

        var inputHoTen =
            document.getElementById("HoTenNguoiNhan");

        var inputSoDienThoai =
            document.getElementById("SoDienThoai");

        var inputDiaChiCuThe =
            document.getElementById("DiaChiCuThe");

        var inputViDo =
            document.getElementById("ViDo");

        var inputKinhDo =
            document.getElementById("KinhDo");

        var thongBaoBanDo =
            document.getElementById("checkoutMapMessage");

        var dangNapDiaChiDaLuu = false;

        // =================================================
        // BO DAU DE TIM KIEM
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
        // PHAT SU KIEN CHO CAC SCRIPT CHECKOUT
        // =================================================

        function phatSuKienCapNhat(input) {

            if (!input) {
                return;
            }

            input.dispatchEvent(
                new Event("input", { bubbles: true })
            );

            input.dispatchEvent(
                new Event("change", { bubbles: true })
            );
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

            // Bo qua khi dang tu dong nap dia chi da luu.
            if (dangNapDiaChiDaLuu) {
                return;
            }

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

            if (dangNapDiaChiDaLuu) {
                return;
            }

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
        // TIM TINH / XA TU DIA CHI DA LUU
        // =================================================

        function timTinhTheoTen(tenTinh) {

            var tenCanTim =
                chuanHoaTimKiem(tenTinh);

            return danhSachTinh.find(function (item) {

                var tenDayDu = item.tenDayDu || item.ten || "";

                return chuanHoaTimKiem(tenDayDu) === tenCanTim ||
                    chuanHoaTimKiem(item.ten) === tenCanTim;

            });
        }

        function timXaTheoTen(tenXa) {

            var tenCanTim =
                chuanHoaTimKiem(tenXa);

            return danhSachXa.find(function (item) {

                return chuanHoaTimKiem(item.ten) === tenCanTim;

            });
        }

        // =================================================
        // XOA TRANG THAI DIA CHI
        // =================================================

        function xoaThongTinDiaChiDaChon() {

            tinhDaChon = null;
            xaDaChon = null;

            danhSachXa = [];

            inputTinh.value = "";

            inputTinh.setCustomValidity("");

            inputPhuongXa.value = "";

            inputPhuongXa.disabled = true;

            inputPhuongXa.placeholder =
                "Vui lòng chọn tỉnh/thành trước";

            inputPhuongXa.setCustomValidity("");

            dongDropdown(danhSachTinhElement);
            dongDropdown(danhSachXaElement);
        }

        // =================================================
        // NAP DIA CHI DA LUU
        // =================================================

        async function napDiaChiDaLuu(option) {

            // Nguoi dung chon nhap dia chi moi.
            if (!option || !option.value) {

                dangNapDiaChiDaLuu = true;

                try {

                    if (inputHoTen) inputHoTen.value = "";
                    if (inputSoDienThoai) inputSoDienThoai.value = "";
                    if (inputDiaChiCuThe) inputDiaChiCuThe.value = "";

                    xoaThongTinDiaChiDaChon();

                    phatSuKienCapNhat(inputHoTen);
                    phatSuKienCapNhat(inputSoDienThoai);
                    phatSuKienCapNhat(inputTinh);
                    phatSuKienCapNhat(inputPhuongXa);
                    phatSuKienCapNhat(inputDiaChiCuThe);

                    // Xoa toa do cu.
                    if (inputViDo) inputViDo.value = "";
                    if (inputKinhDo) inputKinhDo.value = "";

                    if (thongBaoBanDo) {
                        thongBaoBanDo.textContent =
                            "Chọn lại vị trí giao hàng trên bản đồ nếu cần.";
                    }

                } finally {
                    dangNapDiaChiDaLuu = false;
                }

                return;
            }

            var hoTen = option.dataset.hoTen || "";

            var soDienThoai =
                option.dataset.soDienThoai || "";

            var tenTinh =
                option.dataset.tinhThanh || "";

            var tenXa =
                option.dataset.phuongXa || "";

            var diaChiCuThe =
                option.dataset.diaChiCuThe || "";

            dangNapDiaChiDaLuu = true;

            try {

                // 1. Nap thong tin nguoi nhan.
                if (inputHoTen) {
                    inputHoTen.value = hoTen;
                }

                if (inputSoDienThoai) {
                    inputSoDienThoai.value = soDienThoai;
                }

                if (inputDiaChiCuThe) {
                    inputDiaChiCuThe.value = diaChiCuThe;
                }

                phatSuKienCapNhat(inputHoTen);
                phatSuKienCapNhat(inputSoDienThoai);
                phatSuKienCapNhat(inputDiaChiCuThe);

                // 2. Xoa toa do cu vi bang DiaChi
                // khong luu vi do va kinh do.
                if (inputViDo) inputViDo.value = "";
                if (inputKinhDo) inputKinhDo.value = "";

                if (thongBaoBanDo) {
                    thongBaoBanDo.textContent =
                        "Địa chỉ đã thay đổi. Bạn có thể chọn lại vị trí trên bản đồ.";
                }

                // 3. Nap ten tinh va cap nhat phi van chuyen.
                inputTinh.value = tenTinh;

                inputTinh.setCustomValidity("");

                phatSuKienCapNhat(inputTinh);

                // 4. Lay du lieu tinh tu API.
                await taiDanhSachTinh();

                var tinh = timTinhTheoTen(tenTinh);

                if (!tinh) {

                    tinhDaChon = null;
                    xaDaChon = null;

                    danhSachXa = [];

                    inputPhuongXa.value = tenXa;

                    inputPhuongXa.disabled = false;

                    inputTinh.setCustomValidity(
                        "Không tìm thấy tỉnh/thành trong danh sách. Vui lòng chọn lại."
                    );

                    inputPhuongXa.setCustomValidity(
                        "Vui lòng chọn phường/xã từ danh sách."
                    );

                    phatSuKienCapNhat(inputPhuongXa);

                    return;
                }

                // 5. Chon tinh tu API va tai phuong xa.
                await chonTinh(tinh, false);

                // 6. Tim phuong xa tu API.
                var xa = timXaTheoTen(tenXa);

                if (xa) {

                    chonXa(xa);

                } else {

                    xaDaChon = null;

                    inputPhuongXa.value = tenXa;

                    inputPhuongXa.disabled = false;

                    inputPhuongXa.setCustomValidity(
                        "Vui lòng chọn phường/xã từ danh sách."
                    );

                }

                phatSuKienCapNhat(inputPhuongXa);

            } catch (error) {

                console.error(
                    "Không thể nạp địa chỉ đã lưu:",
                    error
                );

                inputTinh.setCustomValidity(
                    "Không thể tải danh sách tỉnh/thành. Vui lòng thử lại."
                );

            } finally {

                dangNapDiaChiDaLuu = false;

            }
        }

        // =================================================
        // SU KIEN CHON DIA CHI DA LUU
        // =================================================

        if (selectDiaChiDaLuu) {

            selectDiaChiDaLuu.addEventListener("change", function () {

                var option = selectDiaChiDaLuu.options[
                    selectDiaChiDaLuu.selectedIndex
                ];

                napDiaChiDaLuu(option);

            });

            // Neu nguoi dung tu sua thong tin,
            // bo trang thai dang chon dia chi da luu.
            [
                inputHoTen,
                inputSoDienThoai,
                inputTinh,
                inputPhuongXa,
                inputDiaChiCuThe
            ].forEach(function (input) {

                if (!input) return;

                input.addEventListener("input", function () {

                    if (!dangNapDiaChiDaLuu &&
                        selectDiaChiDaLuu.value) {

                        selectDiaChiDaLuu.value = "";

                    }

                });

            });
        }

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