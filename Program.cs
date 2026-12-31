using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Models;
using ClinicaDentalDulceNombre.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);

// Logging: consola y depuración. El nivel sale de la sección "Logging" de appsettings:
// Warning en appsettings.json (producción) e Information en appsettings.Development.json.
// Nunca registrar emails, nombres, tokens ni enlaces de recuperación.
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

// Add services to the container.
builder.Services.AddControllersWithViews();

// Configurar conexión a base de datos
builder.Services.AddScoped<RolADORepository>();
builder.Services.AddScoped<TratamientoADORepository>();
builder.Services.AddScoped<PacienteADORepository>();
builder.Services.AddScoped<DoctorADORepository>();
builder.Services.AddScoped<HorarioDoctorADORepository>();
builder.Services.AddScoped<BloqueoDoctorADORepository>();
builder.Services.AddScoped<CitaADORepository>();
builder.Services.AddScoped<DiagnosticoADORepository>();
builder.Services.AddScoped<OdontogramaADORepository>();
builder.Services.AddScoped<PdfGeneratorService>();
builder.Services.AddScoped<BitacoraADORepository>();
builder.Services.AddScoped<AyudaADORepository>();
builder.Services.AddScoped<VersionADORepository>();

// ✅ CONFIGURACIÓN DE EMAIL AGREGADA
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));

// ✅ REGISTRAR SERVICIO DE EMAIL - SOLO UNA VEZ
builder.Services.AddScoped<IEmailService, DevelopmentEmailService>();

// Agregar servicio para manejo de archivos
builder.Services.AddHttpContextAccessor();

// Configurar autenticación
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Auth/Login";
        options.LogoutPath = "/Auth/Logout";
        options.AccessDeniedPath = "/Home/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

// Política global: toda acción requiere sesión iniciada salvo las marcadas con [AllowAnonymous].
// Así un controlador nuevo queda protegido aunque se olvide el atributo [Authorize].
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

// Configurar sesión
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
});

// URLs: no se fijan aquí. En desarrollo salen de "Kestrel:Endpoints" en appsettings.Development.json
// (http://localhost:5237 y https://localhost:7237); en producción, del hosting (ASPNETCORE_URLS, IIS, Azure).
var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseSession();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();