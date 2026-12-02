
using MediCare.Data.DbContexts;
using MediCare.Data.Identity;
using MediCare.Data.Models;
using MediCare.Data.Repositories;
using MediCare.Data.Repositories.Interfaces;
using MediCare.Services.Identity;
using MediCare.Services.Implementations;
using MediCare.Services.Interfaces;
using MediCare.Services.Services;
using MediCare.Services.Factories;
using MediCare.Web.BackgroundJobs;
using MediCare.Web.Hubs;
using MediCare.Web.Infrastructure;
using MediCare.Web.Infrastructure.Localization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---------- Data ----------
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Repositories
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

builder.Services.AddScoped<IAppointmentFactory, AppointmentFactory>();
// T15 does the booking logic; T22 wraps it (Decorator) to send a notification after each change.
// Controllers ask for IAppointmentService and get the notifying version.
builder.Services.AddScoped<AppointmentService>();
builder.Services.AddScoped<IAppointmentService, NotifyingAppointmentService>();

// Who is signed in (used to tell who cancelled an appointment).
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpContextCurrentUser>();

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

        options.SignIn.RequireConfirmedAccount = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<LocalizedIdentityErrorDescriber>();   // Arabic / English sign-up errors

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
// Files (T24): Azure Blob Storage when configured (T29), otherwise the local disk.
var blobConnectionString = builder.Configuration["AzureStorage:ConnectionString"];
if (!string.IsNullOrWhiteSpace(blobConnectionString))
{
    var containerName = builder.Configuration["AzureStorage:ContainerName"] ?? "medical-documents";
    builder.Services.AddSingleton<IFileStorageService>(new AzureBlobFileStorageService(blobConnectionString, containerName));
}
else
{
    builder.Services.AddScoped<IFileStorageService, LocalFileStorageService>();
}
builder.Services.AddScoped<IMedicalDocumentService, MedicalDocumentService>();

builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<ISmsService, SmsService>();

// Report export (T32) – used by AdminController.Export.
builder.Services.AddScoped<IReportExportService, ReportExportService>();

// Doctor / admin pages (T21 / T25 / T31): read-only lookups for the signed-in doctor and admin tables.
builder.Services.AddScoped<MediCare.Web.Services.IPortalQueries, MediCare.Web.Services.PortalQueries>();

// ---------- Background Jobs ----------
builder.Services.AddHostedService<AppointmentReminderService>();

// ---------- Notifications + SignalR (T18) ----------
var signalR = builder.Services.AddSignalR();
// T29: on Azure, connections go through Azure SignalR Service (scales past one server).
// AddAzureSignalR() reads "Azure:SignalR:ConnectionString"; locally it's empty and SignalR runs in-process.
if (!string.IsNullOrWhiteSpace(builder.Configuration["Azure:SignalR:ConnectionString"]))
    signalR.AddAzureSignalR();
builder.Services.AddSingleton<INotificationFactory, NotificationFactory>();
builder.Services.AddScoped<INotificationPusher, SignalRNotificationPusher>();
builder.Services.AddScoped<INotificationService, NotificationService>();

// ---------- Arabic / English ----------
// One shared translation file (Resources/SharedResource.ar.resx, keys = English text); see AppCultures.
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
// Write Arabic as real characters in the HTML (not &#x…; entities): smaller pages, readable source.
builder.Services.Configure<Microsoft.Extensions.WebEncoders.WebEncoderOptions>(options =>
    options.TextEncoderSettings = new System.Text.Encodings.Web.TextEncoderSettings(System.Text.Unicode.UnicodeRanges.All));

builder.Services
    .AddControllersWithViews(options =>
    {
        options.ModelMetadataDetailsProviders.Add(new DefaultValidationMessagesProvider());
        options.ModelMetadataDetailsProviders.Add(new LocalizedDisplayNamesProvider());
    })
    .AddViewLocalization()
    .AddDataAnnotationsLocalization(options =>
        options.DataAnnotationLocalizerProvider = (_, factory) => factory.Create(typeof(MediCare.Web.SharedResource)));

var app = builder.Build();

// Labels without [Display] get their translation from the shared resource (see LocalizedDisplayNamesProvider).
LocalizedDisplayNamesProvider.Localizer = app.Services.GetRequiredService<Microsoft.Extensions.Localization.IStringLocalizer<MediCare.Web.SharedResource>>();

// ---------- Database + roles ----------
using (var scope = app.Services.CreateScope())
{
    // Development: keeps every teammate's local DB on the latest migration.
    // Azure (T29/T34): set the app setting Database__MigrateOnStartup = true to update Azure SQL on deploy.
    if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
    {
        await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync();
    }

    await IdentitySeeder.SeedRolesAsync(
        scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>());

    // Specializations + branches when the tables are empty, and the first Admin from config (SeedAdmin:*).
    await DataSeeder.SeedReferenceDataAsync(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    var adminSeed = await DataSeeder.SeedAdminAsync(
        scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
        builder.Configuration["SeedAdmin:Email"],
        builder.Configuration["SeedAdmin:Password"],
        builder.Configuration["SeedAdmin:FullName"]);
    if (adminSeed is not null)
        app.Logger.LogInformation("{Message}", adminSeed);

    // Demo doctors / patients / appointments for presenting: opt-in with DemoData:Seed (on in
    // appsettings.Development.json; on the server only if appsettings.Production.json turns it on),
    // and only into a database that has no doctors yet.
    if (app.Configuration.GetValue<bool>("DemoData:Seed"))
    {
        var demoSeed = await DemoDataSeeder.SeedAsync(
            scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(),
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
            MediCare.Web.Services.ClinicClock.Today);
        if (demoSeed is not null)
            app.Logger.LogInformation("{Message}", demoSeed);
    }
}

// Configure HTTP request pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// Language from the cookie set by /Language/Set (or ?culture=ar-EG); English when none.
// No Accept-Language: the site always opens in English until the user picks Arabic.
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(AppCultures.English),
    SupportedCultures = AppCultures.FormatCultures,
    SupportedUICultures = AppCultures.UiCultures,
    RequestCultureProviders =
    [
        new QueryStringRequestCultureProvider(),
        new CookieRequestCultureProvider()
    ]
});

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
