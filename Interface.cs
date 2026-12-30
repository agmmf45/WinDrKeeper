// Copyright (C) 2026 Ahmed Almalki (agmmf45). Licensed under GPL-3.0.
// The windows of WinDrKeeper: the setup, the settings and how to turn the screen. All of them are dark, with an orange dot for the camera, and
// large enough for a finger. They draw themselves and need nothing but Windows Forms.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class Ui
{
    public static readonly Color Back = Color.FromArgb(18, 18, 18), Card = Color.FromArgb(30, 30, 30), Raised = Color.FromArgb(46, 46, 46), Held = Color.FromArgb(66, 66, 66);
    public static readonly Color Edge = Color.FromArgb(58, 58, 58), Line = Color.FromArgb(44, 44, 44), Dim = Color.FromArgb(98, 98, 98);
    public static readonly Color Strong = Color.FromArgb(243, 243, 243), Faint = Color.FromArgb(172, 172, 172);
    public static readonly Color Accent = Color.FromArgb(240, 138, 58), AccentHeld = Color.FromArgb(255, 164, 92), OnAccent = Color.FromArgb(36, 17, 2);

    public static float Scale = OfScreen();
    public static Size Phone { get { return Pretended.IsEmpty ? Keeper.Now() : Pretended; } }
    public static Size Pretended;  // for pictures of these windows on a computer

    private static float OfScreen() { using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) return g.DpiX / 96; }

    public static int D(float size) { return (int)Math.Round(size * Scale); }

    private static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();
    public static Font Font(float size, bool bold)
    {
        string key = size + (bold ? "b" : "") + Scale;
        Font f;
        if (!fonts.TryGetValue(key, out f)) fonts[key] = f = new Font(bold ? "Segoe UI Semibold" : "Segoe UI", size * Scale, GraphicsUnit.Pixel);
        return f;
    }

    public static GraphicsPath Round(RectangleF r, float radius)
    {
        float d = Math.Max(1, Math.Min(2 * radius, Math.Min(r.Width, r.Height)));
        GraphicsPath p = new GraphicsPath();
        p.AddArc(r.Left, r.Top, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static void Fill(Graphics g, Color color, RectangleF r, float radius)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        using (GraphicsPath p = Round(r, radius))
        using (Brush b = new SolidBrush(color)) g.FillPath(b, p);
        g.PixelOffsetMode = PixelOffsetMode.Default;
    }

    public static void Text(Graphics g, string text, Font font, Color color, RectangleF room, StringAlignment across, StringAlignment down)
    {
        g.TextRenderingHint = Scale < 1.5f ? TextRenderingHint.AntiAliasGridFit : TextRenderingHint.AntiAlias;
        using (Brush b = new SolidBrush(color))
        using (StringFormat f = new StringFormat(StringFormat.GenericTypographic) { Alignment = across, LineAlignment = down }) g.DrawString(text, font, b, room, f);
    }

    public static void Focus(Graphics g, RectangleF r, float radius)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float line = Math.Max(1, D(1.5f));
        r.Inflate(-line, -line);
        using (GraphicsPath p = Round(r, radius))
        using (Pen pen = new Pen(AccentHeld, line)) g.DrawPath(pen, p);
    }
}

enum Sign { None, Minus, Plus, Cross }

sealed class Flat : Button
{
    public bool Main, Bare;
    public Sign Sign;
    private bool over, down;

    public Flat(string text)
    {
        Text = AccessibleName = text;
        Font = Ui.Font(14, false);
    }

