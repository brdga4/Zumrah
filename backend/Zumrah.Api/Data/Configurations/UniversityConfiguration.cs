using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Zumrah.Api.Models;

namespace Zumrah.Api.Data.Configurations;

public class UniversityConfiguration : IEntityTypeConfiguration<University>
{
    public void Configure(EntityTypeBuilder<University> builder)
    {
        builder.ToTable("university");
        builder.HasKey(university => university.UniversityId);
        builder.Property(university => university.UniversityId).HasColumnName("university_id").HasColumnType("char(36)");
        builder.Property(university => university.UniversityName).HasColumnName("university_name").HasMaxLength(200);
        builder.Property(university => university.UniversityNameEn).HasColumnName("university_name_en").HasMaxLength(200);
        builder.Property(university => university.UniversityCode).HasColumnName("university_code").HasMaxLength(30);
        builder.Property(university => university.LogoUrl).HasColumnName("logo_url").HasMaxLength(500);
        builder.Property(university => university.IsActive).HasColumnName("is_active");
        builder.Property(university => university.CreatedAt).HasColumnName("created_at").HasColumnType("datetime");
        builder.Property(university => university.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime");
        builder.HasIndex(university => university.UniversityCode).IsUnique();

        builder.HasMany(university => university.EmailDomains)
            .WithOne().HasForeignKey(domain => domain.UniversityId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class UniversityEmailDomainConfiguration : IEntityTypeConfiguration<UniversityEmailDomain>
{
    public void Configure(EntityTypeBuilder<UniversityEmailDomain> builder)
    {
        builder.ToTable("university_email_domain");
        builder.HasKey(domain => domain.Domain);
        builder.Property(domain => domain.Domain).HasColumnName("domain").HasMaxLength(253);
        builder.Property(domain => domain.UniversityId).HasColumnName("university_id").HasColumnType("char(36)");
    }
}
