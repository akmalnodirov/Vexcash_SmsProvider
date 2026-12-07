using FluentValidation;
using Microsoft.AspNetCore.Authentication;
using Vexcash.Api.Authentication;
using Vexcash.Api.Requests;
using Vexcash.Application.SmsNotifications;
using Vexcash.Infrastructure;
using Vexcash.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var connectionString = builder
    .Configuration
    .GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");

builder.Services.AddInfrastructure(builder.Configuration, connectionString);
builder.Services.AddScoped<SmsService>();


builder.Services
    .AddAuthentication(ApiKeyAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(ApiKeyAuthenticationHandler.SchemeName, _ => { });

builder.Services.AddAuthorization();

builder.Services.AddScoped<IValidator<SendSmsRequest>, SendSmsRequestValidator>();

builder.Services.AddScoped<SmsService>();
builder.Services.AddScoped<SmsProcessor>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    await using var scope = app.Services.CreateAsyncScope();

    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

    await DemoData.SeedSmsTemplatesAsync(dbContext, CancellationToken.None);
    await DemoData.SeedDemoCustomersAsync(dbContext, CancellationToken.None);
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