    protected override void OnMouseEnter(EventArgs e) { over = true; base.OnMouseEnter(e); Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { over = false; base.OnMouseLeave(e); Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { down = true; base.OnMouseDown(e); Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e) { down = false; base.OnMouseUp(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        bool lit = Enabled && (over || down);
        g.Clear(Parent is Card ? Ui.Card : Ui.Back);
        Color face = !Enabled ? (Bare ? Ui.Back : Ui.Line) : Main ? (lit ? Ui.AccentHeld : Ui.Accent) : lit ? Ui.Held : Bare ? Ui.Back : Ui.Raised;
        Color ink = !Enabled ? Ui.Dim : Main ? Ui.OnAccent : Ui.Strong;
        Ui.Fill(g, face, ClientRectangle, Ui.D(8));
        if (Sign == Sign.None) Ui.Text(g, Text, Main ? Ui.Font(14, true) : Font, ink, ClientRectangle, StringAlignment.Center, StringAlignment.Center);
        else
            using (Pen pen = new Pen(ink, Ui.D(1.6f)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                float x = Width / 2f, y = Height / 2f, r = Ui.D(5.5f);
                if (Sign == Sign.Cross)
                {
                    g.DrawLine(pen, x - r, y - r, x + r, y + r);
                    g.DrawLine(pen, x - r, y + r, x + r, y - r);
                }
                else g.DrawLine(pen, x - r, y, x + r, y);
                if (Sign == Sign.Plus) g.DrawLine(pen, x, y - r, x, y + r);
            }
        if (Focused && ShowFocusCues) Ui.Focus(g, ClientRectangle, Ui.D(8));
    }
}

// A whole row that a tap anywhere turns on or off.
sealed class Switch : CheckBox
{
    public string Note;

    public Switch(string text)
    {
        Text = AccessibleName = text;
        AutoSize = false;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(Ui.Card);
        float wide = Ui.D(44), high = Ui.D(24), x = Width - wide, y = (Height - high) / 2, gap = Ui.D(4), knob = high - 2 * gap;
        RectangleF words = new RectangleF(0, 0, x - Ui.D(8), Height);
        Color ink = Enabled ? Ui.Strong : Ui.Dim;
        if (Note == null) Ui.Text(g, Text, Ui.Font(14, false), ink, words, StringAlignment.Near, StringAlignment.Center);
        else
        {
            float middle = Height / 2f + Ui.D(1);
            Ui.Text(g, Text, Ui.Font(14, false), ink, new RectangleF(0, 0, words.Width, middle), StringAlignment.Near, StringAlignment.Far);
            Ui.Text(g, Note, Ui.Font(12, false), Enabled ? Ui.Faint : Ui.Dim, new RectangleF(0, middle, words.Width, Height - middle), StringAlignment.Near, StringAlignment.Near);
        }
        Ui.Fill(g, !Checked ? Ui.Held : Enabled ? Ui.Accent : Color.FromArgb(104, 66, 36), new RectangleF(x, y, wide, high), high / 2);
        using (Brush b = new SolidBrush(!Checked ? (Enabled ? Color.FromArgb(205, 205, 205) : Ui.Dim) : Ui.OnAccent)) g.FillEllipse(b, Checked ? x + wide - gap - knob : x + gap, y + gap, knob, knob);
        if (Focused && ShowFocusCues) Ui.Focus(g, new RectangleF(x - Ui.D(4), y - Ui.D(4), wide + Ui.D(4), high + Ui.D(8)), Ui.D(14));
    }
}

// Some choices side by side, of which one is taken.
sealed class Choices : Control
{
    private readonly One[] all;
    private bool inCard;

    public Choices(params string[] texts)
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        TabStop = false;
        all = new One[texts.Length];
        for (int i = 0; i < all.Length; ++i)
        {
            int at = i;
            all[i] = new One { Text = texts[i], AccessibleName = texts[i], AutoCheck = false };  // not checked by a click but by what comes of it
            all[i].Click += delegate { if (Taken != null) Taken(at); };
        }
        Controls.AddRange(all);
    }

    public event Action<int> Taken;
    public int Chosen { set { for (int i = 0; i < all.Length; ++i) all[i].Checked = i == value; } }

    protected override void OnParentChanged(EventArgs e)
    {
        base.OnParentChanged(e);
        inCard = Parent is Card;
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        int edge = Ui.D(3), wide = (Width - 2 * edge) / all.Length;
        for (int i = 0; i < all.Length; ++i) all[i].SetBounds(edge + i * wide, edge, i == all.Length - 1 ? Width - 2 * edge - i * wide : wide, Height - 2 * edge);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(inCard ? Ui.Card : Ui.Back);
        Ui.Fill(e.Graphics, inCard ? Ui.Back : Ui.Card, ClientRectangle, Ui.D(9));
    }

    private sealed class One : RadioButton
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(((Choices)Parent).inCard ? Ui.Back : Ui.Card);
            if (Checked) Ui.Fill(g, Enabled ? Ui.Held : Ui.Line, ClientRectangle, Ui.D(7));
            Ui.Text(g, Text, Ui.Font(13, Checked), !Enabled ? Ui.Dim : Checked ? Ui.Strong : Ui.Faint, ClientRectangle, StringAlignment.Center, StringAlignment.Center);
            if (Focused && ShowFocusCues) Ui.Focus(g, ClientRectangle, Ui.D(7));
        }
    }
}

// Words on a card or on the window.
sealed class Words : Control
{
    private readonly float size;
    private readonly bool bold;
    private readonly Color ink;
    public StringAlignment Across = StringAlignment.Near, Down = StringAlignment.Center;

    public Words(string text, float size, bool bold, Color ink)
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        this.size = size;
        this.bold = bold;
        this.ink = ink;
        Text = text;
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent is Card ? Ui.Card : Ui.Back);
        Ui.Text(e.Graphics, Text, Ui.Font(size, bold), Enabled ? ink : Ui.Dim, ClientRectangle, Across, Down);
    }
}

// Rows on a lighter ground, with a line between them.
sealed class Card : Control
{
    public const int Inset = 14, Row = 44;
    private readonly List<int> lines = new List<int>();
    public int Wide = 328, High;  // before the scale

