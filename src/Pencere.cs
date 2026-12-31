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
[assembly: AssemblyVersion("1.2.2.0")]

class Pencere : Form
{
    readonly Baglanti bag = new Baglanti();
    readonly Label baslik = new Label(), bilgi = new Label(), listeBaslik = new Label(), bos = new Label();
    readonly Button kur, katil, tek, ayril, geri, davet, dil;
    readonly Liste liste = new Liste();
    readonly Kutucuk anaOyun = new Kutucuk(), cerceve = new Kutucuk();
    Durum ornek; Durum Simdi { get { return ornek ?? bag.Son; } }     // ornek: --resim icin
    readonly System.Windows.Forms.Timer saat = new System.Windows.Forms.Timer { Interval = 500 };
    string oyun; Process oyunIslemi; bool oyunuBekliyor, odadaydi; string listeAnahtari = "";

    static string TamEkran { get { return Path.Combine(Yama.Veri, "tam-ekran.txt"); } }   // dosya varsa borderless kapali

    class Satir { public ulong Id; public string Yazi; public override string ToString() { return Yazi; } }

    Pencere(string o)
    {
        oyun = o;
        Text = "SWAT 4 Online " + Guncelle.SurumYazisi; AutoScaleMode = AutoScaleMode.None; ClientSize = new Size(Tema.P(Tema.En), Tema.P(Tema.Boy)); BackColor = Tema.Panel; ForeColor = Tema.Beyaz;
        FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; DoubleBuffered = true;
        BackgroundImageLayout = ImageLayout.None;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Yazi(baslik, 24, 30, Tema.Metin(21, FontStyle.Bold), Tema.Beyaz);
        Yazi(bilgi, 58, 80, Tema.Metin(13.5), Tema.Soluk);
        kur = Koy(144, 54, Tur.Ana, () => bag.OdaKur(!anaOyun.Checked));
        tek = Koy(206, 44, Tur.Ikinci, () => Baslat(!anaOyun.Checked, null));
        ayril = Koy(144, 54, Tur.Tehlike, Cik);
        Yazi(listeBaslik, 266, 22, Tema.Metin(13.5, FontStyle.Bold), Tema.Beyaz);
        Yer(liste, 292, 136);
        Yazi(bos, 304, 60, Tema.Metin(13.5), Tema.Soluk); bos.BackColor = Tema.Kutu; bos.Left += Tema.P(14); bos.Width -= Tema.P(28);
        katil = Koy(438, 48, Tur.Ana, SeciliyeKatil);
        davet = Koy(438, 48, Tur.Ana, SeciliyiDavetEt);
        Yer(cerceve, 500, 24); Yer(anaOyun, 526, 24);
        cerceve.Checked = !File.Exists(TamEkran); cerceve.CheckedChanged += (s, e) => { if (cerceve.Checked) File.Delete(TamEkran); else File.WriteAllText(TamEkran, ""); };
        geri = Koy(562, 22, Tur.Yazi, Kaldir); geri.Width = Tema.P(262);
        dil = Koy(562, 22, Tur.Yazi, () => { Dil.Sec(!Dil.Tr); Dille(); Tazele(); }); dil.Left += Tema.P(272); dil.Width = Tema.P(70); dil.TextAlign = ContentAlignment.MiddleRight;
        Dille();
        Controls.AddRange(new Control[] { baslik, bilgi, kur, tek, ayril, listeBaslik, bos, liste, katil, davet, cerceve, anaOyun, geri, dil });
        if (!File.Exists(Surum.Ek.ExeYolu(oyun))) { anaOyun.Checked = true; anaOyun.Enabled = false; }
        if (!File.Exists(Surum.Ana.ExeYolu(oyun))) anaOyun.Enabled = false;
        liste.DoubleClick += (s, e) => { if (bag.Son.OdaVar) SeciliyiDavetEt(); else SeciliyeKatil(); };
        bag.DavetGeldi = l => BeginInvoke((Action)(() => { if (OyunAcik()) Uyar(Dil.Y("Önce açık olan oyunu kapat, sonra davete tekrar bas.", "Close the running game first, then accept the invite again.")); else { bag.Katil(l); Activate(); } }));
        saat.Tick += (s, e) => Tazele();
        Shown += (s, e) => { if (ornek == null) { bag.Basla(); saat.Start(); } Tazele(); };
        FormClosing += (s, e) =>
        {
            if (bag.Son.OdaVar && OyunAcik() && MessageBox.Show(Dil.Y("Oyun sürüyor. Bu pencere kapanırsa bağlantı kopar. Kapatılsın mı?", "The game is running. Closing this window drops the connection. Close it?"), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.No) { e.Cancel = true; return; }
            saat.Stop(); bag.Bitir();
        };
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Tema.KoyuBaslik(Handle); }
    static void Yer(Control c, int y, int h) { c.SetBounds(Tema.P(674), Tema.P(y), Tema.P(342), Tema.P(h)); }
    static void Yazi(Label l, int y, int h, Font f, Color c) { Yer(l, y, h); l.Font = f; l.ForeColor = c; l.BackColor = Tema.Panel; l.UseMnemonic = false; l.UseCompatibleTextRendering = false; l.Left -= Tema.P(3); }
    void Dille()
    {
        kur.Text = Dil.Y("ODA KUR", "CREATE ROOM"); tek.Text = Dil.Y("TEK BAŞIMA OYNA", "PLAY SOLO"); ayril.Text = Dil.Y("ODADAN ÇIK", "LEAVE ROOM");
        katil.Text = Dil.Y("KATIL", "JOIN"); davet.Text = Dil.Y("DAVET ET", "INVITE");
        cerceve.Text = Dil.Y("Çerçevesiz pencere (Alt+Tab sorunsuz)", "Borderless window (smooth Alt+Tab)");
        anaOyun.Text = Dil.Y("Eski ana oyunu aç (en fazla 5 kişilik co-op)", "Original base game (co-op up to 5 players)");
        geri.Text = Dil.Y("Modu kaldır (oyunu eski haline getir)", "Remove the mod (restore the game)");
        dil.Text = Dil.Tr ? "English" : "Türkçe";
        var eski = BackgroundImage; BackgroundImage = Tema.ArkaPlan(); if (eski != null) eski.Dispose();
    }
    static Button Koy(int y, int h, Tur t, Action a) { var b = new Dugme(t, a); Yer(b, y, h); return b; }
    void Uyar(string s) { MessageBox.Show(this, s, Text, MessageBoxButtons.OK, MessageBoxIcon.Information); }
    bool OyunAcik() { try { return oyunIslemi != null && !oyunIslemi.HasExited; } catch (InvalidOperationException) { return false; } }
    void Cik() { oyunuBekliyor = false; bag.Ayril(); }

    void Tazele()
    {
        var d = Simdi; bool acik = OyunAcik();
        if (ornek == null && d.OdaVar && !odadaydi) { odadaydi = true; if (d.OdaSahibi) Baslat(d.Ek, null); else oyunuBekliyor = true; }
        if (!d.OdaVar) { odadaydi = false; oyunuBekliyor = false; }
        if (oyunuBekliyor && d.SunucuHazir && !OyunAcik()) { oyunuBekliyor = false; Baslat(d.Ek, "127.0.0.1:" + Baglanti.Port); }
        acik = OyunAcik();

        baslik.Text = !d.Bagli ? "SWAT 4 Online" : d.OdaVar ? (d.OdaSahibi ? Dil.Y("Odan açık", "Your room is open") : Dil.Y(d.Sahip + " odasındasın", "In " + d.Sahip + "'s room")) : Dil.Y("Merhaba ", "Hello ") + d.Ad;
        string y = Dil.Coz(d.Yazi);
        if (y == "" && d.OdaVar && d.OdaSahibi)
            y = (d.SunucuHazir ? Dil.Y("Hazır! Arkadaşların şimdi girebilir.", "Ready! Your friends can join now.")
              : Dil.Y("Oyunda HOST GAME'e bas, modu CO-OP yap, START SERVER'a bas.", "In the game: HOST GAME, set Game Type to CO-OP, then START SERVER."))
              + Dil.Y("\nOdadakiler: ", "\nIn the room: ") + string.Join(", ", d.Uyeler);
        else if (y == "" && d.OdaVar)
            y = !d.SunucuHazir ? Dil.Y(d.Sahip + " haritayı başlatınca oyun kendiliğinden açılacak. Bekle.", "Wait. The game opens by itself when " + d.Sahip + " starts the map.")
              : acik ? Dil.Y("Oyuna bağlanılıyor. Bu pencereyi kapatma, simge durumuna küçült.", "Connecting to the game. Don't close this window, minimize it.") : Dil.Y("Oyun kapandı. Yeniden girmek için odadan çıkıp tekrar katıl.", "The game closed. To get back in, leave the room and join again.");
        else if (y == "") y = Dil.Y("Oda kur ya da aşağıdan arkadaşının odasını seçip KATIL'a bas. Co-op 10, diğer modlar 16 kişiye kadar.", "Create a room, or pick a friend's room below and press JOIN. Up to 10 players in co-op, 16 in other modes.");
        bilgi.Text = y;

        bool hazir = d.Bagli && !d.OdaVar;
        kur.Visible = tek.Visible = anaOyun.Visible = !d.OdaVar; cerceve.Enabled = !acik; ayril.Visible = d.OdaVar;
        kur.Enabled = hazir && !acik; tek.Enabled = !acik; geri.Enabled = !acik && !d.OdaVar;
        katil.Visible = !d.OdaVar; davet.Visible = d.OdaVar; katil.Enabled = hazir && !acik && liste.SelectedItem != null; davet.Enabled = liste.SelectedItem != null;
        int ust = d.OdaVar ? 216 : 266;     // odadayken TEK BASIMA OYNA yok, yeri listeye kalir
        if (listeBaslik.Top != Tema.P(ust)) { Yer(listeBaslik, ust, 22); Yer(liste, ust + 26, 402 - ust); bos.Top = Tema.P(ust + 38); }
        listeBaslik.Text = d.OdaVar ? Dil.Y("Çevrimiçi arkadaşların (seç ve davet et)", "Online friends (select and invite)") : Dil.Y("Arkadaşlarının açık odaları", "Your friends' open rooms");
        var s = d.OdaVar ? d.Cevrimici.Select(k => new Satir { Id = k.Id, Yazi = k.Ad }).ToList()
                         : d.Odalar.Select(o => new Satir { Id = o.Lobi, Yazi = o.Ad + "  -  " + (o.Ek ? Surum.Ek : Surum.Ana).Ad }).ToList();
        bos.Visible = s.Count == 0;
        bos.Text = !d.Bagli ? "" : d.OdaVar ? Dil.Y("Şu an çevrimiçi arkadaşın yok.", "None of your friends are online right now.") : Dil.Y("Şu an açık oda yok. Bir arkadaşın oda kurunca burada çıkar.", "No open rooms right now. When a friend creates one, it shows up here.");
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
        bag.Davet(s.Id); davet.Text = Dil.Y("GÖNDERİLDİ: ", "SENT: ") + s.Yazi;
        var t = new System.Windows.Forms.Timer { Interval = 2000 }; t.Tick += (a, b) => { davet.Text = Dil.Y("DAVET ET", "INVITE"); t.Dispose(); }; t.Start();
    }

    void Baslat(bool ek, string adres)
    {
        var s = ek ? Surum.Ek : Surum.Ana;
        if (!File.Exists(s.ExeYolu(oyun))) { Cik(); Uyar(Dil.Y("Sende bu oda için gereken sürüm yok: ", "You don't have the game version this room needs: ") + s.Ad); return; }
        if (Process.GetProcessesByName("Swat4").Length + Process.GetProcessesByName("Swat4X").Length > 0) { Cik(); Uyar(Dil.Y("SWAT 4 zaten açık. Önce onu kapat.", "SWAT 4 is already running. Close it first.")); return; }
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
        if (no == 0) throw new InvalidOperationException(Dil.Y("Oyun başlatılamadı. Virüs programın engellemiş olabilir.", "The game could not be started. Your antivirus may have blocked it."));
        return Process.GetProcessById(no);
    }

    void Kaldir()
    {
        if (!Yama.Kurulu(oyun)) { Uyar(Dil.Y("Mod zaten kurulu değil.", "The mod is not installed.")); return; }
        if (MessageBox.Show(this, Dil.Y("Oyun dosyaları ilk haline dönecek. Devam edilsin mi?", "The game files will go back to their original state. Continue?"), Text, MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        try { Yama.GeriAl(oyun); Uyar(Dil.Y("Tamam, oyun eski haline döndü. Bu programı silebilirsin.", "Done, the game is back to its original state. You can delete this program.")); } catch (Exception e) { Hata(e); }
    }

    void Hata(Exception e)
    {
        if (e is UnauthorizedAccessException)
        {
            if (MessageBox.Show(this, Dil.Y("Oyun klasörüne yazmak için yönetici izni gerekiyor. Program yeniden açılsın mı?", "Writing to the game folder needs administrator permission. Restart the program?"), Text, MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            try { Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--guncellendi") { Verb = "runas" }); Close(); } catch (Win32Exception) { }
        }
        else Uyar(Dil.Y("Olmadı: ", "That didn't work: ") + e.Message);
    }

    [STAThread]
    static int Main(string[] a)
    {
        if (a.Length > 0 && a[0] == "--baslatici") return Baslatici();
        // Test komutlari: --yama <oyun> [en boy hz [tam]] | --geri <oyun> | --dongu <saniye> | --izle <surec no> | --resim <dosya> <0-3> [olcek % [tr|en]]
        if (a.Length > 1 && a[0] == "--yama") { if (a.Length > 4) Yama.Uygula(a[1], "Test", a.Length < 6, int.Parse(a[2]), int.Parse(a[3]), int.Parse(a[4])); else Yama.Uygula(a[1], "Test"); return 0; }
        if (a.Length > 1 && a[0] == "--geri") { Yama.GeriAl(a[1]); return 0; }
        if (a.Length > 1 && a[0] == "--izle") { Donma.Izle(int.Parse(a[1])); Thread.Sleep(60000); return File.Exists(Donma.Dosya) ? 0 : 2; }
        if (a.Length > 1 && a[0] == "--dongu") return Dongu(int.Parse(a[1]));
        if (a.Length > 4 && a[0] == "--resim") Dil.Tr = a[4] == "tr";
        if (a.Length > 2 && a[0] == "--resim") return Resim(a[1], int.Parse(a[2]), a.Length > 3 ? int.Parse(a[3]) / 100f : 0);
        bool ilk;
        bool guncellendi = a.Length > 0 && a[0] == "--guncellendi";     // onceki kopya kapanana kadar bekle
        using (var kilit = new Mutex(false, "SWAT4Online_tek"))
        {
            try { ilk = kilit.WaitOne(guncellendi ? 10000 : 0); } catch (AbandonedMutexException) { ilk = true; }
            if (!ilk) { MessageBox.Show(Dil.Y("SWAT 4 Online zaten açık.", "SWAT 4 Online is already open."), "SWAT 4 Online"); return 1; }
            Application.EnableVisualStyles(); Tema.Hazirla();
            if (!guncellendi && Guncelle.Dene()) return 0;     // Steam ve oyun acilmadan once
            YardimciAc();
            string oyun = Yama.OyunuBul();
            while (oyun == null)
            {
                MessageBox.Show(Dil.Y("SWAT 4 klasörünü bulamadım. Sonraki pencerede oyunun kurulu olduğu klasörü seç.", "Could not find the SWAT 4 folder. In the next window, select the folder where the game is installed."), "SWAT 4 Online");
                using (var f = new FolderBrowserDialog { Description = Dil.Y("SWAT 4 klasörünü seç (içinde Content ve ContentExpansion olan)", "Select the SWAT 4 folder (the one with Content and ContentExpansion inside)") })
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

    // Steam'e baglanmadan pencerenin goruntusunu uydurma kisilerle kaydeder. 0: bos, 1: oda listesi, 2: odadayken, 3: baglanirken
    static int Resim(string dosya, int hal, float olcek)
    {
        Application.EnableVisualStyles(); Tema.Hazirla(olcek);
        var d = new Durum(); if (hal != 3) { d.Bagli = true; d.Ad = Dil.Y("Memur", "Officer"); d.Yazi = ""; }
        if (hal == 1) for (int i = 1; i < 3; i++) d.Odalar.Add(new Oda { Lobi = (ulong)i, Ad = Dil.Y("Arkadaş ", "Friend ") + i, Ek = true });
        if (hal == 2) { d.OdaVar = d.OdaSahibi = d.SunucuHazir = true; for (int i = 1; i < 8; i++) { d.Uyeler.Add(Dil.Y("Oyuncu ", "Player ") + i); d.Cevrimici.Add(new Kisi { Id = (ulong)i, Ad = Dil.Y("Arkadaş ", "Friend ") + i }); } }
        using (var p = new Pencere(Yama.OyunuBul() ?? "") { ornek = d, ShowInTaskbar = false })
        {
            p.Shown += (s, e) =>
            {
                if (p.liste.Items.Count > 0) { p.liste.SelectedIndex = 0; p.Tazele(); }
                var t = new System.Windows.Forms.Timer { Interval = 700 }; t.Tick += (x, y) => { t.Stop(); Tema.Kaydet(p, dosya); p.Close(); }; t.Start();
            };
            Application.Run(p);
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
