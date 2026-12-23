using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UsenetDesk.Data.Sqlite.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Article",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    MessageId = table.Column<string>(type: "TEXT", maxLength: 998, nullable: false),
                    Subject = table.Column<string>(type: "TEXT", nullable: false),
                    From = table.Column<string>(type: "TEXT", nullable: false),
                    Date = table.Column<long>(type: "INTEGER", nullable: false),
                    References = table.Column<string>(type: "TEXT", nullable: false),
                    Bytes = table.Column<long>(type: "INTEGER", nullable: false),
                    Lines = table.Column<int>(type: "INTEGER", nullable: false),
                    IsRead = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Article", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Newsgroup",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    Subscribed = table.Column<bool>(type: "INTEGER", nullable: false),
                    Section = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    RetentionAmount = table.Column<int>(type: "INTEGER", nullable: true),
                    RetentionUnit = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Newsgroup", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Server",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Host = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
                    Port = table.Column<int>(type: "INTEGER", nullable: false),
                    UseTls = table.Column<bool>(type: "INTEGER", nullable: false),
                    Username = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
                    ProtectedPassword = table.Column<string>(type: "TEXT", nullable: false),
                    Priority = table.Column<int>(type: "INTEGER", nullable: false),
                    MaxConnections = table.Column<int>(type: "INTEGER", nullable: false),
                    ReservedReadConnections = table.Column<int>(type: "INTEGER", nullable: false),
                    FillOnly = table.Column<bool>(type: "INTEGER", nullable: false),
                    Enabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    PostingMode = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    PostingCapability = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    PostingReport = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    PostingCheckedAt = table.Column<long>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Server", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Setting",
                columns: table => new
                {
                    Key = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Value = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Setting", x => x.Key);
                });

            migrationBuilder.CreateTable(
                name: "ServerGroup",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ServerId = table.Column<Guid>(type: "TEXT", nullable: false),
                    NewsgroupId = table.Column<Guid>(type: "TEXT", nullable: false),
                    LowWatermark = table.Column<long>(type: "INTEGER", nullable: false),
                    HighWatermark = table.Column<long>(type: "INTEGER", nullable: false),
                    LastFetched = table.Column<long>(type: "INTEGER", nullable: false),
                    PostingStatus = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    SyncedAt = table.Column<long>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServerGroup", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ServerGroup_Newsgroup_NewsgroupId",
                        column: x => x.NewsgroupId,
                        principalTable: "Newsgroup",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ServerGroup_Server_ServerId",
                        column: x => x.ServerId,
                        principalTable: "Server",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ArticleLocation",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ArticleId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ServerGroupId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ArticleNumber = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ArticleLocation", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ArticleLocation_Article_ArticleId",
                        column: x => x.ArticleId,
                        principalTable: "Article",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ArticleLocation_ServerGroup_ServerGroupId",
                        column: x => x.ServerGroupId,
                        principalTable: "ServerGroup",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Article_Date",
                table: "Article",
                column: "Date");

            migrationBuilder.CreateIndex(
                name: "IX_Article_MessageId",
                table: "Article",
                column: "MessageId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ArticleLocation_ArticleId_ServerGroupId",
                table: "ArticleLocation",
                columns: new[] { "ArticleId", "ServerGroupId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ArticleLocation_ServerGroupId_ArticleNumber",
                table: "ArticleLocation",
                columns: new[] { "ServerGroupId", "ArticleNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_Newsgroup_Name",
                table: "Newsgroup",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Server_Priority",
                table: "Server",
                column: "Priority");

            migrationBuilder.CreateIndex(
                name: "IX_ServerGroup_NewsgroupId",
                table: "ServerGroup",
                column: "NewsgroupId");

            migrationBuilder.CreateIndex(
                name: "IX_ServerGroup_ServerId_NewsgroupId",
                table: "ServerGroup",
                columns: new[] { "ServerId", "NewsgroupId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ArticleLocation");

            migrationBuilder.DropTable(
                name: "Setting");

            migrationBuilder.DropTable(
                name: "Article");

            migrationBuilder.DropTable(
                name: "ServerGroup");

            migrationBuilder.DropTable(
                name: "Newsgroup");

            migrationBuilder.DropTable(
                name: "Server");
        }
    }
}
