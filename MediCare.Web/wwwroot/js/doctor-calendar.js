// T17 / T21 – Doctor dashboard calendar (FullCalendar v6).
// - Appointments come from data-events-url (DoctorDashboardController.Events).
// - Working hours (business hours, first/last hour) come from the doctor's schedule.
// - Clicking an appointment loads its details + quick patient info (data-details-url)
//   and offers Confirm / Reject / Mark completed / Add medical record.
(function () {
    'use strict';

    const el = document.getElementById('doctorCalendar');
    if (!el || typeof FullCalendar === 'undefined') {
        return;
    }

    const titleEl = document.getElementById('calendarTitle');
    const viewButtons = document.querySelectorAll('[data-cal-view]');
    const isSmallScreen = window.matchMedia('(max-width: 640px)').matches;
    const tokenInput = document.querySelector('input[name="__RequestVerificationToken"]');

    function parseJson(text, fallback) {
        try { return JSON.parse(text); } catch (e) { return fallback; }
    }

    // Turns one item from the server into what FullCalendar draws (colour class, background or card).
    function toCalendarEvent(item) {
        let tone = 'confirmed';
        if (item.kind === 'Blocked' || item.status === 'Pending') {
            tone = 'pending';
        } else if (item.status === 'Completed') {
            tone = 'muted';
        } else if (item.type === 'Video' || item.type === 'FollowUp') {
            tone = 'video';
        }

        return {
            id: item.id,
            title: item.title,
            start: item.start,
            end: item.end,
            display: item.display || 'auto',
            classNames: ['mc-fc-event', 'mc-fc-' + tone],
            extendedProps: { kind: item.kind, status: item.status, type: item.type, note: item.note }
        };
    }

    // Card content: patient name in bold, reason underneath. textContent so names can't inject HTML.
    function renderEventContent(arg) {
        const name = document.createElement('strong');
        name.textContent = arg.event.title;
        const note = document.createElement('span');
        note.textContent = arg.event.extendedProps.note || '';
        return { domNodes: [name, note] };
    }

    function renderSlotLabel(arg) {
        const hour = arg.date.getHours();
        return (hour % 12 || 12) + ' ' + (hour < 12 ? mcT('AM') : mcT('PM'));
    }

    function updateTitle(info) {
        if (!titleEl) return;
        const calendar = info.view.calendar;
        const lastDay = new Date(info.end.getTime() - 1);

        if (info.view.type === 'timeGridDay') {
            titleEl.textContent = calendar.formatDate(info.start, { weekday: 'long', day: 'numeric', month: 'short' });
        } else {
            titleEl.textContent = mcT('Week') + ' · ' + calendar.formatRange(info.start, lastDay, { day: 'numeric', month: 'short', separator: '–' });
        }
    }

    function markActiveView(viewType) {
        viewButtons.forEach(function (btn) {
            btn.setAttribute('aria-selected', btn.dataset.calView === viewType ? 'true' : 'false');
        });
    }

    // ---------- Appointment modal ----------

    const modalEl = document.getElementById('eventModal');
    const modal = modalEl && window.bootstrap ? new bootstrap.Modal(modalEl) : null;
    const $ = function (sel) { return modalEl.querySelector(sel); };
    let current = null;

    function setText(id, value) {
        document.getElementById(id).textContent = value === null || value === undefined || value === '' ? '—' : value;
    }

    function toggle(sel, show) {
        const node = $(sel);
        if (node) node.hidden = !show;
    }

    function fillModal(d) {
        current = d;
        setText('eventModalTitle', d.patientName);
        setText('eventModalWhen', d.when);
        const statusEl = document.getElementById('eventModalStatus');
        statusEl.textContent = mcT(d.status);
        statusEl.className = 'mc-status mc-status-' + d.status.toLowerCase();
        setText('eventModalType', d.type);
        setText('eventModalNote', d.rejectionReason ? (d.reason || '—') + ' · Rejected: ' + d.rejectionReason : d.reason);
        setText('eventModalFee', d.fee ? mcT('{0} EGP', d.fee.toLocaleString('en-GB')) : null);
        setText('patientAge', d.age);
        setText('patientGender', d.gender);
        setText('patientBlood', d.bloodType);
        setText('patientPhone', d.phone);
        setText('patientHistory', d.medicalHistory ? mcT('History:') + ' ' + d.medicalHistory : '');

        const allergies = document.getElementById('patientAllergies');
        allergies.replaceChildren();
        (d.allergies || []).forEach(function (name) {
            const tag = document.createElement('span');
            tag.className = 'mc-tag mc-tag-danger';
            tag.textContent = name;
            allergies.appendChild(tag);
        });
        if (!d.allergies || d.allergies.length === 0) {
            const none = document.createElement('span');
            none.className = 'mc-muted small';
            none.textContent = mcT('No known allergies');
            allergies.appendChild(none);
        }

        $('#eventModalPatient').href = d.patientUrl;
        toggle('#eventModalRecord', !!d.recordUrl);
        if (d.recordUrl) $('#eventModalRecord').href = d.recordUrl;
        toggle('#eventModalAddRecord', !!d.addRecordUrl);
        if (d.addRecordUrl) $('#eventModalAddRecord').href = d.addRecordUrl;
        toggle('[data-modal-status="Confirmed"]', d.canConfirm);
        toggle('[data-modal-status="Completed"]', d.canComplete);
        toggle('[data-modal-reject]', d.canReject);

        toggle('[data-modal-loading]', false);
        toggle('[data-modal-body]', true);
    }

    function showError(message) {
        const box = $('[data-modal-error]');
        box.textContent = message;
        box.hidden = false;
    }

    function openAppointment(id) {
        if (!modal) return;
        current = null;
        toggle('[data-modal-loading]', true);
        toggle('[data-modal-body]', false);
        $('[data-modal-error]').hidden = true;
        modalEl.querySelectorAll('[data-modal-status], [data-modal-reject], #eventModalRecord, #eventModalAddRecord')
            .forEach(function (b) { b.hidden = true; });
        setText('eventModalTitle', mcT('Appointment'));
        setText('eventModalWhen', '');
        modal.show();

        fetch(el.dataset.detailsUrl + '/' + encodeURIComponent(id), { headers: { 'Accept': 'application/json' } })
            .then(function (r) { if (!r.ok) throw new Error(); return r.json(); })
            .then(fillModal)
            .catch(function () {
                toggle('[data-modal-loading]', false);
                showError(mcT('Could not load this appointment.'));
            });
    }

    function postStatus(status) {
        if (!current) return;
        const body = new URLSearchParams({ id: current.id, status: status });
        if (tokenInput) body.append('__RequestVerificationToken', tokenInput.value);

        fetch(el.dataset.statusUrl, {
            method: 'POST',
            headers: { 'X-Requested-With': 'XMLHttpRequest', 'Accept': 'application/json' },
            body: body
        })
            .then(function (r) { return r.json().then(function (data) { return { ok: r.ok, data: data }; }); })
            .then(function (res) {
                if (!res.ok) { showError(res.data.message || mcT('Something went wrong. Please try again.')); return; }
                window.location.reload(); // refresh stats, pending list and calendar together
            })
            .catch(function () { showError(mcT('Something went wrong. Please try again.')); });
    }

    if (modalEl) {
        modalEl.querySelectorAll('[data-modal-status]').forEach(function (btn) {
            btn.addEventListener('click', function () { postStatus(btn.dataset.modalStatus); });
        });
        const rejectBtn = $('[data-modal-reject]');
        if (rejectBtn) {
            rejectBtn.addEventListener('click', function () {
                if (!current) return;
                modal.hide();
                window.MediCareDoctor && window.MediCareDoctor.openReject(current.id, current.patientName);
            });
        }
    }

    document.querySelectorAll('[data-open-appointment]').forEach(function (btn) {
        btn.addEventListener('click', function () { openAppointment(btn.dataset.openAppointment); });
    });

    // ---------- Calendar ----------

    const calendar = new FullCalendar.Calendar(el, {
        initialView: isSmallScreen ? 'listWeek' : 'timeGridWeek',
        locale: window.mcLang === 'ar' ? 'ar' : 'en-GB',
        direction: document.documentElement.dir || 'ltr',
        firstDay: 0,                 // week starts on Sunday
        headerToolbar: false,        // we use our own toolbar markup
        height: 'auto',
        allDaySlot: false,
        nowIndicator: true,
        slotMinTime: el.dataset.slotMin || '08:00:00',
        slotMaxTime: el.dataset.slotMax || '20:00:00',
        slotDuration: '00:30:00',
        slotLabelInterval: '01:00',
        slotLabelContent: renderSlotLabel,
        dayHeaderFormat: { weekday: 'short', day: 'numeric' },
        eventTimeFormat: { hour: 'numeric', minute: '2-digit', hour12: true },
        noEventsContent: mcT('No appointments in this period.'),
        businessHours: parseJson(el.dataset.businessHours, []),

        events: {
            url: el.dataset.eventsUrl,
            failure: function () {
                el.dataset.loadError = 'true';
                if (titleEl) titleEl.textContent = mcT('Could not load the calendar.');
            }
        },
        eventDataTransform: toCalendarEvent,
        eventContent: renderEventContent,
        eventClick: function (info) {
            if (info.event.display === 'background') return;
            info.jsEvent.preventDefault();
            openAppointment(info.event.id);
        },
        datesSet: function (info) {
            updateTitle(info);
            markActiveView(info.view.type);
        },
        loading: function (isLoading) {
            el.classList.toggle('is-loading', isLoading);
        }
    });

    calendar.render();

    document.querySelectorAll('[data-cal-action]').forEach(function (btn) {
        btn.addEventListener('click', function () {
            calendar[btn.dataset.calAction](); // prev() / next() / today()
        });
    });

    viewButtons.forEach(function (btn) {
        btn.addEventListener('click', function () {
            calendar.changeView(btn.dataset.calView);
        });
    });
})();
