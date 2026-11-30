// T17 – Doctor dashboard calendar (FullCalendar v6).
// Reads appointments from the URL in data-events-url (DoctorDashboardController.Events)
// and connects our own toolbar buttons (prev / next / today, Day / Week / List) to the calendar.
(function () {
    'use strict';

    const el = document.getElementById('doctorCalendar');
    if (!el || typeof FullCalendar === 'undefined') {
        return;
    }

    const titleEl = document.getElementById('calendarTitle');
    const viewButtons = document.querySelectorAll('[data-cal-view]');
    const isSmallScreen = window.matchMedia('(max-width: 640px)').matches;

    // Turns one item from the server into what FullCalendar draws (colour class, background or card).
    function toCalendarEvent(item) {
        let tone = 'confirmed';
        if (item.kind === 'Blocked' || item.status === 'Pending') {
            tone = 'pending';
        } else if (item.type === 'Video' || item.type === 'FollowUp') {
            tone = 'video';
        } else if (item.status === 'Completed' || item.status === 'Cancelled' || item.status === 'Rejected') {
            tone = 'muted';
        }

        return {
            id: item.id,
            title: item.title,
            start: item.start,
            end: item.end,
            display: item.display || 'auto',
            classNames: ['mc-fc-event', 'mc-fc-' + tone],
            extendedProps: {
                kind: item.kind,
                status: item.status,
                type: item.type,
                note: item.note
            }
        };
    }

    // Card content: patient name in bold, reason underneath. Built with textContent so names can't inject HTML.
    function renderEventContent(arg) {
        const name = document.createElement('strong');
        name.textContent = arg.event.title;

        const note = document.createElement('span');
        note.textContent = arg.event.extendedProps.note || '';

        return { domNodes: [name, note] };
    }

    // "9 AM", "10 AM", ... to match the design.
    function renderSlotLabel(arg) {
        const hour = arg.date.getHours();
        return (hour % 12 || 12) + (hour < 12 ? ' AM' : ' PM');
    }

    function updateTitle(info) {
        if (!titleEl) return;
        const calendar = info.view.calendar;
        const lastDay = new Date(info.end.getTime() - 1);

        if (info.view.type === 'timeGridDay') {
            titleEl.textContent = calendar.formatDate(info.start, { weekday: 'long', day: 'numeric', month: 'short' });
        } else {
            const range = calendar.formatRange(info.start, lastDay, { day: 'numeric', month: 'short', separator: '–' });
            titleEl.textContent = 'Week · ' + range;
        }
    }

    function markActiveView(viewType) {
        viewButtons.forEach(function (btn) {
            btn.setAttribute('aria-selected', btn.dataset.calView === viewType ? 'true' : 'false');
        });
    }

    const modalEl = document.getElementById('eventModal');
    const modal = modalEl && window.bootstrap ? new bootstrap.Modal(modalEl) : null;

    function showEventDetails(info) {
        const ev = info.event;
        if (!modal || ev.display === 'background') return;
        info.jsEvent.preventDefault();

        const calendar = info.view.calendar;
        const status = ev.extendedProps.kind === 'Blocked' ? 'Blocked' : (ev.extendedProps.status || '—');

        document.getElementById('eventModalTitle').textContent = ev.title;
        document.getElementById('eventModalWhen').textContent =
            calendar.formatDate(ev.start, { weekday: 'short', day: 'numeric', month: 'short' }) + ' · ' +
            calendar.formatRange(ev.start, ev.end, { hour: 'numeric', minute: '2-digit', hour12: true, separator: '–' });

        const statusEl = document.getElementById('eventModalStatus');
        statusEl.textContent = status;
        statusEl.className = 'mc-status mc-status-' + status.toLowerCase();

        document.getElementById('eventModalType').textContent = ev.extendedProps.type || '—';
        document.getElementById('eventModalNote').textContent = ev.extendedProps.note || '—';
        modal.show();
    }

    const calendar = new FullCalendar.Calendar(el, {
        initialView: isSmallScreen ? 'listWeek' : 'timeGridWeek',
        initialDate: el.dataset.initialDate || undefined, // sample data week; T21 removes this so it opens on today
        locale: 'en-GB',
        firstDay: 0,                 // week starts on Sunday
        headerToolbar: false,        // we use our own toolbar markup
        height: 'auto',
        allDaySlot: false,
        nowIndicator: true,
        slotMinTime: '09:00:00',
        slotMaxTime: '18:00:00',
        slotDuration: '00:30:00',
        slotLabelInterval: '01:00',
        slotLabelContent: renderSlotLabel,
        dayHeaderFormat: { weekday: 'short', day: 'numeric' },
        eventTimeFormat: { hour: 'numeric', minute: '2-digit', hour12: true },
        noEventsContent: 'No appointments in this period',

        // Shades the hours outside the doctor's working hours (from the Working hours card).
        businessHours: [
            { daysOfWeek: [0, 1, 2, 3, 4], startTime: '09:00', endTime: '18:00' }, // Sun – Thu
            { daysOfWeek: [6], startTime: '10:00', endTime: '14:00' }               // Saturday
        ],

        events: {
            url: el.dataset.eventsUrl,
            failure: function () {
                el.dataset.loadError = 'true';
                if (titleEl) titleEl.textContent = 'Could not load appointments';
            }
        },
        eventDataTransform: toCalendarEvent,
        eventContent: renderEventContent,
        eventClick: showEventDetails,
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
