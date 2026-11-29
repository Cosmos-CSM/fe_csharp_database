using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DatabaseProxy.PostgresSQL.Migrations
{
    /// <inheritdoc />
    public partial class Initialization : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EntityDependencyProxies",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    Timestamp = table.Column<DateTime>(type: "timestamp with time zone", rowVersion: true, nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EntityDependencyProxies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EntityProxies",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    EntityDependencyProxy = table.Column<long>(type: "bigint", nullable: true),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    Timestamp = table.Column<DateTime>(type: "timestamp with time zone", rowVersion: true, nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EntityProxies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EntityProxies_EntityDependencyProxies_EntityDependencyProxy",
                        column: x => x.EntityDependencyProxy,
                        principalTable: "EntityDependencyProxies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EntityDependantProxies",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    EntityProxy = table.Column<long>(type: "bigint", nullable: true),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    Timestamp = table.Column<DateTime>(type: "timestamp with time zone", rowVersion: true, nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EntityDependantProxies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EntityDependantProxies_EntityProxies_EntityProxy",
                        column: x => x.EntityProxy,
                        principalTable: "EntityProxies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EntityDependantProxies_EntityProxy",
                table: "EntityDependantProxies",
                column: "EntityProxy");

            migrationBuilder.CreateIndex(
                name: "IX_EntityDependantProxies_Name",
                table: "EntityDependantProxies",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EntityDependencyProxies_Name",
                table: "EntityDependencyProxies",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EntityProxies_EntityDependencyProxy",
                table: "EntityProxies",
                column: "EntityDependencyProxy");

            migrationBuilder.CreateIndex(
                name: "IX_EntityProxies_Name",
                table: "EntityProxies",
                column: "Name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EntityDependantProxies");

            migrationBuilder.DropTable(
                name: "EntityProxies");

            migrationBuilder.DropTable(
                name: "EntityDependencyProxies");
        }
    }
}
