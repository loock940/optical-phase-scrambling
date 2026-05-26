using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using FFT.Core;
using FFT.Imaging;

namespace FFT.UI
{
    public sealed class MainForm : Form
    {
        private const int ImageSize = 128;

        private readonly ProcessingPipeline _pipeline;
        private readonly BitmapAdapter _originalAdapter;
        private readonly BitmapAdapter _scrambledAdapter;
        private readonly BitmapAdapter _spectrumAdapter;
        private readonly BitmapAdapter _phaseAdapter;
        private readonly BitmapAdapter _recoveredAdapter;
        private readonly SpectrumRenderer _spectrumRenderer;
        private readonly double[] _spectrumDisplay;
        private readonly double[] _phaseDisplay;

        private readonly PictureBox _picOriginal;
        private readonly PictureBox _picSpectrum;
        private readonly PictureBox _picPhase;
        private readonly PictureBox _picScrambled;
        private readonly PictureBox _picRecovered;
        private readonly TextBox _passwordBox;
        private readonly RadioButton _radioPassword;
        private readonly RadioButton _radioKeyFile;
        private readonly TextBox _keyFilePath;
        private readonly GhostButton _btnLoadImage;
        private readonly GhostButton _btnLoadKey;
        private readonly AccentButton _btnEncrypt;
        private readonly GhostButton _btnDecrypt;
        private readonly GhostButton _btnExportPackage;
        private readonly GhostButton _btnImportPackage;
        private readonly Label _lblStage;
        private readonly Label _lblMse;
        private readonly Label _lblPsnr;
        private readonly ProgressBar _progressBar;
        private readonly LogConsole _console;
        private readonly HistogramPanel _histOriginal;
        private readonly HistogramPanel _histScrambled;
        private readonly HistogramPanel _histRecovered;

        private byte[] _keyFileBytes;
        private int _keyFileLength;
        private bool _hasImage;
        private bool _hasScrambled;
        private bool _isProcessing;

