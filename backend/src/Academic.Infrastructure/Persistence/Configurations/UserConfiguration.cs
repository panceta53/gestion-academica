using Academic.Domain.Users;
using Academic.Domain.Teachers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Academic.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    private const string Administrator = "Administrador";
    private const string Professor = "Profesor";

    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Usuario", table =>
        {
            table.HasCheckConstraint(
                "ck_Usuario_rol",
                $"\"rol\" IN ('{Administrator}', '{Professor}') AND (\"rol\" = '{Professor}') = (\"idProfesor\" IS NOT NULL)");
            table.HasCheckConstraint("ck_Usuario_correo", "\"correo\" = lower(\"correo\")");
        });

        builder.HasKey(user => user.Id).HasName("pk_Usuario");
        builder.Property(user => user.Id).HasColumnName("id");
        builder.Property(user => user.Email).HasColumnName("correo").HasMaxLength(254);
        builder.Property(user => user.PasswordHash).HasColumnName("contrasenaHash").HasMaxLength(100);
        builder.Property(user => user.Role).HasColumnName("rol").HasMaxLength(20).HasConversion(
            role => role == UserRole.Administrator ? Administrator : Professor,
            stored => stored == Administrator ? UserRole.Administrator : UserRole.Teacher);
        builder.Property(user => user.TeacherId).HasColumnName("idProfesor");
        builder.Property(user => user.IsActive).HasColumnName("activo").HasDefaultValue(true).HasSentinel(true);

        builder.HasOne<Teacher>().WithMany()
            .HasForeignKey(user => user.TeacherId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_Usuario_Profesor");

        builder.HasIndex(user => user.Email).IsUnique().HasDatabaseName("ux_Usuario_correo");
        builder.HasIndex(user => user.TeacherId).IsUnique().HasDatabaseName("ux_Usuario_idProfesor");
    }
}
