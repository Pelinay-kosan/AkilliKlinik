using System.IO;
using DevExpress.LookAndFeel;
using DevExpress.Skins;
using DevExpress.XtraEditors;

namespace AkilliKlinik.UI.Helpers;

/// <summary>
/// Uygulamanın görsel kimliği: marka renkleri, canlı vurgu paleti, yazı tipleri ve açık/koyu tema.
/// Seçilen tema %AppData%\AkilliKlinik\tema.txt dosyasında saklanır, bir sonraki açılışta aynı tema gelir.
/// </summary>
public static class Tema
{
    // Marka renkleri (klinik turkuazı)
    public static readonly Color Ana = Color.FromArgb(11, 122, 135);
    public static readonly Color AnaKoyu = Color.FromArgb(7, 84, 99);
    public static readonly Color AnaAcik = Color.FromArgb(222, 242, 244);
    public static readonly Color Basari = Color.FromArgb(46, 139, 87);
    public static readonly Color Uyari = Color.FromArgb(230, 140, 20);
    public static readonly Color Tehlike = Color.FromArgb(200, 50, 50);
    public static readonly Color SoluMetin = Color.FromArgb(110, 122, 138);

    public const string YaziAilesi = "Segoe UI";
    public static Font Yazi(float punto, FontStyle stil = FontStyle.Regular) => new(YaziAilesi, punto, stil);
    public static Font Baslik(float punto) => new("Segoe UI Semibold", punto);

    // Canlı vurgu paleti: kutucuklar, kısayollar ve grafikler tek düze görünmesin diye
    public static readonly Color Mor = Color.FromArgb(108, 92, 231);
    public static readonly Color Mavi = Color.FromArgb(9, 132, 227);
    public static readonly Color Pembe = Color.FromArgb(232, 67, 147);
    public static readonly Color Turuncu = Color.FromArgb(253, 121, 30);
    public static readonly Color Zumrut = Color.FromArgb(0, 168, 132);
    public static readonly Color Lacivert = Color.FromArgb(48, 63, 159);

    /// <summary>Kısayol kutucuklarında sırayla kullanılan vurgu renkleri.</summary>
    public static readonly Color[] Vurgular = { Ana, Mor, Mavi, Pembe, Turuncu, Zumrut, Lacivert };
    public static Color Vurgu(int i) => Vurgular[((i % Vurgular.Length) + Vurgular.Length) % Vurgular.Length];

    /// <summary>Özet kutucuklarının iki renkli degrade zeminleri (soldan sağa).</summary>
    public static readonly (Color Bas, Color Son)[] Gradyanlar =
    {
        (Color.FromArgb(11, 122, 135), Color.FromArgb(32, 191, 170)),   // turkuaz
        (Color.FromArgb(94, 76, 214), Color.FromArgb(162, 108, 245)),   // mor
        (Color.FromArgb(9, 109, 217), Color.FromArgb(56, 182, 255)),    // mavi
        (Color.FromArgb(232, 93, 4), Color.FromArgb(250, 163, 7)),      // turuncu
        (Color.FromArgb(214, 51, 132), Color.FromArgb(247, 112, 154)),  // pembe
        (Color.FromArgb(0, 148, 104), Color.FromArgb(46, 204, 113))     // yeşil
    };

    /// <summary>İki tema: açık (klinik) ve koyu. Üst çubuktaki güneş/ay anahtarıyla değiştirilir.</summary>
    public static readonly (string Ad, string Skin, string? Palet)[] Secenekler =
    {
        ("Açık", "WXI", "Freshness"),
        ("Koyu", "WXI", "Darkness")
    };

    public static string Secili { get; private set; } = Secenekler[0].Ad;

    /// <summary>Tema her değiştiğinde (açık ↔ koyu) tetiklenir.</summary>
    public static event Action? Degisti;

    private static string KayitDosyasi =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AkilliKlinik", "tema.txt");

    /// <summary>Program açılışında çağrılır: yazı tipi + kayıtlı (yoksa açık) tema.</summary>
    public static void Uygula()
    {
        WindowsFormsSettings.DefaultFont = Yazi(10f);
        WindowsFormsSettings.DefaultMenuFont = Yazi(10f);
        WindowsFormsSettings.ScrollUIMode = ScrollUIMode.Fluent;
        string ad = Secenekler[0].Ad;
        try { if (File.Exists(KayitDosyasi)) ad = File.ReadAllText(KayitDosyasi).Trim(); }
        catch { /* okunamazsa varsayılan */ }
        Degistir(ad, kaydet: false);
    }

