using AkilliKlinik.DAL.Abstract;
using AkilliKlinik.DAL.Infrastructure;
using AkilliKlinik.Entities.Dtos;

namespace AkilliKlinik.DAL.Concrete;

/// <summary>Yönetici dashboard'u ve raporlar için toplu sorgular. Bitiş tarihi dahil değildir (bitis = son gün + 1).</summary>
public class RaporRepository : IRaporRepository
{
    public DashboardOzetDto Ozet(DateTime baslangic, DateTime bitis)
        => DbHelper.Getir<DashboardOzetDto>(@"
            DECLARE @bugun DATE = CAST(SYSDATETIME() AS DATE);
            SELECT
              (SELECT COUNT(*) FROM dbo.Randevular WHERE CAST(BaslangicZamani AS DATE) = @bugun AND DurumId <> 4) AS BugunRandevu,
              (SELECT COUNT(*) FROM dbo.Randevular WHERE CAST(BaslangicZamani AS DATE) = @bugun AND DurumId = 3) AS BugunOnaylanan,
              (SELECT COUNT(*) FROM dbo.Randevular WHERE BaslangicZamani >= @baslangic AND BaslangicZamani < @bitis AND DurumId <> 4) AS AyRandevu,
              (SELECT CAST(ISNULL(100.0 * SUM(CASE WHEN DurumId = 6 THEN 1 ELSE 0 END)
                                  / NULLIF(SUM(CASE WHEN DurumId IN (5,6) THEN 1 ELSE 0 END), 0), 0) AS DECIMAL(5,2))
                 FROM dbo.Randevular WHERE BaslangicZamani >= @baslangic AND BaslangicZamani < @bitis) AS GelmemeYuzdesi,
              (SELECT COUNT(*) FROM dbo.Doktorlar d JOIN dbo.Kullanicilar k ON k.KullaniciId = d.KullaniciId WHERE k.AktifMi = 1) AS AktifDoktor,
              (SELECT COUNT(*) FROM dbo.Hastalar) AS ToplamHasta", new { baslangic, bitis }) ?? new DashboardOzetDto();

    public List<PoliklinikYogunlukDto> PoliklinikYogunluk(DateTime baslangic, DateTime bitis)
        => DbHelper.Listele<PoliklinikYogunlukDto>(@"
            SELECT p.Ad AS Poliklinik, p.Renk, COUNT(r.RandevuId) AS RandevuSayisi
            FROM dbo.Poliklinikler p
            LEFT JOIN dbo.Doktorlar d ON d.PoliklinikId = p.PoliklinikId
            LEFT JOIN dbo.Randevular r ON r.DoktorId = d.DoktorId AND r.DurumId <> 4
                                      AND r.BaslangicZamani >= @baslangic AND r.BaslangicZamani < @bitis
            WHERE p.AktifMi = 1
            GROUP BY p.Ad, p.Renk
            ORDER BY RandevuSayisi DESC", new { baslangic, bitis });

    public List<GelmemeOraniDto> GelmemeOrani(DateTime baslangic, DateTime bitis)
        => DbHelper.Listele<GelmemeOraniDto>(@"
            SELECT Poliklinik,
                   SUM(CASE WHEN DurumId = 5 THEN 1 ELSE 0 END) AS Gelen,
                   SUM(CASE WHEN DurumId = 6 THEN 1 ELSE 0 END) AS Gelmeyen,
                   CAST(ISNULL(100.0 * SUM(CASE WHEN DurumId = 6 THEN 1 ELSE 0 END)
                        / NULLIF(SUM(CASE WHEN DurumId IN (5,6) THEN 1 ELSE 0 END), 0), 0) AS DECIMAL(5,2)) AS GelmemeYuzdesi
            FROM dbo.vw_RandevuDetay
            WHERE BaslangicZamani >= @baslangic AND BaslangicZamani < @bitis
            GROUP BY Poliklinik
            ORDER BY GelmemeYuzdesi DESC", new { baslangic, bitis });

    public List<GunlukRandevuDto> GunlukRandevu(DateTime baslangic, DateTime bitis)
        => DbHelper.Listele<GunlukRandevuDto>(@"
            SELECT CAST(BaslangicZamani AS DATE) AS Tarih, COUNT(*) AS RandevuSayisi
            FROM dbo.Randevular
            WHERE BaslangicZamani >= @baslangic AND BaslangicZamani < @bitis AND DurumId <> 4
            GROUP BY CAST(BaslangicZamani AS DATE)
            ORDER BY Tarih", new { baslangic, bitis });

    /// <summary>Durum başına randevu sayısı; görünüm kullanılmadan, yalnızca sayılar.</summary>
    public List<DurumSayiDto> DurumDagilimi(DateTime baslangic, DateTime bitis)
        => DbHelper.Listele<DurumSayiDto>(@"
            SELECT r.DurumId, d.Ad AS Durum, COUNT(*) AS Adet
            FROM dbo.Randevular r
            JOIN dbo.RandevuDurumlari d ON d.DurumId = r.DurumId
            WHERE r.BaslangicZamani >= @baslangic AND r.BaslangicZamani < @bitis
            GROUP BY r.DurumId, d.Ad", new { baslangic, bitis });
}
