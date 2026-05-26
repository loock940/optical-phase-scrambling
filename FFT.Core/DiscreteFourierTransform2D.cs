using System;

namespace FFT.Core
{
    public sealed class DiscreteFourierTransform2D
    {
        private readonly int _rows;
        private readonly int _cols;
        private readonly PureDiscreteFourierTransform _rowEngine;
        private readonly PureDiscreteFourierTransform _colEngine;

        private readonly double[] _rowInReal;
        private readonly double[] _rowInImag;
        private readonly double[] _rowOutReal;
        private readonly double[] _rowOutImag;

        private readonly double[] _colInReal;
        private readonly double[] _colInImag;
        private readonly double[] _colOutReal;
        private readonly double[] _colOutImag;

        private readonly double[] _intermediateReal;
        private readonly double[] _intermediateImag;

        public DiscreteFourierTransform2D(int rows, int cols)
        {
            _rows = rows;
            _cols = cols;
            _rowEngine = new PureDiscreteFourierTransform(cols);
            _colEngine = (rows == cols) ? _rowEngine : new PureDiscreteFourierTransform(rows);

            _rowInReal = new double[cols];
            _rowInImag = new double[cols];
            _rowOutReal = new double[cols];
            _rowOutImag = new double[cols];

            _colInReal = new double[rows];
            _colInImag = new double[rows];
            _colOutReal = new double[rows];
            _colOutImag = new double[rows];

            _intermediateReal = new double[rows * cols];
            _intermediateImag = new double[rows * cols];
        }

        public void Forward2D(double[] inputReal, double[] outReal, double[] outImag, IProgress<ProcessingState>? progress = null)
        {
            int reportEvery = (_rows / 16 > 0) ? (_rows / 16) : 1;

            for (int r = 0; r < _rows; r++)
            {
                int rowBase = r * _cols;
                for (int c = 0; c < _cols; c++)
                {
                    _rowInReal[c] = inputReal[rowBase + c];
                    _rowInImag[c] = 0.0;
                }
                _rowEngine.Forward1D(_rowInReal, _rowInImag, _rowOutReal, _rowOutImag);
                for (int c = 0; c < _cols; c++)
                {
                    _intermediateReal[rowBase + c] = _rowOutReal[c];
                    _intermediateImag[rowBase + c] = _rowOutImag[c];
                }
                if (progress != null && (r % reportEvery) == 0)
                {
                    int pct = (r * 50) / _rows;
                    progress.Report(new ProcessingState(ProcessingStage.ForwardTransform, pct));
                }
            }

            for (int c = 0; c < _cols; c++)
            {
                for (int r = 0; r < _rows; r++)
                {
                    int idx = (r * _cols) + c;
                    _colInReal[r] = _intermediateReal[idx];
                    _colInImag[r] = _intermediateImag[idx];
                }
                _colEngine.Forward1D(_colInReal, _colInImag, _colOutReal, _colOutImag);
                for (int r = 0; r < _rows; r++)
                {
                    int idx = (r * _cols) + c;
                    outReal[idx] = _colOutReal[r];
                    outImag[idx] = _colOutImag[r];
                }
                if (progress != null && (c % reportEvery) == 0)
                {
                    int pct = 50 + ((c * 50) / _cols);
                    progress.Report(new ProcessingState(ProcessingStage.ForwardTransform, pct));
                }
            }
        }

        public void Inverse2D(double[] inputReal, double[] inputImag, double[] outReal, IProgress<ProcessingState>? progress = null)
        {
            int reportEvery = (_cols / 16 > 0) ? (_cols / 16) : 1;

            for (int c = 0; c < _cols; c++)
            {
                for (int r = 0; r < _rows; r++)
                {
                    int idx = (r * _cols) + c;
                    _colInReal[r] = inputReal[idx];
                    _colInImag[r] = inputImag[idx];
                }
                _colEngine.Inverse1D(_colInReal, _colInImag, _colOutReal, _colOutImag);
                for (int r = 0; r < _rows; r++)
                {
                    int idx = (r * _cols) + c;
                    _intermediateReal[idx] = _colOutReal[r];
                    _intermediateImag[idx] = _colOutImag[r];
                }
                if (progress != null && (c % reportEvery) == 0)
                {
                    int pct = (c * 50) / _cols;
                    progress.Report(new ProcessingState(ProcessingStage.InverseTransform, pct));
                }
            }

            for (int r = 0; r < _rows; r++)
            {
                int rowBase = r * _cols;
                for (int c = 0; c < _cols; c++)
                {
                    _rowInReal[c] = _intermediateReal[rowBase + c];
                    _rowInImag[c] = _intermediateImag[rowBase + c];
                }
                _rowEngine.Inverse1D(_rowInReal, _rowInImag, _rowOutReal, _rowOutImag);
                for (int c = 0; c < _cols; c++)
                {
                    outReal[rowBase + c] = _rowOutReal[c];
                }
                if (progress != null && (r % reportEvery) == 0)
                {
                    int pct = 50 + ((r * 50) / _rows);
                    progress.Report(new ProcessingState(ProcessingStage.InverseTransform, pct));
                }
            }
        }
    }
}