    public Card()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        TabStop = false;
    }

    private int Next(int high)
    {
        if (High > 0) lines.Add(High);
        High += high;
        return High - high;
    }

    private void Put(Control c, int x, int y, int wide, int high)
    {
        c.SetBounds(Ui.D(x), Ui.D(y), Ui.D(wide), Ui.D(high));
        Controls.Add(c);
    }

    public void Add(Switch s)
    {
        int high = s.Note == null ? Row : Row + 14, y = Next(high);
        Put(s, Inset, y + 1, Wide - 2 * Inset, high - 2);
    }

    public void Add(Words words, Choices choices, int wide)
    {
        int y = Next(Row);
        Put(words, Inset, y + 1, Wide - 2 * Inset - wide - 8, Row - 2);
        Put(choices, Wide - Inset - wide, y + 5, wide, Row - 10);
    }

    public void Add(Words words, Flat less, Words amount, Flat more)
    {
        int y = Next(Row);
        Put(words, Inset, y + 1, 110, Row - 2);
        Put(less, Wide - Inset - 156, y + 5, 44, Row - 10);
        Put(amount, Wide - Inset - 112, y + 5, 68, Row - 10);
        Put(more, Wide - Inset - 44, y + 5, 44, Row - 10);
    }

    public void Add(Words words, Flat go, int wide)
    {
        int y = Next(Row);
        Put(words, Inset, y + 1, Wide - 2 * Inset - wide - 8, Row - 2);
        Put(go, Wide - Inset - wide, y + 5, wide, Row - 10);
    }

    public void Add(string title, string text, int high)
    {
        int y = Next(high);
        Put(new Words(title, 14, true, Ui.Strong) { Down = StringAlignment.Near }, Inset, y + 9, Wide - 2 * Inset, 20);
        Put(new Words(text, 13, false, Ui.Faint) { Down = StringAlignment.Near }, Inset, y + 29, Wide - 2 * Inset, high - 31);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Ui.Back);
        Ui.Fill(e.Graphics, Ui.Card, ClientRectangle, Ui.D(12));
        using (Brush b = new SolidBrush(Ui.Line))
            foreach (int y in lines) e.Graphics.FillRectangle(b, Ui.D(Inset), Ui.D(y), Width - 2 * Ui.D(Inset), Math.Max(1, Ui.D(0.7f)));
    }
}

struct Look
{
    public bool TopFree, Clock, ClockLeft, Signs, Buttons, Instead, BackRight, Turn, Ask, Touch;
    public int Top, Size;  // in the phone's pixels, and in percent
}

// The upper and the lower end of the phone's screen as they are with these settings, drawn by the bars themselves.
sealed class Preview : Control
{
    private readonly Buttons buttons = new Buttons(delegate { }, delegate { }, delegate { });
    private Look look;
    private bool tap;

