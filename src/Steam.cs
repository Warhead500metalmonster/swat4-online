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

static class Api
{
    const string D = "steam_api64";
    const CallingConvention C = CallingConvention.Cdecl;
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] public static extern IntPtr LoadLibraryW(string y);
    [DllImport("winmm.dll")] public static extern uint timeBeginPeriod(uint ms);
    [DllImport(D, CallingConvention = C)] public static extern int SteamAPI_InitFlat(byte[] hata);
    [DllImport(D, CallingConvention = C)] public static extern void SteamAPI_Shutdown();
    [DllImport(D, CallingConvention = C)] public static extern int SteamAPI_GetHSteamPipe();
    [DllImport(D, CallingConvention = C)] public static extern void SteamAPI_ManualDispatch_Init();
    [DllImport(D, CallingConvention = C)] public static extern void SteamAPI_ManualDispatch_RunFrame(int p);
    [DllImport(D, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SteamAPI_ManualDispatch_GetNextCallback(int p, out Mesaj m);
    [DllImport(D, CallingConvention = C)] public static extern void SteamAPI_ManualDispatch_FreeLastCallback(int p);
    [DllImport(D, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SteamAPI_ManualDispatch_GetAPICallResult(int p, ulong c, byte[] b, int n, int tur, [MarshalAs(UnmanagedType.I1)] out bool hata);
    [DllImport(D, CallingConvention = C)] public static extern IntPtr SteamAPI_SteamFriends_v018();
    [DllImport(D, CallingConvention = C)] public static extern IntPtr SteamAPI_SteamMatchmaking_v009();
    [DllImport(D, CallingConvention = C)] public static extern IntPtr SteamAPI_SteamNetworkingSockets_SteamAPI_v013();
    [DllImport(D, CallingConvention = C)] public static extern IntPtr SteamAPI_SteamNetworkingUtils_SteamAPI_v004();
    [DllImport(D, CallingConvention = C)] public static extern IntPtr SteamAPI_SteamUser_v023();
    [DllImport(D, CallingConvention = C)] public static extern void SteamAPI_ISteamNetworkingUtils_InitRelayNetworkAccess(IntPtr s);
    [DllImport(D, CallingConvention = C)] public static extern ulong SteamAPI_ISteamUser_GetSteamID(IntPtr s);
    [DllImport(D, CallingConvention = C)] public static extern IntPtr SteamAPI_ISteamFriends_GetPersonaName(IntPtr s);
    [DllImport(D, CallingConvention = C)] public static extern int SteamAPI_ISteamFriends_GetFriendCount(IntPtr s, int f);
    [DllImport(D, CallingConvention = C)] public static extern ulong SteamAPI_ISteamFriends_GetFriendByIndex(IntPtr s, int i, int f);
    [DllImport(D, CallingConvention = C)] public static extern int SteamAPI_ISteamFriends_GetFriendPersonaState(IntPtr s, ulong u);
    [DllImport(D, CallingConvention = C)] public static extern IntPtr SteamAPI_ISteamFriends_GetFriendPersonaName(IntPtr s, ulong u);
    [DllImport(D, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SteamAPI_ISteamFriends_GetFriendGamePlayed(IntPtr s, ulong u, out OyunBilgi b);
    [DllImport(D, CallingConvention = C)] public static extern ulong SteamAPI_ISteamMatchmaking_CreateLobby(IntPtr s, int tur, int en);
    [DllImport(D, CallingConvention = C)] public static extern ulong SteamAPI_ISteamMatchmaking_JoinLobby(IntPtr s, ulong l);
    [DllImport(D, CallingConvention = C)] public static extern void SteamAPI_ISteamMatchmaking_LeaveLobby(IntPtr s, ulong l);
    [DllImport(D, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SteamAPI_ISteamMatchmaking_InviteUserToLobby(IntPtr s, ulong l, ulong u);
    [DllImport(D, CallingConvention = C)] public static extern int SteamAPI_ISteamMatchmaking_GetNumLobbyMembers(IntPtr s, ulong l);
    [DllImport(D, CallingConvention = C)] public static extern ulong SteamAPI_ISteamMatchmaking_GetLobbyMemberByIndex(IntPtr s, ulong l, int i);
    [DllImport(D, CallingConvention = C)] public static extern ulong SteamAPI_ISteamMatchmaking_GetLobbyOwner(IntPtr s, ulong l);
    [DllImport(D, CallingConvention = C)] public static extern IntPtr SteamAPI_ISteamMatchmaking_GetLobbyData(IntPtr s, ulong l, byte[] k);
    [DllImport(D, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SteamAPI_ISteamMatchmaking_SetLobbyData(IntPtr s, ulong l, byte[] k, byte[] v);
    [DllImport(D, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SteamAPI_ISteamMatchmaking_RequestLobbyData(IntPtr s, ulong l);
    [DllImport(D, CallingConvention = C)] public static extern uint SteamAPI_ISteamNetworkingSockets_CreateListenSocketP2P(IntPtr s, int port, int n, IntPtr ayar);
    [DllImport(D, CallingConvention = C)] public static extern uint SteamAPI_ISteamNetworkingSockets_ConnectP2P(IntPtr s, byte[] kim, int port, int n, IntPtr ayar);
    [DllImport(D, CallingConvention = C)] public static extern int SteamAPI_ISteamNetworkingSockets_AcceptConnection(IntPtr s, uint b);
    [DllImport(D, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SteamAPI_ISteamNetworkingSockets_CloseConnection(IntPtr s, uint b, int neden, byte[] not, [MarshalAs(UnmanagedType.I1)] bool bekle);
    [DllImport(D, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SteamAPI_ISteamNetworkingSockets_CloseListenSocket(IntPtr s, uint d);
    [DllImport(D, CallingConvention = C)] public static extern int SteamAPI_ISteamNetworkingSockets_SendMessageToConnection(IntPtr s, uint b, byte[] v, uint n, int bayrak, out long no);
    [DllImport(D, CallingConvention = C)] public static extern int SteamAPI_ISteamNetworkingSockets_ReceiveMessagesOnConnection(IntPtr s, uint b, [Out] IntPtr[] m, int en);
    [DllImport(D, CallingConvention = C)] public static extern void SteamAPI_SteamNetworkingMessage_t_Release(IntPtr m);

    [StructLayout(LayoutKind.Sequential)] public struct Mesaj { public int kullanici, tur; public IntPtr veri; public int boy; }
    [StructLayout(LayoutKind.Sequential)] public struct OyunBilgi { public ulong oyun; public uint ip; public ushort port, sorgu; public ulong lobi; }

    public static string Metin(IntPtr p)
    {
        if (p == IntPtr.Zero) return "";
        int n = 0; while (Marshal.ReadByte(p, n) != 0) n++;
        var b = new byte[n]; Marshal.Copy(p, b, 0, n); return Encoding.UTF8.GetString(b);
    }
    public static byte[] Z(string s) { return Encoding.UTF8.GetBytes(s + "\0"); }
    public static byte[] Kimlik(ulong id)   // SteamNetworkingIdentity: tur=16 (SteamID), boy=8
    {
        var b = new byte[136]; b[0] = 16; b[4] = 8;
        BitConverter.GetBytes(id).CopyTo(b, 8); return b;
    }
}

class Oda { public ulong Lobi; public string Ad; public bool Ek; }
class Kisi { public ulong Id; public string Ad; }

class Durum
{
    public bool Bagli, OdaSahibi, OdaVar, SunucuHazir;
    public string Ad = "", Yazi = Dil.Iki("Steam'e bağlanılıyor...", "Connecting to Steam..."), Sahip = "";
    public bool Ek = true;
    public List<Oda> Odalar = new List<Oda>();
    public List<Kisi> Cevrimici = new List<Kisi>();
    public List<string> Uyeler = new List<string>();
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
    int yerelPort = Port;

    Socket oyuncuSoket; EndPoint oyunUcu;                               // katilan taraf
    uint sunucuyaBag; DateTime tekrar;
    class Konuk { public ulong Kim; public uint Bag; public Socket Soket; public int Adres; }
    readonly List<Konuk> konuklar = new List<Konuk>();                  // oda sahibi
    uint dinleyen;
    readonly HashSet<ulong> uyeler = new HashSet<ulong>();
    readonly byte[] tampon = new byte[65536];
    public long Giden, Gelen;

    public void Basla() { is_ = new Thread(Dongu) { IsBackground = true }; is_.Start(); }
    public void Bitir() { dur = true; if (is_ != null) is_.Join(2000); }
    public void OdaKur(bool ekPaket) { isler.Enqueue(() => { Ayril_(); ek = ekPaket; yazi = Dil.Iki("Oda açılıyor...", "Creating the room..."); Api.SteamAPI_ISteamMatchmaking_CreateLobby(lobiler, 1, 16); }); }
    public void Katil(ulong l) { isler.Enqueue(() => { Ayril_(); yazi = Dil.Iki("Odaya giriliyor...", "Joining the room..."); Api.SteamAPI_ISteamMatchmaking_JoinLobby(lobiler, l); }); }
    public void Ayril() { isler.Enqueue(() => { Ayril_(); yazi = ""; }); }
    public void Davet(ulong u) { isler.Enqueue(() => { if (lobi != 0) Api.SteamAPI_ISteamMatchmaking_InviteUserToLobby(lobiler, lobi, u); }); }
    // Tek bilgisayarda deneme: hem sunucu hem oyuncu bu islem, trafik Steam uzerinden kendine doner.
    public void Deneme(int port) { isler.Enqueue(() => { Ayril_(); sahip = true; uyeler.Add(ben); lobi = 0; sahipId = ben; yerelPort = port; Dinle(); SoketAc(); }); }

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
        Api.SteamAPI_ISteamNetworkingUtils_InitRelayNetworkAccess(Api.SteamAPI_SteamNetworkingUtils_SteamAPI_v004());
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
                    else if (tur == 504) Girildi(ok && BitConverter.ToInt32(s, 16) == 1, ok ? BitConverter.ToUInt64(s, 0) : 0);
                }
                else if (m.tur == 333) { var d = DavetGeldi; if (d != null) d(BitConverter.ToUInt64(b, 0)); }
                else if (m.tur == 506) UyeleriOku();
                else if (m.tur == 1221)     // SteamNetConnectionStatusChangedCallback_t
                    BagDegisti(BitConverter.ToUInt32(b, 0), BitConverter.ToUInt64(b, 16), BitConverter.ToUInt32(b, 152) != 0, BitConverter.ToInt32(b, 184));
            }
            finally { Api.SteamAPI_ManualDispatch_FreeLastCallback(boru); }
        }
    }

    void Dinle() { dinleyen = Api.SteamAPI_ISteamNetworkingSockets_CreateListenSocketP2P(ag, 0, 0, IntPtr.Zero); }
    void Kapat(uint b) { Api.SteamAPI_ISteamNetworkingSockets_CloseConnection(ag, b, 0, null, false); }

    void BagDegisti(uint b, ulong kim, bool gelen, int hal)   // 1 baglaniyor, 3 bagli, 4-5 koptu
    {
        if (gelen && hal == 1)
        {
            UyeleriOku();
            if (!sahip || !uyeler.Contains(kim)) { Kapat(b); return; }     // yalnizca odadakiler
            foreach (var e in konuklar.Where(k => k.Kim == kim).ToList()) KonukSil(e);
            // Her oyuncu ayri 127.0.0.x adresinden gorunur; yoksa oyunun IP basina baglanti siniri devreye girer.
            int a = 2; while (konuklar.Any(k => k.Adres == a)) a++;
            var s = YeniSoket(new IPEndPoint(new IPAddress(new byte[] { 127, 0, 0, (byte)a }), 0));
            konuklar.Add(new Konuk { Kim = kim, Bag = b, Soket = s, Adres = a });
            Api.SteamAPI_ISteamNetworkingSockets_AcceptConnection(ag, b);
        }
        else if (hal == 4 || hal == 5)
        {
            var e = konuklar.FirstOrDefault(k => k.Bag == b);
            if (e != null) KonukSil(e);
            else { Kapat(b); if (b == sunucuyaBag) { sunucuyaBag = 0; tekrar = DateTime.UtcNow.AddSeconds(2); } }
        }
    }

    void Kuruldu(bool ok, ulong l)
    {
        if (!ok) { yazi = Dil.Iki("Oda açılamadı. Steam çevrimdışı olabilir.", "Could not create the room. Steam may be offline."); return; }
        lobi = l; sahip = true; sahipId = ben; Dinle();
        Yaz("s4o", "1"); Yaz("surum", Uyum); Yaz("ek", ek ? "1" : "0"); Yaz("hazir", "0");
        yazi = ""; UyeleriOku(); Yenile();
    }

    void Girildi(bool ok, ulong l)
    {
        if (sahip && l == lobi) return;     // kendi odamiz
        if (!ok) { yazi = Dil.Iki("Odaya girilemedi (kapanmış ya da dolu olabilir).", "Could not join the room (it may be closed or full)."); return; }
        lobi = l; sahip = false;
        sahipId = Api.SteamAPI_ISteamMatchmaking_GetLobbyOwner(lobiler, l);
        if (Oku(l, "s4o") != "1") { Ayril_(); yazi = Dil.Iki("Bu bir SWAT 4 odası değil.", "This is not a SWAT 4 room."); return; }
        if (Oku(l, "surum") != Uyum) { Ayril_(); yazi = Dil.Iki("Oda sahibiyle sürümünüz farklı. İkiniz de programı kapatıp açın, kendini günceller.", "You and the host have different versions. Both of you: close and reopen this program, it updates itself."); return; }
        ek = Oku(l, "ek") == "1";
        yerelPort = Port;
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
        uyeler.Clear();
        int n = Api.SteamAPI_ISteamMatchmaking_GetNumLobbyMembers(lobiler, lobi);
        for (int i = 0; i < n; i++) uyeler.Add(Api.SteamAPI_ISteamMatchmaking_GetLobbyMemberByIndex(lobiler, lobi, i));
        foreach (var k in konuklar.Where(x => !uyeler.Contains(x.Kim)).ToList()) KonukSil(k);
        if (!sahip && !uyeler.Contains(sahipId)) { Ayril_(); yazi = Dil.Iki("Oda sahibi odayı kapattı.", "The host closed the room."); }
    }

    void KonukSil(Konuk k) { k.Soket.Close(); Kapat(k.Bag); konuklar.Remove(k); }

    void Ayril_()
    {
        foreach (var k in konuklar.ToList()) KonukSil(k);
        if (oyuncuSoket != null) { oyuncuSoket.Close(); oyuncuSoket = null; }
        if (sunucuyaBag != 0) { Kapat(sunucuyaBag); sunucuyaBag = 0; }
        if (dinleyen != 0) { Api.SteamAPI_ISteamNetworkingSockets_CloseListenSocket(ag, dinleyen); dinleyen = 0; }
        if (lobi != 0) Api.SteamAPI_ISteamMatchmaking_LeaveLobby(lobiler, lobi);
        lobi = 0; sahip = false; sahipId = 0; uyeler.Clear();
    }

    public static bool SunucuAcik() { return IPGlobalProperties.GetIPGlobalProperties().GetActiveUdpListeners().Any(e => e.Port == Port); }

    void Yenile()
    {
        var d = new Durum { Bagli = true, Ad = Ad(ben, true), OdaVar = lobi != 0, OdaSahibi = sahip, Ek = ek, Yazi = yazi };
        if (lobi != 0)
        {
            if (sahip) { d.SunucuHazir = SunucuAcik(); string h = d.SunucuHazir ? "1" : "0"; if (Oku(lobi, "hazir") != h) Yaz("hazir", h); }
            else d.SunucuHazir = Oku(lobi, "hazir") == "1";
            d.Sahip = Ad(sahipId, sahipId == ben);
            d.Uyeler = uyeler.Select(u => Ad(u, u == ben)).ToList();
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
        var okunacak = konuklar.Select(k => k.Soket).ToList();
        if (oyuncuSoket != null) okunacak.Add(oyuncuSoket);
        if (okunacak.Count == 0) { Thread.Sleep(10); return; }
        Socket.Select(okunacak, null, null, 1000);
        foreach (var s in okunacak)
        {
            bool oyuncu = s == oyuncuSoket;
            uint hedef = oyuncu ? sunucuyaBag : konuklar.First(k => k.Soket == s).Bag;
            for (int i = 0; i < 64; i++)
            {
                EndPoint uc = new IPEndPoint(IPAddress.Any, 0); int n; long no;
                try { if (s.Available == 0) break; n = s.ReceiveFrom(tampon, ref uc); } catch (SocketException) { break; }
                if (oyuncu)
                {
                    // Oyun yeniden acildi: ayni baglantidan gidersek sunucu onu eski (kopmus) oyuncu sanir. Yeni baglanti kur.
                    if (oyunUcu != null && !oyunUcu.Equals(uc) && sunucuyaBag != 0) { Kapat(sunucuyaBag); sunucuyaBag = hedef = 0; }
                    oyunUcu = uc;
                }
                if (hedef != 0) Api.SteamAPI_ISteamNetworkingSockets_SendMessageToConnection(ag, hedef, tampon, (uint)n, Gonderim, out no);
                Giden++;
            }
        }
        foreach (var k in konuklar) Al(k.Bag, k.Soket, new IPEndPoint(IPAddress.Loopback, Port));
        if (sunucuyaBag != 0) Al(sunucuyaBag, oyuncuSoket, oyunUcu);
    }

    void Al(uint bag, Socket s, EndPoint uc)
    {
        int n = Api.SteamAPI_ISteamNetworkingSockets_ReceiveMessagesOnConnection(ag, bag, gelenler, gelenler.Length);
        for (int i = 0; i < n; i++)
        {
            int boy = Marshal.ReadInt32(gelenler[i], 8);
            if (boy > 0 && boy <= tampon.Length) Marshal.Copy(Marshal.ReadIntPtr(gelenler[i]), tampon, 0, boy); else boy = 0;
            Api.SteamAPI_SteamNetworkingMessage_t_Release(gelenler[i]);
            if (boy == 0 || uc == null) continue;
            Gelen++;
            try { s.SendTo(tampon, boy, SocketFlags.None, uc); } catch (SocketException) { }   // UDP'de kayip normal
        }
    }
    readonly IntPtr[] gelenler = new IntPtr[64];
}
