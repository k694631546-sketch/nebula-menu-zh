using System.Collections;
using System.Reflection;
using HarmonyLib;
using RedLoader;

namespace NebulaMenuZh;

/// <summary>
/// 原版 Nebula Menu 的物品生成列表使用游戏 ItemData 的英文标题（_uiData._title），
/// 这些字符串不在程序集的用户字符串堆里，无法靠静态词典直接覆盖。
/// 这里在 NebulaMenu.Items.Load 执行后用反射把每个 ItemEntry.Title 换成官方中文名，
/// 并把中文追加进 Lower，使按中文搜索也能命中。
/// </summary>
internal static class ItemsPatch
{
    private const BindingFlags StaticAny = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private const BindingFlags InstanceAny = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static int TranslatedCount { get; private set; }

    public static void Postfix(bool __result)
    {
        if (!__result)
            return;
        try
        {
            var itemsType = AccessTools.TypeByName("NebulaMenu.Items");
            if (itemsType == null)
                return;

            var listField = itemsType.GetField("List", StaticAny);
            if (listField == null)
                return;

            var list = listField.GetValue(null);
            if (list == null)
                return;

            var count = 0;
            foreach (var entry in Enumerate(list))
            {
                if (entry == null)
                    continue;
                var t = entry.GetType();
                var titleField = t.GetField("Title", InstanceAny);
                var lowerField = t.GetField("Lower", InstanceAny);
                if (titleField == null)
                    continue;

                var title = titleField.GetValue(entry) as string;
                if (string.IsNullOrEmpty(title))
                    continue;

                var zh = Localization.TranslateItemName(title);
                if (string.IsNullOrEmpty(zh) || zh == title)
                    continue;

                titleField.SetValue(entry, zh);
                if (lowerField != null)
                {
                    var lower = lowerField.GetValue(entry) as string ?? string.Empty;
                    if (!lower.Contains(zh, StringComparison.Ordinal))
                        lowerField.SetValue(entry, lower + " " + zh);
                }
                count++;
            }
            TranslatedCount = count;
            if (count > 0)
                RLog.Msg($"[Nebula_Menu_汉化] 物品生成列表已翻译 {count} 个物品名。");
        }
        catch
        {
            // 汉化补丁绝不能影响原模组运行；出现任何异常都静默跳过。
        }
    }

    // NebulaMenu 编译时同时引用了 Il2CppSystem 的列表；不同 RedLoader 版本下 Items.List
    // 的实际类型可能是 System.Collections.Generic.List 或 Il2Cpp 包装列表，
    // 因此先走 IEnumerable，失败再走反射 Count/索引器，确保两条路径都能遍历。
    private static IEnumerable<object> Enumerate(object list)
    {
        if (list is IEnumerable enumerable)
        {
            foreach (var item in enumerable)
                yield return item;
            yield break;
        }

        var type = list.GetType();
        var countProp = type.GetProperty("Count", InstanceAny);
        var countField = type.GetField("Count", InstanceAny);
        var countObj = countProp != null
            ? countProp.GetValue(list)
            : countField != null ? countField.GetValue(list) : null;
        if (countObj == null)
            yield break;

        var count = Convert.ToInt32(countObj);
        var indexer = type.GetProperty("Item", InstanceAny, null, null, new[] { typeof(int) }, null);
        if (indexer == null)
            yield break;
        for (var i = 0; i < count; i++)
            yield return indexer.GetValue(list, new object[] { i });
    }
}
