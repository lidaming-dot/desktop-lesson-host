// 原窗体方法节选。WindowPort 和 SceneProcess 都在当前进程内记录事件。
using System;

namespace LessonReview
{
    internal partial class Form1 : LessonForm
    {
        private SceneProcess unityProcess;
        private const string UNITY_WINDOW_TITLE = "sample-view";
        private bool unityEmbedded = false;
        private readonly string unityExePath = "virtual-lesson";

        public Form1(ReviewWorld world)
        {
            this.world = world;

            unityPanel.Dock = DockStyle.Fill;
            unityPanel.Size = new Size(800, 600);
            unityPanel.Location = new Point(10, 10);

            this.Load += Form1_Load;
            this.FormClosing += Form1_FormClosing;
            unityPanel.Resize += unityPanel_Resize;
            this.Resize += Form1_Resize;
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            if (!world.FileExists(unityExePath))
            {
                world.Note("缺少样例场景，跳过启动。");
                return;
            }

            EmbedUnityExe();
        }

        private void EmbedUnityExe()
        {
            try
            {
                SceneStart startInfo = new SceneStart
                {
                    FileName = unityExePath,
                    WindowStyle = SceneStyle.Minimized,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                unityProcess = world.Start(startInfo);
                world.Note("已发出场景启动请求。");

                if (unityProcess == null)
                {
                    world.Note("未创建场景对象。");
                    return;
                }

                IntPtr unityHandle = IntPtr.Zero;
                for (int i = 0; i < 30; i++)
                {
                    unityProcess.Refresh();

                    if (unityProcess.HasExited)
                    {
                        world.Note("等待期间场景已退出。");
                        return;
                    }

                    unityHandle = unityProcess.MainWindowHandle;

                    if (unityHandle == IntPtr.Zero)
                    {
                        unityHandle = NativeMethods.FindWindow(null, UNITY_WINDOW_TITLE);
                    }

                    if (unityHandle != IntPtr.Zero)
                    {
                        world.Note("已取得场景窗口。");
                        break;
                    }

                    world.Delay(500);
                }

                if (unityHandle != IntPtr.Zero)
                {
                    NativeMethods.ShowWindow(unityHandle, NativeMethods.SW_RESTORE);
                    NativeMethods.SetForegroundWindow(unityHandle);

                    int style = NativeMethods.GetWindowLong(unityHandle, NativeMethods.GWL_STYLE);
                    style = style & ~NativeMethods.WS_CAPTION & ~NativeMethods.WS_THICKFRAME;
                    NativeMethods.SetWindowLong(unityHandle, NativeMethods.GWL_STYLE, style);

                    NativeMethods.SetParent(unityHandle, unityPanel.Handle);

                    ResizeUnityWindow();

                    unityEmbedded = true;
                    world.Note("已将窗口挂入面板。");
                }
                else
                {
                    world.Note("等待窗口超时。");
                }
            }
            catch (Exception ex)
            {
                world.Note("启动流程异常。");
                world.Note(ex.Message);
            }
        }

        private void ResizeUnityWindow()
        {
            if (unityProcess != null && !unityProcess.HasExited && unityEmbedded)
            {
                IntPtr unityHandle = unityProcess.MainWindowHandle;

                if (unityHandle == IntPtr.Zero)
                {
                    unityHandle = NativeMethods.FindWindow(null, UNITY_WINDOW_TITLE);
                }

                if (unityHandle != IntPtr.Zero)
                {
                    int width = unityPanel.ClientSize.Width;
                    int height = unityPanel.ClientSize.Height;

                    world.Note($"调整到 {width} × {height}。");
                    NativeMethods.MoveWindow(unityHandle, 0, 0, width, height, true);
                }
            }
        }

        private void unityPanel_Resize(object sender, EventArgs e)
        {
            ResizeUnityWindow();
        }

        private void Form1_Resize(object sender, EventArgs e)
        {
            ResizeUnityWindow();
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (unityProcess != null && !unityProcess.HasExited)
            {
                try
                {
                    unityProcess.CloseMainWindow();
                    if (!unityProcess.WaitForExit(3000))
                    {
                        unityProcess.MarkForcedExit();
                        unityProcess.WaitForExit();
                    }
                    world.Note("场景已退出。");
                }
                catch (Exception ex)
                {
                    world.Note("退出流程异常。");
                    world.Note(ex.Message);
                }
            }
        }
    }
}
