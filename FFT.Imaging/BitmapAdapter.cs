using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace FFT.Imaging
{
    public sealed class BitmapAdapter
    {
        private readonly int _rows;
        private readonly int _cols;
        private readonly int _totalCells;
        private readonly Bitmap _renderBuffer;
        private readonly Rectangle _renderRect;

        public BitmapAdapter(int rows, int cols)
        {
            _rows = rows;
            _cols = cols;
            _totalCells = rows * cols;
            _renderBuffer = new Bitmap(cols, rows, PixelFormat.Format24bppRgb);
            _renderRect = new Rectangle(0, 0, cols, rows);
        }

        public int Rows { get { return _rows; } }
        public int Cols { get { return _cols; } }
        public Bitmap RenderBuffer { get { return _renderBuffer; } }

        public void LoadGrayscaleNormalized(Bitmap source, double[] destination)
        {
            using (Bitmap resized = ResizeIfNeeded(source))
            {
                BitmapData data = resized.LockBits(
                    new Rectangle(0, 0, _cols, _rows),
                    ImageLockMode.ReadOnly,
                    PixelFormat.Format24bppRgb);

                try
                {
                    unsafe
                    {
                        byte* basePtr = (byte*)data.Scan0.ToPointer();
                        int stride = data.Stride;
                        for (int r = 0; r < _rows; r++)
                        {
                            byte* rowPtr = basePtr + (r * stride);
                            int rowBase = r * _cols;
                            for (int c = 0; c < _cols; c++)
                            {
                                int pixelOffset = c * 3;
                                byte b = rowPtr[pixelOffset];
                                byte g = rowPtr[pixelOffset + 1];
                                byte rd = rowPtr[pixelOffset + 2];
                                double luminance = ((0.299 * rd) + (0.587 * g) + (0.114 * b)) / 255.0;
                                destination[rowBase + c] = luminance;
                            }
                        }
                    }
                }
                finally
                {
                    resized.UnlockBits(data);
                }
            }
        }

        public void RenderNormalizedToBuffer(double[] source)
        {
            BitmapData data = _renderBuffer.LockBits(
                _renderRect,
                ImageLockMode.WriteOnly,
                PixelFormat.Format24bppRgb);

            try
            {
                unsafe
                {
                    byte* basePtr = (byte*)data.Scan0.ToPointer();
                    int stride = data.Stride;
                    for (int r = 0; r < _rows; r++)
                    {
                        byte* rowPtr = basePtr + (r * stride);
                        int rowBase = r * _cols;
                        for (int c = 0; c < _cols; c++)
                        {
                            double v = source[rowBase + c];
                            if (v < 0.0) v = 0.0;
                            if (v > 1.0) v = 1.0;
                            byte b = (byte)(v * 255.0);
                            int pixelOffset = c * 3;
                            rowPtr[pixelOffset] = b;
                            rowPtr[pixelOffset + 1] = b;
                            rowPtr[pixelOffset + 2] = b;
                        }
                    }
                }
            }
            finally
            {
                _renderBuffer.UnlockBits(data);
            }
        }

        private Bitmap ResizeIfNeeded(Bitmap source)
        {
            if (source.Width == _cols && source.Height == _rows && source.PixelFormat == PixelFormat.Format24bppRgb)
            {
                return new Bitmap(source);
            }
            Bitmap normalized = new Bitmap(_cols, _rows, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(normalized))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(source, 0, 0, _cols, _rows);
            }
            return normalized;
        }
    }
}
