using System;
using System.Diagnostics;
using FFT.Core;

namespace FFT.Tests
{
    internal static class Program
    {
        private const int Size = 64;
        private const double PassThresholdPsnrDb = 100.0;

        private static int Main(string[] args)
        {
            int failures = 0;

            failures += Run("RoundTrip_PasswordMode", TestRoundTripPassword);
            failures += Run("RoundTrip_KeyFileMode", TestRoundTripKeyFile);
            failures += Run("WrongPassword_DestroysRecovery", TestWrongPasswordFails);
            failures += Run("EmptyImage_RecoversExactly", TestEmptyImage);
            failures += Run("HermitianSymmetry_ProducesRealOutput", TestHermitianSymmetry);

            Console.WriteLine();
            Console.WriteLine(failures == 0 ? "TODOS OS TESTES PASSARAM." : ("FALHAS: " + failures));
            return failures;
        }

        private static int Run(string name, Func<string> test)
        {
            Console.Write("[" + name + "] ");
            Stopwatch sw = Stopwatch.StartNew();
            try
            {
                string result = test();
                sw.Stop();
                Console.WriteLine("OK (" + sw.ElapsedMilliseconds + " ms) -- " + result);
                return 0;
            }
            catch (Exception ex)
            {
                sw.Stop();
                Console.WriteLine("FALHA -- " + ex.Message);
                return 1;
            }
        }

        private static string TestRoundTripPassword()
        {
            ProcessingPipeline pipe = new ProcessingPipeline(Size, Size, 256);
            FillSyntheticCameraman(pipe.OriginalImageBuffer, Size, Size);

            pipe.EncryptWithPassword("senha_teste_123");
            pipe.Decrypt();

            double psnr = pipe.EvaluatePsnr(1.0);
            if (double.IsPositiveInfinity(psnr))
            {
                return "PSNR = +inf (reconstrucao exata)";
            }
            if (psnr < PassThresholdPsnrDb)
            {
                throw new Exception("PSNR " + psnr.ToString("F2") + " dB abaixo de " + PassThresholdPsnrDb + " dB");
            }
            return "PSNR = " + psnr.ToString("F2") + " dB";
        }

        private static string TestRoundTripKeyFile()
        {
            ProcessingPipeline pipe = new ProcessingPipeline(Size, Size, 256);
            FillSyntheticCameraman(pipe.OriginalImageBuffer, Size, Size);

            byte[] key = new byte[4096];
            Random rng = new Random(42);
            rng.NextBytes(key);

            pipe.EncryptWithKeyFile(key, key.Length);
            pipe.Decrypt();

            double psnr = pipe.EvaluatePsnr(1.0);
            if (double.IsPositiveInfinity(psnr))
            {
                return "PSNR = +inf (reconstrucao exata)";
            }
            if (psnr < PassThresholdPsnrDb)
            {
                throw new Exception("PSNR " + psnr.ToString("F2") + " dB abaixo de " + PassThresholdPsnrDb + " dB");
            }
            return "PSNR = " + psnr.ToString("F2") + " dB";
        }

        private static string TestWrongPasswordFails()
        {
            ProcessingPipeline pipeA = new ProcessingPipeline(Size, Size, 256);
            ProcessingPipeline pipeB = new ProcessingPipeline(Size, Size, 256);
            FillSyntheticCameraman(pipeA.OriginalImageBuffer, Size, Size);
            FillSyntheticCameraman(pipeB.OriginalImageBuffer, Size, Size);

            pipeA.EncryptWithPassword("senha_correta");
            for (int i = 0; i < pipeA.ScrambledImageBuffer.Length; i++)
            {
                pipeB.ScrambledImageBuffer[i] = pipeA.ScrambledImageBuffer[i];
            }

            pipeB.DecryptWithPassword("senha_ERRADA");

            double psnr = pipeB.EvaluatePsnr(1.0);
            if (psnr > 25.0)
            {
                throw new Exception("Decriptacao com senha errada produziu PSNR " + psnr.ToString("F2") + " dB (esperado < 25 dB)");
            }
            return "PSNR com senha errada = " + psnr.ToString("F2") + " dB (corretamente baixo)";
        }

        private static string TestEmptyImage()
        {
            ProcessingPipeline pipe = new ProcessingPipeline(Size, Size, 256);
            for (int i = 0; i < pipe.OriginalImageBuffer.Length; i++)
            {
                pipe.OriginalImageBuffer[i] = 0.5;
            }

            pipe.EncryptWithPassword("qualquer");
            pipe.Decrypt();

            double mse = pipe.EvaluateMse();
            if (mse > 1e-20)
            {
                throw new Exception("Imagem uniforme recuperada com MSE " + mse.ToString("E3") + " (esperado < 1e-20)");
            }
            return "MSE em imagem uniforme = " + mse.ToString("E3");
        }

        private static string TestHermitianSymmetry()
        {
            KeyDerivation kd = new KeyDerivation(Size, Size, 256);
            double[] phase = new double[Size * Size];
            kd.DeriveFromPassword("teste_simetria", phase);

            double maxAsymmetry = 0.0;
            for (int u = 1; u < Size; u++)
            {
                for (int v = 1; v < Size; v++)
                {
                    int idx = (u * Size) + v;
                    int mirror = ((Size - u) * Size) + (Size - v);
                    double diff = Math.Abs(phase[idx] + phase[mirror]);
                    if (diff > maxAsymmetry)
                    {
                        maxAsymmetry = diff;
                    }
                }
            }

            if (maxAsymmetry > 1e-12)
            {
                throw new Exception("Assimetria hermitiana detectada: " + maxAsymmetry.ToString("E3"));
            }
            return "Assimetria maxima = " + maxAsymmetry.ToString("E3");
        }

        private static void FillSyntheticCameraman(double[] buffer, int rows, int cols)
        {
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    double sky = 0.85;
                    double ground = 0.25;
                    double figure = 0.10;

                    double value;
                    if (r < rows * 0.6)
                    {
                        value = sky;
                    }
                    else
                    {
                        value = ground;
                    }

                    int figLeft = (int)(cols * 0.40);
                    int figRight = (int)(cols * 0.55);
                    int figTop = (int)(rows * 0.30);
                    int figBottom = (int)(rows * 0.75);
                    if (c >= figLeft && c < figRight && r >= figTop && r < figBottom)
                    {
                        value = figure;
                    }

                    int tripodCol = (int)(cols * 0.475);
                    if (c == tripodCol && r >= figBottom && r < rows)
                    {
                        value = figure;
                    }

                    buffer[(r * cols) + c] = value;
                }
            }
        }
    }
}
