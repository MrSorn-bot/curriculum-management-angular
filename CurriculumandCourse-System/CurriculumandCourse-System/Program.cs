using System.Text;
using Core.Interfaces;
using CurriculumandCourse_System;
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
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// รหัสผ่านและคีย์ลับอยู่ใน appsettings.Secrets.json (ไม่ขึ้น git) ดูตัวอย่างที่ appsettings.Secrets.example.json
// โหลดก่อน environment variables เพื่อให้ env var (เช่น Jwt__Key) ยัง override ได้บน server
var configSources = builder.Configuration.Sources;
// ใช้ตัวสุดท้าย เพราะตัวแรกคือ env vars แบบ DOTNET_/ASPNETCORE_ ที่อยู่ก่อน appsettings.json
var envVarsIndex = configSources.ToList().FindLastIndex(
    s => s is Microsoft.Extensions.Configuration.EnvironmentVariables.EnvironmentVariablesConfigurationSource);
configSources.Insert(
    envVarsIndex >= 0 ? envVarsIndex : configSources.Count,
    new Microsoft.Extensions.Configuration.Json.JsonConfigurationSource
    {
        Path = "appsettings.Secrets.json",
        Optional = true,
        ReloadOnChange = true
    });

// DbContext (แก้ไขให้อ่าน Connection String จาก appsettings.json)
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        // ใส่รหัสผิดติดกัน 5 ครั้ง ล็อก 15 นาที (ปรับได้ที่ Auth:Lockout:* ใน appsettings)
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts =
            builder.Configuration.GetValue("Auth:Lockout:MaxFailedAttempts", 5);
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(
            builder.Configuration.GetValue("Auth:Lockout:Minutes", 15));
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<ThaiIdentityErrorDescriber>();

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

    // ลายเซ็นถูกต้องอย่างเดียวไม่พอ: ผู้ใช้ต้องยังมีอยู่ ยัง active ไม่ถูกล็อก
    // และ security stamp ต้องตรงกับตอนออก token (เปลี่ยน role/ปิดใช้งาน/เปลี่ยนรหัสผ่าน = token เก่าใช้ไม่ได้)
    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var validator = context.HttpContext.RequestServices.GetRequiredService<UserSessionValidator>();
            var failure = await validator.ValidateAsync(context.Principal!);
            if (failure is not null)
                context.Fail(failure);
        }
    };
});

builder.Services.AddMemoryCache();
builder.Services.AddScoped<UserSessionValidator>();
builder.Services.AddSingleton<UnknownLoginAttemptTracker>();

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
        policy.AllowAnyOrigin() // หรือเปลี่ยนมาอนุญาตทุก Origin ไปก่อนชั่วคราวเพื่อความง่ายในการทดสอบ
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
builder.Services.AddScoped<IComponentGroupService, ComponentGroupService>();
builder.Services.AddScoped<IComponentGroupSyncService, ComponentGroupSyncService>();
builder.Services.AddScoped<IComponentGroupCopyService, ComponentGroupCopyService>();
builder.Services.AddScoped<IComponentCourseService, ComponentCourseService>();
builder.Services.AddScoped<ICourseService, CourseService>();
builder.Services.AddScoped<ICourseCodeRequestService, CourseCodeRequestService>();
builder.Services.AddScoped<ILecturerService, LecturerService>();
builder.Services.AddScoped<ILecturerMajorRoleService, LecturerMajorRoleService>();
builder.Services.AddScoped<ILecturerQualificationService, LecturerQualificationService>();
builder.Services.AddScoped<ICurriculumTransferService, CurriculumTransferService>();
builder.Services.AddScoped<IShortCourseTransferService, ShortCourseTransferService>();
builder.Services.AddScoped<ISimilarityCheckService, SimilarityCheckService>();
builder.Services.AddScoped<IReportService, ReportService>();

// File uploads for PDF documents. Individual PDF files are limited by the service to 50 MB.
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 110L * 1024L * 1024L;
});

builder.Services.AddSingleton<UploadStorage>();
builder.Services.AddScoped<IFileUpload, FileUpload>();

