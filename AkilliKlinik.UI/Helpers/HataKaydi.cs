using System.IO;

namespace AkilliKlinik.UI.Helpers;

/// <summary>
/// Beklenmeyen hataları ayrıntısıyla (hangi ekran, hata türü, yığın izi) %AppData%\AkilliKlinik\hatalar.log dosyasına yazar.
/// Kullanıcıya kısa mesaj gösterilir; geliştirici sorunu bu dosyadan bulur.
/// </summary>
public static class HataKaydi
{
    public static string Dosya => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AkilliKlinik", "hatalar.log");

    public static void Yaz(Exception ex, string yer)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Dosya)!);
            // Dosya büyümesin: 1 MB'ı geçince baştan başla
            if (File.Exists(Dosya) && new FileInfo(Dosya).Length > 1_000_000) File.Delete(Dosya);
            File.AppendAllText(Dosya,
                $"===== {DateTime.Now:yyyy-MM-dd HH:mm:ss} | {yer}{Environment.NewLine}{ex}{Environment.NewLine}{Environment.NewLine}");
        }
        catch { /* kayıt yazılamazsa uygulama yine de çalışmaya devam eder */ }
    }
}
