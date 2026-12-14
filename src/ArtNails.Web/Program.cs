using System.Globalization;
using ArtNails.Web.Components;
using ArtNails.Web.Components.Account;
using ArtNails.Web.Data;
using ArtNails.Web.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

// Idioma y formato de fechas/números (configurable por cada salón).
var cultura = new CultureInfo(builder.Configuration["Cultura"] ?? "es-ES");
CultureInfo.DefaultThreadCurrentCulture = cultura;
CultureInfo.DefaultThreadCurrentUICulture = cultura;

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddIdentityCookies();

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Personal", p => p.RequireRole(Roles.Admin, Roles.Empleada))
    .AddPolicy("Admin", p => p.RequireRole(Roles.Admin));

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Falta la cadena de conexión 'DefaultConnection'.");

// La fábrica es la forma recomendada en Blazor Server; también registra ApplicationDbContext (scoped) para Identity.
builder.Services.AddDbContextFactory<ApplicationDbContext>(options => options.UseSqlServer(connectionString, sql => sql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();
builder.Services.AddQuickGridEntityFrameworkAdapter();

builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireNonAlphanumeric = false;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Stores.SchemaVersion = IdentitySchemaVersions.Version3;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddClaimsPrincipalFactory<ClaimsFactory>()
    .AddDefaultTokenProviders();

builder.Services.Configure<OpcionesCorreo>(builder.Configuration.GetSection("Correo"));
builder.Services.AddSingleton<IEmailSender<ApplicationUser>, CorreoService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ArchivosService>();
builder.Services.AddScoped<ReservasService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

// Imágenes subidas por el salón (fuera de wwwroot para no perderlas al actualizar la app).
var archivos = app.Services.GetRequiredService<ArchivosService>();
Directory.CreateDirectory(archivos.RaizFisica);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(archivos.RaizFisica),
    RequestPath = "/uploads",
});

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapAdditionalIdentityEndpoints();

await DbSeeder.InicializarAsync(app.Services);

app.Run();

public partial class Program;
