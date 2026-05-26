using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace FFT.UI
{
    internal sealed class ZoomViewer : Form
    {
        private readonly Bitmap _image;
        private readonly string _captionTitle;
        private readonly Panel _scroller;
        private readonly PictureBox _picture;
        private readonly Label _info;
        private float _zoom = 1.0f;

        public ZoomViewer(string title, Bitmap source)
        {
            _captionTitle = title;
            _image = new Bitmap(source);

            Text = "Visualizador — " + title;
            BackColor = Theme.Background;
            ForeColor = Theme.TextPrimary;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(820, 800);
            Font = Theme.Body(9.5f);
            ShowIcon = false;
            MinimumSize = new Size(600, 500);

            Panel toolbar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 54,
                BackColor = Theme.CardBackground
            };

            AccentButton saveBtn = new AccentButton
            {
                Text = "Salvar como...",
                Left = 14, Top = 9, Width = 140
            };
            saveBtn.Click += OnSaveClicked;

            GhostButton zoomInBtn = new GhostButton
            {
                Text = "Zoom +",
                Left = 164, Top = 9, Width = 80
            };
            zoomInBtn.Click += (s, e) => SetZoom(_zoom * 1.25f);

            GhostButton zoomOutBtn = new GhostButton
            {
                Text = "Zoom −",
                Left = 252, Top = 9, Width = 80
            };
            zoomOutBtn.Click += (s, e) => SetZoom(_zoom / 1.25f);

            GhostButton resetBtn = new GhostButton
            {
                Text = "Ajustar",
                Left = 340, Top = 9, Width = 80
            };
            resetBtn.Click += (s, e) => FitToWindow();

            GhostButton actualBtn = new GhostButton
            {
                Text = "100%",
                Left = 428, Top = 9, Width = 70
            };
            actualBtn.Click += (s, e) => SetZoom(1.0f);

            _info = new Label
            {
                Text = "",
                Left = 510, Top = 19,
                AutoSize = true,
                ForeColor = Theme.TextSecondary,
                Font = Theme.Mono(9.5f),
                BackColor = Theme.CardBackground
            };

            toolbar.Controls.Add(saveBtn);
            toolbar.Controls.Add(zoomInBtn);
            toolbar.Controls.Add(zoomOutBtn);
            toolbar.Controls.Add(resetBtn);
            toolbar.Controls.Add(actualBtn);
            toolbar.Controls.Add(_info);

            _scroller = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Color.FromArgb(6, 6, 8)
            };

            _picture = new PictureBox
            {
                SizeMode = PictureBoxSizeMode.StretchImage,
                BackColor = Color.Black,
                Image = _image
            };
            _picture.MouseWheel += OnMouseWheel;
            _picture.MouseDown += OnMouseDown;
            _picture.MouseMove += OnMouseMove;
            _picture.MouseUp += OnMouseUp;
            _scroller.Controls.Add(_picture);

            Controls.Add(_scroller);
            Controls.Add(toolbar);

            _scroller.Resize += (s, e) =>
            {
                if (_zoom == _fitZoom)
                {
                    FitToWindow();
                }
                else
                {
                    CenterPicture();
                }
            };

            Shown += (s, e) => FitToWindow();
        }

        private float _fitZoom = 1.0f;

        private void FitToWindow()
        {
            if (_scroller.ClientSize.Width <= 0 || _scroller.ClientSize.Height <= 0) return;
            float sx = (_scroller.ClientSize.Width - 40) / (float)_image.Width;
            float sy = (_scroller.ClientSize.Height - 40) / (float)_image.Height;
            float z = Math.Min(sx, sy);
            if (z < 0.1f) z = 0.1f;
            _fitZoom = z;
            SetZoom(z);
        }

        private void SetZoom(float zoom)
        {
            if (zoom < 0.1f) zoom = 0.1f;
            if (zoom > 32f) zoom = 32f;
            _zoom = zoom;

            int targetW = Math.Max(1, (int)(_image.Width * zoom));
            int targetH = Math.Max(1, (int)(_image.Height * zoom));
            _picture.Size = new Size(targetW, targetH);

            CenterPicture();

            _info.Text = _image.Width + " × " + _image.Height + " px  |  zoom " + (zoom * 100).ToString("F0") + "%";
        }

        private void CenterPicture()
        {
            int x = Math.Max(0, (_scroller.ClientSize.Width - _picture.Width) / 2);
            int y = Math.Max(0, (_scroller.ClientSize.Height - _picture.Height) / 2);
            _picture.Location = new Point(x, y);
        }

        private void OnMouseWheel(object? sender, MouseEventArgs e)
        {
            float factor = e.Delta > 0 ? 1.15f : 1f / 1.15f;
            SetZoom(_zoom * factor);
        }

        private Point _dragStart;
        private bool _dragging;

        private void OnMouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _dragging = true;
                _dragStart = e.Location;
                Cursor = Cursors.SizeAll;
            }
        }

        private void OnMouseMove(object? sender, MouseEventArgs e)
        {
            if (!_dragging) return;
            int dx = e.X - _dragStart.X;
            int dy = e.Y - _dragStart.Y;
            _scroller.AutoScrollPosition = new Point(
                -_scroller.AutoScrollPosition.X - dx,
                -_scroller.AutoScrollPosition.Y - dy);
        }

        private void OnMouseUp(object? sender, MouseEventArgs e)
        {
            _dragging = false;
            Cursor = Cursors.Default;
        }

        private void OnSaveClicked(object? sender, EventArgs e)
        {
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Filter = "PNG (*.png)|*.png|Bitmap (*.bmp)|*.bmp|JPEG (*.jpg)|*.jpg";
                dlg.DefaultExt = "png";
                string clean = _captionTitle.Replace(":", "").Replace("/", "_").Replace(" ", "_");
                dlg.FileName = clean + ".png";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                ImageFormat fmt;
                string ext = Path.GetExtension(dlg.FileName).ToLowerInvariant();
                if (ext == ".bmp") fmt = ImageFormat.Bmp;
                else if (ext == ".jpg" || ext == ".jpeg") fmt = ImageFormat.Jpeg;
                else fmt = ImageFormat.Png;

                _image.Save(dlg.FileName, fmt);
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _image.Dispose();
            base.OnFormClosed(e);
        }
    }
}
