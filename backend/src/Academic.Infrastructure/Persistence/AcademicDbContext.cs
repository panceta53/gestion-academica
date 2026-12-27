using Academic.Domain.Grades;
using Academic.Domain.Students;
using Academic.Domain.Teachers;
using Academic.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Academic.Infrastructure.Persistence;

public sealed class AcademicDbContext(DbContextOptions<AcademicDbContext> options) : DbContext(options)
{
    public DbSet<Student> Students => Set<Student>();

    public DbSet<Teacher> Teachers => Set<Teacher>();

    public DbSet<Grade> Grades => Set<Grade>();

    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AcademicDbContext).Assembly);
}
