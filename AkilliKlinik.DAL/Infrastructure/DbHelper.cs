using System.Collections.Concurrent;
using System.Data;
using System.Reflection;
using Microsoft.Data.SqlClient;

namespace AkilliKlinik.DAL.Infrastructure;

/// <summary>
/// ADO.NET işlemlerini tek yerde toplayan yardımcı sınıf.
/// Parametreler anonim nesne ile verilir:  Listele&lt;Doktor&gt;("SELECT ... WHERE PoliklinikId = @Id", new { Id = 3 })
/// Sorgu sonuçları kolon adı = özellik adı kuralıyla nesnelere otomatik eşlenir.
/// </summary>
public static class DbHelper
{
    /// <summary>Uygulama açılırken UI katmanı tarafından App.config'den okunup atanır.</summary>
    public static string BaglantiCumlesi { get; set; } =
        "Server=.\\SQLEXPRESS;Database=AkilliKlinikDB;Integrated Security=True;TrustServerCertificate=True";

    /// <summary>Bu süreyi (ms) aşan sorgular <see cref="YavasSorgu"/> ile bildirilir (performans teşhisi).</summary>
    public static int YavasSorguEsigiMs { get; set; } = 300;

    /// <summary>Yavaş sorgu kancası: (açıklama, toplam ms). UI katmanı bunu performans günlüğüne yazar.</summary>
    public static Action<string, long>? YavasSorgu { get; set; }

    [ThreadStatic] private static string? _sonSql;
    [ThreadStatic] private static long _sonAcmaMs;

