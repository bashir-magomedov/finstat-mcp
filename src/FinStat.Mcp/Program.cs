using Dapper;
using FinStat.Mcp.Auth;
using FinStat.Mcp.Data;
using FinStat.Mcp.Tools;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

DefaultTypeMap.MatchNamesWithUnderscores = true;

AuthSettings authSettings = AuthSettings.Resolve(
    builder.Configuration["Auth:Mode"],
    builder.Configuration["Auth:ApiKey"]);
builder.Services.AddSingleton(authSettings);

string connectionString = builder.Configuration.GetConnectionString("FinStatDb")
    ?? throw new InvalidOperationException("ConnectionStrings:FinStatDb is not configured.");

builder.Services.AddSingleton(NpgsqlDataSource.Create(connectionString));
builder.Services.AddSingleton<FinStatRepository>();
builder.Services.AddSingleton<IDatabaseMigrator>(sp =>
    new DbUpDatabaseMigrator(connectionString, sp.GetRequiredService<ILogger<DbUpDatabaseMigrator>>()));

builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.Stateless = true)
    .WithTools<FinStatTools>();

var app = builder.Build();

if (authSettings.Mode == AuthMode.None)
{
    app.Logger.LogWarning("AUTH DISABLED: Auth:Mode is 'None' — every request is accepted without credentials.");
}

app.Services.GetRequiredService<IDatabaseMigrator>().MigrateAndSeed();

app.UseMiddleware<ApiKeyMiddleware>();
app.MapMcp("/mcp");

app.Run();

public partial class Program;
