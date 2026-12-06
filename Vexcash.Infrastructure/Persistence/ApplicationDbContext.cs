using Microsoft.EntityFrameworkCore;
using Npgsql;
using Vexcash.Application.Common;
using Vexcash.Application.SmsNotifications;
using Vexcash.Domain.CreditManagement;
using Vexcash.Domain.SmsNotifications;
using Vexcash.Infrastructure.Outbox;

namespace Vexcash.Infrastructure.Persistence;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<SmsMessage> SmsMessages => Set<SmsMessage>();
    public DbSet<SmsMessageHistory> SmsMessageHistory => Set<SmsMessageHistory>();
    public DbSet<Credit> Credits => Set<Credit>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public DbSet<SmsTemplate> SmsTemplates => Set<SmsTemplate>();


    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }

        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "ux_sms_messages_client_id_idempotency_key"
        })

        {
            throw new SmsIdempotencyKeyAlreadyExistsException(exception);
        }
    }
}
