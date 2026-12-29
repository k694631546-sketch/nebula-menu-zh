namespace NebulaMenuZh;

/// <summary>
/// 提供两阶段翻译：
/// 1) 先做忽略大小写的整串精确匹配；
/// 2) 仅对「含非字母字符」的键做最长优先的片段替换，避免短单词（如 On/To/All/Log/Key）
///    作为子串污染其他文本（例如 "On" 污染 "Options"、"Log" 污染 "Dialog"）。
/// 词典由 <see cref="ZhDict.Entries"/> 编译期内嵌，不依赖任何运行时 JSON 库。
/// </summary>
internal static class Localization
{
    private static Dictionary<string, string> _zh;
    private static Dictionary<string, string> _zhExact;
    private static string[] _zhFragKeys;
    private static readonly Dictionary<string, string> _cache = new(StringComparer.Ordinal);

    public static int Count => _zh != null ? _zh.Count : 0;

    public static void Init()
    {
        var dict = ZhDict.Entries;
        if (dict.Count == 0)
            return;

        _zh = dict;
        _zhExact = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var frags = new List<string>();

        foreach (var kv in dict)
        {
            _zhExact[kv.Key] = kv.Value;
            if (!IsWord(kv.Key))
                frags.Add(kv.Key);
        }

        // 片段键按长度降序，保证长片段优先替换
        frags.Sort((a, b) => b.Length.CompareTo(a.Length));
        _zhFragKeys = frags.ToArray();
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

    public static string Tr(string text)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        if (_cache.TryGetValue(text, out var cached))
            return cached;

        var result = text;
        if (_zh != null)
        {
            if (_zhExact.TryGetValue(text, out var exact))
            {
                result = exact;
            }
            else
            {
                // 只有文本含英文字母才可能命中片段键
                var hasAsciiLetter = false;
                foreach (var c in text)
                {
                    if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z'))
                    {
                        hasAsciiLetter = true;
                        break;
                    }
                }

                if (hasAsciiLetter && _zhFragKeys != null)
                {
                    foreach (var key in _zhFragKeys)
                    {
                        var zh = _zh[key];
                        if (zh.Length == 0)
                            continue;

                        var idx = 0;
                        while ((idx = result.IndexOf(key, idx, StringComparison.OrdinalIgnoreCase)) >= 0)
                        {
                            result = result.Substring(0, idx) + zh + result.Substring(idx + key.Length);
                            idx += zh.Length;
                        }
                    }
                }
            }
        }

        _cache[text] = result;
        return result;
    }
}
