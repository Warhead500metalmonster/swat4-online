// Steam lobisi (Spacewar, 480) + oyunun UDP trafigini Steam uzerinden tasiyan tunel.
// Butun Steam cagrilari tek is parcaciginda yapilir.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

class Oda { public ulong Lobi; public string Ad; public bool Ek; }
class Kisi { public ulong Id; public string Ad; }
class Uye { public string Ad, Hal; public bool Iyi; }

class Durum
{
    public bool Bagli, OdaSahibi, OdaVar, SunucuHazir, YolAcik;     // YolAcik: oda sahibine Steam baglantisi kuruldu
    public string Ad = "", Yazi = Dil.Iki("Steam'e bağlanılıyor...", "Connecting to Steam..."), Sahip = "";
    public bool Ek = true;
    public List<Oda> Odalar = new List<Oda>();
    public List<Kisi> Cevrimici = new List<Kisi>();
    public List<Uye> Uyeler = new List<Uye>();
    public int Deneme;      // oda sahibine kac kez ulasilamadi
}

class Baglanti
{
    public const int Port = 10480;
    const uint Uygulama = 480;
    const int Gonderim = 1;         // guvenilmez (UDP gibi) + bekletmeden
    readonly ConcurrentQueue<Action> isler = new ConcurrentQueue<Action>();
    volatile Durum durum = new Durum();
    public Durum Son { get { return durum; } }
    public Action<ulong> DavetGeldi;    // Steam'den "katil" denince

    volatile bool dur;
    Thread is_;
    int boru; IntPtr ark, lobiler, ag; ulong ben;
    ulong lobi; bool sahip, ek; ulong sahipId; string yazi = "";
    public int KatilanPort = Port;      // yerel denemede her oyuncuya ayri
    int yerelPort = Port;

    Socket oyuncuSoket; EndPoint oyunUcu;                               // katilan taraf
    uint sunucuyaBag; bool yolAcik; int denemeler; DateTime tekrar, sonKayit, sahipYok = DateTime.MinValue;
    // Her paketin basinda 4 baytlik oturum numarasi gider; oyun yeniden acilinca buyur. Oda sahibi yalnizca numara
    // degisince yeni kapi acar. Boylece Steam baglantisi kopup gelse de sunucu ayni oyuncuyu gorur, oyundan dusmez.
    uint oturum;
    const int Bas = 4;
    class Konuk { public ulong Kim; public uint Bag, Oturum; public bool Taze; public Socket Soket; public int Adres; public DateTime Kopma, Yok; }
    readonly List<Konuk> konuklar = new List<Konuk>();                  // oda sahibi
    readonly Dictionary<ulong, int> adresler = new Dictionary<ulong, int>();
    uint dinleyen;
    readonly HashSet<ulong> uyeler = new HashSet<ulong>();
    readonly byte[] tampon = new byte[65536];
    public long Giden, Gelen;

    public void Basla() { is_ = new Thread(Dongu) { IsBackground = true, Priority = ThreadPriority.Highest }; is_.Start(); }
    public void Bitir() { dur = true; if (is_ != null) is_.Join(2000); }
    public void OdaKur(bool ekPaket) { isler.Enqueue(() => { Ayril_(); ek = ekPaket; yazi = Dil.Iki("Oda açılıyor...", "Creating the room..."); Api.SteamAPI_ISteamMatchmaking_CreateLobby(lobiler, 1, 16); }); }
    public void Katil(ulong l) { isler.Enqueue(() => { Ayril_(); yazi = Dil.Iki("Odaya giriliyor...", "Joining the room..."); Api.SteamAPI_ISteamMatchmaking_JoinLobby(lobiler, l); }); }
    public void Ayril() { isler.Enqueue(() => { Ayril_(); yazi = ""; }); }
    public void Davet(ulong u) { isler.Enqueue(() => { if (lobi != 0) Api.SteamAPI_ISteamMatchmaking_InviteUserToLobby(lobiler, lobi, u); }); }
    // Tek bilgisayarda deneme: hem sunucu hem oyuncu bu islem, trafik Steam uzerinden kendine doner.
    public void Deneme(int port) { isler.Enqueue(() => { Ayril_(); sahip = true; uyeler.Add(ben); lobi = 0; sahipId = ben; yerelPort = port; Dinle(); SoketAc(); }); }     // lobisiz

