// Pencerenin gorunusu: arka plan resmi ve oyunun menusune benzeyen dugme, kutucuk, liste.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class Tema
{
    public static readonly Color Panel = Color.Black, Kutu = Color.FromArgb(13, 15, 20), Cizgi = Color.FromArgb(70, 78, 98),
        Beyaz = Color.FromArgb(240, 242, 247), Soluk = Color.FromArgb(166, 174, 192), Sonuk = Color.FromArgb(98, 105, 122),
        Sari = Color.FromArgb(250, 186, 30), Kirmizi = Color.FromArgb(196, 52, 48), Yesil = Color.FromArgb(70, 214, 90);
    public const int En = 1120, Boy = 630, Bant = 54;       // Bant: oyundaki gibi ustte ve altta siyah serit
    public static float Olcek = 1;
    public static int P(double x) { return (int)Math.Round(x * Olcek); }
    static string Aile(string ad, string yedek) { using (var f = new Font(ad, 10)) return f.Name == ad ? ad : yedek; }
    static readonly string BaslikAile = Aile("Bahnschrift", "Segoe UI");
    public static Font Baslik(double px) { return new Font(BaslikAile, (float)(px * Olcek), FontStyle.Bold, GraphicsUnit.Pixel); }
    public static Font Metin(double px, FontStyle s = FontStyle.Regular) { return new Font("Segoe UI", (float)(px * Olcek), s, GraphicsUnit.Pixel); }

    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int ne, ref int deger, int boy);
    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string ad, string ek);

    // Windows pencereyi buyutup bulaniklastirmasin: olcegi kendimiz uygulariz. Ekrana sigmazsa kuculur.
    public static void Hazirla(float zorla = 0)
    {
        SetProcessDPIAware();
        using (var g = Graphics.FromHwnd(IntPtr.Zero)) Olcek = g.DpiX / 96f;
        var a = Screen.PrimaryScreen.WorkingArea;
        Olcek = Math.Min(Olcek, Math.Min(a.Width / (En + 20f), a.Height / (Boy + 45f)));
        if (zorla > 0) Olcek = zorla;
    }
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr dc, uint bayrak);
    public static void Kaydet(Form f, string dosya)
    {
        using (var b = new Bitmap(f.Width, f.Height)) { using (var g = Graphics.FromImage(b)) { var dc = g.GetHdc(); PrintWindow(f.Handle, dc, 2); g.ReleaseHdc(dc); } b.Save(dosya); }
    }
    public static void KoyuBaslik(IntPtr h) { int bir = 1; try { DwmSetWindowAttribute(h, 20, ref bir, 4); } catch (Exception) { } }
    public static void KoyuKaydirma(IntPtr h) { try { SetWindowTheme(h, "DarkMode_Explorer", null); } catch (Exception) { } }

    // Oyunun menu yazisi genis; Windows'ta hazir genis yazi tipi olmadigi icin yatay gerilir.
    public static void Genis(Graphics g, string s, Font f, Color c, RectangleF r, StringAlignment yatay, float germe = 1.16f)
    {
        var eski = g.Save();
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        g.TranslateTransform(r.X, r.Y); g.ScaleTransform(germe, 1);
        using (var b = new SolidBrush(c))
        using (var d = new StringFormat(StringFormatFlags.NoWrap) { Alignment = yatay, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
            g.DrawString(s, f, b, new RectangleF(0, 0, r.Width / germe, r.Height), d);
        g.Restore(eski);
    }

    public static Bitmap ArkaPlan()
    {
        int w = P(En), h = P(Boy), u = P(Bant), ih = h - 2 * u;
        var b = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(b))
        using (var akis = Assembly.GetExecutingAssembly().GetManifestResourceStream("arka.jpg"))
        using (var resim = Image.FromStream(akis))
        {
            g.Clear(Color.Black); g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(resim, P(192), u, (float)ih * resim.Width / resim.Height, ih);
            Karart(g, new Rectangle(P(185), u, P(400), ih), 0f, 255, 0);
            Karart(g, new Rectangle(P(640), u, w - P(640), ih), 0f, 0, 235);
            using (var f = new SolidBrush(Color.Black)) { g.FillRectangle(f, 0, 0, w, u); g.FillRectangle(f, 0, h - u, w, u); }
            using (var f = Baslik(62)) Genis(g, "SWAT 4", f, Beyaz, new RectangleF(P(23), P(64), P(330), P(66)), StringAlignment.Near, 1.24f);
            using (var f = Baslik(15)) Genis(g, "ONLINE", f, Sari, new RectangleF(P(316), P(99), P(120), P(22)), StringAlignment.Near, 1.24f);
        }
        return b;
    }
    static void Karart(Graphics g, Rectangle r, float aci, int a, int b)
    {
        var genis = r; genis.Inflate(1, 1);      // kenarda ters renkli cizgi olusmasin
        using (var f = new LinearGradientBrush(genis, Color.FromArgb(a, Panel), Color.FromArgb(b, Panel), aci)) g.FillRectangle(f, r);
    }
}

