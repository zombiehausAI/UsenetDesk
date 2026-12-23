using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UsenetDesk.Data.Sqlite.Migrations
{
    /// <inheritdoc />
    public partial class AddFullTextSearch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("CREATE VIRTUAL TABLE ArticleSearch USING fts5(Subject, \"From\", content='Article', content_rowid='rowid', tokenize='unicode61 remove_diacritics 2')");
            migrationBuilder.Sql("CREATE TRIGGER Article_search_insert AFTER INSERT ON Article BEGIN INSERT INTO ArticleSearch(rowid, Subject, \"From\") VALUES (new.rowid, new.Subject, new.\"From\"); END");
            migrationBuilder.Sql("CREATE TRIGGER Article_search_delete AFTER DELETE ON Article BEGIN INSERT INTO ArticleSearch(ArticleSearch, rowid, Subject, \"From\") VALUES ('delete', old.rowid, old.Subject, old.\"From\"); END");
            migrationBuilder.Sql("CREATE TRIGGER Article_search_update AFTER UPDATE OF Subject, \"From\" ON Article BEGIN INSERT INTO ArticleSearch(ArticleSearch, rowid, Subject, \"From\") VALUES ('delete', old.rowid, old.Subject, old.\"From\"); INSERT INTO ArticleSearch(rowid, Subject, \"From\") VALUES (new.rowid, new.Subject, new.\"From\"); END");
            migrationBuilder.Sql("INSERT INTO ArticleSearch(ArticleSearch) VALUES ('rebuild')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS Article_search_update");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS Article_search_delete");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS Article_search_insert");
            migrationBuilder.Sql("DROP TABLE IF EXISTS ArticleSearch");
        }
    }
}
