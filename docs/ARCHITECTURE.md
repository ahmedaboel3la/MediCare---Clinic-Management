# MediCare – Architecture

MediCare is a clinic management system: patients book appointments, doctors manage their schedule,
medical records and prescriptions, and admins approve doctors and follow the clinic's numbers.

This document explains how the code is organised, how a request travels through it, and the
conventions every page follows. For installing and running the project, see [SETUP.md](SETUP.md).

---

## 1. Technology

| Area | Choice |
|---|---|
| Web framework | ASP.NET Core MVC (.NET 10), Razor views |
| Data | Entity Framework Core 10 + SQL Server, code-first migrations |
| Accounts | ASP.NET Core Identity with three roles: **Patient**, **Doctor**, **Admin** |
| Real time | SignalR (`NotificationHub`) for in-app notifications |
| Front end | Bootstrap 5 (grid, modals), custom design tokens (`mc-` CSS), FullCalendar 6, Chart.js 4 |
| Reports | QuestPDF (PDF) and ClosedXML (Excel) |
| Messaging | SendGrid (email) and Twilio (SMS) for reminders |
| Tests | xUnit + EF Core InMemory (`MediCare.Tests`) |

---

## 2. Solution layout (N-Tier)

```mermaid
flowchart LR
    Browser -->|HTTP / SignalR| Web
    subgraph Web["MediCare.Web (presentation)"]
        C[Controllers] --> V[Views + view models]
        C --> WS["Web services<br/>PortalQueries, ClinicClock,<br/>LocalFileStorageService"]
        H[Hubs]
    end
    subgraph Services["MediCare.Services (business logic)"]
        I[Interfaces] --- Impl[Implementations]
        Impl --- F[Factories]
        Impl --- D[DTOs]
    end
    subgraph Data["MediCare.Data (data access)"]
        U[UnitOfWork + Repositories] --> Ctx[ApplicationDbContext]
        Ctx --> M[Migrations]
    end
    C -->|interfaces + DTOs| I
    Impl --> U
    WS -.->|read-only lookups| U
    Ctx --> DB[(SQL Server)]
```

| Project | Responsibility | Main folders |
|---|---|---|
| **MediCare.Data** | Entities, enums, `ApplicationDbContext`, migrations, Generic Repository + Unit of Work, role seeding | `Models/Entities`, `Models/Enums`, `DbContexts`, `Repositories`, `Migrations`, `Identity` |
| **MediCare.Services** | Business rules. Controllers only talk to these interfaces and receive DTOs | `Interfaces`, `Implementations`, `DTOs/<Area>`, `Factories`, `Common/ServiceResult.cs` |
| **MediCare.Web** | Controllers, Razor views, view models, static files, SignalR hub, background jobs | `Controllers`, `Views`, `Models/<Area>`, `Services`, `Hubs`, `BackgroundJobs`, `wwwroot` |
| **MediCare.Tests** | Unit tests for the booking rules | `AppointmentServiceTests.cs` |

**Dependency rule:** `Web → Services → Data`. A controller never creates a `DbContext` and never
writes through a repository; every change goes through a service so the rules live in one place.

One documented exception: `MediCare.Web/Services/PortalQueries.cs` reads through the Unit of Work for a
few things the DTOs don't expose yet (the signed-in user's `DoctorId`, a patient's `PatientId` on an
appointment, account status, the stored file name of a document). It is **read-only**. If the services
later return those values, controllers can switch to them and the class can shrink.

---

## 3. How a request flows

Example: a doctor clicks **Confirm** on a pending booking.

```mermaid
sequenceDiagram
    actor Doctor
    participant B as Browser (doctor-calendar.js)
    participant C as DoctorDashboardController
    participant P as PortalQueries
    participant S as AppointmentService
    participant U as UnitOfWork
    participant DB as SQL Server

    Doctor->>B: Confirm
    B->>C: POST /DoctorDashboard/UpdateStatus (anti-forgery token)
    C->>C: [Authorize(Roles = Doctor)]
    C->>P: GetDoctorIdAsync(User)
    C->>S: GetAppointmentByIdAsync(id)
    C->>C: appointment.DoctorId == my DoctorId? (else 404)
    C->>S: UpdateAppointmentStatusAsync(id, Confirmed)
    S->>U: rules + transaction (only Pending, not in the past)
    U->>DB: SaveChanges
    S-->>C: ServiceResult
    C-->>B: JSON { ok, message }
    B->>B: reload stats, list and calendar
```