        public MainForm()
        {
            _pipeline = new ProcessingPipeline(ImageSize, ImageSize, 256);
            _originalAdapter = new BitmapAdapter(ImageSize, ImageSize);
            _scrambledAdapter = new BitmapAdapter(ImageSize, ImageSize);
            _spectrumAdapter = new BitmapAdapter(ImageSize, ImageSize);
            _phaseAdapter = new BitmapAdapter(ImageSize, ImageSize);
            _recoveredAdapter = new BitmapAdapter(ImageSize, ImageSize);
            _spectrumRenderer = new SpectrumRenderer(ImageSize, ImageSize);
            _spectrumDisplay = new double[ImageSize * ImageSize];
            _phaseDisplay = new double[ImageSize * ImageSize];
            _keyFileBytes = new byte[8192];

            Text = "FFT Phase Scrambling — Optical Cryptography Lab";
            ClientSize = new Size(1440, 980);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Background;
            ForeColor = Theme.TextPrimary;
            Font = Theme.Body(9.5f);
            MinimumSize = new Size(1320, 880);
            AutoScroll = true;

            Label title = new Label
            {
                Text = "Optical Phase Scrambling",
                Font = Theme.Display(20f, FontStyle.Bold),
                ForeColor = Theme.TextPrimary,
                Left = 28, Top = 20, AutoSize = true
            };
            Label subtitle = new Label
            {
                Text = "DFT 2D pura · motor NASA JPL · " + ImageSize + " × " + ImageSize + " · pacote .fft transportável",
                Font = Theme.Body(10f),
                ForeColor = Theme.TextSecondary,
                Left = 28, Top = 56, AutoSize = true
            };
            Controls.Add(title);
            Controls.Add(subtitle);

            CardPanel visualizationCard = new CardPanel
            {
                Left = 20, Top = 95,
                Width = 940, Height = 320
            };
            Controls.Add(visualizationCard);

            Label visTag = MakeSectionTag("Visualização", Theme.AccentPurple);
            visTag.Parent = visualizationCard;
            visTag.Location = new Point(20, 16);
            Label visTitle = new Label
            {
                Text = "Domínio espacial e domínio da frequência",
                Font = Theme.Display(13f, FontStyle.Bold),
                ForeColor = Theme.TextPrimary,
                Left = 20, Top = 44, AutoSize = true,
                Parent = visualizationCard
            };
            Label visHint = new Label
            {
                Text = "Clique duplo em qualquer painel para abrir em tela grande com zoom e salvar.",
                Font = Theme.Body(9f),
                ForeColor = Theme.TextMuted,
                Left = 20, Top = 68, AutoSize = true,
                Parent = visualizationCard
            };

            _picOriginal = BuildPicture(visualizationCard, 20, 110, "Original");
            _picSpectrum = BuildPicture(visualizationCard, 200, 110, "Magnitude (log)");
            _picPhase = BuildPicture(visualizationCard, 380, 110, "Fase embaralhada");
            _picScrambled = BuildPicture(visualizationCard, 560, 110, "Imagem cifrada");
            _picRecovered = BuildPicture(visualizationCard, 740, 110, "Recuperada");

            CardPanel controlCard = new CardPanel
            {
                Left = 20, Top = 425,
                Width = 595, Height = 320
            };
            Controls.Add(controlCard);

            Label ctrlTag = MakeSectionTag("Controles", Theme.AccentGreen);
            ctrlTag.Parent = controlCard;
            ctrlTag.Location = new Point(20, 16);
            Label ctrlTitle = new Label
            {
                Text = "Chave criptográfica e ações",
                Font = Theme.Display(13f, FontStyle.Bold),
                ForeColor = Theme.TextPrimary,
                Left = 20, Top = 44, AutoSize = true,
                Parent = controlCard
            };

            _radioPassword = new RadioButton
            {
                Text = "Senha de texto",
                Left = 20, Top = 80, Width = 140,
                Checked = true,
                ForeColor = Theme.TextPrimary,
                BackColor = Theme.CardBackground,
                Font = Theme.Body(9.5f),
                Parent = controlCard
            };
            _radioKeyFile = new RadioButton
            {
                Text = "Arquivo .key",
                Left = 170, Top = 80, Width = 140,
                ForeColor = Theme.TextPrimary,
                BackColor = Theme.CardBackground,
                Font = Theme.Body(9.5f),
                Parent = controlCard
            };

            _passwordBox = new TextBox
            {
                Left = 20, Top = 112, Width = 400, Height = 28,
                UseSystemPasswordChar = true,
                BackColor = Theme.CardElevated,
                ForeColor = Theme.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = Theme.Mono(10f),
                Parent = controlCard
            };

            _keyFilePath = new TextBox
            {
                Left = 20, Top = 150, Width = 280, Height = 28,
                ReadOnly = true,
                BackColor = Theme.CardElevated,
                ForeColor = Theme.TextSecondary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = Theme.Mono(9.5f),
                Text = "(nenhum arquivo carregado)",
                Parent = controlCard
            };

            _btnLoadKey = new GhostButton
            {
                Text = "Selecionar .key",
                Left = 310, Top = 148, Width = 130,
                Parent = controlCard
            };
            _btnLoadKey.Click += OnLoadKeyClicked;

            _btnLoadImage = new GhostButton
            {
                Text = "Carregar imagem",
                Left = 20, Top = 198, Width = 160,
                Parent = controlCard
            };
            _btnLoadImage.Click += OnLoadImageClicked;

            _btnEncrypt = new AccentButton
            {
                Text = "Cifrar",
                Left = 190, Top = 198, Width = 130,
                Enabled = false,
                Parent = controlCard
            };
            _btnEncrypt.Click += OnEncryptClicked;

            _btnDecrypt = new GhostButton
            {
                Text = "Decifrar",
                Left = 330, Top = 198, Width = 130,
                Enabled = false,
                Parent = controlCard
            };
            _btnDecrypt.Click += OnDecryptClicked;

            Label transportLabel = new Label
            {
                Text = "Transporte do pacote cifrado (.fft)",
                Left = 20, Top = 242, AutoSize = true,
                ForeColor = Theme.TextMuted,
                Font = Theme.Body(8.5f, FontStyle.Bold),
                Parent = controlCard
            };

            _btnExportPackage = new GhostButton
            {
                Text = "Exportar .fft",
                Left = 20, Top = 262, Width = 160,
                Enabled = false,
                Parent = controlCard
            };
            _btnExportPackage.Click += OnExportPackageClicked;

            _btnImportPackage = new GhostButton
            {
                Text = "Importar .fft",
                Left = 190, Top = 262, Width = 160,
                Parent = controlCard
            };
            _btnImportPackage.Click += OnImportPackageClicked;

            CardPanel metricsCard = new CardPanel
            {
                Left = 630, Top = 425,
                Width = 330, Height = 320
            };
            Controls.Add(metricsCard);

            Label mTag = MakeSectionTag("Métricas", Theme.AccentAmber);
            mTag.Parent = metricsCard;
            mTag.Location = new Point(20, 16);
            Label mTitle = new Label
            {
                Text = "Telemetria de recuperação",
                Font = Theme.Display(13f, FontStyle.Bold),
                ForeColor = Theme.TextPrimary,
                Left = 20, Top = 44, AutoSize = true,
                Parent = metricsCard
            };

            _lblStage = new Label
            {
                Left = 20, Top = 82, Width = 290, Height = 22,
                Text = "Estágio: aguardando",
                ForeColor = Theme.TextSecondary,
                Font = Theme.Mono(9.5f),
                Parent = metricsCard
            };

            _progressBar = new ProgressBar
            {
                Left = 20, Top = 108, Width = 290, Height = 8,
                Minimum = 0, Maximum = 100,
                ForeColor = Theme.AccentPurple,
                BackColor = Theme.CardElevated,
                Style = ProgressBarStyle.Continuous,
                Parent = metricsCard
            };

            Label mseLabel = new Label
            {
                Text = "MSE",
                Left = 20, Top = 140, AutoSize = true,
                ForeColor = Theme.TextMuted,
                Font = Theme.Body(9f, FontStyle.Bold),
                Parent = metricsCard
            };
            _lblMse = new Label
            {
                Left = 20, Top = 158, Width = 290, Height = 26,
                Text = "—",
                ForeColor = Theme.AccentGreen,
                Font = Theme.Mono(14f, FontStyle.Bold),
                Parent = metricsCard
            };

            Label psnrLabel = new Label
            {
                Text = "PSNR",
                Left = 20, Top = 196, AutoSize = true,
                ForeColor = Theme.TextMuted,
                Font = Theme.Body(9f, FontStyle.Bold),
                Parent = metricsCard
            };
            _lblPsnr = new Label
            {
                Left = 20, Top = 214, Width = 290, Height = 26,
                Text = "—",
                ForeColor = Theme.AccentGreen,
                Font = Theme.Mono(14f, FontStyle.Bold),
                Parent = metricsCard
            };

            Label psnrHint = new Label
            {
                Left = 20, Top = 252, Width = 290,
                Text = "PSNR > 30 dB: chave correta\nPSNR < 25 dB: chave incorreta",
                ForeColor = Theme.TextMuted,
                Font = Theme.Body(8.5f),
                AutoSize = false,
                Height = 40,
                Parent = metricsCard
            };

            CardPanel consoleCard = new CardPanel
            {
                Left = 975, Top = 95,
                Width = 445, Height = 650,
                FillColor = Theme.ConsoleBackground,
                BorderColor = Theme.ConsoleBorder
            };
            Controls.Add(consoleCard);

            Label cTag = MakeSectionTag("Console de execução", Theme.AccentRed);
            cTag.Parent = consoleCard;
            cTag.Location = new Point(20, 16);
            Label cTitle = new Label
            {
                Text = "Telemetria do motor matemático",
                Font = Theme.Display(13f, FontStyle.Bold),
                ForeColor = Theme.TextPrimary,
                Left = 20, Top = 44, AutoSize = true,
                BackColor = Theme.ConsoleBackground,
                Parent = consoleCard
            };

            _console = new LogConsole
            {
                Left = 20, Top = 80,
                Width = 405, Height = 550,
                Parent = consoleCard
            };

            Label histSectionLabel = new Label
            {
                Text = "ANÁLISE ESTATÍSTICA — DISTRIBUIÇÃO DE INTENSIDADE DOS PIXELS",
                Font = Theme.Display(8.5f, FontStyle.Bold),
                ForeColor = Theme.AccentPurple,
                Left = 28, Top = 760, AutoSize = true
            };
            Controls.Add(histSectionLabel);

            _histOriginal = BuildHistogramCard(20, 785, 305, 175, "Imagem Original", Theme.AccentPurple);
            _histScrambled = BuildHistogramCard(335, 785, 305, 175, "Imagem Cifrada", Theme.AccentAmber);
            _histRecovered = BuildHistogramCard(650, 785, 305, 175, "Imagem Recuperada", Theme.AccentGreen);

            _console.WriteAccent("Optical Phase Scrambling — sistema inicializado");
            _console.WriteInfo("Motor: DFT 2D pura " + ImageSize + "×" + ImageSize + " · O(N^3) separável");
            _console.WriteInfo("Restrições JPL: alocação estática, sem Complex, sem LINQ");
            _console.WriteInfo("Pacote .fft: transporte da imagem cifrada para outro host");
            _console.WriteInfo("Aguardando imagem ou pacote...");
        }

