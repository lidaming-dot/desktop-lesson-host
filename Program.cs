// 新增命令行入口。仅构造内存演练环境。
using LessonReview;

if (args is ["--test"])
    return ReviewTests.Run();

if (args is not ([] or ["timeout"] or ["slow-close"]))
{
    Console.Error.WriteLine("支持无参数、timeout、slow-close 或 --test。");
    return 2;
}

var world = new ReviewWorld
{
    ReadyAtPoll = args is ["timeout"] ? 31 : 3,
    ExitAfterMs = args is ["slow-close"] ? 3001 : 100
};
var form = new Form1(world);
var chapter = new ReadingButton("阅读下一页");
form.Controls.Add(chapter);
form.BindReading();
form.Open();
Console.WriteLine($"检查窗口 {world.Process.Polls} 次，虚拟等待 {world.ElapsedMs} 毫秒");
Console.WriteLine($"挂接后立即调整尺寸 {world.Windows.Moves.Count} 次");
form.ResizePanel(960, 540);
form.ResizePanel(1280, 720);
chapter.Press();
form.Close();
foreach (var note in world.Notes)
    Console.WriteLine(note);
Console.WriteLine($"收到 {world.Windows.Moves.Count} 次调整尺寸调用");
Console.WriteLine($"朗读队列：{string.Join("、", world.Speech.Lines)}");
Console.WriteLine(world.Process.Forced ? "关窗超时，已记录强制退出请求" : "正常关闭");
return 0;
