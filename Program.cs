using System;
using System.Windows.Forms;

namespace ScreenCaptureTool
{
    static class Program
    {
        /// <summary>
        /// アプリケーションのメインエントリポイント
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // 起動と同時に全画面キャプチャモードに移行
            Application.Run(new CaptureOverlayForm());
        }
    }
}
