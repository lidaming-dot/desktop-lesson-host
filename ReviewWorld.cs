// 新增的内存环境。事件、窗口、进程及语音记录只属于当前演练。
namespace LessonReview;

internal readonly record struct Size(int Width, int Height);
internal readonly record struct Point(int X, int Y);
internal enum DockStyle { Fill }
internal enum SceneStyle { Minimized }
internal sealed class FormClosingEventArgs : EventArgs { }

internal class LessonControl
{
    internal List<LessonControl> Controls { get; } = [];
}

internal sealed class ReadingButton(string text) : LessonControl
{
    internal event EventHandler Click;
    internal string Text { get; set; } = text;
    internal void Press() => Click?.Invoke(this, EventArgs.Empty);
}

internal sealed class Panel : LessonControl
{
    internal event EventHandler Resize;
    internal IntPtr Handle { get; } = new(17);
    internal DockStyle Dock { get; set; }
    internal Point Location { get; set; }
    internal Size Size { get; set; }
    internal Size ClientSize => Size;

    internal void Change(Size size)
    {
        Size = size;
        Resize?.Invoke(this, EventArgs.Empty);
    }
}

internal class LessonForm : LessonControl
{
    protected event EventHandler Load;
    protected event EventHandler<FormClosingEventArgs> FormClosing;
    protected event EventHandler Resize;
    internal void Open() => Load?.Invoke(this, EventArgs.Empty);
    internal void Close() => FormClosing?.Invoke(this, new FormClosingEventArgs());
    internal void RefreshLayout() => Resize?.Invoke(this, EventArgs.Empty);
}

internal partial class Form1
{
    private readonly ReviewWorld world;
    private readonly Panel unityPanel = new();
    private WindowPort NativeMethods => world.Windows;
    private ReadingPort SpeechHelper => world.Speech;
    internal void ResizePanel(int width, int height) => unityPanel.Change(new Size(width, height));
    internal void BindReading() => AddSpeechToAllButtons();
}

internal sealed class ReadingPort
{
    internal List<string> Lines { get; } = [];
    internal void Speak(string text) => Lines.Add(text);
}

internal sealed record SceneStart
{
    public string FileName { get; init; }
    public SceneStyle WindowStyle { get; init; }
    public bool UseShellExecute { get; init; }
    public bool CreateNoWindow { get; init; }
}

internal sealed class ReviewWorld
{
    internal bool Available { get; init; } = true;
    internal bool FailStart { get; init; }
    internal int ReadyAtPoll { get; init; } = 1;
    internal int ExitAtPoll { get; init; }
    internal int ExitAfterMs { get; init; } = 100;
    internal int ElapsedMs { get; private set; }
    internal List<string> Notes { get; } = [];
    internal ReadingPort Speech { get; } = new();
    internal WindowPort Windows { get; } = new();
    internal SceneProcess Process { get; private set; }
    internal SceneStart Requested { get; private set; }

    internal bool FileExists(string name) => Available && name == "virtual-lesson";

    internal SceneProcess Start(SceneStart options)
    {
        Requested = options;
        Process = FailStart ? null : new SceneProcess(this);
        return Process;
    }

    internal void Note(string message) => Notes.Add(message);
    internal void Delay(int millis) => ElapsedMs += millis;
}

internal sealed class SceneProcess(ReviewWorld world)
{
    internal bool HasExited { get; private set; }
    internal bool Forced { get; private set; }
    internal int Polls { get; private set; }
    internal int CloseRequests { get; private set; }
    internal int WaitLimit { get; private set; }
    internal int FinalWaits { get; private set; }
    internal IntPtr MainWindowHandle =>
        !HasExited && Polls >= world.ReadyAtPoll ? new IntPtr(23) : IntPtr.Zero;

    internal void Refresh()
    {
        Polls++;
        if (Polls == world.ExitAtPoll) HasExited = true;
    }

    internal void CloseMainWindow() => CloseRequests++;

    internal bool WaitForExit(int millis)
    {
        WaitLimit = millis;
        if (world.ExitAfterMs <= millis) HasExited = true;
        return HasExited;
    }

    internal void MarkForcedExit() => Forced = HasExited = true;
    internal void WaitForExit() => FinalWaits++;
}

internal sealed class WindowPort
{
    // 只是用于测试位操作的互异标志与本进程数字标记。
    internal readonly int GWL_STYLE = 1, WS_CAPTION = 2, WS_THICKFRAME = 4, SW_RESTORE = 8;
    internal int Style { get; private set; } = 2 | 4 | 16;
    internal IntPtr ByTitle { get; set; }
    internal IntPtr Parent { get; private set; }
    internal IntPtr Child { get; private set; }
    internal int Lookups { get; private set; }
    internal List<Size> Moves { get; } = [];
    internal List<string> Calls { get; } = [];

    internal IntPtr FindWindow(string unused, string title)
    {
        Lookups++;
        return title == "sample-view" ? ByTitle : IntPtr.Zero;
    }

    internal void ShowWindow(IntPtr view, int action) => Calls.Add("显示");
    internal void SetForegroundWindow(IntPtr view) => Calls.Add("前置");
    internal int GetWindowLong(IntPtr view, int selector) => Style;

    internal void SetWindowLong(IntPtr view, int selector, int style)
    {
        Style = style;
        Calls.Add("去边框");
    }

    internal void SetParent(IntPtr child, IntPtr parent)
    {
        Parent = parent;
        Child = child;
        Calls.Add("嵌入");
    }

    internal void MoveWindow(IntPtr view, int x, int y, int width, int height, bool repaint)
    {
        if (view != Child || x != 0 || y != 0 || !repaint)
            throw new InvalidOperationException("调整尺寸时使用了不匹配的窗口或坐标");
        Moves.Add(new Size(width, height));
        Calls.Add("调整尺寸");
    }
}
