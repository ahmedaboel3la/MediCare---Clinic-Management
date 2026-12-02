# MediCare – User Manual

MediCare lets patients find a doctor and book an appointment, doctors manage their schedule, records and
prescriptions, and the clinic admin approve doctors and follow the clinic's numbers.

> The screenshots use the **demo data** (see `docs/SETUP.md` → *Demo data*). All demo accounts use the
> password `Demo12345`. Every page has a **Dark mode / Light mode** switch (top bar, or the bottom of the
> dashboard menu); the choice is remembered on that browser.

---

## 1. Visitors

### Home page

![Home page](images/01-home.jpg)

- **Search**: pick a specialization, type a city, branch or doctor name, and optionally a date — only doctors
  with free times on that date are shown.
- **Next available**: the three doctors with the earliest free time. Click one to book.
- **Filters** on the left: available today / this week, branch, maximum consultation fee. **Sort by** earliest
  available, lowest fee or most experienced.
- **Book** on a doctor card opens the booking page; the doctor's name opens their profile.

![Home page in dark mode](images/02-home-dark.jpg)

### Sign in / register

![Sign in](images/03-sign-in.jpg)

- **Register as patient**: name, e-mail, phone, password, date of birth and gender. You are signed in right away.
- **Register as doctor**: also specialization, branch, license number, fee, experience, an optional photo and bio.
  A new doctor is **waiting for approval** and can sign in only after the admin approves the account.
- After signing in, each role goes to its own home: patient → profile, doctor → dashboard, admin → overview.

---

## 2. Patients

### Booking an appointment

![Booking – choose a date](images/04-booking.jpg)

1. Open a doctor (home page or **Find doctors**) and click **Book**.
2. The calendar shows, for each day, how many times are free: **teal** = available, **orange** = few left,
   **grey** = full, day off or vacation.
3. Click a day to see its free times, then click a time.

![Booking – choose a time and confirm](images/05-booking-times.jpg)

4. Choose the visit type (in-clinic, video, or follow-up — a follow-up needs a completed visit with the same
   doctor in the last 30 days), add a reason if you like, and choose SMS / e-mail reminders.
5. Click **Request appointment**. The appointment is **Pending** until the doctor confirms it; you get a
   notification (bell + pop-up) when they confirm or reject it.

If somebody books the same time a second before you, the page tells you and refreshes the free times.

### Patient profile

![Patient profile](images/06-patient-profile.jpg)

- **Upcoming appointments** with their status. **Reschedule** opens the booking page for a new time (the doctor
  confirms again); **Cancel** frees the time and tells the doctor.
- **Past & cancelled** appointments.
- **Medical history**: diagnosis, symptoms and treatment from each visit, with the doctor's files
  (test results, X-rays) to download. Only you (and your doctor) can download them.
- **Prescription**: medicines, dosage, frequency and duration. Switch between prescriptions, **Print** or
  **Save as PDF**.
- **Personal Info**: name, phone, date of birth, gender, blood type, address, emergency contact, medical history.
- **Allergies & conditions**: add or remove.
- **Notification preferences**: SMS, e-mail, in-app alerts, and when to be reminded (24 h, 2 h or both).

---

## 3. Doctors

### Dashboard

![Doctor dashboard](images/07-doctor-dashboard.jpg)

- The newest **booking request** at the top, with **Confirm**.
- Today's numbers: appointments, pending requests, patients this week, prescriptions issued.
- **Week calendar** (day / week / list) of your appointments; click one to see the patient's details.
- **Pending requests**: **Confirm** or **Reject** (the patient is notified at once).
- The **bell** shows new notifications (e.g. a new booking) without reloading the page.

![Doctor dashboard in dark mode](images/08-doctor-dashboard-dark.jpg)

### Working hours and vacations

![Working hours](images/09-working-hours.jpg)

- Tick the days you work, set start / end time and the slot length. Patients can only book inside these hours.
- **Add a vacation** (from / to): those days show as unavailable on the booking page.

### Patients, medical records and prescriptions

- **Patients**: everyone who booked with you, with their last and next visit.
- **Medical records**: add a record after a visit (symptoms, diagnosis, treatment) and upload files.
- **Prescriptions**: write a prescription with several medicines; it has a print-ready view.

---

## 4. Clinic admin

The first admin account comes from `SeedAdmin` in `appsettings.json` (see `docs/SETUP.md`).

### Overview

![Admin overview](images/10-admin-overview.jpg)

Appointments this month, active doctors, patients and revenue, with charts for monthly appointments, the most
popular specializations, revenue and patient demographics. **Export Excel / Export PDF** downloads the report.

### Doctors (approval)

![Admin – doctors](images/11-admin-doctors.jpg)

New doctors appear as **Pending**. **Approve** lets them sign in and appear to patients; **Reject** refuses the
registration. Search by name, e-mail or license and filter by status.

### Branches

![Admin – branches](images/12-admin-branches.jpg)

Edit a branch in the table and click **Save**, or add a new one below. A branch that still has doctors can't be
deleted.

### Other admin pages

- **Patients**: all patients; lock / unlock an account.
- **Appointments**: every appointment in the clinic with filters.
- **Specializations**: add, rename, deactivate (hidden from patients and new registrations).
- **Reports**: monthly statistics, top doctors and specializations, demographics, revenue — as PDF or Excel.
- **Clinic settings**: clinic-wide values.