    public static SqlConnection BaglantiAc()
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var baglanti = new SqlConnection(BaglantiCumlesi);
        baglanti.Open();
        _sonAcmaMs = sw.ElapsedMilliseconds;
        return baglanti;
    }

    public static bool BaglantiTest(out string hata)
    {
        try
        {
            using var b = BaglantiAc();
            hata = "";
            return true;
        }
        catch (Exception ex)
        {
            hata = ex.Message;
            return false;
        }
    }

    // ---------------- Temel komutlar ----------------

    public static int Calistir(string sql, object? parametreler = null, CommandType tip = CommandType.Text)
        => Yurut(b => KomutOlustur(b, null, sql, parametreler, tip).ExecuteNonQuery());

    public static int Calistir(SqlConnection b, SqlTransaction tx, string sql, object? parametreler = null, CommandType tip = CommandType.Text)
        => Sar(() => KomutOlustur(b, tx, sql, parametreler, tip).ExecuteNonQuery());

    public static T? Skaler<T>(string sql, object? parametreler = null, CommandType tip = CommandType.Text)
        => Yurut(b => DegerCevir<T>(KomutOlustur(b, null, sql, parametreler, tip).ExecuteScalar()));

    public static T? Skaler<T>(SqlConnection b, SqlTransaction tx, string sql, object? parametreler = null, CommandType tip = CommandType.Text)
        => Sar(() => DegerCevir<T>(KomutOlustur(b, tx, sql, parametreler, tip).ExecuteScalar()));

    public static List<T> Listele<T>(string sql, object? parametreler = null, CommandType tip = CommandType.Text) where T : new()
        => Yurut(b =>
        {
            using var okuyucu = KomutOlustur(b, null, sql, parametreler, tip).ExecuteReader();
            return Esle<T>(okuyucu);
        });

    public static T? Getir<T>(string sql, object? parametreler = null, CommandType tip = CommandType.Text) where T : class, new()
        => Listele<T>(sql, parametreler, tip).FirstOrDefault();

    /// <summary>Birden çok komutu tek transaction içinde çalıştırır; hata olursa hepsi geri alınır.</summary>
    public static T Transaction<T>(Func<SqlConnection, SqlTransaction, T> islem)
    {
        return Yurut(b =>
        {
            using var tx = b.BeginTransaction();
            try
            {
                var sonuc = islem(b, tx);
                tx.Commit();
                return sonuc;
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        });
    }

    public static SqlCommand KomutOlustur(SqlConnection b, SqlTransaction? tx, string sql, object? parametreler, CommandType tip)
    {
        _sonSql = sql;
        var komut = new SqlCommand(sql, b, tx) { CommandType = tip, CommandTimeout = 30 };
        if (parametreler == null) return komut;

        foreach (var ozellik in parametreler.GetType().GetProperties())
        {
            var deger = ozellik.GetValue(parametreler);
            if (deger is Enum) deger = Convert.ChangeType(deger, Enum.GetUnderlyingType(deger.GetType()));
            var prm = komut.Parameters.AddWithValue("@" + ozellik.Name, deger ?? DBNull.Value);
            if (deger == null)
            {
                // Boş (null) parametre nvarchar sanılmasın: sütunla aynı tipte gönderilir, sorgu planı bozulmaz
                var ptip = Nullable.GetUnderlyingType(ozellik.PropertyType) ?? ozellik.PropertyType;
                if (ptip.IsEnum) ptip = Enum.GetUnderlyingType(ptip);
                if (ptip == typeof(int)) prm.SqlDbType = SqlDbType.Int;
                else if (ptip == typeof(byte)) prm.SqlDbType = SqlDbType.TinyInt;
                else if (ptip == typeof(short)) prm.SqlDbType = SqlDbType.SmallInt;
                else if (ptip == typeof(long)) prm.SqlDbType = SqlDbType.BigInt;
                else if (ptip == typeof(bool)) prm.SqlDbType = SqlDbType.Bit;
                else if (ptip == typeof(DateTime)) prm.SqlDbType = SqlDbType.DateTime2;
                else if (ptip == typeof(decimal)) prm.SqlDbType = SqlDbType.Decimal;
            }
        }
        return komut;
    }

    // ---------------- Hata sarmalama ----------------

    private static T Yurut<T>(Func<SqlConnection, T> islem)
        => Sar(() =>
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            _sonSql = null;
            using var b = BaglantiAc();
            var sonuc = islem(b);
            var gecen = sw.ElapsedMilliseconds;
            if (gecen >= YavasSorguEsigiMs && YavasSorgu != null)
            {
                var sql = (_sonSql ?? "?").Replace("\r", " ").Replace("\n", " ");
                if (sql.Length > 160) sql = sql[..160] + "...";
                try { YavasSorgu($"bağlantı açma {_sonAcmaMs} ms | {sql}", gecen); } catch { }
            }
            return sonuc;
        });

    private static T Sar<T>(Func<T> islem)
    {
        try
        {
            return islem();
        }
        catch (SqlException ex)
        {
            throw new VeriTabaniHatasi(ex.Number, ex.Message, ex);
        }
    }

    // ---------------- Nesne eşleme ----------------

    private static readonly ConcurrentDictionary<Type, Dictionary<string, PropertyInfo>> OzellikOnbellegi = new();

    public static List<T> Esle<T>(SqlDataReader okuyucu) where T : new()
    {
        var ozellikler = OzellikOnbellegi.GetOrAdd(typeof(T), t =>
            t.GetProperties(BindingFlags.Public | BindingFlags.Instance)
             .Where(p => p.CanWrite)
             .ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase));

        var kolonlar = new PropertyInfo?[okuyucu.FieldCount];
        for (int i = 0; i < okuyucu.FieldCount; i++)
            kolonlar[i] = ozellikler.GetValueOrDefault(okuyucu.GetName(i));

        var liste = new List<T>();
        while (okuyucu.Read())
        {
            var nesne = new T();
            for (int i = 0; i < kolonlar.Length; i++)
            {
                var ozellik = kolonlar[i];
                if (ozellik == null || okuyucu.IsDBNull(i)) continue;
                ozellik.SetValue(nesne, TipCevir(okuyucu.GetValue(i), ozellik.PropertyType));
            }
            liste.Add(nesne);
        }
        return liste;
    }

    private static T? DegerCevir<T>(object? deger)
        => deger == null || deger == DBNull.Value ? default : (T?)TipCevir(deger, typeof(T));

    private static object? TipCevir(object deger, Type hedef)
    {
        var tip = Nullable.GetUnderlyingType(hedef) ?? hedef;
        if (tip.IsInstanceOfType(deger)) return deger;
        if (tip.IsEnum) return Enum.ToObject(tip, deger);
        if (tip == typeof(DateTime) && deger is DateTimeOffset dto) return dto.DateTime;
        return Convert.ChangeType(deger, tip);
    }
}
