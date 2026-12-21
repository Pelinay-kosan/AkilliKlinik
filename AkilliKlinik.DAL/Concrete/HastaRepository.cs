using AkilliKlinik.DAL.Abstract;
using AkilliKlinik.DAL.Infrastructure;
using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.Entities.Dtos;

namespace AkilliKlinik.DAL.Concrete;

public class HastaRepository : IHastaRepository
{
    private const string ListeSorgusu = @"
        SELECT h.HastaId, h.KullaniciId, k.TcKimlikNo, k.Ad, k.Soyad, k.Telefon, k.Eposta,
               h.DogumTarihi, h.Cinsiyet, h.KanGrubu
        FROM dbo.Hastalar h JOIN dbo.Kullanicilar k ON k.KullaniciId = h.KullaniciId";

    public Hasta? GetirKullaniciIdIle(int kullaniciId)
        => DbHelper.Getir<Hasta>("SELECT * FROM dbo.Hastalar WHERE KullaniciId = @kullaniciId", new { kullaniciId });

    public Hasta? GetirIdIle(int hastaId)
        => DbHelper.Getir<Hasta>("SELECT * FROM dbo.Hastalar WHERE HastaId = @hastaId", new { hastaId });

    public HastaListeDto? GetirListeDto(int hastaId)
        => DbHelper.Getir<HastaListeDto>(ListeSorgusu + " WHERE h.HastaId = @hastaId", new { hastaId });

    public List<HastaListeDto> Listele()
        => DbHelper.Listele<HastaListeDto>(ListeSorgusu + " ORDER BY k.Ad, k.Soyad");

    public void Guncelle(Hasta h)
        => DbHelper.Calistir(@"
            UPDATE dbo.Hastalar SET DogumTarihi = @DogumTarihi, Cinsiyet = @Cinsiyet, KanGrubu = @KanGrubu, Adres = @Adres,
                   AcilDurumKisi = @AcilDurumKisi, AcilDurumTelefon = @AcilDurumTelefon
            WHERE HastaId = @HastaId",
            new { h.HastaId, h.DogumTarihi, h.Cinsiyet, h.KanGrubu, h.Adres, h.AcilDurumKisi, h.AcilDurumTelefon });

    public List<HastaSaglikBilgisi> SaglikBilgileri(int hastaId)
        => DbHelper.Listele<HastaSaglikBilgisi>(
            "SELECT * FROM dbo.HastaSaglikBilgileri WHERE HastaId = @hastaId ORDER BY Tur, Ad", new { hastaId });

    public int SaglikBilgisiEkle(HastaSaglikBilgisi b)
        => DbHelper.Skaler<int>(@"
            INSERT dbo.HastaSaglikBilgileri (HastaId, Tur, Ad, Aciklama) VALUES (@HastaId, @Tur, @Ad, @Aciklama);
            SELECT CAST(SCOPE_IDENTITY() AS INT);", new { b.HastaId, b.Tur, b.Ad, b.Aciklama });

    public void SaglikBilgisiSil(int bilgiId)
        => DbHelper.Calistir("DELETE dbo.HastaSaglikBilgileri WHERE BilgiId = @bilgiId", new { bilgiId });
}