// Oyunun ana menusundeki buyuk yazilar: resmin ustunde durur, uzerine gelince sararir.
class MenuYazi : Button
{
    bool ustunde;
    public MenuYazi(Action a)
    {
        UseMnemonic = false; Cursor = Cursors.Hand; Font = Tema.Baslik(27);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        Click += (s, e) => a();
    }
    protected override void OnMouseEnter(EventArgs e) { ustunde = true; base.OnMouseEnter(e); Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { ustunde = false; base.OnMouseLeave(e); Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; var f = FindForm();
        if (f != null && f.BackgroundImage != null) g.DrawImage(f.BackgroundImage, ClientRectangle, Bounds, GraphicsUnit.Pixel); else g.Clear(Color.Black);
        Color c = !Enabled ? Tema.Sonuk : ustunde || (Focused && ShowFocusCues) ? Tema.Sari : Tema.Beyaz;
        Tema.Genis(g, Text, Font, c, new RectangleF(-Tema.P(4), Tema.P(1), Width, Height), StringAlignment.Near, 1.24f);
    }
}

// Oyundaki dugmeler. Dolu: beyaz zemin siyah yazi. Bos: siyah zemin beyaz cerceve.
class Dugme : Button
{
    readonly bool dolu; bool ustunde;
    public Dugme(bool dolu, double px, Action a)
    {
        this.dolu = dolu; UseMnemonic = false; Cursor = Cursors.Hand; Font = Tema.Baslik(px);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Click += (s, e) => a();
    }
    protected override void OnMouseEnter(EventArgs e) { ustunde = true; base.OnMouseEnter(e); Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { ustunde = false; base.OnMouseLeave(e); Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; bool d = dolu && Enabled, ust = Enabled && (ustunde || (Focused && ShowFocusCues));
        Color renk = !Enabled ? Tema.Cizgi : ust ? Tema.Sari : Tema.Beyaz;
        g.Clear(d ? renk : Color.Black);
        if (!d) using (var p = new Pen(renk, Tema.P(2)) { Alignment = PenAlignment.Inset }) g.DrawRectangle(p, 0, 0, Width - (Tema.P(2) == 1 ? 1 : 0), Height - (Tema.P(2) == 1 ? 1 : 0));
        Tema.Genis(g, Text, Font, d ? Color.Black : !Enabled ? Tema.Sonuk : renk, new RectangleF(Tema.P(6), Tema.P(1), Width - Tema.P(12), Height), StringAlignment.Center, 1.2f);
    }
}

// Oyundaki OBJECTIVES / TEAM STATUS basligi: beyaz serit, siyah yazi.
class Serit : Label
{
    public Serit() { Font = Tema.Baslik(15); UseMnemonic = false; }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Tema.Beyaz);
        Tema.Genis(e.Graphics, Text, Font, Color.Black, new RectangleF(Tema.P(8), Tema.P(1), Width - Tema.P(12), Height), StringAlignment.Near, 1.2f);
    }
}

class Satir { public ulong Id; public string Yazi, Sag = ""; public bool Iyi = true; public override string ToString() { return Yazi; } }

class Kutucuk : CheckBox
{
    bool ustunde;
    public Kutucuk()
    {
        Font = Tema.Metin(13); BackColor = Tema.Kutu; Cursor = Cursors.Hand;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }
    protected override void OnMouseEnter(EventArgs e) { ustunde = true; base.OnMouseEnter(e); Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { ustunde = false; base.OnMouseLeave(e); Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Tema.Kutu); g.SmoothingMode = SmoothingMode.AntiAlias;
        int k = Tema.P(16), y = (Height - k) / 2; Color c = !Enabled ? Tema.Sonuk : ustunde || (Focused && ShowFocusCues) ? Tema.Sari : Tema.Soluk;
        using (var p = new Pen(c, Tema.P(1.5))) g.DrawRectangle(p, 1, y, k, k);
        if (Checked) using (var p = new Pen(Enabled ? Tema.Sari : Tema.Sonuk, Tema.P(2.4)))
            g.DrawLines(p, new[] { new PointF(1 + k * .22f, y + k * .52f), new PointF(1 + k * .43f, y + k * .74f), new PointF(1 + k * .80f, y + k * .28f) });
        TextRenderer.DrawText(g, Text, Font, new Rectangle(k + Tema.P(11), 0, Width - k - Tema.P(11), Height), c == Tema.Soluk ? Tema.Beyaz : c, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
    }
}

class Liste : ListBox
{
    public Liste()
    {
        DrawMode = DrawMode.OwnerDrawFixed; ItemHeight = Tema.P(30); Font = Tema.Metin(14); BackColor = Tema.Kutu; ForeColor = Tema.Beyaz;
        BorderStyle = BorderStyle.None; IntegralHeight = false;
    }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Tema.KoyuKaydirma(Handle); }
    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= Items.Count) return;
        bool s = (e.State & DrawItemState.Selected) != 0;
        using (var f = new SolidBrush(s ? Color.FromArgb(52, 58, 76) : Tema.Kutu)) e.Graphics.FillRectangle(f, e.Bounds);
        if (s) using (var f = new SolidBrush(Tema.Sari)) e.Graphics.FillRectangle(f, e.Bounds.X, e.Bounds.Y, Tema.P(4), e.Bounds.Height);
        var x = (Satir)Items[e.Index]; var r = e.Bounds; r.X += Tema.P(12); r.Width -= Tema.P(22);
        const TextFormatFlags F = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
        int sag = x.Sag == "" ? 0 : TextRenderer.MeasureText(e.Graphics, x.Sag, Font, r.Size, F).Width + Tema.P(8);
        if (sag > 0) TextRenderer.DrawText(e.Graphics, x.Sag, Font, r, x.Iyi ? Tema.Yesil : Tema.Sari, F | TextFormatFlags.Right);
        r.Width -= sag; TextRenderer.DrawText(e.Graphics, x.Yazi, Font, r, Tema.Beyaz, F);
    }
}