The same pattern repeats everywhere: **authorize → find the signed-in user's profile → check the
item belongs to them → call the service → show the `ServiceResult` message**.

---

## 4. Roles and pages

| Area | Controller | Roles | Main routes |
|---|---|---|---|
| Sign in / register | `AccountController` | anonymous | `/Account/Login`, `/Account/RegisterPatient`, `/Account/RegisterDoctor`, `/Account/AccessDenied` |
| Doctor dashboard | `DoctorDashboardController` | Doctor | `/DoctorDashboard` (stats, calendar, pending requests), `/Appointments`, `/WorkingHours`, JSON: `/Events`, `/Appointment/{id}` |
| Doctor's patients | `DoctorPatientsController` | Doctor | `/DoctorPatients`, `/DoctorPatients/Details/{id}` |
| Medical records | `MedicalRecordsController` | Doctor | `/MedicalRecords`, `/Create`, `/Details/{id}`, `/Edit/{id}`, `/Download?documentId=` |
| Prescriptions | `PrescriptionsController` | Doctor | `/Prescriptions`, `/Create?medicalRecordId=`, `/Details/{id}` (also the print view) |
| Admin | `AdminDashboardController` | Admin | `/AdminDashboard` (KPIs + charts), `/Doctors`, `/Patients`, `/Appointments`, `/Specializations`, `/Reports`, `/Settings`, JSON: `/MonthlyChart`, `/RevenueChart`, `/SpecializationsChart`, `/DemographicsChart` |
| Branches | `AdminBranchesController` | Admin | `/AdminDashboard/Branches` (add / edit / delete when no doctors) |
| Report export | `AdminController.Export` | Admin | `/Admin/Export?report=monthly&format=pdf` |
| Doctors listing | `DoctorsController` | anonymous | `/Doctors`, `/Doctors/Details/{id}`, JSON: `/api/doctors/{id}/slots` |
| Booking | `BookingController` | Patient | `/Booking?doctorId=`, `/Booking/Reschedule/{id}`, JSON: `POST /Booking/Create` |
| Patient profile | `PatientController` | Patient | `/Patient` (appointments, history, prescriptions, info, allergies, notification preferences), `/Patient/Document/{id}` |
| Notifications | `NotificationsController` + `NotificationHub` | signed in | `/Notifications/Recent`, hub at `/hubs/notifications` |

After sign-in, `AccountController.RedirectToRoleHome` sends each role to its home:
Admin → `AdminDashboard`, Doctor → `DoctorDashboard`, Patient → `Patient`.

**Doctor approval:** a doctor registers as *Pending* and can't sign in (`ApprovedUserConfirmation`)
until an admin approves them on `/AdminDashboard/Doctors`.

---

## 5. Data model (main entities)

```mermaid
erDiagram
    ApplicationUser ||--o| Doctor : "doctor profile"
    ApplicationUser ||--o| Patient : "patient profile"
    Specialization ||--o{ Doctor : has
    Branch ||--o{ Doctor : "works at"
    Doctor ||--o{ DoctorSchedule : "weekly hours"
    Doctor ||--o{ DoctorVacation : "days off"
    Doctor ||--o{ Appointment : receives
    Patient ||--o{ Appointment : books
    Patient ||--o{ PatientAllergy : has
    Appointment ||--o| MedicalRecord : "produces (1:1)"
    MedicalRecord ||--o{ MedicalDocument : "files"
    MedicalRecord ||--o{ Prescription : has
    Prescription ||--o{ PrescriptionItem : "medications"
    ApplicationUser ||--o{ Notification : receives
```

* `Appointment` stores the date (`AppointmentDate`) and the times (`StartTime`, `EndTime`) separately,
  plus a snapshot of the doctor's `Fee` so old reports stay correct.
* Status flow: `Pending → Confirmed → Completed`, or `Pending → Rejected`, or `→ Cancelled`.
  `AppointmentService` enforces it (e.g. only pending appointments can be confirmed).
* One medical record per appointment (unique index). Records can also exist without an appointment.

---

## 6. Patterns used

