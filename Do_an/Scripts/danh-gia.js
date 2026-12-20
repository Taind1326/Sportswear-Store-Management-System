(function () {
    'use strict';

    document.addEventListener('click', function (e) {
        var nut = e.target.closest('[data-review-more]');

        if (!nut) {
            return;
        }

        e.preventDefault();

        if (nut.disabled) {
            return;
        }

        var chuGoc = nut.textContent;
        var danhSach = nut.closest('.review-list');
        var khungNut = nut.closest('.review-more');

        if (!danhSach || !khungNut) {
            return;
        }

        var url = nut.getAttribute('data-url') +
            '?trang=' + encodeURIComponent(nut.getAttribute('data-trang'));

        nut.disabled = true;
        nut.textContent = 'Đang tải...';

        fetch(url, {
            credentials: 'same-origin',
            headers: { 'X-Requested-With': 'XMLHttpRequest' }
        })
            .then(function (res) {
                if (!res.ok) {
                    throw new Error('HTTP ' + res.status);
                }

                return res.text();
            })
            .then(function (html) {
                khungNut.remove();
                danhSach.insertAdjacentHTML('beforeend', html);
            })
            .catch(function () {
                nut.disabled = false;
                nut.textContent = 'Không tải được. Bấm để thử lại';
                window.setTimeout(function () {
                    nut.textContent = chuGoc;
                }, 3000);
            });
    });
})();