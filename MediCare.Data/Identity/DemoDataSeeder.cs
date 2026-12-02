using MediCare.Data.DbContexts;
using MediCare.Data.Models;
using MediCare.Data.Models.Entities;
using MediCare.Data.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Identity;

/// <summary>
/// Demo data for presenting the project locally: approved doctors with working hours, one doctor
/// waiting for approval, patients with allergies, and appointments around "today" (pending, confirmed,
/// completed with a medical record + prescription, cancelled).
///
/// Runs only when DemoData:Seed = true (on in appsettings.Development.json; on a server only if its settings turn it on) AND the database has no doctors yet,
/// so it never touches a database that already has real data. All demo accounts use the password in
/// <see cref="Password"/> (demo accounts only; documented in docs/SETUP.md).
/// </summary>
public static class DemoDataSeeder
{
    public const string Password = "Demo12345";
    private const string Domain = "demo.medicare.local";

    private record DemoDoctor(string Name, string Specialization, string Branch, decimal Fee, int Years, string License, string Bio,
        int StartHour, int EndHour);

    private static readonly DemoDoctor[] Doctors =
    [
        new("Sara Mansour", "Cardiology", "Downtown", 450, 14, "EMS-10021", "Consultant cardiologist focused on hypertension and preventive heart care.", 9, 17),
        new("Karim Adel", "Dermatology", "Maadi", 350, 9, "EMS-10022", "Skin allergies, acne and eczema for adults and teenagers.", 10, 18),
        new("Laila Ragab", "Neurology", "Nasr City", 500, 17, "EMS-10023", "Headaches, migraines and nerve conditions.", 9, 15),
        new("Youssef Samir", "Pediatrics", "Downtown", 300, 7, "EMS-10024", "Child health from newborns to teenagers, vaccinations and growth checks.", 12, 20),
        new("Nour Hassan", "Ophthalmology", "Maadi", 400, 11, "EMS-10025", "Eye exams, vision correction and dry-eye treatment.", 9, 17)
    ];

    private static readonly (string Name, Gender Gender, int Age, string Blood, string[] Allergies, string[] Conditions)[] Patients =
    [
        ("Mona Ibrahim", Gender.Female, 34, "O+", ["Penicillin"], ["Mild asthma"]),
        ("Ahmed Fathy", Gender.Male, 52, "A+", [], ["Type 2 diabetes"]),
        ("Hana Mostafa", Gender.Female, 27, "B-", ["Peanuts"], []),
        ("Omar Tarek", Gender.Male, 9, "AB+", [], [])
    ];

