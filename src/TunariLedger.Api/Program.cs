using TunariLedger.Api.Commands;
using TunariLedger.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddInfrastructure(builder.Configuration);

await using var app = builder.Build();

if (args is [MigrateCommand.Verb, .. var arguments])
{
    return await MigrateCommand.RunAsync(app.Services, arguments);
}

await app.RunAsync();
return 0;
