using FluentMigrator;
using Nop.Data.Extensions;
using Nop.Data.Migrations;
using Nop.Plugin.Widgets.BaristaAI.Domain;

namespace Nop.Plugin.Widgets.BaristaAI.Data;

[NopMigration("2026-12-18 09:00:00", "Widgets.BaristaAI base schema", MigrationProcessType.Installation)]
public class SchemaMigration : AutoReversingMigration
{
    public override void Up()
    {
        Create.TableFor<BaristaChatLog>();
    }
}
