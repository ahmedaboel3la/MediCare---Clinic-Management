# MediCare – Setup guide

Follow these steps to run MediCare on your machine. It takes about 10 minutes the first time.
For how the code is organised, see [ARCHITECTURE.md](ARCHITECTURE.md).

---

## 1. Prerequisites

| Tool | Version | Check |
|---|---|---|
| .NET SDK | 10.x | `dotnet --version` |
| SQL Server | Express, Developer or LocalDB | `sqllocaldb info` or SQL Server Configuration Manager |
| Git | any recent | `git --version` |
| IDE (optional) | Visual Studio 2022/2026 or VS Code with C# Dev Kit | – |

`sqlcmd` (ships with SQL Server) is useful for the seed scripts below.

---

## 2. Get the code

```powershell
git clone https://github.com/ahmedaboel3la/MediCare---Clinic-Management.git
cd MediCare---Clinic-Management
git checkout main
```

Work on your own branch (`feature/<your-name>-<task>`) and open a pull request into `main`.

---

## 3. Configure the database connection

`MediCare.Web/appsettings.json` **is in Git** and is ready for a local run: it points to LocalDB
(`(localdb)\mssqllocaldb`) and has a development `SeedAdmin` account, so after `git pull` you can press
**F5** straight away. It must only ever hold local, development values — never real keys or passwords
(`appsettings.Production.json` stays out of Git).

If you use another SQL Server, change `ConnectionStrings:DefaultConnection` **on your machine only** (don't commit
that change):

| SQL Server | Connection string |
|---|---|
| SQL Express | `Server=.\\SQLEXPRESS;Database=MediCareDB;Trusted_Connection=True;TrustServerCertificate=True` |
| LocalDB | `Server=(localdb)\\MSSQLLocalDB;Database=MediCareDB;Trusted_Connection=True;TrustServerCertificate=True` |
| Default instance | `Server=.;Database=MediCareDB;Trusted_Connection=True;TrustServerCertificate=True` |

(In JSON, a backslash is written as `\\`.)

