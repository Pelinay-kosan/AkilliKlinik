using AkilliKlinik.DAL.Abstract;
using AkilliKlinik.DAL.Infrastructure;
using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.Entities.Dtos;

namespace AkilliKlinik.DAL.Concrete;

public class StajyerRepository : IStajyerRepository
{
    private const string ListeSorgusu = @"
        SELECT s.StajyerId, s.KullaniciId, s.DoktorId, k.Ad, k.Soyad, k.Eposta, k.Telefon, k.AktifMi,
               s.Okul, s.Donem, s.BaslangicTarihi,
               dk.Ad + N' ' + dk.Soyad AS DoktorAdSoyad, p.Ad AS Poliklinik,
               (SELECT COUNT(*) FROM dbo.StajyerDoktorNotlari n WHERE n.StajyerId = s.StajyerId) AS NotSayisi,
               (SELECT MAX(n.Tarih) FROM dbo.StajyerDoktorNotlari n WHERE n.StajyerId = s.StajyerId) AS SonNotTarihi
        FROM dbo.Stajyerler s
        JOIN dbo.Kullanicilar k  ON k.KullaniciId = s.KullaniciId
        JOIN dbo.Doktorlar d     ON d.DoktorId = s.DoktorId
        JOIN dbo.Kullanicilar dk ON dk.KullaniciId = d.KullaniciId
        JOIN dbo.Poliklinikler p ON p.PoliklinikId = d.PoliklinikId";

    public StajyerListeDto? GetirKullaniciIdIle(int kullaniciId)
        => DbHelper.Getir<StajyerListeDto>(ListeSorgusu + " WHERE s.KullaniciId = @kullaniciId", new { kullaniciId });

    public StajyerListeDto? GetirIdIle(int stajyerId)
        => DbHelper.Getir<StajyerListeDto>(ListeSorgusu + " WHERE s.StajyerId = @stajyerId", new { stajyerId });

    public List<StajyerListeDto> DoktorunStajyerleri(int doktorId)
        => DbHelper.Listele<StajyerListeDto>(ListeSorgusu + " WHERE s.DoktorId = @doktorId AND k.AktifMi = 1 ORDER BY k.Ad, k.Soyad", new { doktorId });

    public List<StajyerListeDto> Listele()
        => DbHelper.Listele<StajyerListeDto>(ListeSorgusu + " ORDER BY dk.Ad, k.Ad, k.Soyad");

    public int Kaydet(Kullanici k, Stajyer s)
        => DbHelper.Transaction((b, tx) =>
        {
            s.KullaniciId = DbHelper.Skaler<int>(b, tx, @"
                INSERT dbo.Kullanicilar (TcKimlikNo, Ad, Soyad, Eposta, Telefon, SifreHash, SifreSalt, RolId)
                VALUES (@TcKimlikNo, @Ad, @Soyad, @Eposta, @Telefon, @SifreHash, @SifreSalt, @RolId);
                SELECT CAST(SCOPE_IDENTITY() AS INT);",
                new { k.TcKimlikNo, k.Ad, k.Soyad, k.Eposta, k.Telefon, k.SifreHash, k.SifreSalt, k.RolId });
            return DbHelper.Skaler<int>(b, tx, @"
                INSERT dbo.Stajyerler (KullaniciId, DoktorId, Okul, Donem, BaslangicTarihi)
                VALUES (@KullaniciId, @DoktorId, @Okul, @Donem, @BaslangicTarihi);
                SELECT CAST(SCOPE_IDENTITY() AS INT);",
                new { s.KullaniciId, s.DoktorId, s.Okul, s.Donem, s.BaslangicTarihi });
        });

    public void DoktorDegistir(int stajyerId, int doktorId)
        => DbHelper.Calistir("UPDATE dbo.Stajyerler SET DoktorId = @doktorId WHERE StajyerId = @stajyerId", new { stajyerId, doktorId });

