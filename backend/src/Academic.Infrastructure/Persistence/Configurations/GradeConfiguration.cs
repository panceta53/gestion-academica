using Academic.Domain.Grades;
using Academic.Domain.Students;
using Academic.Domain.Teachers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Academic.Infrastructure.Persistence.Configurations;

internal sealed class GradeConfiguration : IEntityTypeConfiguration<Grade>
{
    // The unique index is written by hand in the migration: EF cannot express lower(nombre).
    public const string UniqueName = "ux_Nota_estudiante_profesor_nombre";
    public const string StudentForeignKey = "fk_Nota_Estudiante";
    public const string TeacherForeignKey = "fk_Nota_Profesor";

    public void Configure(EntityTypeBuilder<Grade> builder)
    {
        builder.ToTable("Nota", table => table.HasCheckConstraint(
            "ck_Nota_valor",
            FormattableString.Invariant($"\"valor\" BETWEEN {Grade.MinimumValue} AND {Grade.MaximumValue}")));

        builder.HasKey(grade => grade.Id).HasName("pk_Nota");
        builder.Property(grade => grade.Id).HasColumnName("id");
        builder.Property(grade => grade.Name).HasColumnName("nombre").HasMaxLength(Grade.MaximumNameLength);
        builder.Property(grade => grade.TeacherId).HasColumnName("idProfesor");
        builder.Property(grade => grade.StudentId).HasColumnName("idEstudiante");
        builder.Property(grade => grade.Value).HasColumnName("valor").HasPrecision(3, 2);

        builder.HasOne<Teacher>().WithMany()
            .HasForeignKey(grade => grade.TeacherId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName(TeacherForeignKey);
        builder.HasOne<Student>().WithMany()
            .HasForeignKey(grade => grade.StudentId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName(StudentForeignKey);

        builder.HasIndex(grade => grade.TeacherId).HasDatabaseName("ix_Nota_idProfesor");
        builder.HasIndex(grade => grade.StudentId).HasDatabaseName("ix_Nota_idEstudiante");
    }
}