    /// <summary>Açık ↔ koyu arasında geçiş yapar ve seçimi kaydeder.</summary>
    public static void AcKoyuDegistir() => Degistir(KoyuMu ? "Açık" : "Koyu");

    public static void Degistir(string ad, bool kaydet = true)
    {
        // Eski sürümlerden kalan "Açık (klinik)", "Renkli" vb. kayıtlar açık temaya düşer
        var s = Secenekler.FirstOrDefault(x => x.Ad == ad);
        if (s.Ad == null) s = Secenekler[0];

        if (s.Palet != null) UserLookAndFeel.Default.SetSkinStyle(s.Skin, s.Palet);
        else UserLookAndFeel.Default.SetSkinStyle(s.Skin);
        Secili = s.Ad;

        if (kaydet)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(KayitDosyasi)!);
                File.WriteAllText(KayitDosyasi, s.Ad);
            }
            catch { /* kaydedilemese de tema bu oturumda uygulanmış olur */ }
        }
        Degisti?.Invoke();
    }

    /// <summary>
    /// Ekranlarda elle verilmiş yazı ve zemin renklerini yeni temaya çevirir:
    /// açık temanın koyu yazısı koyu temada açık yazıya, kart zemini koyu karta dönüşür (ve tersi).
    /// </summary>
    public static void RenkleriCevir(Control kok)
    {
        var acikMetin = Color.FromArgb(31, 45, 61);
        var koyuMetin = Color.FromArgb(235, 235, 235);
        var (eski, yeni) = KoyuMu ? (acikMetin, koyuMetin) : (koyuMetin, acikMetin);
        var (eskiKart, yeniKart) = KoyuMu ? (Color.White, Color.FromArgb(45, 45, 48)) : (Color.FromArgb(45, 45, 48), Color.White);
        Gez(kok);

        void Gez(Control c)
        {
            if (c is LabelControl l && l.Appearance.ForeColor.ToArgb() == eski.ToArgb())
                l.Appearance.ForeColor = yeni;
            if (c is PanelControl p && p.Appearance.Options.UseBackColor && p.Appearance.BackColor.ToArgb() == eskiKart.ToArgb())
                p.Appearance.BackColor = yeniKart;
            foreach (Control alt in c.Controls) Gez(alt);
            c.Invalidate();
        }
    }

    /// <summary>Koyu tema seçiliyse true; kartlar ve yazı renkleri buna göre ayarlanır.</summary>
    public static bool KoyuMu => Secili == "Koyu";

    /// <summary>Aktif temadaki kart / panel zemin rengi.</summary>
    public static Color KartZemini => KoyuMu ? Color.FromArgb(45, 45, 48) : Color.White;
    public static Color IcerikZemini => KoyuMu ? Color.FromArgb(32, 32, 34) : Color.FromArgb(243, 246, 249);
    public static Color Metin => KoyuMu ? Color.FromArgb(235, 235, 235) : Color.FromArgb(31, 45, 61);

    /// <summary>Birincil eylem düğmesi (Kaydet, Giriş, Onayla): marka renginde dolu düğme.</summary>
    public static void BirincilDugme(SimpleButton d)
    {
        d.Appearance.BackColor = Ana;
        d.Appearance.ForeColor = Color.White;
        d.Appearance.Font = Baslik(10.5f);
        d.Appearance.Options.UseBackColor = true;
        d.Appearance.Options.UseForeColor = true;
        d.Appearance.Options.UseFont = true;
        d.AppearanceHovered.BackColor = AnaKoyu;
        d.AppearanceHovered.ForeColor = Color.White;
        d.AppearanceHovered.Options.UseBackColor = true;
        d.AppearanceHovered.Options.UseForeColor = true;
        d.AppearancePressed.BackColor = AnaKoyu;
        d.AppearancePressed.Options.UseBackColor = true;
        // Pasifken dolu renk "tıklanabilir" sanılmasın
        d.AppearanceDisabled.BackColor = Color.FromArgb(200, 210, 214);
        d.AppearanceDisabled.ForeColor = Color.White;
        d.AppearanceDisabled.Options.UseBackColor = true;
        d.AppearanceDisabled.Options.UseForeColor = true;
    }
}
