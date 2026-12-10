using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Zumrah.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUniversityIsolation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // MySQL can commit DDL independently. Detect partial upgrades and inconsistent
            // legacy data before making any persistent schema or data changes.
            migrationBuilder.Sql("DROP TEMPORARY TABLE IF EXISTS zumrah_upgrade_guard;");
            migrationBuilder.Sql("CREATE TEMPORARY TABLE zumrah_upgrade_guard (problem VARCHAR(110) PRIMARY KEY);");
            string[] guardedTables =
            [
                "admin", "college", "major", "course", "major_course", "student",
                "pending_registration", "enrollment", "chat_room", "message", "course_file", "report"
            ];
            string guardedTableNames = string.Join(", ", guardedTables.Select(table => $"'{table}'"));

            GuardUpgrade(migrationBuilder, "expected legacy migration history",
                """
                (SELECT COUNT(*) FROM `__EFMigrationsHistory` WHERE MigrationId IN (
                    '20261017205127_InitialCreate',
                    '20261018213159_StudentPasswordAuthentication',
                    '20261019210924_AddPendingRegistrationAndRestrictDeletes')) <> 3
                """);
            GuardUpgrade(migrationBuilder, "partial upgrade or conflicting university schema",
                $"""
                EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = DATABASE()
                    AND TABLE_NAME IN ('university', 'university_email_domain'))
                OR EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = DATABASE()
                    AND TABLE_NAME IN ({guardedTableNames}) AND COLUMN_NAME IN ('university_id', 'is_super_admin'))
                """);
            GuardUpgrade(migrationBuilder, "legacy table or utf8mb4 collation does not match",
                $"""
                (SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = DATABASE()
                    AND TABLE_NAME IN ({guardedTableNames})
                    AND TABLE_COLLATION = @@default_collation_for_utf8mb4) <> {guardedTables.Length}
                """);
            GuardUpgrade(migrationBuilder, "foreign key checks must be enabled",
                "@@SESSION.foreign_key_checks <> 1");

            (string Table, string Owner, string ForeignKey, string OwnerKey)[] legacyRelations =
            [
                ("major", "college", "college_id", "college_id"),
                ("major_course", "major", "major_id", "major_id"),
                ("major_course", "course", "course_id", "course_id"),
                ("student", "major", "major_id", "major_id"),
                ("pending_registration", "major", "major_id", "major_id"),
                ("enrollment", "student", "student_id", "student_id"),
                ("enrollment", "course", "course_id", "course_id"),
                ("chat_room", "major", "major_id", "major_id"),
                ("chat_room", "course", "course_id", "course_id"),
                ("message", "chat_room", "chat_room_id", "chat_room_id"),
                ("message", "student", "student_id", "student_id"),
                ("course_file", "course", "course_id", "course_id"),
                ("course_file", "student", "uploaded_by_student_id", "student_id"),
                ("report", "message", "message_id", "message_id"),
                ("report", "student", "student_id", "student_id")
            ];
            foreach (var (table, owner, foreignKey, ownerKey) in legacyRelations)
            {
                GuardUpgrade(migrationBuilder, $"orphan {table}.{foreignKey}",
                    $"""
                    EXISTS (SELECT 1 FROM `{table}` AS dependent
                        LEFT JOIN `{owner}` AS parent ON dependent.`{foreignKey}` = parent.`{ownerKey}`
                        WHERE dependent.`{foreignKey}` IS NOT NULL AND parent.`{ownerKey}` IS NULL)
                    """);
            }

            migrationBuilder.Sql("DROP TEMPORARY TABLE zumrah_upgrade_guard;");

            migrationBuilder.AddColumn<Guid>(
                name: "university_id",
                table: "student",
                type: "char(36)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "university_id",
                table: "report",
                type: "char(36)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "university_id",
                table: "pending_registration",
                type: "char(36)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "university_id",
                table: "message",
                type: "char(36)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "university_id",
                table: "major_course",
                type: "char(36)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "university_id",
                table: "major",
                type: "char(36)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "university_id",
                table: "enrollment",
                type: "char(36)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "university_id",
                table: "course_file",
                type: "char(36)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "university_id",
                table: "course",
                type: "char(36)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "university_id",
                table: "college",
                type: "char(36)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "university_id",
                table: "chat_room",
                type: "char(36)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_super_admin",
                table: "admin",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "university_id",
                table: "admin",
                type: "char(36)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "university",
                columns: table => new
                {
                    university_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    university_name = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    university_name_en = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    university_code = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false),
                    logo_url = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    is_active = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime", nullable: false),
                    updated_at = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_university", x => x.university_id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "university_email_domain",
                columns: table => new
                {
                    domain = table.Column<string>(type: "varchar(253)", maxLength: 253, nullable: false),
                    university_id = table.Column<Guid>(type: "char(36)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_university_email_domain", x => x.domain);
                    table.ForeignKey(
                        name: "FK_university_email_domain_university_university_id",
                        column: x => x.university_id,
                        principalTable: "university",
                        principalColumn: "university_id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            // This migration follows the single-university KSU deployment.
            // Keep all original keys and attach existing rows to its new university record.
            migrationBuilder.Sql("""
                INSERT INTO university
                    (university_id, university_name, university_name_en, university_code, is_active, created_at)
                VALUES ('e2c29665-7fa8-4cc7-94a8-2c86d5786d68', 'جامعة الملك سعود',
                    'King Saud University', 'KSU', 1, UTC_TIMESTAMP());
                """);
            migrationBuilder.Sql("""
                INSERT INTO university_email_domain (domain, university_id)
                VALUES ('student.ksu.edu.sa', 'e2c29665-7fa8-4cc7-94a8-2c86d5786d68');
                """);

            string[] ownedTables =
            [
                "college", "major", "course", "major_course", "student", "pending_registration",
                "enrollment", "chat_room", "message", "course_file", "report"
            ];
            foreach (var table in ownedTables.Append("admin"))
            {
                migrationBuilder.Sql(
                    $"UPDATE `{table}` SET university_id = 'e2c29665-7fa8-4cc7-94a8-2c86d5786d68';");
            }

            foreach (var table in ownedTables)
            {
                migrationBuilder.AlterColumn<Guid>(
                    name: "university_id",
                    table: table,
                    type: "char(36)",
                    nullable: false,
                    oldClrType: typeof(Guid),
                    oldType: "char(36)",
                    oldNullable: true);
            }

            migrationBuilder.DropForeignKey(
                name: "FK_chat_room_course_course_id",
                table: "chat_room");

            migrationBuilder.DropForeignKey(
                name: "FK_chat_room_major_major_id",
                table: "chat_room");

            migrationBuilder.DropForeignKey(
                name: "FK_course_file_course_course_id",
                table: "course_file");

            migrationBuilder.DropForeignKey(
                name: "FK_course_file_student_uploaded_by_student_id",
                table: "course_file");

            migrationBuilder.DropForeignKey(
                name: "FK_enrollment_course_course_id",
                table: "enrollment");

            migrationBuilder.DropForeignKey(
                name: "FK_enrollment_student_student_id",
                table: "enrollment");

            migrationBuilder.DropForeignKey(
                name: "FK_major_college_college_id",
                table: "major");

            migrationBuilder.DropForeignKey(
                name: "FK_major_course_course_course_id",
                table: "major_course");

            migrationBuilder.DropForeignKey(
                name: "FK_major_course_major_major_id",
                table: "major_course");

            migrationBuilder.DropForeignKey(
                name: "FK_message_chat_room_chat_room_id",
                table: "message");

            migrationBuilder.DropForeignKey(
                name: "FK_message_student_student_id",
                table: "message");

            migrationBuilder.DropForeignKey(
                name: "FK_pending_registration_major_major_id",
                table: "pending_registration");

            migrationBuilder.DropForeignKey(
                name: "FK_report_message_message_id",
                table: "report");

            migrationBuilder.DropForeignKey(
                name: "FK_report_student_student_id",
                table: "report");

            migrationBuilder.DropForeignKey(
                name: "FK_student_major_major_id",
                table: "student");

            migrationBuilder.DropIndex(
                name: "IX_student_major_id",
                table: "student");

            migrationBuilder.DropIndex(
                name: "IX_report_message_id",
                table: "report");

            migrationBuilder.DropIndex(
                name: "IX_pending_registration_major_id",
                table: "pending_registration");

            migrationBuilder.DropIndex(
                name: "IX_message_chat_room_id",
                table: "message");

            migrationBuilder.DropIndex(
                name: "IX_message_student_id",
                table: "message");

            migrationBuilder.DropIndex(
                name: "IX_major_course_course_id",
                table: "major_course");

            migrationBuilder.DropIndex(
                name: "IX_enrollment_course_id",
                table: "enrollment");

            migrationBuilder.DropIndex(
                name: "IX_course_file_course_id",
                table: "course_file");

            migrationBuilder.DropIndex(
                name: "IX_course_file_uploaded_by_student_id",
                table: "course_file");

            migrationBuilder.DropIndex(
                name: "IX_course_course_code",
                table: "course");

            migrationBuilder.DropIndex(
                name: "IX_college_college_name",
                table: "college");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_student_university_id_student_id",
                table: "student",
                columns: new[] { "university_id", "student_id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_message_university_id_message_id",
                table: "message",
                columns: new[] { "university_id", "message_id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_major_university_id_major_id",
                table: "major",
                columns: new[] { "university_id", "major_id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_course_university_id_course_id",
                table: "course",
                columns: new[] { "university_id", "course_id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_college_university_id_college_id",
                table: "college",
                columns: new[] { "university_id", "college_id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_chat_room_university_id_chat_room_id",
                table: "chat_room",
                columns: new[] { "university_id", "chat_room_id" });

            migrationBuilder.CreateIndex(
                name: "IX_student_university_id_major_id",
                table: "student",
                columns: new[] { "university_id", "major_id" });

            migrationBuilder.CreateIndex(
                name: "IX_report_university_id_message_id",
                table: "report",
                columns: new[] { "university_id", "message_id" });

            migrationBuilder.CreateIndex(
                name: "IX_report_university_id_student_id",
                table: "report",
                columns: new[] { "university_id", "student_id" });

            migrationBuilder.CreateIndex(
                name: "IX_pending_registration_university_id_major_id",
                table: "pending_registration",
                columns: new[] { "university_id", "major_id" });

            migrationBuilder.CreateIndex(
                name: "IX_message_university_id_chat_room_id",
                table: "message",
                columns: new[] { "university_id", "chat_room_id" });

            migrationBuilder.CreateIndex(
                name: "IX_message_university_id_student_id",
                table: "message",
                columns: new[] { "university_id", "student_id" });

            migrationBuilder.CreateIndex(
                name: "IX_major_course_university_id_course_id",
                table: "major_course",
                columns: new[] { "university_id", "course_id" });

            migrationBuilder.CreateIndex(
                name: "IX_major_course_university_id_major_id",
                table: "major_course",
                columns: new[] { "university_id", "major_id" });

            migrationBuilder.CreateIndex(
                name: "IX_major_university_id_college_id",
                table: "major",
                columns: new[] { "university_id", "college_id" });

            migrationBuilder.CreateIndex(
                name: "IX_enrollment_university_id_course_id",
                table: "enrollment",
                columns: new[] { "university_id", "course_id" });

            migrationBuilder.CreateIndex(
                name: "IX_enrollment_university_id_student_id",
                table: "enrollment",
                columns: new[] { "university_id", "student_id" });

            migrationBuilder.CreateIndex(
                name: "IX_course_file_university_id_course_id",
                table: "course_file",
                columns: new[] { "university_id", "course_id" });

            migrationBuilder.CreateIndex(
                name: "IX_course_file_university_id_uploaded_by_student_id",
                table: "course_file",
                columns: new[] { "university_id", "uploaded_by_student_id" });

            migrationBuilder.CreateIndex(
                name: "IX_course_university_id_course_code",
                table: "course",
                columns: new[] { "university_id", "course_code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_college_university_id_college_name",
                table: "college",
                columns: new[] { "university_id", "college_name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_chat_room_university_id_course_id",
                table: "chat_room",
                columns: new[] { "university_id", "course_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_chat_room_university_id_major_id",
                table: "chat_room",
                columns: new[] { "university_id", "major_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_admin_university_id",
                table: "admin",
                column: "university_id");

            migrationBuilder.AddCheckConstraint(
                name: "chk_admin_scope",
                table: "admin",
                sql: "(is_super_admin = 1 AND university_id IS NULL) OR (is_super_admin = 0 AND university_id IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_university_university_code",
                table: "university",
                column: "university_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_university_email_domain_university_id",
                table: "university_email_domain",
                column: "university_id");

            migrationBuilder.AddForeignKey(
                name: "FK_admin_university_university_id",
                table: "admin",
                column: "university_id",
                principalTable: "university",
                principalColumn: "university_id");

            migrationBuilder.AddForeignKey(
                name: "FK_chat_room_course_university_id_course_id",
                table: "chat_room",
                columns: new[] { "university_id", "course_id" },
                principalTable: "course",
                principalColumns: new[] { "university_id", "course_id" });

            migrationBuilder.AddForeignKey(
                name: "FK_chat_room_major_university_id_major_id",
                table: "chat_room",
                columns: new[] { "university_id", "major_id" },
                principalTable: "major",
                principalColumns: new[] { "university_id", "major_id" });

            migrationBuilder.AddForeignKey(
                name: "FK_college_university_university_id",
                table: "college",
                column: "university_id",
                principalTable: "university",
                principalColumn: "university_id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_course_university_university_id",
                table: "course",
                column: "university_id",
                principalTable: "university",
                principalColumn: "university_id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_course_file_course_university_id_course_id",
                table: "course_file",
                columns: new[] { "university_id", "course_id" },
                principalTable: "course",
                principalColumns: new[] { "university_id", "course_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_course_file_student_university_id_uploaded_by_student_id",
                table: "course_file",
                columns: new[] { "university_id", "uploaded_by_student_id" },
                principalTable: "student",
                principalColumns: new[] { "university_id", "student_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_enrollment_course_university_id_course_id",
                table: "enrollment",
                columns: new[] { "university_id", "course_id" },
                principalTable: "course",
                principalColumns: new[] { "university_id", "course_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_enrollment_student_university_id_student_id",
                table: "enrollment",
                columns: new[] { "university_id", "student_id" },
                principalTable: "student",
                principalColumns: new[] { "university_id", "student_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_major_college_university_id_college_id",
                table: "major",
                columns: new[] { "university_id", "college_id" },
                principalTable: "college",
                principalColumns: new[] { "university_id", "college_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_major_course_course_university_id_course_id",
                table: "major_course",
                columns: new[] { "university_id", "course_id" },
                principalTable: "course",
                principalColumns: new[] { "university_id", "course_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_major_course_major_university_id_major_id",
                table: "major_course",
                columns: new[] { "university_id", "major_id" },
                principalTable: "major",
                principalColumns: new[] { "university_id", "major_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_message_chat_room_university_id_chat_room_id",
                table: "message",
                columns: new[] { "university_id", "chat_room_id" },
                principalTable: "chat_room",
                principalColumns: new[] { "university_id", "chat_room_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_message_student_university_id_student_id",
                table: "message",
                columns: new[] { "university_id", "student_id" },
                principalTable: "student",
                principalColumns: new[] { "university_id", "student_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_pending_registration_major_university_id_major_id",
                table: "pending_registration",
                columns: new[] { "university_id", "major_id" },
                principalTable: "major",
                principalColumns: new[] { "university_id", "major_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_report_message_university_id_message_id",
                table: "report",
                columns: new[] { "university_id", "message_id" },
                principalTable: "message",
                principalColumns: new[] { "university_id", "message_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_report_student_university_id_student_id",
                table: "report",
                columns: new[] { "university_id", "student_id" },
                principalTable: "student",
                principalColumns: new[] { "university_id", "student_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_student_major_university_id_major_id",
                table: "student",
                columns: new[] { "university_id", "major_id" },
                principalTable: "major",
                principalColumns: new[] { "university_id", "major_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_student_university_university_id",
                table: "student",
                column: "university_id",
                principalTable: "university",
                principalColumn: "university_id",
                onDelete: ReferentialAction.Restrict);
        }

        private static void GuardUpgrade(MigrationBuilder migrationBuilder, string problem, string failedCheck)
        {
            // The label and query are migration constants. A duplicate key names the failed check.
            migrationBuilder.Sql($"INSERT INTO zumrah_upgrade_guard VALUES ('{problem}');");
            migrationBuilder.Sql($"INSERT INTO zumrah_upgrade_guard SELECT '{problem}' WHERE {failedCheck};");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Refuse lossy downgrades. Restore a pre-upgrade backup if the database has hosted
            // a second university, or if rolling back would convert a platform admin to a legacy admin.
            migrationBuilder.Sql("DROP TEMPORARY TABLE IF EXISTS zumrah_rollback_guard;");
            migrationBuilder.Sql("CREATE TEMPORARY TABLE zumrah_rollback_guard (marker INT PRIMARY KEY);");
            migrationBuilder.Sql("INSERT INTO zumrah_rollback_guard VALUES (1);");
            migrationBuilder.Sql("""
                INSERT INTO zumrah_rollback_guard
                SELECT 1 WHERE EXISTS (
                    SELECT 1 FROM university WHERE university_id <> 'e2c29665-7fa8-4cc7-94a8-2c86d5786d68'
                ) OR EXISTS (SELECT 1 FROM admin WHERE is_super_admin = 1)
                  OR EXISTS (
                    SELECT 1 FROM university_email_domain
                    WHERE domain <> 'student.ksu.edu.sa'
                );
                """);
            migrationBuilder.Sql("DROP TEMPORARY TABLE zumrah_rollback_guard;");

            migrationBuilder.DropForeignKey(
                name: "FK_admin_university_university_id",
                table: "admin");

            migrationBuilder.DropForeignKey(
                name: "FK_chat_room_course_university_id_course_id",
                table: "chat_room");

            migrationBuilder.DropForeignKey(
                name: "FK_chat_room_major_university_id_major_id",
                table: "chat_room");

            migrationBuilder.DropForeignKey(
                name: "FK_college_university_university_id",
                table: "college");

            migrationBuilder.DropForeignKey(
                name: "FK_course_university_university_id",
                table: "course");

            migrationBuilder.DropForeignKey(
                name: "FK_course_file_course_university_id_course_id",
                table: "course_file");

            migrationBuilder.DropForeignKey(
                name: "FK_course_file_student_university_id_uploaded_by_student_id",
                table: "course_file");

            migrationBuilder.DropForeignKey(
                name: "FK_enrollment_course_university_id_course_id",
                table: "enrollment");

            migrationBuilder.DropForeignKey(
                name: "FK_enrollment_student_university_id_student_id",
                table: "enrollment");

            migrationBuilder.DropForeignKey(
                name: "FK_major_college_university_id_college_id",
                table: "major");

            migrationBuilder.DropForeignKey(
                name: "FK_major_course_course_university_id_course_id",
                table: "major_course");

            migrationBuilder.DropForeignKey(
                name: "FK_major_course_major_university_id_major_id",
                table: "major_course");

            migrationBuilder.DropForeignKey(
                name: "FK_message_chat_room_university_id_chat_room_id",
                table: "message");

            migrationBuilder.DropForeignKey(
                name: "FK_message_student_university_id_student_id",
                table: "message");

            migrationBuilder.DropForeignKey(
                name: "FK_pending_registration_major_university_id_major_id",
                table: "pending_registration");

            migrationBuilder.DropForeignKey(
                name: "FK_report_message_university_id_message_id",
                table: "report");

            migrationBuilder.DropForeignKey(
                name: "FK_report_student_university_id_student_id",
                table: "report");

            migrationBuilder.DropForeignKey(
                name: "FK_student_major_university_id_major_id",
                table: "student");

            migrationBuilder.DropForeignKey(
                name: "FK_student_university_university_id",
                table: "student");

            migrationBuilder.DropTable(
                name: "university_email_domain");

            migrationBuilder.DropTable(
                name: "university");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_student_university_id_student_id",
                table: "student");

            migrationBuilder.DropIndex(
                name: "IX_student_university_id_major_id",
                table: "student");

            migrationBuilder.DropIndex(
                name: "IX_report_university_id_message_id",
                table: "report");

            migrationBuilder.DropIndex(
                name: "IX_report_university_id_student_id",
                table: "report");

            migrationBuilder.DropIndex(
                name: "IX_pending_registration_university_id_major_id",
                table: "pending_registration");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_message_university_id_message_id",
                table: "message");

            migrationBuilder.DropIndex(
                name: "IX_message_university_id_chat_room_id",
                table: "message");

            migrationBuilder.DropIndex(
                name: "IX_message_university_id_student_id",
                table: "message");

            migrationBuilder.DropIndex(
                name: "IX_major_course_university_id_course_id",
                table: "major_course");

            migrationBuilder.DropIndex(
                name: "IX_major_course_university_id_major_id",
                table: "major_course");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_major_university_id_major_id",
                table: "major");

            migrationBuilder.DropIndex(
                name: "IX_major_university_id_college_id",
                table: "major");

            migrationBuilder.DropIndex(
                name: "IX_enrollment_university_id_course_id",
                table: "enrollment");

            migrationBuilder.DropIndex(
                name: "IX_enrollment_university_id_student_id",
                table: "enrollment");

            migrationBuilder.DropIndex(
                name: "IX_course_file_university_id_course_id",
                table: "course_file");

            migrationBuilder.DropIndex(
                name: "IX_course_file_university_id_uploaded_by_student_id",
                table: "course_file");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_course_university_id_course_id",
                table: "course");

            migrationBuilder.DropIndex(
                name: "IX_course_university_id_course_code",
                table: "course");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_college_university_id_college_id",
                table: "college");

            migrationBuilder.DropIndex(
                name: "IX_college_university_id_college_name",
                table: "college");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_chat_room_university_id_chat_room_id",
                table: "chat_room");

            migrationBuilder.DropIndex(
                name: "IX_chat_room_university_id_course_id",
                table: "chat_room");

            migrationBuilder.DropIndex(
                name: "IX_chat_room_university_id_major_id",
                table: "chat_room");

            migrationBuilder.DropIndex(
                name: "IX_admin_university_id",
                table: "admin");

            migrationBuilder.DropCheckConstraint(
                name: "chk_admin_scope",
                table: "admin");

            migrationBuilder.DropColumn(
                name: "university_id",
                table: "student");

            migrationBuilder.DropColumn(
                name: "university_id",
                table: "report");

            migrationBuilder.DropColumn(
                name: "university_id",
                table: "pending_registration");

            migrationBuilder.DropColumn(
                name: "university_id",
                table: "message");

            migrationBuilder.DropColumn(
                name: "university_id",
                table: "major_course");

            migrationBuilder.DropColumn(
                name: "university_id",
                table: "major");

            migrationBuilder.DropColumn(
                name: "university_id",
                table: "enrollment");

            migrationBuilder.DropColumn(
                name: "university_id",
                table: "course_file");

            migrationBuilder.DropColumn(
                name: "university_id",
                table: "course");

            migrationBuilder.DropColumn(
                name: "university_id",
                table: "college");

            migrationBuilder.DropColumn(
                name: "university_id",
                table: "chat_room");

            migrationBuilder.DropColumn(
                name: "is_super_admin",
                table: "admin");

            migrationBuilder.DropColumn(
                name: "university_id",
                table: "admin");

            migrationBuilder.CreateIndex(
                name: "IX_student_major_id",
                table: "student",
                column: "major_id");

            migrationBuilder.CreateIndex(
                name: "IX_report_message_id",
                table: "report",
                column: "message_id");

            migrationBuilder.CreateIndex(
                name: "IX_pending_registration_major_id",
                table: "pending_registration",
                column: "major_id");

            migrationBuilder.CreateIndex(
                name: "IX_message_chat_room_id",
                table: "message",
                column: "chat_room_id");

            migrationBuilder.CreateIndex(
                name: "IX_message_student_id",
                table: "message",
                column: "student_id");

            migrationBuilder.CreateIndex(
                name: "IX_major_course_course_id",
                table: "major_course",
                column: "course_id");

            migrationBuilder.CreateIndex(
                name: "IX_enrollment_course_id",
                table: "enrollment",
                column: "course_id");

            migrationBuilder.CreateIndex(
                name: "IX_course_file_course_id",
                table: "course_file",
                column: "course_id");

            migrationBuilder.CreateIndex(
                name: "IX_course_file_uploaded_by_student_id",
                table: "course_file",
                column: "uploaded_by_student_id");

            migrationBuilder.CreateIndex(
                name: "IX_course_course_code",
                table: "course",
                column: "course_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_college_college_name",
                table: "college",
                column: "college_name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_chat_room_course_course_id",
                table: "chat_room",
                column: "course_id",
                principalTable: "course",
                principalColumn: "course_id");

            migrationBuilder.AddForeignKey(
                name: "FK_chat_room_major_major_id",
                table: "chat_room",
                column: "major_id",
                principalTable: "major",
                principalColumn: "major_id");

            migrationBuilder.AddForeignKey(
                name: "FK_course_file_course_course_id",
                table: "course_file",
                column: "course_id",
                principalTable: "course",
                principalColumn: "course_id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_course_file_student_uploaded_by_student_id",
                table: "course_file",
                column: "uploaded_by_student_id",
                principalTable: "student",
                principalColumn: "student_id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_enrollment_course_course_id",
                table: "enrollment",
                column: "course_id",
                principalTable: "course",
                principalColumn: "course_id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_enrollment_student_student_id",
                table: "enrollment",
                column: "student_id",
                principalTable: "student",
                principalColumn: "student_id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_major_college_college_id",
                table: "major",
                column: "college_id",
                principalTable: "college",
                principalColumn: "college_id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_major_course_course_course_id",
                table: "major_course",
                column: "course_id",
                principalTable: "course",
                principalColumn: "course_id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_major_course_major_major_id",
                table: "major_course",
                column: "major_id",
                principalTable: "major",
                principalColumn: "major_id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_message_chat_room_chat_room_id",
                table: "message",
                column: "chat_room_id",
                principalTable: "chat_room",
                principalColumn: "chat_room_id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_message_student_student_id",
                table: "message",
                column: "student_id",
                principalTable: "student",
                principalColumn: "student_id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_pending_registration_major_major_id",
                table: "pending_registration",
                column: "major_id",
                principalTable: "major",
                principalColumn: "major_id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_report_message_message_id",
                table: "report",
                column: "message_id",
                principalTable: "message",
                principalColumn: "message_id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_report_student_student_id",
                table: "report",
                column: "student_id",
                principalTable: "student",
                principalColumn: "student_id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_student_major_major_id",
                table: "student",
                column: "major_id",
                principalTable: "major",
                principalColumn: "major_id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