    void Dongu()
    {
        try
        {
            Api.timeBeginPeriod(1);
            if (!Baslat()) return;
            var saat = System.Diagnostics.Stopwatch.StartNew(); long sonra = 0;
            while (!dur)
            {
                Action a; while (isler.TryDequeue(out a)) a();
                Olaylar();
                if (saat.ElapsedMilliseconds >= sonra) { sonra = saat.ElapsedMilliseconds + 1000; Yenile(); }
                Tasi();
            }
            Ayril_();
            Api.SteamAPI_Shutdown();
        }
        catch (Exception e) { durum = new Durum { Yazi = Dil.Iki("Beklenmedik hata: " + e.Message + "\nProgramı kapatıp aç.", "Unexpected error: " + e.Message + "\nClose and reopen the program.") }; }
    }

    bool Baslat()
    {
        Environment.SetEnvironmentVariable("SteamAppId", "480");
        Environment.SetEnvironmentVariable("SteamGameId", "480");
        string yol = Path.Combine(Yama.Veri, "steam_api64.dll");
        Directory.CreateDirectory(Yama.Veri);
        byte[] b = Yama.Kaynak("steam_api64.dll");
        if (!File.Exists(yol) || !File.ReadAllBytes(yol).SequenceEqual(b)) File.WriteAllBytes(yol, b);
        if (Api.LoadLibraryW(yol) == IntPtr.Zero) { durum = new Durum { Yazi = Dil.Iki("Steam bileşeni yüklenemedi.", "The Steam component could not be loaded.") }; return false; }
        bool acildi = false;
        while (!dur)
        {
            var hata = new byte[1024];
            int r = Api.SteamAPI_InitFlat(hata);
            if (r == 0) break;
            durum = new Durum { Yazi = Dil.Iki("Steam açılıyor... Giriş yapman gerekiyorsa yap.", "Starting Steam... Sign in if it asks you to.") };
            if (!acildi) { acildi = true; try { System.Diagnostics.Process.Start("steam://open/main"); } catch (Exception) { durum = new Durum { Yazi = Dil.Iki("Steam kurulu değil. Önce Steam'i kur.", "Steam is not installed. Install Steam first.") }; return false; } }
            Thread.Sleep(2000);
        }
        if (dur) return false;
        Api.SteamAPI_ManualDispatch_Init();
        boru = Api.SteamAPI_GetHSteamPipe();
        ark = Api.SteamAPI_SteamFriends_v018();
        lobiler = Api.SteamAPI_SteamMatchmaking_v009();
        ag = Api.SteamAPI_SteamNetworkingSockets_SteamAPI_v013();
        ben = Api.SteamAPI_ISteamUser_GetSteamID(Api.SteamAPI_SteamUser_v023());
        IntPtr arac = Api.SteamAPI_SteamNetworkingUtils_SteamAPI_v004();
        Api.SteamAPI_ISteamNetworkingUtils_SetGlobalConfigValueInt32(arac, 24, 30000);      // ilk baglanti suresi (10 sn idi)
        Api.SteamAPI_ISteamNetworkingUtils_SetGlobalConfigValueInt32(arac, 25, 30000);      // kisa internet kesintisi baglantiyi koparmasin
        Api.SteamAPI_ISteamNetworkingUtils_InitRelayNetworkAccess(arac);
        return true;
    }

    void Olaylar()
    {
        Api.SteamAPI_ManualDispatch_RunFrame(boru);
        Api.Mesaj m;
        while (Api.SteamAPI_ManualDispatch_GetNextCallback(boru, out m))
        {
            try
            {
                var b = new byte[m.boy]; if (m.boy > 0) Marshal.Copy(m.veri, b, 0, m.boy);
                if (m.tur == 703)           // SteamAPICallCompleted_t
                {
                    int tur = BitConverter.ToInt32(b, 8), n = BitConverter.ToInt32(b, 12);
                    var s = new byte[n]; bool hata;
                    bool ok = Api.SteamAPI_ManualDispatch_GetAPICallResult(boru, BitConverter.ToUInt64(b, 0), s, n, tur, out hata) && !hata;
                    if (tur == 513) Kuruldu(ok && BitConverter.ToInt32(s, 0) == 1, ok ? BitConverter.ToUInt64(s, 8) : 0);
                    else if (tur == 504) Girildi(ok && BitConverter.ToInt32(s, 16) == 1, ok ? BitConverter.ToUInt64(s, 0) : 0, ok ? BitConverter.ToInt32(s, 16) : 0);
                }
                else if (m.tur == 333) { var d = DavetGeldi; if (d != null) d(BitConverter.ToUInt64(b, 0)); }
                else if (m.tur == 506) UyeleriOku();
                else if (m.tur == 1221)     // SteamNetConnectionStatusChangedCallback_t
                    BagDegisti(BitConverter.ToUInt32(b, 0), BitConverter.ToUInt64(b, 16), BitConverter.ToUInt32(b, 152) != 0, BitConverter.ToInt32(b, 184), BitConverter.ToInt32(b, 188), Encoding.UTF8.GetString(b, 192, 128).Split('\0')[0]);
            }
            finally { Api.SteamAPI_ManualDispatch_FreeLastCallback(boru); }
        }
    }

