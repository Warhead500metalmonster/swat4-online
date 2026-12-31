// Oyunun yanina konan kopru: cercevesiz pencere, kenar yumusatma, egilirken yurume ve donme, oyuncular birbirine takilmaz.
// Alt+Tab aninda calisir, ekran modu degismez. Cok yuksek Hz'de kare hizini 144'un altina boler.
typedef unsigned int U; typedef int B; typedef void *P; typedef long H;
#define W __stdcall
#define I __declspec(dllimport)
typedef struct { long l, t, r, b; } RECT;
typedef struct { U boy; RECT ekran, is; U bayrak; } MONITORINFO;
typedef struct { U w, h, fmt, adet, ms, msk, takas; P pencere; B pencereli, derin; U dfmt, bayrak, hz, aralik; } PP;
I P W LoadLibraryW(const unsigned short *); I P W GetProcAddress(P, const char *); I U W GetSystemDirectoryW(unsigned short *, U); I U W GetModuleFileNameW(P, unsigned short *, U);
I U W GetFileAttributesA(const char *); I B W FlushInstructionCache(P, P, U); I P W GetModuleHandleA(const char *); I B W GetModuleHandleExW(U, P, P *); I B W VirtualProtect(P, U, U, U *); I void W Sleep(U); I B W QueryPerformanceCounter(__int64 *); I B W QueryPerformanceFrequency(__int64 *);
I long W SendMessageW(P, U, U, long); I long W GetWindowLongW(P, int); I long W SetWindowLongW(P, int, long); I B W SetWindowPos(P, P, int, int, int, int, U);
I P W MonitorFromPoint(__int64, U); I P W GetForegroundWindow(void); I B W ClipCursor(const RECT *); I B W GetMonitorInfoW(P, MONITORINFO *); I B W GetWindowRect(P, RECT *); I P W SetCursor(P); I B W IsIconic(P); I B W ShowWindow(P, int); I long W DefWindowProcW(P, U, U, long); I long W CallWindowProcW(P, P, U, U, long);
I P W GetDC(P); I int W ReleaseDC(P, P); I int W GetDeviceCaps(P, int); I U W timeBeginPeriod(U); I void W DisableProcessWindowsGhosting(void);
int _fltused = 1;

static H (W *asilCreate)(P, U, U, P, U, PP *, P *);
static H (W *asilReset)(P, PP *);
static H (W *asilPresent)(P, P, P, P, P);
static P pencere; static B cercevesiz; static double adim, sonraki;

// IDirect3D9 tablosu ortaktir; nesneye kopyasi verilir. Bilinen 17 islevden uzundur: Windows 9Ex islevlerini de
// (22) ayni tablodan cagiriyor. Aygit tablosu ise aygita ozeldir ve calisirken degisir; o yerinde degistirilir.
static P tabloO[32];
static P *Kopyala(P nesne, P *kopya, int n)
{
    P *asil = *(P **)nesne; int i;
    if (asil == kopya) return 0;
    for (i = 0; i < n; i++) ((P volatile *)kopya)[i] = asil[i];
    *(P **)nesne = kopya;
    return asil;
}

static P asilProc; static B tasiyor, goruldu; static unsigned char basili[256];

// Oyun odagi kaybedince cercevesiz halden cikip cizmeyi birakiyor. Odak kaybini gizle, basili tuslari birak.
static long W Pencerem(P w, U m, U a, long b)
{
    U i;
    if (m == 0xBF21) { goruldu = 1; return 0; }     // Yerlestir'in yoklamasi
    // Oyun kendi imlecini ciziyor; pencerede Windows'unki de ustune biniyordu.
    if (m == 0x020 && cercevesiz && (b & 0xFFFF) == 1) { SetCursor(0); return 1; }
    if (tasiyor) return DefWindowProcW(w, m, a, b);     // bu boyut mesajlarini gorurse yeniden boyutlanip cokuyor
    if (m == 0x100 || m == 0x104) basili[a & 255] = 1;
    if (m == 0x101 || m == 0x105) basili[a & 255] = 0;
    if (m == 0x008 && cercevesiz)
    {
        for (i = 0; i < 256; i++) if (basili[i]) { basili[i] = 0; CallWindowProcW(asilProc, w, 0x101, i, (long)0xC0000001); }
        ClipCursor(0);
        return 0;
    }
    return CallWindowProcW(asilProc, w, m, a, b);
}

