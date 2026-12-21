using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace AkilliKlinik.DAL.Infrastructure;

/// <summary>
/// Database klasöründeki 01-04 SQL scriptlerini sırayla çalıştırır. SSMS açmadan, uygulamanın içinden
/// veritabanını kurmak veya sunum öncesi demo verisini sıfırlamak için kullanılır.
/// </summary>
public static partial class VeritabaniKurulum
{
    public static string VeritabaniAdi => new SqlConnectionStringBuilder(DbHelper.BaglantiCumlesi).InitialCatalog;

    /// <summary>Sunucuya bağlanılabiliyor ama veritabanı yoksa true.</summary>
    public static bool VeritabaniEksikMi()
    {
        try
        {
            using var b = MasterBaglantisi();
            using var k = new SqlCommand("SELECT DB_ID(@ad)", b);
            k.Parameters.AddWithValue("@ad", VeritabaniAdi);
            return k.ExecuteScalar() is DBNull or null;
        }
        catch (SqlException)
        {
            return false;   // sunucunun kendisine ulaşılamıyor
        }
    }

    /// <param name="scriptKlasoru">01_*.sql ... 04_*.sql dosyalarının bulunduğu klasör</param>
    /// <param name="sifirla">true ise mevcut veritabanı silinip baştan kurulur</param>
    public static void Kur(string scriptKlasoru, bool sifirla, IProgress<string>? ilerleme = null)
    {
        var scriptler = Directory.GetFiles(scriptKlasoru, "*.sql").OrderBy(f => f).ToList();
        if (scriptler.Count == 0) throw new FileNotFoundException("SQL scriptleri bulunamadı: " + scriptKlasoru);

        SqlConnection.ClearAllPools();
        using var b = MasterBaglantisi();

        if (sifirla)
        {
            ilerleme?.Report("Mevcut veritabanı siliniyor...");
            Calistir(b, $"""
                IF DB_ID(N'{VeritabaniAdi}') IS NOT NULL
                BEGIN
                    ALTER DATABASE [{VeritabaniAdi}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    DROP DATABASE [{VeritabaniAdi}];
                END
                """);
        }

        foreach (var dosya in scriptler)
        {
            ilerleme?.Report(Path.GetFileName(dosya) + " çalıştırılıyor...");
            foreach (var parca in GoIleBol(File.ReadAllText(dosya)))
                Calistir(b, parca);
        }
        ilerleme?.Report("Veritabanı hazır.");
    }

    /// <summary>
    /// 05 ve sonrası numaralı güncelleme scriptlerini (tekrar çalıştırılabilir olarak yazılmıştır) mevcut
    /// veritabanında çalıştırır. Böylece yeni tablolar için demo verisini sıfırlamak gerekmez.
    /// Çalıştırılan script adlarını döndürür.
    /// </summary>
    public static List<string> Guncelle(string scriptKlasoru)
    {
        var calisan = new List<string>();
        if (!Directory.Exists(scriptKlasoru)) return calisan;
        var scriptler = Directory.GetFiles(scriptKlasoru, "*.sql")
            .Where(f => int.TryParse(Path.GetFileName(f)[..2], out var no) && no >= 5)
            .OrderBy(f => f).ToList();
        if (scriptler.Count == 0) return calisan;

        using var b = MasterBaglantisi();
        foreach (var dosya in scriptler)
        {
            foreach (var parca in GoIleBol(File.ReadAllText(dosya)))
                Calistir(b, parca);
            calisan.Add(Path.GetFileName(dosya));
        }
        return calisan;
    }

    private static SqlConnection MasterBaglantisi()
    {
        var sb = new SqlConnectionStringBuilder(DbHelper.BaglantiCumlesi) { InitialCatalog = "master" };
        var b = new SqlConnection(sb.ConnectionString);
        b.Open();
        return b;
    }

    private static void Calistir(SqlConnection b, string sql)
    {
        using var k = new SqlCommand(sql, b) { CommandTimeout = 300 };
        k.ExecuteNonQuery();
    }

    /// <summary>SSMS'teki gibi, tek başına satırda duran GO ile scripti parçalara ayırır.</summary>
    private static IEnumerable<string> GoIleBol(string script)
        => GoRegex().Split(script).Where(p => !string.IsNullOrWhiteSpace(p));

    [GeneratedRegex(@"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex GoRegex();
}
