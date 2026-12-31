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
[assembly: AssemblyVersion("1.4.0.0")]

class Pencere : Form
{
    readonly Baglanti bag = new Baglanti();
    enum Sayfa { Liste, Davet, Ayar, Harita }
    readonly Label baslik = new Label(), bilgi = new Label(), alt = new Label(), bos = new Label(), ayarNot = new Label();
    readonly Label bolum1 = new Label(), bolum2 = new Label();
    readonly Serit serit = new Serit();
    readonly MenuYazi kur, katilMenu, tek, ayar, cikis, oyunMenu, davetMenu, ayril;
    readonly Dugme eylem, dil, geri;
    readonly Panel ayarlar = new Panel();
    readonly Liste liste = new Liste();
    readonly Kutucuk anaOyun = new Kutucuk(), cerceve = new Kutucuk(), yumusak = new Kutucuk(), ctrl = new Kutucuk();
    Sayfa sayfa; string gonderilen;
    Durum ornek; Durum Simdi { get { return ornek ?? bag.Son; } }     // ornek: --resim icin
    readonly System.Windows.Forms.Timer saat = new System.Windows.Forms.Timer { Interval = 500 };
    readonly List<KeyValuePair<string, string>> haritalar; string harita;     // harita null: modu oyunun icinden secer
    const ulong OyundaSec = 1000;
    string oyun; Process oyunIslemi; bool oyunuBekliyor, odadaydi; string listeAnahtari = "";

    static string Dosya(string ad) { return Path.Combine(Yama.Veri, ad); }     // dosya varsa o ayar kapali
    static void Bagla(Kutucuk k, string ad) { k.Checked = !File.Exists(Dosya(ad)); k.CheckedChanged += (s, e) => Yama.Isaret(Dosya(ad), !k.Checked); }

