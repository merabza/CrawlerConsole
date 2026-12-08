using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using AppCliTools.CliParameters.Cruders;
using SystemTools.SystemToolsShared;

namespace CrawlerConsole.Tests.TestDoubles;

//Cruders override these protected Cruder members and cannot widen their access. The public Cruder methods that reach
//them read the console first (CreateNewRecord, DeleteRecord) or chain them (ChangeRecordKey), so tests call them directly
internal static class CruderTestAccess
{
    public static ValueTask AddRecordWithKey(Cruder cruder, string recordKey, ItemData newRecord)
    {
        return (ValueTask)Invoke(cruder, "AddRecordWithKey", recordKey, newRecord, CancellationToken.None);
    }

    public static ValueTask RemoveRecordWithKey(Cruder cruder, string recordKey)
    {
        return (ValueTask)Invoke(cruder, "RemoveRecordWithKey", recordKey, CancellationToken.None);
    }

    public static ItemData CreateNewItem(Cruder cruder, string? recordKey, ItemData? defaultItemData)
    {
        return (ItemData)Invoke(cruder, "CreateNewItem", recordKey, defaultItemData);
    }

    private static object Invoke(Cruder cruder, string methodName, params object?[] arguments)
    {
        return typeof(Cruder).GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(cruder, arguments)!;
    }
}
