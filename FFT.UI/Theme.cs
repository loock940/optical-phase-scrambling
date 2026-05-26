using System.Drawing;

namespace FFT.UI
{
    internal static class Theme
    {
        public static readonly Color Background = Color.FromArgb(10, 10, 12);
        public static readonly Color CardBackground = Color.FromArgb(20, 20, 26);
        public static readonly Color CardBorder = Color.FromArgb(38, 38, 48);
        public static readonly Color CardElevated = Color.FromArgb(28, 28, 36);

        public static readonly Color TextPrimary = Color.FromArgb(235, 235, 240);
        public static readonly Color TextSecondary = Color.FromArgb(140, 140, 155);
        public static readonly Color TextMuted = Color.FromArgb(95, 95, 110);

        public static readonly Color AccentPurple = Color.FromArgb(138, 123, 255);
        public static readonly Color AccentPurpleHover = Color.FromArgb(158, 145, 255);
        public static readonly Color AccentGreen = Color.FromArgb(120, 220, 160);
        public static readonly Color AccentRed = Color.FromArgb(255, 107, 107);
        public static readonly Color AccentAmber = Color.FromArgb(255, 200, 100);

        public static readonly Color ConsoleBackground = Color.FromArgb(8, 8, 10);
        public static readonly Color ConsoleBorder = Color.FromArgb(48, 48, 60);

        public static Font Display(float size, FontStyle style = FontStyle.Bold)
        {
            return new Font("Segoe UI", size, style);
        }

        public static Font Body(float size, FontStyle style = FontStyle.Regular)
        {
            return new Font("Segoe UI", size, style);
        }

        public static Font Mono(float size, FontStyle style = FontStyle.Regular)
        {
            return new Font("Consolas", size, style);
        }
    }
}