// Kendini kucultme istegini yok say (Win+D yine calisir); fareyi yalnizca ondeyken sinirla.
static B W Goster(P w, int k)
{
    if (cercevesiz && w == pencere && (k == 2 || k == 6 || k == 7 || k == 11)) return 1;
    return ShowWindow(w, k);
}
static B W Sinirla(const RECT *r) { return r && cercevesiz && GetForegroundWindow() != pencere ? 1 : ClipCursor(r); }

static P W Imlec(P c) { return SetCursor(cercevesiz ? 0 : c); }     // oyun her fare hareketinde oku geri aciyor

static B Ayni(const char *a, const char *b) { while (*a && *a == *b) a++, b++; return *a == *b; }
static void Degistir(const char *modul, const char *ad_, P yeni)
{
    char *m = GetModuleHandleA(modul); if (!m) return;
    U *d = (U *)(m + *(U *)(m + *(U *)(m + 60) + 128));      // ithal dizini
    for (; d[3]; d += 5)
    {
        U *ad = (U *)(m + d[0]), *yer = (U *)(m + d[4]), k;
        if (!d[0]) continue;
        for (; *ad; ad++, yer++)
            if (!(*ad >> 31) && Ayni(m + *ad + 2, ad_))
            { VirtualProtect(yer, 4, 4, &k); *yer = (U)yeni; VirtualProtect(yer, 4, k, &k); }
    }
}

static void Yerlestir(void)
{
    MONITORINFO m; RECT r;
    if (!pencere || IsIconic(pencere)) return;
    m.boy = sizeof m; if (!GetMonitorInfoW(MonitorFromPoint(0, 1), &m)) return;
    // Hep ana ekran; oynarken fare ikinci ekrana kacmaz.
    if (GetForegroundWindow() == pencere) { ClipCursor(&m.ekran); SetCursor(0); }
    // dinput8 de pencereye bizden sonra baglanabiliyor. Zincirde zaten varken yeniden baglanirsak iki islev birbirini sonsuza dek cagirir: cokme.
    goruldu = (P)GetWindowLongW(pencere, -4) == (P)Pencerem;
    if (!goruldu) SendMessageW(pencere, 0xBF21, 0, 0);
    if (!goruldu) asilProc = (P)SetWindowLongW(pencere, -4, (long)Pencerem);
    long s = GetWindowLongW(pencere, -16), y = (s & ~0x00CF0000L) | 0x80000000L;   // WS_OVERLAPPEDWINDOW -> WS_POPUP
    GetWindowRect(pencere, &r);
    if (s == y && r.l == m.ekran.l && r.t == m.ekran.t && r.r == m.ekran.r && r.b == m.ekran.b) return;
    tasiyor = 1;
    SetWindowLongW(pencere, -16, y);
    SetWindowPos(pencere, (P)-2, m.ekran.l, m.ekran.t, m.ekran.r - m.ekran.l, m.ekran.b - m.ekran.t, 0x0030);   // FRAMECHANGED|NOACTIVATE
    tasiyor = 0;
}

static void Hazirla(PP *p, PP *eski)
{
    *eski = *p; cercevesiz = !p->pencereli && GetFileAttributesA("tam-ekran.txt") == ~0u;     // dosyayi program koyar
    if (p->pencere) pencere = p->pencere;
    if (!cercevesiz) return;
    p->pencereli = 1; p->hz = 0;
    if (p->aralik != 0x80000000U) p->aralik = 1;        // pencerede yalnizca 1 ya da hemen
    P dc = GetDC(pencere); int hz = GetDeviceCaps(dc, 116); ReleaseDC(pencere, dc);
    __int64 f; QueryPerformanceFrequency(&f);
    int bol = (hz + 143) / 144;
    adim = hz > 1 && bol > 1 ? (double)f * bol / hz : 0;
    // Sinirlayici calisirken dikey esitleme de beklerse kare hizi duser. Pencerede yirtilmayi Windows zaten onler.
    if (adim > 0) p->aralik = 0x80000000U;
}

static void Bitir(PP *p, PP *eski) { p->pencereli = eski->pencereli; p->hz = eski->hz; p->aralik = eski->aralik; }

// ---- Kenar yumusatma (FXAA) ----
// Bitmis kareye uygulanir; oyunun kendi isiklarina dokunmaz. (Donanim MSAA'si denendi: parlama efektini bozuyor.)
#include "fxaa.h"
#define C(n, i, ...) ((H (W *)(P, ##__VA_ARGS__))(*(P **)(n))[i])
static P kareTex, kareYuz, durumBlok, golge; static int kareW, kareH; static B yumusatma = -1;

