using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Silo.Migrations
{
    /// <inheritdoc />
    public partial class SecondCheck : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "pk_player_external_identities",
                table: "player_external_identities");

            migrationBuilder.DropPrimaryKey(
                name: "pk_player_data",
                table: "player_data");

            migrationBuilder.RenameTable(
                name: "player_external_identities",
                newName: "external_identities");

            migrationBuilder.RenameTable(
                name: "player_data",
                newName: "players");

            migrationBuilder.RenameIndex(
                name: "ix_player_external_identities_id_provider_id_external",
                table: "external_identities",
                newName: "ix_external_identities_id_provider_id_external");

            migrationBuilder.RenameIndex(
                name: "ix_player_data_player_id",
                table: "players",
                newName: "ix_players_player_id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_external_identities",
                table: "external_identities",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_players",
                table: "players",
                column: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "pk_players",
                table: "players");

            migrationBuilder.DropPrimaryKey(
                name: "pk_external_identities",
                table: "external_identities");

            migrationBuilder.RenameTable(
                name: "players",
                newName: "player_data");

            migrationBuilder.RenameTable(
                name: "external_identities",
                newName: "player_external_identities");

            migrationBuilder.RenameIndex(
                name: "ix_players_player_id",
                table: "player_data",
                newName: "ix_player_data_player_id");

            migrationBuilder.RenameIndex(
                name: "ix_external_identities_id_provider_id_external",
                table: "player_external_identities",
                newName: "ix_player_external_identities_id_provider_id_external");

            migrationBuilder.AddPrimaryKey(
                name: "pk_player_data",
                table: "player_data",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_player_external_identities",
                table: "player_external_identities",
                column: "id");
        }
    }
}
