using System;
using System.Drawing;
using System.Windows.Forms;

namespace FFT.UI
{
    internal sealed class LogConsole : RichTextBox
    {
        public LogConsole()
        {
            BorderStyle = BorderStyle.None;
            BackColor = Theme.ConsoleBackground;
            ForeColor = Theme.TextPrimary;
            Font = Theme.Mono(9.5f);
            ReadOnly = true;
            Multiline = true;
            ScrollBars = RichTextBoxScrollBars.Vertical;
            DetectUrls = false;
            WordWrap = false;
        }

        public void WriteLine(string message, Color color)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => WriteLine(message, color)));
                return;
            }
            string timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
            AppendColored("[" + timestamp + "] ", Theme.TextMuted);
            AppendColored(message + Environment.NewLine, color);
            SelectionStart = TextLength;
            ScrollToCaret();
        }

        public void WriteInfo(string message)
        {
            WriteLine(message, Theme.TextPrimary);
        }

        public void WriteAccent(string message)
        {
            WriteLine(message, Theme.AccentPurple);
        }

        public void WriteSuccess(string message)
        {
            WriteLine(message, Theme.AccentGreen);
        }

        public void WriteWarn(string message)
        {
            WriteLine(message, Theme.AccentAmber);
        }

        public void WriteError(string message)
        {
            WriteLine(message, Theme.AccentRed);
        }

        public void Clear2()
        {
            if (InvokeRequired)
            {
                Invoke(new Action(Clear2));
                return;
            }
            Clear();
        }

        private void AppendColored(string text, Color color)
        {
            SelectionStart = TextLength;
            SelectionLength = 0;
            SelectionColor = color;
            AppendText(text);
            SelectionColor = ForeColor;
        }
    }
}