        private HistogramPanel BuildHistogramCard(int left, int top, int width, int height, string title, Color color)
        {
            CardPanel card = new CardPanel
            {
                Left = left, Top = top, Width = width, Height = height
            };
            Controls.Add(card);

            HistogramPanel hist = new HistogramPanel
            {
                Left = 8, Top = 8,
                Width = width - 16, Height = height - 16,
                Title = title,
                BarColor = color,
                BackColor = Theme.CardBackground,
                Parent = card
            };
            return hist;
        }

        private static Label MakeSectionTag(string text, Color accent)
        {
            return new Label
            {
                Text = "• " + text.ToUpperInvariant(),
                AutoSize = true,
                ForeColor = accent,
                Font = Theme.Display(8.5f, FontStyle.Bold),
                BackColor = Color.Transparent
            };
        }

        private PictureBox BuildPicture(Control parent, int left, int top, string caption)
        {
            Label lbl = new Label
            {
                Text = caption,
                Left = left, Top = top - 22, Width = 160,
                ForeColor = Theme.TextSecondary,
                Font = Theme.Body(9f, FontStyle.Bold),
                BackColor = Theme.CardBackground,
                Parent = parent
            };
            PictureBox pic = new PictureBox
            {
                Left = left, Top = top, Width = 160, Height = 160,
                SizeMode = PictureBoxSizeMode.StretchImage,
                BackColor = Color.Black,
                BorderStyle = BorderStyle.None,
                Parent = parent,
                Cursor = Cursors.Hand
            };
            pic.DoubleClick += (s, e) =>
            {
                if (pic.Image == null) return;
                using (ZoomViewer viewer = new ZoomViewer(caption, (Bitmap)pic.Image))
                {
                    viewer.ShowDialog(this);
                }
            };
            return pic;
        }

