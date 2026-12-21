using AkilliKlinik.DAL.Abstract;
using AkilliKlinik.DAL.Infrastructure;
using AkilliKlinik.Entities.Dtos;

namespace AkilliKlinik.DAL.Concrete;

/// <summary>Bekleme listesi ve randevu değerlendirmeleri.</summary>
public class HastaHizmetRepository : IHastaHizmetRepository
{
    private const string BeklemeSorgusu = @"
        SELECT b.KayitId, b.HastaId, h.KullaniciId AS HastaKullaniciId, hk.Ad + N' ' + hk.Soyad AS HastaAdSoyad, hk.Telefon AS HastaTelefon,
               b.DoktorId, d.Unvan + N' ' + dk.Ad + N' ' + dk.Soyad AS DoktorAdSoyad, p.Ad AS Poliklinik,
               b.Tarih, b.Durum, b.OlusturmaTarihi, b.BildirimZamani, b.BosalanSaat
        FROM dbo.BeklemeListesi b
        JOIN dbo.Hastalar h       ON h.HastaId = b.HastaId
        JOIN dbo.Kullanicilar hk  ON hk.KullaniciId = h.KullaniciId
        JOIN dbo.Doktorlar d      ON d.DoktorId = b.DoktorId
        JOIN dbo.Kullanicilar dk  ON dk.KullaniciId = d.KullaniciId
        JOIN dbo.Poliklinikler p  ON p.PoliklinikId = d.PoliklinikId";

    public int BeklemeEkle(int hastaId, int doktorId, DateTime tarih)
        => DbHelper.Skaler<int>(@"
            INSERT dbo.BeklemeListesi (HastaId, DoktorId, Tarih) VALUES (@hastaId, @doktorId, @tarih);
            SELECT CAST(SCOPE_IDENTITY() AS INT);", new { hastaId, doktorId, tarih = tarih.Date });

    public bool BeklemeVarMi(int hastaId, int doktorId, DateTime tarih)
        => DbHelper.Skaler<int>("SELECT COUNT(*) FROM dbo.BeklemeListesi WHERE HastaId = @hastaId AND DoktorId = @doktorId AND Tarih = @tarih AND Durum = 0",
            new { hastaId, doktorId, tarih = tarih.Date }) > 0;

    public List<BeklemeKaydiDto> HastaBeklemeleri(int hastaId)
        => DbHelper.Listele<BeklemeKaydiDto>(BeklemeSorgusu + @"
            WHERE b.HastaId = @hastaId AND (b.Durum <> 2) AND b.Tarih >= CAST(DATEADD(DAY, -7, SYSDATETIME()) AS DATE)
            ORDER BY b.Tarih, b.OlusturmaTarihi", new { hastaId });

    public List<BeklemeKaydiDto> Bekleyenler(int doktorId, DateTime tarih)
        => DbHelper.Listele<BeklemeKaydiDto>(BeklemeSorgusu + @"
            WHERE b.DoktorId = @doktorId AND b.Tarih = @tarih AND b.Durum = 0
            ORDER BY b.OlusturmaTarihi, b.KayitId", new { doktorId, tarih = tarih.Date });

    public void BeklemeDurum(int kayitId, byte durum, DateTime? bosalanSaat = null)
        => DbHelper.Calistir(@"
            UPDATE dbo.BeklemeListesi
               SET Durum = @durum,
                   BosalanSaat = COALESCE(@bosalanSaat, BosalanSaat),
                   BildirimZamani = CASE WHEN @durum = 1 THEN SYSDATETIME() ELSE BildirimZamani END
             WHERE KayitId = @kayitId", new { kayitId, durum, bosalanSaat });

    public BeklemeKaydiDto? BeklemeGetir(int kayitId)
        => DbHelper.Getir<BeklemeKaydiDto>(BeklemeSorgusu + " WHERE b.KayitId = @kayitId", new { kayitId });

    public void DegerlendirmeKaydet(int randevuId, byte puan, string? yorum)
        => DbHelper.Calistir(@"
            INSERT dbo.RandevuDegerlendirmeleri (RandevuId, Puan, Yorum) VALUES (@randevuId, @puan, @yorum);",
            new { randevuId, puan, yorum });

    public Dictionary<int, byte> HastaPuanlari(int hastaId)
        => DbHelper.Listele<DegerlendirmeDto>(@"
            SELECT d.RandevuId, d.Puan, d.Yorum, d.Tarih FROM dbo.RandevuDegerlendirmeleri d
            JOIN dbo.Randevular r ON r.RandevuId = d.RandevuId WHERE r.HastaId = @hastaId", new { hastaId })
           .ToDictionary(x => x.RandevuId, x => x.Puan);

    public DegerlendirmeDto? Degerlendirme(int randevuId)
        => DbHelper.Getir<DegerlendirmeDto>("SELECT * FROM dbo.RandevuDegerlendirmeleri WHERE RandevuId = @randevuId", new { randevuId });
}
