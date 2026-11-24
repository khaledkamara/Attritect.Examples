using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SampleApp.Application.Packages;

namespace SampleApp.Infrastructure.Persistence.Configurations;

/// <summary>Maps the read model to the PackageOverview view (created by <see cref="DatabaseSetup"/>).</summary>
internal sealed class PackageOverviewConfiguration : IEntityTypeConfiguration<PackageOverview>
{
    public void Configure(EntityTypeBuilder<PackageOverview> builder)
    {
        builder.ToView("PackageOverview");
        builder.HasKey(p => p.Id);
    }
}
