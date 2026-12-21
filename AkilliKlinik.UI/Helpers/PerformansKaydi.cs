using System.Diagnostics;
using System.IO;

namespace AkilliKlinik.UI.Helpers;

/// <summary>
/// Donma teşhisi: yavaş sorguları, yavaş açılan ekranları ve arayüzün yanıt vermediği anları
/// %AppData%\AkilliKlinik\performans.log dosyasına yazar. Her kayıtta o an açık ekran ve son tıklanan öğe bulunur.
/// </summary>
public static class PerformansKaydi
{
    public static string Dosya => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AkilliKlinik", "performans.log");

    private static readonly object Kilit = new();
    private static long _sonYanit = Environment.TickCount64;
    private static bool _izleniyor;

    /// <summary>O an açık ekranın adı (EkranAc atar).</summary>
    public static volatile string AcikEkran = "-";
    /// <summary>Son tıklanan öğe (mesaj filtresi atar).</summary>
    public static volatile string SonTiklama = "-";

    public static void Yaz(string olay, long ms)
    {
        try
        {
            lock (Kilit)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Dosya)!);
                if (File.Exists(Dosya) && new FileInfo(Dosya).Length > 500_000) File.Delete(Dosya);
                File.AppendAllText(Dosya, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} | {ms,6} ms | ekran: {AcikEkran} | son tıklama: {SonTiklama} | {olay}{Environment.NewLine}");
            }
        }
        catch { /* günlük yazılamazsa sessizce geç */ }
    }

    /// <summary>
    /// Arayüz iş parçacığını izler: 200 ms'de bir ona küçük bir iş gönderir; 700 ms'den uzun yanıt gelmezse
    /// donmanın süresini (bitince) günlüğe yazar. Ayrıca tıklanan öğeleri kaydeden bir mesaj filtresi kurar.
    /// </summary>
    private static volatile Control? _izlenen;

    public static void IzlemeyiBaslat(Control arayuz)
    {
        _izlenen = arayuz;   // her yeni panel açıldığında izlenen pencere güncellenir
        if (_izleniyor) return;
        _izleniyor = true;
        Application.AddMessageFilter(new TiklamaFiltresi());
        var t = new Thread(() =>
        {
            long donmaBasi = 0;
            while (true)
            {
                Thread.Sleep(200);
                var hedef = _izlenen;
                if (hedef == null || hedef.IsDisposed || !hedef.IsHandleCreated || !hedef.Visible)
                {
                    // Açık panel yok (giriş ekranı): sayaç sıfırlanır, sahte donma kaydı oluşmaz
                    donmaBasi = 0;
                    Interlocked.Exchange(ref _sonYanit, Environment.TickCount64);
                    continue;
                }
                try { hedef.BeginInvoke(() => Interlocked.Exchange(ref _sonYanit, Environment.TickCount64)); }
                catch { Interlocked.Exchange(ref _sonYanit, Environment.TickCount64); donmaBasi = 0; continue; }
                var bekleme = Environment.TickCount64 - Interlocked.Read(ref _sonYanit);
                if (bekleme > 700 && donmaBasi == 0) donmaBasi = Interlocked.Read(ref _sonYanit);
                else if (bekleme <= 400 && donmaBasi != 0)
                {
                    Yaz("ARAYÜZ DONDU (yanıt vermedi)", Environment.TickCount64 - donmaBasi);
                    donmaBasi = 0;
                }
            }
        }) { IsBackground = true, Name = "DonmaIzleyici", Priority = ThreadPriority.BelowNormal };
        t.Start();
    }

    private sealed class TiklamaFiltresi : IMessageFilter
    {
        private const int WM_LBUTTONUP = 0x0202;
        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != WM_LBUTTONUP) return false;
            try
            {
                var c = Control.FromHandle(m.HWnd);
                if (c != null)
                {
                    var ad = string.IsNullOrWhiteSpace(c.Text) ? c.Name : c.Text;
                    if (ad.Length > 40) ad = ad[..40];
                    SonTiklama = $"{c.GetType().Name}({ad})";
                }
            }
            catch { }
            return false;
        }
    }

    /// <summary>Bir işin süresini ölçer; eşiği aşarsa günlüğe yazar.</summary>
    public static T Olc<T>(string olay, Func<T> is_, int esikMs = 300)
    {
        var sw = Stopwatch.StartNew();
        try { return is_(); }
        finally { if (sw.ElapsedMilliseconds >= esikMs) Yaz(olay, sw.ElapsedMilliseconds); }
    }
}
