using System;

namespace FFT.Imaging
{
    public sealed class SpectrumRenderer
    {
        private readonly int _rows;
        private readonly int _cols;
        private readonly int _totalCells;
        private readonly double[] _logBuffer;
        private readonly double[] _shiftedBuffer;

        public SpectrumRenderer(int rows, int cols)
        {
            _rows = rows;
            _cols = cols;
            _totalCells = rows * cols;
            _logBuffer = new double[_totalCells];
            _shiftedBuffer = new double[_totalCells];
        }

        public double[] LogBuffer { get { return _logBuffer; } }
        public double[] ShiftedBuffer { get { return _shiftedBuffer; } }

        public void RenderMagnitudeLog(double[] real, double[] imag, double[] outNormalized)
        {
            double maxLog = double.NegativeInfinity;
            for (int i = 0; i < _totalCells; i++)
            {
                double mag = Math.Sqrt((real[i] * real[i]) + (imag[i] * imag[i]));
                double logVal = Math.Log(1.0 + mag);
                _logBuffer[i] = logVal;
                if (logVal > maxLog)
                {
                    maxLog = logVal;
                }
            }

            FftShift(_logBuffer, _shiftedBuffer);

            double inv = (maxLog > 0.0) ? (1.0 / maxLog) : 0.0;
            for (int i = 0; i < _totalCells; i++)
            {
                outNormalized[i] = _shiftedBuffer[i] * inv;
            }
        }

        public void RenderPhase(double[] phase, double[] outNormalized)
        {
            FftShift(phase, _shiftedBuffer);
            const double TwoPi = 2.0 * Math.PI;
            for (int i = 0; i < _totalCells; i++)
            {
                outNormalized[i] = (_shiftedBuffer[i] + Math.PI) / TwoPi;
            }
        }

        private void FftShift(double[] source, double[] destination)
        {
            int halfRows = _rows / 2;
            int halfCols = _cols / 2;
            for (int r = 0; r < _rows; r++)
            {
                int srcRow = (r + halfRows) % _rows;
                int srcBase = srcRow * _cols;
                int dstBase = r * _cols;
                for (int c = 0; c < _cols; c++)
                {
                    int srcCol = (c + halfCols) % _cols;
                    destination[dstBase + c] = source[srcBase + srcCol];
                }
            }
        }
    }
}
