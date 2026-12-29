using HarmonyLib;
using UnityEngine;

namespace NebulaMenuZh;

/// <summary>
/// 通过 Harmony 拦截 Nebula Menu 使用的 IMGUI 文本绘制入口：
/// - <see cref="GUI.Label"/> / <see cref="GUI.Button"/> / <see cref="GUI.Box"/> 的字符串与 GUIContent 重载；
/// - <see cref="Font.CreateDynamicFontFromOSFont(string, int)"/>，把 "Segoe UI" 重定向为支持中文的 "Microsoft YaHei"。
/// 不拦截 GUI.TextField（那是用户输入框，翻译会破坏输入）。
/// </summary>
internal static class FontRedirectPatch
{
    [HarmonyPatch(typeof(Font), nameof(Font.CreateDynamicFontFromOSFont), new[] { typeof(string), typeof(int) })]
    private static class Patch
    {
        private static void Prefix(ref string fontname)
        {
            if (string.Equals(fontname, "Segoe UI", StringComparison.OrdinalIgnoreCase))
                fontname = "Microsoft YaHei";
        }
    }
}

internal static class LabelStringPatch
{
    [HarmonyPatch(typeof(GUI), nameof(GUI.Label), new[] { typeof(Rect), typeof(string) })]
    private static class Patch
    {
        private static void Prefix(ref string text) => text = Localization.Tr(text);
    }
}

internal static class LabelStringStylePatch
{
    [HarmonyPatch(typeof(GUI), nameof(GUI.Label), new[] { typeof(Rect), typeof(string), typeof(GUIStyle) })]
    private static class Patch
    {
        private static void Prefix(ref string text) => text = Localization.Tr(text);
    }
}

internal static class LabelContentPatch
{
    [HarmonyPatch(typeof(GUI), nameof(GUI.Label), new[] { typeof(Rect), typeof(GUIContent) })]
    private static class Patch
    {
        private static void Prefix(GUIContent content)
        {
            if (content != null)
                content.text = Localization.Tr(content.text);
        }
    }
}

internal static class LabelContentStylePatch
{
    [HarmonyPatch(typeof(GUI), nameof(GUI.Label), new[] { typeof(Rect), typeof(GUIContent), typeof(GUIStyle) })]
    private static class Patch
    {
        private static void Prefix(GUIContent content)
        {
            if (content != null)
                content.text = Localization.Tr(content.text);
        }
    }
}

internal static class ButtonStringPatch
{
    [HarmonyPatch(typeof(GUI), nameof(GUI.Button), new[] { typeof(Rect), typeof(string) })]
    private static class Patch
    {
        private static void Prefix(ref string text) => text = Localization.Tr(text);
    }
}

internal static class ButtonStringStylePatch
{
    [HarmonyPatch(typeof(GUI), nameof(GUI.Button), new[] { typeof(Rect), typeof(string), typeof(GUIStyle) })]
    private static class Patch
    {
        private static void Prefix(ref string text) => text = Localization.Tr(text);
    }
}

internal static class ButtonContentPatch
{
    [HarmonyPatch(typeof(GUI), nameof(GUI.Button), new[] { typeof(Rect), typeof(GUIContent) })]
    private static class Patch
    {
        private static void Prefix(GUIContent content)
        {
            if (content != null)
                content.text = Localization.Tr(content.text);
        }
    }
}

internal static class ButtonContentStylePatch
{
    [HarmonyPatch(typeof(GUI), nameof(GUI.Button), new[] { typeof(Rect), typeof(GUIContent), typeof(GUIStyle) })]
    private static class Patch
    {
        private static void Prefix(GUIContent content)
        {
            if (content != null)
                content.text = Localization.Tr(content.text);
        }
    }
}

internal static class BoxStringPatch
{
    [HarmonyPatch(typeof(GUI), nameof(GUI.Box), new[] { typeof(Rect), typeof(string) })]
    private static class Patch
    {
        private static void Prefix(ref string text) => text = Localization.Tr(text);
    }
}

internal static class BoxStringStylePatch
{
    [HarmonyPatch(typeof(GUI), nameof(GUI.Box), new[] { typeof(Rect), typeof(string), typeof(GUIStyle) })]
    private static class Patch
    {
        private static void Prefix(ref string text) => text = Localization.Tr(text);
    }
}

internal static class BoxContentPatch
{
    [HarmonyPatch(typeof(GUI), nameof(GUI.Box), new[] { typeof(Rect), typeof(GUIContent) })]
    private static class Patch
    {
        private static void Prefix(GUIContent content)
        {
            if (content != null)
                content.text = Localization.Tr(content.text);
        }
    }
}

internal static class BoxContentStylePatch
{
    [HarmonyPatch(typeof(GUI), nameof(GUI.Box), new[] { typeof(Rect), typeof(GUIContent), typeof(GUIStyle) })]
    private static class Patch
    {
        private static void Prefix(GUIContent content)
        {
            if (content != null)
                content.text = Localization.Tr(content.text);
        }
    }
}
