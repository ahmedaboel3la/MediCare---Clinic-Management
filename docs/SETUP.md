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

`MediCare.Web/appsettings.json` is **not** in Git (it can hold secrets). Create it from the example:

```powershell
Copy-Item MediCare.Web/appsettings.example.json MediCare.Web/appsettings.json
```

Then set `ConnectionStrings:DefaultConnection` for your SQL Server:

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
1. applies all EF Core migrations (creates `MediCareDB`), and
2. creates the three roles: Patient, Doctor, Admin.

---

## 5. First data (until the seed task T06 is merged)

Doctors can only register if at least one **specialization** and one **branch** exist, and there is no
Admin account yet. Run this once with `sqlcmd` (note the `-I` flag – it is required):

```powershell
sqlcmd -S ".\SQLEXPRESS" -E -C -I -d MediCareDB -Q "INSERT INTO Branches (Name, City, Address, Phone) VALUES (N'Downtown', N'Cairo', N'12 Tahrir St', N'0225550100'); INSERT INTO Specializations (Name, Description, IsActive) VALUES (N'Cardiology', N'Heart', 1), (N'Pediatrics', N'Children', 1), (N'Dermatology', N'Skin', 1);"
```

After that, admins can manage specializations from **Admin → Specializations**. Branches have no screen
yet, so add them with SQL.

**Create the first Admin:**
1. Register a normal account at `/Account/RegisterPatient` (use the email you want for the admin).
2. Run (replace the email):

```powershell
sqlcmd -S ".\SQLEXPRESS" -E -C -I -d MediCareDB -Q "DECLARE @u nvarchar(450) = (SELECT Id FROM AspNetUsers WHERE Email = 'admin@example.com'); DELETE FROM AspNetUserRoles WHERE UserId = @u; INSERT INTO AspNetUserRoles (UserId, RoleId) SELECT @u, Id FROM AspNetRoles WHERE Name = 'Admin'; DELETE FROM Patients WHERE UserId = @u;"
```

3. Sign out and sign in again. You land on **/AdminDashboard**.

**Try the doctor flow:** register at `/Account/RegisterDoctor` → approve the doctor in
**Admin → Doctors** → sign in as the doctor → set **Working hours**.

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
| `http://localhost:5016/` shows a 500 *AmbiguousMatchException* | Known issue: duplicate `HomeController` in `Controllers/Controllers`. Fixed on branch `omnia_mostafa`; until it's merged, open `/Account/Login` directly. |
| `Cannot open database "MediCareDB"` / login failed | Check the connection string and that the SQL Server service is running. |
| Build error *file is being used by another process* | Stop the running app (Ctrl+C or stop it in Visual Studio), then build again. |
| `sqlcmd` error *QUOTED_IDENTIFIER* | Add the `-I` flag to the `sqlcmd` command. |
| Doctor registration says no specializations | Run the seed script in section 5. |
| Doctor can't sign in: *waiting for admin approval* | Approve them in **Admin → Doctors**. |
| Port 5016 already in use | Stop the other app, or run with `--urls http://localhost:5020`. |
| Calendar or charts don't appear | They load FullCalendar and Chart.js from jsDelivr, so you need internet access. |
