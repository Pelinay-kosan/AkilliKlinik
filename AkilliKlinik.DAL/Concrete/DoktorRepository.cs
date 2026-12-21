using AkilliKlinik.DAL.Abstract;
using AkilliKlinik.DAL.Infrastructure;
using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.Entities.Dtos;

namespace AkilliKlinik.DAL.Concrete;

public class DoktorRepository : IDoktorRepository
{
    private const string ListeSorgusu = @"
        SELECT d.DoktorId, d.KullaniciId, d.Unvan, k.Ad, k.Soyad, d.PoliklinikId, p.Ad AS Poliklinik,
               d.MuayeneSuresiDk, k.Eposta, k.Telefon, k.AktifMi
        FROM dbo.Doktorlar d
        JOIN dbo.Kullanicilar k  ON k.KullaniciId = d.KullaniciId
        JOIN dbo.Poliklinikler p ON p.PoliklinikId = d.PoliklinikId";

    public Doktor? GetirKullaniciIdIle(int kullaniciId)
        => DbHelper.Getir<Doktor>("SELECT * FROM dbo.Doktorlar WHERE KullaniciId = @kullaniciId", new { kullaniciId });

    public Doktor? GetirIdIle(int doktorId)
        => DbHelper.Getir<Doktor>("SELECT * FROM dbo.Doktorlar WHERE DoktorId = @doktorId", new { doktorId });

    public DoktorListeDto? GetirListeDto(int doktorId)
        => DbHelper.Getir<DoktorListeDto>(ListeSorgusu + " WHERE d.DoktorId = @doktorId", new { doktorId });

    public List<DoktorListeDto> Listele(int? poliklinikId = null, bool sadeceAktif = true)
        => DbHelper.Listele<DoktorListeDto>(ListeSorgusu + @"
            WHERE (@poliklinikId IS NULL OR d.PoliklinikId = @poliklinikId)
              AND (@sadeceAktif = 0 OR k.AktifMi = 1)
            ORDER BY p.Ad, k.Ad", new { poliklinikId, sadeceAktif });

    public void Guncelle(Doktor d)
        => DbHelper.Calistir(@"
            UPDATE dbo.Doktorlar SET PoliklinikId = @PoliklinikId, Unvan = @Unvan, MuayeneSuresiDk = @MuayeneSuresiDk
            WHERE DoktorId = @DoktorId", new { d.DoktorId, d.PoliklinikId, d.Unvan, d.MuayeneSuresiDk });

    public List<DoktorCalismaSaati> CalismaSaatleri(int doktorId)
        => DbHelper.Listele<DoktorCalismaSaati>(
            "SELECT * FROM dbo.DoktorCalismaSaatleri WHERE DoktorId = @doktorId ORDER BY Gun", new { doktorId });

    public void CalismaSaatleriKaydet(int doktorId, IEnumerable<DoktorCalismaSaati> saatler)
        => DbHelper.Transaction((b, tx) =>
        {
            DbHelper.Calistir(b, tx, "DELETE dbo.DoktorCalismaSaatleri WHERE DoktorId = @doktorId", new { doktorId });
            foreach (var s in saatler)
            {
                DbHelper.Calistir(b, tx, @"
                    INSERT dbo.DoktorCalismaSaatleri (DoktorId, Gun, BaslangicSaati, BitisSaati, OgleArasiBaslangic, OgleArasiBitis)
                    VALUES (@doktorId, @Gun, @BaslangicSaati, @BitisSaati, @OgleArasiBaslangic, @OgleArasiBitis)",
                    new { doktorId, s.Gun, s.BaslangicSaati, s.BitisSaati, s.OgleArasiBaslangic, s.OgleArasiBitis });
            }
            return 0;
        });

    public List<DoktorIzni> Izinler(int doktorId)
        => DbHelper.Listele<DoktorIzni>(
            "SELECT * FROM dbo.DoktorIzinleri WHERE DoktorId = @doktorId ORDER BY BaslangicTarihi DESC", new { doktorId });

    public int IzinEkle(DoktorIzni i)
        => DbHelper.Skaler<int>(@"
            INSERT dbo.DoktorIzinleri (DoktorId, BaslangicTarihi, BitisTarihi, Aciklama)
            VALUES (@DoktorId, @BaslangicTarihi, @BitisTarihi, @Aciklama);
            SELECT CAST(SCOPE_IDENTITY() AS INT);", new { i.DoktorId, i.BaslangicTarihi, i.BitisTarihi, i.Aciklama });

    public void IzinSil(int izinId)
        => DbHelper.Calistir("DELETE dbo.DoktorIzinleri WHERE IzinId = @izinId", new { izinId });
}