| Pattern | Where | Why |
|---|---|---|
| Repository + Unit of Work | `MediCare.Data/Repositories` | One place for queries, one `SaveChangesAsync`/transaction per request |
| Service layer + DTOs | `MediCare.Services` | Business rules separate from HTTP; views never see entities |
| Factory | `AppointmentFactory`, `NotificationFactory` | Builds appointments and notifications with the right defaults per type |
| Result object | `ServiceResult` / `ServiceResult<T>` | Services return success or a readable error instead of throwing |
| Dependency injection | `Program.cs` | Every repository/service is registered once; controllers receive interfaces |
| View models | `MediCare.Web/Models/<Area>` | Each page gets exactly the data it shows, with validation attributes |
| Layouts + partials | `Views/Shared` | Shared shell (`_DashboardLayout`, `_AuthLayout`) and reusable blocks (`_StatCards`, `_PatientSummary`) |

---

## 7. Front-end conventions

* **Layouts**
  * `_Layout` – public pages (home, doctors listing).
  * `_AuthLayout` – sign-in, register, access denied (brand panel + form card).
  * `_DashboardLayout` – signed-in areas. The sidebar comes from `ViewData["Sidebar"]`, set in each
    folder's `_ViewStart.cshtml` (`_DoctorSidebar` or `_AdminSidebar`).
    `TempData["Success"]` / `TempData["Error"]` show a one-off message at the top.
* **CSS** (all classes start with `mc-` so they never clash with Bootstrap)
  * `dashboard.css` – design tokens (colours, fonts from the UI design) and the dashboard components.
  * `forms.css` – inputs, labels, validation errors, notices (shared by every form).
  * `auth.css` – sign-in / register pages. `print.css` – prescription page and its print version.
* **JavaScript** – one small file per page, no framework:
  `doctor-calendar.js` (FullCalendar + appointment modal), `doctor-actions.js` (reject dialog),
  `prescription-form.js` (medication rows + allergy warning), `admin-charts.js` (Chart.js),
  `auth.js` (show password, photo preview), `notifications.js` (SignalR client).
* **Calendar and charts load data as JSON** from controller actions (`/DoctorDashboard/Events`,
  `/AdminDashboard/MonthlyChart`, …), so the page HTML stays simple and the same endpoints can be reused.
* **Validation** – data annotations on view models give both server-side and browser-side checks
  (`_ValidationScriptsPartial` = jQuery Validation Unobtrusive).

---

## 8. Security

* `[Authorize(Roles = …)]` on every doctor/admin controller; unauthorised users get `/Account/AccessDenied`.
* **Ownership checks:** every doctor action loads the item and compares its `DoctorId` with the signed-in
  doctor's id, returning 404 otherwise. A doctor can't open another doctor's appointment, record,
  prescription or file by changing the id in the URL.
* All POST forms use anti-forgery tokens (`[ValidateAntiForgeryToken]`); `fetch` calls send the token too.
* **Passwords:** at least 8 characters with a digit and a lowercase letter; 5 failed attempts lock the account for 15 minutes.
* **Uploads:** medical files are checked (PDF/JPG/PNG, max 10 MB, max 5 per upload), stored with random
  names in `MediCare.Web/Uploads/MedicalDocuments` – **outside `wwwroot`**, so they can only be downloaded
  through `MedicalRecordsController.Download` after the ownership check. The folder is git-ignored.
* **Locking a patient** (admin) sets `IsActive = false` (new sign-ins are refused straight away) and
  refreshes the security stamp, so sessions that are already open are signed out at Identity's next
  security-stamp check (every 30 minutes by default).
* Names and other user text are always HTML-encoded by Razor or set with `textContent` in JavaScript.

---

## 9. Time zone

The clinic works in **Cairo time**. `AppointmentService` and `MediCare.Web/Services/ClinicClock.cs` use
the same rule (`Africa/Cairo` / `Egypt Standard Time`), so "today", "upcoming" and "past" are correct even
when the server runs in UTC (Azure). Dates the services store in UTC (`VisitDate`, `IssuedDate`,
`UploadedAt`, `SubmittedAt`) are shown with `ClinicClock.FromUtc(...)`.

---

## 10. Known gaps (team follow-ups)

| Item | Owner | Effect today |
|---|---|---|
| Real SMS / e-mail delivery (T33) | Omnia Hassan | Works once Twilio / SendGrid keys are set; not tried with real keys yet |
| Dark mode on public pages | – | Dashboards use real dark colours; public pages (home, booking, patient) use an inverted version of the light design |

Closed since the first version of this list: branches admin screen (`AdminBranchesController`) and the
patient area (`/Patient`, `/Booking` now use real data).
