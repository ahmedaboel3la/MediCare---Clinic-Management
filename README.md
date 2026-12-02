# MediCare---Clinic-Management-
A comprehensive Clinic Management System built with ASP.NET Core MVC &amp; N-Tier Architecture. Features appointment booking, patient medical records, doctor schedule management, and electronic prescriptions.

## Documentation

- [Setup guide](docs/SETUP.md) – install, configure the database, first admin account, run and test.
- [Architecture](docs/ARCHITECTURE.md) – projects and layers, request flow, roles and pages, data model, conventions, security.
- [User manual](docs/user-manual/USER_MANUAL.md) – how patients, doctors and the admin use the app, with screenshots.

## Run it (local)

1. Copy `MediCare.Web/appsettings.example.json` to `MediCare.Web/appsettings.json`, set the connection string
   (e.g. `Server=(localdb)\\mssqllocaldb;Database=MediCareDB;...`) and a `SeedAdmin` e-mail / password.
2. Open `MediCare.sln` in Visual Studio, set **MediCare.Web** as the startup project, press **F5**.
3. In Development the database is created automatically and filled with demo data (doctors, patients,
   appointments) — demo accounts are listed in the [setup guide](docs/SETUP.md#demo-data-for-presenting).
