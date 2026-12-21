using System.Runtime.CompilerServices;

namespace AkilliKlinik.UI.Helpers;

/// <summary>
/// Ekran ölçeği (%125, %150...) desteği. Uygulama "SystemAware" çalışır: Windows pencereyi bit eşlem olarak germez,
/// yazılar net kalır. Kodla kurulan arayüzdeki sabit piksel boyutları (yükseklik, genişlik, boşluk) burada ölçeğe
/// göre büyütülür; böylece büyüyen yazı tipleri kutulara sığar, "y, g" gibi harflerin altı kesilmez.
/// </summary>
public static class Olcek
{
    /// <summary>Ekran DPI'ının 96'ya oranı (%100 = 1, %125 = 1.25).</summary>
    public static readonly float Oran = Hesapla();

    private static float Hesapla()
    {
        try
        {
            using var g = Graphics.FromHwnd(IntPtr.Zero);
            return Math.Max(1f, g.DpiX / 96f);
        }
        catch { return 1f; }
    }

    /// <summary>%100 ölçekte tasarlanmış piksel değerini geçerli ölçeğe çevirir.</summary>
    public static int S(int deger) => (int)Math.Round(deger * Oran);
    public static float S(float deger) => deger * Oran;

    private static readonly ConditionalWeakTable<Control, object> Olceklenen = new();
    private static readonly ConditionalWeakTable<Control, object> Izlenen = new();

    /// <summary>
    /// Formu ve içindeki tüm denetimleri bir kez ölçekler; sonradan eklenen denetimleri (ekran değişimi, listeye
    /// eklenen satırlar) da eklendikleri anda ölçekler. Aynı denetim asla iki kez ölçeklenmez.
    /// </summary>
    public static void Izle(Control kok)
    {
        if (Oran <= 1.01f) return;
        Isle(kok);
    }

    private static void Isle(Control c)
    {
        if (!Olceklenen.TryGetValue(c, out _))
        {
            c.Scale(new SizeF(Oran, Oran));   // denetim + tüm alt denetimleri
            Isaretle(c);
        }
        Abone(c);
    }

    private static void Isaretle(Control c)
    {
        Olceklenen.AddOrUpdate(c, true);
        foreach (Control alt in c.Controls) Isaretle(alt);
    }

    private static void Abone(Control c)
    {
        if (Izlenen.TryGetValue(c, out _)) return;
        Izlenen.Add(c, true);
        c.ControlAdded += (_, e) => { if (e.Control != null) Isle(e.Control); };
        foreach (Control alt in c.Controls) Abone(alt);
    }

    /// <summary>Formu ölçekler ve ekranda yeniden ortalar (Load olayında çağrılır).</summary>
    public static void FormuOlcekle(Form f)
    {
        if (Oran <= 1.01f) return;
        if (f.WindowState != FormWindowState.Normal)
        {
            // Tam ekran formun kendi boyutu Windows'a aittir; yalnızca içindekiler ölçeklenir
            Olceklenen.AddOrUpdate(f, true);
            foreach (Control alt in f.Controls) Isle(alt);
            Abone(f);
            return;
        }
        Izle(f);
        var alan = Screen.FromControl(f).WorkingArea;
        f.MinimumSize = new Size(Math.Min(f.MinimumSize.Width, alan.Width), Math.Min(f.MinimumSize.Height, alan.Height));
        if (f.Width > alan.Width || f.Height > alan.Height)
            f.Size = new Size(Math.Min(f.Width, alan.Width), Math.Min(f.Height, alan.Height));
        f.Location = new Point(alan.Left + (alan.Width - f.Width) / 2, alan.Top + (alan.Height - f.Height) / 2);
    }
}
