using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Payments.Persistence;

public sealed class PaymentsDbContext(DbContextOptions<PaymentsDbContext> options, ITenantContext tenantContext)
    : ModuleDbContext(options, tenantContext)
{
    public const string SchemaName = "payments";

    public const int MaxNoteLength = 200;

    public const int MaxReferenceLength = 60;

    public const int MaxReasonLength = 300;

    public DbSet<Charge> Charges => Set<Charge>();

    public DbSet<Payment> Payments => Set<Payment>();

    public DbSet<Refund> Refunds => Set<Refund>();

    protected override string Schema => SchemaName;

    protected override void ConfigureModule(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Charge>(charge =>
        {
            charge.ToTable("charges");
            charge.HasKey(entity => entity.Id);
            charge.Property(entity => entity.Id).ValueGeneratedNever();
            charge.Property(entity => entity.ServiceName).HasMaxLength(120).IsRequired();
            charge.Property(entity => entity.Currency).HasMaxLength(3).IsFixedLength().IsRequired();
            charge.Ignore(entity => entity.PaidCents);
            charge.Ignore(entity => entity.RefundedCents);
            charge.Ignore(entity => entity.NetCents);
            charge.Ignore(entity => entity.BalanceCents);
            charge.Ignore(entity => entity.Status);
            charge.HasMany(entity => entity.Payments).WithOne().HasForeignKey(entity => entity.ChargeId).OnDelete(DeleteBehavior.Restrict);
            charge.HasIndex(entity => new { entity.TenantId, entity.AppointmentId }).IsUnique();
            charge.HasIndex(entity => new { entity.TenantId, entity.UnitId });
            charge.ToTable(table => table.HasCheckConstraint("ck_charges_amount", "amount_cents >= 0"));
        });

        modelBuilder.Entity<Payment>(payment =>
        {
            payment.ToTable("payments");
            payment.HasKey(entity => entity.Id);
            payment.Property(entity => entity.Id).ValueGeneratedNever();
            payment.Property(entity => entity.Method).HasConversion(method => PaymentWire.Method(method), text => ParseMethod(text)).HasMaxLength(30).IsRequired();
            payment.Property(entity => entity.Note).HasMaxLength(MaxNoteLength);
            payment.Property(entity => entity.ReceiptReference).HasMaxLength(MaxReferenceLength);
            payment.Ignore(entity => entity.RefundedCents);
            payment.Ignore(entity => entity.RefundableCents);
            payment.HasMany(entity => entity.Refunds).WithOne().HasForeignKey(entity => entity.PaymentId).OnDelete(DeleteBehavior.Restrict);
            payment.HasIndex(entity => new { entity.TenantId, entity.RecordedAt });
            payment.HasIndex(entity => entity.ChargeId);
            payment.ToTable(table => table.HasCheckConstraint("ck_payments_amount", "amount_cents > 0"));
            payment.ToTable(table => table.HasCheckConstraint("ck_payments_method", "method IN ('cash', 'card_machine_credit', 'card_machine_debit', 'pix_offline')"));
        });

        modelBuilder.Entity<Refund>(refund =>
        {
            refund.ToTable("refunds");
            refund.HasKey(entity => entity.Id);
            refund.Property(entity => entity.Id).ValueGeneratedNever();
            refund.Property(entity => entity.Reason).HasMaxLength(MaxReasonLength).IsRequired();
            refund.HasIndex(entity => new { entity.TenantId, entity.RefundedAt });
            refund.HasIndex(entity => entity.PaymentId);
            refund.ToTable(table => table.HasCheckConstraint("ck_refunds_amount", "amount_cents > 0"));
        });
    }

    private static PaymentMethod ParseMethod(string text) =>
        PaymentWire.TryParseMethod(text, out var method) ? method : throw new InvalidOperationException($"Unknown payment method '{text}'.");
}