    public Preview()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        AccessibleName = "Preview";
        if (Ui.Pretended.IsEmpty) Status.Look(true);  // the setup has no keeper that does
    }

    public void Show(Look look, bool tap)
    {
        this.look = look;
        this.tap = tap;
        buttons.Does(look.BackRight, true, look.Turn, look.Ask);
        Invalidate();
    }

    protected override void Dispose(bool all)
    {
        if (all) buttons.Dispose();
        base.Dispose(all);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(Ui.Back);
        Paint(g, Size);
        // Round corners, over what is there.
        g.SmoothingMode = SmoothingMode.AntiAlias;
        RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
        using (GraphicsPath p = Ui.Round(r, Ui.D(14)))
        using (GraphicsPath corners = Ui.Round(r, Ui.D(14)))
        using (Brush b = new SolidBrush(Ui.Back))
        using (Pen pen = new Pen(Ui.Edge, Math.Max(1, Ui.D(1))))
        {
            corners.AddRectangle(new RectangleF(-1, -1, Width + 2, Height + 2));
            g.FillPath(b, corners);
            g.DrawPath(pen, p);
        }
    }

    private new void Paint(Graphics g, Size room)
    {
        Size phone = Ui.Phone;
        float part = room.Width / (float)Math.Min(phone.Width, phone.Height), scale = Ui.Scale * part;  // the bars are as large here as they are there, beside the width
        int most = room.Height * 2 / 5, top = look.TopFree ? Math.Min(most, (int)Math.Round(look.Top * part)) : 0;
        int taskbar = look.Buttons && look.Instead ? 0 : (int)Math.Round(44 * scale);
        int row = look.Buttons ? Math.Min(most, (int)Math.Round((look.Instead ? 44 : 32) * scale * look.Size / 100)) : 0;
        int low = room.Height - taskbar - row;
        float unit = Ui.D(1);

        // A program between them.
        float strip = 22 * unit;
        using (Brush page = new SolidBrush(Color.FromArgb(38, 48, 60)))
        using (Brush title = new SolidBrush(Color.FromArgb(52, 65, 81)))
        using (Pen sign = new Pen(Color.FromArgb(170, 184, 200), 1.1f * unit))
        {
            g.FillRectangle(page, 0, top, room.Width, low - top);
            g.FillRectangle(title, 0, top, room.Width, strip);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float y = top + strip / 2, r = 3.5f * unit, x = room.Width - 16 * unit;
            g.DrawLine(sign, x - r, y - r, x + r, y + r);
            g.DrawLine(sign, x - r, y + r, x + r, y - r);
            g.DrawRectangle(sign, x - 24 * unit - r, y - r, 2 * r, 2 * r);
            g.DrawLine(sign, x - 48 * unit - r, y, x - 48 * unit + r, y);
            float[] wide = { 0.5f, 0.84f, 0.76f, 0.62f };
            for (int i = 0; i < wide.Length; ++i)
            {
                float at = top + strip + (11 + 13 * i) * unit;
                if (at + 12 * unit < low) Ui.Fill(g, Color.FromArgb(64, 79, 97), new RectangleF(14 * unit, at, wide[i] * (room.Width - 28 * unit), 5 * unit), 2.5f * unit);
            }
        }

        GraphicsState before = g.Save();
        if (top > 0)
        {
            using (Brush black = new SolidBrush(Color.Black)) g.FillRectangle(black, 0, 0, room.Width, top);
            if (look.Top >= 16 * Ui.Scale) TopBar.Draw(g, room.Width, top, scale, look.Clock, look.ClockLeft, look.Signs);
        }
        g.Restore(before);

        // The camera itself is where it is, whatever is there.
        float centre = Math.Max(6 * unit, 55 * part * (Ui.Scale / 3)), hole = Math.Max(5 * unit, 30 * part * (Ui.Scale / 3));
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (Brush black = new SolidBrush(Color.Black)) g.FillEllipse(black, room.Width / 2f - hole, centre - hole, 2 * hole, 2 * hole);
        using (Brush dot = new SolidBrush(Ui.Accent)) g.FillEllipse(dot, room.Width / 2f - hole * 0.6f, centre - hole * 0.6f, 1.2f * hole, 1.2f * hole);

        if (row > 0)
        {
            bool readable = look.TopFree && look.Top >= 16 * Ui.Scale;
            before = g.Save();
            g.TranslateTransform(0, low);
            buttons.Shows(look.Instead, look.Clock && !readable, look.Signs && !readable);
            buttons.DrawAs(g, new Size(room.Width, row), scale);
            g.Restore(before);
        }
        if (taskbar > 0)
        {
            using (Brush back = new SolidBrush(buttons.BackColor)) g.FillRectangle(back, 0, room.Height - taskbar, room.Width, taskbar);
            float y = room.Height - taskbar / 2f, s = taskbar * 0.21f, x = taskbar * 0.62f;
            using (Brush blue = new SolidBrush(Color.FromArgb(76, 194, 255)))
                for (int i = 0; i < 4; ++i) g.FillRectangle(blue, i % 2 == 0 ? x - s * 1.06f : x + s * 0.06f, i < 2 ? y - s * 1.06f : y + s * 0.06f, s, s);
            if (!look.Clock || !look.TopFree)
                Status.Draw(g, new RectangleF(room.Width / 2f, room.Height - taskbar, room.Width / 2f - taskbar * 0.4f, taskbar), true, true, false, 12 * scale, Ui.Strong, Ui.Faint);
        }
        if (tap && look.Touch) Touch.Circle(g, new PointF(room.Width * 0.62f, (top + strip + low) / 2f), 46 * unit);
    }
}

// A window without a frame of Windows': its head has the dot, the name and a cross, and can be dragged.
class Dialog : Form
{
    public const int Head = 52, Edge = 16;
    protected readonly Flat Cross = new Flat("Close") { Sign = Sign.Cross, Bare = true };
    private readonly string aside;
    private int turned = Environment.TickCount - 10000;
    public Size Whole { get; private set; }  // Windows makes it no larger than the screen

    protected Dialog(string title, string aside)
    {
        this.aside = aside;
        Text = title;
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.Manual;
        BackColor = Ui.Back;
        ForeColor = Ui.Strong;
        Font = Ui.Font(14, false);
        DoubleBuffered = true;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Cross.TabStop = false;
        Cross.Click += delegate { Close(); };
        Controls.Add(Cross);
    }

    protected void Put(Control c, int x, int y, int wide, int high)
    {
        c.SetBounds(Ui.D(x) + AutoScrollPosition.X, Ui.D(y) + AutoScrollPosition.Y, Ui.D(wide), Ui.D(high));
        if (c.Parent == null) Controls.Add(c);
    }

    // That large, in the middle of what programs may have. What is not high enough for it can be scrolled.
    protected void Take(int wide, int high)
    {
        Rectangle work = Keeper.WorkArea();
        AutoScrollPosition = Point.Empty;
        Size all = new Size(Ui.D(wide), Ui.D(high));
        bool scrolls = Ui.Pretended.IsEmpty && !work.IsEmpty && all.Height > work.Height;
        AutoScroll = scrolls;
        AutoScrollMinSize = scrolls ? new Size(1, all.Height) : Size.Empty;
        if (scrolls) all = new Size(all.Width + SystemInformation.VerticalScrollBarWidth, work.Height);
        Whole = all;
        Bounds = new Rectangle(work.Left + (work.Width - all.Width) / 2, work.Top + (work.Height - all.Height) / 2, all.Width, all.Height);
        Put(Cross, wide - 8 - 40, 6, 40, 40);
        Invalidate();
    }

