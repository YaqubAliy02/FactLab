using FactLab.Api.Domain;
using FactLab.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FactLab.Api.Features.Fleet;

/// <summary>Demo fleet: 6 drivers, each with one truck. Runs only on an empty database.</summary>
public class FleetSeeder : ISeeder
{
    public int Order => 0;

    public async Task SeedAsync(AppDbContext db, CancellationToken ct)
    {
        if (await db.Drivers.AnyAsync(ct))
            return;

        (string Name, string License, string Plate, string Model)[] fleet =
        [
            ("Aziz Karimov",    "AA1234567", "01 A 123 BC", "MAN TGX 18.480"),
            ("Bekzod Rahimov",  "AB2345678", "10 B 456 CD", "Volvo FH16"),
            ("Sardor Tursunov", "AC3456789", "30 C 789 DE", "Mercedes-Benz Actros"),
            ("Jasur Aliyev",    "AD4567890", "40 D 321 EF", "Scania R450"),
            ("Otabek Nazarov",  "AE5678901", "50 E 654 FG", "DAF XF 480"),
            ("Dilshod Yusupov", "AF6789012", "60 F 987 GH", "Isuzu FVR 34"),
        ];

        foreach (var (name, license, plate, model) in fleet)
        {
            var driver = new Driver { FullName = name, LicenseNumber = license, Phone = "+998 90 000 00 00" };
            db.Drivers.Add(driver);
            db.Trucks.Add(new Truck { PlateNumber = plate, Model = model, Driver = driver });
        }

        await db.SaveChangesAsync(ct);
    }
}