// Controllers / Swagger
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // A12: model validation ตอบเป็น ProblemDetails ภาษาอังกฤษ (title) — คงรูปแบบเดิมไว้ (errors ไม่เปลี่ยน)
        // แต่เพิ่ม field "message" ภาษาไทย ซึ่ง Vue (message ?? title) และแอปมือถืออ่านเป็นอันดับแรก
        var defaultFactory = options.InvalidModelStateResponseFactory;
        options.InvalidModelStateResponseFactory = context =>
        {
            var result = defaultFactory(context);
            if (result is ObjectResult { Value: ProblemDetails problem })
            {
                var fields = context.ModelState
                    .Where(x => x.Value?.Errors.Count > 0)
                    .Select(x => x.Key.TrimStart('$', '.'))
                    .Where(x => x.Length > 0)
                    .Distinct()
                    .ToArray();
                problem.Extensions["message"] = fields.Length == 0
                    ? "ข้อมูลที่ส่งมาไม่ถูกต้อง"
                    : "ข้อมูลที่ส่งมาไม่ถูกต้อง กรุณาตรวจสอบ: " + string.Join(", ", fields);
            }
            return result;
        };
    });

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

        // A13: แยกความผิดของผู้ใช้ (ข้อความแสดงได้) ออกจากความผิดพลาดภายใน (ซ่อนข้อความ + log)
        // ลำดับสำคัญ: BusinessRuleException สืบทอดจาก InvalidOperationException จึงต้องมาก่อน
        var (statusCode, message) = error switch
        {
            ArgumentException => (StatusCodes.Status400BadRequest, error.Message),
            BusinessRuleException => (StatusCodes.Status409Conflict, error.Message),
            KeyNotFoundException => (StatusCodes.Status404NotFound,
                error is NotFoundException ? error.Message : "ไม่พบข้อมูลที่ต้องการ"),
            DbUpdateConcurrencyException =>
                (StatusCodes.Status409Conflict, "ข้อมูลถูกแก้ไขโดยผู้ใช้อื่นแล้ว กรุณาโหลดข้อมูลใหม่แล้วลองอีกครั้ง"),
            DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } } =>
                (StatusCodes.Status409Conflict, "มีข้อมูลนี้อยู่ในระบบแล้ว (ข้อมูลซ้ำ)"),
            DbUpdateException { InnerException: SqlException { Number: 547 } sql } when sql.Message.Contains("CHECK constraint") =>
                (StatusCodes.Status400BadRequest, "ค่าที่ระบุไม่เป็นไปตามกฎของฐานข้อมูล (ฐานข้อมูลอาจต้องอัปเดต migration ล่าสุด)"),
            DbUpdateException { InnerException: SqlException { Number: 547 } } =>
                (StatusCodes.Status409Conflict, "ไม่สามารถแก้ไขหรือลบข้อมูลนี้ได้ เพราะยังมีข้อมูลอื่นอ้างอิงอยู่"),
            // InvalidOperationException ทั่วไป (config หาย, EF ผิดพลาด ฯลฯ) ตกมาที่นี่ = 500
            _ => (StatusCodes.Status500InternalServerError, "เกิดข้อผิดพลาดภายในระบบ กรุณาลองใหม่อีกครั้งหรือติดต่อผู้ดูแลระบบ")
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

// Sub-path ตอน publish ขึ้น server (App:PathBase ใน appsettings หรือ env var App__PathBase)
// UsePathBase รับได้ทั้ง request ที่มี prefix และไม่มี prefix จึงรันแบบปกติที่ http://localhost:5100/ ได้ด้วย
var pathBase = builder.Configuration["App:PathBase"]?.Trim().TrimEnd('/');
if (!string.IsNullOrEmpty(pathBase))
{
    app.UsePathBase(pathBase.StartsWith('/') ? pathBase : "/" + pathBase);
}
// A9: server ปัจจุบันใช้ HTTP; ถ้าเปิด redirect เอง POST/PUT จาก client จะโดน 307/308 และแอปมือถือไม่ตาม
// เปิดเฉพาะเมื่อตั้ง App:UseHttpsRedirection=true และต้องอยู่ก่อน UseStaticFiles เพื่อให้ไฟล์ static ถูก redirect ด้วย
if (builder.Configuration.GetValue("App:UseHttpsRedirection", false))
{
    app.UseHttpsRedirection();
}

// A10: ถ้าตั้ง App:UploadRoot ไฟล์อัปโหลดจะอยู่นอกโฟลเดอร์ publish (ไม่หายตอน publish ใหม่)
// URL ยังเป็น /uploads/... เหมือนเดิม; ไฟล์เก่าที่ยังไม่ได้ย้ายจะหาเจอจาก wwwroot/uploads ด้วย UseStaticFiles ตัวถัดไป
var uploadStorage = app.Services.GetRequiredService<UploadStorage>();
if (uploadStorage.IsExternal)
{
    Directory.CreateDirectory(uploadStorage.Root);
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(uploadStorage.Root),
        RequestPath = UploadStorage.RequestPath
    });
}
app.UseStaticFiles();
app.UseRouting();

app.UseCors("VueClient");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// A8: path ใต้ /api ที่ไม่มี endpoint ต้องได้ 404 JSON ไม่ใช่ index.html + 200
// (route ที่มี literal "api" มีความสำคัญกว่า fallback แบบ catch-all ด้านล่าง; PathBase ถูกตัดออกก่อนถึง routing แล้ว)
app.MapFallback("api/{**path}", () => Results.Json(
    new { message = "ไม่พบ API ที่เรียกใช้ กรุณาตรวจสอบ URL" },
    statusCode: StatusCodes.Status404NotFound));

// path อื่นทั้งหมดส่งให้ Vue Router จัดการ
app.MapFallbackToFile("index.html");

app.Run();

// เปิดให้โปรเจกต์เทสต์ (WebApplicationFactory<Program>) อ้างถึงได้
public partial class Program { }