static void Birak(P *n) { if (*n) { ((U (W *)(P))(*(P **)*n)[2])(*n); *n = 0; } }
static void YumusatmaBirak(void) { Birak(&kareYuz); Birak(&kareTex); Birak(&durumBlok); }      // Reset'ten once bosaltilmali

static void Yumusat(P d)
{
    struct { U fmt, tur, kul, havuz, ms, msk, w, h; } b; struct { float x, y, z, w, u, v; } k[4]; P arka = 0, eskiHedef = 0; int i;
    if (yumusatma < 0) yumusatma = GetFileAttributesA("fxaa-kapali.txt") == ~0u;     // dosyayi program koyar
    if (!yumusatma || C(d, 18, U, U, U, P *)(d, 0, 0, 0, &arka) < 0) return;
    if (C(arka, 12, P)(arka, &b) < 0) goto son;
    if (!golge && C(d, 106, const U *, P *)(d, fxaa, &golge) < 0) { yumusatma = 0; goto son; }
    if (!kareTex)
    {
        kareW = b.w; kareH = b.h;
        if (C(d, 23, U, U, U, U, U, U, P *, P)(d, b.w, b.h, 1, 1, b.fmt, 0, &kareTex, 0) < 0 || C(kareTex, 18, U, P *)(kareTex, 0, &kareYuz) < 0
            || C(d, 59, U, P *)(d, 1, &durumBlok) < 0) { YumusatmaBirak(); yumusatma = 0; goto son; }
    }
    if (C(d, 34, P, P, P, P, U)(d, arka, 0, kareYuz, 0, 1) < 0) goto son;
    C(durumBlok, 4)(durumBlok);
    C(d, 38, U, P *)(d, 0, &eskiHedef); C(d, 37, U, P)(d, 0, arka);
    if (C(d, 41)(d) >= 0)
    {
        static const U rs[][2] = { { 7, 0 }, { 14, 0 }, { 15, 0 }, { 22, 1 }, { 27, 0 }, { 28, 0 }, { 52, 0 }, { 152, 0 }, { 168, 15 }, { 174, 0 }, { 194, 0 } };
        float c[4] = { 1.0f / kareW, 1.0f / kareH, 0, 0 };
        for (i = 0; i < 11; i++) C(d, 57, U, U)(d, rs[i][0], rs[i][1]);
        for (i = 1; i <= 7; i++) C(d, 69, U, U, U)(d, 0, i, i <= 3 ? 3 : i == 5 || i == 6 ? 2 : 0);
        C(d, 69, U, U, U)(d, 0, 11, 0);
        C(d, 65, U, P)(d, 0, kareTex); C(d, 92, P)(d, 0); C(d, 107, P)(d, golge); C(d, 109, U, const float *, U)(d, 0, c, 1); C(d, 89, U)(d, 0x104);
        for (i = 0; i < 4; i++) { k[i].u = (float)(i & 1); k[i].v = (float)(i >> 1); k[i].x = k[i].u * kareW - 0.5f; k[i].y = k[i].v * kareH - 0.5f; k[i].z = 0; k[i].w = 1; }
        C(d, 83, U, U, const void *, U)(d, 5, 2, k, sizeof k[0]);
        C(d, 42)(d);
    }
    if (eskiHedef) { C(d, 37, U, P)(d, 0, eskiHedef); Birak(&eskiHedef); }
    C(durumBlok, 5)(durumBlok);
son:
    Birak(&arka);
}

static H W Present(P d, P a, P b, P c, P e)
{
    Yumusat(d);
    if (cercevesiz)
    {
        Yerlestir();
        if (adim > 0)
        {
            __int64 s, f; QueryPerformanceFrequency(&f); QueryPerformanceCounter(&s);
            if ((double)s > sonraki + adim * 4) sonraki = (double)s;
            while ((double)s < sonraki) { if (sonraki - (double)s > (double)f * 0.002) Sleep(1); QueryPerformanceCounter(&s); }
            sonraki += adim;
        }
    }
    return asilPresent(d, a, b, c, e);
}

static H W Reset(P d, PP *p) { PP e; YumusatmaBirak(); Hazirla(p, &e); H s = asilReset(d, p); Bitir(p, &e); return s; }

