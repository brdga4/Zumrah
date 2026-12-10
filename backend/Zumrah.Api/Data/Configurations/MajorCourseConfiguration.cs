using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Zumrah.Api.Models;

namespace Zumrah.Api.Data.Configurations;

public class MajorCourseConfiguration : IEntityTypeConfiguration<MajorCourse>
{
    public void Configure(EntityTypeBuilder<MajorCourse> builder)
    {
        builder.ToTable("major_course");

        builder.HasKey(mc => mc.MajorCourseId);

        builder.Property(mc => mc.UniversityId)
            .HasColumnName("university_id")
            .HasColumnType("char(36)");

        builder.Property(mc => mc.MajorCourseId)
            .HasColumnName("major_course_id")
            .HasColumnType("char(36)");

        builder.Property(mc => mc.MajorId)
            .HasColumnName("major_id")
            .HasColumnType("char(36)")
            .IsRequired();

        builder.Property(mc => mc.CourseId)
            .HasColumnName("course_id")
            .HasColumnType("char(36)")
            .IsRequired();

        builder.Property(mc => mc.AddedByAdminId)
            .HasColumnName("added_by_admin_id")
            .HasColumnType("char(36)");

        builder.Property(mc => mc.AddedAt)
            .HasColumnName("added_at")
            .HasColumnType("datetime")
            .IsRequired();

        builder.HasIndex(mc => new
        {
            mc.MajorId,
            mc.CourseId
        }).IsUnique();

        builder.HasOne<Major>()
            .WithMany()
            .HasPrincipalKey(owner => new { owner.UniversityId, owner.MajorId })
            .HasForeignKey(mc => new { mc.UniversityId, mc.MajorId })
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(mc => mc.Course)
            .WithMany()
            .HasPrincipalKey(owner => new { owner.UniversityId, owner.CourseId })
            .HasForeignKey(mc => new { mc.UniversityId, mc.CourseId })
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Admin>()
            .WithMany()
            .HasForeignKey(mc => mc.AddedByAdminId)
            .OnDelete(DeleteBehavior.ClientNoAction);
    }
}
