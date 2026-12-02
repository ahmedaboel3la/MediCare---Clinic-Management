// T21 – Reject dialog shared by the dashboard and the Appointments list.
// Any button with data-reject-appointment="id" (and data-patient="name") opens #rejectModal.
(function () {
    'use strict';

    const modalEl = document.getElementById('rejectModal');
    if (!modalEl || !window.bootstrap) return;

    const modal = new bootstrap.Modal(modalEl);

    function openReject(id, patientName) {
        modalEl.querySelector('[data-reject-id]').value = id;
        modalEl.querySelector('[data-reject-patient]').textContent = patientName || 'this patient';
        modalEl.querySelector('textarea').value = '';
        modal.show();
    }

    document.querySelectorAll('[data-reject-appointment]').forEach(function (btn) {
        btn.addEventListener('click', function () {
            openReject(btn.dataset.rejectAppointment, btn.dataset.patient);
        });
    });

    // Used by doctor-calendar.js (Reject button inside the appointment modal).
    window.MediCareDoctor = { openReject: openReject };
})();