        private void OnLoadImageClicked(object? sender, EventArgs e)
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Filter = "Imagens|*.bmp;*.png;*.jpg;*.jpeg";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                using (Bitmap src = new Bitmap(dlg.FileName))
                {
                    _originalAdapter.LoadGrayscaleNormalized(src, _pipeline.OriginalImageBuffer);
                }
                _originalAdapter.RenderNormalizedToBuffer(_pipeline.OriginalImageBuffer);
                AssignImage(_picOriginal, _originalAdapter.RenderBuffer);
                _hasImage = true;
                _btnEncrypt.Enabled = true;

                _histOriginal.SetData(_pipeline.OriginalImageBuffer);
                _console.WriteSuccess("Imagem carregada: " + Path.GetFileName(dlg.FileName));
                _console.WriteInfo("Convertida para tons de cinza " + ImageSize + "×" + ImageSize + " (Rec. 601)");
            }
        }

        private void OnLoadKeyClicked(object? sender, EventArgs e)
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Filter = "Arquivo de chave|*.key;*.bin;*.*";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                byte[] bytes = File.ReadAllBytes(dlg.FileName);
                int copy = (bytes.Length < _keyFileBytes.Length) ? bytes.Length : _keyFileBytes.Length;
                for (int i = 0; i < copy; i++) _keyFileBytes[i] = bytes[i];
                _keyFileLength = copy;
                _keyFilePath.Text = Path.GetFileName(dlg.FileName) + " (" + copy + " bytes)";
                _radioKeyFile.Checked = true;
                _console.WriteSuccess("Arquivo de chave carregado: " + copy + " bytes");
            }
        }

        private async void OnEncryptClicked(object? sender, EventArgs e)
        {
            if (!_hasImage || _isProcessing) return;
            _isProcessing = true;
            SetControlsEnabled(false);
            ProcessingStage lastStage = ProcessingStage.Idle;

            IProgress<ProcessingState> reporter = new Progress<ProcessingState>(state =>
            {
                OnProgress(state);
                if (state.Stage != lastStage)
                {
                    lastStage = state.Stage;
                    LogStageStart(state.Stage, "cifrando");
                }
            });

            try
            {
                bool usePassword = _radioPassword.Checked;
                string password = _passwordBox.Text;
                byte[] keyBytes = _keyFileBytes;
                int keyLen = _keyFileLength;

                _console.WriteAccent("──────── INÍCIO DA CIFRAGEM ────────");
                _console.WriteInfo("Modo: " + (usePassword ? "Senha (FNV-1a 64-bit + LCG)" : "Arquivo .key (" + keyLen + " bytes)"));
                if (usePassword) _console.WriteInfo("Derivando chave da senha: " + Mask(password));

                System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();

                await Task.Run(() =>
                {
                    if (usePassword) _pipeline.EncryptWithPassword(password, reporter);
                    else _pipeline.EncryptWithKeyFile(keyBytes, keyLen, reporter);
                });

                sw.Stop();

                _spectrumRenderer.RenderMagnitudeLog(
                    _pipeline.SpectrumRealBuffer, _pipeline.SpectrumImagBuffer, _spectrumDisplay);
                _spectrumRenderer.RenderPhase(_pipeline.PhaseBuffer, _phaseDisplay);

                _spectrumAdapter.RenderNormalizedToBuffer(_spectrumDisplay);
                _phaseAdapter.RenderNormalizedToBuffer(_phaseDisplay);
                _scrambledAdapter.RenderNormalizedToBuffer(_pipeline.ScrambledImageBuffer);

                AssignImage(_picSpectrum, _spectrumAdapter.RenderBuffer);
                AssignImage(_picPhase, _phaseAdapter.RenderBuffer);
                AssignImage(_picScrambled, _scrambledAdapter.RenderBuffer);

                _histScrambled.SetData(_pipeline.ScrambledImageBuffer);

                _console.WriteSuccess("Cifragem completa em " + sw.ElapsedMilliseconds + " ms");
                _console.WriteInfo("Magnitude preservada · fase embaralhada com simetria hermitiana");

                _hasScrambled = true;
                _btnDecrypt.Enabled = true;
                _btnExportPackage.Enabled = true;
            }
            catch (Exception ex)
            {
                _console.WriteError("Falha: " + ex.Message);
            }
            finally
            {
                _isProcessing = false;
                SetControlsEnabled(true);
            }
        }

        private async void OnDecryptClicked(object? sender, EventArgs e)
        {
            if (_isProcessing || !_hasScrambled) return;
            _isProcessing = true;
            SetControlsEnabled(false);
            ProcessingStage lastStage = ProcessingStage.Idle;

            IProgress<ProcessingState> reporter = new Progress<ProcessingState>(state =>
            {
                OnProgress(state);
                if (state.Stage != lastStage)
                {
                    lastStage = state.Stage;
                    LogStageStart(state.Stage, "decifrando");
                }
            });

            try
            {
                bool usePassword = _radioPassword.Checked;
                string password = _passwordBox.Text;
                byte[] keyBytes = _keyFileBytes;
                int keyLen = _keyFileLength;

                _console.WriteAccent("──────── INÍCIO DA DECIFRAGEM ────────");
                _console.WriteInfo("Modo: " + (usePassword ? "Senha" : "Arquivo .key"));
                if (usePassword) _console.WriteInfo("Tentando senha: " + Mask(password));

                System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();

                await Task.Run(() =>
                {
                    if (usePassword) _pipeline.DecryptWithPassword(password, reporter);
                    else _pipeline.DecryptWithKeyFile(keyBytes, keyLen, reporter);
                });

                sw.Stop();

                _recoveredAdapter.RenderNormalizedToBuffer(_pipeline.RecoveredImageBuffer);
                AssignImage(_picRecovered, _recoveredAdapter.RenderBuffer);
                _histRecovered.SetData(_pipeline.RecoveredImageBuffer);

                double mse = _pipeline.EvaluateMse();
                double psnr = _pipeline.EvaluatePsnr(1.0);
                _lblMse.Text = mse.ToString("E6");
                _lblPsnr.Text = double.IsPositiveInfinity(psnr) ? "∞ dB (exato)" : (psnr.ToString("F2") + " dB");

                Color metricColor = psnr > 30.0 ? Theme.AccentGreen : (psnr > 15.0 ? Theme.AccentAmber : Theme.AccentRed);
                _lblMse.ForeColor = metricColor;
                _lblPsnr.ForeColor = metricColor;

                _console.WriteSuccess("Decifragem completa em " + sw.ElapsedMilliseconds + " ms");
                _console.WriteInfo("MSE = " + mse.ToString("E6"));
                if (double.IsPositiveInfinity(psnr))
                {
                    _console.WriteSuccess("PSNR = ∞ dB — reconstrução numericamente exata");
                }
                else if (psnr > 30.0)
                {
                    _console.WriteSuccess("PSNR = " + psnr.ToString("F2") + " dB — chave correta");
                }
                else
                {
                    _console.WriteError("PSNR = " + psnr.ToString("F2") + " dB — chave INCORRETA, sinal destruído");
                }
            }
            catch (Exception ex)
            {
                _console.WriteError("Falha: " + ex.Message);
            }
            finally
            {
                _isProcessing = false;
                SetControlsEnabled(true);
            }
        }

        private void OnExportPackageClicked(object? sender, EventArgs e)
        {
            if (!_hasScrambled)
            {
                _console.WriteWarn("Cifre uma imagem antes de exportar.");
                return;
            }
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Filter = "Pacote FFT (*.fft)|*.fft";
                dlg.DefaultExt = "fft";
                dlg.FileName = "imagem_cifrada.fft";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    ScrambledPackage.Save(dlg.FileName, ImageSize, ImageSize, _pipeline.ScrambledImageBuffer);
                    _console.WriteSuccess("Pacote .fft exportado: " + Path.GetFileName(dlg.FileName));
                    _console.WriteInfo("Tamanho: " + new FileInfo(dlg.FileName).Length + " bytes (" + ImageSize + "×" + ImageSize + " doubles + header)");
                    _console.WriteInfo("Para decifrar em outro host: envie este arquivo + a chave.");
                }
                catch (Exception ex)
                {
                    _console.WriteError("Erro ao exportar: " + ex.Message);
                }
            }
        }

        private void OnImportPackageClicked(object? sender, EventArgs e)
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Filter = "Pacote FFT (*.fft)|*.fft|Todos|*.*";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    ScrambledPackage.Load(dlg.FileName, ImageSize, ImageSize, _pipeline.ScrambledImageBuffer);
                    _scrambledAdapter.RenderNormalizedToBuffer(_pipeline.ScrambledImageBuffer);
                    AssignImage(_picScrambled, _scrambledAdapter.RenderBuffer);
                    _histScrambled.SetData(_pipeline.ScrambledImageBuffer);

                    _hasScrambled = true;
                    _btnDecrypt.Enabled = true;
                    _btnExportPackage.Enabled = true;

                    _console.WriteSuccess("Pacote .fft importado: " + Path.GetFileName(dlg.FileName));
                    _console.WriteInfo("Imagem cifrada carregada no buffer. Forneça a chave e clique em Decifrar.");
                }
                catch (Exception ex)
                {
                    _console.WriteError("Erro ao importar: " + ex.Message);
                }
            }
        }

        private void LogStageStart(ProcessingStage stage, string verb)
        {
            switch (stage)
            {
                case ProcessingStage.ForwardTransform:
                    _console.WriteAccent("→ DFT 2D direta — separável row→col, O(N^3)");
                    break;
                case ProcessingStage.PhaseScrambling:
                    _console.WriteAccent("→ Phase Scrambling — polar |F|·e^(jφ) + offset");
                    break;
                case ProcessingStage.InverseTransform:
                    _console.WriteAccent("→ DFT 2D inversa — voltando ao domínio espacial");
                    break;
                case ProcessingStage.Completed:
                    _console.WriteSuccess("✓ Pipeline finalizado");
                    break;
            }
        }

        private void OnProgress(ProcessingState state)
        {
            _lblStage.Text = "Estágio: " + state.Stage + " · " + state.PercentComplete + "%";
            _progressBar.Value = state.PercentComplete;
        }

        private static string Mask(string s)
        {
            if (string.IsNullOrEmpty(s)) return "(vazia)";
            if (s.Length <= 2) return new string('•', s.Length);
            return s[0] + new string('•', s.Length - 2) + s[s.Length - 1];
        }

        private static void AssignImage(PictureBox target, Bitmap source)
        {
            Image? previous = target.Image;
            target.Image = new Bitmap(source);
            if (previous != null) previous.Dispose();
        }

        private void SetControlsEnabled(bool enabled)
        {
            _btnLoadImage.Enabled = enabled;
            _btnLoadKey.Enabled = enabled;
            _btnEncrypt.Enabled = enabled && _hasImage;
            _btnDecrypt.Enabled = enabled && _hasScrambled;
            _btnExportPackage.Enabled = enabled && _hasScrambled;
            _btnImportPackage.Enabled = enabled;
            _passwordBox.Enabled = enabled;
            _radioPassword.Enabled = enabled;
            _radioKeyFile.Enabled = enabled;
        }
    }
}
