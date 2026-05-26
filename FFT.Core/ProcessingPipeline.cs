using System;

namespace FFT.Core
{
    public sealed class ProcessingPipeline
    {
        private readonly int _rows;
        private readonly int _cols;
        private readonly int _totalCells;

        private readonly DiscreteFourierTransform2D _dft2d;
        private readonly PhaseScrambler _scrambler;
        private readonly KeyDerivation _keyDerivation;
        private readonly IntegrityEvaluator _evaluator;

        private readonly double[] _originalImage;
        private readonly double[] _spectrumReal;
        private readonly double[] _spectrumImag;
        private readonly double[] _scrambledImage;
        private readonly double[] _recoveredSpectrumReal;
        private readonly double[] _recoveredSpectrumImag;
        private readonly double[] _recoveredImage;

        public ProcessingPipeline(int rows, int cols, int maxPasswordBytes)
        {
            _rows = rows;
            _cols = cols;
            _totalCells = rows * cols;

            _dft2d = new DiscreteFourierTransform2D(rows, cols);
            _scrambler = new PhaseScrambler(rows, cols);
            _keyDerivation = new KeyDerivation(rows, cols, maxPasswordBytes);
            _evaluator = new IntegrityEvaluator(rows, cols);

            _originalImage = new double[_totalCells];
            _spectrumReal = new double[_totalCells];
            _spectrumImag = new double[_totalCells];
            _scrambledImage = new double[_totalCells];
            _recoveredSpectrumReal = new double[_totalCells];
            _recoveredSpectrumImag = new double[_totalCells];
            _recoveredImage = new double[_totalCells];
        }

        public int Rows { get { return _rows; } }
        public int Cols { get { return _cols; } }
        public double[] OriginalImageBuffer { get { return _originalImage; } }
        public double[] SpectrumRealBuffer { get { return _spectrumReal; } }
        public double[] SpectrumImagBuffer { get { return _spectrumImag; } }
        public double[] ScrambledImageBuffer { get { return _scrambledImage; } }
        public double[] RecoveredImageBuffer { get { return _recoveredImage; } }
        public double[] MagnitudeBuffer { get { return _scrambler.MagnitudeBuffer; } }
        public double[] PhaseBuffer { get { return _scrambler.PhaseBuffer; } }
        public double[] PhaseOffsetBuffer { get { return _scrambler.PhaseOffsetBuffer; } }

        public void EncryptWithPassword(string password, IProgress<ProcessingState>? progress)
        {
            ReportProgress(progress, ProcessingStage.ForwardTransform, 0);
            _dft2d.Forward2D(_originalImage, _spectrumReal, _spectrumImag, progress);
            ReportProgress(progress, ProcessingStage.ForwardTransform, 100);

            ReportProgress(progress, ProcessingStage.PhaseScrambling, 0);
            _keyDerivation.DeriveFromPassword(password, _scrambler.PhaseOffsetBuffer);
            _scrambler.Scramble(_spectrumReal, _spectrumImag);
            ReportProgress(progress, ProcessingStage.PhaseScrambling, 100);

            ReportProgress(progress, ProcessingStage.InverseTransform, 0);
            _dft2d.Inverse2D(_spectrumReal, _spectrumImag, _scrambledImage, progress);
            ReportProgress(progress, ProcessingStage.InverseTransform, 100);

            ReportProgress(progress, ProcessingStage.Completed, 100);
        }

        public void EncryptWithKeyFile(byte[] keyBytes, int keyLength, IProgress<ProcessingState>? progress)
        {
            ReportProgress(progress, ProcessingStage.ForwardTransform, 0);
            _dft2d.Forward2D(_originalImage, _spectrumReal, _spectrumImag, progress);
            ReportProgress(progress, ProcessingStage.ForwardTransform, 100);

            ReportProgress(progress, ProcessingStage.PhaseScrambling, 0);
            _keyDerivation.DeriveFromKeyFile(keyBytes, keyLength, _scrambler.PhaseOffsetBuffer);
            _scrambler.Scramble(_spectrumReal, _spectrumImag);
            ReportProgress(progress, ProcessingStage.PhaseScrambling, 100);

            ReportProgress(progress, ProcessingStage.InverseTransform, 0);
            _dft2d.Inverse2D(_spectrumReal, _spectrumImag, _scrambledImage, progress);
            ReportProgress(progress, ProcessingStage.InverseTransform, 100);

            ReportProgress(progress, ProcessingStage.Completed, 100);
        }

        public void Decrypt(IProgress<ProcessingState>? progress)
        {
            ReportProgress(progress, ProcessingStage.ForwardTransform, 0);
            _dft2d.Forward2D(_scrambledImage, _recoveredSpectrumReal, _recoveredSpectrumImag, progress);
            ReportProgress(progress, ProcessingStage.ForwardTransform, 100);

            ReportProgress(progress, ProcessingStage.PhaseScrambling, 0);
            _scrambler.Unscramble(_recoveredSpectrumReal, _recoveredSpectrumImag);
            ReportProgress(progress, ProcessingStage.PhaseScrambling, 100);

            ReportProgress(progress, ProcessingStage.InverseTransform, 0);
            _dft2d.Inverse2D(_recoveredSpectrumReal, _recoveredSpectrumImag, _recoveredImage, progress);
            ReportProgress(progress, ProcessingStage.InverseTransform, 100);

            ReportProgress(progress, ProcessingStage.Completed, 100);
        }

        public void EncryptWithPassword(string password)
        {
            EncryptWithPassword(password, null);
        }

        public void EncryptWithKeyFile(byte[] keyBytes, int keyLength)
        {
            EncryptWithKeyFile(keyBytes, keyLength, null);
        }

        public void Decrypt()
        {
            Decrypt(null);
        }

        public void DecryptWithPassword(string password, IProgress<ProcessingState>? progress)
        {
            _keyDerivation.DeriveFromPassword(password, _scrambler.PhaseOffsetBuffer);
            Decrypt(progress);
        }

        public void DecryptWithPassword(string password)
        {
            DecryptWithPassword(password, null);
        }

        public void DecryptWithKeyFile(byte[] keyBytes, int keyLength, IProgress<ProcessingState>? progress)
        {
            _keyDerivation.DeriveFromKeyFile(keyBytes, keyLength, _scrambler.PhaseOffsetBuffer);
            Decrypt(progress);
        }

        public void DecryptWithKeyFile(byte[] keyBytes, int keyLength)
        {
            DecryptWithKeyFile(keyBytes, keyLength, null);
        }

        public double EvaluateMse()
        {
            return _evaluator.ComputeMse(_originalImage, _recoveredImage);
        }

        public double EvaluatePsnr(double peakValue)
        {
            double mse = _evaluator.ComputeMse(_originalImage, _recoveredImage);
            return _evaluator.ComputePsnr(mse, peakValue);
        }

        private static void ReportProgress(IProgress<ProcessingState>? progress, ProcessingStage stage, int percent)
        {
            if (progress != null)
            {
                progress.Report(new ProcessingState(stage, percent));
            }
        }
    }
}
