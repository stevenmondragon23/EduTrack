using EduTrack.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EduTrack.Data;

public class EduTrackDbContext : IdentityDbContext<ApplicationUser>
{
    public EduTrackDbContext(
        DbContextOptions<EduTrackDbContext> options)
        : base(options)
    {
    }

    public DbSet<AcademicTeacher> Teachers => Set<AcademicTeacher>();
    public DbSet<AcademicSubject> Subjects => Set<AcademicSubject>();
    public DbSet<AcademicStudent> Students => Set<AcademicStudent>();
    public DbSet<AcademicEnrollment> Enrollments => Set<AcademicEnrollment>();
    public DbSet<AcademicActivity> Activities => Set<AcademicActivity>();
    public DbSet<AcademicGrade> Grades => Set<AcademicGrade>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AcademicTeacher>(entity =>
        {
            entity.Property(x => x.Name).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(256).IsRequired();
            entity.Property(x => x.Specialty).HasMaxLength(150);

            entity.HasIndex(x => x.Email).IsUnique();
            entity.HasIndex(x => x.UserId).IsUnique();
        });

        builder.Entity<AcademicStudent>(entity =>
        {
            entity.Property(x => x.Name).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(256).IsRequired();
            entity.Property(x => x.Section).HasMaxLength(100).IsRequired();

            entity.HasIndex(x => x.Email).IsUnique();
            entity.HasIndex(x => x.UserId).IsUnique();
        });

        builder.Entity<AcademicSubject>(entity =>
        {
            entity.Property(x => x.Code).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(150).IsRequired();

            entity.Property(x => x.HomeworkWeight).HasPrecision(5, 2);
            entity.Property(x => x.ExamWeight).HasPrecision(5, 2);

            entity.HasIndex(x => x.Code).IsUnique();

            entity.HasOne(x => x.Teacher)
                .WithMany()
                .HasForeignKey(x => x.TeacherId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<AcademicEnrollment>(entity =>
        {
            entity.HasIndex(x => new { x.StudentId, x.SubjectId })
                .IsUnique();

            entity.HasOne(x => x.Student)
                .WithMany()
                .HasForeignKey(x => x.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Subject)
                .WithMany()
                .HasForeignKey(x => x.SubjectId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AcademicActivity>(entity =>
        {
            entity.Property(x => x.Title).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Area).HasMaxLength(30).IsRequired();
            entity.Property(x => x.MaxScore).HasPrecision(10, 2);

            entity.HasOne(x => x.Subject)
                .WithMany()
                .HasForeignKey(x => x.SubjectId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AcademicGrade>(entity =>
        {
            entity.HasKey(x => new { x.ActivityId, x.StudentId });

            entity.Property(x => x.Score).HasPrecision(10, 2);

            entity.HasOne(x => x.Activity)
                .WithMany()
                .HasForeignKey(x => x.ActivityId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Student)
                .WithMany()
                .HasForeignKey(x => x.StudentId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
