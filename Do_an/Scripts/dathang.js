
(function () {
    "use strict";

    function khiTaiXong(callback) {
        if (document.readyState === "loading") {
            document.addEventListener("DOMContentLoaded", callback);
        } else {
            callback();
        }
    }

    function chuanHoaChuoi(value) {
        return String(value || "")
            .trim()
            .normalize("NFD")
            .replace(/[\u0300-\u036f]/g, "")
            .replace(/đ/g, "d")
            .replace(/Đ/g, "D")
            .toLowerCase()
            .replace(/[^a-z0-9]/g, "");
    }

    function dinhDangTien(value) {
        var number = Number(value || 0);

        if (!Number.isFinite(number)) {
            number = 0;
        }

        return new Intl.NumberFormat("vi-VN", {
            maximumFractionDigits: 0
        }).format(number) + " đ";
    }

    function doi(ms) {
        return new Promise(function (resolve) {
            window.setTimeout(resolve, ms);
        });
    }

    // =========================================================
    // 1. BAN DO LEAFLET + OPENSTREETMAP
    // =========================================================

    khiTaiXong(function khoiTaoBanDoDatHang() {
        var mapElement = document.getElementById("checkoutMap");

        if (!mapElement) {
            return;
        }

        var inputViDo = document.getElementById("ViDo");
        var inputKinhDo = document.getElementById("KinhDo");
        var inputTimKiem = document.getElementById("checkoutMapSearch");
        var nutTimKiem = document.getElementById("btnCheckoutMapSearch");
        var khuVucKetQua = document.getElementById("checkoutMapSearchResults");
        var nutViTriHienTai = document.getElementById("btnCheckoutCurrentLocation");
        var thongBao = document.getElementById("checkoutMapMessage");
        var form = document.getElementById("formDatHang");

        var inputDiaChi = document.getElementById("DiaChiCuThe");
        var inputPhuong = document.getElementById("PhuongXa");
        var inputTinh = document.getElementById("TinhThanh");

        var urlTimDiaChi = mapElement.getAttribute("data-search-url");

        if (!inputViDo || !inputKinhDo) {
            return;
        }

        function hienThiThongBao(message, loai) {
            if (!thongBao) {
                return;
            }

            thongBao.textContent = message || "";

            thongBao.classList.remove(
                "checkout-map-message-error",
                "checkout-map-message-success"
            );

            if (loai === "error") {
                thongBao.classList.add("checkout-map-message-error");
            } else if (loai === "success") {
                thongBao.classList.add("checkout-map-message-success");
            }
        }

        function xoaKetQuaTimKiem() {
            if (khuVucKetQua) {
                khuVucKetQua.innerHTML = "";
                khuVucKetQua.hidden = true;
            }
        }

        function toaDoHopLe(lat, lng) {
            return Number.isFinite(lat) &&
                Number.isFinite(lng) &&
                lat >= -90 && lat <= 90 &&
                lng >= -180 && lng <= 180;
        }

        function boTienToDiaChi(value) {
            return String(value || "")
                .trim()
                .replace(
                    /^(tỉnh|thành phố|tp\.?|phường|xã|thị trấn|đặc khu)\s+/i,
                    ""
                )
                .trim();
        }

        if (!window.L) {
            hienThiThongBao(
                "Không tải được thư viện bản đồ Leaflet. Bạn vẫn có thể đặt hàng bằng địa chỉ văn bản.",
                "error"
            );
            return;
        }

        // Tạo khu vực hiển thị kết quả nếu View chưa có.
        if (!khuVucKetQua && inputTimKiem && inputTimKiem.parentNode) {
            khuVucKetQua = document.createElement("div");
            khuVucKetQua.id = "checkoutMapSearchResults";
            khuVucKetQua.className = "checkout-map-search-results";
            khuVucKetQua.hidden = true;

            inputTimKiem.parentNode.insertAdjacentElement(
                "afterend",
                khuVucKetQua
            );
        }

        var viDoCu = Number(inputViDo.value);
        var kinhDoCu = Number(inputKinhDo.value);

        var coToaDoCu =
            inputViDo.value.trim() !== "" &&
            inputKinhDo.value.trim() !== "" &&
            toaDoHopLe(viDoCu, kinhDoCu);

        // Nếu chưa có tọa độ thì chỉ dùng vị trí tạm.
        // Sau đó tự định vị theo địa chỉ người nhận.
        var tamBanDo = coToaDoCu
            ? [viDoCu, kinhDoCu]
            : [10.0, 105.0];

        var map = L.map(mapElement, {
            center: tamBanDo,
            zoom: coToaDoCu ? 16 : 6,
            scrollWheelZoom: false
        });

        var lopNen = L.tileLayer(
            "https://tile.openstreetmap.org/{z}/{x}/{y}.png",
            {
                minZoom: 3,
                maxZoom: 19,
                attribution:
                    '&copy; <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noopener noreferrer">OpenStreetMap contributors</a>'
            }
        ).addTo(map);

        lopNen.on("tileerror", function () {
            hienThiThongBao(
                "Một số ô bản đồ chưa tải được. Hãy thử tải lại trang.",
                "error"
            );
        });

        var marker = null;
        var daChonViTri = coToaDoCu;
        var lanDinhVi = 0;
        var thoiDiemTimGanNhat = 0;

        // -----------------------------------------------------
        // CẬP NHẬT TỌA ĐỘ VÀO HAI TRƯỜNG ẨN
        // -----------------------------------------------------

        function capNhatTruongToaDo(lat, lng) {
            if (!toaDoHopLe(lat, lng)) {
                return false;
            }

            inputViDo.value = lat.toFixed(7);
            inputKinhDo.value = lng.toFixed(7);

            daChonViTri = true;

            hienThiThongBao(
                "Đã chọn vị trí giao hàng: " +
                lat.toFixed(6) +
                ", " +
                lng.toFixed(6),
                "success"
            );

            return true;
        }

        // -----------------------------------------------------
        // ĐẶT GHIM TRÊN BẢN ĐỒ
        // -----------------------------------------------------

        function datGhim(lat, lng, zoom, moPopup, noiDungPopup) {
            lat = Number(lat);
            lng = Number(lng);

            if (!toaDoHopLe(lat, lng)) {
                hienThiThongBao("Tọa độ không hợp lệ.", "error");
                return;
            }

            var viTri = [lat, lng];

            if (!marker) {
                marker = L.marker(viTri, {
                    draggable: true,
                    title: "Vị trí giao hàng"
                }).addTo(map);

                marker.on("dragend", function () {
                    var viTriMoi = marker.getLatLng();

                    capNhatTruongToaDo(
                        viTriMoi.lat,
                        viTriMoi.lng
                    );
                });
            } else {
                marker.setLatLng(viTri);
            }

            var popupContent = document.createElement("div");

            popupContent.textContent =
                noiDungPopup || "Vị trí giao hàng SPORTIX";

            marker.bindPopup(popupContent);

            if (typeof zoom === "number") {
                map.setView(viTri, zoom);
            } else {
                map.panTo(viTri);
            }

            capNhatTruongToaDo(lat, lng);

            if (moPopup) {
                marker.openPopup();
            }

            xoaKetQuaTimKiem();
        }

        // -----------------------------------------------------
        // XÓA GHIM KHI ĐỊA CHỈ THAY ĐỔI
        // -----------------------------------------------------

        function xoaViTriDaChon(message) {
            if (marker) {
                map.removeLayer(marker);
                marker = null;
            }

            inputViDo.value = "";
            inputKinhDo.value = "";

            daChonViTri = false;

            hienThiThongBao(
                message ||
                "Địa chỉ đã thay đổi. Hãy chọn lại vị trí trên bản đồ nếu cần.",
                ""
            );
        }

        // -----------------------------------------------------
        // CLICK BẢN ĐỒ ĐỂ CHỌN VỊ TRÍ
        // -----------------------------------------------------

        map.on("click", function (event) {
            datGhim(
                event.latlng.lat,
                event.latlng.lng,
                16,
                false,
                "Vị trí giao hàng SPORTIX"
            );
        });

        // -----------------------------------------------------
        // KHÔI PHỤC GHIM CŨ NẾU SERVER TRẢ LẠI VIEWMODEL
        // -----------------------------------------------------

        if (coToaDoCu) {
            datGhim(
                viDoCu,
                kinhDoCu,
                16,
                false,
                "Vị trí giao hàng đã lưu"
            );
        } else {
            hienThiThongBao(
                "Đang định vị khu vực theo địa chỉ người nhận...",
                ""
            );
        }

        window.setTimeout(function () {
            map.invalidateSize();
        }, 300);

        window.addEventListener("resize", function () {
            map.invalidateSize();
        });

        // -----------------------------------------------------
        // GỌI API TÌM ĐỊA CHỈ QUA BACKEND CỦA DỰ ÁN
        // -----------------------------------------------------

        async function goiApiTimDiaChi(query) {
            if (!urlTimDiaChi) {
                throw new Error(
                    "Chưa cấu hình URL tìm kiếm địa chỉ trên bản đồ."
                );
            }

            var url = urlTimDiaChi +
                "?q=" + encodeURIComponent(query);

            var response = await fetch(url, {
                method: "GET",
                headers: {
                    "Accept": "application/json"
                },
                credentials: "same-origin"
            });

            if (!response.ok) {
                var loi = await response.text();

                throw new Error(
                    loi || "Không thể tìm địa chỉ."
                );
            }

            var data = await response.json();

            return Array.isArray(data) ? data : [];
        }

        // -----------------------------------------------------
        // TẠO DANH SÁCH TỪ KHÓA TỪ ĐỊA CHỈ NGƯỜI NHẬN
        // -----------------------------------------------------

        function taoDanhSachTruyVanDiaChi() {
            var diaChi = inputDiaChi
                ? inputDiaChi.value.trim()
                : "";

            var phuongXa = inputPhuong
                ? inputPhuong.value.trim()
                : "";

            var tinhThanh = inputTinh
                ? inputTinh.value.trim()
                : "";

            var phuongRutGon = boTienToDiaChi(phuongXa);
            var tinhRutGon = boTienToDiaChi(tinhThanh);

            var coTenDuong =
                diaChi.length > 0 &&
                /[a-zA-ZÀ-ỹ]/.test(diaChi);

            var danhSach = [];

            // Ưu tiên địa chỉ cụ thể nếu có tên đường.
            if (coTenDuong) {
                danhSach.push(
                    [
                        diaChi,
                        phuongXa,
                        tinhThanh,
                        "Việt Nam"
                    ].filter(Boolean).join(", ")
                );

                danhSach.push(
                    [
                        diaChi,
                        phuongRutGon,
                        tinhRutGon,
                        "Việt Nam"
                    ].filter(Boolean).join(", ")
                );
            }

            // Tìm khu vực phường/xã trước.
            if (phuongXa && tinhThanh) {
                danhSach.push(
                    phuongXa + ", " +
                    tinhThanh + ", Việt Nam"
                );

                danhSach.push(
                    phuongRutGon + ", " +
                    tinhRutGon + ", Việt Nam"
                );
            }

            // Nếu không có kết quả thì tìm tỉnh/thành phố.
            if (tinhThanh) {
                danhSach.push(
                    tinhThanh + ", Việt Nam"
                );

                if (tinhRutGon !== tinhThanh) {
                    danhSach.push(
                        tinhRutGon + ", Việt Nam"
                    );
                }
            }

            // Loại bỏ truy vấn trùng.
            return danhSach.filter(function (item, index) {
                return item &&
                    danhSach.indexOf(item) === index;
            });
        }

        // -----------------------------------------------------
        // TỰ ĐỘNG ĐỊNH VỊ THEO ĐỊA CHỈ ĐÃ NHẬP
        // -----------------------------------------------------

        async function dinhViTheoDiaChiDaNhap() {
            if (coToaDoCu || daChonViTri) {
                return;
            }

            if (!urlTimDiaChi) {
                hienThiThongBao(
                    "Bản đồ chưa được cấu hình chức năng tìm địa chỉ.",
                    "error"
                );
                return;
            }

            var danhSachTruyVan = taoDanhSachTruyVanDiaChi();

            if (danhSachTruyVan.length === 0) {
                hienThiThongBao(
                    "Vui lòng chọn tỉnh/thành phố và phường/xã để định vị bản đồ.",
                    ""
                );
                return;
            }

            var lanHienTai = ++lanDinhVi;

            hienThiThongBao(
                "Đang tìm khu vực theo địa chỉ người nhận...",
                ""
            );

            try {
                for (
                    var i = 0;
                    i < danhSachTruyVan.length;
                    i++
                ) {
                    // Chỉ cho phép một yêu cầu trong mỗi khoảng thời gian.
                    if (i > 0) {
                        await doi(1200);
                    }

                    // Người dùng đã tự chọn ghim thì không ghi đè.
                    if (
                        lanHienTai !== lanDinhVi ||
                        daChonViTri
                    ) {
                        return;
                    }

                    var ketQua = await goiApiTimDiaChi(
                        danhSachTruyVan[i]
                    );

                    if (
                        lanHienTai !== lanDinhVi ||
                        daChonViTri
                    ) {
                        return;
                    }

                    if (!ketQua.length) {
                        continue;
                    }

                    var viTriTimDuoc = ketQua.find(function (item) {
                        return toaDoHopLe(
                            Number(item.lat),
                            Number(item.lon)
                        );
                    });

                    if (!viTriTimDuoc) {
                        continue;
                    }

                    var lat = Number(viTriTimDuoc.lat);
                    var lng = Number(viTriTimDuoc.lon);

                    var coTenDuong =
                        inputDiaChi &&
                        /[a-zA-ZÀ-ỹ]/.test(
                            inputDiaChi.value.trim()
                        );

                    var zoom = coTenDuong && i === 0
                        ? 16
                        : inputPhuong &&
                            inputPhuong.value.trim() !== ""
                            ? 13
                            : 10;

                    // Chỉ chuyển tâm bản đồ đến khu vực.
                    // Không tự đặt ghim vì tâm phường không phải vị trí căn nhà.
                    map.setView(
                        [lat, lng],
                        zoom,
                        { animate: true }
                    );

                    hienThiThongBao(
                        "Đã tìm thấy khu vực: " +
                        (
                            viTriTimDuoc.display_name ||
                            danhSachTruyVan[i]
                        ) +
                        ". Hãy nhấn đúng vị trí nhà trên bản đồ để lưu tọa độ.",
                        "success"
                    );

                    return;
                }

                if (lanHienTai === lanDinhVi && !daChonViTri) {
                    hienThiThongBao(
                        "Không tìm thấy khu vực phù hợp. Bạn có thể nhập địa chỉ vào ô tìm kiếm hoặc chọn trực tiếp trên bản đồ.",
                        "error"
                    );
                }

            } catch (error) {
                console.error(
                    "Lỗi định vị khu vực:",
                    error
                );

                hienThiThongBao(
                    "Không thể định vị khu vực lúc này. Bạn vẫn có thể chọn vị trí trực tiếp trên bản đồ.",
                    "error"
                );
            }
        }

        // -----------------------------------------------------
        // HIỂN THỊ KẾT QUẢ TÌM KIẾM THỦ CÔNG
        // -----------------------------------------------------

        function hienThiKetQuaTimKiem(danhSach) {
            if (!khuVucKetQua) {
                return;
            }

            khuVucKetQua.innerHTML = "";

            if (
                !Array.isArray(danhSach) ||
                danhSach.length === 0
            ) {
                khuVucKetQua.hidden = true;

                hienThiThongBao(
                    "Không tìm thấy địa chỉ phù hợp.",
                    "error"
                );
                return;
            }

            danhSach.forEach(function (item) {
                var lat = Number(item.lat);
                var lng = Number(item.lon);

                if (!toaDoHopLe(lat, lng)) {
                    return;
                }

                var button = document.createElement("button");

                button.type = "button";
                button.className = "checkout-map-result-item";

                button.textContent =
                    item.display_name ||
                    "Địa điểm tìm được";

                button.addEventListener("click", function () {
                    datGhim(
                        lat,
                        lng,
                        16,
                        true,
                        item.display_name ||
                        "Vị trí giao hàng"
                    );
                });

                khuVucKetQua.appendChild(button);
            });

            khuVucKetQua.hidden =
                khuVucKetQua.children.length === 0;

            if (khuVucKetQua.hidden) {
                hienThiThongBao(
                    "Không có kết quả tọa độ hợp lệ.",
                    "error"
                );
                return;
            }

            hienThiThongBao(
                "Tìm thấy " +
                khuVucKetQua.children.length +
                " kết quả. Chọn đúng địa điểm trong danh sách.",
                "success"
            );
        }

        // -----------------------------------------------------
        // TÌM ĐỊA CHỈ KHI KHÁCH BẤM NÚT TÌM
        // -----------------------------------------------------

        async function timDiaChi() {
            if (!inputTimKiem || !urlTimDiaChi) {
                hienThiThongBao(
                    "Chức năng tìm kiếm địa chỉ chưa được cấu hình.",
                    "error"
                );
                return;
            }

            var tuKhoa = inputTimKiem.value.trim();

            if (tuKhoa.length < 3) {
                hienThiThongBao(
                    "Nhập ít nhất 3 ký tự để tìm địa chỉ.",
                    "error"
                );

                inputTimKiem.focus();
                return;
            }

            var hienTai = Date.now();
            var khoangCach = hienTai - thoiDiemTimGanNhat;

            if (khoangCach < 1100) {
                hienThiThongBao(
                    "Vui lòng chờ một chút trước khi tìm địa chỉ tiếp theo.",
                    "error"
                );
                return;
            }

            thoiDiemTimGanNhat = hienTai;

            xoaKetQuaTimKiem();

            var diaChi = inputDiaChi
                ? inputDiaChi.value.trim()
                : "";

            var phuongXa = inputPhuong
                ? inputPhuong.value.trim()
                : "";

            var tinhThanh = inputTinh
                ? inputTinh.value.trim()
                : "";

            var cacPhanDiaChi = [tuKhoa];

            // Không đưa số nhà đơn lẻ như "33" vào truy vấn.
            if (/[a-zA-ZÀ-ỹ]/.test(diaChi)) {
                cacPhanDiaChi.push(diaChi);
            }

            cacPhanDiaChi.push(phuongXa);
            cacPhanDiaChi.push(tinhThanh);
            cacPhanDiaChi.push("Việt Nam");

            var truyVan = cacPhanDiaChi
                .filter(Boolean)
                .join(", ");

            if (nutTimKiem) {
                nutTimKiem.disabled = true;
            }

            hienThiThongBao(
                "Đang tìm địa chỉ...",
                ""
            );

            try {
                var data = await goiApiTimDiaChi(truyVan);

                hienThiKetQuaTimKiem(data);

            } catch (error) {
                console.error(
                    "OpenStreetMap search error:",
                    error
                );

                hienThiThongBao(
                    error.message ||
                    "Không thể tìm địa chỉ. Vui lòng thử lại sau.",
                    "error"
                );

            } finally {
                if (nutTimKiem) {
                    nutTimKiem.disabled = false;
                }
            }
        }

        if (nutTimKiem) {
            nutTimKiem.addEventListener(
                "click",
                timDiaChi
            );
        }

        if (inputTimKiem) {
            inputTimKiem.addEventListener(
                "keydown",
                function (event) {
                    if (event.key === "Enter") {
                        event.preventDefault();
                        timDiaChi();
                    }
                }
            );
        }

        // -----------------------------------------------------
        // GPS - CHỈ CHẠY KHI KHÁCH BẤM NÚT
        // -----------------------------------------------------

        if (nutViTriHienTai) {
            nutViTriHienTai.addEventListener(
                "click",
                function () {
                    hienThiThongBao(
                        "Đang xác định vị trí hiện tại...",
                        ""
                    );

                    if (!navigator.geolocation) {
                        hienThiThongBao(
                            "Trình duyệt không hỗ trợ xác định vị trí. Bạn có thể chọn trực tiếp trên bản đồ.",
                            "error"
                        );
                        return;
                    }

                    nutViTriHienTai.disabled = true;

                    navigator.geolocation.getCurrentPosition(
                        function (position) {
                            datGhim(
                                position.coords.latitude,
                                position.coords.longitude,
                                17,
                                true,
                                "Vị trí hiện tại của bạn"
                            );

                            nutViTriHienTai.disabled = false;
                        },

                        function (error) {
                            var message =
                                "Không xác định được vị trí. Bạn có thể chọn trực tiếp trên bản đồ.";

                            if (
                                error &&
                                error.code === error.PERMISSION_DENIED
                            ) {
                                message =
                                    "Bạn chưa cấp quyền định vị cho trình duyệt. Bạn vẫn có thể chọn ghim trực tiếp trên bản đồ.";
                            } else if (
                                error &&
                                error.code === error.TIMEOUT
                            ) {
                                message =
                                    "Định vị quá thời gian chờ. Vui lòng thử lại.";
                            }

                            hienThiThongBao(
                                message,
                                "error"
                            );

                            nutViTriHienTai.disabled = false;
                        },

                        {
                            enableHighAccuracy: true,
                            timeout: 15000,
                            maximumAge: 0
                        }
                    );
                }
            );
        }

        // -----------------------------------------------------
        // KHI ĐỊA CHỈ THAY ĐỔI
        // -----------------------------------------------------

        ["TinhThanh", "PhuongXa", "DiaChiCuThe"].forEach(
            function (id) {
                var input = document.getElementById(id);

                if (!input) {
                    return;
                }

                input.addEventListener(
                    "input",
                    function () {
                        if (daChonViTri) {
                            xoaViTriDaChon(
                                "Địa chỉ đã thay đổi. Chọn lại ghim trên bản đồ nếu muốn lưu tọa độ mới."
                            );
                        }
                    }
                );

                input.addEventListener(
                    "blur",
                    function () {
                        window.setTimeout(
                            dinhViTheoDiaChiDaNhap,
                            300
                        );
                    }
                );
            }
        );

        // -----------------------------------------------------
        // CHỌN TỈNH / PHƯỜNG TRONG DROPDOWN
        // -----------------------------------------------------

        ["DanhSachTinhThanh", "DanhSachPhuongXa"].forEach(
            function (id) {
                var list = document.getElementById(id);

                if (!list) {
                    return;
                }

                list.addEventListener(
                    "click",
                    function () {
                        if (daChonViTri) {
                            xoaViTriDaChon(
                                "Địa chỉ đã thay đổi. Chọn lại ghim trên bản đồ nếu muốn lưu tọa độ mới."
                            );
                        }

                        // Đợi dia-chi.js gán giá trị được chọn.
                        window.setTimeout(
                            dinhViTheoDiaChiDaNhap,
                            350
                        );
                    }
                );
            }
        );

        // Tự định vị khi mở trang nếu chưa có tọa độ đã lưu.
        if (!coToaDoCu) {
            window.setTimeout(
                dinhViTheoDiaChiDaNhap,
                500
            );
        }

        // -----------------------------------------------------
        // KIỂM TRA TỌA ĐỘ TRƯỚC KHI GỬI FORM
        // -----------------------------------------------------

        if (form) {
            form.addEventListener(
                "submit",
                function (event) {
                    var lat = inputViDo.value.trim();
                    var lng = inputKinhDo.value.trim();

                    if ((lat && !lng) || (!lat && lng)) {
                        event.preventDefault();

                        hienThiThongBao(
                            "Tọa độ giao hàng chưa đầy đủ. Vui lòng chọn lại vị trí.",
                            "error"
                        );

                        mapElement.scrollIntoView({
                            behavior: "smooth",
                            block: "center"
                        });

                        return;
                    }

                    // Bản đồ là tùy chọn.
                    if (!lat && !lng) {
                        return;
                    }

                    if (
                        !toaDoHopLe(
                            Number(lat),
                            Number(lng)
                        )
                    ) {
                        event.preventDefault();

                        hienThiThongBao(
                            "Tọa độ giao hàng không hợp lệ.",
                            "error"
                        );
                    }
                }
            );
        }
    });

    // =========================================================
    // 2. MA GIAM GIA + PHI VAN CHUYEN + TONG TIEN
    // =========================================================

    khiTaiXong(function khoiTaoThanhToanDatHang() {
        var summary = document.getElementById("checkoutSummary");
        var form = document.getElementById("formDatHang");
        var inputMaCode = document.getElementById("MaCode");
        var buttonApply = document.getElementById("btnApDungMaGiamGia");
        var message = document.getElementById("checkoutVoucherMessage");
        var inputTinh = document.getElementById("TinhThanh");

        if (!summary || !form) {
            return;
        }

        var tienHang = Number(
            summary.getAttribute("data-tien-hang") || 0
        );

        var phiVanChuyen = Number(
            summary.getAttribute("data-phi-van-chuyen") || 0
        );

        var tienGiamBanDau = Number(
            summary.getAttribute("data-tien-giam") || 0
        );

        var tienGiam = Number.isFinite(tienGiamBanDau)
            ? tienGiamBanDau
            : 0;

        var appliedCode =
            tienGiam > 0 && inputMaCode
                ? inputMaCode.value.trim().toUpperCase()
                : "";

        var urlKiemTraMa =
            summary.getAttribute("data-url-kiem-tra-ma");

        var tokenInput = form.querySelector(
            'input[name="__RequestVerificationToken"]'
        );

        var elTienHang =
            document.getElementById("checkoutTienHang");

        var elTienGiam =
            document.getElementById("checkoutTienGiam");

        var elPhiVanChuyen =
            document.getElementById("checkoutPhiVanChuyen");

        var elTongTien =
            document.getElementById("checkoutTongTien");

        var elShippingNote =
            document.getElementById("checkoutShippingNote");

        function hienThiVoucher(messageText, loai) {
            if (!message) {
                return;
            }

            message.textContent = messageText || "";

            message.classList.remove(
                "checkout-voucher-message-success",
                "checkout-voucher-message-error"
            );

            if (loai === "success") {
                message.classList.add(
                    "checkout-voucher-message-success"
                );
            } else if (loai === "error") {
                message.classList.add(
                    "checkout-voucher-message-error"
                );
            }
        }

        function capNhatTongTien() {
            var tongTien = Math.max(
                0,
                tienHang - tienGiam + phiVanChuyen
            );

            if (elTienHang) {
                elTienHang.textContent =
                    dinhDangTien(tienHang);
            }

            if (elTienGiam) {
                elTienGiam.textContent =
                    "- " + dinhDangTien(tienGiam);
            }

            if (elPhiVanChuyen) {
                elPhiVanChuyen.textContent =
                    dinhDangTien(phiVanChuyen);
            }

            if (elTongTien) {
                elTongTien.textContent =
                    dinhDangTien(tongTien);
            }

            if (elShippingNote) {
                elShippingNote.textContent =
                    phiVanChuyen === 0
                        ? "Đơn hàng tại TP. Hồ Chí Minh được miễn phí vận chuyển."
                        : "Đơn hàng ngoài TP. Hồ Chí Minh áp dụng phí vận chuyển 30.000đ.";
            }
        }

        function tinhPhiVanChuyenTheoTinhThanh() {
            var tenTinh = chuanHoaChuoi(
                inputTinh ? inputTinh.value : ""
            );

            if (
                tenTinh === "thanhphohochiminh" ||
                tenTinh === "tphochiminh" ||
                tenTinh === "tphcm"
            ) {
                phiVanChuyen = 0;
            } else {
                phiVanChuyen = 30000;
            }

            capNhatTongTien();
        }

        function lamMoiMaGiamGiaKhiThayDoi() {
            if (!inputMaCode) {
                return;
            }

            var codeHienTai =
                inputMaCode.value.trim().toUpperCase();

            if (codeHienTai !== appliedCode) {
                appliedCode = "";
                tienGiam = 0;

                capNhatTongTien();

                hienThiVoucher(
                    "Mã đã thay đổi. Nhấn Áp dụng để kiểm tra lại.",
                    ""
                );
            }
        }

        async function apDungMaGiamGia() {
            if (!inputMaCode || !buttonApply) {
                return;
            }

            var maCode =
                inputMaCode.value.trim().toUpperCase();

            if (!maCode) {
                appliedCode = "";
                tienGiam = 0;

                capNhatTongTien();

                hienThiVoucher(
                    "Vui lòng nhập mã giảm giá.",
                    "error"
                );

                inputMaCode.focus();
                return;
            }

            if (
                !urlKiemTraMa ||
                !tokenInput ||
                !tokenInput.value
            ) {
                hienThiVoucher(
                    "Không thể kiểm tra mã giảm giá. Vui lòng tải lại trang.",
                    "error"
                );
                return;
            }

            buttonApply.disabled = true;
            buttonApply.textContent = "Đang kiểm tra...";

            hienThiVoucher(
                "Đang kiểm tra mã giảm giá...",
                ""
            );

            try {
                var body = new URLSearchParams();

                body.append(
                    "__RequestVerificationToken",
                    tokenInput.value
                );

                body.append("maCode", maCode);
                body.append("tienHang", String(tienHang));

                var response = await fetch(urlKiemTraMa, {
                    method: "POST",
                    headers: {
                        "Content-Type":
                            "application/x-www-form-urlencoded; charset=UTF-8",
                        "Accept": "application/json"
                    },
                    credentials: "same-origin",
                    body: body.toString()
                });

                if (!response.ok) {
                    throw new Error(
                        "Không thể kết nối máy chủ để kiểm tra mã."
                    );
                }

                var data = await response.json();

                if (!data || data.hopLe !== true) {
                    appliedCode = "";
                    tienGiam = 0;

                    capNhatTongTien();

                    hienThiVoucher(
                        data && data.loi
                            ? data.loi
                            : "Mã giảm giá không hợp lệ.",
                        "error"
                    );

                    return;
                }

                var soTienGiam = Number(
                    data.tienGiam || 0
                );

                if (
                    !Number.isFinite(soTienGiam) ||
                    soTienGiam < 0
                ) {
                    soTienGiam = 0;
                }

                tienGiam = Math.min(
                    soTienGiam,
                    tienHang
                );

                appliedCode = maCode;
                inputMaCode.value = maCode;

                capNhatTongTien();

                hienThiVoucher(
                    "Áp dụng mã " + maCode +
                    " thành công. Bạn được giảm " +
                    dinhDangTien(tienGiam) + ".",
                    "success"
                );

            } catch (error) {
                console.error(
                    "Voucher validation error:",
                    error
                );

                appliedCode = "";
                tienGiam = 0;

                capNhatTongTien();

                hienThiVoucher(
                    error.message ||
                    "Có lỗi khi kiểm tra mã giảm giá.",
                    "error"
                );

            } finally {
                buttonApply.disabled = false;
                buttonApply.textContent = "Áp dụng";
            }
        }

        if (buttonApply) {
            buttonApply.addEventListener(
                "click",
                apDungMaGiamGia
            );
        }

        if (inputMaCode) {
            inputMaCode.addEventListener(
                "input",
                lamMoiMaGiamGiaKhiThayDoi
            );

            inputMaCode.addEventListener(
                "keydown",
                function (event) {
                    if (event.key === "Enter") {
                        event.preventDefault();
                        apDungMaGiamGia();
                    }
                }
            );
        }

        // Cập nhật phí ship theo tỉnh/thành.
        if (inputTinh) {
            inputTinh.addEventListener(
                "input",
                tinhPhiVanChuyenTheoTinhThanh
            );

            inputTinh.addEventListener(
                "change",
                tinhPhiVanChuyenTheoTinhThanh
            );

            inputTinh.addEventListener(
                "blur",
                tinhPhiVanChuyenTheoTinhThanh
            );
        }

        var danhSachTinh =
            document.getElementById("DanhSachTinhThanh");

        if (danhSachTinh) {
            danhSachTinh.addEventListener(
                "click",
                function () {
                    window.setTimeout(
                        tinhPhiVanChuyenTheoTinhThanh,
                        0
                    );
                }
            );
        }

        capNhatTongTien();
        tinhPhiVanChuyenTheoTinhThanh();

        form.addEventListener(
            "submit",
            function (event) {
                if (!inputMaCode) {
                    return;
                }

                var code =
                    inputMaCode.value.trim().toUpperCase();

                if (code && code !== appliedCode) {
                    event.preventDefault();

                    hienThiVoucher(
                        "Bạn đã nhập mã mới. Hãy nhấn Áp dụng trước khi đặt hàng.",
                        "error"
                    );

                    if (buttonApply) {
                        buttonApply.focus();
                    }
                }
            }
        );
    });
})();
