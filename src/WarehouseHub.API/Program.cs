using FluentValidation;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Options;
using Serilog;
using Swashbuckle.AspNetCore.SwaggerGen;
using WarehouseHub.API.Extensions;
using WarehouseHub.API.Filters;
using WarehouseHub.API.Validation;
using WarehouseHub.API.Middleware;
using WarehouseHub.Application;
using WarehouseHub.Infrastructure.DependencyInjection;
using WarehouseHub.Infrastructure.Persistence;
using WarehouseHub.Infrastructure.Security;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, configuration) =>
{
    configuration
        .ReadFrom.Configuration(context.Configuration)
        .WriteTo.Console();
});

JwtOptions jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
    ?? throw new InvalidOperationException("JWT settings are missing.");

builder.Services.AddApplication();
builder.Services.AddValidatorsFromAssembly(typeof(CategoryUpsertRequestValidator).Assembly);
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddControllers(options => options.Filters.Add<ValidationFilter>())
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
}).AddApiExplorer(options =>
{
    options.GroupNameFormat = "'v'VVV";
    options.SubstituteApiVersionInUrl = true;
});

builder.Services.AddTransient<IConfigureOptions<SwaggerGenOptions>, ConfigureSwaggerOptions>();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();
builder.Services.AddResponseCompression();
builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("default", configuration =>
    {
        configuration.PermitLimit = 100;
        configuration.Window = TimeSpan.FromMinutes(1);
    });
});

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SecretKey))
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                string? sub = context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub)
                    ?? context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                string? tv = context.Principal?.FindFirstValue("tv");

                if (!int.TryParse(sub, out int userId) || !int.TryParse(tv, out int tokenVersion))
                {
                    context.Fail("Invalid session token.");
                    return;
                }

                await using AsyncServiceScope scope = context.HttpContext.RequestServices.CreateAsyncScope();
                WarehouseHubDbContext dbContext = scope.ServiceProvider.GetRequiredService<WarehouseHubDbContext>();
                int? currentVersion = await dbContext.Users.AsNoTracking()
                    .Where(x => x.Id == userId && x.IsActive)
                    .Select(x => (int?)x.TokenVersion)
                    .FirstOrDefaultAsync(context.HttpContext.RequestAborted);

                if (currentVersion is null || currentVersion != tokenVersion)
                {
                    context.Fail("Session has been revoked. Please sign in again.");
                }
            }
        };
    });

builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
builder.Services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();
builder.Services.AddAuthorization();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        if (builder.Environment.IsDevelopment())
        {
            policy.SetIsOriginAllowed(origin =>
            {
                if (string.IsNullOrWhiteSpace(origin))
                {
                    return false;
                }

                Uri uri = new(origin);
                return uri.Host is "localhost" or "127.0.0.1" or "[::1]";
            });
        }
        else
        {
            policy.WithOrigins(
                "http://localhost:5173",
                "http://127.0.0.1:5173");
        }

        policy.AllowAnyHeader().AllowAnyMethod();
    });
});

WebApplication app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "WarehouseHub API v1");
        options.RoutePrefix = "swagger";
    });

    app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
}

using (IServiceScope scope = app.Services.CreateScope())
{
    WarehouseHubDbContext dbContext = scope.ServiceProvider.GetRequiredService<WarehouseHubDbContext>();
    await dbContext.Database.MigrateAsync();
    await DataSeeder.SeedAsync(dbContext);
}

app.UseSerilogRequestLogging();
app.UseCors("Frontend");
app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseResponseCompression();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthChecks("/health");
app.MapControllers();

app.Run();
