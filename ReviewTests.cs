// 新增特征测试。对照两份原样例的方法调用，不要求操作系统创建窗口。
namespace LessonReview;

internal static class ReviewTests
{
    private static void Check(bool condition, string detail)
    {
        if (!condition) throw new InvalidOperationException(detail);
    }

    internal static int Run()
    {
        (string Name, Action Test)[] tests =
        [
            ("没有场景时不启动", Missing),
            ("创建失败时不等待", CannotStart),
            ("等待两轮后嵌入并去掉边框", Delayed),
            ("第 30 轮到达仍可用", LastPoll),
            ("第 31 轮到达时已超时", Timeout),
            ("等待期间退出就停止检查", EarlyExit),
            ("可以按标题取得窗口", Fallback),
            ("首次嵌入与两种尺寸事件的调用顺序", ResizeSequence),
            ("已退出的窗口不再缩放", IgnoreAfterClose),
            ("关闭等待等于上限时正常退出", Graceful),
            ("关闭超过上限时标记强制退出", Forced),
            ("只绑定直接按钮并读出点击时文字", DirectChildren),
            ("重复绑定会产生两条朗读请求", DuplicateBinding)
        ];
        int failures = 0;
        foreach ((string name, Action test) in tests)
        {
            try
            {
                test();
                Console.WriteLine($"通过  {name}");
            }
            catch (Exception error)
            {
                failures++;
                Console.Error.WriteLine($"失败  {name}，{error.Message}");
            }
        }
        Console.WriteLine($"{tests.Length - failures}/{tests.Length} 项通过");
        return failures == 0 ? 0 : 1;
    }

    private static void Missing()
    {
        var world = new ReviewWorld { Available = false };
        var form = new Form1(world);
        form.Open();
        form.Close();
        Check(world.Requested is null && world.Windows.Calls.Count == 0, "不应创建场景");
    }

    private static void CannotStart()
    {
        var world = new ReviewWorld { FailStart = true };
        var form = new Form1(world);
        form.Open();
        form.ResizePanel(640, 360);
        form.Close();
        Check(world.Requested is not null && world.Process is null, "没有进入启动失败分支");
        Check(world.ElapsedMs == 0 && world.Windows.Moves.Count == 0, "失败后继续等待或移动");
    }

    private static void Delayed()
    {
        var world = new ReviewWorld { ReadyAtPoll = 3 };
        new Form1(world).Open();
        Check(world.Requested is { UseShellExecute: false, CreateNoWindow: true,
            WindowStyle: SceneStyle.Minimized }, "启动选项发生变化");
        Check(world.Process.Polls == 3 && world.ElapsedMs == 1000, "等待次数错误");
        Check(world.Windows.Lookups == 2, "标题回退次数错误");
        Check(world.Windows.Child == world.Process.MainWindowHandle && world.Windows.Parent != IntPtr.Zero,
              "没有绑定对应窗口");
        Check(world.Windows.Style == 16, "没有保留无关样式位");
        Check(world.Windows.Calls.SequenceEqual(["显示", "前置", "去边框", "嵌入"]), "调用顺序错误");
    }

    private static void LastPoll()
    {
        var world = new ReviewWorld { ReadyAtPoll = 30 };
        new Form1(world).Open();
        Check(world.ElapsedMs == 14500 && world.Windows.Parent != IntPtr.Zero, "漏掉可用的最后一次检查");
    }

    private static void Timeout()
    {
        var world = new ReviewWorld { ReadyAtPoll = 31 };
        var form = new Form1(world);
        form.Open();
        form.ResizePanel(300, 200);
        Check(world.Process.Polls == 30 && world.ElapsedMs == 15000, "未按原上限等待");
        Check(world.Windows.Calls.Count == 0 && world.Windows.Moves.Count == 0, "移动了无效窗口");
        form.Close();
        Check(world.Process.HasExited, "尚有未关闭的独立场景");
    }

    private static void EarlyExit()
    {
        var world = new ReviewWorld { ReadyAtPoll = 4, ExitAtPoll = 2 };
        var form = new Form1(world);
        form.Open();
        form.Close();
        Check(world.ElapsedMs == 500 && world.Process.CloseRequests == 0, "退出后继续处理");
        Check(world.Windows.Parent == IntPtr.Zero, "提前退出却已嵌入");
    }

    private static void Fallback()
    {
        var world = new ReviewWorld { ReadyAtPoll = 9 };
        world.Windows.ByTitle = new IntPtr(81);
        var form = new Form1(world);
        form.Open();
        form.ResizePanel(320, 200);
        Check(world.Windows.Child == new IntPtr(81) && world.Windows.Lookups == 2, "回退位置错误");
        Check(world.Windows.Moves.Single() == new Size(320, 200), "标题回退后未调整尺寸");
    }

    private static void ResizeSequence()
    {
        var world = new ReviewWorld();
        var form = new Form1(world);
        form.ResizePanel(620, 460);
        form.Open();
        Check(world.Windows.Moves.Count == 0, "原版先调用调整方法，后置嵌入标志");
        form.RefreshLayout();
        form.ResizePanel(800, 420);
        Check(world.Windows.Moves.SequenceEqual([new Size(620, 460), new Size(800, 420)]),
              "应使用面板的可用尺寸");
    }

    private static void IgnoreAfterClose()
    {
        var world = new ReviewWorld();
        var form = new Form1(world);
        form.Open();
        form.Close();
        form.RefreshLayout();
        form.ResizePanel(1, 1);
        Check(world.Windows.Moves.Count == 0, "关闭后不应再操作场景");
    }

    private static void Graceful()
    {
        var world = new ReviewWorld { ExitAfterMs = 3000 };
        var form = new Form1(world);
        form.Open();
        form.Close();
        form.Close();
        Check(world.Process is { HasExited: true, Forced: false, CloseRequests: 1,
            WaitLimit: 3000, FinalWaits: 0 }, "等待或重复关闭处理错误");
    }

    private static void Forced()
    {
        var world = new ReviewWorld { ExitAfterMs = 3001 };
        var form = new Form1(world);
        form.Open();
        form.Close();
        Check(world.Process is { HasExited: true, Forced: true, WaitLimit: 3000, FinalWaits: 1 },
              "超时后应记录强制退出并等待");
    }

    private static void DirectChildren()
    {
        var world = new ReviewWorld();
        var form = new Form1(world);
        var direct = new ReadingButton("第一节");
        var inside = new ReadingButton("第二节");
        var panel = new Panel();
        panel.Controls.Add(inside);
        form.Controls.Add(panel);
        form.Controls.Add(direct);
        form.BindReading();
        direct.Text = "复习";
        direct.Press();
        inside.Press();
        Check(world.Speech.Lines.SequenceEqual(["复习"]), "应只绑定直接子按钮");
    }

    private static void DuplicateBinding()
    {
        var world = new ReviewWorld();
        var form = new Form1(world);
        var button = new ReadingButton("朗读");
        form.Controls.Add(button);
        form.BindReading();
        form.BindReading();
        button.Press();
        Check(world.Speech.Lines.SequenceEqual(["朗读", "朗读"]), "应如实保留重复注册的表现");
    }
}