    void Dinle() { dinleyen = Api.SteamAPI_ISteamNetworkingSockets_CreateListenSocketP2P(ag, 0, 0, IntPtr.Zero); }
    void Kapat(uint b) { Api.SteamAPI_ISteamNetworkingSockets_CloseConnection(ag, b, 0, null, false); }

    void BagDegisti(uint b, ulong kim, bool gelen, int hal, int neden, string aciklama)   // 1 baglaniyor, 2 yol ariyor, 3 bagli, 4-5 koptu
    {
        Kayit.Yaz((gelen ? "gelen " : "giden ") + b + " " + Ad(kim, kim == ben) + " hal=" + hal + (hal > 3 ? " neden=" + neden + " " + aciklama : ""));
        if (gelen && hal == 1)
        {
            UyeleriOku();
            if (!sahip || !uyeler.Contains(kim)) { Kayit.Yaz("  odada degil, geri cevrildi"); Kapat(b); return; }     // yalnizca odadakiler; karsi taraf tekrar dener
            var e = konuklar.FirstOrDefault(k => k.Kim == kim);
            if (e == null)
            {
                // Her oyuncu ayri 127.0.0.x adresinden gorunur; yoksa oyunun IP basina baglanti siniri devreye girer. Adres baskasina verilmez.
                int a; if (!adresler.TryGetValue(kim, out a)) adresler[kim] = a = 2 + adresler.Count % 250;
                konuklar.Add(e = new Konuk { Kim = kim, Adres = a });
            }
            else if (e.Bag != 0 && e.Bag != b) Kapat(e.Bag);
            e.Bag = b; e.Taze = true;
            int s = Api.SteamAPI_ISteamNetworkingSockets_AcceptConnection(ag, b);
            if (s != 1) Kayit.Yaz("  kabul edilemedi: " + s);
        }
        else if (hal == 3 && b == sunucuyaBag) { yolAcik = true; denemeler = 0; Yenile(); }
        else if (hal == 4 || hal == 5)
        {
            var e = konuklar.FirstOrDefault(k => k.Bag == b);
            if (e != null) { e.Bag = 0; e.Kopma = DateTime.UtcNow; }      // yerini 2 dakika koru, geri gelebilir
            Kapat(b);
            if (b == sunucuyaBag) { sunucuyaBag = 0; yolAcik = false; denemeler++; tekrar = DateTime.UtcNow.AddSeconds(1); }
        }
    }

    void Kuruldu(bool ok, ulong l)
    {
        if (!ok) { yazi = Dil.Iki("Oda açılamadı. Steam çevrimdışı olabilir.", "Could not create the room. Steam may be offline."); return; }
        lobi = l; sahip = true; sahipId = ben; Dinle();
        Kayit.Yaz("oda kuruldu"); Yaz("s4o", "1"); Yaz("surum", Uyum); Yaz("ek", ek ? "1" : "0"); Yaz("hazir", "0");
        yazi = ""; UyeleriOku(); Yenile();
    }

