using MediCare.Data.DbContexts;
using MediCare.Data.Identity;
using MediCare.Data.Models;
using MediCare.Data.Repositories;
using MediCare.Data.Repositories.Interfaces;
using MediCare.Services.Identity;
using MediCare.Services.Implementations;
using MediCare.Services.Interfaces;
using MediCare.Services.Services;
using MediCare.Web.Hubs;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MediCare.Services.Factories;


var builder = WebApplication.CreateBuilder(args);

// ---------- Data ----------
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Repositories (T10): one UnitOfWork per request, sharing the request's DbContext.
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

builder.Services.AddScoped<IAppointmentFactory, AppointmentFactory>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();

builder.Services.AddScoped<IAdminService, AdminService>();

// ---------- Identity ----------
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;

        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;

        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);

        // Sign-in asks IUserConfirmation whether the account may log in
        // (inactive users and unapproved doctors may not).
        options.SignIn.RequireConfirmedAccount = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.AddScoped<IUserConfirmation<ApplicationUser>, ApprovedUserConfirmation>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.SlidingExpiration = true;
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
});

// ---------- Services ----------
builder.Services.AddScoped<IAccountService, AccountService>();

builder.Services.AddScoped<IDoctorService, DoctorService>();
builder.Services.AddScoped<IPatientService, PatientService>();
builder.Services.AddScoped<ISpecializationService, SpecializationService>();
builder.Services.AddScoped<IPrescriptionService, PrescriptionService>();
builder.Services.AddScoped<IMedicalRecordService, MedicalRecordService>();
builder.Services.AddScoped<IFileStorageService, LocalFileStorageService>();
builder.Services.AddScoped<IMedicalDocumentService, MedicalDocumentService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<ISmsService, SmsService>();

// Report export (T32) – used by AdminController.Export (was not registered yet).
builder.Services.AddScoped<IReportExportService, ReportExportService>();

// Doctor / admin pages (T21 / T25 / T31): read-only lookups for the signed-in doctor and admin tables.
builder.Services.AddScoped<MediCare.Web.Services.IPortalQueries, MediCare.Web.Services.PortalQueries>();

// ---------- Notifications + SignalR (T18) ----------
builder.Services.AddSignalR();   // T29 adds .AddAzureSignalR() for Azure SignalR Service
builder.Services.AddSingleton<INotificationFactory, NotificationFactory>();
builder.Services.AddScoped<INotificationPusher, SignalRNotificationPusher>();
builder.Services.AddScoped<INotificationService, NotificationService>();

builder.Services.AddControllersWithViews();

var app = builder.Build();

// ---------- Database + roles ----------
using (var scope = app.Services.CreateScope())
{
    if (app.Environment.IsDevelopment())
    {
        // Keeps every teammate's local DB on the latest migration.
        await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync();
    }

    await IdentitySeeder.SeedRolesAsync(scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>());
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapHub<NotificationHub>(NotificationHub.Path);


app.Run();
