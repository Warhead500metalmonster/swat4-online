// Oyun dosyalarini yedekler, modern ekrana gore ayarlar, istenirse geri alir.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

class Surum
{
    public string Klasor, Exe, Ini, Ad;
    public static readonly Surum Ek = new Surum { Klasor = "ContentExpansion", Exe = "Swat4X.exe", Ini = "Swat4X.ini", Ad = "The Stetchkov Syndicate" };
    public static readonly Surum Ana = new Surum { Klasor = "Content", Exe = "Swat4.exe", Ini = "Swat4.ini", Ad = "SWAT 4" };
    public static readonly Surum[] Hepsi = { Ek, Ana };
    public string Sys(string oyun) { return Path.Combine(oyun, Klasor, "System"); }
    public string ExeYolu(string oyun) { return Path.Combine(Sys(oyun), Exe); }
}

static class Yama
{
    const string YedekAdi = "SWAT4-Online-Yedek";
    const string YokEki = ".yoktu";
    static readonly Encoding Tekbayt = Encoding.GetEncoding(28591);
    public static readonly string Veri = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SWAT4Online");
    static string KayitDosyasi { get { return Path.Combine(Veri, "oyun.txt"); } }

    // ---- Oyunu bulma ----
    public static bool OyunMu(string k)
    {
        if (string.IsNullOrEmpty(k)) return false;
        try { return File.Exists(Surum.Ek.ExeYolu(k)) || File.Exists(Surum.Ana.ExeYolu(k)); }
        catch (ArgumentException) { return false; }
    }

