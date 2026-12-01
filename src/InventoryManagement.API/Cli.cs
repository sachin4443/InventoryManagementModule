using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Services;
using InventoryManagement.Infrastructure;
using InventoryManagement.Persistence;

namespace InventoryManagement.API;

/// <summary>
/// Server-side commands:
///   migrate                         – create database if needed, apply migrations and seed system data
///   bootstrap-root --username u --email e [--name "Full Name"]  – create the first Root Admin (password from ROOT_ADMIN_PASSWORD or prompt)
///   setup-token                     – print the first-run setup token
/// </summary>
public static class Cli
{
    public static async Task<int> RunAsync(WebApplication app, string[] args)
    {
        var logger = app.Services.GetRequiredService<ILogger<Program>>();
        string? Arg(string name) { var i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
        try
        {
            await DatabaseInitializer.InitialiseAsync(app.Services, logger);
            switch (args[0])
            {
                case "migrate":
                    Console.WriteLine("Database is up to date.");
                    return 0;
                case "setup-token":
                    Console.WriteLine(app.Services.GetRequiredService<SetupTokenProvider>().EnsureToken());
                    return 0;
                case "bootstrap-root":
                    var username = Arg("--username") ?? throw new ArgumentException("--username is required");
                    var email = Arg("--email") ?? throw new ArgumentException("--email is required");
                    var password = Environment.GetEnvironmentVariable("ROOT_ADMIN_PASSWORD");
                    if (string.IsNullOrEmpty(password))
                    {
                        Console.Write("Root admin password: ");
                        password = ReadSecret();
                        Console.Write("Confirm password: ");
                        if (ReadSecret() != password) { Console.Error.WriteLine("Passwords do not match."); return 2; }
                    }
                    using (var scope = app.Services.CreateScope())
                    {
                        var setup = scope.ServiceProvider.GetRequiredService<SetupService>();
                        await setup.CreateRootAdminAsync(username, email, Arg("--name") ?? username, password, password);
                        var settings = scope.ServiceProvider.GetRequiredService<SystemSettingsService>();
                        await settings.SetAsync(SettingKeys.Installed, "true");
                        await settings.SetAsync(SettingKeys.InstalledAt, DateTime.UtcNow.ToString("O"));
                        if (Arg("--app-url") is { } url) await settings.SetAsync(SettingKeys.AppUrl, url);
                        app.Services.GetRequiredService<ISetupTokenProvider>().Invalidate();
                    }
                    Console.WriteLine($"Root admin '{username}' created. Installation marked complete.");
                    return 0;
            }
            return 1;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Error: " + (ex is InventoryManagement.Application.Common.AppException a ? a.Message + (a.Errors is null ? "" : " " + string.Join("; ", a.Errors.SelectMany(e => e.Value))) : ex.Message));
            return 1;
        }
    }

    private static string ReadSecret()
    {
        if (Console.IsInputRedirected) return Console.ReadLine() ?? "";
        var s = new System.Text.StringBuilder();
        while (true)
        {
            var k = Console.ReadKey(true);
            if (k.Key == ConsoleKey.Enter) { Console.WriteLine(); return s.ToString(); }
            if (k.Key == ConsoleKey.Backspace && s.Length > 0) s.Length--;
            else if (!char.IsControl(k.KeyChar)) s.Append(k.KeyChar);
        }
    }
}
