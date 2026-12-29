namespace FFmpegFreeUI.Ext.PluginSdk;

/// <summary>参数面板允许的相对位置。查询可返回组合，注册时只能选一个方向。</summary>
[Flags]
public enum ExtParameterPosition
{
    /// <summary>目标无可用位置，或尚未登记。</summary>
    None = 0,
    /// <summary>目标左侧。同行放不下时移至组下方。</summary>
    Left = 1,
    /// <summary>目标右侧。同行放不下时移至组下方。</summary>
    Right = 2,
    /// <summary>整组上方，包含与输入框对齐的标题行。</summary>
    Above = 4,
    /// <summary>整组下方，包含与输入框对齐的说明行。</summary>
    Below = 8
}

/// <summary>
/// 原生参数面板的相对位置注册表。按当前宿主的参数控件目录发现目标。
/// 不改变原控件的父容器、值、事件或预设行为。每个面板实例分别创建、布局和清理。
/// </summary>
public interface IExtParameterInsertionRegistry
{
    /// <summary>
    /// 查询控件描述符的 AnchorId 或质量页原生控件锚点。只开放支持的参数行，
    /// 独立窗口、手动分宽区域和列表内部返回 None。支持左右不保证当前宽度能同行显示。
    /// </summary>
    ExtParameterPosition GetPositions(string anchorId);

    /// <summary>
    /// 通过现有 UI 工厂注册，使用 Default 模式，返回未挂载的新控件，例如主题按钮或下拉框。
    /// 与 Ui.Register 共用插件内 ID；相同目标和方向按 Order、插件 ID、扩展 ID 排序。
    /// 自动为目标声明共享的 OrderedTransform 资源，不能与其他插件的独占替换并用。
    /// ContainerControl 为 null，宿主管理位置、换行与显隐。不要手动调整父子关系或停靠。
    /// </summary>
    /// <param name="extension">使用控件锚点，工厂不得返回 null。可选 Cleanup 负责解除外部订阅。</param>
    /// <param name="position">GetPositions 返回值中包含的单个方向。</param>
    /// <param name="preferredWidth">首选宽度，100% 逻辑像素，0 为自动。范围 0 到 65535。</param>
    /// <returns>释放后移除所有实例并清理扩展。</returns>
    IDisposable RegisterControl(ExtPluginUiExtension extension, ExtParameterPosition position, int preferredWidth = 0);
}