    protected virtual void Arrange() { Take((int)(Width / Ui.Scale), (int)(Height / Ui.Scale)); }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams p = base.CreateParams;
            p.ClassStyle |= 0x20000 /*CS_DROPSHADOW*/;
            return p;
        }
    }

    [DllImport("dwmapi")] private static extern int DwmSetWindowAttribute(IntPtr window, int which, ref int value, int size);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int round = 2;
        try { DwmSetWindowAttribute(Handle, 33 /*DWMWA_WINDOW_CORNER_PREFERENCE*/, ref round, 4); }
        catch (DllNotFoundException) { }
        catch (EntryPointNotFoundException) { }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        GraphicsState before = g.Save();
        g.TranslateTransform(AutoScrollPosition.X, AutoScrollPosition.Y);
        using (Brush b = new SolidBrush(Ui.Accent)) g.FillEllipse(b, Ui.D(Edge + 1), Ui.D(Head / 2f - 6), Ui.D(12), Ui.D(12));
        RectangleF room = new RectangleF(Ui.D(Edge + 23), 0, Ui.D(260), Ui.D(Head) - Ui.D(1));
        Ui.Text(g, Text, Ui.Font(17, true), Ui.Strong, room, StringAlignment.Near, StringAlignment.Center);
        if (aside != null)
        {
            float wide = g.MeasureString(Text, Ui.Font(17, true), PointF.Empty, StringFormat.GenericTypographic).Width;
            room.X += wide + Ui.D(8);
            room.Y += Ui.D(1.5f);
            Ui.Text(g, aside, Ui.Font(13, false), Ui.Faint, room, StringAlignment.Near, StringAlignment.Center);
        }
        g.Restore(before);
        using (Pen pen = new Pen(Ui.Edge)) g.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == 0x84 /*WM_NCHITTEST*/ && m.Result == new IntPtr(1 /*HTCLIENT*/))
        {
            Point p = PointToClient(new Point(unchecked((int)m.LParam.ToInt64())));
            if (p.Y < Ui.D(Head) + AutoScrollPosition.Y) m.Result = new IntPtr(2 /*HTCAPTION*/);
        }
        bool room = m.Msg == 0x1A /*WM_SETTINGCHANGE*/ && m.WParam == new IntPtr(0x2F /*SPI_SETWORKAREA*/);
        if (m.Msg == Native.WM_DISPLAYCHANGE) turned = Environment.TickCount;
        if ((m.Msg == Native.WM_DISPLAYCHANGE || room) && IsHandleCreated && Visible)
        {
            // After a turn it is laid out anew, also once the bars have found their places. Otherwise it stays where a finger is on it.
            if (Environment.TickCount - turned < 3000) BeginInvoke((Action)Arrange);
            else BeginInvoke((Action)Inside);
        }
    }

    private void Inside()
    {
        Rectangle work = Keeper.WorkArea();
        int x = Math.Max(work.Left, Math.Min(Left, work.Right - Width)), y = Math.Max(work.Top, Math.Min(Top, work.Bottom - Height));
        if (x != Left || y != Top) Location = new Point(x, y);
    }
}

sealed class Installer : Dialog
{
    private const int Wide = 360, High = 392;
    private readonly Words title = new Words("", 18, true, Ui.Strong) { Down = StringAlignment.Near }, text = new Words("", 14, false, Ui.Faint) { Down = StringAlignment.Near };
    private readonly Preview preview = new Preview();
    private readonly Flat go = new Flat("Install") { Main = true }, cancel = new Flat("Cancel");
    private bool turning;  // it shows how to turn the desktop

