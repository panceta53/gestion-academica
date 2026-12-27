using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Academic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Estudiante",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_Estudiante", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "Profesor",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_Profesor", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "Nota",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    idProfesor = table.Column<int>(type: "integer", nullable: false),
                    idEstudiante = table.Column<int>(type: "integer", nullable: false),
                    valor = table.Column<decimal>(type: "numeric(3,2)", precision: 3, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_Nota", x => x.id);
                    table.CheckConstraint("ck_Nota_valor", "\"valor\" BETWEEN 0 AND 5");
                    table.ForeignKey(
                        name: "fk_Nota_Estudiante",
                        column: x => x.idEstudiante,
                        principalTable: "Estudiante",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_Nota_Profesor",
                        column: x => x.idProfesor,
                        principalTable: "Profesor",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Usuario",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    correo = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    contrasenaHash = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    rol = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    idProfesor = table.Column<int>(type: "integer", nullable: true),
                    activo = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_Usuario", x => x.id);
                    table.CheckConstraint("ck_Usuario_correo", "\"correo\" = lower(\"correo\")");
                    table.CheckConstraint("ck_Usuario_rol", "\"rol\" IN ('Administrador', 'Profesor') AND (\"rol\" = 'Profesor') = (\"idProfesor\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "fk_Usuario_Profesor",
                        column: x => x.idProfesor,
                        principalTable: "Profesor",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_Nota_idEstudiante",
                table: "Nota",
                column: "idEstudiante");

            migrationBuilder.CreateIndex(
                name: "ix_Nota_idProfesor",
                table: "Nota",
                column: "idProfesor");

            migrationBuilder.CreateIndex(
                name: "ux_Usuario_correo",
                table: "Usuario",
                column: "correo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_Usuario_idProfesor",
                table: "Usuario",
                column: "idProfesor",
                unique: true);

            // EF Core cannot express an index over lower(nombre), so it is declared here.
            migrationBuilder.Sql(
                """CREATE UNIQUE INDEX "ux_Nota_estudiante_profesor_nombre" ON "Nota" ("idEstudiante", "idProfesor", lower(nombre));""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Nota");

            migrationBuilder.DropTable(
                name: "Usuario");

            migrationBuilder.DropTable(
                name: "Estudiante");

            migrationBuilder.DropTable(
                name: "Profesor");
        }
    }
}
