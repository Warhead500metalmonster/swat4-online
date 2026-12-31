// Turkce ve Ingilizce. Yazilar kullanildiklari yerde yan yana durur: Dil.Y("Türkçe", "English").
using System;
using System.Globalization;
using System.IO;

static class Dil
{
    static string Dosya { get { return Path.Combine(Yama.Veri, "dil.txt"); } }
    public static bool Tr = Bul();

    // Secim yoksa: Windows'un dili ya da bolgesi Turkce ise Turkce, yoksa Ingilizce.
    static bool Bul()
    {
        try { if (File.Exists(Dosya)) return File.ReadAllText(Dosya).Trim() == "tr"; } catch (Exception) { }
        return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr" || CultureInfo.CurrentCulture.TwoLetterISOLanguageName == "tr";
    }
    public static void Sec(bool tr)
    {
        Tr = tr;
        try { Directory.CreateDirectory(Yama.Veri); File.WriteAllText(Dosya, tr ? "tr" : "en"); } catch (Exception) { }     // yazilamazsa yalnizca bu acilista gecerli
    }
    public static string Y(string tr, string en) { return Tr ? tr : en; }

    // Ekranda kalan durum yazilari iki dilde birden saklanir; dil degisince onlar da degissin.
    public static string Iki(string tr, string en) { return tr + "\u0001" + en; }
    public static string Coz(string s) { int i = s.IndexOf('\u0001'); return i < 0 ? s : Tr ? s.Substring(0, i) : s.Substring(i + 1); }
}
