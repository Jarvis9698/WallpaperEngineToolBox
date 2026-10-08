using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.核心.界面;
using _壁纸引擎工具箱.扩展;
using _壁纸引擎工具箱.扩展.界面;
using _壁纸引擎工具箱.核心.本地化系统;

namespace _壁纸引擎工具箱演示.页面;

/// <summary>
/// 对话框视图模型：文本通知（图标类型、按钮结构、按钮样式）与表单对话框（带校验）
/// <para>是否可拖拽 / 可快捷关闭 / 可调尺寸 / 全屏 由页上开关决定，弹出时透传给组件</para>
/// <para>说明与按钮文本由《本地化》标记扩展自动刷新；对话框内容在弹出时按当前语言取值，故本类不订阅《当语言更新后事件》</para>
/// </summary>
[视图定位器注册视图(typeof(对话框视图))]
internal partial class 对话框视图模型 : ObservableObject
{
    private readonly 演示表单模型 _表单 = new();

    [ObservableProperty]
    private bool _若可拖拽;

    [ObservableProperty]
    private bool _若可快捷关闭;

    [ObservableProperty]
    private bool _若可调尺寸;

    [ObservableProperty]
    private bool _若为全屏;

    [ObservableProperty]
    private string _询问结果 = string.Empty;

    [ObservableProperty]
    private string _表单结果 = string.Empty;

    public IRelayCommand<枚举_图标类型> 弹出图标对话框命令 { get; }
    public IRelayCommand 弹出询问对话框命令 { get; }
    public IRelayCommand 弹出主按钮对话框命令 { get; }
    public IAsyncRelayCommand 弹出表单对话框命令 { get; }

    public 对话框视图模型()
    {
        弹出图标对话框命令 = new RelayCommand<枚举_图标类型>(弹出图标对话框);
        弹出询问对话框命令 = new RelayCommand(弹出询问对话框);
        弹出主按钮对话框命令 = new RelayCommand(弹出主按钮对话框);
        弹出表单对话框命令 = new AsyncRelayCommand(弹出表单对话框_异步);
    }

    /// <summary>按图标类型弹单按钮对话框</summary>
    private void 弹出图标对话框(枚举_图标类型 图标类型)
    {
        对话框.弹出文本通知对话框_免等待_覆盖式(
            本地化管理器.获取本地化文本(本地化键_演示.对话框_图标标题),
            本地化管理器.获取本地化文本(本地化键_演示.对话框_图标内容),
            若为全屏: 若为全屏,
            若可拖拽: 若可拖拽,
            若可快捷关闭: 若可快捷关闭,
            若可调尺寸: 若可调尺寸,
            图标类型: 图标类型);
    }

    /// <summary>双按钮 + 回调（确定返回 false 则保持打开）</summary>
    private void 弹出询问对话框()
    {
        对话框.弹出文本通知对话框_免等待_覆盖式(
            本地化管理器.获取本地化文本(本地化键_演示.对话框_询问标题),
            本地化管理器.获取本地化文本(本地化键_演示.对话框_询问内容, new 词条引用(本地化键_演示.对话框_删除对象)),
            确定回调: 当询问确定时,
            取消回调: 当询问取消时,
            若为全屏: 若为全屏,
            若可拖拽: 若可拖拽,
            若可快捷关闭: 若可快捷关闭,
            若可调尺寸: 若可调尺寸,
            图标类型: 枚举_图标类型.询问,
            按钮结构: 枚举_对话框按钮结构.双按钮);
    }

    /// <summary>确定按钮样式演示（二级）</summary>
    private void 弹出主按钮对话框()
    {
        对话框.弹出文本通知对话框_免等待_覆盖式(
            本地化管理器.获取本地化文本(本地化键_演示.对话框_主按钮标题),
            本地化管理器.获取本地化文本(本地化键_演示.对话框_主按钮内容),
            若为全屏: 若为全屏,
            若可拖拽: 若可拖拽,
            若可快捷关闭: 若可快捷关闭,
            若可调尺寸: 若可调尺寸,
            图标类型: 枚举_图标类型.信息,
            确定按钮样式: 枚举_按钮样式.二级);
    }

    /// <summary>表单对话框：正文换成自定义表单，确定回调里做校验</summary>
    private async Task 弹出表单对话框_异步()
    {
        _表单.校验提示 = string.Empty;

        await 对话框.弹出表单对话框_覆盖式_异步(
            _表单,
            本地化管理器.获取本地化文本(本地化键_演示.对话框_表单弹窗标题),
            确定回调: 当表单确定时,
            取消回调: 当表单取消时,
            若为全屏: 若为全屏,
            若可拖拽: 若可拖拽,
            若可快捷关闭: 若可快捷关闭,
            若可调尺寸: 若可调尺寸,
            图标类型: 枚举_图标类型.信息);
    }

    /// <summary>校验：名称必填；不通过返回 false，对话框保持打开</summary>
    private bool 当表单确定时()
    {
        if (string.IsNullOrWhiteSpace(_表单.名称))
        {
            _表单.校验提示 = 本地化管理器.获取本地化文本(本地化键_演示.对话框_表单校验);
            return false;
        }

        表单结果 = 本地化管理器.获取本地化文本(本地化键_演示.对话框_表单已提交, _表单.名称);
        return true;
    }

    private void 当表单取消时()
    {
        表单结果 = 本地化管理器.获取本地化文本(本地化键_演示.对话框_表单已取消);
    }

    private bool 当询问确定时()
    {
        询问结果 = 本地化管理器.获取本地化文本(本地化键_演示.对话框_已确定);
        return true;
    }

    private void 当询问取消时()
    {
        询问结果 = 本地化管理器.获取本地化文本(本地化键_演示.对话框_已取消);
    }
}
