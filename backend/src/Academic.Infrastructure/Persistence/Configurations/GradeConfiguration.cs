using Academic.Domain.Grades;
using Academic.Domain.Students;
using Academic.Domain.Teachers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Academic.Infrastructure.Persistence.Configurations;

internal sealed class GradeConfiguration : IEntityTypeConfiguration<Grade>
{
    public void Configure(EntityTypeBuilder<Grade> builder)
    {
        builder.ToTable("Nota", table => table.HasCheckConstraint(
            "ck_Nota_valor",
            FormattableString.Invariant($"\"valor\" BETWEEN {Grade.MinimumValue} AND {Grade.MaximumValue}")));

        builder.HasKey(grade => grade.Id).HasName("pk_Nota");
        builder.Property(grade => grade.Id).HasColumnName("id");
        builder.Property(grade => grade.Name).HasColumnName("nombre").HasMaxLength(100);
        builder.Property(grade => grade.TeacherId).HasColumnName("idProfesor");
        builder.Property(grade => grade.StudentId).HasColumnName("idEstudiante");
        builder.Property(grade => grade.Value).HasColumnName("valor").HasPrecision(3, 2);

        builder.HasOne<Teacher>().WithMany()
            .HasForeignKey(grade => grade.TeacherId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_Nota_Profesor");
        builder.HasOne<Student>().WithMany()
            .HasForeignKey(grade => grade.StudentId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_Nota_Estudiante");

        builder.HasIndex(grade => grade.TeacherId).HasDatabaseName("ix_Nota_idProfesor");
        builder.HasIndex(grade => grade.StudentId).HasDatabaseName("ix_Nota_idEstudiante");
    }
}
