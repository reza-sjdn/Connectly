using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Connectly.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Telegram-style replies: Messages.ReplyToMessageId and GroupMessages.ReplyToMessageId (nullable, no foreign key on purpose).
    /// The [DbContext]/[Migration] attributes are on this class, so no .Designer.cs is needed. If you regenerate this
    /// migration with "dotnet ef migrations add MessageReplies", delete this file first.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261217120000_MessageReplies")]
    public partial class MessageReplies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ReplyToMessageId",
                table: "Messages",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReplyToMessageId",
                table: "GroupMessages",
                type: "uniqueidentifier",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReplyToMessageId",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "ReplyToMessageId",
                table: "GroupMessages");
        }
    }
}
