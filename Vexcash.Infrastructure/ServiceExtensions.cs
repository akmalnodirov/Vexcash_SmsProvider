using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Vexcash.Application.Common;
using Vexcash.Application.CreditManagement;
using Vexcash.Application.SmsNotifications;
using Vexcash.Infrastructure.Messaging;
using Vexcash.Infrastructure.Outbox;
using Vexcash.Infrastructure.Persistence;
using Vexcash.Infrastructure.Persistence.Repositories;
using Vexcash.Infrastructure.Providers.Bird;

namespace Vexcash.Infrastructure;

public static class ServiceExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration, string connectionString)
    {
        services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(connectionString));

        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<ApplicationDbContext>());

        services.AddScoped<ICreditLookup, CreditLookup>();
        services.AddScoped<ISmsMessageRepository, SmsMessageRepository>();
        services.AddScoped<ISmsTemplateRepository, SmsTemplateRepository>();
        services.AddScoped<SmsOutbox>();
        services.AddScoped<ISmsOutbox>(provider => provider.GetRequiredService<SmsOutbox>());

        //Sms providers
        services.AddScoped<ISmsProvider, BirdSmsProvider>();

        services.Configure<RabbitMqOptions>(configuration.GetRequiredSection("RabbitMq"));

        services.AddSingleton(provider =>
        {
            var options = provider.GetRequiredService<IOptions<RabbitMqOptions>>();
            return SmsMessaging.CreateConnectionFactory(options.Value);
        });

        services.AddSingleton<OutboxSignal>();
        services.AddSingleton<IOutboxSignal>(provider => provider.GetRequiredService<OutboxSignal>());

        services.AddScoped<OutboxPublisher>();
        services.AddHostedService<OutboxWorker>();
        services.AddHostedService<SmsConsumer>();

        services.Configure<BirdOptions>(configuration.GetRequiredSection("Bird"));
        services.AddHttpClient<ISmsProvider, BirdSmsProvider>();

        return services;
    }
}