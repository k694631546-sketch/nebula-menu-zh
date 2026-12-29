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
        LoggerInstance.Msg($"Nebula Menu 汉化 已加载：{Localization.Count} 条翻译。");
    }
}
