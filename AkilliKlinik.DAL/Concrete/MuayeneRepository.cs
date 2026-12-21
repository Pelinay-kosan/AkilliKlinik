using AkilliKlinik.DAL.Abstract;
using AkilliKlinik.DAL.Infrastructure;
using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.Entities.Enums;

namespace AkilliKlinik.DAL.Concrete;

public class MuayeneRepository : IMuayeneRepository
{
    public Muayene? GetirRandevuIdIle(int randevuId)
        => DbHelper.Getir<Muayene>("SELECT * FROM dbo.Muayeneler WHERE RandevuId = @randevuId", new { randevuId });

    public List<Tani> Tanilar() => DbHelper.Listele<Tani>("SELECT * FROM dbo.Tanilar ORDER BY IcdKodu");

    public List<Ilac> Ilaclar() => DbHelper.Listele<Ilac>("SELECT * FROM dbo.Ilaclar ORDER BY Ad");

    public int Kaydet(MuayeneKayitDto k, string? receteNo)
        => DbHelper.Transaction((b, tx) =>
        {
            // Muayene varsa güncelle (doktor notunu sonradan düzeltebilir), yoksa ekle
            var muayeneId = DbHelper.Skaler<int?>(b, tx,
                "SELECT MuayeneId FROM dbo.Muayeneler WHERE RandevuId = @RandevuId", new { k.RandevuId });

            if (muayeneId is null)
            {
                muayeneId = DbHelper.Skaler<int>(b, tx, @"
                    INSERT dbo.Muayeneler (RandevuId, Sikayet, Bulgular, Notlar) VALUES (@RandevuId, @Sikayet, @Bulgular, @Notlar);
                    SELECT CAST(SCOPE_IDENTITY() AS INT);", new { k.RandevuId, k.Sikayet, k.Bulgular, k.Notlar });
            }
            else
            {
                DbHelper.Calistir(b, tx, @"
                    UPDATE dbo.Muayeneler SET Sikayet = @Sikayet, Bulgular = @Bulgular, Notlar = @Notlar WHERE MuayeneId = @muayeneId;
                    DELETE dbo.MuayeneTanilari WHERE MuayeneId = @muayeneId;
                    DELETE dbo.ReceteIlaclari WHERE ReceteId IN (SELECT ReceteId FROM dbo.Receteler WHERE MuayeneId = @muayeneId);",
                    new { muayeneId, k.Sikayet, k.Bulgular, k.Notlar });
            }

            foreach (var taniId in k.TaniIdleri.Distinct())
                DbHelper.Calistir(b, tx, "INSERT dbo.MuayeneTanilari (MuayeneId, TaniId, AnaTaniMi) VALUES (@muayeneId, @taniId, @ana)",
                    new { muayeneId, taniId, ana = taniId == k.AnaTaniId });

            if (k.ReceteSatirlari.Count > 0 && receteNo != null)
            {
                var receteId = DbHelper.Skaler<int?>(b, tx, "SELECT ReceteId FROM dbo.Receteler WHERE MuayeneId = @muayeneId", new { muayeneId })
                    ?? DbHelper.Skaler<int>(b, tx, @"
                        INSERT dbo.Receteler (MuayeneId, ReceteNo) VALUES (@muayeneId, @receteNo);
                        SELECT CAST(SCOPE_IDENTITY() AS INT);", new { muayeneId, receteNo });

                foreach (var s in k.ReceteSatirlari)
                    DbHelper.Calistir(b, tx, @"
                        INSERT dbo.ReceteIlaclari (ReceteId, IlacId, Doz, KullanimSekli, Adet, GunSayisi)
                        VALUES (@receteId, @IlacId, @Doz, @KullanimSekli, @Adet, @GunSayisi)",
                        new { receteId, s.IlacId, s.Doz, s.KullanimSekli, s.Adet, s.GunSayisi });
            }

            DbHelper.Calistir(b, tx, "UPDATE dbo.Randevular SET DurumId = @durum, GuncellemeTarihi = SYSDATETIME() WHERE RandevuId = @RandevuId",
                new { k.RandevuId, durum = RandevuDurum.Tamamlandi });

            return muayeneId.Value;
        });

    public List<int> MuayeneTanilari(int muayeneId)
        => DbHelper.Listele<MuayeneTanisi>("SELECT * FROM dbo.MuayeneTanilari WHERE MuayeneId = @muayeneId ORDER BY AnaTaniMi DESC",
            new { muayeneId }).Select(t => t.TaniId).ToList();

    public List<ReceteSatirDto> ReceteSatirlari(int muayeneId)
        => DbHelper.Listele<ReceteSatirDto>(@"
            SELECT ri.IlacId, i.Ad AS IlacAdi, ri.Doz, ri.KullanimSekli, ri.Adet, ri.GunSayisi
            FROM dbo.Receteler r
            JOIN dbo.ReceteIlaclari ri ON ri.ReceteId = r.ReceteId
            JOIN dbo.Ilaclar i ON i.IlacId = ri.IlacId
            WHERE r.MuayeneId = @muayeneId ORDER BY ri.ReceteIlacId", new { muayeneId });

    public MuayeneOzetiDto? Ozet(int muayeneId)
    {
        var ozet = DbHelper.Getir<MuayeneOzetiDto>(@"
            SELECT m.MuayeneId, v.HastaId, m.MuayeneTarihi, v.HastaAdSoyad, v.HastaTc, h.DogumTarihi AS HastaDogumTarihi,
                   v.DoktorAdSoyad, v.Poliklinik, m.Sikayet, m.Bulgular, m.Notlar,
                   (SELECT TOP 1 ReceteNo FROM dbo.Receteler WHERE MuayeneId = m.MuayeneId) AS ReceteNo
            FROM dbo.Muayeneler m
            JOIN dbo.vw_RandevuDetay v ON v.RandevuId = m.RandevuId
            JOIN dbo.Hastalar h ON h.HastaId = v.HastaId
            WHERE m.MuayeneId = @muayeneId", new { muayeneId });
        if (ozet == null) return null;

        ozet.Tanilar = DbHelper.Listele<Tani>(@"
            SELECT t.* FROM dbo.MuayeneTanilari mt JOIN dbo.Tanilar t ON t.TaniId = mt.TaniId
            WHERE mt.MuayeneId = @muayeneId ORDER BY mt.AnaTaniMi DESC", new { muayeneId }).Select(t => t.Gorunen).ToList();
        ozet.Ilaclar = ReceteSatirlari(muayeneId);
        ozet.Alerjiler = DbHelper.Listele<HastaSaglikBilgisi>(@"
            SELECT s.* FROM dbo.HastaSaglikBilgileri s
            JOIN dbo.Randevular r ON r.HastaId = s.HastaId
            JOIN dbo.Muayeneler m ON m.RandevuId = r.RandevuId
            WHERE m.MuayeneId = @muayeneId AND s.Tur = 'Alerji'", new { muayeneId }).Select(a => a.Ad).ToList();
        return ozet;
    }

    public List<HastaGecmisDto> HastaGecmisi(int hastaId)
        => DbHelper.Listele<HastaGecmisDto>(@"
            SELECT m.MuayeneId, m.RandevuId, m.MuayeneTarihi, v.Poliklinik, v.PoliklinikRenk, v.DoktorAdSoyad, m.Notlar,
                   (SELECT TOP 1 rc.ReceteNo FROM dbo.Receteler rc WHERE rc.MuayeneId = m.MuayeneId) AS ReceteNo,
                   (SELECT COUNT(*) FROM dbo.Receteler rc JOIN dbo.ReceteIlaclari ri ON ri.ReceteId = rc.ReceteId
                     WHERE rc.MuayeneId = m.MuayeneId) AS IlacSayisi,
                   (SELECT STRING_AGG(t.IcdKodu + ' ' + t.Ad, ', ')
                      FROM dbo.MuayeneTanilari mt JOIN dbo.Tanilar t ON t.TaniId = mt.TaniId
                     WHERE mt.MuayeneId = m.MuayeneId) AS Tanilar
            FROM dbo.Muayeneler m
            JOIN dbo.vw_RandevuDetay v ON v.RandevuId = m.RandevuId
            WHERE v.HastaId = @hastaId
            ORDER BY m.MuayeneTarihi DESC", new { hastaId });

    public int BugunkuReceteSayisi()
        => DbHelper.Skaler<int>("SELECT COUNT(*) FROM dbo.Receteler WHERE CAST(Tarih AS DATE) = CAST(SYSDATETIME() AS DATE)");
}
