using Microsoft.EntityFrameworkCore;
using Zumrah.Api.Models;

namespace Zumrah.Api.Data;

public class ZumrahDbContext : DbContext
{
    public ZumrahDbContext(DbContextOptions<ZumrahDbContext> options) : base(options)
    {
    }

    // Set once by authentication, or narrowed by a Super Admin's explicit selection.
    public Guid? UniversityScope { get; internal set; }

    public DbSet<University> Universities => Set<University>();
    public DbSet<UniversityEmailDomain> UniversityEmailDomains => Set<UniversityEmailDomain>();

    public DbSet<Admin> Admins => Set<Admin>();
    public DbSet<College> Colleges => Set<College>();
    public DbSet<Major> Majors => Set<Major>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<MajorCourse> MajorCourses => Set<MajorCourse>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<PendingRegistration> PendingRegistrations => Set<PendingRegistration>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<ChatRoom> ChatRooms => Set<ChatRoom>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<CourseFile> CourseFiles => Set<CourseFile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(ZumrahDbContext).Assembly
        );

        Scope<College>(modelBuilder);
        Scope<Major>(modelBuilder);
        Scope<Course>(modelBuilder);
        Scope<MajorCourse>(modelBuilder);
        Scope<Student>(modelBuilder);
        Scope<PendingRegistration>(modelBuilder);
        Scope<Enrollment>(modelBuilder);
        Scope<ChatRoom>(modelBuilder);
        Scope<Message>(modelBuilder);
        Scope<CourseFile>(modelBuilder);
        Scope<Report>(modelBuilder);
    }

    private void Scope<TEntity>(ModelBuilder modelBuilder) where TEntity : class, IUniversityOwned
    {
        modelBuilder.Entity<TEntity>().HasQueryFilter(entity =>
            UniversityScope == null || EF.Property<Guid>(entity, nameof(IUniversityOwned.UniversityId)) == UniversityScope);
    }
}
