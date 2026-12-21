using System.Data;
using AkilliKlinik.DAL.Abstract;
using AkilliKlinik.DAL.Infrastructure;
using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.Entities.Enums;

namespace AkilliKlinik.DAL.Concrete;

public class SmsRepository : ISmsRepository
{
    public int Ekle(SmsKaydi s)
        => DbHelper.Skaler<int>(@"
            INSERT dbo.SmsKayitlari (RandevuId, Telefon, Tur, MesajMetni) VALUES (@RandevuId, @Telefon, @Tur, @MesajMetni);
            SELECT CAST(SCOPE_IDENTITY() AS INT);", new { s.RandevuId, s.Telefon, s.Tur, s.MesajMetni });

    public int? RandevuIdGetir(int smsId)
        => DbHelper.Skaler<int?>("SELECT RandevuId FROM dbo.SmsKayitlari WHERE SmsId = @smsId", new { smsId });

    public List<SmsKaydi> Listele(DateTime baslangic, DateTime bitis)
        => DbHelper.Listele<SmsKaydi>(@"
            SELECT s.*, v.HastaAdSoyad, v.DoktorAdSoyad, v.BaslangicZamani AS RandevuZamani, v.Durum AS RandevuDurumu
            FROM dbo.SmsKayitlari s
            JOIN dbo.vw_RandevuDetay v ON v.RandevuId = s.RandevuId
            WHERE s.GonderimZamani >= @baslangic AND s.GonderimZamani < @bitis
            ORDER BY s.GonderimZamani DESC", new { baslangic, bitis });

    public RandevuDurum YanitIsle(int smsId, SmsYaniti yanit)
    {
        var sonuc = DbHelper.Listele<YanitSonucu>("dbo.sp_SmsYanitIsle",
            new { SmsId = smsId, Yanit = yanit == SmsYaniti.Geliyorum ? "GELIYORUM" : "IPTAL" },
            CommandType.StoredProcedure);
        return (RandevuDurum)sonuc.Single().YeniDurumId;
    }

    private class YanitSonucu
    {
        public int RandevuId { get; set; }
        public int YeniDurumId { get; set; }
    }
}

public class BildirimRepository : IBildirimRepository
{
    public int Ekle(Bildirim b)
        => DbHelper.Skaler<int>(@"
            INSERT dbo.Bildirimler (AliciKullaniciId, RandevuId, Baslik, Mesaj) VALUES (@AliciKullaniciId, @RandevuId, @Baslik, @Mesaj);
            SELECT CAST(SCOPE_IDENTITY() AS INT);", new { b.AliciKullaniciId, b.RandevuId, b.Baslik, b.Mesaj });

    public List<Bildirim> Okunmamislar(int kullaniciId)
        => DbHelper.Listele<Bildirim>(
            "SELECT * FROM dbo.Bildirimler WHERE AliciKullaniciId = @kullaniciId AND OkunduMu = 0 ORDER BY OlusturmaTarihi",
            new { kullaniciId });

    public void OkunduIsaretle(IEnumerable<int> bildirimIdleri)
    {
        var idler = string.Join(",", bildirimIdleri.Select(i => i.ToString()));
        if (idler.Length == 0) return;
        // Idler int olduğu için STRING_SPLIT ile güvenli şekilde tek komutta işaretlenir
        DbHelper.Calistir("UPDATE dbo.Bildirimler SET OkunduMu = 1 WHERE BildirimId IN (SELECT CAST(value AS INT) FROM STRING_SPLIT(@idler, ','))",
            new { idler });
    }

    public List<Bildirim> Sonlar(int kullaniciId, int adet)
        => DbHelper.Listele<Bildirim>(
            "SELECT TOP (@adet) * FROM dbo.Bildirimler WHERE AliciKullaniciId = @kullaniciId ORDER BY BildirimId DESC",
            new { kullaniciId, adet });

    public void TumunuOkundu(int kullaniciId)
        => DbHelper.Calistir("UPDATE dbo.Bildirimler SET OkunduMu = 1 WHERE AliciKullaniciId = @kullaniciId AND OkunduMu = 0", new { kullaniciId });
}

public class LogRepository : ILogRepository
{
    public void Ekle(int? kullaniciId, string islem, string? detay = null)
        => DbHelper.Calistir("INSERT dbo.IslemLoglari (KullaniciId, Islem, Detay) VALUES (@kullaniciId, @islem, @detay)",
            new { kullaniciId, islem, detay });
}