    void Girildi(bool ok, ulong l, int cevap)
    {
        if (sahip && l == lobi) return;     // kendi odamiz
        Kayit.Yaz("odaya giris cevabi=" + cevap);
        if (!ok)
        {
            yazi = cevap == 3 ? Dil.Iki("Bu odaya yalnızca oda sahibinin arkadaşları girebilir. Onu Steam'de ekle ya da davet iste.", "Only the host's friends can join this room. Add the host on Steam or ask for an invite.")
                 : cevap == 4 ? Dil.Iki("Oda dolu.", "The room is full.")
                 : cevap == 2 ? Dil.Iki("Bu oda kapanmış.", "This room has closed.")
                 : Dil.Iki("Odaya girilemedi (Steam kodu " + cevap + "). Biraz sonra tekrar dene.", "Could not join the room (Steam code " + cevap + "). Try again in a moment.");
            return;
        }
        lobi = l; sahip = false;
        sahipId = Api.SteamAPI_ISteamMatchmaking_GetLobbyOwner(lobiler, l);
        if (Oku(l, "s4o") != "1") { Ayril_(); yazi = Dil.Iki("Bu bir SWAT 4 odası değil.", "This is not a SWAT 4 room."); return; }
        if (Oku(l, "surum") != Uyum) { Ayril_(); yazi = Dil.Iki("Oda sahibiyle sürümünüz farklı. İkiniz de programı kapatıp açın, kendini günceller.", "You and the host have different versions. Both of you: close and reopen this program, it updates itself."); return; }
        ek = Oku(l, "ek") == "1";
        yerelPort = KatilanPort;
        try { SoketAc(); }
        catch (SocketException) { Ayril_(); yazi = Dil.Iki("Bilgisayarında açık kalmış bir SWAT 4 var. Kapatıp tekrar dene.", "SWAT 4 is still running on this PC. Close it and try again."); return; }
        yazi = ""; UyeleriOku(); Yenile();
    }

    void SoketAc() { oyuncuSoket = YeniSoket(new IPEndPoint(IPAddress.Loopback, yerelPort)); oyunUcu = null; }

    static Socket YeniSoket(IPEndPoint uc)
    {
        var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        s.IOControl(-1744830452, new byte[4], null);    // SIO_UDP_CONNRESET kapali
        s.ReceiveBufferSize = s.SendBufferSize = 1 << 20; s.Blocking = false;
        try { s.Bind(uc); } catch { s.Close(); throw; }
        return s;
    }

    // Hareketi iki taraf da hesapliyor; oynanis degisince (1.x) surumler karisirsa oyuncular geri ziplar.
    static readonly string Uyum = Guncelle.Surum.ToString(2);
    void Yaz(string k, string v) { Api.SteamAPI_ISteamMatchmaking_SetLobbyData(lobiler, lobi, Api.Z(k), Api.Z(v)); }
    string Oku(ulong l, string k) { return Api.Metin(Api.SteamAPI_ISteamMatchmaking_GetLobbyData(lobiler, l, Api.Z(k))); }

    void UyeleriOku()
    {
        if (lobi == 0) return;
        int n = Api.SteamAPI_ISteamMatchmaking_GetNumLobbyMembers(lobiler, lobi);
        if (n == 0) return;     // Steam bir an koptu; eldeki liste gecerli
        uyeler.Clear();
        for (int i = 0; i < n; i++) uyeler.Add(Api.SteamAPI_ISteamMatchmaking_GetLobbyMemberByIndex(lobiler, lobi, i));
        if (uyeler.Contains(sahipId)) sahipYok = DateTime.MinValue; else if (sahipYok == DateTime.MinValue) sahipYok = DateTime.UtcNow;
    }

    // Lobiden bir an dusen ya da baglantisi kopan hemen atilmaz: oyun baglantisi surebilir, geri donebilir.
    void Temizle()
    {
        var simdi = DateTime.UtcNow;
        if ((simdi - sonKayit).TotalSeconds > 60 && (sunucuyaBag != 0 || konuklar.Count > 0))
        {
            sonKayit = simdi;
            Kayit.Yaz("gecikme " + (sunucuyaBag != 0 ? "sahip=" + Gecikme(sunucuyaBag) + " " : "") + string.Join(" ", konuklar.Select(k => Ad(k.Kim, false) + "=" + Gecikme(k.Bag))));
        }
        foreach (var k in konuklar.ToList())
        {
            if (lobi == 0 || uyeler.Contains(k.Kim)) k.Yok = DateTime.MinValue; else if (k.Yok == DateTime.MinValue) k.Yok = simdi;
            if ((k.Yok != DateTime.MinValue && (simdi - k.Yok).TotalSeconds > 30) || (k.Bag == 0 && (simdi - k.Kopma).TotalSeconds > 120)) KonukSil(k);
        }
        if (lobi != 0 && !sahip && !yolAcik && sahipYok != DateTime.MinValue && (simdi - sahipYok).TotalSeconds > 5) { Ayril_(); yazi = Dil.Iki("Oda sahibi odayı kapattı.", "The host closed the room."); }
    }

    void KonukSil(Konuk k) { if (k.Soket != null) k.Soket.Close(); if (k.Bag != 0) Kapat(k.Bag); konuklar.Remove(k); }

