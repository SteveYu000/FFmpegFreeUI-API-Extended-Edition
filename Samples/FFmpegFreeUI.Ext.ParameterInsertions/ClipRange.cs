using System.Globalization;
using System.Text.RegularExpressions;
using FFmpegFreeUI.Ext.PluginSdk;

namespace ParameterInsertions;

// 只预览填写的时间差，不写回入点、出点，也不启动编码。
internal sealed class ClipRange
{
    public Control? Start { get; set; }
    public Control? End { get; set; }
    public IExtComboBox? Unit { get; set; }
    public IExtTextBox? Result { get; set; }

    public void Refresh(object? sender = null, EventArgs? args = null)
    {
        if (Start is null || End is null || Unit is null || Result is null) return;
        Result.Text = Describe(Start.Text.Trim(), End.Text.Trim(), Unit.Text);
    }

    internal static string Describe(string start, string end, string unit)
    {
        if (end.Length == 0) return "请填写出点";
        if (Milliseconds(start.Length == 0 ? "0:00:00" : start) is not long from ||
            Milliseconds(end) is not long to) return "请用 时:分:秒.毫秒";
        if (to <= from) return "出点应晚于入点";

        long ms = to - from;
        return unit switch
        {
            "毫秒" => $"{ms} ms",
            "秒" => FormattableString.Invariant($"{ms / 1000m:0.###} s"),
            _ => $"{ms / 3600000:00}:{ms / 60000 % 60:00}:{ms / 1000 % 60:00}.{ms % 1000:000}"
        };
    }

    private static long? Milliseconds(string text)
    {
        // 时长可以超过 24 小时。小数点后 1、2、3 位分别表示十分秒、百分秒、毫秒。
        var match = Regex.Match(text, @"^([0-9]{1,8}):([0-5][0-9]):([0-5][0-9])(?:\.([0-9]{1,3}))?$");
        if (!match.Success) return null;
        long Part(int i) => long.Parse(match.Groups[i].Value, CultureInfo.InvariantCulture);
        var fraction = int.Parse(match.Groups[4].Value.PadRight(3, '0'), CultureInfo.InvariantCulture);
        return ((Part(1) * 60 + Part(2)) * 60 + Part(3)) * 1000 + fraction;
    }
}