    public Installer() : base(Setup.Name, Setup.Version)
    {
        string there = Setup.Installed;
        bool former = there == null && Former.Here;
        preview.Show(new Look { TopFree = true, Top = (int)(110 * Ui.Scale / 3), Clock = true, Signs = true, Buttons = true, Instead = true, Size = 100, Turn = true, Ask = true }, false);
        Put(preview, Edge, Head, Wide - 2 * Edge, 128);
        Put(title, Edge, 196, Wide - 2 * Edge, 28);
        Put(text, Edge, 228, Wide - 2 * Edge, 88);
        Put(go, 184, 332, 160, 44);
        Put(cancel, Edge, 332, 160, 44);
        AcceptButton = go;
        CancelButton = cancel;
        cancel.Click += delegate { Close(); };
        if (!PocketNT.Here)
        {
            Say("This needs PocketNT", "WinDrKeeper is for Windows running on a phone in PocketNT, which was not found on this device.");
            Only("Close");
        }
        else if (former)
        {
            Say("WindowKeeper has a new name", "WinDrKeeper takes its place and keeps your settings.");
            go.Text = "Update";
        }
        else if (there == null) Say("Android buttons for Windows", "Adds Back, Home and Recents, keeps programs clear of the camera, and keeps windows on the screen. It starts with Windows.");
        else
        {
            Say(there == Setup.Version ? "Install " + there + " again" : "Update to " + Setup.Version, "Version " + there + " is installed. Your settings stay as they are.");
            go.Text = there == Setup.Version ? "Install" : "Update";
        }
        go.Click += delegate
        {
            if (turning)
            {
                PocketNT.ShowMenu();
                return;
            }
            bool isNew = there == null && !former;
            go.Enabled = cancel.Enabled = Cross.Enabled = false;
            Say("One moment", isNew ? "Installing WinDrKeeper." : "Updating to WinDrKeeper " + Setup.Version + ".");
            Refresh();
            try
            {
                Setup.Install();
                Done(isNew ? "Installed" : "Updated", Keeper.Now());
            }
            catch (Exception e)
            {
                Say("The setup did not finish", e.Message);
                Only("Close");
            }
        };
        Take(Wide, High);
    }

    protected override void Arrange() { Take(Wide, High); }

    private void Say(string title, string text)
    {
        this.title.Text = title;
        this.text.Text = text;
    }

    private void Only(string close)
    {
        turning = go.Visible = false;
        cancel.Text = close;
        cancel.Enabled = Cross.Enabled = true;
        Put(cancel, Edge, 332, Wide - 2 * Edge, 44);
        cancel.Invalidate();
    }

    // PocketNT lies on its side until it is told otherwise, and only its own menu can do that.
    public void Done(string done, Size screen)
    {
        if (screen.Width <= screen.Height)
        {
            Say(done, "WinDrKeeper is running. Its settings open from the menu button in the row, or from its shortcut on the desktop.");
            Only("Done");
            return;
        }
        Say(done + ". One more step", "To make the desktop fit your phone held upright, open the menu, then Display. Under \"How the desktop lies\" choose Portrait, then Apply.");
        Only("Later");
        turning = go.Visible = go.Enabled = true;
        Put(cancel, Edge, 332, 160, 44);
        go.Text = "Open the menu";
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == Native.WM_DISPLAYCHANGE && turning && Keeper.Now().Width < Keeper.Now().Height) Done("All set", Keeper.Now());
    }
}

// How to have the desktop turn with the phone, or stay as it is: PocketNT does that, and only its own menu can tell it to. A program in a window
// of its own is an app of Android's for that, with Android's own lock.
sealed class Turning : Dialog
{
    private const int Wide = 360;
    private readonly int high;

    public Turning() : base("Turn or lock the screen", null)
    {
        Card ways = new Card();
        Flat go = new Flat("Open the menu") { Main = true }, close = new Flat("Close");
        ways.Add("As the phone is held", "The screen turns with the phone.", 58);
        ways.Add("Landscape", "Locked on its side, also when you hold the phone upright.", 74);
        ways.Add("Portrait", "Locked upright.", 58);
        Put(new Words("In PocketNT's menu open Display. Choose one of these under \"How the desktop lies\", then Apply.", 14, false, Ui.Faint) { Down = StringAlignment.Near }, Edge, Head, Wide - 2 * Edge, 62);
        Put(ways, Edge, 118, ways.Wide, ways.High);
        int y = 118 + ways.High + 12;
        Put(new Words("For one program, such as a video, open it and choose \"Window of its own\" in the menu. Android's rotation lock works there.", 13, false, Ui.Faint) { Down = StringAlignment.Near }, Edge, y, Wide - 2 * Edge, 56);
        Put(go, 184, y + 66, 160, 44);
        Put(close, Edge, y + 66, 160, 44);
        high = y + 66 + 44 + Edge;
        go.Click += delegate { PocketNT.ShowMenu(); };
        close.Click += delegate { Close(); };
        AcceptButton = go;
        CancelButton = close;
        Take(Wide, high);
    }

    protected override void Arrange() { Take(Wide, high); }
}

sealed class Question : Dialog
{
    public Question(string title, string text, string yes) : base(title, null)
    {
        Flat go = new Flat(yes) { Main = true, DialogResult = DialogResult.OK }, cancel = new Flat("Cancel") { DialogResult = DialogResult.Cancel };
        Put(new Words(text, 14, false, Ui.Faint) { Down = StringAlignment.Near }, Edge, Head, 328, 66);
        Put(cancel, Edge, 126, 160, 44);
        Put(go, 184, 126, 160, 44);
        AcceptButton = CancelButton = cancel;
        Take(360, 186);
    }

    protected override void Arrange() { Take(360, 186); }

    public static bool Ask(string title, string text, string yes)
    {
        using (Question q = new Question(title, text, yes)) return q.ShowDialog() == DialogResult.OK;
    }
}

