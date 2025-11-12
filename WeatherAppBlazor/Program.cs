using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using Supabase;
using WeatherAppBlazor;
using WeatherAppBlazor.Models;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Register HttpClient with BaseAddress
builder.Services.AddScoped(sp => new HttpClient
{
    BaseAddress = new Uri("https://localhost:7214/")
});

// Register MudBlazor services
builder.Services.AddMudServices();

// Bind Supabase configuration from appsettings.json
var supabaseConfig = new SupabaseConfig();
builder.Configuration.GetSection("Supabase").Bind(supabaseConfig);
builder.Services.AddSingleton(supabaseConfig);

// Register Supabase Client with explicit type
builder.Services.AddSingleton<Supabase.Client>(provider =>
{
    try
    {
        var config = provider.GetRequiredService<SupabaseConfig>();
        Console.WriteLine($"Program.cs: Initializing Supabase client with URL: {config.Url}");
        var client = new Supabase.Client(config.Url, config.AnonKey);
        client.InitializeAsync().GetAwaiter().GetResult();
        Console.WriteLine("Program.cs: Supabase client initialized successfully.");
        return client;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Program.cs: Supabase initialization failed: {ex.Message}");
        Console.WriteLine(ex.StackTrace);
        throw;
    }
});

try
{
    var app = builder.Build();
    await app.RunAsync();
}
catch (Exception ex)
{
    Console.WriteLine($"Unhandled error during app startup: {ex.Message}");
    Console.WriteLine(ex.StackTrace);
    throw;
}