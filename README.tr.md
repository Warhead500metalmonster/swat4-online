<p align="center">
  <img src="docs/banner.png" width="100%" alt="SWAT 4 Online: Steam arkadaşlarınla co-op">
</p>

<p align="center"><a href="README.md">English</a> &nbsp;·&nbsp; <b>Türkçe</b></p>

**SWAT 4'ü modern bilgisayarda, Steam arkadaşlarınla online oyna.** VPN yok, port açmak yok, IP yazmak yok. Tek küçük program oyunu ayarlar, odayı kurar, herkesi bağlar.

<p align="center"><a href="../../releases/latest"><b>⬇ Son sürümü indir</b></a></p>

> [!IMPORTANT]
> **Oyun içinde değil.** Herkesin kendi SWAT 4 Gold Edition'ı olmalı. GOG sürümü için yapıldı ve onunla denendi.

<p align="center"><img src="docs/program.tr.png" width="760" alt="SWAT 4 Online penceresi"></p>
<p align="center"><img src="docs/room.tr.png" width="760" alt="On kişilik oda ve herkesin bağlantısı"></p>

## Kurulum

1. SWAT 4'ü kur, Steam'i aç.
2. [Son sürümden](../../releases/latest) **SWAT4-Online.zip**'i indir, sağ tıkla, **Tümünü ayıkla** de.
3. **SWAT4-Online.exe**'ye çift tıkla. Mavi uyarı çıkarsa **Ek bilgi → Yine de çalıştır**. Program ücretli sertifikayla imzalı olmadığı için çıkıyor.

Oyunu kendisi bulur, bulamazsa klasörünü sorar.

Program **Türkçe ve İngilizce**. İngilizce açılır, sağ üstteki **TÜRKÇE** düğmesiyle değişir.

## Oynamak

**Oda kuran**
1. **ODA KUR**'a bas, haritayı seç, **ODAYI AÇ**'a bas. Oyun doğrudan co-op lobisinde açılır.
2. Herkes girince **START GAME**'e bas.

VIP ve diğer modlar için listenin en altındaki **Diğer modlar**'ı seç, sunucuyu oyunun içinden kur.

**Katılan**
1. Listeden arkadaşının odasını seç, **KATIL**'a bas.
2. Bekle. Oda hazır olunca oyun kendisi açılıp bağlanır.

Oyunu hep bu programdan aç. Oynarken programı kapatma, bağlantı onun üstünden gider. Odadaki herkeste mod olmalı.

## Neler yapıyor

- **Steam odaları.** Oyun trafiği Steam üzerinden gider, yalnızca odandakiler bağlanabilir. Listede kimin bağlı olduğunu ve gecikmesini görürsün, kısa internet kesintisi kimseyi oyundan atmaz. Steam'de "Spacewar" yazması normaldir, Valve'ın deneme uygulaması kullanılıyor.
- **Co-op'ta 10 kişi**, diğer modlarda 16. Stetchkov Syndicate ek paketi bunu kendisi destekliyor, odalar onunla açılır.
- **Gerçek geniş ekran.** Ekranının çözünürlüğü, kırpılmamış geniş görüş açısı.
- **2K ve 4K'da okunan yazılar.**
- **Çerçevesiz pencere.** Ana ekranda kalır, başka pencereye geçince küçülmez. Kapatılabilir.
- **Yumuşak kenarlar.** Tırtıklı kenarlar düzeltilir (FXAA). Kapatılabilir.
- **Eğilirken yürüme ve dönme.** Q ya da E basılıyken durmazsın, istediğin kadar dönersin, kapıya takılmazsın.
- **Ctrl ile çömelme.** C de çalışır. Ctrl'ye başka bir iş verdiysen dokunulmaz.
- **Oyuncular birbirine takılmaz.** Duvarlar, şüpheliler ve siviller aynı.
- **Doğrudan fare.** Oyunun küçük hareketleri yavaşlatması ve yumuşatması kapalı.
- **Kendini günceller.** Açılışta bu sayfadaki sürümlere bakar, dosyayı SHA-256 ile doğrular, oyun sırasında karışmaz.
- **Temiz kaldırılır.** Önce yedek alır, Ayarlardaki **MODU KALDIR** her şeyi geri koyar.

## Bilmen gerekenler

- Herkese açık sunucular değiştirilmiş dosyaları kabul etmez. Onlara girmeden önce modu kaldır.
- Proje yeni. Sorun olursa ekran görüntüsüyle [buraya yaz](../../issues).

---

## Yasal

- **Lisans.** Bu depodaki kod [MIT Lisansı](LICENSE) ile sunulur. Hiçbir garanti verilmez.
- **Bu lisansa dahil olmayanlar.** Burada hiç bulunmayan SWAT 4'ün kendisi ve yayınlanan programın içindeki, Valve'ın kendi şartlarına tabi `steam_api64.dll`. Penceredeki arka plan resmi (`src/arka.jpg`) de dahil değil, sahibine aittir.
- **Markalar.** Resmi olmayan hayran projesi. Irrational Games, Sierra, Activision, GOG veya Valve ile bağlantısı yoktur, onlar tarafından desteklenmez. SWAT 4 ve markaları sahiplerine aittir.
- **Gizlilik.** Analiz, reklam ve takip yoktur.
  - **Steam** odaları ve oyun trafiğini taşır. Arkadaşların Steam adını ve odanı görür, Valve'ın gizlilik politikası geçerlidir. Steam ayarlarına göre bağlantı doğrudan kurulabilir, o zaman diğer oyuncuların bilgisayarları IP adresini görebilir.
  - **GitHub**'a her açılışta son sürüm sorulur. Her site gibi IP adresini görür.
  - **Bilgisayarında** ayarlar ve değiştirilen dosyaların yedekleri `%LOCALAPPDATA%\SWAT4Online` ile oyunun klasöründe durur. Oyun yarım dakika donarsa sebebi bulmak için aynı yere `donma.dmp` yazılır. Aynı klasördeki `baglanti.log` bağlantı geçmişini arkadaşlarının Steam adlarıyla tutar. İkisi de hiçbir yere gönderilmez.
