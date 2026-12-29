using System.Threading.RateLimiting;
using AEI.Application.Identity;
using AEI.Api.Services;
using AEI.BuildingBlocks.Application;
using AEI.Infrastructure.Auth;
using AEI.Infrastructure.Persistence;
using AEI.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddHttpClient(); // IHttpClientFactory — AiGateway, web search, coletores
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// CORS para o frontend dev (Vite :5173). Produção configura
// Cors:AllowedOrigins — credenciais porque a auth é por cookie.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:5173"];
builder.Services.AddCors(options =>
{
    options.AddPolicy("aei-frontend", policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials());
});

// Cookie auth — mesmo padrão do InfraControl: scheme
// IdentityConstants.ApplicationScheme, HttpOnly, sliding expiration.
builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = IdentityConstants.ApplicationScheme;
        options.DefaultChallengeScheme = IdentityConstants.ApplicationScheme;
    })
    .AddCookie(IdentityConstants.ApplicationScheme, options =>
    {
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization();

// Rate limiting (SECURITY_ARCHITECTURE §4): "auth" estrito contra força
// bruta em login/registo; "public" nas APIs de leitura e Research Desk.
// Partição por IP; limites configuráveis em RateLimiting:*. Writes admin
// autenticados não têm política própria — o pipeline CQRS já autoriza.
var rateLimits = builder.Configuration.GetSection("RateLimiting");
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = rateLimits.GetValue("AuthPermitsPerMinute", 20),
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
    options.AddPolicy("public", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = rateLimits.GetValue("PublicPermitsPerMinute", 300),
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserContext, HttpCurrentUserContext>();
builder.Services.AddTransient<AEI.Api.Middleware.GlobalExceptionHandler>();

var app = builder.Build();

// Schema Identity: EnsureCreated até ao primeiro bounded context trazer
// as migrations formais (Electoral/Research/Signals).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
    await db.Database.EnsureCreatedAsync();

    var bootstrapper = scope.ServiceProvider.GetRequiredService<IAdminBootstrapper>();
    await bootstrapper.EnsureAdminAsync();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<AEI.Api.Middleware.GlobalExceptionHandler>();
app.UseCors("aei-frontend");
app.UseAuthentication();
// ADR-020 (port InfraControl): cookie autenticado só vale enquanto a
// UserSession estiver activa — revogação/expiração derrubam-na na hora.
app.UseMiddleware<AEI.Api.Middleware.ActiveSessionMiddleware>();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();

app.Run();

public partial class Program;
