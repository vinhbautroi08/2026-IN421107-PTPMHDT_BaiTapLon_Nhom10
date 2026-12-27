using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using DormHub.Api;
using DormHub.Application.Features.Catalog;
using DormHub.Application.Features.Contracts;
using DormHub.Application.Shared;
using DormHub.Infrastructure.Persistence;
using DormHub.Infrastructure.Persistence.Repositories;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!));
var application = typeof(CreateContractCommand).Assembly;

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddDbContext<DormHubDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<DormHubDbContext>());
builder.Services.AddScoped<IContractRepository, ContractRepository>();
builder.Services.AddScoped<IContractReader, ContractReader>();
builder.Services.AddScoped<ICatalogRepository, CatalogRepository>();
builder.Services.AddScoped<ICatalogMaintenance, CatalogMaintenance>();
builder.Services.AddScoped<IUnpaidBillChecker, PendingUnpaidBillChecker>();
builder.Services.AddScoped<IAuditLogger, LogAuditLogger>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddMediatR(c =>
{
    c.RegisterServicesFromAssembly(application);
    c.AddOpenBehavior(typeof(ValidationBehavior<,>));
});
builder.Services.AddValidatorsFromAssembly(application);
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = false,
        ValidateAudience = false,
        IssuerSigningKey = key,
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
    // TẠM cho đến khi có migration và đăng nhập thật của TV1. Chỉ chạy ở Development.
    app.MapPost("/dev/token/{role}", (string role) => new
    {
        accessToken = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity([new Claim("sub", Guid.NewGuid().ToString()), new Claim("role", role)]),
            Expires = DateTime.UtcNow.AddHours(8),
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        })
    });

    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<DormHubDbContext>().Database.EnsureCreatedAsync();
}

app.Run();
