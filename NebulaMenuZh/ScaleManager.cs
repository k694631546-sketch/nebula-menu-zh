using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HarmonyLib;
using Microsoft.Win32;
using RedLoader;
using UnityEngine;

namespace NebulaMenuZh;

/// <summary>
/// Nebula Menu 界面缩放增强。
/// 原版菜单已经用 Settings.Scale.Value（0.7–1.6）对整个 IMGUI 面板做矩阵缩放；
/// 本类在 DrawMenu 读取该值时乘以一个额外倍率：
///   最终倍率 = 原版菜单倍率 × 自动适配倍率（可选)× 手动缩放倍率。
/// 自动适配参考游戏渲染分辨率、Windows DPI 缩放和系统“文本大小”，
/// 并通过 RedLoader 的 ConfigSystem 暴露到游戏的模组设置页，可随时手动调整。
/// </summary>
[SupportedOSPlatform("windows")]
internal static class ScaleManager
{
    private const float MinFinalScale = 0.5f;
    private const float MaxFinalScale = 3.4f;

    private static ConfigEntry<bool> _autoAdapt;
    private static ConfigEntry<float> _autoStrength;
    private static ConfigEntry<float> _manualScale;

    private static bool _metricsProbed;
    private static float _dpiScale = 1f;
    private static float _textScale = 1f;

    private static bool _reflectionTried;
    private static object _scaleEntry;
    private static PropertyInfo _scaleValueProperty;

    private static bool _transpilerMatched;

    /// <summary>创建游戏内模组设置项，并输出一次诊断日志。</summary>
    public static void Init()
    {
        try
        {
            var category = ConfigSystem.CreateCategory("NebulaMenuZh", "Nebula Menu 汉化");

            _autoAdapt = category.CreateEntry(
                "AutoScale",
                true,
                "自动适配界面缩放",
                "根据屏幕分辨率、Windows DPI 缩放和系统文字大小自动放大 Nebula Menu 的界面。关闭后只使用原版菜单大小与手动倍率。");

            _autoStrength = category.CreateEntry(
                "AutoStrength",
                1.0f,
                "自动缩放强度",
                "自动适配的强度：1.00 为推荐值，越小越保守，越大越醒目。范围 0.50–1.60，仅自动适配开启时生效。");
            _autoStrength.SetRange(0.5f, 1.6f);

            _manualScale = category.CreateEntry(
                "ManualScale",
                1.0f,
                "手动缩放倍率",
                "在原版菜单大小与自动适配结果之上再乘以该倍率。范围 0.50–2.00；觉得太大就调小，太小就调大。");
            _manualScale.SetRange(0.5f, 2.0f);

            ProbeSystemMetrics();
            RLog.Msg("[Nebula Menu 汉化] " + Describe());
        }
        catch (Exception ex)
        {
            RLog.Warning("[Nebula Menu 汉化] 创建界面缩放设置失败：" + ex.Message);
        }
    }

    /// <summary>返回 DrawMenu 应使用的最终菜单缩放倍率。</summary>
    public static float GetEffectiveScale()
    {
        float baseScale = ReadBaseScale();
        try
        {
            float factor = ManualValue;
            if (AutoEnabled)
                factor *= ComputeAutoFactor();
            float result = baseScale * factor;
            if (float.IsNaN(result) || float.IsInfinity(result) || result <= 0f)
                return baseScale;
            return Math.Clamp(result, MinFinalScale, MaxFinalScale);
        }
        catch
        {
            return baseScale;
        }
    }

    private static bool AutoEnabled => _autoAdapt?.Value ?? true;

    private static float ManualValue
    {
        get
        {
            float value = _manualScale?.Value ?? 1f;
            if (float.IsNaN(value) || float.IsInfinity(value))
                return 1f;
            return Math.Clamp(value, 0.5f, 2.0f);
        }
    }

    private static float AutoStrengthValue
    {
        get
        {
            float value = _autoStrength?.Value ?? 1f;
            if (float.IsNaN(value) || float.IsInfinity(value))
                return 1f;
            return Math.Clamp(value, 0.5f, 1.6f);
        }
    }

    private static float ComputeAutoFactor()
    {
        if (!_metricsProbed)
            ProbeSystemMetrics();

        float width = Screen.width;
        float height = Screen.height;
        if (width <= 0f || height <= 0f)
            return 1f;

        // 以 1920×1080 为基准：4K 级分辨率因素约 2.0×，1440p 约 1.33×，1080p 约 1.0×。
        double areaRatio = (width * height) / (1920.0 * 1080.0);
        float resolutionFactor = (float)Math.Clamp(Math.Sqrt(areaRatio), 0.85, 2.0);

        // 分辨率因素权重最高；DPI 与 Windows 文本大小作为本机显示偏好的补偿。
        // 1080p + 100% + 100% 时结果正好为 1.0；高分辨率/高缩放会得到大于 1 的温和放大。
        float raw = 0.55f * resolutionFactor + 0.25f * _dpiScale + 0.20f * _textScale;
        raw = Math.Clamp(raw, 1.0f, 1.8f);

        // 强度以 1.0 为中性点，0.5～1.6 线性调节“额外放大”的幅度。
        float strength = AutoStrengthValue;
        float factor = 1.0f + (raw - 1.0f) * strength;
        return Math.Clamp(factor, 1.0f, 2.0f);
    }

