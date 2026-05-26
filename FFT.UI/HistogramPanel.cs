using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FFT.UI
{
    internal sealed class HistogramPanel : Panel
    {
        private const int BinCount = 48;

        private readonly int[] _bins = new int[BinCount];
        private bool _hasData;
        private double _min;
        private double _max;
        private int _peak;
        private long _totalPixels;

        public string Title { get; set; } = "";
        public Color BarColor { get; set; } = Theme.AccentPurple;

        public HistogramPanel()
        {
            DoubleBuffered = true;
            BackColor = Theme.CardBackground;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
        }

        public void SetData(double[] data)
        {
            for (int i = 0; i < _bins.Length; i++) _bins[i] = 0;

            _min = double.PositiveInfinity;
            _max = double.NegativeInfinity;
            for (int i = 0; i < data.Length; i++)
            {
                if (data[i] < _min) _min = data[i];
                if (data[i] > _max) _max = data[i];
            }
            double range = _max - _min;
            if (range <= 0) range = 1.0;

            for (int i = 0; i < data.Length; i++)
            {
                int b = (int)(((data[i] - _min) / range) * (BinCount - 1));
                if (b < 0) b = 0;
                if (b >= BinCount) b = BinCount - 1;
                _bins[b]++;
            }

            _peak = 1;
            for (int i = 0; i < BinCount; i++)
            {
                if (_bins[i] > _peak) _peak = _bins[i];
            }
            _totalPixels = data.Length;
            _hasData = true;
            Invalidate();
        }

        public void Reset()
        {
            _hasData = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

            int titleH = 22;
            int padding = 14;
            int bottomLegendH = 18;

            if (!string.IsNullOrEmpty(Title))
            {
                using (Font f = Theme.Display(9.5f, FontStyle.Bold))
                using (SolidBrush brush = new SolidBrush(Theme.TextSecondary))
                {
                    g.DrawString(Title, f, brush, padding, 6);
                }
            }

            Rectangle plot = new Rectangle(
                padding,
                titleH + 4,
                Width - padding * 2,
                Height - titleH - bottomLegendH - padding);

            using (Pen axisPen = new Pen(Theme.CardBorder, 1f))
            {
                g.DrawLine(axisPen, plot.Left, plot.Bottom, plot.Right, plot.Bottom);
                g.DrawLine(axisPen, plot.Left, plot.Top, plot.Left, plot.Bottom);
            }

            if (!_hasData)
            {
                using (Font f = Theme.Body(9f))
                using (SolidBrush brush = new SolidBrush(Theme.TextMuted))
                {
                    string msg = "(sem dados)";
                    SizeF sz = g.MeasureString(msg, f);
                    g.DrawString(msg, f, brush, plot.Left + (plot.Width - sz.Width) / 2, plot.Top + (plot.Height - sz.Height) / 2);
                }
                return;
            }

            float barW = plot.Width / (float)BinCount;
            using (SolidBrush brush = new SolidBrush(BarColor))
            {
                for (int i = 0; i < BinCount; i++)
                {
                    float h = (_bins[i] / (float)_peak) * (plot.Height - 4);
                    float x = plot.Left + (i * barW);
                    float y = plot.Bottom - h;
                    g.FillRectangle(brush, x + 1, y, barW - 2, h);
                }
            }

            using (Font monoSmall = Theme.Mono(7.5f))
            using (SolidBrush text = new SolidBrush(Theme.TextMuted))
            {
                g.DrawString(_min.ToString("F2"), monoSmall, text, plot.Left, plot.Bottom + 2);
                string midStr = ((_min + _max) / 2.0).ToString("F2");
                SizeF midSz = g.MeasureString(midStr, monoSmall);
                g.DrawString(midStr, monoSmall, text, plot.Left + (plot.Width - midSz.Width) / 2, plot.Bottom + 2);
                string maxStr = _max.ToString("F2");
                SizeF maxSz = g.MeasureString(maxStr, monoSmall);
                g.DrawString(maxStr, monoSmall, text, plot.Right - maxSz.Width, plot.Bottom + 2);
            }

            using (Font monoSmall = Theme.Mono(8f, FontStyle.Bold))
            using (SolidBrush text = new SolidBrush(Theme.TextSecondary))
            {
                string stats = "pico " + _peak + " · pixels " + _totalPixels;
                SizeF sz = g.MeasureString(stats, monoSmall);
                g.DrawString(stats, monoSmall, text, Width - padding - sz.Width, 6);
            }
        }
    }
}
