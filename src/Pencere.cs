using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("SWAT 4 Online")]
[assembly: AssemblyVersion("1.1.2.0")]

class Pencere : Form
{
    static readonly Color Zemin = Color.FromArgb(24, 27, 32), Kutu = Color.FromArgb(38, 43, 51), Mavi = Color.FromArgb(47, 111, 208), Yesil = Color.FromArgb(46, 139, 87);
    readonly Baglanti bag = new Baglanti();
    readonly Label baslik = new Label(), bilgi = new Label(), listeBaslik = new Label();
    readonly Button kur, katil, tek, ayril, geri, davet;
    readonly ListBox liste = new ListBox();
    readonly CheckBox anaOyun = new CheckBox(), cerceve = new CheckBox();
    readonly System.Windows.Forms.Timer saat = new System.Windows.Forms.Timer { Interval = 500 };
    string oyun; Process oyunIslemi; bool oyunuBekliyor, odadaydi; string listeAnahtari = "";

    static string TamEkran { get { return Path.Combine(Yama.Veri, "tam-ekran.txt"); } }   // dosya varsa borderless kapali

    class Satir { public ulong Id; public string Yazi; public override string ToString() { return Yazi; } }

    Pencere(string o)
    {
        oyun = o;
        Text = "SWAT 4 Online " + Guncelle.SurumYazisi; ClientSize = new Size(560, 600); BackColor = Zemin; ForeColor = Color.White;
        Font = new Font("Segoe UI", 11); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        baslik.SetBounds(20, 14, 520, 30); baslik.Font = new Font("Segoe UI", 14, FontStyle.Bold);
        bilgi.SetBounds(20, 46, 520, 92); bilgi.ForeColor = Color.Gainsboro;
        kur = Dugme("ODA KUR", 20, 146, 255, 64, Mavi, () => bag.OdaKur(!anaOyun.Checked));
        tek = Dugme("TEK BAŞIMA OYNA", 285, 146, 255, 64, Kutu, () => Baslat(!anaOyun.Checked, null));
        ayril = Dugme("ODADAN ÇIK", 20, 146, 520, 64, Color.FromArgb(150, 52, 52), Cik);
        anaOyun.SetBounds(24, 216, 516, 28); anaOyun.Text = "Eski ana oyunu aç (en fazla 5 kişilik co-op)"; anaOyun.ForeColor = Color.Silver;
        cerceve.SetBounds(24, 242, 516, 28); cerceve.Text = "Çerçevesiz pencere (borderless, Alt+Tab sorunsuz)"; cerceve.ForeColor = Color.Silver;
        cerceve.Checked = !File.Exists(TamEkran); cerceve.CheckedChanged += (s, e) => { if (cerceve.Checked) File.Delete(TamEkran); else File.WriteAllText(TamEkran, ""); };
        listeBaslik.SetBounds(20, 278, 520, 26); listeBaslik.Font = new Font("Segoe UI", 11, FontStyle.Bold);
        liste.SetBounds(20, 306, 520, 174); liste.BackColor = Kutu; liste.ForeColor = Color.White; liste.BorderStyle = BorderStyle.None; liste.Font = new Font("Segoe UI", 12); liste.IntegralHeight = false;
        katil = Dugme("KATIL", 20, 490, 520, 56, Yesil, SeciliyeKatil);
        davet = Dugme("DAVET ET", 20, 490, 520, 56, Yesil, SeciliyiDavetEt);
        geri = Dugme("Modu kaldır (oyunu eski haline getir)", 20, 556, 520, 32, Zemin, Kaldir);
        geri.Font = new Font("Segoe UI", 9); geri.ForeColor = Color.Silver;
        Controls.AddRange(new Control[] { baslik, bilgi, kur, tek, ayril, anaOyun, cerceve, listeBaslik, liste, katil, davet, geri });
        if (!File.Exists(Surum.Ek.ExeYolu(oyun))) { anaOyun.Checked = true; anaOyun.Enabled = false; }
        if (!File.Exists(Surum.Ana.ExeYolu(oyun))) anaOyun.Enabled = false;
        liste.DoubleClick += (s, e) => { if (bag.Son.OdaVar) SeciliyiDavetEt(); else SeciliyeKatil(); };
        bag.DavetGeldi = l => BeginInvoke((Action)(() => { if (OyunAcik()) Uyar("Önce açık olan oyunu kapat, sonra davete tekrar bas."); else { bag.Katil(l); Activate(); } }));
        saat.Tick += (s, e) => Tazele();
        Shown += (s, e) => { bag.Basla(); saat.Start(); Tazele(); };
        FormClosing += (s, e) =>
        {
            if (bag.Son.OdaVar && OyunAcik() && MessageBox.Show("Oyun sürüyor. Bu pencere kapanırsa bağlantı kopar. Kapatılsın mı?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.No) { e.Cancel = true; return; }
            saat.Stop(); bag.Bitir();
        };
    }

    Button Dugme(string y, int x, int yy, int w, int h, Color c, Action a)
    {
        var b = new Button { Text = y, BackColor = c, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 13, FontStyle.Bold), UseMnemonic = false };
        b.SetBounds(x, yy, w, h); b.FlatAppearance.BorderSize = 0; b.Click += (s, e) => a(); return b;
    }
    void Uyar(string s) { MessageBox.Show(this, s, Text, MessageBoxButtons.OK, MessageBoxIcon.Information); }
    bool OyunAcik() { try { return oyunIslemi != null && !oyunIslemi.HasExited; } catch (InvalidOperationException) { return false; } }
    void Cik() { oyunuBekliyor = false; bag.Ayril(); }

    void Tazele()
    {
        var d = bag.Son; bool acik = OyunAcik();
        if (d.OdaVar && !odadaydi) { odadaydi = true; if (d.OdaSahibi) Baslat(d.Ek, null); else oyunuBekliyor = true; }
        if (!d.OdaVar) { odadaydi = false; oyunuBekliyor = false; }
        if (oyunuBekliyor && d.SunucuHazir && !OyunAcik()) { oyunuBekliyor = false; Baslat(d.Ek, "127.0.0.1:" + Baglanti.Port); }
        acik = OyunAcik();

        baslik.Text = !d.Bagli ? "SWAT 4 Online" : d.OdaVar ? (d.OdaSahibi ? "Odan açık" : d.Sahip + " odasındasın") : "Merhaba " + d.Ad;
        string y = d.Yazi;
        if (y == "" && d.OdaVar && d.OdaSahibi)
            y = d.SunucuHazir ? "Hazır! Arkadaşların şimdi girebilir.\nOdadakiler: " + string.Join(", ", d.Uyeler)
              : "Oyunda HOST GAME'e bas, modu CO-OP yap, START SERVER'a bas. (LAN seçili kalsın.)\nOdadakiler: " + string.Join(", ", d.Uyeler);
        else if (y == "" && d.OdaVar)
            y = !d.SunucuHazir ? d.Sahip + " haritayı başlatınca oyun kendiliğinden açılacak. Bekle."
              : acik ? "Oyuna bağlanılıyor. Bu pencereyi kapatma, simge durumuna küçült." : "Oyun kapandı. Yeniden girmek için odadan çıkıp tekrar katıl.";
        else if (y == "") y = "Oda kur, arkadaşlarını davet et. Ya da aşağıdan arkadaşının odasını seçip KATIL'a bas.\nCo-op 10 kişiye, diğer modlar 16 kişiye kadar. Açılan odalar kendiliğinden listelenir.";
        bilgi.Text = y;

        bool bos = d.Bagli && !d.OdaVar;
        kur.Visible = tek.Visible = anaOyun.Visible = !d.OdaVar; cerceve.Enabled = !acik; ayril.Visible = d.OdaVar;
        kur.Enabled = bos && !acik; tek.Enabled = !acik; geri.Enabled = !acik && !d.OdaVar;
        katil.Visible = !d.OdaVar; davet.Visible = d.OdaVar; katil.Enabled = bos && !acik && liste.SelectedItem != null; davet.Enabled = liste.SelectedItem != null;
        listeBaslik.Text = d.OdaVar ? "Çevrimiçi arkadaşların (seç ve davet et)" : "Arkadaşlarının açık odaları";
        var s = d.OdaVar ? d.Cevrimici.Select(k => new Satir { Id = k.Id, Yazi = k.Ad }).ToList()
                         : d.Odalar.Select(o => new Satir { Id = o.Lobi, Yazi = o.Ad + "  -  " + (o.Ek ? Surum.Ek : Surum.Ana).Ad }).ToList();
        string anahtar = d.OdaVar + "|" + string.Join("|", s.Select(q => q.Id + q.Yazi));
        if (anahtar == listeAnahtari) return;
        listeAnahtari = anahtar;
        ulong secili = liste.SelectedItem == null ? 0 : ((Satir)liste.SelectedItem).Id;
        liste.BeginUpdate(); liste.Items.Clear();
        foreach (var q in s) { liste.Items.Add(q); if (q.Id == secili) liste.SelectedItem = q; }
        if (!d.OdaVar && liste.Items.Count == 1) liste.SelectedIndex = 0;
        liste.EndUpdate();
    }

    void SeciliyeKatil() { var s = liste.SelectedItem as Satir; if (s != null && !OyunAcik() && !bag.Son.OdaVar) bag.Katil(s.Id); }
    void SeciliyiDavetEt()
    {
        var s = liste.SelectedItem as Satir; if (s == null) return;
        bag.Davet(s.Id); davet.Text = "GÖNDERİLDİ: " + s.Yazi;
        var t = new System.Windows.Forms.Timer { Interval = 2000 }; t.Tick += (a, b) => { davet.Text = "DAVET ET"; t.Dispose(); }; t.Start();
    }

    void Baslat(bool ek, string adres)
    {
        var s = ek ? Surum.Ek : Surum.Ana;
        if (!File.Exists(s.ExeYolu(oyun))) { Cik(); Uyar("Sende bu oda için gereken sürüm yok: " + s.Ad); return; }
        if (Process.GetProcessesByName("Swat4").Length + Process.GetProcessesByName("Swat4X").Length > 0) { Cik(); Uyar("SWAT 4 zaten açık. Önce onu kapat."); return; }
        try
        {
            string ad = Yama.TemizAd(bag.Son.Bagli ? bag.Son.Ad : Environment.UserName);
            Yama.Uygula(oyun, ad, cerceve.Checked);
            oyunIslemi = OyunAc(oyun, s, adres, ad);
            Donma.Izle(oyunIslemi.Id);
        }
        catch (Exception e) { Cik(); Hata(e); }
    }

    // Steam'e baglanan surec, baslattigi oyuna Steam katmanini da sokuyor ve eski motor videoda cokuyor.
    // Bu yuzden oyunu, Steam'e hic baglanmayan bir yardimci surec baslatir (Steam'den ONCE acilmali).
    static Process yardimci;
    static void YardimciAc()
    {
        yardimci = Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--baslatici")
        { UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true, CreateNoWindow = true });
    }

