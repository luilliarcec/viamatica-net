using Microsoft.EntityFrameworkCore.Migrations;
using Viamatica.Infrastructure.Persistence.StoredProcedures;

#nullable disable

namespace Viamatica.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class StoredProcedures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Scripts incrustados desde Backend/database/stored-procedures (fuente única).
            foreach (var script in StoredProcedureScripts.All())
            {
                migrationBuilder.Sql(script);
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.usp_dashboard_indicators;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.usp_welcome_attended_turns;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.usp_turn_generate_code;");
        }
    }
}
