using TunariLedger.Api.Commands;
using TunariLedger.Api.Http;
using TunariLedger.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddInfrastructure(builder.Configuration);
builder.AddHttpPipeline();

await using var app = builder.Build();

if (args is [MigrateCommand.Verb, .. var arguments])
{
    return await MigrateCommand.RunAsync(app.Services, arguments);
}

app.UseHttpPipeline();

await app.RunAsync();
return 0;
