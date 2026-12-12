using System.Text;
using LogiTrack.Data;
using LogiTrack.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Register controllers, OpenAPI and in-memory caching.
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddMemoryCache();

// Register the database context.
builder.Services.AddDbContext<LogiTrackContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("LogiTrack")
    )
);

// Read and validate JWT configuration.
var jwtKeyValue = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("JWT signing key is missing.");

byte[] jwtKeyBytes;

try
{
    jwtKeyBytes = Convert.FromBase64String(jwtKeyValue);
}
catch (FormatException)
{
    throw new InvalidOperationException("JWT signing key must be valid Base64.");
}

if (jwtKeyBytes.Length < 32)
{
    throw new InvalidOperationException(
        "JWT signing key must contain at least 32 bytes."
    );
}

var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException("JWT issuer is missing.");

var jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("JWT audience is missing.");

// Configure ASP.NET Identity.
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 12;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = true;

        options.User.RequireUniqueEmail = true;

        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan =
            TimeSpan.FromMinutes(10);
    })
    .AddEntityFrameworkStores<LogiTrackContext>()
    .AddDefaultTokenProviders();

// Configure JWT authentication.
builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,

            IssuerSigningKey = new SymmetricSecurityKey(jwtKeyBytes),

            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// Apply migrations and initialize application data.
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    var context = services.GetRequiredService<LogiTrackContext>();

    await context.Database.MigrateAsync();

    // Seed initial inventory if the inventory table is empty.
    if (!await context.InventoryItems.AnyAsync())
    {
        context.InventoryItems.AddRange(
            new InventoryItem
            {
                Name = "Pallet Jack",
                Quantity = 12,
                Location = "Warehouse A"
            },
            new InventoryItem
            {
                Name = "Forklift",
                Quantity = 5,
                Location = "Warehouse B"
            }
        );

        await context.SaveChangesAsync();
    }

    // Create the application roles and initial Manager account.
    var roleManager =
        services.GetRequiredService<RoleManager<IdentityRole>>();

    var userManager =
        services.GetRequiredService<UserManager<ApplicationUser>>();

    string[] roles = { "User", "Manager" };

    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            var roleResult = await roleManager.CreateAsync(
                new IdentityRole(role)
            );

            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not create role {role}: " +
                    string.Join("; ", roleResult.Errors.Select(e => e.Description))
                );
            }
        }
    }

    var adminEmail = builder.Configuration["InitialAdmin:Email"];
    var adminPassword = builder.Configuration["InitialAdmin:Password"];

    if (string.IsNullOrWhiteSpace(adminEmail) ||
        string.IsNullOrWhiteSpace(adminPassword))
    {
        throw new InvalidOperationException(
            "Initial Manager email and password must be configured in User Secrets."
        );
    }

    var manager = await userManager.FindByEmailAsync(adminEmail);

    if (manager == null)
    {
        manager = new ApplicationUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            FullName = "LogiTrack Manager",
            EmailConfirmed = true
        };

        var createResult = await userManager.CreateAsync(
            manager,
            adminPassword
        );

        if (!createResult.Succeeded)
        {
            throw new InvalidOperationException(
                "Could not create the initial Manager account: " +
                string.Join("; ", createResult.Errors.Select(e => e.Description))
            );
        }
    }

    if (!await userManager.IsInRoleAsync(manager, "Manager"))
    {
        var roleResult = await userManager.AddToRoleAsync(
            manager,
            "Manager"
        );

        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException(
                "Could not assign the Manager role: " +
                string.Join("; ", roleResult.Errors.Select(e => e.Description))
            );
        }
    }
}

// Configure HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthentication();
app.UseAuthorization();

// Root endpoint.
app.MapGet("/", () =>
    "LogiTrack Order Management System is running."
);

// Map controller endpoints.
app.MapControllers();

app.Run();
