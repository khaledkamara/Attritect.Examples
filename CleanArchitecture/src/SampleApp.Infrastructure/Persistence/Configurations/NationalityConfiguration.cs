using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SampleApp.Domain.Nationalities;

namespace SampleApp.Infrastructure.Persistence.Configurations;

internal sealed class NationalityConfiguration : IEntityTypeConfiguration<Nationality>
{
    public void Configure(EntityTypeBuilder<Nationality> builder)
    {
        builder.Property(n => n.Name).HasMaxLength(100).IsRequired();

        // Names are unique per tenant.
        builder.HasIndex(n => new { n.TenantId, n.Name }).IsUnique();
    }
}
