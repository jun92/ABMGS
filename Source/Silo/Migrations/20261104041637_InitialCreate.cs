using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Silo.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "player_data",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    player_id = table.Column<Guid>(type: "uuid", nullable: false),
                    player_name = table.Column<string>(type: "text", nullable: false),
                    created = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    lose_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    play_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    win_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_player_data", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "player_external_identities",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    id_provider = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    id_external = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    syncnet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now() AT TIME ZONE 'utc'")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_player_external_identities", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_player_data_player_id",
                table: "player_data",
                column: "player_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_player_external_identities_id_provider_id_external",
                table: "player_external_identities",
                columns: new[] { "id_provider", "id_external" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "player_data");

            migrationBuilder.DropTable(
                name: "player_external_identities");
        }
    }
}
