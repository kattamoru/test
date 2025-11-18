using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace ScreenCaptureTool
{
    /// <summary>
    /// 画面キャプチャ用の全画面オーバーレイフォーム
    /// </summary>
    public class CaptureOverlayForm : Form
    {
        private Point startPoint;           // ドラッグ開始位置
        private Point currentPoint;         // 現在のマウス位置
        private bool isSelecting = false;   // 選択中かどうか
        private Bitmap screenCapture;       // 画面全体のキャプチャ
        private Label sizeLabel;            // サイズ表示用ラベル

        public CaptureOverlayForm()
        {
            InitializeComponent();
            CaptureScreen();
        }

        private void InitializeComponent()
        {
            // フォームの基本設定
            this.FormBorderStyle = FormBorderStyle.None;
            this.WindowState = FormWindowState.Maximized;
            this.TopMost = true;
            this.DoubleBuffered = true;
            this.Cursor = Cursors.Cross;
            this.BackColor = Color.Black;

            // 画面全体をカバー
            this.Bounds = Screen.PrimaryScreen.Bounds;

            // サイズ表示用ラベル
            sizeLabel = new Label
            {
                AutoSize = true,
                BackColor = Color.FromArgb(200, 0, 0, 0),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Padding = new Padding(5),
                Visible = false
            };
            this.Controls.Add(sizeLabel);

            // イベントハンドラの設定
            this.MouseDown += CaptureOverlayForm_MouseDown;
            this.MouseMove += CaptureOverlayForm_MouseMove;
            this.MouseUp += CaptureOverlayForm_MouseUp;
            this.Paint += CaptureOverlayForm_Paint;
            this.KeyDown += CaptureOverlayForm_KeyDown;
        }

        /// <summary>
        /// 画面全体をキャプチャ
        /// </summary>
        private void CaptureScreen()
        {
            Rectangle bounds = Screen.PrimaryScreen.Bounds;
            screenCapture = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppArgb);

            using (Graphics g = Graphics.FromImage(screenCapture))
            {
                g.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, bounds.Size);
            }
        }

        /// <summary>
        /// マウスボタンが押された
        /// </summary>
        private void CaptureOverlayForm_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                isSelecting = true;
                startPoint = e.Location;
                currentPoint = e.Location;
            }
            else if (e.Button == MouseButtons.Right)
            {
                // 右クリックでキャンセル
                this.Close();
            }
        }

        /// <summary>
        /// マウスが移動した
        /// </summary>
        private void CaptureOverlayForm_MouseMove(object sender, MouseEventArgs e)
        {
            if (isSelecting)
            {
                currentPoint = e.Location;

                // サイズ表示を更新
                Rectangle rect = GetSelectionRectangle();
                sizeLabel.Text = $"W: {rect.Width} px, H: {rect.Height} px";

                // ラベルの位置を選択範囲の右下に配置
                sizeLabel.Location = new Point(
                    Math.Min(startPoint.X, currentPoint.X) + rect.Width + 5,
                    Math.Min(startPoint.Y, currentPoint.Y) + rect.Height + 5
                );

                // 画面端に近い場合は位置を調整
                if (sizeLabel.Right > this.Width)
                {
                    sizeLabel.Left = Math.Min(startPoint.X, currentPoint.X) - sizeLabel.Width - 5;
                }
                if (sizeLabel.Bottom > this.Height)
                {
                    sizeLabel.Top = Math.Min(startPoint.Y, currentPoint.Y) - sizeLabel.Height - 5;
                }

                sizeLabel.Visible = true;

                // 再描画
                this.Invalidate();
            }
        }

        /// <summary>
        /// マウスボタンが離された
        /// </summary>
        private void CaptureOverlayForm_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && isSelecting)
            {
                isSelecting = false;

                Rectangle rect = GetSelectionRectangle();

                // 範囲が有効な場合のみキャプチャ
                if (rect.Width > 0 && rect.Height > 0)
                {
                    CaptureAndCopyToClipboard(rect);
                }

                this.Close();
            }
        }

        /// <summary>
        /// キーが押された
        /// </summary>
        private void CaptureOverlayForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                // ESCキーでキャンセル
                this.Close();
            }
        }

        /// <summary>
        /// フォームの描画
        /// </summary>
        private void CaptureOverlayForm_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;

            // 半透明の暗いオーバーレイを描画
            using (SolidBrush overlayBrush = new SolidBrush(Color.FromArgb(128, 0, 0, 0)))
            {
                g.FillRectangle(overlayBrush, this.ClientRectangle);
            }

            if (isSelecting)
            {
                Rectangle rect = GetSelectionRectangle();

                if (rect.Width > 0 && rect.Height > 0)
                {
                    // 選択範囲を元の画面で表示（明るく）
                    g.DrawImage(screenCapture, rect, rect, GraphicsUnit.Pixel);

                    // 選択範囲の境界線を描画
                    using (Pen borderPen = new Pen(Color.FromArgb(255, 0, 120, 215), 2))
                    {
                        g.DrawRectangle(borderPen, rect);
                    }
                }
            }
        }

        /// <summary>
        /// 選択矩形を取得
        /// </summary>
        private Rectangle GetSelectionRectangle()
        {
            int x = Math.Min(startPoint.X, currentPoint.X);
            int y = Math.Min(startPoint.Y, currentPoint.Y);
            int width = Math.Abs(currentPoint.X - startPoint.X);
            int height = Math.Abs(currentPoint.Y - startPoint.Y);

            return new Rectangle(x, y, width, height);
        }

        /// <summary>
        /// 選択範囲をキャプチャしてクリップボードにコピー
        /// </summary>
        private void CaptureAndCopyToClipboard(Rectangle rect)
        {
            try
            {
                // 選択範囲の画像を切り出し
                Bitmap capturedImage = new Bitmap(rect.Width, rect.Height, PixelFormat.Format32bppArgb);

                using (Graphics g = Graphics.FromImage(capturedImage))
                {
                    g.DrawImage(screenCapture,
                        new Rectangle(0, 0, rect.Width, rect.Height),
                        rect,
                        GraphicsUnit.Pixel);
                }

                // クリップボードにコピー
                Clipboard.SetImage(capturedImage);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"クリップボードへのコピーに失敗しました: {ex.Message}",
                    "エラー",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// リソースのクリーンアップ
        /// </summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                screenCapture?.Dispose();
                sizeLabel?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
