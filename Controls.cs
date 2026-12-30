using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RezaVoiceMixer
{
    // Console-style controls drawn by hand: rotary knob, vertical fader,
    // segmented level meter and a strip card with a coloured top edge.
    internal static class Theme
    {
        public static readonly Color Back = Color.FromArgb(10, 10, 13);
        public static readonly Color Panel = Color.FromArgb(18, 18, 23);
        public static readonly Color Card = Color.FromArgb(26, 26, 33);
        public static readonly Color CardTop = Color.FromArgb(34, 34, 43);
        public static readonly Color CardEdge = Color.FromArgb(64, 58, 42);
        public static readonly Color Gold = Color.FromArgb(242, 201, 76);
        public static readonly Color GoldDim = Color.FromArgb(138, 109, 31);
        public static readonly Color Green = Color.FromArgb(126, 231, 135);
        public static readonly Color Blue = Color.FromArgb(121, 184, 255);
        public static readonly Color Red = Color.FromArgb(255, 123, 114);
        public static readonly Color TextMain = Color.FromArgb(238, 238, 238);
        public static readonly Color TextDim = Color.FromArgb(153, 153, 153);
        public static readonly Color ControlBack = Color.FromArgb(42, 42, 51);
    }

    // Rounded console card: charcoal gradient, thin gold-tinted edge,
    // coloured accent line along the top (Stitch studio-console look).
    internal sealed class StripCard : Panel
    {
        public Color Accent = Theme.Gold;

        public StripCard()
        {
            BackColor = Theme.Card;
            DoubleBuffered = true;
        }

        internal static GraphicsPath Rounded(Rectangle rect, int radius)
        {
            var path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = Rounded(rect, 10))
            using (var fill = new LinearGradientBrush(rect, Theme.CardTop, Theme.Card, 90f))
            {
                g.FillPath(fill, path);
                using (var edge = new Pen(Theme.CardEdge))
                    g.DrawPath(edge, path);
            }
            using (var brush = new SolidBrush(Accent))
                g.FillRectangle(brush, 10, 0, Width - 20, 3);
        }
    }

    // Wide section bar (top bar, hardware-out row, footer).
    internal sealed class SectionPanel : Panel
    {
        public SectionPanel()
        {
            BackColor = Theme.Panel;
            DoubleBuffered = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = StripCard.Rounded(rect, 10))
            using (var fill = new LinearGradientBrush(rect,
                       Color.FromArgb(24, 24, 31), Theme.Panel, 90f))
            {
                g.FillPath(fill, path);
                using (var edge = new Pen(Theme.CardEdge))
                    g.DrawPath(edge, path);
            }
        }
    }

    // Rotary knob, integer value, drag up/down or mouse wheel.
    // Double-click resets to the default value.
    internal sealed class KnobControl : Control
    {
        private int value;
        private bool dragging;
        private int dragStartY;
        private int dragStartValue;

        public int Minimum = -12;
        public int Maximum = 12;
        public int DefaultValue = 0;
        public string Caption = "";
        public Color Accent = Theme.Gold;
        public event EventHandler ValueChanged;

        public int Value
        {
            get => value;
            set
            {
                int clamped = Math.Max(Minimum, Math.Min(Maximum, value));
                if (clamped == this.value) return;
                this.value = clamped;
                Invalidate();
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public void SetValueQuiet(int newValue)
        {
            value = Math.Max(Minimum, Math.Min(Maximum, newValue));
            Invalidate();
        }

        public KnobControl()
        {
            Size = new Size(52, 68);
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                dragging = true;
                dragStartY = e.Y;
                dragStartValue = value;
                Capture = true;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging)
                Value = dragStartValue + (dragStartY - e.Y) / 4;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            dragging = false;
            Capture = false;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            Value += e.Delta > 0 ? 1 : -1;
        }

        protected override void OnDoubleClick(EventArgs e)
        {
            base.OnDoubleClick(e);
            Value = DefaultValue;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int d = Math.Min(Width - 4, Height - 28);
            int x = (Width - d) / 2;
            int y = 2;
            var rect = new Rectangle(x, y, d, d);

            float fraction = (float)(value - Minimum) / (Maximum - Minimum);
            float startAngle = 135f;
            float sweep = 270f * fraction;

            using (var track = new Pen(Color.FromArgb(60, 60, 70), 3f))
                g.DrawArc(track, rect, startAngle, 270f);
            if (sweep > 0)
                using (var arc = new Pen(Accent, 3f))
                    g.DrawArc(arc, rect, startAngle, sweep);

            using (var tickPen = new Pen(Color.FromArgb(92, 92, 106), 1.5f))
            {
                for (int i = 0; i <= 10; i++)
                {
                    double a = (135f + 27f * i) * Math.PI / 180.0;
                    float tx = x + d / 2f, ty = y + d / 2f;
                    g.DrawLine(tickPen,
                        tx + (float)Math.Cos(a) * (d / 2f - 1),
                        ty + (float)Math.Sin(a) * (d / 2f - 1),
                        tx + (float)Math.Cos(a) * (d / 2f + 2),
                        ty + (float)Math.Sin(a) * (d / 2f + 2));
                }
            }
            using (var body = new LinearGradientBrush(
                       new Rectangle(x + 5, y + 5, d - 10, d - 10),
                       Color.FromArgb(58, 58, 70), Color.FromArgb(22, 22, 29), 90f))
                g.FillEllipse(body, x + 5, y + 5, d - 10, d - 10);
            using (var rim = new Pen(Theme.CardEdge))
                g.DrawEllipse(rim, x + 5, y + 5, d - 10, d - 10);

            double angle = (startAngle + sweep) * Math.PI / 180.0;
            float cx = x + d / 2f, cy = y + d / 2f;
            float px = cx + (float)Math.Cos(angle) * (d / 2f - 8);
            float py = cy + (float)Math.Sin(angle) * (d / 2f - 8);
            using (var pointer = new Pen(Accent, 2.5f))
                g.DrawLine(pointer, cx, cy, px, py);

            using (var font = new Font("Segoe UI", 8f))
            using (var brush = new SolidBrush(Theme.TextDim))
            {
                var format = new StringFormat { Alignment = StringAlignment.Center };
                g.DrawString(Caption, font, brush,
                    new RectangleF(0, y + d + 2, Width, 14), format);
                using (var valueBrush = new SolidBrush(Theme.TextMain))
                    g.DrawString(value > 0 ? "+" + value : value.ToString(), font, valueBrush,
                        new RectangleF(0, y + d + 15, Width, 14), format);
            }
        }
    }

    // Vertical console fader, integer value 0..Maximum.
    internal sealed class FaderControl : Control
    {
        private int value = 100;
        private bool dragging;

        public int Maximum = 150;
        public Color Accent = Theme.Gold;
        public event EventHandler ValueChanged;

        public int Value
        {
            get => value;
            set
            {
                int clamped = Math.Max(0, Math.Min(Maximum, value));
                if (clamped == this.value) return;
                this.value = clamped;
                Invalidate();
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public void SetValueQuiet(int newValue)
        {
            value = Math.Max(0, Math.Min(Maximum, newValue));
            Invalidate();
        }

        public FaderControl()
        {
            Size = new Size(46, 210);
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
        }

        private int TrackTop => 10;
        private int TrackBottom => Height - 26;

        private void SetFromY(int y)
        {
            float fraction = 1f - (float)(y - TrackTop) / (TrackBottom - TrackTop);
            Value = (int)Math.Round(fraction * Maximum);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                dragging = true;
                Capture = true;
                SetFromY(e.Y);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging) SetFromY(e.Y);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            dragging = false;
            Capture = false;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            Value += e.Delta > 0 ? 3 : -3;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int cx = Width / 2;

            using (var tick = new Pen(Color.FromArgb(70, 70, 82)))
            {
                for (int i = 0; i <= 10; i++)
                {
                    int y = TrackTop + (TrackBottom - TrackTop) * i / 10;
                    int len = i % 5 == 0 ? 9 : 5;
                    g.DrawLine(tick, cx - 14 - len, y, cx - 14, y);
                    g.DrawLine(tick, cx + 14, y, cx + 14 + len, y);
                }
            }
            using (var track = new Pen(Color.FromArgb(16, 16, 20), 6f))
                g.DrawLine(track, cx, TrackTop, cx, TrackBottom);
            using (var trackEdge = new Pen(Theme.CardEdge, 1f))
                g.DrawLine(trackEdge, cx - 3, TrackTop, cx - 3, TrackBottom);

            float fraction = (float)value / Maximum;
            int handleY = TrackBottom - (int)((TrackBottom - TrackTop) * fraction);
            var handle = new Rectangle(cx - 17, handleY - 9, 34, 18);
            using (var path = StripCard.Rounded(handle, 4))
            using (var body = new LinearGradientBrush(handle,
                       Color.FromArgb(66, 66, 80), Color.FromArgb(28, 28, 37), 90f))
            {
                g.FillPath(body, path);
                using (var rim = new Pen(Accent, 1.5f))
                    g.DrawPath(rim, path);
            }
            using (var grip = new Pen(Accent, 2f))
                g.DrawLine(grip, handle.Left + 4, handleY, handle.Right - 4, handleY);

            using (var font = new Font("Segoe UI", 8.5f, FontStyle.Bold))
            using (var brush = new SolidBrush(Theme.TextMain))
            {
                var format = new StringFormat { Alignment = StringAlignment.Center };
                string db = value <= 0 ? "-inf dB"
                    : (20 * Math.Log10(value / 100.0)).ToString("+0.0;-0.0;0.0") + " dB";
                g.DrawString(db, font, brush,
                    new RectangleF(-6, Height - 20, Width + 12, 16), format);
            }
        }
    }

    // Segmented level meter, green at the bottom, gold, red at the top.
    internal sealed class MeterControl : Control
    {
        private float level;
        private float peakHold;

        public float Level
        {
            get => level;
            set
            {
                float clamped = Math.Max(0f, Math.Min(1f, value));
                peakHold = Math.Max(clamped, peakHold * 0.995f);
                if (Math.Abs(clamped - level) < 0.005f) return;
                level = clamped;
                Invalidate();
            }
        }

        public MeterControl()
        {
            Size = new Size(14, 210);
            DoubleBuffered = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            const int segments = 24;
            int gap = 2;
            int segHeight = (Height - gap * (segments - 1)) / segments;
            int lit = (int)Math.Round(level * segments);
            for (int i = 0; i < segments; i++)
            {
                int y = Height - (i + 1) * segHeight - i * gap;
                Color color;
                if (i < segments * 0.62f) color = Theme.Green;
                else if (i < segments * 0.85f) color = Theme.Gold;
                else color = Theme.Red;
                if (i >= lit) color = Color.FromArgb(34, 34, 42);
                using (var brush = new SolidBrush(color))
                    g.FillRectangle(brush, 0, y, Width, segHeight);
            }
            int peakSeg = (int)Math.Round(peakHold * segments) - 1;
            if (peakSeg >= lit && peakSeg >= 0)
            {
                int y = Height - (peakSeg + 1) * segHeight - peakSeg * gap;
                using (var brush = new SolidBrush(Theme.Gold))
                    g.FillRectangle(brush, 0, y, Width, 2);
            }
        }
    }

    // Toggle button that lights gold while on (A1 / B1 / Mute / chips).
    internal sealed class ToggleButton : Button
    {
        private bool on;
        public Color Accent = Theme.Gold;
        public event EventHandler Toggled;

        public bool On
        {
            get => on;
            set
            {
                if (on == value) return;
                on = value;
                RefreshStyle();
                Toggled?.Invoke(this, EventArgs.Empty);
            }
        }

        public ToggleButton()
        {
            FlatStyle = FlatStyle.Flat;
            Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            Cursor = Cursors.Hand;
            RefreshStyle();
        }

        public void SetOnQuiet(bool value)
        {
            on = value;
            RefreshStyle();
        }

        private void RefreshStyle()
        {
            BackColor = on ? Accent : Theme.ControlBack;
            ForeColor = on ? Color.Black : Theme.TextMain;
            FlatAppearance.BorderColor = on ? Accent : Theme.CardEdge;
            FlatAppearance.MouseOverBackColor = on ? Accent : Color.FromArgb(54, 54, 66);
        }

        protected override void OnClick(EventArgs e)
        {
            On = !on;
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = StripCard.Rounded(rect, 6))
            {
                Color top = on ? Accent : Color.FromArgb(52, 52, 64);
                Color bottom = on ? Theme.GoldDim : Theme.ControlBack;
                if (on && Accent == Theme.Red)
                    bottom = Color.FromArgb(150, 60, 52);
                using (var fill = new LinearGradientBrush(rect, top, bottom, 90f))
                    g.FillPath(fill, path);
                using (var edge = new Pen(on ? Accent : Theme.CardEdge))
                    g.DrawPath(edge, path);
            }
            TextRenderer.DrawText(g, Text, Font, rect,
                on ? Color.Black : Theme.TextMain,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}

namespace RezaVoiceMixer
{
    // Cassette-style recorder face: two tape reels and a window,
    // drawn behind the record/play/stop buttons.
    internal sealed class CassettePanel : Panel
    {
        public bool Recording;
        public float ReelAngle;

        public CassettePanel()
        {
            BackColor = Theme.Card;
            DoubleBuffered = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = StripCard.Rounded(rect, 10))
            using (var fill = new LinearGradientBrush(rect,
                       Color.FromArgb(30, 30, 39), Theme.Card, 90f))
            {
                g.FillPath(fill, path);
                using (var edge = new Pen(Theme.CardEdge))
                    g.DrawPath(edge, path);
            }
            using (var window = new SolidBrush(Color.FromArgb(14, 14, 18)))
            using (var wpath = StripCard.Rounded(
                       new Rectangle(38, 20, Width - 76, 42), 8))
                g.FillPath(window, wpath);

            int reelY = 26, reelD = 30;
            DrawReel(g, 52, reelY, reelD, ReelAngle);
            DrawReel(g, Width - 52 - reelD, reelY, reelD, ReelAngle);
            using (var tape = new Pen(Color.FromArgb(90, 70, 30), 3f))
                g.DrawLine(tape, 52 + reelD / 2, reelY + reelD / 2,
                    Width - 52 - reelD / 2, reelY + reelD / 2);
            if (Recording)
                using (var dot = new SolidBrush(Theme.Red))
                    g.FillEllipse(dot, Width / 2 - 5, 8, 10, 10);
        }

        private void DrawReel(Graphics g, int x, int y, int d, float angleOffset)
        {
            using (var body = new SolidBrush(Color.FromArgb(32, 32, 40)))
                g.FillEllipse(body, x, y, d, d);
            using (var rim = new Pen(Theme.GoldDim, 1.5f))
                g.DrawEllipse(rim, x, y, d, d);
            int cx = x + d / 2, cy = y + d / 2;
            using (var spoke = new Pen(Theme.Gold, 2f))
            {
                for (int i = 0; i < 3; i++)
                {
                    double angle = angleOffset + i * Math.PI * 2 / 3;
                    g.DrawLine(spoke, cx, cy,
                        cx + (float)Math.Cos(angle) * (d / 2 - 3),
                        cy + (float)Math.Sin(angle) * (d / 2 - 3));
                }
            }
        }
    }
}
