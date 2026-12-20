using FluentMigrator.Builders.Create.Table;
using Nop.Data.Mapping.Builders;
using Nop.Plugin.Widgets.BaristaAI.Domain;

namespace Nop.Plugin.Widgets.BaristaAI.Data;

/// <summary>
/// Represents the chat log entity builder
/// </summary>
public class BaristaChatLogBuilder : NopEntityBuilder<BaristaChatLog>
{
    public override void MapEntity(CreateTableExpressionBuilder table)
    {
        table
            .WithColumn(nameof(BaristaChatLog.StoreId)).AsInt32().NotNullable()
            .WithColumn(nameof(BaristaChatLog.CustomerId)).AsInt32().NotNullable()
            .WithColumn(nameof(BaristaChatLog.LanguageId)).AsInt32().NotNullable()
            .WithColumn(nameof(BaristaChatLog.Question)).AsString(1000).NotNullable()
            .WithColumn(nameof(BaristaChatLog.Answer)).AsString(int.MaxValue).Nullable()
            .WithColumn(nameof(BaristaChatLog.ProductIds)).AsString(200).Nullable()
            .WithColumn(nameof(BaristaChatLog.Engine)).AsString(50).Nullable()
            .WithColumn(nameof(BaristaChatLog.CreatedOnUtc)).AsDateTime2().NotNullable();
    }
}