    public static async Task<string?> SeedAsync(ApplicationDbContext db, UserManager<ApplicationUser> users, DateTime today)
    {
        if (await db.Doctors.AnyAsync())
            return null;   // real or earlier demo data already there

        var specializations = await db.Specializations.ToDictionaryAsync(s => s.Name);
        var branches = await db.Branches.ToDictionaryAsync(b => b.Name);
        if (specializations.Count == 0 || branches.Count == 0)
            return "DemoData: skipped (no specializations / branches yet).";

        // ---------- Doctors ----------
        var doctors = new List<Doctor>();
        foreach (var d in Doctors)
        {
            var user = await CreateUserAsync(users, d.Name, "dr." + Slug(d.Name), Roles.Doctor);
            var doctor = new Doctor
            {
                UserId = user.Id,
                SpecializationId = specializations.GetValueOrDefault(d.Specialization)?.Id ?? specializations.Values.First().Id,
                BranchId = branches.GetValueOrDefault(d.Branch)?.Id ?? branches.Values.First().Id,
                LicenseNumber = d.License,
                ConsultationFee = d.Fee,
                YearsOfExperience = d.Years,
                Bio = d.Bio,
                ApprovalStatus = ApprovalStatus.Approved,
                SubmittedAt = DateTime.UtcNow.AddDays(-30),
                ApprovedAt = DateTime.UtcNow.AddDays(-29),
                // Sunday–Thursday (Egypt working week), 30-minute slots
                Schedules = Enumerable.Range(0, 5).Select(day => new DoctorSchedule
                {
                    DayOfWeek = (DayOfWeek)day,
                    StartTime = TimeSpan.FromHours(d.StartHour),
                    EndTime = TimeSpan.FromHours(d.EndHour),
                    SlotDurationMinutes = 30
                }).ToList()
            };
            db.Doctors.Add(doctor);
            doctors.Add(doctor);
        }

        // One doctor waiting for the admin, to demo the approval screen.
        var pendingUser = await CreateUserAsync(users, "Tamer Hosny", "dr.tamer.hosny", Roles.Doctor);
        db.Doctors.Add(new Doctor
        {
            UserId = pendingUser.Id,
            SpecializationId = specializations.GetValueOrDefault("Orthopedics")?.Id ?? specializations.Values.First().Id,
            BranchId = branches.Values.First().Id,
            LicenseNumber = "EMS-10026",
            ConsultationFee = 380,
            YearsOfExperience = 6,
            Bio = "Sports injuries and joint pain.",
            ApprovalStatus = ApprovalStatus.Pending,
            SubmittedAt = DateTime.UtcNow.AddHours(-5)
        });

        // Vacation for the neurologist next week (shows "Full / off" days in booking).
        doctors[2].Vacations.Add(new DoctorVacation
        {
            StartDate = today.AddDays(7), EndDate = today.AddDays(9), Reason = "Medical conference"
        });

        // ---------- Patients ----------
        var patients = new List<Patient>();
        foreach (var p in Patients)
        {
            var user = await CreateUserAsync(users, p.Name, Slug(p.Name), Roles.Patient);
            var patient = new Patient
            {
                UserId = user.Id,
                DateOfBirth = today.AddYears(-p.Age).AddDays(-40),
                Gender = p.Gender,
                BloodType = p.Blood,
                Address = "Cairo",
                Allergies = p.Allergies.Select(a => new PatientAllergy { Name = a, Kind = AllergyKind.Allergy })
                    .Concat(p.Conditions.Select(c => new PatientAllergy { Name = c, Kind = AllergyKind.ChronicCondition }))
                    .ToList()
            };
            db.Patients.Add(patient);
            patients.Add(patient);
        }

        await db.SaveChangesAsync();   // ids for the appointments below

        // ---------- Appointments around today ----------
        var mona = patients[0];
        var sara = doctors[0];

        // Past visit with Dr. Sara → medical record + prescription (shows in Mona's profile and Sara's records).
        var past = Appointment(mona, sara, WorkDay(today, -14), 10, AppointmentStatus.Completed, "Headaches and fatigue");
        db.Appointments.Add(past);
        var record = new MedicalRecord
        {
            Patient = mona, Doctor = sara, Appointment = past, VisitDate = past.AppointmentDate,
            Symptoms = "Headaches, fatigue. BP 142/91",
            Diagnosis = "Stage 1 hypertension",
            TreatmentNotes = "Started medication and a low-salt diet; re-check in 4 weeks."
        };
        db.MedicalRecords.Add(record);
        db.Prescriptions.Add(new Prescription
        {
            PrescriptionNumber = "RX-1001", MedicalRecord = record, Patient = mona, Doctor = sara,
            IssuedDate = past.AppointmentDate, Diagnosis = "Stage 1 hypertension",
            Notes = "Reduce salt, walk 30 minutes daily.",
            Items =
            [
                new PrescriptionItem { MedicationName = "Amlodipine", Dosage = "5 mg", Frequency = "Once daily, morning", Duration = "30 days" },
                new PrescriptionItem { MedicationName = "Aspirin", Dosage = "75 mg", Frequency = "Once daily, after food", Duration = "30 days" }
            ]
        });

        // Upcoming for Mona: one confirmed follow-up, one pending.
        db.Appointments.Add(Appointment(mona, sara, WorkDay(today, 3), 11, AppointmentStatus.Confirmed, "Blood pressure follow-up", AppointmentType.FollowUp));
        db.Appointments.Add(Appointment(mona, doctors[1], WorkDay(today, 5), 13, AppointmentStatus.Pending, "Skin rash on forearms"));

        // Dr. Sara's week: requests waiting for her, a confirmed one, a cancelled one.
        db.Appointments.Add(Appointment(patients[1], sara, WorkDay(today, 1), 9, AppointmentStatus.Pending, "Chest tightness when climbing stairs"));
        db.Appointments.Add(Appointment(patients[2], sara, WorkDay(today, 2), 14, AppointmentStatus.Pending, "Routine check-up", AppointmentType.Video));
        db.Appointments.Add(Appointment(patients[1], sara, WorkDay(today, 4), 15, AppointmentStatus.Confirmed, "Review of ECG results"));
        db.Appointments.Add(Appointment(patients[2], sara, WorkDay(today, -3), 12, AppointmentStatus.Cancelled, "Palpitations"));

        // Other doctors, so admin charts have something to show.
        db.Appointments.Add(Appointment(patients[3], doctors[3], WorkDay(today, 2), 16, AppointmentStatus.Confirmed, "Vaccination"));
        db.Appointments.Add(Appointment(patients[0], doctors[4], WorkDay(today, -30), 10, AppointmentStatus.Completed, "Blurred vision"));
        db.Appointments.Add(Appointment(patients[1], doctors[2], WorkDay(today, -45), 11, AppointmentStatus.Completed, "Migraine"));

        await db.SaveChangesAsync();
        return $"DemoData: created {Doctors.Length + 1} doctors, {Patients.Length} patients and sample appointments (password {Password}).";
    }

    private static Appointment Appointment(Patient patient, Doctor doctor, DateTime date, int hour,
        AppointmentStatus status, string reason, AppointmentType type = AppointmentType.Clinic) => new()
    {
        PatientId = patient.Id,
        DoctorId = doctor.Id,
        AppointmentDate = date,
        StartTime = TimeSpan.FromHours(hour),
        EndTime = TimeSpan.FromHours(hour).Add(TimeSpan.FromMinutes(30)),
        Type = type,
        Status = status,
        ReasonForVisit = reason,
        Fee = doctor.ConsultationFee,
        RemindByEmail = true,
        CreatedAt = DateTime.UtcNow.AddDays(-2)
    };

    /// <summary>today + offset days, moved forward/back to the nearest Sunday–Thursday.</summary>
    private static DateTime WorkDay(DateTime today, int offsetDays)
    {
        var day = today.Date.AddDays(offsetDays);
        var step = offsetDays < 0 ? -1 : 1;
        while (day.DayOfWeek is DayOfWeek.Friday or DayOfWeek.Saturday)
            day = day.AddDays(step);
        return day;
    }

    private static async Task<ApplicationUser> CreateUserAsync(UserManager<ApplicationUser> users, string name, string localPart, string role)
    {
        var email = $"{localPart}@{Domain}";
        var user = new ApplicationUser
        {
            UserName = email, Email = email, EmailConfirmed = true, FullName = name, IsActive = true,
            PhoneNumber = "0100" + Math.Abs(email.GetHashCode() % 10_000_000).ToString("D7")
        };

        var result = await users.CreateAsync(user, Password);
        if (!result.Succeeded)
            throw new InvalidOperationException($"DemoData: could not create {email}: " +
                string.Join(" ", result.Errors.Select(e => e.Description)));

        await users.AddToRoleAsync(user, role);
        return user;
    }

    private static string Slug(string name) => name.ToLowerInvariant().Replace(' ', '.');
}
