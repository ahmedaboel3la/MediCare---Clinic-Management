# MediCare---Clinic-Management-
A comprehensive Clinic Management System built with ASP.NET Core MVC &amp; N-Tier Architecture. Features appointment booking, patient medical records, doctor schedule management, and electronic prescriptions.

## Documentation

- [Setup guide](docs/SETUP.md) – install, configure the database, first admin account, run and test.
- [Architecture](docs/ARCHITECTURE.md) – projects and layers, request flow, roles and pages, data model, conventions, security.
- [User manual](docs/user-manual/USER_MANUAL.md) – how patients, doctors and the admin use the app, with screenshots.
- [Project infographic](docs/infographic/MediCare-Infographic.png) – the whole project on one slide ([PDF](docs/infographic/MediCare-Infographic.pdf)).

## Run it (local)

1. `git pull` — `MediCare.Web/appsettings.json` is already set up for LocalDB with a development admin
   account (`SeedAdmin` in that file).
2. Open `MediCare.sln` in Visual Studio, set **MediCare.Web** as the startup project, press **F5**.
3. In Development the database is created automatically and filled with demo data (doctors, patients,
   appointments) — demo accounts are listed in the [setup guide](docs/SETUP.md#demo-data-for-presenting).
