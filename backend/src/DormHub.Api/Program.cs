using System.Text;
using DormHub.Api;
using DormHub.Application.Billing;
using DormHub.Application.Shared;
using DormHub.Infrastructure.DependencyInjection;
using DormHub.Infrastructure.Persistence;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
var key = builder.Configuration["Jwt:Key"]!;
var application = typeof(MeterReadingService).Assembly;

builder.Services.AddControllers();
builder.Services.AddDbContext<DormHubDbContext>(o => o.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<DormHubDbContext>());
builder.Services.AddScoped<IAuditLogger, LogAuditLogger>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddMediatR(c =>
{
    c.RegisterServicesFromAssembly(application);
    c.AddOpenBehavior(typeof(ValidationBehavior<,>));
});
builder.Services.AddValidatorsFromAssembly(application);
builder.Services.AddBilling();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = false,
        ValidateAudience = false,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
        NameClaimType = "sub",
        RoleClaimType = "role"
    };
});
builder.Services.AddAuthorization();

var app = builder.Build();
app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

if (app.Environment.IsDevelopment())
{
    app.MapDevLogin(key);
    await DevSetup.SeedAsync(app);
}

app.Run();

public partial class Program;
