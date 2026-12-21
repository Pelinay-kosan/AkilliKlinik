using AkilliKlinik.DAL.Abstract;
using AkilliKlinik.DAL.Infrastructure;
using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.Entities.Enums;
using Microsoft.Data.SqlClient;

namespace AkilliKlinik.DAL.Concrete;

public class KullaniciRepository : IKullaniciRepository
{
    public Kullanici? GetirEpostaIle(string eposta)
        => DbHelper.Getir<Kullanici>("SELECT * FROM dbo.Kullanicilar WHERE Eposta = @eposta", new { eposta });

    public Kullanici? GetirIdIle(int kullaniciId)
        => DbHelper.Getir<Kullanici>("SELECT * FROM dbo.Kullanicilar WHERE KullaniciId = @kullaniciId", new { kullaniciId });

    public bool EpostaVarMi(string eposta)
        => DbHelper.Skaler<int>("SELECT COUNT(*) FROM dbo.Kullanicilar WHERE Eposta = @eposta", new { eposta }) > 0;

    public bool TcVarMi(string tcKimlikNo)
        => DbHelper.Skaler<int>("SELECT COUNT(*) FROM dbo.Kullanicilar WHERE TcKimlikNo = @tcKimlikNo", new { tcKimlikNo }) > 0;

    public int HastaKaydet(Kullanici k, Hasta h)
        => DbHelper.Transaction((b, tx) =>
        {
            h.KullaniciId = KullaniciEkle(b, tx, k);
            return DbHelper.Skaler<int>(b, tx, @"
                INSERT dbo.Hastalar (KullaniciId, DogumTarihi, Cinsiyet, KanGrubu, Adres, AcilDurumKisi, AcilDurumTelefon)
                VALUES (@KullaniciId, @DogumTarihi, @Cinsiyet, @KanGrubu, @Adres, @AcilDurumKisi, @AcilDurumTelefon);
                SELECT CAST(SCOPE_IDENTITY() AS INT);",
                new { h.KullaniciId, h.DogumTarihi, h.Cinsiyet, h.KanGrubu, h.Adres, h.AcilDurumKisi, h.AcilDurumTelefon });
        });

    public int DoktorKaydet(Kullanici k, Doktor d)
        => DbHelper.Transaction((b, tx) =>
        {
            d.KullaniciId = KullaniciEkle(b, tx, k);
            var doktorId = DbHelper.Skaler<int>(b, tx, @"
                INSERT dbo.Doktorlar (KullaniciId, PoliklinikId, Unvan, MuayeneSuresiDk)
                VALUES (@KullaniciId, @PoliklinikId, @Unvan, @MuayeneSuresiDk);
                SELECT CAST(SCOPE_IDENTITY() AS INT);",
                new { d.KullaniciId, d.PoliklinikId, d.Unvan, d.MuayeneSuresiDk });

            // Yeni doktora varsayılan hafta içi 09:00-17:00 çalışma planı
            DbHelper.Calistir(b, tx, @"
                INSERT dbo.DoktorCalismaSaatleri (DoktorId, Gun, BaslangicSaati, BitisSaati, OgleArasiBaslangic, OgleArasiBitis)
                SELECT @doktorId, g, '09:00', '17:00', '12:00', '13:00' FROM (VALUES (1),(2),(3),(4),(5)) v(g);",
                new { doktorId });
            return doktorId;
        });

    public int YoneticiKaydet(Kullanici k)
        => DbHelper.Transaction((b, tx) => KullaniciEkle(b, tx, k));

    private static int KullaniciEkle(SqlConnection b, SqlTransaction tx, Kullanici k)
        => DbHelper.Skaler<int>(b, tx, @"
            INSERT dbo.Kullanicilar (TcKimlikNo, Ad, Soyad, Eposta, Telefon, SifreHash, SifreSalt, RolId)
            VALUES (@TcKimlikNo, @Ad, @Soyad, @Eposta, @Telefon, @SifreHash, @SifreSalt, @RolId);
            SELECT CAST(SCOPE_IDENTITY() AS INT);",
            new { k.TcKimlikNo, k.Ad, k.Soyad, k.Eposta, k.Telefon, k.SifreHash, k.SifreSalt, k.RolId });

    public void SonGirisGuncelle(int kullaniciId)
        => DbHelper.Calistir("UPDATE dbo.Kullanicilar SET SonGirisTarihi = SYSDATETIME() WHERE KullaniciId = @kullaniciId", new { kullaniciId });

    public void SifreGuncelle(int kullaniciId, string hash, string salt)
        => DbHelper.Calistir("UPDATE dbo.Kullanicilar SET SifreHash = @hash, SifreSalt = @salt WHERE KullaniciId = @kullaniciId",
            new { kullaniciId, hash, salt });

    public void AktiflikDegistir(int kullaniciId, bool aktif)
        => DbHelper.Calistir("UPDATE dbo.Kullanicilar SET AktifMi = @aktif WHERE KullaniciId = @kullaniciId", new { kullaniciId, aktif });

    public void IletisimGuncelle(int kullaniciId, string eposta, string telefon)
        => DbHelper.Calistir("UPDATE dbo.Kullanicilar SET Eposta = @eposta, Telefon = @telefon WHERE KullaniciId = @kullaniciId",
            new { kullaniciId, eposta, telefon });

    public List<KullaniciListeDto> Listele(Rol? rol = null)
        => DbHelper.Listele<KullaniciListeDto>(@"
            SELECT k.KullaniciId, k.TcKimlikNo, k.Ad, k.Soyad, k.Eposta, k.Telefon, k.RolId, CASE r.RolAdi WHEN 'Yonetici' THEN N'Yönetici' ELSE r.RolAdi END AS RolAdi,
                   k.AktifMi, k.OlusturmaTarihi, k.SonGirisTarihi
            FROM dbo.Kullanicilar k JOIN dbo.Roller r ON r.RolId = k.RolId
            WHERE @rol IS NULL OR k.RolId = @rol
            ORDER BY k.RolId DESC, k.Ad, k.Soyad", new { rol });
}