// The settings: what comes of them above, and three pages of them below. On a screen that lies on its side they are beside each other.
sealed class Panel : Dialog
{
    private const int Wide = 328, Shows = 140;
    private readonly Keeper keeper;
    private readonly Preview preview = new Preview();
    private readonly Choices tabs = new Choices("Camera", "Buttons", "Screen");
    private readonly Card[] pages = { new Card(), new Card(), new Card() };
    private readonly Words hint = new Words("", 12, false, Ui.Faint) { Down = StringAlignment.Near };
    private static readonly string[] hints = { "The bar is there while the phone is upright.", "", "Circles show where a finger tapped." };
    private int page = 1;

    private readonly Switch top = new Switch("Black bar at the camera"), clock = new Switch("Time and date"), signs = new Switch("Wi-Fi and battery");
    private readonly Switch buttons = new Switch("Back, Home and Recents"), press = new Switch("Light up when pressed"), turnButton = new Switch("Rotate button");
    private readonly Switch ask = new Switch("Menu offers both settings"), sideways = new Switch("Hide for sideways video"), touch = new Switch("Show taps");
    private readonly Switch screenOff = new Switch("Keep working, screen off") { Note = "Uses more battery" }, update = new Switch("Update by itself") { Note = "Looks once a day" };
    private readonly Choices side = new Choices("Left", "Right"), place = new Choices("Above", "Replace"), back = new Choices("Left", "Right");
    private readonly Words heightWord = Word("Height"), sideWord = Word("Clock side"), placeWord = Word("Taskbar"), sizeWord = Word("Size"), backWord = Word("Back button"), turnWord = Word("Turn or lock the screen"), updateWord = Word("Updates");
    private readonly Words height = Amount(), size = Amount();
    private readonly Flat lower = Step("Shorter", Sign.Minus), higher = Step("Taller", Sign.Plus), smaller = Step("Smaller", Sign.Minus), larger = Step("Larger", Sign.Plus);
    private readonly Flat turn = new Flat("How"), look = new Flat("Check now"), done = new Flat("Done") { Main = true }, stop = new Flat("Stop");

    private static Words Word(string text) { return new Words(text, 14, false, Ui.Strong); }
    private static Words Amount() { return new Words("", 14, true, Ui.Strong) { Across = StringAlignment.Center }; }
    private static Flat Step(string name, Sign sign) { return new Flat(name) { Sign = sign }; }

    public Panel(Keeper keeper) : base(Setup.Name, Setup.Version)
    {
        this.keeper = keeper;
        pages[0].Add(top);
        pages[0].Add(heightWord, lower, height, higher);
        pages[0].Add(clock);
        pages[0].Add(sideWord, side, 156);
        pages[0].Add(signs);
        pages[1].Add(buttons);
        pages[1].Add(placeWord, place, 156);
        pages[1].Add(sizeWord, smaller, size, larger);
        pages[1].Add(backWord, back, 156);
        pages[1].Add(press);
        pages[1].Add(turnButton);
        pages[1].Add(ask);
        pages[1].Add(sideways);
        pages[2].Add(touch);
        pages[2].Add(screenOff);
        pages[2].Add(turnWord, turn, 90);
        pages[2].Add(update);
        pages[2].Add(updateWord, look, 110);
        turnWord.Enabled = turn.Enabled = PocketNT.Here;
        stop.AccessibleName = "Stop WinDrKeeper";
        Match();
        Turn(1);
        tabs.Taken += Turn;
        top.CheckedChanged += delegate { keeper.SetTop(top.Checked, keeper.Top); };
        higher.Click += delegate { keeper.SetTop(true, keeper.Top + 10); };
        lower.Click += delegate { keeper.SetTop(true, keeper.Top - 10); };
        clock.CheckedChanged += delegate { keeper.SetClock(clock.Checked, keeper.ClockLeft); };
        side.Taken += delegate(int i) { keeper.SetClock(keeper.ClockOn, i == 0); };
        signs.CheckedChanged += delegate { keeper.SetSigns(signs.Checked); };
        buttons.CheckedChanged += delegate { keeper.SetButtons(buttons.Checked, keeper.ButtonSize); };
        place.Taken += delegate(int i) { keeper.SetInstead(i == 1); };
        larger.Click += delegate { keeper.SetButtons(true, keeper.ButtonSize + 10); };
        smaller.Click += delegate { keeper.SetButtons(true, keeper.ButtonSize - 10); };
        back.Taken += delegate(int i) { keeper.SetBack(i == 1); };
        press.CheckedChanged += delegate { keeper.SetPress(press.Checked); };
        turnButton.CheckedChanged += delegate { keeper.SetTurnButton(turnButton.Checked); };
        ask.CheckedChanged += delegate { keeper.SetAsk(ask.Checked); };
        sideways.CheckedChanged += delegate { keeper.SetSideways(sideways.Checked); };
        touch.CheckedChanged += delegate { keeper.SetTouch(touch.Checked); };
        screenOff.CheckedChanged += delegate { keeper.SetScreenOff(screenOff.Checked); };
        turn.Click += delegate { keeper.ShowTurning(); };
        update.CheckedChanged += delegate { keeper.SetUpdate(update.Checked); };
        look.Click += delegate
        {
            updateWord.Text = "Checking...";
            if (!Updater.Start()) Looked(Updater.Failed);
        };
        done.Click += delegate { Close(); };
        stop.Click += delegate { keeper.End(); };
        AcceptButton = CancelButton = done;
        Arrange();
    }