Optional keys (leave empty if you don't test them):

| Section | Used for |
|---|---|
| `SendGrid:ApiKey`, `FromEmail`, `FromName` | Email reminders (T26) |
| `Twilio:AccountSid`, `AuthToken`, `PhoneNumber` | SMS reminders (T26) |

Never commit real keys. For your own machine you can also use user secrets:
`dotnet user-secrets set "SendGrid:ApiKey" "<key>" --project MediCare.Web`.

---

## 4. Build and run

```powershell
dotnet tool restore
dotnet build
dotnet run --project MediCare.Web --launch-profile http
```

Open **http://localhost:5016/Account/Login**.

On the first run in Development the app:
1. applies all EF Core migrations (creates `MediCareDB`),
2. creates the three roles: Patient, Doctor, Admin,
3. adds 10 specializations and 3 branches **if those tables are empty** (`DataSeeder`), and
4. creates the first **Admin** account if you configured one (next section).

---

## 5. First Admin account

Add this to your own `MediCare.Web/appsettings.json` (never to a committed file), then run the app once:

```json
"SeedAdmin": {
  "Email": "admin@example.com",
  "Password": "choose-a-password1",
  "FullName": "Clinic Admin"
}
```

The password must follow the app's rule (at least 8 characters with a lowercase letter and a number).
The startup log shows `SeedAdmin: created admin account …`. Sign in at `/Account/Login` and you land on
**/AdminDashboard**. If the email already belongs to an account, it is left unchanged.

Specializations and branches can then be managed from **Admin → Specializations** and **Admin → Branches**.

**Try the doctor flow:** register at `/Account/RegisterDoctor` → approve the doctor in
**Admin → Doctors** → sign in as the doctor → set **Working hours**.

### Demo data (for presenting)

In Development, `appsettings.Development.json` has `"DemoData": { "Seed": true }`. On startup, **if the
database has no doctors yet**, the app adds demo data: 5 approved doctors with working hours (Sunday–Thursday),
1 doctor waiting for approval, 4 patients with allergies, appointments around today (pending, confirmed,
completed with a medical record and prescription `RX-1001`, cancelled) and a vacation for Dr. Laila Ragab.

On the live server (MonsterASP) the same demo data is turned on with `"DemoData": { "Seed": true }` in the
git-ignored `appsettings.Production.json`. It is added once, on the first start with an empty Doctors table.

All demo accounts use the password **`Demo12345`**:

| Role | Email |
|---|---|
| Doctor (cardiology, has requests and records) | `dr.sara.mansour@demo.medicare.local` |
| Doctor | `dr.karim.adel@demo.medicare.local`, `dr.laila.ragab@demo.medicare.local`, `dr.youssef.samir@demo.medicare.local`, `dr.nour.hassan@demo.medicare.local` |
| Doctor waiting for approval | `dr.tamer.hosny@demo.medicare.local` |
| Patient (appointments, record, prescription) | `mona.ibrahim@demo.medicare.local` |
| Patients | `ahmed.fathy@demo.medicare.local`, `hana.mostafa@demo.medicare.local`, `omar.tarek@demo.medicare.local` |

Admin comes from `SeedAdmin` above. To start over with fresh demo data, point the connection string at a new
database name (or drop the old one) and run again. Set `"Seed": false` to turn it off.

---

## 6. Tests

```powershell
dotnet test
```

The tests use EF Core InMemory, so they don't need SQL Server.

---

## 7. Database changes (migrations)

After changing an entity in `MediCare.Data`:

```powershell
dotnet ef migrations add <ShortName> --project MediCare.Data --startup-project MediCare.Web
dotnet ef database update --project MediCare.Data --startup-project MediCare.Web
```

Only one person should add a migration at a time, and pull `main` first. Two branches that both add
migrations will conflict in `ApplicationDbContextModelSnapshot.cs`.

---

## 8. Project conventions (short version)

* New page for a signed-in area → put the views in a folder with a `_ViewStart.cshtml` that uses
  `_DashboardLayout` and sets `ViewData["Sidebar"]`.
* Business rules go in a service in `MediCare.Services`, not in controllers.
* Doctor/admin controllers: `[Authorize(Roles = Roles.Doctor)]` (or `Admin`) and check the item
  belongs to the signed-in user before showing or changing it.
* CSS classes start with `mc-`; reuse `forms.css` for inputs and `dashboard.css` for cards and tables.
* Never commit `appsettings.json`, `MediCare.Web/Uploads/` or `MediCare.Web/wwwroot/uploads/`.

---

## 9. Troubleshooting

| Problem | Fix |
|---|---|
| `Cannot open database "MediCareDB"` / login failed | Check the connection string and that the SQL Server service is running. |
| Build error *file is being used by another process* | Stop the running app (Ctrl+C or stop it in Visual Studio), then build again. |
| `sqlcmd` error *QUOTED_IDENTIFIER* | Add the `-I` flag to the `sqlcmd` command. |
| Doctor registration says no specializations | The seeder only fills empty tables. Add one in **Admin → Specializations**. |
| Doctor can't sign in: *waiting for admin approval* | Approve them in **Admin → Doctors**. |
| Port 5016 already in use | Stop the other app, or run with `--urls http://localhost:5020`. |
| Calendar or charts don't appear | They load FullCalendar and Chart.js from jsDelivr, so you need internet access. |
| `SqlException` *Error Number:-1983577846* / *SQL Server process failed to start* | LocalDB didn't start. Run `sqllocaldb start MSSQLLocalDB`; if that fails, another `sqlservr.exe` for LocalDB is still running — stop it in Task Manager, then start again. |
| Demo data didn't appear | It is only added when the database has **no doctors**. Use a new database name in `appsettings.json`. |
