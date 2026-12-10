using System.Globalization;
using Estoka.Application;
using Estoka.Infrastructure;
using Estoka.Infrastructure.Identity;
using Estoka.Infrastructure.Persistence;
using Estoka.Infrastructure.Seed;
using Estoka.Web.Api;
using Estoka.Web.Components;
using Estoka.Web.Endpoints;
using HealthResponseWriter = Estoka.Web.Endpoints.HealthResponseWriter;
using Estoka.Web.Infrastructure;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using MudBlazor;
using MudBlazor.Services;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// * Render (and other PaaS) provide the port in the PORT variable; locally we use 8080 in the container.
if (Environment.GetEnvironmentVariable("PORT") is { Length: > 0 } port)
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

var ptBr = new CultureInfo("pt-BR");
CultureInfo.DefaultThreadCurrentCulture = ptBr;
CultureInfo.DefaultThreadCurrentUICulture = ptBr;

builder.AddEstokaTelemetry();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration, builder.Environment);
builder.Services.Configure<BrandingOptions>(builder.Configuration.GetSection(BrandingOptions.Section));

// * Cookie authentication (ASP.NET Core Identity) — no public sign-up.
builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddIdentityCookies();
// * REST API: key authentication in the X-Api-Key header (a scheme separate from the cookie).
builder.Services.AddAuthentication()
    .AddScheme<ApiKeyAuthOptions, ApiKeyAuthenticationHandler>(ApiKeyAuthOptions.Scheme, o => o.Key = builder.Configuration["Api:Key"]);
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "estoka.auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.LoginPath = "/login";
    options.LogoutPath = "/conta/sair";
    options.AccessDeniedPath = "/acesso-negado";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(1));
builder.Services.AddPermissionPolicies();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<AuthenticationStateProvider, RevalidatingAuthStateProvider>();
builder.Services.AddScoped<CircuitHandler, CurrentUserCircuitHandler>();
builder.Services.AddHttpContextAccessor();

// ? Data Protection keys in the database: the login cookie stays valid after the container restarts.
builder.Services.AddDataProtection()
    .SetApplicationName("Estoka")
    .PersistKeysToDbContext<AppDbContext>();

builder.Services.AddEstokaRateLimiting(builder.Configuration);
builder.Services.AddHsts(o => o.MaxAge = TimeSpan.FromDays(180));
builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ProblemDetailsExceptionHandler>();
// * HTML with accents in UTF-8 (no &#xE1;): smaller, more readable pages.
builder.Services.Configure<Microsoft.Extensions.WebEncoders.WebEncoderOptions>(o =>
    o.TextEncoderSettings = new System.Text.Encodings.Web.TextEncoderSettings(System.Text.Unicode.UnicodeRanges.All));

builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));
builder.Services.AddEstokaOpenApi();

builder.Services.AddMudServices(config =>
{
    config.SnackbarConfiguration.PositionClass = Defaults.Classes.Position.BottomRight;
    config.SnackbarConfiguration.PreventDuplicates = true;
    config.SnackbarConfiguration.ShowCloseIcon = true;
    config.SnackbarConfiguration.VisibleStateDuration = 4000;
    config.SnackbarConfiguration.SnackbarVariant = Variant.Filled;
});

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// ! Behind Render's proxy (TLS ends at the proxy): we trust the X-Forwarded-* headers.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

await DatabaseInitializer.InitializeAsync(app.Services);

app.UseForwardedHeaders();
app.UseEstokaSecurityHeaders();
if (!app.Environment.IsDevelopment())
    app.UseHsts(); // * only sends the header over HTTPS (Render's proxy reports it via X-Forwarded-Proto)
// * The API and downloads answer with ProblemDetails (IExceptionHandler); pages go to /erro.
// ? No UseHttpsRedirection/HSTS: HTTPS ends at the proxy (Render).
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    ExceptionHandlingPath = "/erro",
    CreateScopeForErrors = true,
    AllowStatusCode404Response = true,
});

app.UseRequestLocalization("pt-BR");
app.UseStatusCodePagesWithReExecute("/nao-encontrado", createScopeForStatusCodePages: true);
app.UseWebSockets();
app.UseRateLimiter();
// ? Liveness without touching the database: used by Render's health check and by the ping that keeps the demo awake,
// ? so the serverless Postgres (Neon) can suspend when nobody is using it. It sits before authentication
// ? so a login cookie does not trigger the security stamp validation (which queries the database).
app.UseHealthChecks("/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = _ => false,
});
app.UseAuthentication();
app.UseAuthorization();

// * Sets the current user of the request scope (HTTP endpoints and initial render).
app.Use((context, next) =>
{
    context.RequestServices.GetRequiredService<CurrentUser>().SetPrincipal(context.User);
    return next(context);
});
app.UseAntiforgery();

app.MapStaticAssets();
app.MapHealthChecks("/health", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    ResponseWriter = (context, report) => HealthResponseWriter.WriteAsync(context, report, includeErrors: app.Environment.IsDevelopment()),
}).AllowAnonymous();
app.MapAccountEndpoints();
app.MapDocumentEndpoints();
app.MapApiV1();
app.MapOpenApi().AllowAnonymous();
app.MapScalarApiReference("/scalar", o => o
        .WithTitle("Estoka API")
        .AddPreferredSecuritySchemes(ApiKeyAuthOptions.Scheme)
        // ! Only pre-fills the key when it is public on purpose (demo); in a real production setup, Api:ShowKeyInDocs=false.
        .AddApiKeyAuthentication(ApiKeyAuthOptions.Scheme, scheme => scheme.Value = app.Configuration.GetValue("Api:ShowKeyInDocs", false)
            ? app.Configuration["Api:Key"] ?? string.Empty
            : string.Empty))
    .AllowAnonymous();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

public partial class Program;
