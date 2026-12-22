
(function () {
    "use strict";

    var trang = document.getElementById("chiTietSanPham");

    if (!trang) return;

    // Tranh gan su kien hai lan neu script bi nap trung.
    if (trang.dataset.chiTietScriptInitialized === "true") {
        return;
    }

    trang.dataset.chiTietScriptInitialized = "true";

    var anhLon = document.getElementById("anhSanPham");
    var gia = document.getElementById("giaSanPham");
    var ton = document.getElementById("tonSanPham");
    var huongDan = document.getElementById("huongDanChonMau");

    var vungSoLuong = document.getElementById("vungSoLuong");
    var soLuong = document.getElementById("soLuongSanPham");
    var maBienThe = document.getElementById("maBienTheDangChon");

    var formThemGioHang =
        document.getElementById("formThemGioHang");

    var btnMuaNgay =
        document.getElementById("btnMuaNgay");

    var thongBaoThemGioHang =
        document.getElementById("thongBaoThemGioHang");

    var loiSoLuong =
        document.getElementById("loiSoLuongSanPham");

    var anhNho = trang.querySelectorAll("[data-anh]");
    var cacMau = trang.querySelectorAll("[data-mau]");
    var cacNhomSize = trang.querySelectorAll("[data-nhom-size]");
    var cacSize = trang.querySelectorAll("[data-bien-the]");

    var dinhDang = new Intl.NumberFormat("vi-VN");

    var mauDangChon = null;
    var lanChon = 0;
    var dangMuaNgay = false;
    var timeoutThongBao = null;

    var noiDungNutMuaBanDau = btnMuaNgay
        ? btnMuaNgay.innerHTML
        : "";

    // Luu action them gio hang ban dau.
    var actionThemGioHangBanDau = formThemGioHang
        ? formThemGioHang.getAttribute("action")
        : null;

    // =========================================================
    // THONG BAO
    // =========================================================

    function hienThiThongBao(noiDung, thanhCong) {
        if (!thongBaoThemGioHang) return;

        thongBaoThemGioHang.textContent = noiDung || "";

        thongBaoThemGioHang.classList.toggle(
            "detail-cart-toast-success",
            !!thanhCong
        );

        thongBaoThemGioHang.classList.toggle(
            "detail-cart-toast-error",
            !thanhCong
        );

        thongBaoThemGioHang.hidden = false;

        if (timeoutThongBao) {
            window.clearTimeout(timeoutThongBao);
        }

        timeoutThongBao = window.setTimeout(function () {
            thongBaoThemGioHang.hidden = true;
        }, 4500);
    }

    function hienThiLoiChonPhanLoai(noiDung) {
        if (loiSoLuong) {
            loiSoLuong.textContent = noiDung || "";
        }

        if (soLuong) {
            soLuong.setAttribute("aria-invalid", "true");
            soLuong.focus();
        }
    }

    function xoaLoiChonPhanLoai() {
        if (loiSoLuong) {
            loiSoLuong.textContent = "";
        }

        if (soLuong) {
            soLuong.removeAttribute("aria-invalid");
        }
    }

    // =========================================================
    // ANH SAN PHAM
    // =========================================================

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

    // =========================================================
    // XOA LUA CHON PHAN LOAI
    // =========================================================

    function xoaLuaChonSoLuong() {
        if (!vungSoLuong || !soLuong || !maBienThe) return;

        vungSoLuong.hidden = true;

        soLuong.disabled = true;
        soLuong.value = 1;

        soLuong.removeAttribute("max");

        maBienThe.value = "";

        xoaLoiChonPhanLoai();
    }

    // =========================================================
    // KIEM TRA MAU, SIZE VA SO LUONG
    // =========================================================

    function kiemTraThongTinDatHang() {
        var maBienTheChon = Number(
            maBienThe ? maBienThe.value : 0
        );

        var soLuongChon = Number(
            soLuong ? soLuong.value : 0
        );

        var soLuongToiDa = Number(
            soLuong ? soLuong.max : 0
        );

        if (
            !formThemGioHang ||
            !maBienThe ||
            !soLuong ||
            !Number.isInteger(maBienTheChon) ||
            maBienTheChon <= 0 ||
            soLuong.disabled ||
            !Number.isInteger(soLuongChon) ||
            soLuongChon < 1 ||
            !Number.isInteger(soLuongToiDa) ||
            soLuongToiDa < 1 ||
            soLuongChon > soLuongToiDa
        ) {
            hienThiLoiChonPhanLoai(
                "Vui lòng chọn màu, kích cỡ và số lượng hợp lệ."
            );

            return false;
        }

        xoaLoiChonPhanLoai();

        return true;
    }

    // =========================================================
    // TRANG THAI NUT MUA NGAY
    // =========================================================

    function datTrangThaiMuaNgay(dangTai) {
        dangMuaNgay = dangTai;

        if (!btnMuaNgay) return;

        btnMuaNgay.disabled = dangTai;

        btnMuaNgay.innerHTML = dangTai
            ? '<span class="spinner-border spinner-border-sm me-2" aria-hidden="true"></span>Đang chuyển đến đặt hàng...'
            : noiDungNutMuaBanDau;
    }

    // =========================================================
    // SO LUONG
    // =========================================================

    if (soLuong) {
        soLuong.addEventListener(
            "input",
            xoaLoiChonPhanLoai
        );

        soLuong.addEventListener(
            "change",
            xoaLoiChonPhanLoai
        );
    }

    // =========================================================
    // MUA NGAY
    //
    // POST TRUC TIEP DEN DonHang/MuaNgay.
    // KHONG GOI AJAX THEM GIO HANG.
    // KHONG CHUYEN DEN URL GIO HANG.
    // =========================================================

    if (btnMuaNgay) {
        btnMuaNgay.addEventListener("click", function () {

            if (dangMuaNgay) return;

            if (!formThemGioHang) {
                hienThiThongBao(
                    "Không tìm thấy biểu mẫu đặt hàng. Vui lòng tải lại trang.",
                    false
                );

                return;
            }

            if (!kiemTraThongTinDatHang()) {
                return;
            }

            var urlMuaNgay =
                formThemGioHang.getAttribute("data-url-mua-ngay");

            if (!urlMuaNgay) {
                hienThiThongBao(
                    "Không tìm thấy đường dẫn đặt hàng. Vui lòng tải lại trang.",
                    false
                );

                return;
            }

            // Kiem tra URL cung trang web.
            try {
                var urlHopLe = new URL(
                    urlMuaNgay,
                    window.location.href
                );

                if (urlHopLe.origin !== window.location.origin) {
                    hienThiThongBao(
                        "Đường dẫn đặt hàng không hợp lệ.",
                        false
                    );

                    return;
                }

                urlMuaNgay = urlHopLe.href;
            }
            catch (error) {
                hienThiThongBao(
                    "Đường dẫn đặt hàng không hợp lệ.",
                    false
                );

                return;
            }

            datTrangThaiMuaNgay(true);

            // Chuyen action sang DonHang/MuaNgay.
            formThemGioHang.setAttribute(
                "action",
                urlMuaNgay
            );

            // Native submit:
            // - Gui maBienThe.
            // - Gui soLuong.
            // - Gui AntiForgeryToken.
            // - Bo qua submit handler AJAX cua gio-hang-popup.js.
            // - Khong goi ThemAjax.
            HTMLFormElement.prototype.submit.call(
                formThemGioHang
            );
        });
    }

    // =========================================================
    // FORM THEM VAO GIO
    //
    // Khong chan submit neu du lieu hop le.
    // gio-hang-popup.js tiep tuc xu ly AJAX.
    // =========================================================

    if (formThemGioHang) {
        formThemGioHang.addEventListener(
            "submit",
            function (event) {

                if (!kiemTraThongTinDatHang()) {
                    event.preventDefault();
                    event.stopPropagation();
                }
            }
        );
    }

    // =========================================================
    // KHOI PHUC ACTION KHI QUAY LAI TRANG
    // =========================================================

    window.addEventListener("pageshow", function () {

        if (!formThemGioHang) return;

        if (actionThemGioHangBanDau !== null) {
            formThemGioHang.setAttribute(
                "action",
                actionThemGioHangBanDau
            );
        }

        datTrangThaiMuaNgay(false);
    });

    // =========================================================
    // ANH THU NHO
    // =========================================================

    anhNho.forEach(function (nut) {
        nut.addEventListener("click", function () {
            doiAnh(nut.dataset.anh);
        });
    });

    // =========================================================
    // CHON MAU
    // =========================================================

    cacMau.forEach(function (nut) {

        nut.addEventListener("click", function () {

            lanChon++;

            xoaLuaChonSoLuong();

            mauDangChon = mauDangChon === nut
                ? null
                : nut;

            cacMau.forEach(function (mau) {
                mau.setAttribute(
                    "aria-pressed",
                    String(mau === mauDangChon)
                );
            });

            cacNhomSize.forEach(function (nhom) {
                nhom.hidden =
                    !mauDangChon ||
                    nhom.dataset.nhomSize !==
                    mauDangChon.dataset.mau;
            });

            cacSize.forEach(function (size) {
                size.setAttribute(
                    "aria-pressed",
                    "false"
                );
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

    // =========================================================
    // CHON KICH CO VA KIEM TRA TON KHO QUA API
    // =========================================================

    cacSize.forEach(function (nut) {

        nut.addEventListener("click", async function () {

            var yeuCau = ++lanChon;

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
                var url = new URL(
                    trang.dataset.api,
                    window.location.href
                );

                url.searchParams.set(
                    "maBienThe",
                    nut.dataset.bienThe
                );

                var response = await fetch(url, {
                    cache: "no-store",
                    credentials: "same-origin",
                    headers: {
                        "Accept": "application/json"
                    }
                });

                if (yeuCau !== lanChon) return;

                if (response.status === 404) {
                    if (ton) {
                        ton.textContent =
                            "Phân loại này không còn bán.";
                    }

                    nut.disabled = true;

                    return;
                }

                if (!response.ok) {
                    throw new Error(
                        "Không tải được phân loại."
                    );
                }

                var bienThe = await response.json();

                if (yeuCau !== lanChon) return;

                if (gia) {
                    gia.textContent =
                        dinhDang.format(
                            bienThe.GiaSauGiam
                        ) + " đ";
                }

                if (ton) {
                    ton.textContent = bienThe.ConHang
                        ? "Còn " +
                        dinhDang.format(
                            bienThe.SoLuongTon
                        ) +
                        " sản phẩm"
                        : "Hết hàng";
                }

                if (!soLuong || !maBienThe || !vungSoLuong) {
                    return;
                }

                if (
                    bienThe.ConHang &&
                    bienThe.SoLuongTon > 0
                ) {
                    soLuong.max = bienThe.SoLuongTon;
                    soLuong.value = 1;
                    soLuong.disabled = false;

                    maBienThe.value = bienThe.MaBienThe;

                    vungSoLuong.hidden = false;
                }
                else {
                    nut.disabled = true;
                }
            }
            catch (error) {

                if (yeuCau === lanChon && ton) {
                    ton.textContent =
                        "Chưa tải được giá và tồn kho. Vui lòng chọn lại kích cỡ.";
                }
            }
        });
    });

    // =========================================================
    // DOC THONG TIN SAN PHAM MOI NHAT QUA API
    // =========================================================

    async function taiThongTinSanPham() {

        if (!trang.dataset.api) return;

        var thongTin =
            trang.querySelector(".detail-info");

        if (!thongTin) return;

        var loi = document.createElement("p");

        loi.className = "shopping-field-error";
        loi.setAttribute("role", "status");
        loi.hidden = true;

        thongTin.appendChild(loi);

        try {
            var url = new URL(
                trang.dataset.api,
                window.location.href
            );

            if (!/\/phanloai\/?$/.test(url.pathname)) {
                return;
            }

            url.pathname = url.pathname.replace(
                /\/phanloai\/?$/,
                ""
            );

            url.search = "";
            url.hash = "";

            var response = await fetch(url, {
                cache: "no-store",
                credentials: "same-origin",
                headers: {
                    "Accept": "application/json"
                }
            });

            if (!response.ok) {
                throw new Error(
                    response.status === 404
                        ? "Sản phẩm không còn được bán. Vui lòng quay lại danh sách."
                        : "Chưa tải được thông tin mới nhất. Vui lòng tải lại trang."
                );
            }

            var sanPham = await response.json();

            if (
                !sanPham ||
                typeof sanPham.TenSanPham !== "string" ||
                !Array.isArray(sanPham.PhanLoais)
            ) {
                throw new Error(
                    "Thông tin sản phẩm chưa hợp lệ. Vui lòng tải lại trang."
                );
            }

            var ten = thongTin.querySelector("h1");

            if (ten) {
                ten.textContent = sanPham.TenSanPham;
            }

            if (anhLon) {
                anhLon.alt = sanPham.TenSanPham;
            }

            var thuongHieu =
                thongTin.querySelector(
                    "p.text-secondary.mb-3"
                );

            if (
                !thuongHieu &&
                sanPham.TenThuongHieu &&
                ten
            ) {
                thuongHieu = document.createElement("p");

                thuongHieu.className =
                    "text-secondary mb-3";

                ten.insertAdjacentElement(
                    "afterend",
                    thuongHieu
                );
            }

            if (thuongHieu) {
                thuongHieu.textContent =
                    sanPham.TenThuongHieu || "";

                thuongHieu.hidden =
                    !sanPham.TenThuongHieu;
            }

            var moTa =
                trang.querySelector(".detail-description");

            if (!moTa && sanPham.MoTa) {
                moTa = document.createElement("section");

                moTa.className =
                    "detail-description mt-4";

                moTa.setAttribute(
                    "aria-labelledby",
                    "tieuDeMoTa"
                );

                var tieuDe = document.createElement("h2");

                tieuDe.id = "tieuDeMoTa";
                tieuDe.className = "h5 fw-bold mb-3";
                tieuDe.textContent = "Thông tin sản phẩm";

                moTa.appendChild(tieuDe);
                moTa.appendChild(
                    document.createElement("p")
                );

                trang.appendChild(moTa);
            }

            if (moTa) {
                var noiDungMoTa =
                    moTa.querySelector("p");

                if (noiDungMoTa) {
                    noiDungMoTa.textContent =
                        sanPham.MoTa || "";
                }

                moTa.hidden =
                    !sanPham.MoTa ||
                    !sanPham.MoTa.trim();
            }

            var cacGia = sanPham.PhanLoais.map(
                function (phanLoai) {
                    return phanLoai.GiaSauGiam;
                }
            );

            if (
                cacGia.every(function (giaBan) {
                    return typeof giaBan === "number" &&
                        Number.isFinite(giaBan) &&
                        giaBan >= 0;
                })
            ) {
                var giaBanDau =
                    "Chưa có phân loại đang bán";

                if (cacGia.length) {
                    var thapNhat =
                        Math.min.apply(null, cacGia);

                    var caoNhat =
                        Math.max.apply(null, cacGia);

                    giaBanDau =
                        dinhDang.format(thapNhat) + " đ";

                    if (thapNhat !== caoNhat) {
                        giaBanDau +=
                            " – " +
                            dinhDang.format(caoNhat) +
                            " đ";
                    }
                }

                trang.dataset.giaBanDau =
                    giaBanDau;

                if (gia && lanChon === 0) {
                    gia.textContent = giaBanDau;
                }
            }
        }
        catch (error) {

            loi.textContent =
                error.message ||
                "Chưa tải được thông tin sản phẩm.";

            loi.hidden = false;
        }
    }

    // =========================================================
    // KHOI PHUC LINK QUAY VE DANH SACH SAN PHAM
    // =========================================================

    try {
        var urlCu =
            sessionStorage.getItem("dsSanPham");

        var linkDanhSach =
            trang.querySelector(
                'nav[aria-label="Đường dẫn"] a'
            );

        if (urlCu && linkDanhSach) {

            var urlHopLe = new URL(
                urlCu,
                window.location.href
            );

            if (
                urlHopLe.origin ===
                window.location.origin
            ) {
                linkDanhSach.setAttribute(
                    "href",
                    urlHopLe.href
                );
            }
        }
    }
    catch (error) {
        // Bo qua neu trinh duyet chan sessionStorage.
    }

    // Tai thong tin san pham khi mo trang.
    taiThongTinSanPham();

})();
