using TunariLedger.Api.Commands;
using TunariLedger.Api.Http;
using TunariLedger.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// One JSON object per line on stdout, for every log and also for migrate. Scopes carry the trace ID.
builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
    options.UseUtcTimestamp = true;
    options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
});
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
