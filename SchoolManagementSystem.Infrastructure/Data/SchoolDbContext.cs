using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Domain.Common;
using SchoolManagementSystem.Domain.Entities;

namespace SchoolManagementSystem.Infrastructure.Data
{
    public class SchoolDbContext : IdentityDbContext<AppUser>
    {
        public SchoolDbContext(DbContextOptions<SchoolDbContext> options)
            : base(options)
        {
        }

        // ========= DbSets =========
        public DbSet<Student> Students => Set<Student>();
        public DbSet<Teacher> Teachers => Set<Teacher>();
        public DbSet<Parent> Parents => Set<Parent>();
        public DbSet<StudentParent> StudentParents => Set<StudentParent>();
        public DbSet<Enrollment> Enrollments => Set<Enrollment>();
        public DbSet<Course> Courses => Set<Course>();
        public DbSet<Grade> Grades => Set<Grade>();
        public DbSet<Attendance> AttendanceRecords => Set<Attendance>();

        // ========= Audit stamping =========
        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            ApplyAuditInfo();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
            => SaveChangesAsync(true, cancellationToken);

        public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            ApplyAuditInfo();
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        private void ApplyAuditInfo()
        {
            var now = DateTime.UtcNow;

            foreach (var entry in ChangeTracker.Entries<BaseEntity>())
            {
                if (entry.State == EntityState.Added)
                {
                    if (entry.Entity.CreatedAtUtc == default)
                        entry.Entity.CreatedAtUtc = now;
                }
                else if (entry.State == EntityState.Modified)
                {
                    entry.Entity.UpdatedAtUtc = now;
                    entry.Property(p => p.CreatedAtUtc).IsModified = false;
                }
            }
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // ================= Identity table names (optional) =================
            builder.Entity<AppUser>().ToTable("Users");
            builder.Entity<IdentityRole>().ToTable("Roles");
            builder.Entity<IdentityUserRole<string>>().ToTable("UserRoles");
            builder.Entity<IdentityUserClaim<string>>().ToTable("UserClaims");
            builder.Entity<IdentityUserLogin<string>>().ToTable("UserLogins");
            builder.Entity<IdentityRoleClaim<string>>().ToTable("RoleClaims");
            builder.Entity<IdentityUserToken<string>>().ToTable("UserTokens");

            // ================= AppUser optional links (SET NULL on delete) =================
            builder.Entity<Student>(e =>
            {
                e.HasOne(s => s.AppUser)
                 .WithMany()
                 .HasForeignKey(s => s.AppUserId)
                 .OnDelete(DeleteBehavior.SetNull);

                // Email column hygiene + filtered unique index (allows multiple NULLs)
                e.Property(s => s.Email).HasMaxLength(256);
                e.HasIndex(s => s.Email).IsUnique().HasFilter("[Email] IS NOT NULL");
            });

            builder.Entity<Teacher>(e =>
            {
                e.HasOne(t => t.AppUser)
                 .WithMany()
                 .HasForeignKey(t => t.AppUserId)
                 .OnDelete(DeleteBehavior.SetNull);

                e.Property(t => t.Email).HasMaxLength(256);
                e.HasIndex(t => t.Email).IsUnique().HasFilter("[Email] IS NOT NULL");
            });

            builder.Entity<Parent>(e =>
            {
                e.HasOne(p => p.AppUser)
                 .WithMany()
                 .HasForeignKey(p => p.AppUserId)
                 .OnDelete(DeleteBehavior.SetNull);

                e.Property(p => p.Email).HasMaxLength(256);
                e.HasIndex(p => p.Email).IsUnique().HasFilter("[Email] IS NOT NULL");
            });

            // ================= Student ↔ Parent (Many-to-Many via StudentParent) =================
            builder.Entity<StudentParent>(entity =>
            {
                entity.HasKey(sp => new { sp.StudentId, sp.ParentId });

                entity.HasOne(sp => sp.Student)
                      .WithMany(s => s.StudentParents)
                      .HasForeignKey(sp => sp.StudentId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(sp => sp.Parent)
                      .WithMany(p => p.StudentParents)
                      .HasForeignKey(sp => sp.ParentId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // ================= Course =================
            builder.Entity<Course>(e =>
            {
                // Teacher (nullable) with SetNull on delete
                e.HasOne(c => c.Teacher)
                 .WithMany(t => t.Courses)
                 .HasForeignKey(c => c.TeacherId)
                 .OnDelete(DeleteBehavior.SetNull);

                // Title hygiene
                e.Property(c => c.Title)
                 .IsRequired()
                 .HasMaxLength(150);

                // Optional default credit hours; and range check 1..10 via check constraint
                e.Property(c => c.CreditHours).HasDefaultValue(3);
                e.ToTable(t => t.HasCheckConstraint("CK_Course_CreditHours_Range", "[CreditHours] BETWEEN 1 AND 10"));

                // Helpful index for queries by teacher
                e.HasIndex(c => c.TeacherId);
            });

            // ================= Enrollment (Many-to-Many Student↔Course) =================
            builder.Entity<Enrollment>(entity =>
            {
                entity.HasKey(e => new { e.StudentId, e.CourseId });

                entity.Property(e => e.EnrolledAtUtc)
                      .HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(e => e.Student)
                      .WithMany(s => s.Enrollments)
                      .HasForeignKey(e => e.StudentId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Course)
                      .WithMany(c => c.Enrollments)
                      .HasForeignKey(e => e.CourseId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(e => new { e.StudentId, e.CourseId });
            });

            // ================= Grade =================
            builder.Entity<Grade>(entity =>
            {
                entity.HasOne(g => g.Student)
                      .WithMany(s => s.Grades)
                      .HasForeignKey(g => g.StudentId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(g => g.Course)
                      .WithMany(c => c.Grades)
                      .HasForeignKey(g => g.CourseId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.Property(g => g.Value).HasPrecision(5, 2);
                entity.Property(g => g.AwardedAtUtc).HasDefaultValueSql("GETUTCDATE()");
                entity.Property(g => g.Comment).HasMaxLength(200);

                entity.HasIndex(g => new { g.StudentId, g.CourseId, g.AwardedAtUtc });
            });

            // ================= Attendance =================
            builder.Entity<Attendance>(entity =>
            {
                entity.HasOne(a => a.Student)
                      .WithMany(s => s.AttendanceRecords)
                      .HasForeignKey(a => a.StudentId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(a => a.Course)
                      .WithMany(c => c.AttendanceRecords)
                      .HasForeignKey(a => a.CourseId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.Property(a => a.DateUtc).HasDefaultValueSql("GETUTCDATE()");
                entity.Property(a => a.Status).HasMaxLength(16);

                // Optional: enforce known statuses (SQL Server CHECK)
                entity.ToTable(t => t.HasCheckConstraint(
                    "CK_Attendance_Status",
                    "[Status] IN ('Present','Absent','Late')"));

                entity.HasIndex(a => new { a.StudentId, a.CourseId, a.DateUtc });
            });

            // ================= BaseEntity defaults (CreatedAtUtc) =================
            builder.Model.GetEntityTypes()
                .Where(t => typeof(BaseEntity).IsAssignableFrom(t.ClrType))
                .ToList()
                .ForEach(et =>
                {
                    var createdProp = et.FindProperty(nameof(BaseEntity.CreatedAtUtc));
                    if (createdProp is not null)
                    {
                        createdProp.SetDefaultValueSql("GETUTCDATE()");
                    }
                });
        }
    }
}
