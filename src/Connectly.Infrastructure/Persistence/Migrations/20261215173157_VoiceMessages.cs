using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Connectly.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class VoiceMessages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AttachmentWaveform",
                table: "Messages",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AttachmentWaveform",
                table: "GroupMessages",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AttachmentWaveform",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "AttachmentWaveform",
                table: "GroupMessages");
        }
    }
}
