// Acilista GitHub'daki son surume bakar; yenisi varsa indirir, SHA-256 ozetini dogrular, kendini degistirip yeniden acar.
// Internet yoksa ya da bir sey ters giderse sessizce eldeki surumle devam eder.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using System.Windows.Forms;

static class Guncelle
{
    const string Depo = "Warhead500metalmonster/swat4-online", Dosya = "SWAT4-Online.exe";
    public static readonly Version Surum = Assembly.GetExecutingAssembly().GetName().Version;
    public static string SurumYazisi { get { return Surum.ToString(3); } }

    class Yeni { public Version Surum; public string Adres, Ozet; }

    // true: yeni surum acildi, bu surec kapanmali.
    public static bool Dene()
    {
        string ben = Application.ExecutablePath, eski = ben + ".eski", yeni = ben + ".yeni";
        try { File.Delete(eski); File.Delete(yeni); } catch (Exception) { }
        try
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;     // TLS 1.2
            var y = Bak();
            if (y == null || y.Surum <= Surum) return false;
            using (var p = Bekle(y.Surum))
            {
                byte[] b = Indir(y.Adres, 30000);
                using (var s = SHA256.Create())
                    if (BitConverter.ToString(s.ComputeHash(b)).Replace("-", "").ToLowerInvariant() != y.Ozet) return false;
                File.WriteAllBytes(yeni, b);
                File.Move(ben, eski);       // calisan exe silinemez ama adi degisebilir
                try { File.Move(yeni, ben); } catch (Exception) { File.Move(eski, ben); throw; }
            }
            Process.Start(new ProcessStartInfo(ben, "--guncellendi") { UseShellExecute = false });
            return true;
        }
        catch (Exception) { return false; }
    }

    static Yeni Bak()
    {
        string j = System.Text.Encoding.UTF8.GetString(Indir("https://api.github.com/repos/" + Depo + "/releases/latest", 4000));
        var r = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(j);
        Version v;
        if (!Version.TryParse(((string)r["tag_name"]).TrimStart('v') + ".0", out v)) return null;
        foreach (Dictionary<string, object> a in (System.Collections.ArrayList)r["assets"])
        {
            if ((string)a["name"] != Dosya) continue;
            string adres = (string)a["browser_download_url"], ozet = a["digest"] as string;
            if (ozet == null || !ozet.StartsWith("sha256:") || !adres.StartsWith("https://github.com/" + Depo + "/releases/download/")) return null;
            return new Yeni { Surum = v, Adres = adres, Ozet = ozet.Substring(7).ToLowerInvariant() };
        }
        return null;
    }

    static byte[] Indir(string adres, int sure)
    {
        var i = (HttpWebRequest)WebRequest.Create(adres);
        i.UserAgent = "SWAT4-Online"; i.Timeout = i.ReadWriteTimeout = sure;
        using (var c = i.GetResponse()) using (var k = c.GetResponseStream()) using (var m = new MemoryStream()) { k.CopyTo(m); return m.ToArray(); }
    }

    static Form Bekle(Version v)
    {
        var f = new Form { FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.CenterScreen, ClientSize = new Size(380, 90), BackColor = Color.FromArgb(24, 27, 32), ShowInTaskbar = false };
        f.Controls.Add(new Label { Text = Dil.Y("SWAT 4 Online güncelleniyor (", "Updating SWAT 4 Online (") + v.ToString(3) + ")...", ForeColor = Color.White, Font = new Font("Segoe UI", 12), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter });
        f.Show(); f.Refresh();
        return f;
    }
}
