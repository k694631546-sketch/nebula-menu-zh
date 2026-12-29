using HarmonyLib;
using RedLoader;
using SonsSdk;

namespace NebulaMenuZh;

/// <summary>
/// Nebula Menu 汉化补丁的入口。派生自 <see cref="SonsMod"/>，
/// 通过 Harmony 拦截 IMGUI 文本绘制与动态字体创建，将菜单界面翻译为简体中文。
/// </summary>
public class Main : SonsMod
{
    public Main()
    {
        // 自动对所有标有 [HarmonyPatch] 的类应用补丁
        HarmonyPatchAll = true;
    }

    protected override void OnInitializeMod()
    {
        Localization.Init();
        LoggerInstance.Msg($"Nebula Menu 汉化 已加载：{Localization.Count} 条界面翻译，{Localization.ItemCount} 条官方物品名。");

        // 原版 NebulaMenu.Items 是 internal 类型，这里用反射拿方法并挂 Postfix，不引入对闭源 DLL 的编译期依赖。
        try
        {
            var itemsType = AccessTools.TypeByName("NebulaMenu.Items");
            var load = itemsType != null ? AccessTools.Method(itemsType, "Load") : null;
            if (load != null)
            {
                HarmonyInstance.Patch(load,
                    postfix: new HarmonyMethod(typeof(ItemsPatch), nameof(ItemsPatch.Postfix)));
                LoggerInstance.Msg("Nebula Menu 汉化：已挂接物品列表翻译补丁。");
            }
            else
            {
                LoggerInstance.Warning("Nebula Menu 汉化：未找到 NebulaMenu.Items.Load，物品名将无法翻译。");
            }
        }
        catch (Exception ex)
        {
            LoggerInstance.Warning("Nebula Menu 汉化：挂接物品列表翻译补丁失败：" + ex.Message);
        }
    }
}
