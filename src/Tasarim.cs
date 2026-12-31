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
    public static readonly Color Panel = Color.FromArgb(9, 11, 17), Kutu = Color.FromArgb(22, 26, 36), Cizgi = Color.FromArgb(70, 78, 98),
        Beyaz = Color.FromArgb(240, 242, 247), Soluk = Color.FromArgb(166, 174, 192), Sonuk = Color.FromArgb(98, 105, 122),
        Sari = Color.FromArgb(250, 186, 30), Kirmizi = Color.FromArgb(196, 52, 48);
    public const int En = 1040, Boy = 600, PanelX = 650;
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
        int w = P(En), h = P(Boy), px = P(PanelX);
        var b = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(b))
        using (var akis = Assembly.GetExecutingAssembly().GetManifestResourceStream("arka.jpg"))
        using (var resim = Image.FromStream(akis))
        {
            g.Clear(Panel); g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            float rw = (float)h * resim.Width / resim.Height;
            g.DrawImage(resim, -P(192), 0, rw, h);
            Karart(g, new Rectangle(px - P(110), 0, P(110), h), 0f, 0, 255);
            using (var f = new SolidBrush(Panel)) g.FillRectangle(f, px, 0, w - px, h);
            Karart(g, new Rectangle(0, h - P(210), px, P(210)), 90f, 0, 235);
            using (var f = Baslik(62)) Genis(g, "SWAT 4", f, Beyaz, new RectangleF(P(19), h - P(112), P(330), P(70)), StringAlignment.Near, 1.24f);
            using (var f = Baslik(20)) Genis(g, Dil.Y("STEAM ARKADAŞLARINLA ONLINE", "ONLINE WITH YOUR STEAM FRIENDS"), f, Sari, new RectangleF(P(30), h - P(48), P(520), P(28)), StringAlignment.Near, 1.2f);
        }
        return b;
    }
    static void Karart(Graphics g, Rectangle r, float aci, int a, int b)
    {
        var genis = r; genis.Inflate(1, 1);      // kenarda ters renkli cizgi olusmasin
        using (var f = new LinearGradientBrush(genis, Color.FromArgb(a, Panel), Color.FromArgb(b, Panel), aci)) g.FillRectangle(f, r);
    }
}

enum Tur { Ana, Ikinci, Tehlike, Yazi }

class Dugme : Button
{
    readonly Tur tur; bool ustunde, basili;
    public Dugme(Tur t, Action a)
    {
        tur = t; UseMnemonic = false; Cursor = Cursors.Hand; BackColor = Tema.Panel;
        Font = t == Tur.Yazi ? Tema.Metin(12.5) : Tema.Baslik(t == Tur.Ikinci ? 17 : 20);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Click += (s, e) => a();
    }
    protected override void OnMouseEnter(EventArgs e) { ustunde = true; base.OnMouseEnter(e); Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { ustunde = false; base.OnMouseLeave(e); Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { basili = true; base.OnMouseDown(e); Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e) { basili = false; base.OnMouseUp(e); Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Tema.Panel);
        bool ust = Enabled && ustunde; Color zemin = Tema.Panel, cerceve = Color.Empty, yazi;
        if (tur == Tur.Yazi) yazi = !Enabled ? Tema.Sonuk : ust ? Tema.Sari : Tema.Soluk;
        else if (!Enabled) { cerceve = Tema.Cizgi; yazi = Tema.Sonuk; }
        else if (tur == Tur.Ana) { zemin = ust ? Color.FromArgb(255, 208, 92) : Tema.Sari; yazi = Color.Black; }
        else if (tur == Tur.Tehlike) { zemin = ust ? Color.FromArgb(222, 72, 66) : Tema.Kirmizi; yazi = Color.White; }
        else { cerceve = yazi = ust ? Tema.Sari : Tema.Beyaz; }
        if (basili && Enabled && zemin != Tema.Panel) zemin = ControlPaint.Dark(zemin, 0.02f);
        using (var f = new SolidBrush(zemin)) g.FillRectangle(f, ClientRectangle);
        int k = Tema.P(2);
        if (cerceve != Color.Empty) using (var p = new Pen(cerceve, k) { Alignment = PenAlignment.Inset }) g.DrawRectangle(p, 0, 0, Width - (k == 1 ? 1 : 0), Height - (k == 1 ? 1 : 0));
        if (tur == Tur.Yazi) TextRenderer.DrawText(g, Text, Font, ClientRectangle, yazi, (TextAlign == ContentAlignment.MiddleRight ? TextFormatFlags.Right : TextFormatFlags.Left) | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        else Tema.Genis(g, Text, Font, yazi, new RectangleF(Tema.P(8), Tema.P(2), Width - Tema.P(16), Height), StringAlignment.Center);
        if (Focused && ShowFocusCues) { var r = ClientRectangle; r.Inflate(-Tema.P(4), -Tema.P(4)); using (var p = new Pen(yazi) { DashStyle = DashStyle.Dot }) g.DrawRectangle(p, r.X, r.Y, r.Width - 1, r.Height - 1); }
    }
}

class Kutucuk : CheckBox
{
    bool ustunde;
    public Kutucuk()
    {
        Font = Tema.Metin(13); BackColor = Tema.Panel; Cursor = Cursors.Hand;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }
    protected override void OnMouseEnter(EventArgs e) { ustunde = true; base.OnMouseEnter(e); Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { ustunde = false; base.OnMouseLeave(e); Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Tema.Panel); g.SmoothingMode = SmoothingMode.AntiAlias;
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
        DrawMode = DrawMode.OwnerDrawFixed; ItemHeight = Tema.P(34); Font = Tema.Metin(14.5); BackColor = Tema.Kutu; ForeColor = Tema.Beyaz;
        BorderStyle = BorderStyle.None; IntegralHeight = false;
    }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Tema.KoyuKaydirma(Handle); }
    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= Items.Count) return;
        bool s = (e.State & DrawItemState.Selected) != 0;
        using (var f = new SolidBrush(s ? Color.FromArgb(52, 58, 76) : Tema.Kutu)) e.Graphics.FillRectangle(f, e.Bounds);
        if (s) using (var f = new SolidBrush(Tema.Sari)) e.Graphics.FillRectangle(f, e.Bounds.X, e.Bounds.Y, Tema.P(4), e.Bounds.Height);
        var r = e.Bounds; r.X += Tema.P(14); r.Width -= Tema.P(20);
        TextRenderer.DrawText(e.Graphics, Items[e.Index].ToString(), Font, r, Tema.Beyaz, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }
}
