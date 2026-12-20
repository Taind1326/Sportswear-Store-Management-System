(function () {
    "use strict";

    var nguon = document.getElementById("bcDuLieu");
    if (!nguon || typeof window.Chart !== "function") return;

    var du;
    try { du = JSON.parse(nguon.textContent); } catch (e) { return; }

    var tien = new Intl.NumberFormat("vi-VN", { style: "currency", currency: "VND", maximumFractionDigits: 0 });
    var gon = new Intl.NumberFormat("vi-VN", { notation: "compact", maximumFractionDigits: 1 });
    var giamChuyenDong = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    var bangMau = ["#119DFF", "#A8E82E", "#0F172A", "#F59E0B", "#8B5CF6", "#14B8A6"];

    Chart.defaults.color = "#64748B";
    Chart.defaults.font.family = getComputedStyle(document.body).fontFamily;
    Chart.defaults.animation = giamChuyenDong ? false : { duration: 450 };

    var bieuDo = {};
    function dat(id, cauHinh) {
        var cv = document.getElementById(id);
        if (!cv) return;
        if (bieuDo[id]) bieuDo[id].destroy();
        try { bieuDo[id] = new Chart(cv, cauHinh); }
        catch (e) { cv.parentNode.hidden = true; }
    }

    // ===== Doanh thu =====
    var trangThai = { kieu: du.doanhThu && du.doanhThu.thu ? "ketHop" : "duong", soNgay: du.doanhThu ? du.doanhThu.macDinh : 0 };

    function veDoanhThu() {
        var d = du.doanhThu;
        if (!d) return;
        var n = trangThai.soNgay;
        var cat = function (a) { return a && n ? a.slice(-n) : a; };
        var ds = [];

        if (trangThai.kieu === "ketHop" && d.thu) {
            // Chế độ "Thu / hoàn": hai cột cạnh nhau, không có đường
            ds.push({ label: "Tiền thu", data: cat(d.thu), backgroundColor: "#119DFF", borderRadius: 6, maxBarThickness: 26 });
            ds.push({ label: "Hoàn tiền", data: cat(d.hoan), backgroundColor: "#F87171", borderRadius: 6, maxBarThickness: 26 });
        } else {
            // Chế độ "Thực thu": một cột, âm thì đổi sang màu đỏ
            var thuc = cat(d.thucThu);
            ds.push({
                label: "Thực thu",
                data: thuc,
                backgroundColor: thuc.map(function (v) { return v < 0 ? "#F87171" : "#119DFF"; }),
                borderRadius: 6,
                maxBarThickness: 32
            });
        }

        dat("bcBieuDoDoanhThu", {
            type: "bar",
            data: { labels: cat(d.nhan), datasets: ds },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                interaction: { mode: "index", intersect: false },
                plugins: {
                    legend: { display: ds.length > 1, position: "bottom", labels: { usePointStyle: true, boxWidth: 8 } },
                    tooltip: { callbacks: { label: function (c) { return c.dataset.label + ": " + tien.format(c.parsed.y); } } }
                },
                scales: {
                    x: { grid: { display: false }, border: { color: "#E3EEF8" }, ticks: { maxRotation: 0, autoSkip: true, maxTicksLimit: 10 } },
                    y: { beginAtZero: true, grid: { color: "#EEF4FA" }, border: { display: false }, ticks: { maxTicksLimit: 6, callback: function (v) { return gon.format(v); } } }
                }
            }
        });
    }

    // ===== Biểu đồ tròn =====
    function veTron(id, d, laTien) {
        if (!d || !d.giaTri || d.giaTri.length === 0) return;
        var mau = d.mau || d.nhan.map(function (_, i) { return bangMau[i % bangMau.length]; });
        dat(id, {
            type: "doughnut",
            data: { labels: d.nhan, datasets: [{ data: d.giaTri, backgroundColor: mau, borderColor: "#fff", borderWidth: 3, hoverOffset: 6 }] },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                cutout: "66%",
                plugins: {
                    legend: { display: false },
                    tooltip: { callbacks: { label: function (c) { return c.label + ": " + (laTien ? tien.format(c.parsed) : c.parsed + " đơn"); } } }
                }
            }
        });
    }

    // ===== Nút chuyển kiểu / khoảng =====
    Array.prototype.forEach.call(document.querySelectorAll(".bc-seg[data-bc-nhom]"), function (nhom) {
        nhom.addEventListener("click", function (e) {
            var nut = e.target.closest("button[data-gia-tri]");
            if (!nut) return;
            Array.prototype.forEach.call(nhom.querySelectorAll("button"), function (b) {
                var bat = b === nut;
                b.classList.toggle("on", bat);
                b.setAttribute("aria-pressed", bat ? "true" : "false");
            });
            var loai = nhom.getAttribute("data-bc-nhom");
            if (loai === "soNgay") trangThai.soNgay = parseInt(nut.getAttribute("data-gia-tri"), 10);
            if (loai === "kieu") trangThai.kieu = nut.getAttribute("data-gia-tri");
            veDoanhThu();
        });
    });

    veDoanhThu();
    veTron("bcBieuDoTrangThai", du.trangThai, false);
    veTron("bcBieuDoPhuongThuc", du.phuongThuc, true);
})();