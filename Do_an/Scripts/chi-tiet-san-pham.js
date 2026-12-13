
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


            // Đọc thông tin sản phẩm từ API; giữ nguyên form và sự kiện chọn mua.
            async function taiThongTinSanPham() {
                if (!trang.dataset.api) return;

                const thongTin = trang.querySelector(".detail-info");
                if (!thongTin) return;

                const loi = document.createElement("p");
                loi.className = "shopping-field-error";
                loi.setAttribute("role", "status");
                loi.hidden = true;
                thongTin.appendChild(loi);

                try {
                    const url = new URL(trang.dataset.api, window.location.href);
                    // URL phân loại đã được Razor tạo đúng cả khi chạy trong thư mục con.
                    if (!/\/phanloai\/?$/.test(url.pathname)) return;
                    url.pathname = url.pathname.replace(/\/phanloai\/?$/, "");
                    url.search = "";
                    url.hash = "";

                    const response = await fetch(url, {
                        cache: "no-store",
                        credentials: "same-origin",
                        headers: { Accept: "application/json" }
                    });
                    if (!response.ok) {
                        throw new Error(response.status === 404
                            ? "Sản phẩm không còn được bán. Vui lòng quay lại danh sách."
                            : "Chưa tải được thông tin mới nhất. Vui lòng tải lại trang.");
                    }

                    const sanPham = await response.json();
                    if (!sanPham || typeof sanPham.TenSanPham !== "string" ||
                        !Array.isArray(sanPham.PhanLoais)) {
                        throw new Error("Thông tin sản phẩm chưa hợp lệ. Vui lòng tải lại trang.");
                    }

                    const ten = thongTin.querySelector("h1");
                    if (ten) ten.textContent = sanPham.TenSanPham;
                    if (anhLon) anhLon.alt = sanPham.TenSanPham;

                    let thuongHieu = thongTin.querySelector("p.text-secondary.mb-3");
                    if (!thuongHieu && sanPham.TenThuongHieu && ten) {
                        thuongHieu = document.createElement("p");
                        thuongHieu.className = "text-secondary mb-3";
                        ten.insertAdjacentElement("afterend", thuongHieu);
                    }
                    if (thuongHieu) {
                        thuongHieu.textContent = sanPham.TenThuongHieu || "";
                        thuongHieu.hidden = !sanPham.TenThuongHieu;
                    }

                    let moTa = trang.querySelector(".detail-description");
                    if (!moTa && sanPham.MoTa) {
                        moTa = document.createElement("section");
                        moTa.className = "detail-description mt-4";
                        moTa.setAttribute("aria-labelledby", "tieuDeMoTa");
                        const tieuDe = document.createElement("h2");
                        tieuDe.id = "tieuDeMoTa";
                        tieuDe.className = "h5 fw-bold mb-3";
                        tieuDe.textContent = "Thông tin sản phẩm";
                        moTa.appendChild(tieuDe);
                        moTa.appendChild(document.createElement("p"));
                        trang.appendChild(moTa);
                    }
                    if (moTa) {
                        moTa.querySelector("p").textContent = sanPham.MoTa || "";
                        moTa.hidden = !sanPham.MoTa || !sanPham.MoTa.trim();
                    }

                    const cacGia = sanPham.PhanLoais.map(function (phanLoai) {
                        return phanLoai.GiaSauGiam;
                    });
                    if (cacGia.every(function (giaBan) {
                        return typeof giaBan === "number" && Number.isFinite(giaBan) && giaBan >= 0;
                    })) {
                        let giaBanDau = "Chưa có phân loại đang bán";
                        if (cacGia.length) {
                            const thapNhat = Math.min.apply(null, cacGia);
                            const caoNhat = Math.max.apply(null, cacGia);
                            giaBanDau = dinhDang.format(thapNhat) + " đ";
                            if (thapNhat !== caoNhat) {
                                giaBanDau += " – " + dinhDang.format(caoNhat) + " đ";
                            }
                        }
                        trang.dataset.giaBanDau = giaBanDau;
                        // Không ghi đè giá của kích cỡ khách đã chọn trong lúc API đang tải.
                        if (gia && lanChon === 0) gia.textContent = giaBanDau;
                    }
                } catch (error) {
                    loi.textContent = error.message || "Chưa tải được thông tin sản phẩm.";
                    loi.hidden = false;
                }
            }

            // Khôi phục link bộ lọc; chỉ chấp nhận đường dẫn cùng website.
            try {
                const urlCu = sessionStorage.getItem("dsSanPham");
                const link = trang.querySelector('nav[aria-label="Đường dẫn"] a');
                if (urlCu && link) {
                    const url = new URL(urlCu, window.location.href);
                    if (url.origin === window.location.origin) link.setAttribute("href", url.href);
                }
            } catch (error) { }

            taiThongTinSanPham();

        })();
    