    static int Baslatici()
    {
        string s;
        while ((s = Console.In.ReadLine()) != null)
        {
            var b = Encoding.UTF8.GetString(Convert.FromBase64String(s)).Split('\t');
            try
            {
                var p = new ProcessStartInfo(b[0], b[1]) { WorkingDirectory = Path.GetDirectoryName(b[0]), UseShellExecute = false };
                p.EnvironmentVariables["__COMPAT_LAYER"] = "HIGHDPIAWARE";
                Console.Out.WriteLine(Process.Start(p).Id);
            }
            catch (Exception) { Console.Out.WriteLine(0); }
            Console.Out.Flush();
        }
        return 0;
    }

    static Process OyunAc(string oyun, Surum s, string adres, string ad)
    {
        string emir = s.ExeYolu(oyun) + "\t" + (adres == null ? "" : adres + "?Name=" + ad);
        yardimci.StandardInput.WriteLine(Convert.ToBase64String(Encoding.UTF8.GetBytes(emir)));
        yardimci.StandardInput.Flush();
        int no; int.TryParse(yardimci.StandardOutput.ReadLine(), out no);
        if (no == 0) throw new InvalidOperationException("Oyun başlatılamadı. Virüs programın engellemiş olabilir.");
        return Process.GetProcessById(no);
    }

