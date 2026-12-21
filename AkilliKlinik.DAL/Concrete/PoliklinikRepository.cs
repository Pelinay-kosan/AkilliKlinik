using AkilliKlinik.DAL.Abstract;
using AkilliKlinik.DAL.Infrastructure;
using AkilliKlinik.Entities.Concrete;

namespace AkilliKlinik.DAL.Concrete;

public class PoliklinikRepository : IPoliklinikRepository
{
    public List<Poliklinik> Listele(bool sadeceAktif = true)
        => DbHelper.Listele<Poliklinik>(
            "SELECT * FROM dbo.Poliklinikler WHERE @sadeceAktif = 0 OR AktifMi = 1 ORDER BY Ad", new { sadeceAktif });

    public Poliklinik? GetirAdIle(string ad)
        => DbHelper.Getir<Poliklinik>("SELECT * FROM dbo.Poliklinikler WHERE Ad = @ad", new { ad });

    public int Ekle(Poliklinik p)
        => DbHelper.Skaler<int>(@"
            INSERT dbo.Poliklinikler (Ad, Aciklama, Renk, AktifMi) VALUES (@Ad, @Aciklama, @Renk, @AktifMi);
            SELECT CAST(SCOPE_IDENTITY() AS INT);", new { p.Ad, p.Aciklama, p.Renk, p.AktifMi });

    public void Guncelle(Poliklinik p)
        => DbHelper.Calistir(@"
            UPDATE dbo.Poliklinikler SET Ad = @Ad, Aciklama = @Aciklama, Renk = @Renk, AktifMi = @AktifMi
            WHERE PoliklinikId = @PoliklinikId", new { p.PoliklinikId, p.Ad, p.Aciklama, p.Renk, p.AktifMi });
}
