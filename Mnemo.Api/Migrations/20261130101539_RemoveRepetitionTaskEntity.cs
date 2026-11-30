using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Mnemo.Migrations
{
    /// <inheritdoc />
    public partial class RemoveRepetitionTaskEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RepetitionTasks");

            migrationBuilder.CreateTable(
                name: "RepetitionLog",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    EntryId = table.Column<Guid>(type: "uuid", nullable: false),
                    TaskNonce = table.Column<Guid>(type: "uuid", nullable: false),
                    TaskType = table.Column<int>(type: "integer", nullable: false),
                    QualityRate = table.Column<int>(type: "integer", nullable: false),
                    OwnerId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RepetitionLog", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RepetitionLog_Users_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RepetitionLog_OwnerId",
                table: "RepetitionLog",
                column: "OwnerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RepetitionLog");

            migrationBuilder.CreateTable(
                name: "RepetitionTasks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    OwnerId = table.Column<int>(type: "integer", nullable: false),
                    ActionCounter = table.Column<int>(type: "integer", nullable: false),
                    ElapsedTime = table.Column<TimeSpan>(type: "interval", nullable: false),
                    EntryId = table.Column<Guid>(type: "uuid", nullable: false),
                    EntryPartOfSpeech = table.Column<int>(type: "integer", nullable: true),
                    OrderIndex = table.Column<int>(type: "integer", nullable: false),
                    Prompt = table.Column<string>(type: "text", nullable: false),
                    UserAnswer = table.Column<string>(type: "text", nullable: false),
                    task_type = table.Column<string>(type: "character varying(21)", maxLength: 21, nullable: false),
                    CorrectOption = table.Column<string>(type: "text", nullable: true),
                    Options = table.Column<List<string>>(type: "text[]", nullable: true),
                    CorrectOrder = table.Column<string>(type: "text", nullable: true),
                    SentenceParts = table.Column<List<string>>(type: "text[]", nullable: true),
                    SyllableReorderRepetitionTask_CorrectOrder = table.Column<string>(type: "text", nullable: true),
                    Syllables = table.Column<List<string>>(type: "text[]", nullable: true),
                    CorrectAnswers = table.Column<List<string>>(type: "text[]", nullable: true),
                    CorrectYesOrNo = table.Column<bool>(type: "boolean", nullable: true),
                    Option = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RepetitionTasks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RepetitionTasks_Users_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RepetitionTasks_OwnerId",
                table: "RepetitionTasks",
                column: "OwnerId");
        }
    }
}