    void Ayril_()
    {
        foreach (var k in konuklar.ToList()) KonukSil(k);
        if (oyuncuSoket != null) { oyuncuSoket.Close(); oyuncuSoket = null; oyunUcu = null; }
        if (sunucuyaBag != 0) { Kapat(sunucuyaBag); sunucuyaBag = 0; }
        if (dinleyen != 0) { Api.SteamAPI_ISteamNetworkingSockets_CloseListenSocket(ag, dinleyen); dinleyen = 0; }
        if (lobi != 0) Api.SteamAPI_ISteamMatchmaking_LeaveLobby(lobiler, lobi);
        lobi = 0; sahip = false; sahipId = 0; uyeler.Clear(); adresler.Clear();
        yolAcik = false; denemeler = 0; sahipYok = DateTime.MinValue; tekrar = DateTime.MinValue;
    }

    public static bool SunucuAcik() { return IPGlobalProperties.GetIPGlobalProperties().GetActiveUdpListeners().Any(e => e.Port == Port); }

    // SteamNetConnectionRealTimeStatus_t: hal, gecikme (ms), ...
    int Gecikme(uint b)
    {
        var s = new byte[512];
        return b != 0 && Api.SteamAPI_ISteamNetworkingSockets_GetConnectionRealTimeStatus(ag, b, s, 0, IntPtr.Zero) == 1 && BitConverter.ToInt32(s, 0) == 3 ? BitConverter.ToInt32(s, 4) : -1;
    }

    Uye UyeYap(ulong u)
    {
        var r = new Uye { Ad = Ad(u, u == ben), Hal = "", Iyi = true };
        if (u == sahipId) r.Hal = Dil.Iki("Oda sahibi", "Host");
        else if (sahip || u == ben)
        {
            var k = sahip ? konuklar.FirstOrDefault(x => x.Kim == u) : null;
            int g = Gecikme(sahip ? (k == null ? 0 : k.Bag) : sunucuyaBag);
            r.Iyi = g >= 0; r.Hal = g >= 0 ? g + " ms" : Dil.Iki("Bağlanıyor", "Connecting");
        }
        return r;
    }

    void Yenile()
    {
        Temizle();
        var d = new Durum { Bagli = true, Ad = Ad(ben, true), OdaVar = lobi != 0, OdaSahibi = sahip, Ek = ek, Yazi = yazi, YolAcik = yolAcik, Deneme = denemeler };
        if (lobi != 0)
        {
            if (sahip) { d.SunucuHazir = SunucuAcik(); string h = d.SunucuHazir ? "1" : "0"; if (Oku(lobi, "hazir") != h) Yaz("hazir", h); }
            else d.SunucuHazir = Oku(lobi, "hazir") == "1";
            d.Sahip = Ad(sahipId, sahipId == ben);
            d.Uyeler = uyeler.OrderBy(u => u != sahipId).Select(UyeYap).ToList();
        }
        int n = Api.SteamAPI_ISteamFriends_GetFriendCount(ark, 4);
        for (int i = 0; i < n; i++)
        {
            ulong u = Api.SteamAPI_ISteamFriends_GetFriendByIndex(ark, i, 4);
            if (Api.SteamAPI_ISteamFriends_GetFriendPersonaState(ark, u) == 0) continue;
            if (!uyeler.Contains(u)) d.Cevrimici.Add(new Kisi { Id = u, Ad = Ad(u, false) });
            Api.OyunBilgi b;
            if (!Api.SteamAPI_ISteamFriends_GetFriendGamePlayed(ark, u, out b) || (b.oyun & 0xFFFFFF) != Uygulama || b.lobi == 0 || b.lobi == lobi) continue;
            if (Oku(b.lobi, "s4o") != "1") { Api.SteamAPI_ISteamMatchmaking_RequestLobbyData(lobiler, b.lobi); continue; }
            if (d.Odalar.All(o => o.Lobi != b.lobi)) d.Odalar.Add(new Oda { Lobi = b.lobi, Ad = Ad(u, false), Ek = Oku(b.lobi, "ek") == "1" });
        }
        d.Cevrimici = d.Cevrimici.OrderBy(k => k.Ad, StringComparer.CurrentCultureIgnoreCase).ToList();
        durum = d;
    }

    string Ad(ulong u, bool kendim)
    {
        return Api.Metin(kendim ? Api.SteamAPI_ISteamFriends_GetPersonaName(ark) : Api.SteamAPI_ISteamFriends_GetFriendPersonaName(ark, u));
    }

