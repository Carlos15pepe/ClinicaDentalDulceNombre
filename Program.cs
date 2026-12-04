using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Models;
using ClinicaDentalDulceNombre.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);

//  AGREGAR DIAGNÓSTICO INICIAL
Console.WriteLine("=== INICIANDO CONFIGURACIÓN ===");
Console.WriteLine($"Environment: {builder.Environment.EnvironmentName}");

// Configurar logging detallado
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();
builder.Logging.SetMinimumLevel(LogLevel.Debug);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Configurar conexión a base de datos
builder.Services.AddScoped<RolADORepository>();
builder.Services.AddScoped<TratamientoADORepository>();
builder.Services.AddScoped<PacienteADORepository>();
builder.Services.AddScoped<DoctorADORepository>();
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
Console.WriteLine("✅ Servicio de email de DESARROLLO registrado");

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

// Configurar URLs
builder.WebHost.UseUrls("http://localhost:5237", "https://localhost:7237");

var app = builder.Build();

// ✅ AGREGAR MÁS DIAGNÓSTICO
Console.WriteLine("=== CONFIGURACIÓN COMPLETADA ===");
Console.WriteLine($"ContentRoot: {app.Environment.ContentRootPath}");
Console.WriteLine($"WebRoot: {app.Environment.WebRootPath}");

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

Console.WriteLine("=== APLICACIÓN INICIADA ===");
app.Run();