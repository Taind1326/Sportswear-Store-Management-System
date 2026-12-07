
        (function () {
            "use strict";

            const trang = document.getElementById("chiTietSanPham");

            if (!trang) return;

            const anhLon = document.getElementById("anhSanPham");
            const gia = document.getElementById("giaSanPham");
            const ton = document.getElementById("tonSanPham");
            const huongDan = document.getElementById("huongDanChonMau");

            const vungSoLuong = document.getElementById("vungSoLuong");
            const soLuong = document.getElementById("soLuongSanPham");
            const maBienThe = document.getElementById("maBienTheDangChon");

            const formThemGioHang = document.getElementById("formThemGioHang");

            const anhNho = trang.querySelectorAll("[data-anh]");
            const cacMau = trang.querySelectorAll("[data-mau]");
            const cacNhomSize = trang.querySelectorAll("[data-nhom-size]");
            const cacSize = trang.querySelectorAll("[data-bien-the]");

            const dinhDang = new Intl.NumberFormat("vi-VN");

            if (soLuong) {
                soLuong.addEventListener("input", function () {
                    document.getElementById("loiSoLuongSanPham").textContent = "";
                    soLuong.removeAttribute("aria-invalid");
                });
            }
            let mauDangChon = null;
            let lanChon = 0;

            function doiAnh(duongDan) {
                if (!anhLon || !duongDan) return;

                anhLon.src = duongDan;

                anhNho.forEach(function (nut) {
                    nut.setAttribute(
                        "aria-pressed",
                        String(nut.dataset.anh === duongDan)
                    );
                });
            }

            function xoaLuaChonSoLuong() {
                if (!vungSoLuong || !soLuong || !maBienThe) return;

                vungSoLuong.hidden = true;
                soLuong.disabled = true;
                soLuong.value = 1;
                soLuong.removeAttribute("max");
                maBienThe.value = "";
            }

            // Kiểm tra dữ liệu trước khi gửi giỏ hàng.
            if (formThemGioHang) {
                formThemGioHang.addEventListener("submit", function (event) {

                    const maBienTheChon = Number(maBienThe.value);
                    const soLuongChon = Number(soLuong.value);
                    const soLuongToiDa = Number(soLuong.max);

                    if (
                        !Number.isInteger(maBienTheChon) ||
                        maBienTheChon <= 0 ||
                        !Number.isInteger(soLuongChon) ||
                        soLuongChon < 1 ||
                        !Number.isInteger(soLuongToiDa) ||
                        soLuongChon > soLuongToiDa
                    ) {
                        event.preventDefault();

                        const loi = document.getElementById("loiSoLuongSanPham");
                        loi.textContent = "Vui lòng chọn phân loại và số lượng hợp lệ.";
                        soLuong.setAttribute("aria-invalid", "true");
                    }
                });
            }

            // Chọn ảnh thu nhỏ.
            anhNho.forEach(function (nut) {

                nut.addEventListener("click", function () {
                    doiAnh(nut.dataset.anh);
                });

            });

            // Chọn màu sắc.
            cacMau.forEach(function (nut) {

                nut.addEventListener("click", function () {

                    lanChon++;

                    xoaLuaChonSoLuong();

                    mauDangChon = mauDangChon === nut ? null : nut;

                    cacMau.forEach(function (mau) {

                        mau.setAttribute(
                            "aria-pressed",
                            String(mau === mauDangChon)
                        );

                    });

                    cacNhomSize.forEach(function (nhom) {

                        nhom.hidden = !mauDangChon ||
                            nhom.dataset.nhomSize !== mauDangChon.dataset.mau;

                    });

                    cacSize.forEach(function (size) {

                        size.setAttribute("aria-pressed", "false");

                    });

                    if (huongDan) {
                        huongDan.hidden = !!mauDangChon;
                    }

                    if (gia) {
                        gia.textContent = trang.dataset.giaBanDau;
                    }

                    if (ton) {
                        ton.textContent = mauDangChon
                            ? "Chọn kích cỡ để xem giá và tồn kho."
                            : "";
                    }

                    doiAnh(
                        mauDangChon
                            ? mauDangChon.dataset.anhMau
                            : trang.dataset.anhMacDinh
                    );

                });

            });

            // Chọn kích cỡ và kiểm tra tồn kho.
            cacSize.forEach(function (nut) {

                nut.addEventListener("click", async function () {

                    const yeuCau = ++lanChon;

                    xoaLuaChonSoLuong();

                    cacSize.forEach(function (size) {

                        size.setAttribute(
                            "aria-pressed",
                            String(size === nut)
                        );

                    });

                    if (gia) {
                        gia.textContent = trang.dataset.giaBanDau;
                    }

                    if (ton) {
                        ton.textContent = "Đang kiểm tra tồn kho…";
                    }

                    try {

                        const url = new URL(
                            trang.dataset.api,
                            window.location.href
                        );

                        url.searchParams.set(
                            "maBienThe",
                            nut.dataset.bienThe
                        );

                        const response = await fetch(url, {
                            cache: "no-store"
                        });

                        if (yeuCau !== lanChon) return;

                        if (response.status === 404) {

                            if (ton) {
                                ton.textContent = "Phân loại này không còn bán.";
                            }

                            nut.disabled = true;

                            return;
                        }

                        if (!response.ok) {
                            throw new Error("Không tải được phân loại.");
                        }

                        const bienThe = await response.json();

                        if (yeuCau !== lanChon) return;

                        if (gia) {

                            gia.textContent =
                                dinhDang.format(bienThe.GiaSauGiam) + " đ";

                        }

                        if (ton) {

                            ton.textContent = bienThe.ConHang
                                ? "Còn " +
                                dinhDang.format(bienThe.SoLuongTon) +
                                " sản phẩm"
                                : "Hết hàng";

                        }

                        if (!soLuong || !maBienThe || !vungSoLuong) return;

                        if (bienThe.ConHang && bienThe.SoLuongTon > 0) {

                            soLuong.max = bienThe.SoLuongTon;
                            soLuong.value = 1;
                            soLuong.disabled = false;

                            maBienThe.value = bienThe.MaBienThe;

                            vungSoLuong.hidden = false;

                        } else {

                            nut.disabled = true;

                        }

                    } catch (error) {

                        if (yeuCau === lanChon && ton) {

                            ton.textContent =
                                "Chưa tải được giá và tồn kho. Mời bạn chọn lại kích cỡ.";

                        }

                    }

                });

            });

        })();
    