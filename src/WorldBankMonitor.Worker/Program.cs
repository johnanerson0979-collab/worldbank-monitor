using Serilog;
using WorldBankMonitor.Core.Datos;
using WorldBankMonitor.Worker;
using WorldBankMonitor.Worker.Servicios;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("System.Net.Http", Serilog.Events.LogEventLevel.Warning)
    .WriteTo.Console()
    .WriteTo.File("logs/monitor-.log", rollingInterval: RollingInterval.Day)
    .CreateLogger();

try
{
    var builder = Host.CreateApplicationBuilder(args);
    builder.Services.AddSerilog();

    builder.Services.AddSingleton<ConexionMySql>();
    builder.Services.AddSingleton<RepositorioCorridas>();
    builder.Services.AddSingleton<RepositorioReglas>();
    builder.Services.AddSingleton<RepositorioAlertas>();
    builder.Services.AddTransient<MotorReglas>();
    builder.Services.AddHostedService<Worker>();

    await builder.Build().RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "El Worker del monitor terminó de forma inesperada");
}
finally
{
    await Log.CloseAndFlushAsync();
}
