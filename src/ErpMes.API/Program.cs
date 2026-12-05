using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ErpMes.API.Authorization;
using ErpMes.API.Common;
using ErpMes.API.Common.ExceptionHandling;
using ErpMes.API.Configuration;
using ErpMes.Application;
using ErpMes.Application.Auth;
using ErpMes.Application.Auth.Options;
using ErpMes.Application.Common.Interfaces;
using ErpMes.Infrastructure;
using ErpMes.Infrastructure.Persistence;
using ErpMes.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.Annotations;

var builder = WebApplication.CreateBuilder(args);

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' is not configured."
    );

// Fail fast on missing registrations and captive dependencies during development.
if (builder.Environment.IsDevelopment())
{
    builder.Host.UseDefaultServiceProvider(options =>
    {
        options.ValidateScopes = true;
        options.ValidateOnBuild = true;
    });
}

builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString);
builder.Services.AddAuthInfrastructure();

builder.Services.AddAuthOptions(builder.Configuration);

var jwtOptions =
    builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
    ?? new JwtOptions();

if (string.IsNullOrWhiteSpace(jwtOptions.SigningKey))
{
    throw new InvalidOperationException(
        "Jwt:SigningKey is not configured. Set it with 'dotnet user-secrets set \"Jwt:SigningKey\" \"<key>\"'."
    );
}

if (Encoding.UTF8.GetByteCount(jwtOptions.SigningKey) < 32)
{
    throw new InvalidOperationException("Jwt:SigningKey must be at least 32 bytes long.");
}

var configuredAuthOptions =
    builder.Configuration.GetSection(AuthOptions.SectionName).Get<AuthOptions>()
    ?? new AuthOptions();

// The refresh cookie must never travel in clear text outside Development and Testing.
if (
    !builder.Environment.IsDevelopment()
    && !builder.Environment.IsEnvironment("Testing")
    && !configuredAuthOptions.RefreshCookieSecure
)
{
    throw new InvalidOperationException(
        "Auth:RefreshCookieSecure must be true outside Development and Testing."
    );
}

builder
    .Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Keep the short JWT claim names (sub, role, entitlement) instead of mapping
        // them to long .NET claim URIs.
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtOptions.SigningKey)
            ),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(jwtOptions.ClockSkewSeconds),
            NameClaimType = "name",
            RoleClaimType = "role",
        };

        // A session can be revoked (logout, logout-all, role or entitlement changes) before
        // the access token expires, so confirm the session is still active on every request.
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var sessionClaim = context.Principal?.FindFirst("sid")?.Value;
                var userClaim = context.Principal?.FindFirst("sub")?.Value;

                if (
                    !int.TryParse(sessionClaim, out var sessionId)
                    || !int.TryParse(userClaim, out var userId)
                )
                {
                    context.Fail("The access token is missing a valid session.");
                    return;
                }

                var authService = context
                    .HttpContext.RequestServices.GetRequiredService<IAuthService>();

                if (!await authService.IsSessionActiveAsync(sessionId, userId))
                {
                    context.Fail("The session is no longer active.");
                }
            },
        };
    });

builder.Services.AddSingleton<IAuthorizationPolicyProvider, EntitlementPolicyProvider>();
builder.Services.AddSingleton<IAuthorizationHandler, EntitlementAuthorizationHandler>();
builder.Services.AddAuthorization();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddCors(options =>
{
    options.AddPolicy(
        "AllowReactDev",
        policy =>
        {
            policy
                .WithOrigins("http://localhost:5173")
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
        }
    );
});

builder
    .Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc(
        "v1",
        new OpenApiInfo
        {
            Title = "ErpMes API",
            Version = "v1",
            Description =
                "ERP and MES backend for the ErpMes platform. Endpoints are grouped by module "
                + "(auth, administration, customers, suppliers, processes, master cards). "
                + "Authenticated endpoints require a bearer JWT; most also require an "
                + "`entitlement` claim granted through roles.",
        }
    );

    // Endpoint metadata comes from Swashbuckle annotations; DTO schema descriptions come from
    // the Application assembly's XML docs.
    options.EnableAnnotations();

    var applicationXml = Path.Combine(AppContext.BaseDirectory, "ErpMes.Application.xml");

    if (File.Exists(applicationXml))
    {
        options.IncludeXmlComments(applicationXml);
    }

    options.AddSecurityDefinition(
        "Bearer",
        new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Paste a JWT access token.",
        }
    );

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = [],
    });
});

builder.Services.AddHealthChecks().AddDbContextCheck<ErpMesDbContext>("database");

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    using var scope = app.Services.CreateScope();

    var dbContext = scope.ServiceProvider.GetRequiredService<ErpMesDbContext>();

    try
    {
        var pendingMigrations = (await dbContext.Database.GetPendingMigrationsAsync()).ToList();

        if (pendingMigrations.Count > 0)
        {
            app.Logger.LogWarning(
                "Database has {Count} pending migration(s): {Migrations}. Run 'dotnet ef database update' if the schema is out of date.",
                pendingMigrations.Count,
                string.Join(", ", pendingMigrations)
            );
        }
    }
    catch (Exception exception)
    {
        app.Logger.LogWarning(
            exception,
            "Could not determine pending migrations. Verify 'DefaultConnection' and that the database is reachable."
        );
    }

    var seeder = scope.ServiceProvider.GetRequiredService<AuthSeeder>();
    await seeder.SeedAsync();

    var customerSeeder = scope.ServiceProvider.GetRequiredService<CustomerSeeder>();
    await customerSeeder.SeedAsync();

    var supplierSeeder = scope.ServiceProvider.GetRequiredService<SupplierSeeder>();
    await supplierSeeder.SeedAsync();

    var processSeeder = scope.ServiceProvider.GetRequiredService<ProcessSeeder>();
    await processSeeder.SeedAsync();

    var masterCardSeeder = scope.ServiceProvider.GetRequiredService<MasterCardSeeder>();
    await masterCardSeeder.SeedAsync();
}

app.UseExceptionHandler();

if (!app.Environment.IsEnvironment("Testing"))
{
    app.UseHttpsRedirection();
}

app.UseRouting();

app.UseCors("AllowReactDev");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

public partial class Program;
