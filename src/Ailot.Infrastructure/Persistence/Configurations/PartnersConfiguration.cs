using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="Integrator"/>.</summary>
public sealed class IntegratorConfiguration : IEntityTypeConfiguration<Integrator>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Integrator> builder)
    {
        builder.ToTable("Integrators");
        builder.HasKey(integrator => integrator.Id);
        builder.Property(integrator => integrator.Name).HasMaxLength(Integrator.NameMaxLength).IsRequired();
        builder.Property(integrator => integrator.Region).HasMaxLength(Integrator.RegionMaxLength).IsRequired();
        builder.Property(integrator => integrator.Industries).HasMaxLength(Integrator.IndustriesMaxLength).IsRequired();
        builder.Property(integrator => integrator.Responsibility).HasMaxLength(Integrator.ResponsibilityMaxLength).IsRequired();
        builder.Property(integrator => integrator.Rating).HasPrecision(2, 1).IsRequired();
        builder.Property(integrator => integrator.Verified).IsRequired();
        builder.Property(integrator => integrator.CreatedAtUtc).IsRequired();
    }
}

/// <summary>EF mapping of <see cref="IntegratorProduct"/>.</summary>
public sealed class IntegratorProductConfiguration : IEntityTypeConfiguration<IntegratorProduct>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<IntegratorProduct> builder)
    {
        builder.ToTable("IntegratorProducts");
        builder.HasKey(link => link.Id);
        builder.Property(link => link.CreatedAtUtc).IsRequired();
        builder.HasIndex(link => new { link.IntegratorId, link.ProductId }).IsUnique();
        builder.HasIndex(link => link.ProductId);
    }
}

/// <summary>EF mapping of <see cref="PartnerConsultant"/>.</summary>
public sealed class PartnerConsultantConfiguration : IEntityTypeConfiguration<PartnerConsultant>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PartnerConsultant> builder)
    {
        builder.ToTable("PartnerConsultants");
        builder.HasKey(partner => partner.Id);
        builder.Property(partner => partner.Name).HasMaxLength(PartnerConsultant.NameMaxLength).IsRequired();
        builder.Property(partner => partner.Company).HasMaxLength(PartnerConsultant.CompanyMaxLength).IsRequired();
        builder.Property(partner => partner.Region).HasMaxLength(PartnerConsultant.RegionMaxLength).IsRequired();
        builder.Property(partner => partner.Code).HasMaxLength(PartnerConsultant.CodeMaxLength).IsRequired();
        builder.Property(partner => partner.Percent).IsRequired();
        builder.Property(partner => partner.CreatedAtUtc).IsRequired();
        builder.HasIndex(partner => partner.Code).IsUnique();
    }
}

/// <summary>EF mapping of <see cref="PartnerClick"/>.</summary>
public sealed class PartnerClickConfiguration : IEntityTypeConfiguration<PartnerClick>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PartnerClick> builder)
    {
        builder.ToTable("PartnerClicks");
        builder.HasKey(click => click.Id);
        builder.Property(click => click.Code).HasMaxLength(PartnerConsultant.CodeMaxLength).IsRequired();
        builder.Property(click => click.Source).HasMaxLength(200).IsRequired();
        builder.Property(click => click.CreatedAtUtc).IsRequired();
        builder.HasIndex(click => click.PartnerId);
    }
}

/// <summary>EF mapping of <see cref="PartnerDeal"/>.</summary>
public sealed class PartnerDealConfiguration : IEntityTypeConfiguration<PartnerDeal>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PartnerDeal> builder)
    {
        builder.ToTable("PartnerDeals");
        builder.HasKey(deal => deal.Id);
        builder.Property(deal => deal.AmountKopecks).IsRequired();
        builder.Property(deal => deal.Description).HasMaxLength(PartnerDeal.DescriptionMaxLength).IsRequired();
        builder.Property(deal => deal.CreatedAtUtc).IsRequired();
        builder.HasIndex(deal => deal.PartnerId);
    }
}
