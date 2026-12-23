using System.Text;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using CivicComplaint.Infrastructure;
using CivicComplaint.Infrastructure.Persistence.MongoDb;
using CivicComplaint.API.Services;
using CivicComplaint.Application.Interfaces;
using CivicComplaint.Domain.Entities;
using MongoDB.Bson;
using MongoDB.Driver;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using CivicComplaint.Application.Features.Complaints.Options;

var builder = WebApplication.CreateBuilder(args);

// Register services
builder.Services.AddControllers();

var jwtSettings = builder.Configuration
    .GetSection("Jwt")
    .Get<JwtSettings>() ?? new JwtSettings();
if (Encoding.UTF8.GetByteCount(jwtSettings.Key) < 32)
{
    throw new InvalidOperationException(
        "Configure Jwt:Key with a secret of at least 32 bytes.");
}

builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection("Jwt"));
builder.Services.Configure<AdminBootstrapSettings>(
    builder.Configuration.GetSection("AdminBootstrap"));
builder.Services.Configure<AiClassificationOptions>(
    builder.Configuration.GetSection("AiClassification"));
builder.Services.AddOptions<AiClassificationOptions>()
    .Bind(builder.Configuration.GetSection(
        AiClassificationOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddSingleton<IPasswordHasher<UserAccount>,
    PasswordHasher<UserAccount>>();
builder.Services.AddScoped<IAuthService, JwtAuthService>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtSettings.Key)),
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var principal = context.Principal;
                var userId =
                    principal?.FindFirstValue(JwtRegisteredClaimNames.Sub) ??
                    principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrWhiteSpace(userId))
                {
                    context.Fail("The token subject is missing.");
                    return;
                }

                var authRepository = context.HttpContext.RequestServices
                    .GetRequiredService<IAuthRepository>();
                var user = await authRepository.GetByIdAsync(
                    userId,
                    context.HttpContext.RequestAborted);
                if (user is null ||
                    user.Role != principal?.FindFirstValue(ClaimTypes.Role) ||
                    user.DepartmentId != principal?.FindFirstValue("departmentId"))
                {
                    context.Fail("The account or its access claims are no longer valid.");
                }
            }
        };
    });

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? ["http://localhost:5173"];
builder.Services.AddCors(options => options.AddPolicy(
    "Frontend",
    policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()));

// Register MongoDB
builder.Services.AddMongoDb(builder.Configuration);

// Register Infrastructure and Application services
builder.Services.AddInfrastructure();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "Enter the JWT access token returned by login or signup.",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] =
            new List<string>()
    });
});

var app = builder.Build();

// Handle application exceptions centrally
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exception = context.Features
            .Get<IExceptionHandlerFeature>()?.Error;

        if (exception is ValidationException validationException)
        {
            var errors = validationException.Errors
                .GroupBy(error => error.PropertyName)
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(error => error.ErrorMessage).ToArray());

            context.Response.StatusCode = StatusCodes.Status400BadRequest;

            await Results.ValidationProblem(errors)
                .ExecuteAsync(context);

            return;
        }

        context.Response.StatusCode = StatusCodes.Status500InternalServerError;

        await Results.Problem(
            title: "An unexpected error occurred.")
            .ExecuteAsync(context);
    });
});

// Temporary endpoint to verify MongoDB connectivity
app.MapGet("/api/health/mongodb", async (IMongoDatabase database) =>
{
    try
    {
        await database.RunCommandAsync<BsonDocument>(
            new BsonDocument("ping", 1));

        return Results.Ok(new
        {
            status = "Connected",
            database = database.DatabaseNamespace.DatabaseName
        });
    }
    catch
    {
        return Results.Problem(
            "MongoDB connection failed. Check the API logs and configuration.");
    }
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program { }