    public static string OyunuBul()
    {
        var adaylar = new List<string>();
        for (var d = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory); d != null; d = d.Parent) adaylar.Add(d.FullName);
        if (File.Exists(KayitDosyasi)) adaylar.Add(File.ReadAllText(KayitDosyasi).Trim());
        foreach (var a in new[] { @"SOFTWARE\WOW6432Node\GOG.com\Games\1409964317", @"SOFTWARE\GOG.com\Games\1409964317" })
            using (var k = Registry.LocalMachine.OpenSubKey(a))
                if (k != null) adaylar.Add(k.GetValue("path") as string);
        foreach (var s in DriveInfo.GetDrives())
            if (s.DriveType == DriveType.Fixed)
                foreach (var y in new[] { @"GOG Games\SWAT 4", @"GOG Games\SWAT 4 Gold Edition", @"Games\SWAT 4", @"SWAT 4",
                                          @"Program Files (x86)\GOG Galaxy\Games\SWAT 4 Gold Edition",
                                          @"Program Files (x86)\Sierra\SWAT 4" })
                    adaylar.Add(Path.Combine(s.Name, y));
        adaylar.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "SWAT 4"));
        foreach (var a in adaylar) if (OyunMu(a)) return a.TrimEnd('\\');
        return null;
    }

    public static void OyunuKaydet(string oyun)
    {
        Directory.CreateDirectory(Veri);
        File.WriteAllText(KayitDosyasi, oyun);
    }

    // ---- Uygulama ----
    public static bool Kurulu(string oyun) { return Directory.Exists(Path.Combine(oyun, YedekAdi)); }

    public static void Uygula(string oyun, string oyuncu, bool cercevesiz = true, int en = 0, int boy = 0, int hz = 0, bool yumusak = true, bool ctrl = true)
    {
        if (en == 0) Ekran(out en, out boy, out hz);
        // Oyun, katilanin dosyalarini sunucununkiyle karsilastirir: aci herkeste ayni olmali (16:9 = 1080p, 2K, 4K).
        const double oran = 16.0 / 9;
        foreach (var s in Surum.Hepsi)
        {
            if (!File.Exists(s.ExeYolu(oyun))) continue;
            string sys = s.Sys(oyun);
            foreach (var f in new[] { "Engine.u", "Packages.md5", "SwatEquipment.ini", "SwatGUIState.ini", "DefSwatGUIState.ini", "Default.ini", s.Ini,
                                      "User.ini", "DefUser.ini", "GuiBase.ini", "SwatGui.ini", "d3d9.dll", "ddraw.dll", "tam-ekran.txt", "fxaa-kapali.txt",
                                      "UCC.ini", "UCCUser.ini", "UCC.log" })
                Yedekle(oyun, s, f);

            string motorYedek = YedekYolu(oyun, s, "Engine.u");
            byte[] motor = File.ReadAllBytes(motorYedek);
            GorusAcisi(motor, oran);
            Yaz(Path.Combine(sys, "Engine.u"), motor);

            // Oyunun kimlik listesindeki Engine.u ozeti de yenilenmezse sunucu "invalid content" diye reddeder.
            string liste = Tekbayt.GetString(File.ReadAllBytes(YedekYolu(oyun, s, "Packages.md5")));
            string eski = Ozet(File.ReadAllBytes(motorYedek));
            if (!liste.Contains(eski)) throw new InvalidDataException(Dil.Y("Bu SWAT 4 sürümü tanınmadı (Packages.md5).", "This SWAT 4 version was not recognized (Packages.md5)."));
            Yaz(Path.Combine(sys, "Packages.md5"), Tekbayt.GetBytes(liste.Replace(eski, Ozet(motor))));

            // Nisan alma acilari her seferinde ozgun dosyadan hesaplanir, ust uste binmez.
            string silah = Tekbayt.GetString(File.ReadAllBytes(YedekYolu(oyun, s, "SwatEquipment.ini")));
            silah = Regex.Replace(silah, @"(?m)^(ZoomedFOV=)([\d.]+)", m =>
            {
                double a = double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                return a <= 0 ? m.Value : m.Groups[1].Value + Genislet(a, oran).ToString("0.0", CultureInfo.InvariantCulture);
            });
            Yaz(Path.Combine(sys, "SwatEquipment.ini"), Tekbayt.GetBytes(silah));

            foreach (var f in new[] { "Default.ini", s.Ini })
                IniDuzelt(Path.Combine(sys, f), t => Goruntu(t, en, boy, hz));
            foreach (var f in new[] { "DefSwatGUIState.ini", "SwatGUIState.ini" })
                IniDuzelt(Path.Combine(sys, f), t => Arayuz(t, en + "x" + boy, oyuncu));
            foreach (var f in new[] { "DefUser.ini", "User.ini" })
                IniDuzelt(Path.Combine(sys, f), t => Tuslar(Fare(Adlandir(t, oyuncu)), ctrl));
            // Bu dosya sunucuda denetlenir; icerik ekrana gore degil, herkeste ayni degisir.
            IniDuzelt(Path.Combine(sys, "GuiBase.ini"), t => t.Replace("=SwatFonts.pix1600x1200", "=" + YaziPaketi + ".pix1600x1200").Replace("=SwatFonts.pixbd1600x1200", "=" + YaziPaketi + ".pixbd1600x1200"));

            // LAN/Internet kutusu ekranin disina: "Internet" kapanmis GameSpy icin CD anahtari sorup oda actirmiyor.
            IniDuzelt(Path.Combine(sys, "SwatGui.ini"), t => Regex.Replace(t, @"(?m)^(\[SwatServerSetup(?:Menu|QuickPanel)_mp_lannet(?:combo|label)\]\r?\n(?:Caption=[^\n]*\n)?WinTop=)[\d.]+", "${1}3.000000"));

            // Ayni kopru iki adla konur (bkz. d3d9.c). Kullanicinin kendi dosyasi (ReShade vb.) varsa ona dokunma.
            // Oynanis degisiklikleri herkeste ayni olmali: kopru hep kurulur, cercevesiz pencere ayrica kapanir.
            foreach (var k in new[] { "d3d9.dll", "ddraw.dll" })
                if (!File.Exists(YedekYolu(oyun, s, k))) Yaz(Path.Combine(sys, k), Kaynak("d3d9.dll"));
            Isaret(Path.Combine(sys, "tam-ekran.txt"), !cercevesiz); Isaret(Path.Combine(sys, "fxaa-kapali.txt"), !yumusak);
        }
        YaziYap(oyun, boy);
    }

    public static void Isaret(string dosya, bool olsun) { if (olsun) File.WriteAllText(dosya, ""); else File.Delete(dosya); }

    public static byte[] Kaynak(string ad)
    {
        using (var k = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(ad))
        using (var m = new MemoryStream()) { k.CopyTo(m); return m.ToArray(); }
    }

    // ---- Yazi tipi ----
    // Oyunun en buyuk yazisi 1600x1200 icin. 1080p'de aynisi kullanilir; 2K/4K'da (ve 1080'den kisa ekranda) oyunun kendi araciyla buyugu uretilir.
    const string YaziPaketi = "SwatBuyuk";
    static string YaziYolu(string oyun) { return Path.Combine(oyun, "Content", "Textures", YaziPaketi + ".utx"); }

    static void YaziYap(string oyun, int boy)
    {
        string hedef = YaziYolu(oyun), asil = Path.Combine(oyun, "Content", "Textures", "SwatFonts.utx");
        if (boy > 1200 || boy < 1080)
            foreach (var s in Surum.Hepsi)
            {
                string sys = s.Sys(oyun), ucc = Path.Combine(sys, "UCC.exe"), tarif = Path.Combine(sys, "SwatBuyuk.exec"), cikti = Path.Combine(sys, "SwatBuyuk.tmp");
                if (!File.Exists(ucc)) continue;
                int h = Math.Max(8, 15 * boy / 1080);     // punto; satir kutudan yuksek olursa oyun yaziyi hic cizmiyor
                string ek = " Height=" + h + " USize=512 VSize=512 XPad=1 YPad=1 AntiAlias=1\r\n", bas = "new TrueTypeFontFactory PACKAGE=\"" + YaziPaketi + "\" Name=";
                try
                {
                    File.WriteAllText(tarif, bas + "pix1600x1200 FontName=\"Arial\"" + ek + bas + "pixbd1600x1200 FontName=\"Arial\" Style=700" + ek
                        + "OBJ SAVEPACKAGE PACKAGE=\"" + YaziPaketi + "\" FILE=\"SwatBuyuk.tmp\"\r\n", Encoding.ASCII);
                    var i = new System.Diagnostics.ProcessStartInfo(ucc, "execmacro SwatBuyuk.exec -nobind") { WorkingDirectory = sys, UseShellExecute = false, CreateNoWindow = true };
                    using (var u = System.Diagnostics.Process.Start(i)) if (!u.WaitForExit(30000)) u.Kill();
                    if (File.Exists(cikti) && new FileInfo(cikti).Length > 10000) { Yaz(hedef, File.ReadAllBytes(cikti)); return; }
                }
                catch (System.ComponentModel.Win32Exception) { }
                finally { File.Delete(tarif); if (File.Exists(cikti)) File.Delete(cikti); }
            }
        Yaz(hedef, File.ReadAllBytes(asil));    // 1080p ya da uretilemedi: ozgun yazi
    }

    // Oyun kucuk fare hareketlerini kisiyor ve yumusatiyor; ikisi de kapali = hareket 1:1.
    static string Fare(string t)
    {
        if (t.Contains("[Engine.PlayerInput]")) return t;
        return t.TrimEnd('\r', '\n') + "\r\n\r\n[Engine.PlayerInput]\r\nMouseSmoothingMode=0\r\nMouseSmoothingStrength=0.0\r\nMouseAccelThreshold=0.0\r\nMouseSensitivity=3.0\r\n";
    }

    // Oyun acilirken adi buradan okur ve MPName'in ustune yazar.
    static string Adlandir(string t, string oyuncu) { return string.IsNullOrEmpty(oyuncu) ? t : Regex.Replace(t, @"(?m)^Name=Player(?=\r?$)", "Name=" + oyuncu); }

    // Ctrl ile comelme. Yalnizca oyunun kendi atamasina dokunur: Ctrl'e baska tus atanmissa oldugu gibi kalir.
    // Ek pakette Ctrl "Zulu" emrini bekletiyor; bos ise K'ye tasinir. (C ile comelme de durur.)
    static string Tuslar(string t, bool ctrl)
    {
        const string zulu = "HoldCommandForZulu";
        if (ctrl)
        {
            if (Regex.IsMatch(t, @"(?m)^Ctrl=" + zulu + @"\s*$")) t = Regex.Replace(t, @"(?m)^K=(?=\r?$)", "K=" + zulu);
            return Regex.Replace(t, @"(?m)^Ctrl=(?:" + zulu + @")?(?=\r?$)", "Ctrl=Duck");
        }
        if (!Regex.IsMatch(t, @"(?m)^Ctrl=Duck\s*$")) return t;
        bool vardi = Regex.IsMatch(t, @"(?m)^K=" + zulu + @"\s*$");
        t = Regex.Replace(t, @"(?m)^K=" + zulu + @"(?=\r?$)", "K=");
        return Regex.Replace(t, @"(?m)^Ctrl=Duck(?=\r?$)", "Ctrl=" + (vardi ? zulu : ""));
    }

    // ---- Oda haritasi ----
    // Dosya adi (SP-Tenement) ve oyundaki adi. Ek paketin kendi haritalari "-EXP-" ile basliyor.
    public static List<KeyValuePair<string, string>> Haritalar(string oyun)
    {
        var l = new List<KeyValuePair<string, string>>();
        foreach (var k in new[] { "Content", "ContentExpansion" })
        {
            string klasor = Path.Combine(oyun, k, "Maps"); if (!Directory.Exists(klasor)) continue;
            foreach (var f in Directory.GetFiles(klasor, "SP-*.s4m"))
            {
                string h = Path.GetFileNameWithoutExtension(f), ad = h.Substring(3), bilgi = Path.Combine(Surum.Ek.Sys(oyun), h + ".int");
                if (h == "SP-Training" || l.Exists(x => x.Key == h)) continue;
                if (File.Exists(bilgi))
                {
                    var m = Regex.Match(Tekbayt.GetString(File.ReadAllBytes(bilgi)).Replace("\0", ""), @"(?m)^Title=(?:-EXP-)?\s*([^\r\n]+)");
                    if (m.Success) ad = m.Groups[1].Value.Trim().Trim('"');
                }
                l.Add(new KeyValuePair<string, string>(h, ad));
            }
        }
        l.Sort((a, b) => string.Compare(a.Value, b.Value, StringComparison.OrdinalIgnoreCase));
        return l;
    }

    // Oyun "-listen" ile acilinca oda ayarlarini buradan okur. Secilen harita basta, digerleri pesinden sirada.
    public static void OdaHaritasi(string oyun, string harita)
    {
        const string b = "SwatGame.ServerSettings";
        var sira = Haritalar(oyun).ConvertAll(x => x.Key); sira.Remove(harita); sira.Insert(0, harita);
        IniDuzelt(Path.Combine(Surum.Ek.Sys(oyun), "SwatGUIState.ini"), t =>
        {
            // Baska moddan geliniyorsa sureler co-op'a gore: herkes baglanana kadar beklensin.
            if (!Regex.IsMatch(t, @"(?m)^GameType=MPM_COOP\s*$")) { t = Degis(t, b, "MPMissionReadyTime", "480"); t = Degis(t, b, "PostGameTimeLimit", "120"); t = Degis(t, b, "bQuickRoundReset", "False"); }
            t = Degis(t, b, "NumRounds", "1"); t = Degis(t, b, "GameType", "MPM_COOP"); t = Degis(t, b, "MaxPlayers", "10"); t = Degis(t, b, "MapIndex", "0");
            t = Degis(t, b, "bPassworded", "False");
            // Hic acilmamis oyunda yalnizca ilk 7 harita satiri var: hepsi silinip bastan yazilir.
            t = Regex.Replace(t, @"(?ms)^\[" + Regex.Escape(b) + @"\][^\n]*\n.*?(?=^\[|\z)", m => Regex.Replace(m.Value, @"(?m)^Maps\[\d+\]=[^\n]*\n?", ""));
            var satir = new StringBuilder(sira.Count.ToString());
            for (int i = 0; i < sira.Count; i++) satir.Append("\r\nMaps[" + i + "]=" + sira[i]);
            return Degis(t, b, "NumMaps", satir.ToString());
        });
    }

    public static void GeriAl(string oyun)
    {
        string kok = Path.Combine(oyun, YedekAdi);
        if (!Directory.Exists(kok)) return;
        foreach (var s in Surum.Hepsi)
        {
            string k = Path.Combine(kok, s.Klasor);
            if (!Directory.Exists(k)) continue;
            foreach (var y in Directory.GetFiles(k))
            {
                string ad = Path.GetFileName(y);
                if (ad.EndsWith(YokEki)) File.Delete(Path.Combine(s.Sys(oyun), ad.Substring(0, ad.Length - YokEki.Length)));
                else Yaz(Path.Combine(s.Sys(oyun), ad), File.ReadAllBytes(y));
            }
        }
        if (File.Exists(YaziYolu(oyun))) File.Delete(YaziYolu(oyun));
        Directory.Delete(kok, true);
    }

    static string Ozet(byte[] b)
    {
        using (var m = System.Security.Cryptography.MD5.Create()) return BitConverter.ToString(m.ComputeHash(b)).Replace("-", "").ToLowerInvariant();
    }

    static string YedekYolu(string oyun, Surum s, string f) { return Path.Combine(oyun, YedekAdi, s.Klasor, f); }

    static void Yedekle(string oyun, Surum s, string f)
    {
        string y = YedekYolu(oyun, s, f), asil = Path.Combine(s.Sys(oyun), f);
        if (File.Exists(y) || File.Exists(y + YokEki)) return;
        Directory.CreateDirectory(Path.GetDirectoryName(y));
        if (!File.Exists(asil)) { File.WriteAllText(y + YokEki, ""); return; }
        File.Copy(asil, y + ".tmp", true);   // yarim kalan kopya yedek sayilmasin
        File.Move(y + ".tmp", y);
    }

    static void Yaz(string yol, byte[] veri)
    {
        if (File.Exists(yol)) File.SetAttributes(yol, FileAttributes.Normal);
        File.WriteAllBytes(yol, veri);
    }

    // 4:3 icin verilen yatay aciyi, dikey goruntu kirpilmayacak sekilde genisletir.
    public static double Genislet(double aci, double oran)
    {
        if (oran <= 4.0 / 3) return aci;
        return Math.Atan(Math.Tan(aci * Math.PI / 360) * oran / (4.0 / 3)) * 360 / Math.PI;
    }

    // Engine.u: PlayerController varsayilanlari BaseFOV, ZoomedFOV ve FovAngle (hepsi 85.0).
    static void GorusAcisi(byte[] b, double oran)
    {
        int ilk = -1, adet = 0;
        for (int i = 0; i + 12 <= b.Length; i++)
            if (Seksenbes(b, i) && Seksenbes(b, i + 7)) { ilk = i; adet++; }
        if (adet != 1) throw new InvalidDataException(Dil.Y("Bu SWAT 4 sürümü tanınmadı (Engine.u). Oyunun değiştirilmemiş hali gerekiyor.", "This SWAT 4 version was not recognized (Engine.u). An unmodified copy of the game is needed."));
        int ucuncu = -1;
        for (int i = ilk + 12; i < ilk + 400 && i + 5 <= b.Length; i++) if (Seksenbes(b, i)) { ucuncu = i; break; }
        if (ucuncu < 0) throw new InvalidDataException(Dil.Y("Bu SWAT 4 sürümü tanınmadı (FovAngle).", "This SWAT 4 version was not recognized (FovAngle)."));
        byte[] yeni = BitConverter.GetBytes((float)Genislet(85, oran));
        foreach (int i in new[] { ilk, ilk + 7, ucuncu }) Buffer.BlockCopy(yeni, 0, b, i + 1, 4);
    }

    static bool Seksenbes(byte[] b, int i)
    {
        return b[i] == 0x24 && b[i + 1] == 0 && b[i + 2] == 0 && b[i + 3] == 0xAA && b[i + 4] == 0x42;
    }

    // ---- INI ----
    static void IniDuzelt(string yol, Func<string, string> f)
    {
        if (!File.Exists(yol)) return;
        byte[] b = File.ReadAllBytes(yol);
        bool u16 = b.Length > 1 && b[0] == 0xFF && b[1] == 0xFE;
        string t = u16 ? Encoding.Unicode.GetString(b, 2, b.Length - 2) : Tekbayt.GetString(b);
        string y = f(t);
        if (y == t) return;
        var ms = new MemoryStream();
        if (u16) ms.Write(b, 0, 2);
        byte[] g = (u16 ? Encoding.Unicode : Tekbayt).GetBytes(y);
        ms.Write(g, 0, g.Length);
        Yaz(yol, ms.ToArray());
    }

    static string Degis(string t, string bolum, string anahtar, string deger)
    {
        var m = Regex.Match(t, @"(?ms)^\[" + Regex.Escape(bolum) + @"\][^\n]*\n(.*?)(?=^\[|\z)");
        if (!m.Success) return t;
        var g = m.Groups[1];
        string yeni = Regex.Replace(g.Value, @"(?mi)^(" + Regex.Escape(anahtar) + @"=)[^\r\n]*", x => x.Groups[1].Value + deger);
        return t.Substring(0, g.Index) + yeni + t.Substring(g.Index + g.Length);
    }

    static string Ekle(string t, string bolum, string anahtar, string deger)
    {
        if (Regex.IsMatch(t, @"(?mi)^" + Regex.Escape(anahtar) + "=")) return Degis(t, bolum, anahtar, deger);
        return new Regex(@"(?m)^\[" + Regex.Escape(bolum) + @"\][^\r\n]*").Replace(t, m => m.Value + "\r\n" + anahtar + "=" + deger, 1);
    }

    static string Goruntu(string t, int en, int boy, int hz)
    {
        const string w = "WinDrv.WindowsClient", d = "D3DDrv.D3DRenderDevice";
        foreach (var on in new[] { "Windowed", "Fullscreen" })
        {
            t = Degis(t, w, on + "ViewportX", en.ToString());
            t = Degis(t, w, on + "ViewportY", boy.ToString());
        }
        foreach (var x in new[] { "Terrain", "WeaponSkin", "PlayerSkin", "World", "RenderMap", "Lightmap" })
            t = Degis(t, w, "TextureDetail" + x, "UltraHigh");
        t = Degis(t, w, "TextureDetailInterface", "High");
        // 2005 sinirlari: 32 MB onbellek, ADSL hizi. Oda sahibinin KARE HIZI da TickRate'e kilitli (35/20 idi; motor en cok 120 kabul eder).
        t = Degis(t, "Engine.GameEngine", "CacheSizeMegs", "256");
        t = Degis(t, "IpDrv.TcpNetDriver", "NetServerMaxTickRate", "120");
        t = Degis(t, "IpDrv.TcpNetDriver", "LanServerMaxTickRate", "120");
        t = Degis(t, "Engine.Player", "ConfiguredInternetSpeed", "30000");
        t = Degis(t, "Engine.Player", "ConfiguredLanSpeed", "30000");
        t = Degis(t, "IpDrv.TcpNetDriver", "MaxClientRate", "30000");
        // Ayni oyuncu dakikada 5 kez denerse sunucu onu sessizce yok sayiyordu.
        t = Degis(t, "IpDrv.TcpNetDriver", "MaxConnPerIPPerMinute", "1000");
        // Dosyada satiri yok; yazilmazsa oda sahibi her oyuncuyu 7000 bayt/sn'ye indiriyor.
        t = Ekle(t, "IpDrv.TcpNetDriver", "MaxInternetClientRate", "30000");
        t = Degis(t, d, "DesiredRefreshRate", hz.ToString());
        t = Degis(t, d, "UseVSync", "True");
        t = Degis(t, d, "LevelOfAnisotropy", "16");
        t = Degis(t, "Engine.RenderConfig", "RenderDetail", "3");
        // Motor surumu (2226) yazili degilse oyun ilk acilista ayarlari 1024x768'e ceviriyor.
        t = Degis(t, "FirstRun", "FirstRun", "2226");
        t = Degis(t, "FirstRun", "BestGuessDefaultResolutionX", en.ToString());
        return Degis(t, "FirstRun", "BestGuessDefaultResolutionY", boy.ToString());
    }

    static string Arayuz(string t, string coz, string oyuncu)
    {
        if (!Regex.IsMatch(t, @"(?m)^ScreenResolutionChoices=" + coz + @"\s*$"))
            t = new Regex(@"(?m)^ScreenResolutionChoices=1600x1200[^\r\n]*").Replace(t, m => m.Value + "\r\nScreenResolutionChoices=" + coz, 1);
        // Onceden "Internet" secilmisse geri al (bkz. SwatGui.ini).
        t = Degis(t, "SwatGame.ServerSettings", "bLAN", "True");
        t = Regex.Replace(t, @"(?m)^NetSpeedSelection=2(?=\r?$)", "NetSpeedSelection=3");     // menudeki LAN/T1
        t = Regex.Replace(t, @"(?m)^NetworkConnectionSpeeds=15000(?=\r?$)", "NetworkConnectionSpeeds=30000");
        if (!string.IsNullOrEmpty(oyuncu))
        {
            // Ek pakette MPName satiri ilk basta hic yok; oyun o zaman "Player" yaziyor.
            if (!Regex.IsMatch(t, @"(?m)^MPName=")) t = new Regex(@"(?m)^NetSpeedSelection=[^\r\n]*").Replace(t, m => m.Value + "\r\nMPName=" + oyuncu, 1);
            t = Regex.Replace(t, @"(?m)^MPName=Player(?=\r?$)", "MPName=" + oyuncu);
        }
        return t;
    }

    // Ozel karakter/bosluk oyunun adres satirini bozar.
    public static string TemizAd(string ad)
    {
        var sb = new StringBuilder();
        foreach (char c in (ad ?? "").Replace('ı', 'i').Normalize(NormalizationForm.FormD))
            if (c < 128 && (char.IsLetterOrDigit(c) || c == '_' || c == '-')) sb.Append(c);
        if (sb.Length == 0) return Dil.Y("Memur", "Officer") + new Random().Next(100, 999);
        return sb.ToString(0, Math.Min(16, sb.Length));
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string ad;
        public ushort spec, surucu, size, ek; public uint alan;
        public int x, y; public uint yon, sabit;
        public short renk, cift, yres, tt, harman;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string form;
        public ushort logpix; public uint bpp, en, boy, bayrak, hz, i1, i2, i3, i4, i5, i6, i7, i8;
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool EnumDisplaySettingsW(string aygit, int mod, ref DEVMODE m);

    static void Ekran(out int en, out int boy, out int hz)
    {
        var m = new DEVMODE(); m.size = (ushort)Marshal.SizeOf(typeof(DEVMODE));
        if (!EnumDisplaySettingsW(null, -1, ref m) || m.en == 0) { en = 1920; boy = 1080; hz = 60; return; }
        en = (int)m.en; boy = (int)m.boy; hz = m.hz > 1 ? (int)m.hz : 60;
        if (hz <= 144) return;
        // Eski motor cok yuksek kare hizi icin yapilmadi: 144'u gecmeyen en yuksek desteklenen hizi sec.
        int enIyi = 0;
        for (int i = 0; EnumDisplaySettingsW(null, i, ref m); i++)
            if (m.en == en && m.boy == boy && m.hz <= 144 && m.hz > enIyi) enIyi = (int)m.hz;
        if (enIyi > 0) hz = enIyi;
    }
}
