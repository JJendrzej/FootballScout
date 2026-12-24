using System.Text;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using ScoutApp.Api.Auth;
using ScoutApp.Api.Domain.Entities;
using ScoutApp.Api.Data;
using ScoutApp.Api.Services;
using ScoutApp.Api.Errors;
using ScoutApp.Api.Options;
using System.Security.Cryptography;

var builder = WebApplication.CreateBuilder(args);
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

builder.Services.Configure<ScoutingOptions>(builder.Configuration.GetSection("Scouting"));
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.Configure<AdminOptions>(builder.Configuration.GetSection(AdminOptions.SectionName));

builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

//konta użytkowników (ASP.NET Core Identity): tylko UserManager/RoleManager, bez ciasteczek
builder.Services.AddIdentityCore<AppUser>(o =>
{
    o.User.AllowedUserNameCharacters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789._-";
    o.User.RequireUniqueEmail = false;
    o.Password.RequiredLength = 8;
    o.Password.RequireDigit = true;
    o.Password.RequireNonAlphanumeric = true;
    o.Password.RequireLowercase = false;
    o.Password.RequireUppercase = true;
    o.Lockout.MaxFailedAccessAttempts = 5;
    o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
})
    .AddRoles<IdentityRole<int>>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddErrorDescriber<PlIdentityErrorDescriber>();

//hasła hashowane Argon2id zamiast PBKDF2
builder.Services.AddScoped<IPasswordHasher<AppUser>, Argon2PasswordHasher>();

var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
//bez klucza w konfiguracji losowany klucz tymczasowy
var temporaryJwtKey = string.IsNullOrWhiteSpace(jwt.Key);
if (temporaryJwtKey)
{
    jwt.Key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
    builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["Jwt:Key"] = jwt.Key });
}
else if (Encoding.UTF8.GetByteCount(jwt.Key) < 32)
    throw new InvalidOperationException("Klucz JWT (Jwt:Key) jest za krótki – potrzeba co najmniej 32 znaków.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false; //claimy zostają pod nazwami z tokenu: sub, unique_name, name, role
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            NameClaimType = "name",
            RoleClaimType = "role",
            ClockSkew = TimeSpan.FromMinutes(1),
        };
        //konto zablokowane przez admina -> 401 od razu, a nie dopiero po wygaśnięciu
        o.Events = new JwtBearerEvents
        {
            OnTokenValidated = async ctx =>
            {
                var users = ctx.HttpContext.RequestServices.GetRequiredService<UserManager<AppUser>>();
                var id = ctx.Principal?.FindFirst("sub")?.Value;
                var user = id is null ? null : await users.FindByIdAsync(id);
                if (user is null || user.IsBlocked) ctx.Fail("Konto nie istnieje lub zostało zablokowane.");
            },
        };
    });

//domyślna polityka, każdy endpoint bez AllowAnonymous wymaga zalogowania
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<JwtTokenService>();

// Warstwa serwisów: jedna instancja na żądanie HTTP (tak jak AppDbContext, z którego korzystają)
builder.Services.AddScoped<IPlayerService, PlayerService>();
builder.Services.AddScoped<INoteService, NoteService>();
builder.Services.AddScoped<IWatchlistService, WatchlistService>();
builder.Services.AddScoped<ITeamService, TeamService>();
builder.Services.AddScoped<IMetaService, MetaService>();
builder.Services.AddScoped<IScoutReportService, ScoutReportService>();
builder.Services.AddScoped<IMatchHistoryService, MatchHistoryService>();
builder.Services.AddScoped<IPlayerReportService, PlayerReportService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

//błędy jako ProblemDetails; wyjątki serwisów zamienia na kody HTTP ServiceExceptionHandler
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ServiceExceptionHandler>();


//swagger z przyciskiem Authorize
builder.Services.AddSwaggerGen(o =>
{
    o.AddSecurityDefinition("bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Token z POST /api/auth/login (pole token).",
    });
    o.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("bearer", document)] = [],
    });
});

var corsOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? ["http://localhost:5173"];
builder.Services.AddCors(o => o.AddPolicy("frontend", p =>
    p.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

if (temporaryJwtKey)
    app.Logger.LogWarning("Brak klucza Jwt, użyto losowego klucza tymczasowego. " +
        "Po restarcie aplikacji trzeba zalogować się ponownie.");

await DatabaseInitializer.InitializeAsync(app.Services, app.Logger);

app.UseExceptionHandler();
app.UseStatusCodePages();

app.UseSwagger();
app.UseSwaggerUI();

app.UseCors("frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/api/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();

app.Run();
