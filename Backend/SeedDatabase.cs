using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Turna.Backend.Configuration;

namespace Turna.Backend;

/// <summary>
/// Programma per eseguire il seeding del database
/// Esegui con: dotnet run --project Backend -- --seed
/// </summary>
public class SeedDatabase
{
    public static async Task Main(string[] args)
    {
        Console.WriteLine("╔═══════════════════════════════════════════════════════╗");
        Console.WriteLine("║           TURNA - Database Seeder                     ║");
        Console.WriteLine("╚═══════════════════════════════════════════════════════╝\n");

        // Carica configurazione
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false)
            .Build();

        var connectionString = configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrEmpty(connectionString))
        {
            Console.WriteLine("❌ Errore: ConnectionString non trovata in appsettings.json");
            return;
        }

        Console.WriteLine($"📡 Connessione al database: {GetSafeConnectionString(connectionString)}\n");

        // Crea DbContext
        var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
        optionsBuilder.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString));

        await using var context = new ApplicationDbContext(optionsBuilder.Options);

        // Test connessione
        try
        {
            await context.Database.CanConnectAsync();
            Console.WriteLine("✅ Connessione al database riuscita!\n");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Impossibile connettersi al database: {ex.Message}");
            return;
        }

        // Esegui seeding
        var seeder = new DatabaseSeeder(context);
        await seeder.SeedAsync();

        Console.WriteLine("\n🎉 Processo completato!");
        Console.WriteLine("   Puoi ora avviare l'applicazione con: dotnet run\n");
    }

    private static string GetSafeConnectionString(string connectionString)
    {
        // Nascondi la password per sicurezza
        return System.Text.RegularExpressions.Regex.Replace(
            connectionString,
            @"Password=[^;]+",
            "Password=***",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase
        );
    }
}
