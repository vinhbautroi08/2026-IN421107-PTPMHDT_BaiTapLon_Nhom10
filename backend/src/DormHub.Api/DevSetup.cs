using System.Security.Claims;
using System.Text;
using DormHub.Domain.Entities;
using DormHub.Domain.Enums;
using DormHub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace DormHub.Api;

// DEVELOPMENT ONLY: demo data and demo accounts, to be replaced by TV1's authentication.
public static class DevSetup
{
    private static Guid _studentId;

    public static async Task SeedAsync(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DormHubDbContext>();
        await db.Database.EnsureCreatedAsync();
        await TariffSeeder.SeedAsync(db);

        if (!await db.Rooms.AnyAsync())
        {
            var building = Building.Create("A", "Toa A", GenderType.Male, new TimeOnly(23, 0));
            var room = Room.Create(building.Id, "A-204", 8, GenderType.Male, 500_000);
            var student = Student.Create("SV001", "Sinh Vien Mau", GenderType.Male, "CNTT", "0900000000", "000000000000");
            var contract = Contract.Create(student.Id, room.Id, new DateOnly(2026, 1, 1), new DateOnly(2027, 12, 31), 0);
            db.AddRange(building, room, student, contract);
            await db.SaveChangesAsync();
        }

        _studentId = (await db.Students.FirstAsync()).Id;
        app.Logger.LogWarning("Demo room id: {RoomId}", (await db.Rooms.FirstAsync()).Id);
    }

    public static void MapDevLogin(this WebApplication app, string key) =>
        app.MapPost("/api/v1/auth/login", (LoginBody body) =>
        {
            var role = body.Username switch { "admin" => "Admin", "manager" => "Manager", "student" => "Student", _ => null };
            if (role is null || body.Password != "123456") return Results.Unauthorized();

            var claims = new List<Claim> { new("sub", Guid.NewGuid().ToString()), new("role", role) };
            if (role == "Student") claims.Add(new("studentId", _studentId.ToString()));

            var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddHours(8),
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256)
            });
            return Results.Ok(new { accessToken = token });
        });

    public sealed record LoginBody(string Username, string Password);
}
