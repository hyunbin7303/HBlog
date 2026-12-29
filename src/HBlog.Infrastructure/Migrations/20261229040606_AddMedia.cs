using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HBlog.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMedia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "VideoUrl",
                table: "EntryItems",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200);

            migrationBuilder.AddColumn<Guid>(
                name: "PhotoId",
                table: "EntryItems",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Media",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SiteId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Alt = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Sizes = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Media", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Media_Sites_SiteId",
                        column: x => x.SiteId,
                        principalTable: "Sites",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EntryItems_PhotoId",
                table: "EntryItems",
                column: "PhotoId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_EntryItems_PhotoOrVideo",
                table: "EntryItems",
                sql: "(\"PhotoId\" IS NULL) <> (\"VideoUrl\" IS NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_Media_SiteId_CreatedAt",
                table: "Media",
                columns: new[] { "SiteId", "CreatedAt" });

            migrationBuilder.AddForeignKey(
                name: "FK_EntryItems_Media_PhotoId",
                table: "EntryItems",
                column: "PhotoId",
                principalTable: "Media",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EntryItems_Media_PhotoId",
                table: "EntryItems");

            migrationBuilder.DropTable(
                name: "Media");

            migrationBuilder.DropIndex(
                name: "IX_EntryItems_PhotoId",
                table: "EntryItems");

            migrationBuilder.DropCheckConstraint(
                name: "CK_EntryItems_PhotoOrVideo",
                table: "EntryItems");

            migrationBuilder.DropColumn(
                name: "PhotoId",
                table: "EntryItems");

            migrationBuilder.AlterColumn<string>(
                name: "VideoUrl",
                table: "EntryItems",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200,
                oldNullable: true);
        }
    }
}