    // ---- Paket tasima ----
    void Tasi()
    {
        if (oyuncuSoket != null && sunucuyaBag == 0 && DateTime.UtcNow >= tekrar)
            sunucuyaBag = Api.SteamAPI_ISteamNetworkingSockets_ConnectP2P(ag, Api.Kimlik(sahipId), 0, 0, IntPtr.Zero);
        var okunacak = konuklar.Where(k => k.Soket != null).Select(k => k.Soket).ToList();
        if (oyuncuSoket != null) okunacak.Add(oyuncuSoket);
        if (okunacak.Count == 0) Thread.Sleep(konuklar.Count > 0 ? 1 : 10); else Socket.Select(okunacak, null, null, 1000);
        foreach (var s in okunacak)
        {
            bool oyuncu = s == oyuncuSoket;
            var konuk = oyuncu ? null : konuklar.First(k => k.Soket == s);
            uint hedef = oyuncu ? sunucuyaBag : konuk.Bag;
            for (int i = 0; i < 64; i++)
            {
                EndPoint uc = new IPEndPoint(IPAddress.Any, 0); int n; long no;
                try { if (s.Available == 0) break; n = s.ReceiveFrom(tampon, Bas, tampon.Length - Bas, SocketFlags.None, ref uc); } catch (SocketException) { break; }
                if (oyuncu && !uc.Equals(oyunUcu))
                {
                    // Oyun yeni bir kapidan konusuyor (yeniden acildi ya da harita degisti): yeni oturum.
                    oyunUcu = uc; oturum = Math.Max(oturum + 1, (uint)(DateTime.UtcNow - new DateTime(2020, 1, 1)).TotalSeconds);
                    Kayit.Yaz("oyun oturumu " + oturum);
                }
                if (hedef == 0) continue;
                BitConverter.GetBytes(oyuncu ? oturum : konuk.Oturum).CopyTo(tampon, 0);
                Api.SteamAPI_ISteamNetworkingSockets_SendMessageToConnection(ag, hedef, tampon, (uint)(n + Bas), Gonderim, out no);
                Giden++;
            }
        }
        foreach (var k in konuklar) if (k.Bag != 0) Al(k.Bag, k);
        if (sunucuyaBag != 0) Al(sunucuyaBag, null);
    }

    void Al(uint bag, Konuk k)
    {
        int n = Api.SteamAPI_ISteamNetworkingSockets_ReceiveMessagesOnConnection(ag, bag, gelenler, gelenler.Length);
        for (int i = 0; i < n; i++)
        {
            int boy = Marshal.ReadInt32(gelenler[i], 8);
            if (boy > Bas && boy <= tampon.Length) Marshal.Copy(Marshal.ReadIntPtr(gelenler[i]), tampon, 0, boy); else boy = 0;
            Api.SteamAPI_SteamNetworkingMessage_t_Release(gelenler[i]);
            if (boy == 0) continue;
            uint o = BitConverter.ToUInt32(tampon, 0);
            Socket s = oyuncuSoket; EndPoint uc = oyunUcu;
            if (k == null) { if (o != oturum || uc == null) continue; }     // onceki oturumdan kalan paket
            else
            {
                if (k.Soket == null || (o != k.Oturum && (k.Taze || o > k.Oturum)))
                {
                    if (k.Soket != null) k.Soket.Close();
                    k.Soket = YeniSoket(new IPEndPoint(new IPAddress(new byte[] { 127, 0, 0, (byte)k.Adres }), 0)); k.Oturum = o;
                    Kayit.Yaz(Ad(k.Kim, false) + " oyuna baglaniyor, adres ." + k.Adres);
                }
                k.Taze = false;
                if (o != k.Oturum) continue;
                s = k.Soket; uc = new IPEndPoint(IPAddress.Loopback, Port);
            }
            Gelen++;
            try { s.SendTo(tampon, Bas, boy - Bas, SocketFlags.None, uc); } catch (SocketException) { }   // UDP'de kayip normal
        }
    }
    readonly IntPtr[] gelenler = new IntPtr[64];
}


// Baglanti sorunlarini anlamak icin: %LOCALAPPDATA%\SWAT4Online\baglanti.log. Bilgisayarda kalir.
static class Kayit
{
    static readonly object kilit = new object();
    public static void Yaz(string s)
    {
        try
        {
            string yol = Path.Combine(Yama.Veri, "baglanti.log");
            lock (kilit)
            {
                if (File.Exists(yol) && new FileInfo(yol).Length > 500000) File.Delete(yol);
                File.AppendAllText(yol, DateTime.Now.ToString("dd.MM HH:mm:ss.fff ") + s + "\r\n");
            }
        }
        catch (Exception) { }
    }
}