    private static void ProbeSystemMetrics()
    {
        if (_metricsProbed)
            return;
        _metricsProbed = true;

        float dpi = 96f;
        try
        {
            uint systemDpi = Native.GetDpiForSystem();
            if (systemDpi >= 96u && systemDpi <= 384u)
                dpi = Math.Max(dpi, systemDpi);
        }
        catch
        {
            // 旧版 Windows 没有 GetDpiForSystem，退回 Screen.dpi / 96。
        }

        try
        {
            float screenDpi = Screen.dpi;
            if (screenDpi >= 96f && screenDpi <= 384f)
                dpi = Math.Max(dpi, screenDpi);
        }
        catch
        {
            // 某些渲染环境拿不到 Screen.dpi，忽略即可。
        }

        _dpiScale = Math.Clamp(dpi / 96f, 1.0f, 2.0f);

        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Accessibility");
            if (key?.GetValue("TextScaleFactor") is int value && value >= 100 && value <= 225)
                _textScale = Math.Clamp(value / 100f, 1.0f, 2.0f);
        }
        catch
        {
            _textScale = 1f;
        }
    }

    private static float ReadBaseScale()
    {
        if (!_reflectionTried)
        {
            _reflectionTried = true;
            try
            {
                var settingsType = AccessTools.TypeByName("NebulaMenu.Settings");
                var scaleField = settingsType?.GetField("Scale", BindingFlags.Public | BindingFlags.Static | BindingFlags.NonPublic);
                _scaleEntry = scaleField?.GetValue(null);
                _scaleValueProperty = _scaleEntry?.GetType().GetProperty("Value", BindingFlags.Public | BindingFlags.Instance);
            }
            catch
            {
                _scaleEntry = null;
                _scaleValueProperty = null;
            }
        }

        try
        {
            if (_scaleEntry != null && _scaleValueProperty != null)
            {
                object value = _scaleValueProperty.GetValue(_scaleEntry);
                if (value is float scale && scale > 0.05f && scale < 10f)
                    return scale;
            }
        }
        catch
        {
            // 配置文件尚未就绪等异常：退回原版默认菜单大小 1.0。
        }

        return 1f;
    }

    /// <summary>诊断字符串：基准倍率、自动倍率、手动倍率、最终倍率。</summary>
    public static string Describe()
    {
        float baseScale = ReadBaseScale();
        float auto = AutoEnabled ? ComputeAutoFactor() : 1f;
        float manual = ManualValue;
        float effective = GetEffectiveScale();
        return $"界面缩放：原版 {baseScale:0.00}× × 自动 {(AutoEnabled ? "开" : "关")} {auto:0.000}× × 手动 {manual:0.00}× = 最终 {effective:0.00}×" +
               $"（屏幕 {Screen.width}×{Screen.height}，DPI 倍率 {_dpiScale:0.00}，系统文字 {_textScale * 100f:0}%）";
    }

    /// <summary>
    /// 把 Menu.DrawMenu 开头读取 NebulaMenu.Settings.Scale.Value 的 IL
    /// 替换为对 GetEffectiveScale() 的调用。只改这一个读取点，不改原版 Settings，
    /// 也不影响 Nebula Menu 设置页里原有的 Menu size 滑条。
    /// </summary>
    public static IEnumerable<CodeInstruction> DrawMenuTranspiler(IEnumerable<CodeInstruction> instructions)
    {
        var list = instructions.ToList();
        _transpilerMatched = false;

        for (int i = 0; i + 1 < list.Count; i++)
        {
            var load = list[i];
            if (load.opcode != OpCodes.Ldsfld || load.operand is not FieldInfo field)
                continue;
            if (field.Name != "Scale" || field.DeclaringType == null || field.DeclaringType.FullName != "NebulaMenu.Settings")
                continue;

            var getter = list[i + 1];
            if (getter.opcode != OpCodes.Callvirt && getter.opcode != OpCodes.Call)
                continue;
            if (getter.operand is not MethodInfo method || method.Name != "get_Value")
                continue;

            list[i] = new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(ScaleManager), nameof(GetEffectiveScale)));
            list[i + 1] = new CodeInstruction(OpCodes.Nop);
            _transpilerMatched = true;
            break;
        }

        return list;
    }

    public static bool TranspilerMatched => _transpilerMatched;

    private static class Native
    {
        [DllImport("user32.dll")]
        public static extern uint GetDpiForSystem();
    }
}