    public void Turn(int to)  // to that page
    {
        page = to;
        tabs.Chosen = to;
        for (int i = 0; i < pages.Length; ++i) pages[i].Visible = i == to;
        hint.Text = hints[to];
        hint.Visible = hints[to] != "";  // else it would lie over the buttons below
        if (hint.Parent != null) PutHint();
        preview.Show(Now(), to == 2);
    }

    private int left, first;  // where the pages are
    private void PutHint() { Put(hint, left + 4, first + pages[page].High + 10, Wide - 8, 20); }

    protected override void Arrange()
    {
        int most = 0;
        foreach (Card c in pages) most = Math.Max(most, c.High);
        Rectangle work = Keeper.WorkArea();
        bool beside = Ui.Pretended.IsEmpty ? work.Height < Ui.D(Head + Shows + 12 + 40 + 10 + most + 14 + 44 + Edge) && work.Width >= Ui.D(2 * Wide + 3 * Edge) : Ui.Pretended.Width > Ui.Pretended.Height;
        int wide = beside ? 2 * Wide + 3 * Edge : Wide + 2 * Edge, high;
        SuspendLayout();
        if (beside)
        {
            left = Wide + 2 * Edge;
            first = Head + 2;
            high = first + most + 14;
            Take(wide, high);
            Put(preview, Edge, first, Wide, 200);
            Put(tabs, left, 8, Wide - 44, 38);
        }
        else
        {
            left = Edge;
            first = Head + Shows + 12 + 40 + 10;
            high = first + most + 14 + 44 + Edge;
            Take(wide, high);
            Put(preview, Edge, Head, Wide, Shows);
            Put(tabs, Edge, Head + Shows + 12, Wide, 40);
        }
        foreach (Card c in pages) Put(c, left, first, c.Wide, c.High);
        PutHint();
        hint.SendToBack();
        int foot = high - (beside ? 14 : Edge) - 44;
        Put(stop, Edge, foot, 110, 44);
        Put(done, Edge + 122, foot, Wide - 122, 44);
        ResumeLayout();
    }

    private Look Now()
    {
        return new Look
        {
            TopFree = keeper.TopFree, Top = keeper.Top, Clock = keeper.ClockOn, ClockLeft = keeper.ClockLeft, Signs = keeper.SignsOn, Buttons = keeper.ButtonsOn, Instead = keeper.Instead,
            Size = keeper.ButtonSize, BackRight = keeper.BackRight, Turn = keeper.TurnButton, Ask = keeper.AskOn, Touch = keeper.TouchOn,
        };
    }

    public void Looked(int result) { updateWord.Text = result == Updater.Current ? "Up to date" : result == Updater.Coming ? "Updating..." : "Could not check"; }

    public void Updated()
    {
        Turn(2);
        updateWord.Text = "Updated to " + Setup.Version;
    }

    public void Match()  // to what the keeper does
    {
        top.Checked = heightWord.Enabled = lower.Enabled = higher.Enabled = height.Enabled = keeper.TopFree;
        height.Text = keeper.Top + " px";
        clock.Enabled = signs.Enabled = keeper.TopFree || (keeper.ButtonsOn && keeper.Instead);
        clock.Checked = keeper.ClockOn;
        signs.Checked = keeper.SignsOn;
        side.Enabled = sideWord.Enabled = keeper.TopFree && (keeper.ClockOn || keeper.SignsOn);
        side.Chosen = keeper.ClockLeft ? 0 : 1;
        bool on = keeper.ButtonsOn;
        buttons.Checked = on;
        foreach (Control c in new Control[] { placeWord, place, sizeWord, smaller, size, larger, backWord, back, press, sideways }) c.Enabled = on;
        place.Chosen = keeper.Instead ? 1 : 0;
        size.Text = keeper.ButtonSize + "%";
        back.Chosen = keeper.BackRight ? 1 : 0;
        press.Checked = keeper.PressOn;
        turnButton.Enabled = ask.Enabled = on && PocketNT.Here;
        turnButton.Checked = keeper.TurnButton;
        ask.Checked = keeper.AskOn;
        sideways.Checked = keeper.Sideways;
        touch.Checked = keeper.TouchOn;
        screenOff.Checked = keeper.ScreenOff;
        update.Checked = keeper.UpdateOn;
        preview.Show(Now(), page == 2);
    }
}
