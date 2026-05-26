using System;

namespace FFT.Core
{
    public sealed class PhaseScrambler
    {
        private readonly int _rows;
        private readonly int _cols;
        private readonly int _totalCells;
        private readonly double[] _magnitude;
        private readonly double[] _phase;
        private readonly double[] _phaseOffset;

        public PhaseScrambler(int rows, int cols)
        {
            _rows = rows;
            _cols = cols;
            _totalCells = rows * cols;
            _magnitude = new double[_totalCells];
            _phase = new double[_totalCells];
            _phaseOffset = new double[_totalCells];
        }

        public double[] PhaseOffsetBuffer
        {
            get { return _phaseOffset; }
        }

        public double[] MagnitudeBuffer
        {
            get { return _magnitude; }
        }

        public double[] PhaseBuffer
        {
            get { return _phase; }
        }

        public void Scramble(double[] spectrumReal, double[] spectrumImag)
        {
            DecomposePolar(spectrumReal, spectrumImag);
            AddOffsetToPhase();
            RecomposeRectangular(spectrumReal, spectrumImag);
        }

        public void Unscramble(double[] spectrumReal, double[] spectrumImag)
        {
            DecomposePolar(spectrumReal, spectrumImag);
            SubtractOffsetFromPhase();
            RecomposeRectangular(spectrumReal, spectrumImag);
        }

        private void DecomposePolar(double[] spectrumReal, double[] spectrumImag)
        {
            for (int i = 0; i < _totalCells; i++)
            {
                double re = spectrumReal[i];
                double im = spectrumImag[i];
                _magnitude[i] = Math.Sqrt((re * re) + (im * im));
                _phase[i] = Math.Atan2(im, re);
            }
        }

        private void AddOffsetToPhase()
        {
            for (int i = 0; i < _totalCells; i++)
            {
                _phase[i] = WrapToPi(_phase[i] + _phaseOffset[i]);
            }
        }

        private void SubtractOffsetFromPhase()
        {
            for (int i = 0; i < _totalCells; i++)
            {
                _phase[i] = WrapToPi(_phase[i] - _phaseOffset[i]);
            }
        }

        private void RecomposeRectangular(double[] spectrumReal, double[] spectrumImag)
        {
            for (int i = 0; i < _totalCells; i++)
            {
                double m = _magnitude[i];
                double p = _phase[i];
                spectrumReal[i] = m * Math.Cos(p);
                spectrumImag[i] = m * Math.Sin(p);
            }
        }

        private static double WrapToPi(double angle)
        {
            const double TwoPi = 2.0 * Math.PI;
            double wrapped = angle;
            while (wrapped > Math.PI)
            {
                wrapped -= TwoPi;
            }
            while (wrapped < -Math.PI)
            {
                wrapped += TwoPi;
            }
            return wrapped;
        }
    }
}