    public List<StajyerDoktorNotuDto> DoktorNotlari(int stajyerId)
        => DbHelper.Listele<StajyerDoktorNotuDto>(@"
            SELECT n.NotId, n.StajyerId, n.HastaId, k.Ad + N' ' + k.Soyad AS HastaAdSoyad, n.Konu, n.Icerik, n.Tarih
            FROM dbo.StajyerDoktorNotlari n
            LEFT JOIN dbo.Hastalar h     ON h.HastaId = n.HastaId
            LEFT JOIN dbo.Kullanicilar k ON k.KullaniciId = h.KullaniciId
            WHERE n.StajyerId = @stajyerId
            ORDER BY n.Tarih DESC, n.NotId DESC", new { stajyerId });

    public int DoktorNotuEkle(StajyerDoktorNotu n)
        => DbHelper.Skaler<int>(@"
            INSERT dbo.StajyerDoktorNotlari (StajyerId, HastaId, Konu, Icerik) VALUES (@StajyerId, @HastaId, @Konu, @Icerik);
            SELECT CAST(SCOPE_IDENTITY() AS INT);", new { n.StajyerId, n.HastaId, n.Konu, n.Icerik });

    public int DoktorNotuSil(int notId, int doktorId)
        => DbHelper.Calistir(@"
            DELETE n FROM dbo.StajyerDoktorNotlari n
            JOIN dbo.Stajyerler s ON s.StajyerId = n.StajyerId
            WHERE n.NotId = @notId AND s.DoktorId = @doktorId", new { notId, doktorId });

    public List<StajyerHastaDto> DoktorHastalari(int doktorId, int? stajyerId)
        => DbHelper.Listele<StajyerHastaDto>(@"
            SELECT h.HastaId, k.Ad, k.Soyad, k.TcKimlikNo, h.DogumTarihi, h.Cinsiyet, h.KanGrubu,
                   r.RandevuSayisi, r.SonRandevu, r.SiradakiRandevu,
                   (SELECT TOP (1) r2.Sikayet FROM dbo.Randevular r2
                    WHERE r2.HastaId = h.HastaId AND r2.DoktorId = @doktorId AND r2.Sikayet IS NOT NULL
                    ORDER BY r2.BaslangicZamani DESC) AS SonSikayet,
                   c.Icerik AS CalismaNotu, ISNULL(c.GuncellemeTarihi, c.OlusturmaTarihi) AS NotTarihi
            FROM (SELECT HastaId, COUNT(*) AS RandevuSayisi,
                         MAX(CASE WHEN BaslangicZamani <= SYSDATETIME() THEN BaslangicZamani END) AS SonRandevu,
                         MIN(CASE WHEN BaslangicZamani >  SYSDATETIME() AND DurumId IN (1,2,3) THEN BaslangicZamani END) AS SiradakiRandevu
                  FROM dbo.Randevular WHERE DoktorId = @doktorId AND DurumId <> 4
                  GROUP BY HastaId) r
            JOIN dbo.Hastalar h      ON h.HastaId = r.HastaId
            JOIN dbo.Kullanicilar k  ON k.KullaniciId = h.KullaniciId
            LEFT JOIN dbo.StajyerCalismaNotlari c ON c.HastaId = h.HastaId AND c.StajyerId = @stajyerId
            ORDER BY k.Ad, k.Soyad", new { doktorId, stajyerId });

    public void CalismaNotuKaydet(int stajyerId, int hastaId, string? icerik)
    {
        if (string.IsNullOrWhiteSpace(icerik))
        {
            DbHelper.Calistir("DELETE dbo.StajyerCalismaNotlari WHERE StajyerId = @stajyerId AND HastaId = @hastaId", new { stajyerId, hastaId });
            return;
        }
        DbHelper.Calistir(@"
            UPDATE dbo.StajyerCalismaNotlari SET Icerik = @icerik, GuncellemeTarihi = SYSDATETIME()
            WHERE StajyerId = @stajyerId AND HastaId = @hastaId;
            IF @@ROWCOUNT = 0
                INSERT dbo.StajyerCalismaNotlari (StajyerId, HastaId, Icerik) VALUES (@stajyerId, @hastaId, @icerik);",
            new { stajyerId, hastaId, icerik });
    }
}
