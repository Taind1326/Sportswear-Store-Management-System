(function () {
    "use strict";

    var trang = document.getElementById("chiTietSanPham");

    if (!trang) {
        return;
    }

    var anhLon = document.getElementById("anhSanPham");
    var gia = document.getElementById("giaSanPham");
    var ton = document.getElementById("tonSanPham");
    var huongDan = document.getElementById("huongDanChonMau");

    var vungSoLuong = document.getElementById("vungSoLuong");
    var soLuong = document.getElementById("soLuongSanPham");
    var maBienThe = document.getElementById("maBienTheDangChon");

    var formThemGioHang = document.getElementById("formThemGioHang");
    var hanhDong = document.getElementById("hanhDongGioHang");

    var btnThemGioHang = document.getElementById("btnThemGioHang");
    var btnMuaNgay = document.getElementById("btnMuaNgay");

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
    var dangThemGioHang = false;
    var timeoutThongBao = null;

    // Luu noi dung ban dau cua hai nut de khoi phuc khi bam Back.
    var noiDungNutThemBanDau = btnThemGioHang
        ? btnThemGioHang.innerHTML
        : "";

    var noiDungNutMuaBanDau = btnMuaNgay
        ? btnMuaNgay.innerHTML
        : "";

    // =========================================================
    // THONG BAO
    // =========================================================

    function hienThiThongBao(message, loai) {
        if (!thongBaoThemGioHang) {
            return;
        }

        thongBaoThemGioHang.textContent = message || "";

        thongBaoThemGioHang.classList.remove(
            "detail-cart-toast-success",
            "detail-cart-toast-error"
        );

        if (loai === "success") {
            thongBaoThemGioHang.classList.add(
                "detail-cart-toast-success"
            );
        } else {
            thongBaoThemGioHang.classList.add(
                "detail-cart-toast-error"
            );
        }

        thongBaoThemGioHang.hidden = false;

        if (timeoutThongBao) {
            window.clearTimeout(timeoutThongBao);
        }

        timeoutThongBao = window.setTimeout(function () {
            thongBaoThemGioHang.hidden = true;
        }, 4500);
    }

    function hienThiLoiChonPhanLoai(message) {
        if (loiSoLuong) {
            loiSoLuong.textContent = message || "";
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
        if (!anhLon || !duongDan) {
            return;
        }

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
        if (!vungSoLuong || !soLuong || !maBienThe) {
            return;
        }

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
            !Number.isInteger(maBienTheChon) ||
            maBienTheChon <= 0 ||
            !soLuong ||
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
    // CAP NHAT SO LUONG TREN BIEU TUONG GIO HANG
    // =========================================================

    function capNhatSoLuongTrenBieuTuongGioHang(soLuongMoi) {
        var badge = document.querySelector(
            'a[title="Giỏ hàng"] .badge'
        );

        if (
            badge &&
            soLuongMoi !== null &&
            soLuongMoi !== undefined
        ) {
            badge.textContent = String(soLuongMoi);
        }
    }

    // =========================================================
    // KHOI PHUC TRANG THAI HAI NUT
    // =========================================================

    function khoiPhucTrangThaiNut() {
        dangThemGioHang = false;

        if (btnThemGioHang) {
            btnThemGioHang.disabled = false;
            btnThemGioHang.innerHTML = noiDungNutThemBanDau;
        }

        if (btnMuaNgay) {
            btnMuaNgay.disabled = false;
            btnMuaNgay.innerHTML = noiDungNutMuaBanDau;
        }

        if (hanhDong) {
            hanhDong.value = "ThemGioHang";
        }
    }

    // =========================================================
    // SO LUONG
    // =========================================================

    if (soLuong) {
        soLuong.addEventListener("input", function () {
            xoaLoiChonPhanLoai();
        });
    }

    // =========================================================
    // 1. THEM VAO GIO HANG BANG AJAX
    // KHONG CHUYEN TRANG
    // =========================================================

    async function themVaoGioHang() {
        if (!formThemGioHang || !btnThemGioHang) {
            return;
        }

        if (dangThemGioHang) {
            return;
        }

        if (!kiemTraThongTinDatHang()) {
            return;
        }

        dangThemGioHang = true;

        if (hanhDong) {
            hanhDong.value = "ThemGioHang";
        }

        btnThemGioHang.disabled = true;

        btnThemGioHang.innerHTML =
            '<span class="spinner-border spinner-border-sm me-2" aria-hidden="true"></span>Đang thêm...';

        try {
            var duLieu = new FormData(formThemGioHang);

            // Dam bao gui dung action cho Controller.
            duLieu.set("hanhDong", "ThemGioHang");

            var response = await fetch(
                formThemGioHang.action,
                {
                    method: "POST",

                    headers: {
                        "X-Requested-With": "XMLHttpRequest",
                        "Accept": "application/json"
                    },

                    credentials: "same-origin",

                    body: duLieu
                }
            );

            if (response.redirected) {
                window.location.href = response.url;
                return;
            }

            var contentType =
                response.headers.get("content-type") || "";

            if (contentType.indexOf("application/json") === -1) {
                throw new Error(
                    "Máy chủ không trả về dữ liệu hợp lệ. Vui lòng tải lại trang và thử lại."
                );
            }

            var data = await response.json();

            if (data && data.redirectUrl) {
                window.location.href = data.redirectUrl;
                return;
            }

            if (!response.ok || !data || data.success !== true) {
                throw new Error(
                    data && data.message
                        ? data.message
                        : "Không thể thêm sản phẩm vào giỏ hàng."
                );
            }

            capNhatSoLuongTrenBieuTuongGioHang(data.soLuong);

            hienThiThongBao(
                data.message || "Đã thêm sản phẩm vào giỏ hàng.",
                "success"
            );

        } catch (error) {
            console.error(
                "Them gio hang error:",
                error
            );

            hienThiThongBao(
                error.message ||
                "Có lỗi khi thêm sản phẩm vào giỏ hàng.",
                "error"
            );

        } finally {
            dangThemGioHang = false;

            if (btnThemGioHang) {
                btnThemGioHang.disabled = false;
                btnThemGioHang.innerHTML = noiDungNutThemBanDau;
            }
        }
    }

    if (btnThemGioHang) {
        btnThemGioHang.addEventListener(
            "click",
            themVaoGioHang
        );
    }

    // =========================================================
    // 2. MUA NGAY
    // POST FORM THONG THUONG VA CHUYEN DEN CHECKOUT
    // =========================================================

    if (btnMuaNgay) {
        btnMuaNgay.addEventListener("click", function () {
            if (hanhDong) {
                hanhDong.value = "MuaNgay";
            }
        });
    }

    if (formThemGioHang) {
        formThemGioHang.addEventListener(
            "submit",
            function (event) {

                if (!kiemTraThongTinDatHang()) {
                    event.preventDefault();
                    return;
                }

                // Lay action tu nut submit. Neu khong co submitter
                // thi mac dinh khong chuyen sang MuaNgay.
                var nutGui = event.submitter;

                if (
                    nutGui &&
                    nutGui.id === "btnMuaNgay"
                ) {
                    if (hanhDong) {
                        hanhDong.value = "MuaNgay";
                    }

                    if (btnMuaNgay) {
                        btnMuaNgay.disabled = true;

                        btnMuaNgay.innerHTML =
                            '<span class="spinner-border spinner-border-sm me-2" aria-hidden="true"></span>Đang chuyển...';
                    }
                }
            }
        );
    }

    // =========================================================
    // 3. CHON ANH THU NHO
    // =========================================================

    anhNho.forEach(function (nut) {
        nut.addEventListener("click", function () {
            doiAnh(nut.dataset.anh);
        });
    });

    // =========================================================
    // 4. CHON MAU SAC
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
                    nhom.dataset.nhomSize !== mauDangChon.dataset.mau;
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
    // 5. CHON KICH CO VA KIEM TRA TON KHO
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

                var response = await fetch(
                    url,
                    {
                        cache: "no-store",
                        credentials: "same-origin"
                    }
                );

                if (yeuCau !== lanChon) {
                    return;
                }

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

                if (yeuCau !== lanChon) {
                    return;
                }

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

                if (!soLuong || !maBienThe || !vungSoLuong) {
                    return;
                }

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
                console.error(
                    "Load product variant error:",
                    error
                );

                if (yeuCau === lanChon && ton) {
                    ton.textContent =
                        "Chưa tải được giá và tồn kho. Mời bạn chọn lại kích cỡ.";
                }
            }
        });
    });

    // =========================================================
    // 6. KHOI PHUC KHI BAM BACK / FORWARD CUA TRINH DUYET
    // =========================================================

    window.addEventListener("pageshow", function () {
        khoiPhucTrangThaiNut();
    });

    // Khoi phuc trang thai ban dau khi tai trang.
    khoiPhucTrangThaiNut();

})();