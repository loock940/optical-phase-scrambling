using System;

namespace FFT.Core
{
    public sealed class IntegrityEvaluator
    {
        private readonly int _totalCells;

        public IntegrityEvaluator(int rows, int cols)
        {
            _totalCells = rows * cols;
        }

        public double ComputeMse(double[] original, double[] recovered)
        {
            double sumSquared = 0.0;
            for (int i = 0; i < _totalCells; i++)
            {
                double diff = original[i] - recovered[i];
                sumSquared += diff * diff;
            }
            return sumSquared / _totalCells;
        }

        public double ComputePsnr(double mse, double peakValue)
        {
            if (mse <= 0.0)
            {
                return double.PositiveInfinity;
            }
            double ratio = (peakValue * peakValue) / mse;
            return 10.0 * Math.Log10(ratio);
        }
    }
}
