(function () {
    "use strict";

    function initialize() {
        var frame = document.getElementById("noticePreviewFrame");
        var viewport = document.getElementById("noticePreviewViewport");
        var status = document.getElementById("noticePreviewStatus");
        var draft = document.getElementById("noticePreviewDraft");
        var title = document.getElementById("TieuDe");
        if (!(frame instanceof HTMLIFrameElement) || !viewport || !status || !draft || !title) return;

        var form = title.closest("form");
        if (!form) return;

        var columns = ["NhanTrai", "GiaTriTrai", "MoTaTrai", "NhanPhai", "GiaTriPhai", "MoTaPhai"];
        var fields = ["TieuDe", "NoiDung"].concat(columns);

        function value(name) {
            var field = document.getElementById(name);
            return field instanceof HTMLInputElement || field instanceof HTMLTextAreaElement
                ? field.value.trim() : "";
        }

        function fitPreview() {
            var doc = frame.contentDocument;
            if (!doc || !doc.body || !viewport) return;
            var scale = Math.min(1, viewport.clientWidth / 760);
            if (scale <= 0) return;
            frame.style.height = "1px";
            var height = Math.max(360, doc.body.scrollHeight);
            frame.style.height = height + "px";
            frame.style.transform = "scale(" + scale + ")";
            viewport.style.height = Math.ceil(height * scale) + "px";
        }

        function update() {
            var doc = frame.contentDocument;
            if (!doc || !doc.getElementById("previewTitle")) return;
            // All user content is text, never interpreted as HTML.
            fields.forEach(function (name) {
                var target = doc.getElementById(name === "TieuDe" ? "previewTitle" : name === "NoiDung" ? "previewContent" : "preview" + name);
                if (!target) return;
                target.textContent = value(name) || (name === "TieuDe" ? "Tiêu đề thông báo" : name === "NoiDung" ? "Nội dung thông báo sẽ hiển thị tại đây." : "…");
            });

            var entered = columns.filter(function (name) { return value(name).length > 0; }).length;
            var offers = doc.getElementById("previewOffers");
            if (offers) offers.hidden = entered === 0;
            draft.hidden = entered === 0 || entered === columns.length;

            var visible = document.getElementById("HienThi");
            status.textContent = visible instanceof HTMLInputElement && visible.checked
                ? "Đang chọn hiển thị sau khi lưu."
                : "Đang chọn ẩn sau khi lưu; khung này vẫn cho xem bản nháp.";
            window.requestAnimationFrame(fitPreview);
        }

        frame.addEventListener("load", function () {
            var doc = frame.contentDocument;
            if (!doc) return;
            [["data-bootstrap-css", "bootstrap"], ["data-promotion-css", "promotion"]].forEach(function (item) {
                if (doc.getElementById("previewCss-" + item[1])) return;
                var link = doc.createElement("link");
                link.id = "previewCss-" + item[1];
                link.rel = "stylesheet";
                link.href = frame.getAttribute(item[0]);
                link.addEventListener("load", fitPreview);
                doc.head.appendChild(link);
            });
            update();
        });

        // Isolated document uses the actual storefront popup CSS; no popup/seen script.
        frame.srcdoc = '<!doctype html><html lang="vi"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">' +
            '<style>html,body{margin:0;background:#edf5fc;font-family:Arial,sans-serif}.sportix-promotion{padding:12px}.sportix-promotion .promotion-card{width:100%;box-shadow:none}.sportix-promotion .promotion-body{overflow:visible}[hidden]{display:none!important}</style>' +
            '</head><body><div class="sportix-promotion"><div class="modal-content promotion-card">' +
            '<span class="promotion-close" aria-hidden="true">×</span><div class="modal-body promotion-body">' +
            '<span class="promotion-tag">SPORTIX SALE</span><h2 class="promotion-title" id="previewTitle"></h2>' +
            '<div class="promotion-offers" id="previewOffers" hidden><div class="promotion-offer">' +
            '<span class="promotion-label" id="previewNhanTrai"></span><strong class="promotion-value" id="previewGiaTriTrai"></strong><span class="promotion-note" id="previewMoTaTrai"></span>' +
            '</div><div class="promotion-offer"><span class="promotion-label" id="previewNhanPhai"></span><strong class="promotion-value" id="previewGiaTriPhai"></strong><span class="promotion-note" id="previewMoTaPhai"></span></div></div>' +
            '<p class="promotion-content" id="previewContent"></p><span class="promotion-button">Xem ưu đãi ngay <span aria-hidden="true">→</span></span>' +
            '</div></div></div></body></html>';

        window.addEventListener("resize", fitPreview);
        if (window.ResizeObserver) {
            new window.ResizeObserver(fitPreview).observe(viewport);
        }
        form.addEventListener("input", update);
        form.addEventListener("change", update);
        form.addEventListener("reset", function () { window.setTimeout(update, 0); });
    }

    if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", initialize);
    else initialize();
})();
