using Serilog;
using WorldBankMonitor.Core.Datos;
using WorldBankMonitor.Core.Reglas;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", Serilog.Events.LogEventLevel.Warning)
    .WriteTo.Console()
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog();

    builder.Services.AddControllers();
    builder.Services.AddSingleton<ConexionMySql>();
    builder.Services.AddSingleton<ConsultasMonitor>();
    builder.Services.AddSingleton<RepositorioAlertas>();
    builder.Services.AddSingleton<RepositorioReglas>();
    builder.Services.AddSingleton<RepositorioCorridas>();
    builder.Services.AddTransient<MotorReglas>();

    var frontendUrl = Environment.GetEnvironmentVariable("FRONTEND_URL");
    builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    {
        if (string.IsNullOrWhiteSpace(frontendUrl))
            p.AllowAnyOrigin().AllowAnyHeader().WithMethods("GET");
        else
            p.WithOrigins(frontendUrl).AllowAnyHeader().WithMethods("GET");
    }));

    var app = builder.Build();

    app.UseCors();
    app.MapControllers();

    app.MapGet("/salud", () => Results.Ok(new { estado = "ok" }));
    app.MapGet("/health", () => Results.Ok(new { estado = "ok" }));

    var puerto = Environment.GetEnvironmentVariable("PORT") ?? "5081";
    app.Run($"http://0.0.0.0:{puerto}");
}
catch (Exception ex)
{
    Log.Fatal(ex, "La API del monitor terminó de forma inesperada");
}
finally
{
    await Log.CloseAndFlushAsync();
}
