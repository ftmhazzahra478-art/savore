using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Savoré.Data;
using Savoré.Models;

public static class DbInitializer
{
    public static void Seed(AppDbContext context)
    {
        context.Database.Migrate();

        // Cek apakah sudah ada admin
        if (context.Users.Any(u => u.Role == "Admin"))
            return;

        var hasher = new PasswordHasher<Users>();

        var admin = new Users
        {
            Nama = "admin",
            Role = "Admin",
            IsActive = true
        };

        admin.Password = hasher.HashPassword(admin, "admin123");

        context.Users.Add(admin);
        context.SaveChanges();
    }
}