    void Kaldir()
    {
        if (!Yama.Kurulu(oyun)) { Uyar("Mod zaten kurulu değil."); return; }
        if (MessageBox.Show(this, "Oyun dosyaları ilk haline dönecek. Devam edilsin mi?", Text, MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        try { Yama.GeriAl(oyun); Uyar("Tamam, oyun eski haline döndü. Bu programı silebilirsin."); } catch (Exception e) { Hata(e); }
    }

    void Hata(Exception e)
    {
        if (e is UnauthorizedAccessException)
        {
            if (MessageBox.Show(this, "Oyun klasörüne yazmak için yönetici izni gerekiyor. Program yeniden açılsın mı?", Text, MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            try { Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--guncellendi") { Verb = "runas" }); Close(); } catch (Win32Exception) { }
        }
        else Uyar("Olmadı: " + e.Message);
    }

    [STAThread]
    static int Main(string[] a)
    {
        if (a.Length > 0 && a[0] == "--baslatici") return Baslatici();
        // Test komutlari: --yama <oyun> [en boy hz [tam]] | --geri <oyun> | --dongu <saniye> | --izle <surec no>
        if (a.Length > 1 && a[0] == "--yama") { if (a.Length > 4) Yama.Uygula(a[1], "Test", a.Length < 6, int.Parse(a[2]), int.Parse(a[3]), int.Parse(a[4])); else Yama.Uygula(a[1], "Test"); return 0; }
        if (a.Length > 1 && a[0] == "--geri") { Yama.GeriAl(a[1]); return 0; }
        if (a.Length > 1 && a[0] == "--izle") { Donma.Izle(int.Parse(a[1])); Thread.Sleep(60000); return File.Exists(Donma.Dosya) ? 0 : 2; }
        if (a.Length > 1 && a[0] == "--dongu") return Dongu(int.Parse(a[1]));
        bool ilk;
        bool guncellendi = a.Length > 0 && a[0] == "--guncellendi";     // onceki kopya kapanana kadar bekle
        using (var kilit = new Mutex(false, "SWAT4Online_tek"))
        {
            try { ilk = kilit.WaitOne(guncellendi ? 10000 : 0); } catch (AbandonedMutexException) { ilk = true; }
            if (!ilk) { MessageBox.Show("SWAT 4 Online zaten açık.", "SWAT 4 Online"); return 1; }
            Application.EnableVisualStyles();
            if (!guncellendi && Guncelle.Dene()) return 0;     // Steam ve oyun acilmadan once
            YardimciAc();
            string oyun = Yama.OyunuBul();
            while (oyun == null)
            {
                MessageBox.Show("SWAT 4 klasörünü bulamadım. Sonraki pencerede oyunun kurulu olduğu klasörü seç.", "SWAT 4 Online");
                using (var f = new FolderBrowserDialog { Description = "SWAT 4 klasörünü seç (içinde Content ve ContentExpansion olan)" })
                {
                    if (f.ShowDialog() != DialogResult.OK) return 1;
                    if (Yama.OyunMu(f.SelectedPath)) oyun = f.SelectedPath;
                }
            }
            Yama.OyunuKaydet(oyun);
            Application.Run(new Pencere(oyun));
        }
        return 0;
    }

    // Sunucu 10480'de acikken 10580'e gelen oyuncuyu Steam uzerinden ona baglar.
    static int Dongu(int sn)
    {
        var b = new Baglanti(); b.Basla();
        for (int i = 0; i < 60 && !b.Son.Bagli; i++) Thread.Sleep(500);
        Console.WriteLine("bagli=" + b.Son.Bagli + " " + b.Son.Yazi);
        if (!b.Son.Bagli) return 1;
        b.Deneme(10580);
        for (int i = 0; i < sn; i++) { Thread.Sleep(1000); if (i % 5 == 4) Console.WriteLine("giden=" + b.Giden + " gelen=" + b.Gelen + " " + b.Son.Yazi); }
        b.Bitir(); return b.Gelen > 0 ? 0 : 2;
    }
}
