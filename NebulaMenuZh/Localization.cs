using System.Text.RegularExpressions;

namespace NebulaMenuZh;

/// <summary>
/// Nebula Menu 运行时翻译引擎（无外部依赖，仅使用 .NET 基础库）。
/// 处理顺序：
///   1) 整串精确匹配（区分大小写优先，其次忽略大小写）；
///   2) 动态模板（计数、距离、存档时间、热键提示、HUD 标签等）；
///   3) 组合文本（"NEBULA  " 前缀、" › " 面包屑、": " 标签、值、" · "/" → " 拼接、日志 HUD）；
///   4) 非纯单词键的最长优先片段替换（带 ASCII 词边界保护，避免短词污染长单词）。
/// 纯单词键（如 On/To/All/Log/Key）只参与整串匹配，不会作为子串替换。
/// </summary>
internal static class Localization
{
    private static Dictionary<string, string> _zh;
    private static Dictionary<string, string> _exact;
    private static Dictionary<string, string> _exactCI;
    private static KeyValuePair<string, string>[] _frag;
    private static Dictionary<string, string> _items;
    private static Dictionary<string, string> _itemsCI;
    private static readonly Dictionary<string, string> _cache = new(StringComparer.Ordinal);

    public static int Count => _zh != null ? _zh.Count : 0;
    public static int ItemCount => _items != null ? _items.Count : 0;

    public static void Init()
    {
        var dict = ZhDict.Entries;
        if (dict.Count > 0)
        {
            _zh = dict;
            _exact = new Dictionary<string, string>(StringComparer.Ordinal);
            _exactCI = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var frags = new List<KeyValuePair<string, string>>();
            foreach (var kv in dict)
            {
                _exact[kv.Key] = kv.Value;
                if (!_exactCI.ContainsKey(kv.Key))
                    _exactCI[kv.Key] = kv.Value;
                if (!IsWord(kv.Key))
                    frags.Add(kv);
            }
            frags.Sort((a, b) => b.Key.Length.CompareTo(a.Key.Length));
            _frag = frags.ToArray();
        }

        var items = ItemZh.Entries;
        if (items.Count > 0)
        {
            _items = new Dictionary<string, string>(items, StringComparer.Ordinal);
            _itemsCI = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in items)
                _itemsCI[kv.Key] = kv.Value;
        }