    Pencere(string o)
    {
        oyun = o; haritalar = Yama.Haritalar(o);
        Text = "SWAT 4 Online " + Guncelle.SurumYazisi; AutoScaleMode = AutoScaleMode.None; ClientSize = new Size(Tema.P(Tema.En), Tema.P(Tema.Boy)); BackColor = Tema.Panel; ForeColor = Tema.Beyaz;
        FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; DoubleBuffered = true;
        BackgroundImageLayout = ImageLayout.None; BackgroundImage = Tema.ArkaPlan();
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        dil = new Dugme(false, 13, () => { Dil.Sec(!Dil.Tr); Dille(); Tazele(); }); Yer(dil, 976, 14, 112, 27);
        Yazi(bolum1, 38, 150, 300, 18, Tema.Metin(11.5, FontStyle.Bold), Tema.Soluk);
        kur = Koy(168, () => { if (File.Exists(Surum.Ek.ExeYolu(oyun))) Ac(sayfa == Sayfa.Harita ? Sayfa.Liste : Sayfa.Harita); else Uyar(Dil.Y("Odalar için The Stetchkov Syndicate ek paketi gerekiyor (SWAT 4 Gold Edition).", "Rooms need The Stetchkov Syndicate expansion (SWAT 4 Gold Edition).")); });
        katilMenu = Koy(208, () => Ac(Sayfa.Liste));
        Yazi(bolum2, 38, 262, 300, 18, Tema.Metin(11.5, FontStyle.Bold), Tema.Soluk);
        tek = Koy(280, () => Baslat(!anaOyun.Checked, null));
        ayar = Koy(334, () => Ac(sayfa == Sayfa.Ayar ? Sayfa.Liste : Sayfa.Ayar)); cikis = Koy(374, Close);
        oyunMenu = Koy(168, () => Baslat(true, bag.Son.OdaSahibi ? null : "127.0.0.1:" + Baglanti.Port));
        davetMenu = Koy(208, () => Ac(sayfa == Sayfa.Davet ? Sayfa.Liste : Sayfa.Davet)); ayril = Koy(248, Cik);
        Yazi(baslik, 38, 436, 380, 26, Tema.Metin(17, FontStyle.Bold), Tema.Beyaz);
        Yazi(bilgi, 38, 464, 335, 106, Tema.Metin(13.5), Color.FromArgb(200, 206, 220));
        Yazi(alt, 38, 590, 900, 24, Tema.Metin(12.5), Tema.Soluk);
        Yer(serit, 752, 76, 336, 25);
        Yer(liste, 752, 101, 336, 399);
        Yazi(bos, 764, 113, 312, 80, Tema.Metin(13.5), Tema.Soluk);
        eylem = new Dugme(true, 17, Sec); Yer(eylem, 752, 510, 336, 42);
        Yer(ayarlar, 752, 101, 336, 451); ayarlar.BackColor = Tema.Kutu;
        Yer(cerceve, 14, 16, 310, 26); Yer(yumusak, 14, 48, 310, 26); Yer(ctrl, 14, 80, 310, 26); Yer(anaOyun, 14, 112, 310, 26);
        Yazi(ayarNot, 14, 318, 310, 76, Tema.Metin(12.5), Tema.Soluk); ayarNot.BackColor = Tema.Kutu; bos.BackColor = Tema.Kutu; alt.BackColor = Color.Black;
        geri = new Dugme(false, 14, Kaldir); Yer(geri, 14, 398, 308, 38);
        Bagla(cerceve, "tam-ekran.txt"); Bagla(yumusak, "fxaa-kapali.txt"); Bagla(ctrl, "ctrl-kapali.txt");
        ayarlar.Controls.AddRange(new Control[] { cerceve, yumusak, ctrl, anaOyun, ayarNot, geri });
        Controls.AddRange(new Control[] { kur, katilMenu, tek, oyunMenu, davetMenu, ayril, ayar, cikis, dil, serit, bos, liste, eylem, ayarlar, bolum1, bolum2, baslik, bilgi, alt });
        Dille();
        if (!File.Exists(Surum.Ek.ExeYolu(oyun))) { anaOyun.Checked = true; anaOyun.Enabled = false; }
        if (!File.Exists(Surum.Ana.ExeYolu(oyun))) anaOyun.Enabled = false;
        liste.DoubleClick += (s, e) => Sec();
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
    static void Yer(Control c, int x, int y, int w, int h) { c.SetBounds(Tema.P(x), Tema.P(y), Tema.P(w), Tema.P(h)); }
    static void Yazi(Label l, int x, int y, int w, int h, Font f, Color c) { Yer(l, x, y, w, h); l.Font = f; l.ForeColor = c; l.BackColor = Color.Transparent; l.UseMnemonic = false; l.UseCompatibleTextRendering = false; l.Left -= Tema.P(3); }
    static MenuYazi Koy(int y, Action a) { var b = new MenuYazi(a); Yer(b, 36, y, 390, 38); return b; }
    void Ac(Sayfa s) { sayfa = s; listeAnahtari = null; Tazele(); }
    void Dille()
    {
        bolum1.Text = Dil.Y("ÇOK OYUNCULU", "MULTIPLAYER GAME"); bolum2.Text = Dil.Y("TEK KİŞİLİK", "SINGLE PLAYER GAME");
        kur.Text = Dil.Y("ODA KUR", "CREATE ROOM"); katilMenu.Text = Dil.Y("ODAYA KATIL", "JOIN ROOM"); tek.Text = Dil.Y("TEK BAŞIMA OYNA", "PLAY SOLO");
        ayar.Text = Dil.Y("AYARLAR", "SETTINGS"); cikis.Text = Dil.Y("ÇIKIŞ", "QUIT"); ayril.Text = Dil.Y("ODADAN ÇIK", "LEAVE ROOM");
        cerceve.Text = Dil.Y("Çerçevesiz pencere (Alt+Tab sorunsuz)", "Borderless window (smooth Alt+Tab)");
        yumusak.Text = Dil.Y("Kenarları yumuşat", "Smooth jagged edges"); ctrl.Text = Dil.Y("Ctrl ile çömel (C de çalışır)", "Crouch with Ctrl (C still works)");
        anaOyun.Text = Dil.Y("Tek kişilikte eski ana oyunu aç", "Play solo in the original base game");
        ayarNot.Text = Dil.Y("Modu kaldırınca oyun dosyaları ilk haline döner. Modsuz, herkese açık sunuculara girmeden önce kaldır.", "Removing the mod puts the original game files back. Do this before joining public servers.");
        geri.Text = Dil.Y("MODU KALDIR", "REMOVE MOD"); dil.Text = Dil.Tr ? "ENGLISH" : "TÜRKÇE";
    }
    void Uyar(string s) { MessageBox.Show(this, s, Text, MessageBoxButtons.OK, MessageBoxIcon.Information); }
    bool OyunAcik() { try { return oyunIslemi != null && !oyunIslemi.HasExited; } catch (InvalidOperationException) { return false; } }
    void Cik() { oyunuBekliyor = false; bag.Ayril(); }

    void Tazele()
    {
        var d = Simdi; bool acik = OyunAcik();
        if (ornek == null && d.OdaVar && !odadaydi) { odadaydi = true; sayfa = Sayfa.Liste; if (d.OdaSahibi) Baslat(d.Ek, null); else oyunuBekliyor = true; }
        if (!d.OdaVar) { odadaydi = false; oyunuBekliyor = false; }
        if (oyunuBekliyor && d.SunucuHazir && !OyunAcik()) { oyunuBekliyor = false; Baslat(d.Ek, "127.0.0.1:" + Baglanti.Port); }
        acik = OyunAcik();

        baslik.Text = !d.Bagli ? "Steam" : d.OdaVar ? (d.OdaSahibi ? Dil.Y("Odan açık", "Your room is open") : Dil.Y(d.Sahip + " odasındasın", "In " + d.Sahip + "'s room")) : Dil.Y("Merhaba ", "Hello ") + d.Ad;
        string y = Dil.Coz(d.Yazi);
        if (y == "" && d.OdaVar && d.OdaSahibi)
            y = d.SunucuHazir ? Dil.Y("Hazır! Arkadaşların şimdi girebilir. Sağda herkesin bağlantısını görürsün.", "Ready! Your friends can join now. The list shows everyone's connection.")
              : harita != null ? Dil.Y("Harita yükleniyor. Hazır olunca arkadaşların kendiliğinden bağlanır.", "Loading the map. Your friends connect by themselves when it is ready.")
              : Dil.Y("Oyunda:\n1. HOST GAME'e gir\n2. Game Type'ı CO-OP yap\n3. START SERVER'a bas", "In the game:\n1. Choose HOST GAME\n2. Set Game Type to CO-OP\n3. Press START SERVER");
        else if (y == "" && d.OdaVar)
            y = !d.YolAcik ? Dil.Y("Oda sahibine bağlanılıyor...", "Connecting to the host...") + (d.Deneme < 3 ? "" : Dil.Y("\nHenüz ulaşılamadı (" + d.Deneme + ". deneme). Denemeye devam ediyor. VPN açıksa kapat, Steam'de çevrimiçi olduğunuza bakın.", "\nNo answer yet (attempt " + d.Deneme + "). Still trying. Turn off any VPN and check that you are both online on Steam."))
              : !d.SunucuHazir ? Dil.Y(d.Sahip + " haritayı başlatınca oyun kendiliğinden açılacak. Bekle.", "Wait. The game opens by itself when " + d.Sahip + " starts the map.")
              : acik ? Dil.Y("Oyuna bağlanılıyor. Bu pencereyi kapatma, simge durumuna küçült.", "Connecting to the game. Don't close this window, minimize it.")
              : Dil.Y("Oyun kapalı. Geri girmek için OYUNA GİR'e bas.", "The game is closed. Press JOIN GAME to get back in.");
        else if (y == "" && sayfa == Sayfa.Harita) y = Dil.Y("Sağdan haritayı seç, ODAYI AÇ'a bas. Co-op, en fazla 10 kişi. Diğer modlar listenin en altında.", "Pick a map on the right and press OPEN ROOM. Co-op, up to 10 players. Other modes are at the bottom of the list.");
        else if (y == "") y = Dil.Y("Oda kur ya da sağdan arkadaşının odasını seçip KATIL'a bas. Co-op 10, diğer modlar 16 kişiye kadar.", "Create a room, or pick a friend's room on the right and press JOIN. Up to 10 players in co-op, 16 in other modes.");
        bilgi.Text = y;
        alt.Text = acik ? Dil.Y("Oynarken bu pencereyi kapatma: bağlantı onun üstünden gider.", "Keep this window open while you play: the connection goes through it.") : Dil.Y("Oyunu her zaman buradan aç. Odadaki herkeste bu mod olmalı.", "Always start the game from here. Everyone in the room needs this mod.");

        bool hazir = d.Bagli && !d.OdaVar;
        if ((sayfa == Sayfa.Davet && !d.OdaVar) || (sayfa == Sayfa.Harita && d.OdaVar)) sayfa = Sayfa.Liste;
        kur.Visible = katilMenu.Visible = tek.Visible = bolum2.Visible = !d.OdaVar; oyunMenu.Visible = davetMenu.Visible = ayril.Visible = d.OdaVar;
        kur.Enabled = hazir && !acik; tek.Enabled = !acik; oyunMenu.Enabled = !acik && (d.OdaSahibi || (d.SunucuHazir && d.YolAcik));
        oyunMenu.Text = d.OdaSahibi ? Dil.Y("OYUNU AÇ", "OPEN GAME") : Dil.Y("OYUNA GİR", "JOIN GAME");
        davetMenu.Text = sayfa == Sayfa.Davet ? Dil.Y("ODADAKİLER", "PLAYERS") : Dil.Y("DAVET ET", "INVITE FRIENDS");
        cerceve.Enabled = yumusak.Enabled = ctrl.Enabled = anaOyun.Enabled = !acik; if (!File.Exists(Surum.Ek.ExeYolu(oyun)) || !File.Exists(Surum.Ana.ExeYolu(oyun))) anaOyun.Enabled = false;
        geri.Enabled = !acik && !d.OdaVar;
        ayarlar.Visible = sayfa == Sayfa.Ayar; liste.Visible = !ayarlar.Visible;
        eylem.Visible = sayfa == Sayfa.Davet || sayfa == Sayfa.Harita || (sayfa == Sayfa.Liste && !d.OdaVar);
        int boy = Tema.P(eylem.Visible ? 399 : 451); if (liste.Height != boy) liste.Height = boy;
        serit.Text = sayfa == Sayfa.Harita ? Dil.Y("HARİTA SEÇ", "CHOOSE A MAP") : sayfa == Sayfa.Ayar ? Dil.Y("AYARLAR", "SETTINGS") : sayfa == Sayfa.Davet ? Dil.Y("ÇEVRİMİÇİ ARKADAŞLAR", "ONLINE FRIENDS") : d.OdaVar ? Dil.Y("ODADAKİLER: ", "PLAYERS IN ROOM: ") + d.Uyeler.Count : Dil.Y("AÇIK ODALAR", "OPEN ROOMS");

        var s = sayfa == Sayfa.Harita ? haritalar.Select((h, i) => new Satir { Id = (ulong)i + 1, Yazi = h.Value }).Concat(new[] { new Satir { Id = OyundaSec, Yazi = Dil.Y("Diğer modlar (oyunun içinden kur)", "Other modes (set up in the game)") } }).ToList()
              : sayfa == Sayfa.Davet ? d.Cevrimici.Select(k => new Satir { Id = k.Id, Yazi = k.Ad }).ToList()
              : d.OdaVar ? d.Uyeler.Select((k, i) => new Satir { Id = (ulong)i + 1, Yazi = k.Ad, Sag = Dil.Coz(k.Hal), Iyi = k.Iyi }).ToList()
              : d.Odalar.Select(o => new Satir { Id = o.Lobi, Yazi = Dil.Y(o.Ad + " odası", o.Ad + "'s room") }).ToList();
        bos.Visible = s.Count == 0 && sayfa != Sayfa.Ayar;
        bos.Text = !d.Bagli ? "" : sayfa == Sayfa.Davet ? Dil.Y("Şu an çevrimiçi arkadaşın yok.", "None of your friends are online right now.") : Dil.Y("Şu an açık oda yok. Bir arkadaşın oda kurunca burada çıkar.", "No open rooms right now. When a friend creates one, it shows up here.");
        string anahtar = sayfa + "|" + d.OdaVar + "|" + string.Join("|", s.Select(q => q.Id + q.Yazi + q.Sag));
        if (anahtar != listeAnahtari)
        {
            listeAnahtari = anahtar;
            ulong secili = liste.SelectedItem == null ? 0 : ((Satir)liste.SelectedItem).Id; int ust = liste.TopIndex;
            liste.BeginUpdate(); liste.Items.Clear();
            foreach (var q in s) { liste.Items.Add(q); if (q.Id == secili) liste.SelectedItem = q; }
            if (!d.OdaVar && liste.Items.Count == 1) liste.SelectedIndex = 0;
            if (ust > 0 && ust < liste.Items.Count) liste.TopIndex = ust;
            liste.EndUpdate();
        }
        eylem.Text = gonderilen ?? (sayfa == Sayfa.Harita ? Dil.Y("ODAYI AÇ", "OPEN ROOM") : sayfa == Sayfa.Davet ? Dil.Y("DAVET ET", "INVITE") : Dil.Y("KATIL", "JOIN"));
        eylem.Enabled = liste.SelectedItem != null && (sayfa == Sayfa.Davet || (hazir && !acik));
    }

    void Sec() { if (sayfa == Sayfa.Harita) OdaAc(); else if (sayfa == Sayfa.Davet) SeciliyiDavetEt(); else SeciliyeKatil(); }
    void OdaAc()
    {
        var s = liste.SelectedItem as Satir; if (s == null || OyunAcik() || bag.Son.OdaVar || !bag.Son.Bagli) return;
        harita = s.Id == OyundaSec ? null : haritalar[(int)s.Id - 1].Key; bag.OdaKur(true);
    }
    void SeciliyeKatil() { var s = liste.SelectedItem as Satir; if (s != null && !OyunAcik() && !bag.Son.OdaVar) bag.Katil(s.Id); }
    void SeciliyiDavetEt()
    {
        var s = liste.SelectedItem as Satir; if (s == null) return;
        bag.Davet(s.Id); gonderilen = Dil.Y("GÖNDERİLDİ: ", "SENT: ") + s.Yazi; Tazele();
        var t = new System.Windows.Forms.Timer { Interval = 2000 }; t.Tick += (a, b) => { gonderilen = null; t.Dispose(); Tazele(); }; t.Start();
    }

    void Baslat(bool ek, string adres)
    {
        var s = ek ? Surum.Ek : Surum.Ana;
        if (!File.Exists(s.ExeYolu(oyun))) { Cik(); Uyar(Dil.Y("Sende bu oda için gereken sürüm yok: ", "You don't have the game version this room needs: ") + s.Ad); return; }
        if (Process.GetProcessesByName("Swat4").Length + Process.GetProcessesByName("Swat4X").Length > 0) { Cik(); Uyar(Dil.Y("SWAT 4 zaten açık. Önce onu kapat.", "SWAT 4 is already running. Close it first.")); return; }
        try
        {
            string ad = Yama.TemizAd(bag.Son.Bagli ? bag.Son.Ad : Environment.UserName);
            Yama.Uygula(oyun, ad, cerceve.Checked, yumusak: yumusak.Checked, ctrl: ctrl.Checked);
            string h = ek && adres == null && bag.Son.OdaSahibi ? harita : null;
            if (h != null) Yama.OdaHaritasi(oyun, h);
            oyunIslemi = OyunAc(oyun, s, h != null ? h + " -listen" : adres == null ? "" : adres + "?Name=" + ad);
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

    static Process OyunAc(string oyun, Surum s, string secenek)
    {
        string emir = s.ExeYolu(oyun) + "\t" + secenek;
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
        // Test komutlari: --yama <oyun> [en boy hz [tam]] | --geri <oyun> | --harita <oyun> <harita> | --dongu <saniye> | --izle <surec no> | --resim <dosya> <0-6> [olcek % [tr|en]]
        if (a.Length > 1 && a[0] == "--yama") { if (a.Length > 4) Yama.Uygula(a[1], "Test", a.Length < 6, int.Parse(a[2]), int.Parse(a[3]), int.Parse(a[4])); else Yama.Uygula(a[1], "Test"); return 0; }
        if (a.Length > 1 && a[0] == "--geri") { Yama.GeriAl(a[1]); return 0; }
        if (a.Length > 2 && a[0] == "--harita") { Yama.OdaHaritasi(a[1], a[2]); return 0; }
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
            try { Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.AboveNormal; } catch (Exception) { }     // oyun islemciyi doldurunca paketler beklemesin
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

    // Steam'e baglanmadan pencerenin goruntusunu uydurma kisilerle kaydeder. 0: bos, 1: oda listesi, 2: odadayken, 3: baglanirken, 4: ayarlar, 5: davet, 6: harita
    static int Resim(string dosya, int hal, float olcek)
    {
        Application.EnableVisualStyles(); Tema.Hazirla(olcek);
        var d = new Durum(); if (hal != 3) { d.Bagli = true; d.Ad = Dil.Y("Memur", "Officer"); d.Yazi = ""; }
        if (hal == 1) for (int i = 1; i < 4; i++) d.Odalar.Add(new Oda { Lobi = (ulong)i, Ad = Dil.Y("Arkadaş ", "Friend ") + i, Ek = true });
        if (hal == 2 || hal == 5)
        {
            d.OdaVar = d.OdaSahibi = d.SunucuHazir = true;
            for (int i = 1; i < 11; i++) { d.Uyeler.Add(new Uye { Ad = Dil.Y("Oyuncu ", "Player ") + i, Hal = i == 1 ? Dil.Iki("Oda sahibi", "Host") : i == 9 ? Dil.Iki("Bağlanıyor", "Connecting") : (28 + i * 7 % 40) + " ms", Iyi = i != 9 }); d.Cevrimici.Add(new Kisi { Id = (ulong)i, Ad = Dil.Y("Arkadaş ", "Friend ") + i }); }
        }
        using (var p = new Pencere(Yama.OyunuBul() ?? "") { ornek = d, ShowInTaskbar = false, sayfa = hal == 4 ? Sayfa.Ayar : hal == 5 ? Sayfa.Davet : hal == 6 ? Sayfa.Harita : Sayfa.Liste })
        {
            p.Shown += (s, e) =>
            {
                if (hal != 2 && p.liste.Items.Count > 0) { p.liste.SelectedIndex = 0; p.Tazele(); }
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