static H W CreateDevice(P o, U ad, U tur, P odak, U dav, PP *p, P *cik)
{
    PP e; if (!pencere) pencere = odak;
    Hazirla(p, &e);
    H s = asilCreate(o, ad, tur, odak, dav, p, cik);
    Bitir(p, &e);
    if (s >= 0)
    {
        P *yer = *(P **)*cik; U k;
        VirtualProtect(yer + 16, 8, 0x40, &k);
        if (yer[16] != (P)Reset) { asilReset = (H (W *)(P, PP *))yer[16]; yer[16] = (P)Reset; }
        if (yer[17] != (P)Present) { asilPresent = (H (W *)(P, P, P, P, P))yer[17]; yer[17] = (P)Present; }
        VirtualProtect(yer + 16, 8, k, &k);
        // Oyun acilista dll'i yoklayip birakiyor; bu yuzden ancak gercek ekran kurulunca yerles ve bellekte kal.
        static P kendim;
        if (!kendim && GetModuleHandleExW(1 | 4, (P)Goster, &kendim)) 
        {
            Degistir("WinDrv.dll", "ShowWindow", (P)Goster); Degistir("Window.dll", "ShowWindow", (P)Goster);
            Degistir("WinDrv.dll", "SetCursor", (P)Imlec); Degistir("Window.dll", "SetCursor", (P)Imlec);
            Degistir("WinDrv.dll", "ClipCursor", (P)Sinirla); Degistir("Window.dll", "ClipCursor", (P)Sinirla);
        }
    }
    return s;
}

static P SistemDll(const char *ad)
{
    unsigned short y[300]; U n = GetSystemDirectoryW(y, 260);
    y[n++] = '\\'; do y[n++] = *ad; while (*ad++);
    return LoadLibraryW(y);
}

P W Kopru(U surum)
{
    static P (W *asil)(U);
    if (!asil)
    {
        P m = SistemDll("d3d9.dll"); if (!m) return 0;
        asil = (P (W *)(U))GetProcAddress(m, "Direct3DCreate9"); if (!asil) return 0;
        timeBeginPeriod(1);
        DisableProcessWindowsGhosting();    // yukleme 5 sn'yi asinca Windows "yanit vermiyor, kapat" demesin
    }
    P o = asil(surum);
    if (o && Kopyala(o, tabloO, 32))
    {
        asilCreate = (H (W *)(P, U, U, P, U, PP *, P *))tabloO[16];
        tabloO[16] = (P)CreateDevice;
    }
    return o;
}

// Ayni dosya oyun klasorune iki adla konur. Exe ddraw.dll'i acilista zorunlu yukler; o da yanindaki d3d9.dll'i
// herkesten once yukler. Yoksa NVIDIA/Discord katmani Windows'un d3d9'unu once yukleyince oyun bizi atliyor.
H W DDraw(P a, P b, P c)
{
    static H (W *asil)(P, P, P);
    if (!asil) asil = (H (W *)(P, P, P))GetProcAddress(SistemDll("ddraw.dll"), "DirectDrawCreate");
    return asil ? asil(a, b, c) : (H)0x80004005;
}

// ---- Oynanis ----
// Bellekte degistirilir: oyun dosyalari ayni kalir, sunucunun dosya denetimi bozulmaz.
// Hareketi hem oyuncu hem oda sahibi hesapliyor; ikisinde de bu surum olmali.
static P (__cdecl *nesneBul)(P, P, const unsigned short *, B);
static B (__thiscall *turu)(const void *, P);
static P sinifTuru, oyuncu;
static B (__thiscall *asilEngel)(const void *, const void *);

// AActor::IsBlockedBy: iki taraf da oyuncuysa engel yok. Duvar, supheli, rehine ayni.
static B __fastcall Engel(const void *bu, P bos, const void *diger)
{
    static U sayac;
    if (!oyuncu && !(sayac++ & 255)) oyuncu = nesneBul(sinifTuru, (P)-1, L"SwatPlayer", 1);
    if (oyuncu && bu && diger && turu(bu, oyuncu) && turu(diger, oyuncu)) return 0;
    return asilEngel(bu, diger);
}

// APawn::physWalking: hareketin her adimi. Egikken bakis acisi, egilmeye baslanan yone kilitliydi (sola 54, saga 77 derece);
// kilit yonu surekli bakilan yone tasinir. Yan taraf darsa oyun egilmeyi kendisi azaltiyor.
static void (__thiscall *asilYuru)(P, float, int);
static void __fastcall Yuru(unsigned char *bu, P bos, float sure, int tekrar_)
{
    if (bu[0x3E9] && *(P *)(bu + 0x398) && oyuncu && turu(bu, oyuncu)) *(int *)(bu + 0x3EC) = *(int *)(bu + 0x184);
    asilYuru(bu, sure, tekrar_);
}