        _cache.Clear();
    }

    private static bool IsWord(string s)
    {
        if (string.IsNullOrEmpty(s))
            return false;
        foreach (var c in s)
            if (!char.IsLetter(c))
                return false;
        return true;
    }

    private static bool IsAsciiWordChar(char c) =>
        (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9');

    private static bool IsAsciiLetter(char c) =>
        (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');

    /// <summary>整串翻译（含动态模板与组合文本）。</summary>
    public static string Tr(string text)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        if (_cache.TryGetValue(text, out var cached))
            return cached;

        var result = Translate(text, 0);
        _cache[text] = result;
        return result;
    }

    /// <summary>把游戏的英文物品标题翻译为官方中文名；没有映射时返回原文。</summary>
    public static string TranslateItemName(string title)
    {
        if (string.IsNullOrEmpty(title) || _items == null)
            return title;
        var key = title.Trim();
        if (_items.TryGetValue(key, out var zh))
            return zh;
        if (_itemsCI.TryGetValue(key, out zh))
            return zh;
        return title;
    }

    private static string Translate(string text, int depth)
    {
        if (string.IsNullOrEmpty(text) || depth > 8)
            return text;

        if (_exact != null)
        {
            if (_exact.TryGetValue(text, out var exact))
                return exact;
            if (_exactCI.TryGetValue(text, out exact))
                return exact;
        }

        var dyn = TranslateDynamic(text, depth);
        if (dyn != null)
            return dyn;

        var composite = TranslateComposite(text, depth);
        if (composite != null)
            return composite;

        var frag = ReplaceFragments(text);
        return frag != text ? frag : text;
    }

    private static string ReplaceFragments(string text)
    {
        if (_frag == null || _frag.Length == 0)
            return text;

        var hasAscii = false;
        foreach (var c in text)
        {
            if (IsAsciiLetter(c))
            {
                hasAscii = true;
                break;
            }
        }
        if (!hasAscii)
            return text;

        var result = text;
        foreach (var kv in _frag)
        {
            var key = kv.Key;
            var zh = kv.Value;
            if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(zh))
                continue;

            var start = 0;
            while (start <= result.Length - key.Length)
            {
                var idx = result.IndexOf(key, start, StringComparison.OrdinalIgnoreCase);
                if (idx < 0)
                    break;

                // ASCII 词边界保护：字母/数字相邻处不允许把片段切断或误伤英文单词。
                if ((idx > 0 && IsAsciiWordChar(key[0]) && IsAsciiWordChar(result[idx - 1])) ||
                    (idx + key.Length < result.Length && IsAsciiWordChar(key[key.Length - 1]) && IsAsciiWordChar(result[idx + key.Length])))
                {
                    start = idx + 1;
                    continue;
                }

                result = result.Substring(0, idx) + zh + result.Substring(idx + key.Length);
                start = idx + zh.Length;
            }
        }
        return result;
    }

    // ---------------- 动态模板 ----------------

    private static readonly Regex RxFoundFor = new(@"^(?<n>\d+) found for ""(?<q>.*)""$", RegexOptions.CultureInvariant);
    private static readonly Regex RxFoundNext = new(@"^(?<n>\d+) found · Enter = next$", RegexOptions.CultureInvariant);
    private static readonly Regex RxFoundOnly = new(@"^(?<n>\d+) found$", RegexOptions.CultureInvariant);
    private static readonly Regex RxMoreClash = new(@"^\+ (?<n>\d+) more key clashes$", RegexOptions.CultureInvariant);
    private static readonly Regex RxClash = new(@"^<color=#f0dca4>Key clash: (?<key>.+?) is used by (?<who>.+)</color>$", RegexOptions.CultureInvariant);
    private static readonly Regex RxPressKey = new(@"^(?<pre><color=#[0-9A-Fa-f]{6}>●</color>\s*)Press a key for <b>(?<label>.*?)</b>…   Ctrl, Shift or Alt \+ key makes a combo · Esc = cancel · Delete = no key$", RegexOptions.CultureInvariant);
    private static readonly Regex RxFlyTag = new(@"^<b><color=#(?<c>[0-9A-Fa-f]{6})>FLYING</color></b> · speed (?<n>\d+)$", RegexOptions.CultureInvariant);
    private static readonly Regex RxFpsTag = new(@"^(?<pre><b><color=#[0-9A-Fa-f]{6}>)(?<n>\d+)</color></b> FPS$", RegexOptions.CultureInvariant);
    private static readonly Regex RxKmhTag = new(@"^(?<pre><b><color=#[0-9A-Fa-f]{6}>)(?<n>\d+(?:\.\d+)?)</color></b> km/h$", RegexOptions.CultureInvariant);
    private static readonly Regex RxTaskDist = new(@"^(?<task>.+?) · (?<dist>[0-9]+(?:\.[0-9]+)?) m away$", RegexOptions.CultureInvariant);
    private static readonly Regex RxDistM = new(@"^(?<dist>[0-9]+(?:\.[0-9]+)?) m$", RegexOptions.CultureInvariant);
    private static readonly Regex RxLastSaved = new(@"^Last saved (?<n>\d+) min ago$", RegexOptions.CultureInvariant);
    private static readonly Regex RxNotSaved = new(@"^Not saved for (?<n>\d+) min · F6 to save$", RegexOptions.CultureInvariant);
    private static readonly Regex RxSpawned = new(@"^Spawned (?<n>\d+)× (?<item>.+)$", RegexOptions.CultureInvariant);
    private static readonly Regex RxCarryUpTo = new(@"^Carry up to for (?<item>.+):$", RegexOptions.CultureInvariant);
    private static readonly Regex RxNormal = new(@"^normal (?<n>\d+)$", RegexOptions.CultureInvariant);
    private static readonly Regex RxInPocket = new(@"^(?<item>.+) in your pocket$", RegexOptions.CultureInvariant);
    private static readonly Regex RxInHands = new(@"^(?<item>.+) in your hands · place it like normal$", RegexOptions.CultureInvariant);
    private static readonly Regex RxBrought = new(@"^Brought it (?<n>\d+) m$", RegexOptions.CultureInvariant);
    private static readonly Regex RxTimeSet = new(@"^Time set to (?<hh>\d+):(?<mm>\d+)$", RegexOptions.CultureInvariant);
    private static readonly Regex RxWeather = new(@"^Weather: (?<w>.+)$", RegexOptions.CultureInvariant);
    private static readonly Regex RxKelvins = new(@"^(?<n>\d+) Kelvins are here$", RegexOptions.CultureInvariant);
    private static readonly Regex RxIsHere = new(@"^(?<name>Kelvin|Virginia) is here$", RegexOptions.CultureInvariant);
    private static readonly Regex RxNotFound = new(@"^(?<name>Kelvin|Virginia) not found$", RegexOptions.CultureInvariant);
    private static readonly Regex RxHealed = new(@"^(?<name>.+) healed$", RegexOptions.CultureInvariant);
    private static readonly Regex RxCouldNotHeal = new(@"^(?<name>.+): could not heal$", RegexOptions.CultureInvariant);
    private static readonly Regex RxBackpackNone = new(@"^No (?<what>Weapons|Food|Crafting|Clothes|Ammo) in the backpack$", RegexOptions.CultureInvariant);
    private static readonly Regex RxStay = new(@"^Stay (?<rest>.+)$", RegexOptions.CultureInvariant);
    private static readonly Regex RxOrderNum = new(@"^(?<base>Get|Build|Clear|Maintain base|Stay here|Take a break) (?<n>\d+)$", RegexOptions.CultureInvariant);
    private static readonly Regex RxColonLabel = new(@"^(?<left>[A-Za-z][A-Za-z0-9 /&()._'\-]{0,80}): (?<right>.+)$", RegexOptions.CultureInvariant);
    private static readonly Regex RxNameCount = new(@"^(?<name>.+?) (?<n>\d+)$", RegexOptions.CultureInvariant);
    private static readonly Regex RxCountName = new(@"^(?<n>\d+) (?<name>.+)$", RegexOptions.CultureInvariant);
    private static readonly Regex RxArrow = new(@"^(?<left>.+?) → (?<n>\d+) (?<item>.+)$", RegexOptions.CultureInvariant);
    private static readonly Regex RxStash = new(@"^Stash: (?<n>\d+) (?<item>.+)$", RegexOptions.CultureInvariant);
    private static readonly Regex RxLogsTag = new(@"^(?<value>.+?) · (?<total>\d+) / (?<cap>\d+)(?<more>.*)$", RegexOptions.CultureInvariant);
    private static readonly Regex RxLogHeld = new(@"^(?<name>[^<]+) <b><color=#[0-9A-Fa-f]{6}>(?<n>\d+)</color></b>$", RegexOptions.CultureInvariant);
    private static readonly Regex RxMainTag = new(@"^(?<name>.+?)  <size=10><color=#B9A6FF>MAIN</color></size>$", RegexOptions.CultureInvariant);
    private static readonly Regex RxSpeedBadge = new(@"^Speed (?<n>[0-9]+(?:\.[0-9]+)?)×$", RegexOptions.CultureInvariant);
    private static readonly Regex RxCarried = new(@"^(?<n>\d+) carried$", RegexOptions.CultureInvariant);
    private static readonly Regex RxMenuByline = new(@"^menu (?<ver>[0-9.]+) · by Rias$", RegexOptions.CultureInvariant);
    private static readonly Regex RxBackpackHint = new(@"^<color=#9a948c>(?<key>.+?) = search · Alt\+1-5 = Weapons, Food, Crafting, Clothes, Ammo</color>$", RegexOptions.CultureInvariant);
    private static readonly Regex RxBackpackTyping = new(@"^Search: <b>(?<q>.*?)</b><color=#c4a8ff>\|</color>   <color=#9a948c>(?<hint>.*?) · Esc = done</color>$", RegexOptions.CultureInvariant);
    private static readonly Regex RxFpsSizeHud = new(@"^(?<pre><size=26><b>)(?<n>\d+)</b></size> <color=#c4a8ff>FPS</color>$", RegexOptions.CultureInvariant);
    private static readonly Regex RxAutosaveWait = new(@"^autosave waiting: (?<reason>.+)$", RegexOptions.CultureInvariant);
    private static readonly Regex RxSaveTime = new(@"^(?<auto>autosaved|saved) (?<time>\d{2}:\d{2})$", RegexOptions.CultureInvariant);
    private static readonly Regex RxDropping = new(@"^Dropping (?<n>\d+)$", RegexOptions.CultureInvariant);
    private static readonly Regex RxMinutes = new(@"^(?<n>\d+) min$", RegexOptions.CultureInvariant);
    private static readonly Regex RxSpotName = new(@"^Spot (?<n>\d+)$", RegexOptions.CultureInvariant);
    private static readonly Regex RxBackupRow = new(@"^(?<date>.+?)\s+·\s+save (?<id>.+)$", RegexOptions.CultureInvariant);
    private static readonly Regex RxLoadedCount = new(@"^(?<n>\d+) loaded$", RegexOptions.CultureInvariant);
    private static readonly Regex RxNumKey = new(@"^Num (?<n>\d+)$", RegexOptions.CultureInvariant);

    private static string TranslateDynamic(string text, int depth)
    {
        Match m;

        if ((m = RxFoundFor.Match(text)).Success)
            return $"找到 {m.Groups["n"].Value} 项：“{m.Groups["q"].Value}”";
        if ((m = RxFoundNext.Match(text)).Success)
            return $"找到 {m.Groups["n"].Value} 项 · 回车 = 下一个";
        if ((m = RxFoundOnly.Match(text)).Success)
            return $"找到 {m.Groups["n"].Value} 项";
        if ((m = RxMoreClash.Match(text)).Success)
            return $"+ 另有 {m.Groups["n"].Value} 处按键冲突";
        if ((m = RxClash.Match(text)).Success)
        {
            var whoParts = m.Groups["who"].Value.Split(new[] { " and " }, StringSplitOptions.None);
            for (var i = 0; i < whoParts.Length; i++)
                whoParts[i] = TrDepth(whoParts[i], depth + 1);
            var who = string.Join(" 和 ", whoParts);
            return $"<color=#f0dca4>按键冲突：{TrDepth(m.Groups["key"].Value, depth + 1)} 同时被 {who} 用于其他设置</color>";
        }
        if ((m = RxPressKey.Match(text)).Success)
            return $"{m.Groups["pre"].Value}请为 <b>{TrDepth(m.Groups["label"].Value, depth + 1)}</b> 按下按键……   Ctrl、Shift 或 Alt + 按键可组成组合键 · Esc = 取消 · Delete = 清除按键";
        if ((m = RxFlyTag.Match(text)).Success)
            return $"<b><color=#{m.Groups["c"].Value}>飞行中</color></b> · 速度 {m.Groups["n"].Value}";
        if ((m = RxFpsTag.Match(text)).Success)
            return $"{m.Groups["pre"].Value}{m.Groups["n"].Value}</color></b> 帧率";
        if ((m = RxKmhTag.Match(text)).Success)
            return $"{m.Groups["pre"].Value}{m.Groups["n"].Value}</color></b> 公里/小时";

        if ((m = RxLogsTag.Match(text)).Success)
            return TranslateLogsHud(m, depth);

        if ((m = RxArrow.Match(text)).Success)
        {
            var left = TranslateCountList(m.Groups["left"].Value, depth);
            var item = TranslateName(m.Groups["item"].Value);
            return $"{left} → {m.Groups["n"].Value} {item}";
        }
        if ((m = RxStash.Match(text)).Success)
            return $"储物：{m.Groups["n"].Value} {TranslateName(m.Groups["item"].Value)}";

        if ((m = RxMainTag.Match(text)).Success)
            return $"{TrDepth(m.Groups["name"].Value, depth + 1)}  <size=10><color=#B9A6FF>主要</color></size>";
        if ((m = RxSpeedBadge.Match(text)).Success)
            return $"速度 {m.Groups["n"].Value}×";
        if ((m = RxCarried.Match(text)).Success)
            return $"已收纳 {m.Groups["n"].Value} 件";
        if ((m = RxLoadedCount.Match(text)).Success)
            return $"已加载 {m.Groups["n"].Value} 个";
        if ((m = RxNumKey.Match(text)).Success)
            return $"小键盘 {m.Groups["n"].Value}";
        if ((m = RxMenuByline.Match(text)).Success)
            return $"菜单 {m.Groups["ver"].Value} · 作者：Rias";
        if ((m = RxBackpackHint.Match(text)).Success)
            return $"<color=#9a948c>{TrDepth(m.Groups["key"].Value, depth + 1)} = 搜索 · Alt+1-5 = 武器、食物、制作材料、衣物、弹药</color>";
        if ((m = RxBackpackTyping.Match(text)).Success)
            return $"搜索：<b>{m.Groups["q"].Value}</b><color=#c4a8ff>|</color>   <color=#9a948c>{TrDepth(m.Groups["hint"].Value, depth + 1)} · Esc = 完成</color>";
        if ((m = RxFpsSizeHud.Match(text)).Success)
            return $"{m.Groups["pre"].Value}{m.Groups["n"].Value}</b></size> <color=#c4a8ff>帧率</color>";
        if ((m = RxAutosaveWait.Match(text)).Success)
            return $"等待自动存档：{TrDepth(m.Groups["reason"].Value, depth + 1)}";
        if ((m = RxSaveTime.Match(text)).Success)
            return (m.Groups["auto"].Value == "autosaved" ? "已自动存档 " : "已存档 ") + m.Groups["time"].Value;
        if ((m = RxDropping.Match(text)).Success)
            return $"正在丢弃 {m.Groups["n"].Value} 个";
        if ((m = RxMinutes.Match(text)).Success)
            return $"{m.Groups["n"].Value} 分钟";
        if ((m = RxSpotName.Match(text)).Success)
            return $"位置 {m.Groups["n"].Value}";
        if ((m = RxBackupRow.Match(text)).Success)
            return $"{m.Groups["date"].Value} · 存档 {m.Groups["id"].Value}";

        if ((m = RxTaskDist.Match(text)).Success)
            return $"{TrDepth(m.Groups["task"].Value, depth + 1)} · {m.Groups["dist"].Value} 米外";
        if ((m = RxDistM.Match(text)).Success)
            return $"{m.Groups["dist"].Value} 米";
        if ((m = RxLastSaved.Match(text)).Success)
            return $"上次存档：{m.Groups["n"].Value} 分钟前";
        if ((m = RxNotSaved.Match(text)).Success)
            return $"已有 {m.Groups["n"].Value} 分钟未存档 · 按 F6 存档";
        if ((m = RxSpawned.Match(text)).Success)
            return $"已生成 {m.Groups["n"].Value}× {TranslateName(m.Groups["item"].Value)}";
        if ((m = RxCarryUpTo.Match(text)).Success)
            return $"{TranslateName(m.Groups["item"].Value)}携带上限：";
        if ((m = RxNormal.Match(text)).Success)
            return $"正常 {m.Groups["n"].Value}";
        if ((m = RxInPocket.Match(text)).Success)
            return $"{TranslateName(m.Groups["item"].Value)}已收入载具收纳";
        if ((m = RxInHands.Match(text)).Success)
            return $"{TranslateName(m.Groups["item"].Value)}已在手中 · 像平常一样放置";
        if ((m = RxBrought.Match(text)).Success)
            return $"已将它带到 {m.Groups["n"].Value} 米处";
        if ((m = RxTimeSet.Match(text)).Success)
            return $"时间已设为 {m.Groups["hh"].Value}:{m.Groups["mm"].Value}";
        if ((m = RxWeather.Match(text)).Success)
            return $"天气：{TrDepth(m.Groups["w"].Value, depth + 1)}";
        if ((m = RxKelvins.Match(text)).Success)
            return $"这里有 {m.Groups["n"].Value} 位凯文";
        if ((m = RxIsHere.Match(text)).Success)
            return $"{TrDepth(m.Groups["name"].Value, depth + 1)}在这里";
        if ((m = RxNotFound.Match(text)).Success)
            return $"未找到{TrDepth(m.Groups["name"].Value, depth + 1)}";
        if ((m = RxHealed.Match(text)).Success)
            return $"已治疗{TrDepth(m.Groups["name"].Value, depth + 1)}";
        if ((m = RxCouldNotHeal.Match(text)).Success)
            return $"无法治疗{TrDepth(m.Groups["name"].Value, depth + 1)}";
        if ((m = RxBackpackNone.Match(text)).Success)
        {
            var what = m.Groups["what"].Value switch
            {
                "Weapons" => "武器",
                "Food" => "食物",
                "Crafting" => "制作材料",
                "Clothes" => "衣物",
                "Ammo" => "弹药",
                _ => m.Groups["what"].Value,
            };
            return $"背包中没有{what}";
        }
        if ((m = RxOrderNum.Match(text)).Success)
        {
            var b = TrDepth(m.Groups["base"].Value, depth + 1);
            return $"{b} {m.Groups["n"].Value}";
        }
        if ((m = RxStay.Match(text)).Success)
            return $"待在{TranslateName(m.Groups["rest"].Value)}";
        if ((m = RxColonLabel.Match(text)).Success)
        {
            var l = TrDepth(m.Groups["left"].Value, depth + 1);
            var r = TrDepth(m.Groups["right"].Value, depth + 1);
            if (l != m.Groups["left"].Value || r != m.Groups["right"].Value)
                return $"{l}: {r}";
            return null;
        }
        if ((m = RxNameCount.Match(text)).Success)
        {
            var name = TranslateName(m.Groups["name"].Value);
            if (name != m.Groups["name"].Value)
                return $"{name} {m.Groups["n"].Value}";
            return null;
        }
        if ((m = RxCountName.Match(text)).Success)
        {
            var name = TranslateName(m.Groups["name"].Value);
            if (name != m.Groups["name"].Value)
                return $"{m.Groups["n"].Value} {name}";
            return null;
        }

        return null;
    }

    private static string TranslateLogsHud(Match m, int depth)
    {
        var value = m.Groups["value"].Value;
        var vm = RxLogHeld.Match(value);
        string zhValue;
        if (vm.Success)
            zhValue = $"{TranslateName(vm.Groups["name"].Value.Trim())} <b><color=#c4a8ff>{vm.Groups["n"].Value}</color></b>";
        else
            zhValue = TrDepth(value, depth + 1);

        var more = m.Groups["more"].Value;
        var sbMore = new System.Text.StringBuilder();
        if (!string.IsNullOrEmpty(more))
        {
            // more 的格式：("  ·  " + 列表)* + ("  (put away)")?
            const string PutAway = "  (put away)";
            var stowed = more.EndsWith(PutAway, StringComparison.Ordinal);
            if (stowed)
                more = more.Substring(0, more.Length - PutAway.Length);

            if (more.Length > 0)
            {
                // 去掉开头的分隔符再逐项处理
                var body = more.StartsWith("  ·  ", StringComparison.Ordinal) ? more.Substring("  ·  ".Length) : more;
                var parts = body.Split(new[] { "  ·  " }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var part in parts)
                {
                    var p = part.Trim();
                    var done = TrDepth(p, depth + 1);
                    if (done == p)
                    {
                        // "Half log 3" 形式（名称在前、数量在后）
                        var nm = RxNameCount.Match(p);
                        if (nm.Success)
                        {
                            var nn = TranslateName(nm.Groups["name"].Value);
                            if (nn != nm.Groups["name"].Value)
                                done = $"{nn} {nm.Groups["n"].Value}";
                        }
                    }
                    sbMore.Append("  ·  ").Append(done);
                }
            }

            if (stowed)
                sbMore.Append("  （已收起）");
        }

        return $"{zhValue} · {m.Groups["total"].Value} / {m.Groups["cap"].Value}{sbMore}";
    }

    private static string TranslateCountList(string text, int depth)
    {
        var parts = text.Split(new[] { ", " }, StringSplitOptions.None);
        var outParts = new List<string>();
        foreach (var part in parts)
        {
            var m = RxCountName.Match(part.Trim());
            if (m.Success)
            {
                var name = TranslateName(m.Groups["name"].Value);
                outParts.Add($"{m.Groups["n"].Value} {name}");
            }
            else
            {
                var t = TrDepth(part.Trim(), depth + 1);
                outParts.Add(t);
            }
        }
        return string.Join("、", outParts);
    }

    private static string TranslateName(string name)
    {
        if (string.IsNullOrEmpty(name))
            return name;
        var key = name.Trim();
        var t = TrDepth(key, 0);
        if (t != key)
            return t;
        return TranslateItemName(key);
    }

    private static string TranslateComposite(string text, int depth)
    {
        if (text.StartsWith("NEBULA  ", StringComparison.Ordinal))
        {
            var tail = text.Substring("NEBULA  ".Length);
            var parts = tail.Split(new[] { " · " }, StringSplitOptions.None);
            for (var i = 0; i < parts.Length; i++)
                parts[i] = TrDepth(parts[i], depth + 1);
            return "NEBULA  " + string.Join(" · ", parts);
        }

        if (text.Contains(" › ", StringComparison.Ordinal))
        {
            var parts = text.Split(new[] { " › " }, StringSplitOptions.None);
            var changed = false;
            for (var i = 0; i < parts.Length; i++)
            {
                var lead = parts[i].Length - parts[i].TrimStart().Length;
                var trail = parts[i].Length - parts[i].TrimEnd().Length;
                var core = parts[i].Trim();
                var tr = TrDepth(core, depth + 1);
                if (tr != core)
                {
                    parts[i] = parts[i].Substring(0, lead) + tr + (trail > 0 ? parts[i].Substring(parts[i].Length - trail) : "");
                    changed = true;
                }
            }
            if (changed)
                return string.Join(" › ", parts);
        }

        if (text.Contains(" · ", StringComparison.Ordinal))
        {
            var parts = text.Split(new[] { " · " }, StringSplitOptions.None);
            var changed = false;
            for (var i = 0; i < parts.Length; i++)
            {
                var core = parts[i].Trim();
                var tr = TrDepth(core, depth + 1);
                if (tr != core)
                {
                    parts[i] = parts[i].Replace(core, tr);
                    changed = true;
                }
            }
            if (changed)
                return string.Join(" · ", parts);
        }

        return null;
    }

    private static string TrDepth(string text, int depth)
    {
        if (string.IsNullOrEmpty(text) || depth > 8)
            return text;
        if (_cache.TryGetValue(text, out var cached))
            return cached;
        var result = Translate(text, depth);
        _cache[text] = result;
        return result;
    }
}
