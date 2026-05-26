using System;

namespace FFT.Core
{
    public sealed class PureDiscreteFourierTransform
    {
        private readonly int _length;
        private readonly double[] _cosTable;
        private readonly double[] _sinTable;

        public PureDiscreteFourierTransform(int fixedLength)
        {
            _length = fixedLength;
            _cosTable = new double[_length * _length];
            _sinTable = new double[_length * _length];
            PrecomputeTrigonometry();
        }

        public int Length
        {
            get { return _length; }
        }

        private void PrecomputeTrigonometry()
        {
            double factor = (2.0 * Math.PI) / _length;
            for (int k = 0; k < _length; k++)
            {
                for (int n = 0; n < _length; n++)
                {
                    int index = (k * _length) + n;
                    double angle = factor * k * n;
                    _cosTable[index] = Math.Cos(angle);
                    _sinTable[index] = Math.Sin(angle);
                }
            }
        }

        public void Forward1D(double[] inputReal, double[] inputImag, double[] outputReal, double[] outputImag)
        {
            for (int k = 0; k < _length; k++)
            {
                double sumReal = 0.0;
                double sumImag = 0.0;
                for (int n = 0; n < _length; n++)
                {
                    int tableIndex = (k * _length) + n;
                    double c = _cosTable[tableIndex];
                    double s = _sinTable[tableIndex];
                    double re = inputReal[n];
                    double im = inputImag[n];
                    sumReal += (re * c) + (im * s);
                    sumImag += (im * c) - (re * s);
                }
                outputReal[k] = sumReal;
                outputImag[k] = sumImag;
            }
        }

        public void Inverse1D(double[] inputReal, double[] inputImag, double[] outputReal, double[] outputImag)
        {
            for (int n = 0; n < _length; n++)
            {
                double sumReal = 0.0;
                double sumImag = 0.0;
                for (int k = 0; k < _length; k++)
                {
                    int tableIndex = (k * _length) + n;
                    double c = _cosTable[tableIndex];
                    double s = _sinTable[tableIndex];
                    double re = inputReal[k];
                    double im = inputImag[k];
                    sumReal += (re * c) - (im * s);
                    sumImag += (im * c) + (re * s);
                }
                outputReal[n] = sumReal / _length;
                outputImag[n] = sumImag / _length;
            }
        }
    }
}
