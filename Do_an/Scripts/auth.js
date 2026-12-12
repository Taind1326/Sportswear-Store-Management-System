(function () {
    "use strict";

    function datLoi(form, ten, thongBao) {
        var input = form.elements[ten];
        var span = form.querySelector(
            '[data-valmsg-for="' + ten + '"]'
        );

        if (span) {
            span.textContent = thongBao || "";
            span.classList.toggle(
                "field-validation-error",
                !!thongBao
            );
            span.classList.toggle(
                "field-validation-valid",
                !thongBao
            );
        }

        if (input && input.classList) {
            input.classList.toggle(
                "input-validation-error",
                !!thongBao
            );
            input.setAttribute(
                "aria-invalid",
                thongBao ? "true" : "false"
            );

            var khung = input.closest(".auth-input");

            if (khung) {
                khung.classList.toggle(
                    "is-invalid",
                    !!thongBao
                );
            }
        }

        return !thongBao;
    }

    function focusLoi(form) {
        var input = form.querySelector(
            ".input-validation-error"
        );

        if (input) input.focus();
    }

    function khoaNutGui(form) {
        var nut = form.querySelector(
            'button.auth-submit[type="submit"]'
        );

        window.setTimeout(function () {
            if (nut) nut.disabled = true;
        }, 0);
    }

    // Khi quay lại bằng nút Back, cho phép gửi form lại.
    window.addEventListener("pageshow", function () {
        document.querySelectorAll(
            '.auth-card button.auth-submit[type="submit"]'
        ).forEach(function (nut) {
            nut.disabled = false;
        });
    });

    // Hiện / ẩn mật khẩu.
    document.querySelectorAll(
        "[data-toggle-password]"
    ).forEach(function (nut) {
        nut.addEventListener("click", function () {
            var khung = nut.closest(".auth-input");
            var input = khung && khung.querySelector("input");

            if (!input) return;

            var hien = input.type === "password";
            input.type = hien ? "text" : "password";

            var icon = nut.querySelector("i");

            if (icon) {
                icon.className = hien
                    ? "bi bi-eye-slash"
                    : "bi bi-eye";
            }

            nut.setAttribute(
                "aria-label",
                hien ? "Ẩn mật khẩu" : "Hiện mật khẩu"
            );
        });
    });
    // Đăng nhập Google: gửi kèm lựa chọn "Ghi nhớ đăng nhập".
    document.querySelectorAll(
        "[data-google-login]"
    ).forEach(function (link) {
        link.addEventListener("click", function () {
            var ghiNho = document.querySelector(
                'input[name="GhiNho"]'
            );

            var url = new URL(link.href, window.location.href);

            url.searchParams.set(
                "ghiNho",
                ghiNho && ghiNho.checked ? "true" : "false"
            );

            link.href = url.toString();
        });
    });
    // Thông báo ngay dưới nhóm nút mạng xã hội.
    document.querySelectorAll(
        "[data-social]"
    ).forEach(function (nut) {
        nut.addEventListener("click", function () {
            var ghiChu = document.getElementById(
                "authSocialNote"
            );

            if (!ghiChu) return;

            ghiChu.textContent =
                "Đăng nhập bằng " +
                nut.getAttribute("data-social") +
                " chưa được hỗ trợ. Vui lòng dùng email.";

            ghiChu.hidden = false;
        });
    });

    document.querySelectorAll(
        "[data-chua-co]"
    ).forEach(function (link) {
        link.addEventListener("click", function (event) {
            event.preventDefault();
        });
    });

    // Đăng nhập.
    var formDangNhap = document.getElementById(
        "formDangNhap"
    );

    if (formDangNhap) {
        formDangNhap.addEventListener(
            "submit",
            function (event) {
                var email = formDangNhap.elements[
                    "TenDangNhap"
                ].value.trim();

                var matKhau = formDangNhap.elements[
                    "MatKhau"
                ].value;

                // Vẫn cho phép tên đăng nhập của admin.
                var emailHopLe = datLoi(
                    formDangNhap,
                    "TenDangNhap",
                    !email
                        ? "Vui lòng nhập email."
                        : email.length > 254
                            ? "Giá trị nhập quá dài."
                            : ""
                );

                var matKhauHopLe = datLoi(
                    formDangNhap,
                    "MatKhau",
                    !matKhau.trim()
                        ? "Vui lòng nhập mật khẩu."
                        : ""
                );

                if (!emailHopLe || !matKhauHopLe) {
                    event.preventDefault();
                    focusLoi(formDangNhap);
                    return;
                }

                if (event.defaultPrevented) return;

                khoaNutGui(formDangNhap);
            }
        );
    }

    // Đăng ký theo ba bước.
    var form = document.getElementById("formDangKy");

    if (!form) return;

    var panes = form.querySelectorAll("[data-pane]");
    var steps = document.querySelectorAll(".auth-step");
    var lines = document.querySelectorAll(".auth-line");
    var thanh = document.getElementById("meterBar");
    var chu = document.getElementById("meterText");
    var hienTai = 1;

    var quyTac = {
        len: function (s) {
            return s.length >= 8;
        },
        upper: function (s) {
            return /[A-Z]/.test(s);
        },
        digit: function (s) {
            return /\d/.test(s);
        },
        special: function (s) {
            return /[^A-Za-z0-9]/.test(s);
        }
    };

    function o(ten) {
        return form.elements[ten];
    }

    function loi(ten, thongBao) {
        return datLoi(form, ten, thongBao);
    }

    function demQuyTac(matKhau) {
        return Object.keys(quyTac).filter(function (ten) {
            return quyTac[ten](matKhau);
        }).length;
    }

    function capNhatDoManh() {
        var matKhau = o("MatKhau").value;
        var soQuyTac = demQuyTac(matKhau);
        var nhan = [
            "",
            "Yếu",
            "Trung bình",
            "Mạnh",
            "Rất mạnh"
        ];

        form.querySelectorAll(
            "[data-rule]"
        ).forEach(function (dong) {
            var ten = dong.getAttribute("data-rule");
            var dat = quyTac[ten](matKhau);

            dong.classList.toggle("is-met", dat);

            var icon = dong.querySelector("i");

            if (icon) {
                icon.className = dat
                    ? "bi bi-check-circle-fill"
                    : "bi bi-circle";
            }
        });

        if (thanh) {
            thanh.style.width = (soQuyTac * 25) + "%";
            thanh.className =
                "auth-meter-bar level-" + soQuyTac;
        }

        if (chu) {
            chu.className =
                "auth-meter-text level-" + soQuyTac;
            chu.textContent = nhan[soQuyTac];
        }
    }

    function kiemTraBuoc1() {
        var ho = o("Ho").value.trim();
        var ten = o("Ten").value.trim();
        var email = o("Email").value.trim();
        var sdt = o("SoDienThoai").value.trim();

        var a = loi(
            "Ho",
            !ho
                ? "Vui lòng nhập họ."
                : ho.length > 45
                    ? "Họ tối đa 45 ký tự."
                    : ""
        );

        var b = loi(
            "Ten",
            !ten
                ? "Vui lòng nhập tên."
                : ten.length > 45
                    ? "Tên tối đa 45 ký tự."
                    : ""
        );

        var c = loi(
            "Email",
            !email
                ? "Vui lòng nhập email."
                : email.length > 254
                    ? "Email tối đa 254 ký tự."
                    : !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)
                        ? "Email không hợp lệ."
                        : ""
        );

        var d = loi(
            "SoDienThoai",
            !sdt
                ? "Vui lòng nhập số điện thoại."
                : !/^(0\d{9}|\+84\d{9})$/.test(sdt)
                    ? "Số điện thoại không hợp lệ (ví dụ 0987654321)."
                    : ""
        );

        return a && b && c && d;
    }

    function kiemTraBuoc2() {
        var matKhau = o("MatKhau").value;
        var xacNhan = o("XacNhanMatKhau").value;

        var a = loi(
            "MatKhau",
            !matKhau.trim()
                ? "Vui lòng nhập mật khẩu."
                : demQuyTac(matKhau) < 4
                    ? "Mật khẩu từ 8 ký tự, gồm chữ hoa, chữ số và ký tự đặc biệt."
                    : ""
        );

        var b = loi(
            "XacNhanMatKhau",
            !xacNhan.trim()
                ? "Vui lòng nhập lại mật khẩu."
                : xacNhan !== matKhau
                    ? "Mật khẩu nhập lại không khớp."
                    : ""
        );

        return a && b;
    }

    function kiemTraBuoc3() {
        return loi(
            "DongYDieuKhoan",
            o("DongYDieuKhoan").checked
                ? ""
                : "Vui lòng đồng ý với điều khoản để tiếp tục."
        );
    }

    var kiemTra = {
        1: kiemTraBuoc1,
        2: kiemTraBuoc2,
        3: kiemTraBuoc3
    };

    function dienTomTat() {
        document.getElementById("sumTen").textContent =
            (o("Ho").value.trim() + " " +
                o("Ten").value.trim()).trim();

        document.getElementById("sumEmail").textContent =
            o("Email").value.trim();

        document.getElementById("sumSdt").textContent =
            o("SoDienThoai").value.trim();
    }

    function hienBuoc(soBuoc, khoiTao) {
        hienTai = soBuoc;

        panes.forEach(function (pane) {
            pane.hidden =
                Number(pane.getAttribute("data-pane")) !== soBuoc;
        });

        steps.forEach(function (step) {
            var so = Number(step.getAttribute("data-step"));

            step.classList.toggle("is-done", so < soBuoc);
            step.classList.toggle("is-active", so === soBuoc);
        });

        lines.forEach(function (line, index) {
            line.classList.toggle(
                "is-done",
                index + 1 < soBuoc
            );
        });

        if (soBuoc === 3) dienTomTat();

        if (!khoiTao) {
            var pane = form.querySelector(
                '[data-pane="' + soBuoc + '"]'
            );

            var input = pane && pane.querySelector(
                "input:not([type=hidden])"
            );

            if (input) input.focus();
        }
    }

    function tiepTheo() {
        if (!kiemTra[hienTai]()) {
            focusLoi(form);
            return;
        }

        if (hienTai < 3) hienBuoc(hienTai + 1);
    }

    form.querySelectorAll(
        "[data-next]"
    ).forEach(function (nut) {
        nut.addEventListener("click", tiepTheo);
    });

    form.querySelectorAll(
        "[data-back]"
    ).forEach(function (nut) {
        nut.addEventListener("click", function () {
            if (hienTai > 1) hienBuoc(hienTai - 1);
        });
    });

    form.addEventListener("keydown", function (event) {
        if (
            event.key === "Enter" &&
            hienTai < 3 &&
            event.target.tagName === "INPUT"
        ) {
            event.preventDefault();
            tiepTheo();
        }
    });

    form.addEventListener("input", function (event) {
        if (event.target.name) {
            loi(event.target.name, "");
        }
    });

    form.addEventListener("change", function (event) {
        if (event.target.name) {
            loi(event.target.name, "");
        }
    });

    o("MatKhau").addEventListener(
        "input",
        capNhatDoManh
    );

    form.addEventListener("submit", function (event) {
        var ok1 = kiemTraBuoc1();
        var ok2 = kiemTraBuoc2();
        var ok3 = kiemTraBuoc3();

        var buocLoi = !ok1 ? 1 : !ok2 ? 2 : !ok3 ? 3 : 0;

        if (buocLoi) {
            event.preventDefault();
            hienBuoc(buocLoi);
            focusLoi(form);
            return;
        }

        if (event.defaultPrevented) return;

        khoaNutGui(form);
    });

    // Server trả lỗi email trùng hoặc dữ liệu không hợp lệ:
    // mở đúng bước chứa ô đang lỗi.
    capNhatDoManh();

    var buocDau = 1;
    var loiServer = form.querySelector(
        ".field-validation-error"
    );

    if (loiServer) {
        var paneLoi = loiServer.closest("[data-pane]");

        if (paneLoi) {
            buocDau = Number(
                paneLoi.getAttribute("data-pane")
            );
        }
    }

    hienBuoc(buocDau, true);
})();