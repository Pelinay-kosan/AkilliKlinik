using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.BLL.Sms;
using AkilliKlinik.DAL.Infrastructure;
using AkilliKlinik.Entities.Enums;

namespace AkilliKlinik.Tests;

[Collection("Veritabani")]
public class HastaHizmetTestleri
{
    private const string Sifre = "Demo123!";

    private static void Giris(string eposta) => Assert.True(new AuthManager().GirisYap(eposta, Sifre).Basarili);
    private static void Cikis() => new AuthManager().CikisYap();

    private static DateTime SonrakiSali()
    {
        var gun = DateTime.Today.AddDays(1);
        while (gun.DayOfWeek != DayOfWeek.Tuesday) gun = gun.AddDays(1);
        return gun;
    }

    [VeritabaniFact]
    public void BeklemeListesi_IptalOlunca_SiradakiHastayaSmsVeBildirimGider()
    {
        var gun = SonrakiSali();
        const int doktorId = 4;

        // 1) Pelin randevu alır
        Giris("pelin.yildiz@klinik.com");
        var rm = new RandevuManager();
        var bos = rm.MusaitSlotlar(doktorId, gun).Veri!.Where(s => !s.Dolu && s.SlotBaslangic.Hour >= 14).First();
        var al = rm.RandevuAl(doktorId, bos.SlotBaslangic, "Test", null);
        Assert.True(al.Basarili, al.Mesaj);
        Cikis();

        // 2) Merve o gün için bekleme listesine girer (iki kez giremez)
        Giris("merve.gunes@mail.com");
        var hm = new HastaHizmetManager();
        var ekle = hm.BeklemeListesineEkle(doktorId, gun);
        Assert.True(ekle.Basarili, ekle.Mesaj);
        Assert.False(hm.BeklemeListesineEkle(doktorId, gun).Basarili);
        Assert.False(hm.BeklemeListesineEkle(doktorId, DateTime.Today.AddDays(-1)).Basarili);
        Cikis();

        // 3) Pelin iptal eder → Merve'ye SMS
        Giris("pelin.yildiz@klinik.com");
        string? sms = null;
        void Dinle(object? _, SmsGonderildiEventArgs e) { if (e.Mesaj.Contains("Merve Güneş")) sms = e.Mesaj; }
        SimuleSmsGonderici.Ornek.SmsGonderildi += Dinle;
        var iptal = new RandevuManager().Iptal(al.Veri, "test");
        SimuleSmsGonderici.Ornek.SmsGonderildi -= Dinle;
        Assert.True(iptal.Basarili, iptal.Mesaj);
        Assert.Contains("Merve Güneş", iptal.Mesaj);
        Assert.NotNull(sms);
        Assert.Contains(bos.SlotBaslangic.ToString("HH:mm"), sms);
        Cikis();

        // 4) Merve'nin listesinde "yer açıldı", zilde bildirim var
        Giris("merve.gunes@mail.com");
        var kayit = new HastaHizmetManager().BeklemeListem().Veri!.Single(k => k.KayitId == ekle.Veri);
        Assert.Equal(1, kayit.Durum);
        Assert.Equal(bos.SlotBaslangic, kayit.BosalanSaat);
        Assert.Contains(new BildirimManager().YenileriAl(), b => b.Baslik.Contains("boşaldı"));
        Cikis();
    }

    [VeritabaniFact]
    public void Degerlendirme_YalnizcaTamamlananVeBirKez()
    {
        Giris("pelin.yildiz@klinik.com");
        try
        {
            var hm = new HastaHizmetManager();
            var randevular = new RandevuManager().Randevularim().Veri!;
            var tamamlanan = randevular.FirstOrDefault(r => r.DurumId == RandevuDurum.Tamamlandi && r.Puan == null);
            var yaklasan = randevular.FirstOrDefault(r => r.DurumId != RandevuDurum.Tamamlandi);
            if (yaklasan != null) Assert.False(hm.Degerlendir(yaklasan.RandevuId, 5, null).Basarili);
            if (tamamlanan == null)
            {
                // Demo verisinde puanlanmamış tamamlanan randevu yoksa birini açalım
                var id = DbHelper.Skaler<int>(@"SELECT TOP 1 r.RandevuId FROM dbo.Randevular r JOIN dbo.Hastalar h ON h.HastaId = r.HastaId
                    JOIN dbo.Kullanicilar k ON k.KullaniciId = h.KullaniciId WHERE k.Eposta = 'pelin.yildiz@klinik.com' AND r.DurumId = 5");
                DbHelper.Calistir("DELETE dbo.RandevuDegerlendirmeleri WHERE RandevuId = @id", new { id });
                tamamlanan = new RandevuManager().Randevularim().Veri!.Single(r => r.RandevuId == id);
            }
            Assert.False(hm.Degerlendir(tamamlanan.RandevuId, 6, null).Basarili);
            var d = hm.Degerlendir(tamamlanan.RandevuId, 4, "Güzeldi");
            Assert.True(d.Basarili, d.Mesaj);
            Assert.False(hm.Degerlendir(tamamlanan.RandevuId, 5, null).Basarili);
            Assert.Equal((byte)4, new RandevuManager().Randevularim().Veri!.Single(r => r.RandevuId == tamamlanan.RandevuId).Puan);
        }
        finally { Cikis(); }
    }

    [VeritabaniFact]
    public void SaglikGecmisi_YalnizcaKendiRaporunuAcar()
    {
        Giris("pelin.yildiz@klinik.com");
        int benimMuayenem;
        try
        {
            var hm = new HastaHizmetManager();
            var gecmis = hm.SaglikGecmisim();
            Assert.True(gecmis.Basarili, gecmis.Mesaj);
            Assert.NotEmpty(gecmis.Veri!);
            benimMuayenem = gecmis.Veri![0].MuayeneId;
            var rapor = hm.MuayeneRaporum(benimMuayenem);
            Assert.True(rapor.Basarili, rapor.Mesaj);
            Assert.Equal("Pelin Yıldız", rapor.Veri!.HastaAdSoyad);
        }
        finally { Cikis(); }

        Giris("emre.polat@mail.com");
        try { Assert.False(new HastaHizmetManager().MuayeneRaporum(benimMuayenem).Basarili); }
        finally { Cikis(); }
    }
}
