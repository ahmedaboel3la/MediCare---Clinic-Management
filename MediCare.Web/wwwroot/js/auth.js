// T05 – small helpers for the sign-in / register pages.
(function () {
    'use strict';

    // Show / hide password
    document.querySelectorAll('[data-password-toggle]').forEach(function (btn) {
        const input = btn.parentElement.querySelector('input');
        btn.addEventListener('click', function () {
            const show = input.type === 'password';
            input.type = show ? 'text' : 'password';
            btn.textContent = show ? mcT('Hide') : mcT('Show');
            btn.setAttribute('aria-label', show ? mcT('Hide password') : mcT('Show password'));
        });
    });

    // Doctor photo: preview + size / type check before upload (the server checks again)
    const photoInput = document.querySelector('[data-photo-input]');
    const preview = document.querySelector('[data-photo-preview]');
    if (photoInput && preview) {
        const allowed = ['image/jpeg', 'image/png', 'image/webp'];
        const maxBytes = 2 * 1024 * 1024;
        const errorEl = photoInput.closest('.mc-field').querySelector('.mc-field-error');

        photoInput.addEventListener('change', function () {
            const file = photoInput.files && photoInput.files[0];
            errorEl.textContent = '';
            preview.hidden = true;
            if (!file) return;

            if (allowed.indexOf(file.type) === -1) {
                errorEl.textContent = mcT('Photo must be JPG, PNG or WEBP.');
                photoInput.value = '';
                return;
            }
            if (file.size > maxBytes) {
                errorEl.textContent = mcT('Photo must be 2 MB or smaller.');
                photoInput.value = '';
                return;
            }
            preview.src = URL.createObjectURL(file);
            preview.hidden = false;
        });
    }
})();
