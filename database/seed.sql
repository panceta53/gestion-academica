-- Demo data for an empty database. A database that already has data is left untouched,
-- so running it again is safe. Demo password for every account: Demo1234

-- The file is UTF-8. Without this, psql assumes the operating system encoding.
SET client_encoding = 'UTF8';

DO $seed$
BEGIN
    IF EXISTS (SELECT 1 FROM "Estudiante")
        OR EXISTS (SELECT 1 FROM "Profesor")
        OR EXISTS (SELECT 1 FROM "Nota")
        OR EXISTS (SELECT 1 FROM "Usuario") THEN
        RAISE NOTICE 'The database already has data: the demo data was not loaded.';
        RETURN;
    END IF;

    INSERT INTO "Estudiante" (id, nombre) VALUES
        (1, 'Carlos Ruiz'),
        (2, 'María Peña'),
        (3, 'Pedro Díaz'),
        (4, 'Laura Gómez'),
        (5, 'Andrés Muñoz'),
        (6, 'Sofía Cárdenas'),
        (7, 'Julián Rojas'),
        (8, 'Valentina Ríos'),
        (9, 'Camilo Ortiz'),
        (10, 'Daniela Suárez'),
        (11, 'Santiago Mejía'),
        (12, 'Isabella Vargas'),
        (13, 'Mateo Castaño'),
        (14, 'Gabriela Núñez'),
        (15, 'Sebastián Pérez'),
        (16, 'Mariana López'),
        (17, 'Nicolás Herrera'),
        (18, 'Juliana Jiménez'),
        (19, 'Felipe Álvarez'),
        (20, 'Sara Quiñones'),
        (21, 'David Ramírez'),
        (22, 'Natalia Beltrán'),
        (23, 'Tomás Guzmán'),
        (24, 'Paula Londoño'),
        (25, 'Samuel Castro'),
        (26, 'Catalina Ibáñez'),
        (27, 'Esteban Salazar'),
        (28, 'Luciana Peñaranda'),
        (29, 'Martín Córdoba'),
        (30, 'Ana María Zúñiga');

    INSERT INTO "Profesor" (id, nombre) VALUES
        (1, 'Ana Torres'),
        (2, 'Luis Mora');

    INSERT INTO "Nota" (nombre, "idProfesor", "idEstudiante", valor)
    SELECT evaluation.name,
           evaluation.teacher,
           student.id,
           ((student.id * 37 + evaluation.position * 53) % 351 + 150) / 100.0
    FROM "Estudiante" AS student
    CROSS JOIN (VALUES
        (1, 'Parcial 1', 1),
        (2, 'Parcial 2', 1),
        (3, 'Taller práctico', 2),
        (4, 'Examen final', 2)
    ) AS evaluation(position, name, teacher);

    INSERT INTO "Usuario" (correo, "contrasenaHash", rol, "idProfesor") VALUES
        ('admin@colegio.edu.co', '$2b$12$IaagFcDZy5aWYbyvYa7JN.XyD.r9C6N.rpgEAb9031JlUXfYyL8CG', 'Administrador', NULL),
        ('ana@colegio.edu.co', '$2b$12$hLWI3.lpvuiCKzvL4Izf7OFbrWayQ2.y/tneu.XsT295u04kpzkz.', 'Profesor', 1),
        ('luis@colegio.edu.co', '$2b$12$RpDSD6AAIE1LkRS8NFu8sepbeQrfHwl4wnP5KkXl7BlZw.wSGairS', 'Profesor', 2);

    -- Explicit ids above do not advance the identity sequences.
    PERFORM setval(pg_get_serial_sequence('"Estudiante"', 'id'), (SELECT max(id) FROM "Estudiante"));
    PERFORM setval(pg_get_serial_sequence('"Profesor"', 'id'), (SELECT max(id) FROM "Profesor"));
END
$seed$;