static void Yama(unsigned char *yer, const unsigned char *yeni, int n)
{
    U k; int i;
    VirtualProtect(yer, n, 0x40, &k); for (i = 0; i < n; i++) ((volatile unsigned char *)yer)[i] = yeni[i]; VirtualProtect(yer, n, k, &k);
    FlushInstructionCache((P)-1, yer, n);
}

// Disari acilan isim bir "jmp" sicramasi; motorun kendisi de hep onun uzerinden cagiriyor.
static unsigned char *Hedef(unsigned char *s) { return s && *s == 0xE9 ? s + 5 + *(int *)(s + 1) : 0; }

static void Oynanis(void)
{
    static const unsigned char gec[] = { 0xEB }, bos[] = { 0x90, 0x90, 0x90, 0x90, 0x90, 0x90 };
    P motor = GetModuleHandleA("Engine.dll"), cekirdek = GetModuleHandleA("Core.dll"); if (!motor || !cekirdek) return;
    unsigned char *y = Hedef(GetProcAddress(motor, "?physWalking@APawn@@QAEXMH@Z"));
    int i;
    // mov al,[esi+LeanState]; test al,al; ... Basta hizi sifirliyor, sonra basamak ve zemin adimlarini atliyor.
    if (y) for (i = 0; i < 0xC00; i++)
    {
        unsigned char *p = y + i;
        if (p[0] != 0x8A || p[1] != 0x86 || *(U *)(p + 2) != 0x3E9 || p[6] != 0x84 || p[7] != 0xC0) continue;
        if (p[8] == 0x74 && p[9] == 0x0C) Yama(p + 8, gec, 1);
        else if (p[8] == 0x0F && p[9] == 0x85) Yama(p + 8, bos, 6);
    }
    unsigned char *s = (unsigned char *)GetProcAddress(motor, "?IsBlockedBy@AActor@@QBEHPBV1@@Z"), *asil = Hedef(s);
    nesneBul = (P (__cdecl *)(P, P, const unsigned short *, B))GetProcAddress(cekirdek, "?StaticFindObject@UObject@@SAPAV1@PAVUClass@@PAV1@PBGH@Z");
    turu = (B (__thiscall *)(const void *, P))GetProcAddress(cekirdek, "?IsA@UObject@@QBEHPAVUClass@@@Z");
    P (__cdecl *tur)(void) = (P (__cdecl *)(void))GetProcAddress(cekirdek, "?StaticClass@UClass@@SAPAV1@XZ");
    if (!asil || !nesneBul || !turu || !tur) return;
    sinifTuru = tur(); asilEngel = (B (__thiscall *)(const void *, const void *))asil;
    int fark = (int)((unsigned char *)Engel - s - 5); Yama(s + 1, (unsigned char *)&fark, 4);

    // Egilince carpisma silindiri 24'ten 68'e genisliyordu: kapidan gecilmez. mov al,[esi+LeanState]; test al,al; je; fld [ebp+8]
    s = (unsigned char *)GetProcAddress(motor, "?physWalking@APawn@@QAEXMH@Z");
    unsigned char *c = Hedef(GetProcAddress(motor, "?UpdateCollisionCylinder@APawn@@IAEX_N@Z"));
    if (!s || !y || !c) return;
    for (i = 0; i < 0x100; i++)
        if (*(U *)(c + i) == 0x03E9868A && *(U *)(c + i + 4) == 0xC0840000 && *(U *)(c + i + 8) == 0x45D90C74)
        {
            Yama(c + i + 8, gec, 1);
            asilYuru = (void (__thiscall *)(P, float, int))y; fark = (int)((unsigned char *)Yuru - s - 5); Yama(s + 1, (unsigned char *)&fark, 4);
            break;
        }
}

B W DllMain(P modul, U neden, P c)
{
    if (neden == 1)
    {
        unsigned short y[600]; U n = GetModuleFileNameW(modul, y, 580), i; const char *ad = "d3d9.dll";
        if (n < 9 || n >= 580 || (y[n - 9] | 32) != 'd') return 1;     // sonu "ddraw.dll" degilse
        for (i = n - 9; (y[i] = *ad); i++, ad++);
        LoadLibraryW(y);
        Oynanis();
    }
    return 1;
}
