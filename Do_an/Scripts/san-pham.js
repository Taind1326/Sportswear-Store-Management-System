(function () {
    "use strict";

    function khoiTaoApi(trang) {
        const form = trang.querySelector("#boLocSanPham");
        const ketQua = trang.querySelector("#ketQuaSanPham");
        const thongKe = trang.querySelector("#thongKeSanPham");
        const phanTrang = trang.querySelector("#phanTrangSanPham");
        if (!form || !ketQua || !thongKe || !phanTrang || !form.dataset.apiUrl) return;

        let yeuCau = null;
        let lanTai = 0;
        let boLocDaTai = new URLSearchParams(window.location.search);
        const tenTruong = ["tuKhoa", "loaiHang", "thuongHieu", "giaTu", "giaDen", "sapXep"];
        const loiChung = trang.querySelector("#loiTaiSanPham");

        function taoThe(ten, lop, chu) {
            const the = document.createElement(ten);
            if (lop) the.className = lop;
            if (chu !== undefined) the.textContent = chu;
            return the;
        }

        function hienLoi(ten, noiDung) {
            const oLoi = form.querySelector('[data-error-for="' + ten + '"]');
            const oNhap = form.elements.namedItem(ten);
            if (oLoi) oLoi.textContent = noiDung;
            if (oNhap && oNhap.setAttribute) {
                oNhap.classList.toggle("input-validation-error", Boolean(noiDung));
                oNhap.setAttribute("aria-invalid", noiDung ? "true" : "false");
            }
            return Boolean(oLoi);
        }

        function xoaLoi() {
            tenTruong.forEach(function (ten) { hienLoi(ten, ""); });
            if (loiChung) loiChung.textContent = "";
        }

        function urlAnh(duongDan) {
            if (!duongDan || !duongDan.trim()) return null;
            const goc = new URL(form.dataset.appRoot, window.location.origin);
            const duongDanChuan = duongDan.indexOf("~/") === 0
                ? duongDan.substring(2) : duongDan;
            try {
                const url = new URL(duongDanChuan, goc);
                return url.protocol === "https:" || url.protocol === "http:" ? url.href : null;
            } catch (e) { return null; }
        }

        function taoDiemSao(sp) {
            const tong = Number(sp.SoDanhGia) || 0;
            if (tong <= 0) {
                return taoThe("div", "catalog-card-rating is-empty", "Chưa có đánh giá");
            }

            const trungBinh = Math.min(5, Math.max(0, Number(sp.DiemTrungBinh) || 0));
            const diem = trungBinh.toLocaleString("vi-VN", {
                minimumFractionDigits: 1,
                maximumFractionDigits: 1
            });
            const moTa = diem + " trên 5 sao, " + tong + " đánh giá";

            // Làm tròn tới 0,5 gần nhất (khớp với DiemSaoThe.cs)
            const lamTron = Math.round(trungBinh * 2) / 2;
            const saoDay = Math.floor(lamTron);
            const coSaoNua = lamTron - saoDay >= 0.5;

            const the = taoThe("div", "catalog-card-rating");
            the.setAttribute("role", "img");
            the.setAttribute("aria-label", moTa);
            the.setAttribute("title", moTa);

            const cacSao = taoThe("span", "catalog-card-stars");
            cacSao.setAttribute("aria-hidden", "true");

            for (let i = 0; i < 5; i++) {
                const loai = i < saoDay
                    ? "bi-star-fill"
                    : (i === saoDay && coSaoNua ? "bi-star-half" : "bi-star");
                cacSao.appendChild(taoThe("i", "bi " + loai));
            }

            const chuDiem = taoThe("span", "catalog-card-score", diem);
            chuDiem.setAttribute("aria-hidden", "true");

            the.append(cacSao, chuDiem);
            return the;
        }

        function taoNut(lop, bieuTuong, chu) {
            const the = taoThe("span", lop);
            const icon = taoThe("i", "bi " + bieuTuong);
            icon.setAttribute("aria-hidden", "true");
            the.append(icon, " " + chu);
            return the;
        }

        function taoSanPham(sp) {
            const item = taoThe("div", "catalog-product-item");
            const link = taoThe("a", "catalog-card");
            const chiTiet = new URL(form.dataset.detailUrl, window.location.origin);
            chiTiet.searchParams.set("id", sp.MaSanPham);
            link.href = chiTiet.href;

            const media = taoThe("div", "catalog-card-media");
            const anhUrl = urlAnh(sp.DuongDanAnh);
            if (anhUrl) {
                const anh = taoThe("img");
                anh.alt = sp.TenSanPham || "";
                anh.loading = "lazy";
                anh.addEventListener("error", function () {
                    anh.replaceWith(taoThe("span", "catalog-card-placeholder", "Chưa có ảnh"));
                }, { once: true });
                anh.src = anhUrl;
                media.appendChild(anh);
            } else {
                media.appendChild(taoThe("span", "catalog-card-placeholder", "Chưa có ảnh"));
            }

            const ngayTao = new Date(sp.NgayTao);
            const tuoi = Date.now() - ngayTao.getTime();
            if (sp.PhanTramGiam > 0) {
                media.appendChild(taoThe("span", "catalog-badge catalog-badge-sale", "Sale"));
            } else if (tuoi >= 0 && tuoi < 30 * 86400000) {
                media.appendChild(taoThe("span", "catalog-badge catalog-badge-new", "Mới"));
            }
            if (sp.PhanTramGiam > 0) {
                media.appendChild(taoThe("span", "catalog-discount", "-" + sp.PhanTramGiam + "%"));
            }
            const nutNhanh = taoNut("catalog-quick", "bi-bag-plus", "Chọn nhanh");
            nutNhanh.setAttribute("aria-hidden", "true");
            media.appendChild(nutNhanh);

            const body = taoThe("div", "catalog-card-body");
            body.appendChild(taoThe("p", "catalog-card-category", sp.TenLoaiHang || "Sản phẩm thể thao"));
            body.appendChild(taoDiemSao(sp));
            body.appendChild(taoThe("h3", "", sp.TenSanPham));

            const gia = taoThe("div", "catalog-card-prices");
            gia.appendChild(taoThe("strong", "", "Từ " + Number(sp.GiaSauGiam).toLocaleString("vi-VN") + " đ"));
            if (sp.PhanTramGiam > 0) {
                gia.appendChild(taoThe("del", "", Number(sp.GiaGoc).toLocaleString("vi-VN") + " đ"));
                gia.appendChild(taoThe("span", "catalog-save", "-" + sp.PhanTramGiam + "%"));
            }
            body.appendChild(gia);
            body.appendChild(taoNut("catalog-choose", "bi-bag-plus", "Chọn size / màu"));

            link.append(media, body);
            item.appendChild(link);
            return item;
        }

        function vePhanTrang(data) {
            phanTrang.replaceChildren();
            const ds = taoThe("ul", "pagination justify-content-center flex-wrap gap-1 mb-2");
            function nut(chu, so, voHieu, dangChon) {
                const li = taoThe("li", "page-item" + (voHieu ? " disabled" : "") + (dangChon ? " active" : ""));
                const b = taoThe("button", "page-link", chu);
                b.type = "button";
                b.disabled = voHieu || dangChon;
                if (dangChon) b.setAttribute("aria-current", "page");
                b.setAttribute("aria-label", "Trang " + so);
                b.addEventListener("click", function () {
                    const loc = new URLSearchParams(boLocDaTai);
                    loc.set("trang", so);
                    tai(loc, true);
                });
                li.appendChild(b);
                ds.appendChild(li);
            }
            nut("«", 1, data.Trang === 1, false);
            nut("‹", data.Trang - 1, data.Trang === 1, false);
            const dau = Math.max(1, Math.min(data.Trang - 2, data.TongTrang - 4));
            for (let i = dau; i <= Math.min(data.TongTrang, dau + 4); i++) {
                nut(String(i), i, false, i === data.Trang);
            }
            nut("›", data.Trang + 1, data.Trang === data.TongTrang, false);
            nut("»", data.TongTrang, data.Trang === data.TongTrang, false);
            phanTrang.append(ds, taoThe("p", "small text-secondary text-center mb-0",
                "Trang " + data.Trang + " / " + data.TongTrang));
        }

        async function tai(loc, luuLichSu) {
            const lanNay = ++lanTai;
            if (yeuCau) yeuCau.abort();
            yeuCau = new AbortController();
            xoaLoi();
            ketQua.setAttribute("aria-busy", "true");
            try {
                const url = new URL(form.dataset.apiUrl, window.location.origin);
                url.search = loc.toString();
                const response = await fetch(url.href, {
                    headers: { "Accept": "application/json" },
                    credentials: "same-origin", cache: "no-store", signal: yeuCau.signal
                });
                const data = await response.json();
                if (lanNay !== lanTai) return;
                if (!response.ok) {
                    if (response.status === 400 && data.ModelState) {
                        let coLoi = false;
                        Object.keys(data.ModelState).forEach(function (key) {
                            const ten = key.split(".").pop();
                            if (tenTruong.indexOf(ten) >= 0) {
                                coLoi = hienLoi(ten, data.ModelState[key].join(" ")) || coLoi;
                            }
                        });
                        if (coLoi) return;
                    }
                    throw new Error("Không tải được sản phẩm.");
                }
                if (!Array.isArray(data.SanPhams)) throw new Error("Dữ liệu sản phẩm không hợp lệ.");
                const fragment = document.createDocumentFragment();
                if (data.SanPhams.length) {
                    const grid = taoThe("div", "catalog-product-grid");
                    data.SanPhams.forEach(function (sp) { grid.appendChild(taoSanPham(sp)); });
                    fragment.appendChild(grid);
                } else {
                    const box = taoThe("div", "card border-0");
                    const body = taoThe("div", "card-body text-center py-5");
                    body.append(taoThe("h3", "h5 mt-3", "Không tìm thấy sản phẩm"),
                        taoThe("p", "text-secondary", "Thử đổi từ khóa hoặc xóa bộ lọc để xem thêm sản phẩm."));
                    box.appendChild(body);
                    fragment.appendChild(box);
                }
                ketQua.replaceChildren(fragment);
                thongKe.textContent = "Hiển thị " + data.SanPhams.length + " / " + data.TongSanPham + " sản phẩm";
                boLocDaTai = new URLSearchParams(loc);
                boLocDaTai.set("trang", data.Trang);
                vePhanTrang(data);
                if (luuLichSu) {
                    const urlTrang = new URL(form.action);
                    urlTrang.search = boLocDaTai.toString();
                    window.history.pushState(null, "", urlTrang.href);
                }
                try { sessionStorage.setItem("dsSanPham", location.pathname + location.search); } catch (e) { }
            } catch (e) {
                if (e.name !== "AbortError" && lanNay === lanTai && loiChung) {
                    loiChung.textContent = "Chưa tải được sản phẩm. Vui lòng thử lại.";
                }
            } finally {
                if (lanNay === lanTai) ketQua.setAttribute("aria-busy", "false");
            }
        }

        let henGio = null;

        function apDungBoLoc() {
            window.clearTimeout(henGio);

            const loc = new URLSearchParams();

            tenTruong.forEach(function (ten) {
                const o = form.elements.namedItem(ten);
                if (!o) return;

                const giaTri = o.value.trim();
                if (giaTri === "") return;

                // Thanh giá đang ở mức tối đa nghĩa là không lọc theo giá.
                if (ten === "giaDen" && o.max && giaTri === String(o.max)) return;

                loc.set(ten, giaTri);
            });

            loc.set("trang", "1");
            tai(loc, true);
        }

        function apDungSau(mili) {
            window.clearTimeout(henGio);
            henGio = window.setTimeout(apDungBoLoc, mili);
        }

        // Nhấn Enter hoặc bấm kính lúp ở ô tìm kiếm.
        form.addEventListener("submit", function (e) {
            e.preventDefault();
            apDungBoLoc();
        });

        // Chọn danh mục, thương hiệu, sắp xếp: lọc ngay.
        ["loaiHang", "thuongHieu", "sapXep"].forEach(function (ten) {
            const o = form.elements.namedItem(ten);
            if (o) o.addEventListener("change", apDungBoLoc);
        });

        // Kéo thanh giá: lọc khi thả tay (nhãn giá vẫn đổi theo lúc kéo).
        const thanhGiaLoc = form.elements.namedItem("giaDen");
        if (thanhGiaLoc) thanhGiaLoc.addEventListener("change", apDungBoLoc);

        // Gõ tìm kiếm: lọc sau khi ngừng gõ 0,4 giây.
        const oTimKiem = form.elements.namedItem("tuKhoa");
        if (oTimKiem) {
            oTimKiem.addEventListener("input", function () {
                apDungSau(400);
            });
        }

        // Nút Đặt lại: xóa toàn bộ bộ lọc rồi tải lại danh sách.
        const nutDatLai = trang.querySelector("#datLaiBoLoc");
        if (nutDatLai) {
            nutDatLai.addEventListener("click", function () {
                window.clearTimeout(henGio);

                tenTruong.forEach(function (ten) {
                    const o = form.elements.namedItem(ten);
                    if (!o) return;
                    o.value = o.type === "range" ? o.max : "";
                });

                if (thanhGiaLoc) {
                    thanhGiaLoc.dispatchEvent(new Event("input"));
                }

                apDungBoLoc();
            });
        }
        window.addEventListener("popstate", function () {
            const loc = new URLSearchParams(window.location.search);
            tenTruong.forEach(function (ten) {
                const o = form.elements.namedItem(ten);
                if (o) o.value = loc.get(ten) || (o.type === "range" ? o.max : "");
            });
            const range = form.elements.namedItem("giaDen");
            if (range) range.dispatchEvent(new Event("input"));
            tai(loc, false);
        });
        tai(new URLSearchParams(window.location.search), false);
    }

    function khoiTao() {
        const trang = document.querySelector(".sportix-catalog-page");

        if (!trang) {
            return;
        }

        khoiTaoApi(trang);

        // Cập nhật nhãn giá.
        const thanhGia = trang.querySelector("#giaDen");
        const nhanGia = trang.querySelector("#nhanGiaToiDa");

        if (thanhGia && nhanGia) {
            thanhGia.addEventListener("input", function () {
                nhanGia.textContent = Number(thanhGia.value)
                    .toLocaleString("vi-VN") + " đ";
            });
        }

        // Thay ảnh bị lỗi bằng thông báo.
        trang.querySelectorAll(".catalog-card-media img")
            .forEach(function (anh) {
                function thayAnhLoi() {
                    const thongBao = document.createElement("span");

                    thongBao.className = "catalog-card-placeholder";
                    thongBao.textContent = "Chưa có ảnh";

                    anh.replaceWith(thongBao);
                }

                anh.addEventListener("error", thayAnhLoi, {
                    once: true
                });

                if (anh.complete && anh.naturalWidth === 0) {
                    thayAnhLoi();
                }
            });

        // Điều khiển hàng sản phẩm mới.
        const danhSach = trang.querySelector("#sanPhamMoi");
        const nutTruoc = trang.querySelector("#sanPhamMoiTruoc");
        const nutSau = trang.querySelector("#sanPhamMoiSau");

        if (!danhSach || !nutTruoc || !nutSau) {
            return;
        }

        const giamChuyenDong = window.matchMedia(
            "(prefers-reduced-motion: reduce)"
        );

        function capNhatNut() {
            const gioiHan = danhSach.scrollWidth
                - danhSach.clientWidth;

            nutTruoc.disabled = danhSach.scrollLeft <= 1;
            nutSau.disabled = danhSach.scrollLeft >= gioiHan - 1;
        }

        function chuyenThe(huong) {
            const the = danhSach.querySelector(
                ".catalog-arrival-item"
            );

            if (!the) {
                return;
            }

            const khoangCach = parseFloat(
                window.getComputedStyle(danhSach).columnGap
            ) || 0;

            danhSach.scrollBy({
                left: huong * (
                    the.getBoundingClientRect().width + khoangCach
                ),
                behavior: giamChuyenDong.matches
                    ? "auto"
                    : "smooth"
            });
        }

        nutTruoc.addEventListener("click", function () {
            chuyenThe(-1);
        });

        nutSau.addEventListener("click", function () {
            chuyenThe(1);
        });

        danhSach.addEventListener("scroll", capNhatNut, {
            passive: true
        });

        window.addEventListener("resize", capNhatNut);
        window.addEventListener("pageshow", capNhatNut);

        capNhatNut();
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", khoiTao);
    } else {
        khoiTao();
    }
})();