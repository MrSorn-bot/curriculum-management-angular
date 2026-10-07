using System.Text;
using Core.Interfaces;
using CurriculumandCourse_System.Constants;
using CurriculumandCourse_System.Data;
using CurriculumandCourse_System.Data.Seed;
using CurriculumandCourse_System.Infrastructure.Repositories;
using CurriculumandCourse_System.Services;
using CurriculumandCourse_System.Services.Interfaces;
using CurriculumManagement.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// DbContext
builder.Services.AddDbContext<ApplicationDbContext>();

// Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// JWT
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException(
        "Jwt:Key is missing in appsettings.json.");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme =
        JwtBearerDefaults.AuthenticationScheme;

    options.DefaultChallengeScheme =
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

        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],

        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtKey))
    };
});

// Policies
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AppPolicies.ReadOnly, policy =>
        policy.RequireRole(
            AppRoles.User,
            AppRoles.Staff,
            AppRoles.Admin));

    options.AddPolicy(AppPolicies.StaffOnly, policy =>
        policy.RequireRole(
            AppRoles.Staff,
            AppRoles.Admin));

    options.AddPolicy(AppPolicies.AdminOnly, policy =>
        policy.RequireRole(AppRoles.Admin));
});
builder.Services.AddCors(options =>
{
    options.AddPolicy("VueClient", policy =>
    {
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});
// Repository
builder.Services.AddScoped(
    typeof(IGenericRepository<>),
    typeof(GenericRepository<>));

// Services
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();

builder.Services.AddScoped<ICurriculumService, CurriculumService>();
builder.Services.AddScoped<IMajorService, MajorService>();
builder.Services.AddScoped<IMajorMasterService, MajorMasterService>();
builder.Services.AddScoped<ICourseCategoryService, CourseCategoryService>();

builder.Services.AddScoped<IComponentTypeService, ComponentTypeService>();
builder.Services.AddScoped<IGroupTypeService, GroupTypeService>();

builder.Services.AddScoped<
    IComponentGroupService,
    ComponentGroupService>();
builder.Services.AddScoped<IComponentGroupSyncService, ComponentGroupSyncService>();
builder.Services.AddScoped<IComponentGroupCopyService, ComponentGroupCopyService>();

builder.Services.AddScoped<
    IComponentCourseService,
    ComponentCourseService>();

builder.Services.AddScoped<ICourseService, CourseService>();
builder.Services.AddScoped<ICourseCodeRequestService, CourseCodeRequestService>();

builder.Services.AddScoped<ILecturerService, LecturerService>();

builder.Services.AddScoped<
    ILecturerMajorRoleService,
    LecturerMajorRoleService>();

builder.Services.AddScoped<
    ILecturerQualificationService,
    LecturerQualificationService>();

builder.Services.AddScoped<ICurriculumTransferService, CurriculumTransferService>();
builder.Services.AddScoped<IShortCourseTransferService, ShortCourseTransferService>();
builder.Services.AddScoped<ISimilarityCheckService, SimilarityCheckService>();
builder.Services.AddScoped<IReportService, ReportService>();

// File uploads for PDF documents. Individual PDF files are limited by the service to 50 MB.
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 100L * 1024L * 1024L;
});

builder.Services.AddScoped<IFileUpload, FileUpload>();

// Controllers / Swagger
builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var error = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        var logger = context.RequestServices
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("ApiExceptionHandler");

        var (statusCode, message) = error switch
        {
            ArgumentException => (StatusCodes.Status400BadRequest, error.Message),
            InvalidOperationException => (StatusCodes.Status409Conflict, error.Message),
            DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } } =>
                (StatusCodes.Status409Conflict, "A record with the same unique value already exists."),
            DbUpdateException { InnerException: SqlException { Number: 547 } } =>
                (StatusCodes.Status409Conflict, "The record cannot be changed because it is still referenced by related data."),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred.")
        };

        if (statusCode == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(error, "Unhandled error for {Method} {Path}", context.Request.Method, context.Request.Path);
        }

        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsJsonAsync(new { message });
    });
});

// Seed roles and default admin
using (var scope = app.Services.CreateScope())
{
    await IdentitySeeder.SeedRolesAndDefaultAdminAsync(
        scope.ServiceProvider);
}

// Swagger
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseStaticFiles();

app.UseHttpsRedirection();

app.UseCors("VueClient");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
