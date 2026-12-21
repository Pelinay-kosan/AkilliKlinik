using AkilliKlinik.DAL.Abstract;
using AkilliKlinik.DAL.Infrastructure;
using AkilliKlinik.Entities.Dtos;

namespace AkilliKlinik.DAL.Concrete;

/// <summary>Doktorun reçete şablonları ve haftalık özet sorguları.</summary>
public class DoktorAracRepository : IDoktorAracRepository
{
    public List<ReceteSablonuDto> Sablonlar(int doktorId)
    {
        var sablonlar = DbHelper.Listele<ReceteSablonuDto>(
            "SELECT * FROM dbo.ReceteSablonlari WHERE DoktorId = @doktorId ORDER BY KullanimSayisi DESC, Ad", new { doktorId });
        if (sablonlar.Count == 0) return sablonlar;
        var satirlar = DbHelper.Listele<SablonSatirKaydi>(@"
            SELECT r.SablonId, r.IlacId, i.Ad AS IlacAdi, r.Doz, r.KullanimSekli, r.Adet, r.GunSayisi
            FROM dbo.ReceteSablonIlaclari r
            JOIN dbo.ReceteSablonlari s ON s.SablonId = r.SablonId
            JOIN dbo.Ilaclar i ON i.IlacId = r.IlacId
            WHERE s.DoktorId = @doktorId ORDER BY r.SatirId", new { doktorId });
        foreach (var s in sablonlar)
            s.Satirlar = satirlar.Where(x => x.SablonId == s.SablonId).Select(x => new ReceteSatirDto
            {
                IlacId = x.IlacId, IlacAdi = x.IlacAdi, Doz = x.Doz, KullanimSekli = x.KullanimSekli, Adet = x.Adet, GunSayisi = x.GunSayisi
            }).ToList();
        return sablonlar;
    }

    /// <summary>Aynı adlı şablon varsa satırlarını yeniler, yoksa yenisini açar.</summary>
    public int SablonKaydet(int doktorId, string ad, IEnumerable<ReceteSatirDto> satirlar)
        => DbHelper.Transaction((b, tx) =>
        {
            var id = DbHelper.Skaler<int?>(b, tx, "SELECT SablonId FROM dbo.ReceteSablonlari WHERE DoktorId = @doktorId AND Ad = @ad", new { doktorId, ad })
                     ?? DbHelper.Skaler<int>(b, tx, @"
                        INSERT dbo.ReceteSablonlari (DoktorId, Ad) VALUES (@doktorId, @ad);
                        SELECT CAST(SCOPE_IDENTITY() AS INT);", new { doktorId, ad });
            DbHelper.Calistir(b, tx, "DELETE dbo.ReceteSablonIlaclari WHERE SablonId = @id", new { id });
            foreach (var s in satirlar)
                DbHelper.Calistir(b, tx, @"
                    INSERT dbo.ReceteSablonIlaclari (SablonId, IlacId, Doz, KullanimSekli, Adet, GunSayisi)
                    VALUES (@id, @IlacId, @Doz, @KullanimSekli, @Adet, @GunSayisi)",
                    new { id, s.IlacId, s.Doz, s.KullanimSekli, s.Adet, s.GunSayisi });
            return id;
        });

    public int SablonSil(int sablonId, int doktorId)
        => DbHelper.Calistir("DELETE dbo.ReceteSablonlari WHERE SablonId = @sablonId AND DoktorId = @doktorId", new { sablonId, doktorId });

    public void SablonKullanildi(int sablonId)
        => DbHelper.Calistir("UPDATE dbo.ReceteSablonlari SET KullanimSayisi = KullanimSayisi + 1 WHERE SablonId = @sablonId", new { sablonId });

    public List<GunlukDoktorOzetDto> GunlukOzet(int doktorId, DateTime baslangic, DateTime bitis)
        => DbHelper.Listele<GunlukDoktorOzetDto>(@"
            SELECT CAST(BaslangicZamani AS DATE) AS Gun, COUNT(*) AS Toplam,
                   SUM(CASE WHEN DurumId = 5 THEN 1 ELSE 0 END) AS Tamamlanan,
                   SUM(CASE WHEN DurumId = 6 THEN 1 ELSE 0 END) AS Gelmedi,
                   SUM(CASE WHEN DurumId = 4 THEN 1 ELSE 0 END) AS Iptal
            FROM dbo.Randevular
            WHERE DoktorId = @doktorId AND BaslangicZamani >= @baslangic AND BaslangicZamani < @bitis
            GROUP BY CAST(BaslangicZamani AS DATE)
            ORDER BY Gun", new { doktorId, baslangic, bitis });

    public List<AdSayiDto> EnSikTanilar(int doktorId, DateTime baslangic, DateTime bitis, int adet)
        => DbHelper.Listele<AdSayiDto>(@"
            SELECT TOP (@adet) t.Ad, COUNT(*) AS Sayi
            FROM dbo.MuayeneTanilari mt
            JOIN dbo.Tanilar t     ON t.TaniId = mt.TaniId
            JOIN dbo.Muayeneler m  ON m.MuayeneId = mt.MuayeneId
            JOIN dbo.Randevular r  ON r.RandevuId = m.RandevuId
            WHERE r.DoktorId = @doktorId AND m.MuayeneTarihi >= @baslangic AND m.MuayeneTarihi < @bitis
            GROUP BY t.Ad ORDER BY COUNT(*) DESC, t.Ad", new { doktorId, baslangic, bitis, adet });

    public (decimal? Ortalama, int Sayi) PuanOzeti(int doktorId, DateTime baslangic, DateTime bitis)
    {
        var sayi = DbHelper.Skaler<int>(@"
            SELECT COUNT(*) FROM dbo.RandevuDegerlendirmeleri d JOIN dbo.Randevular r ON r.RandevuId = d.RandevuId
            WHERE r.DoktorId = @doktorId AND r.BaslangicZamani >= @baslangic AND r.BaslangicZamani < @bitis", new { doktorId, baslangic, bitis });
        var ort = DbHelper.Skaler<decimal?>(@"
            SELECT CAST(AVG(CAST(d.Puan AS DECIMAL(4,2))) AS DECIMAL(4,2)) FROM dbo.RandevuDegerlendirmeleri d JOIN dbo.Randevular r ON r.RandevuId = d.RandevuId
            WHERE r.DoktorId = @doktorId AND r.BaslangicZamani >= @baslangic AND r.BaslangicZamani < @bitis", new { doktorId, baslangic, bitis });
        return (ort, sayi);
    }

    public List<DegerlendirmeYorumDto> SonYorumlar(int doktorId, int adet)
        => DbHelper.Listele<DegerlendirmeYorumDto>(@"
            SELECT TOP (@adet) d.Puan, d.Yorum, d.Tarih, k.Ad + N' ' + LEFT(k.Soyad, 1) + N'.' AS HastaAdSoyad
            FROM dbo.RandevuDegerlendirmeleri d
            JOIN dbo.Randevular r    ON r.RandevuId = d.RandevuId
            JOIN dbo.Hastalar h      ON h.HastaId = r.HastaId
            JOIN dbo.Kullanicilar k  ON k.KullaniciId = h.KullaniciId
            WHERE r.DoktorId = @doktorId AND d.Yorum IS NOT NULL
            ORDER BY d.Tarih DESC", new { doktorId, adet });
}

public class DuyuruRepository : IDuyuruRepository
{
    private const string Sorgu = @"
        SELECT d.*, k.Ad + N' ' + k.Soyad AS OlusturanAdSoyad
        FROM dbo.Duyurular d JOIN dbo.Kullanicilar k ON k.KullaniciId = d.OlusturanKullaniciId";

    public List<DuyuruDto> Listele()
        => DbHelper.Listele<DuyuruDto>(Sorgu + " ORDER BY d.AktifMi DESC, d.BaslangicTarihi DESC, d.DuyuruId DESC");

    public List<DuyuruDto> Yayindakiler(byte rolId)
        => DbHelper.Listele<DuyuruDto>(Sorgu + @"
            WHERE d.AktifMi = 1 AND (d.HedefRolId IS NULL OR d.HedefRolId = @rolId)
              AND d.BaslangicTarihi <= CAST(SYSDATETIME() AS DATE)
              AND (d.BitisTarihi IS NULL OR d.BitisTarihi >= CAST(SYSDATETIME() AS DATE))
            ORDER BY d.Onem DESC, d.BaslangicTarihi DESC", new { rolId });

    public int Kaydet(DuyuruDto d)
    {
        if (d.DuyuruId == 0)
            return DbHelper.Skaler<int>(@"
                INSERT dbo.Duyurular (Baslik, Icerik, HedefRolId, Onem, BaslangicTarihi, BitisTarihi, AktifMi, OlusturanKullaniciId)
                VALUES (@Baslik, @Icerik, @HedefRolId, @Onem, @BaslangicTarihi, @BitisTarihi, @AktifMi, @OlusturanKullaniciId);
                SELECT CAST(SCOPE_IDENTITY() AS INT);",
                new { d.Baslik, d.Icerik, d.HedefRolId, d.Onem, BaslangicTarihi = d.BaslangicTarihi.Date, BitisTarihi = d.BitisTarihi?.Date, d.AktifMi, d.OlusturanKullaniciId });
        DbHelper.Calistir(@"
            UPDATE dbo.Duyurular SET Baslik = @Baslik, Icerik = @Icerik, HedefRolId = @HedefRolId, Onem = @Onem,
                   BaslangicTarihi = @BaslangicTarihi, BitisTarihi = @BitisTarihi, AktifMi = @AktifMi
            WHERE DuyuruId = @DuyuruId",
            new { d.DuyuruId, d.Baslik, d.Icerik, d.HedefRolId, d.Onem, BaslangicTarihi = d.BaslangicTarihi.Date, BitisTarihi = d.BitisTarihi?.Date, d.AktifMi });
        return d.DuyuruId;
    }

    public void Sil(int duyuruId) => DbHelper.Calistir("DELETE dbo.Duyurular WHERE DuyuruId = @duyuruId", new { duyuruId });
}

public class LogOkumaRepository : ILogOkumaRepository
{
    public List<IslemLoguDto> Listele(DateTime baslangic, DateTime bitis, int enFazla = 2000)
        => DbHelper.Listele<IslemLoguDto>(@"
            SELECT TOP (@enFazla) l.LogId, l.Tarih, l.KullaniciId, k.Ad + N' ' + k.Soyad AS KullaniciAdSoyad, CASE r.RolAdi WHEN 'Yonetici' THEN N'Yönetici' ELSE r.RolAdi END AS RolAdi, l.Islem, l.Detay
            FROM dbo.IslemLoglari l
            LEFT JOIN dbo.Kullanicilar k ON k.KullaniciId = l.KullaniciId
            LEFT JOIN dbo.Roller r       ON r.RolId = k.RolId
            WHERE l.Tarih >= @baslangic AND l.Tarih < @bitis
            ORDER BY l.Tarih DESC, l.LogId DESC", new { baslangic, bitis, enFazla });
}
