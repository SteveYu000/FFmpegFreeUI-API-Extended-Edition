using System.Drawing;

namespace FFmpegFreeUI.Ext.PluginSdk;

/// <summary>文字的深色设计值。宿主负责浅色转换和禁用状态，null 或 Color.Empty 表示沿用预设。</summary>
public abstract class ExtTextAppearanceOptions
{
    /// <summary>正文颜色，优先于按钮或标签的 Tone。文本视图仅支持 Plain。</summary>
    public Color? ForeColor { get; set; }
    /// <summary>正文字号（磅），范围 1 到 96。字体家族、DPI 和应用倍率仍由宿主管理。</summary>
    public float? FontSizeInPoints { get; set; }
}

/// <summary>自定义主文字。返回原始覆盖值，设置 null 恢复宿主样式。文本视图仅 Plain 可设色。选择和禁用状态仍由宿主绘制。</summary>
public interface IExtTextAppearance
{
    /// <summary>深色主题的正文颜色。null 或 Color.Empty 清除覆盖，按钮和标签恢复当前 Tone。</summary>
    Color? ForeColor { get => null; set => throw new NotSupportedException(); }
    /// <summary>字号（磅，1 到 96）。null 恢复预设字号。不会改变宿主字体家族。</summary>
    float? FontSizeInPoints { get => null; set => throw new NotSupportedException(); }
}

/// <summary>改变外观不修改值、选择或触发值事件。</summary>
public interface IExtInputAppearance
{
    /// <summary>框内前缀前景色。null 或 Color.Empty 恢复宿主预设。</summary>
    Color? PrefixForeColor { get => null; set => throw new NotSupportedException(); }
}
