using System.Diagnostics;
using DevExpress.XtraBars.Alerter;
using DevExpress.XtraEditors;

namespace AkilliKlinik.UI.Helpers;

/// <summary>
/// Küçük, bağımlılıksız animasyon yardımcıları: belirerek açılma, sallanma, sayaç ve sağ alttan kayan bildirim.
/// Hepsi UI iş parçacığında bir Timer ile çalışır; animasyon sırasında kontrol kapanırsa sessizce durur.
/// </summary>
public static class Animasyon
{
    /// <summary>sureMs boyunca adim(0..1) çağırır. İlerleme "ease-out cubic" eğrisiyle yumuşatılır.</summary>
    public static void Calistir(int sureMs, Action<double> adim, Action? bitti = null)
    {
        var zamanlayici = new System.Windows.Forms.Timer { Interval = 15 };
        var sayac = Stopwatch.StartNew();
        zamanlayici.Tick += (_, _) =>
        {
            double p = Math.Min(1.0, sayac.Elapsed.TotalMilliseconds / sureMs);
            try { adim(YumusakCikis(p)); }
            catch (ObjectDisposedException) { p = 1; }
            if (p < 1) return;
            zamanlayici.Stop();
            zamanlayici.Dispose();
            bitti?.Invoke();
        };
        zamanlayici.Start();
    }

    public static double YumusakCikis(double p) => 1 - Math.Pow(1 - p, 3);

    /// <summary>Form ilk gösterildiğinde opaklığı 0'dan 1'e çıkarır.</summary>
    public static void BelirerekAc(Form form, int sureMs = 280)
    {
        form.Opacity = 0;
        form.Shown += (_, _) => Calistir(sureMs, p => { if (!form.IsDisposed) form.Opacity = p; });
    }

    /// <summary>Hatalı girişte pencereyi yatayda sallar.</summary>
    public static void Salla(Form form)
    {
        var x = form.Left;
        Calistir(420, p =>
        {
            if (form.IsDisposed) return;
            form.Left = x + (int)(Math.Sin(p * Math.PI * 6) * 12 * (1 - p));
        }, () => { if (!form.IsDisposed) form.Left = x; });
    }

    /// <summary>Etiketteki sayıyı 0'dan hedefe doğru sayarak gösterir. Metin "%12,5" veya "8 / 30" gibi sayı içermiyorsa olduğu gibi yazılır.</summary>
    public static void Say(LabelControl etiket, string metin, int sureMs = 900)
    {
        if (!int.TryParse(metin, out var hedef) || hedef <= 0)
        {
            etiket.Text = metin;
            return;
        }
        etiket.Text = "0";
        Calistir(sureMs, p => { if (!etiket.IsDisposed) etiket.Text = ((int)Math.Round(hedef * p)).ToString(); });
    }

    private static readonly AlertControl Uyarici = new()
    {
        AutoFormDelay = 4000,
        FormShowingEffect = AlertFormShowingEffect.SlideHorizontal,
        ShowPinButton = false
    };

    /// <summary>Ekranın sağ altından kayarak gelen, kendiliğinden kapanan bildirim (toast).</summary>
    public static void Bildirim(Form sahip, string baslik, string metin, string? ikon = null)
    {
        try
        {
            var bilgi = new AlertInfo(baslik, metin);
            if (ikon != null) bilgi.ImageOptions.SvgImage = Ikon.Svg(ikon);
            Uyarici.Show(sahip, bilgi);
        }
        catch { /* bildirim gösterilemezse akış etkilenmesin */ }
    }
}
