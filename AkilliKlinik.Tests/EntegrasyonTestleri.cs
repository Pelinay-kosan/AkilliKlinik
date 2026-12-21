using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.BLL.Security;
using AkilliKlinik.BLL.Sms;
using AkilliKlinik.DAL.Infrastructure;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.Entities.Enums;

namespace AkilliKlinik.Tests;

/// <summary>
/// Gerçek AkilliKlinikDB üzerinde uçtan uca senaryolar. Çalıştırmak için ortam değişkeni:
///   AKILLIKLINIK_TEST_DB = "Server=...;Database=AkilliKlinikDB;..."
/// Yoksa testler atlanır. Testler veritabanına kayıt ekler; demo verisi sonra yeniden yüklenebilir.
/// </summary>
public sealed class VeritabaniFactAttribute : FactAttribute
{
    public VeritabaniFactAttribute()
    {
        var baglanti = Environment.GetEnvironmentVariable("AKILLIKLINIK_TEST_DB");
        if (string.IsNullOrEmpty(baglanti)) Skip = "AKILLIKLINIK_TEST_DB tanımlı değil.";
        else DbHelper.BaglantiCumlesi = baglanti;
    }
}

[CollectionDefinition("Veritabani", DisableParallelization = true)]
public class VeritabaniKoleksiyonu { }

[Collection("Veritabani")]
public class EntegrasyonTestleri
{
    private const string Sifre = "Demo123!";

    private static DateTime SonrakiPazartesi(int saat, int dakika = 0)
    {
        var gun = DateTime.Today.AddDays(1);
        while (gun.DayOfWeek != DayOfWeek.Monday) gun = gun.AddDays(1);
        return gun.AddHours(saat).AddMinutes(dakika);
    }

    [VeritabaniFact]
    public void Kurulum_ScriptlerleSifirdanKurar()
    {
        var klasor = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../Database"));
        VeritabaniKurulum.Kur(klasor, sifirla: true);
        Assert.False(VeritabaniKurulum.VeritabaniEksikMi());
        Assert.True(new AuthManager().GirisYap("selin.aydin@klinik.com", Sifre).Basarili);
        new AuthManager().CikisYap();
    }

    [VeritabaniFact]
    public void Giris_DogruVeYanlisSifre()
    {
        var auth = new AuthManager();
        Assert.False(auth.GirisYap("pelin.yildiz@klinik.com", "yanlis").Basarili);
        var sonuc = auth.GirisYap("PELIN.YILDIZ@klinik.com ", Sifre);
        Assert.True(sonuc.Basarili, sonuc.Mesaj);
        Assert.Equal(Rol.Hasta, Oturum.Rol);
        Assert.NotNull(Oturum.HastaId);
        auth.CikisYap();
        Assert.False(Oturum.AcikMi);
    }

    [VeritabaniFact]
    public void HastaKayit_SonraGiris_AyniTcIkinciKezReddedilir()
    {
        var auth = new AuthManager();
        // Her çalıştırmada benzersiz, algoritmaya uygun bir TC üret
        var dokuz = "4" + (DateTime.Now.Ticks % 100_000_000).ToString("00000000");
        var d = dokuz.Select(c => c - '0').ToArray();
        int h10 = (((d[0] + d[2] + d[4] + d[6] + d[8]) * 7 - (d[1] + d[3] + d[5] + d[7])) % 10 + 10) % 10;
        var tc = dokuz + h10 + (d.Sum() + h10) % 10;
        var eposta = $"test{tc}@mail.com";

        var kayit = new HastaKayitDto
        {
            TcKimlikNo = tc, Ad = "deneme", Soyad = "hasta", Eposta = eposta, Telefon = "0555 999 88 77",
            Sifre = "Deneme123", SifreTekrar = "Deneme123", DogumTarihi = new DateTime(2000, 1, 1), Cinsiyet = "E"
        };
        var sonuc = auth.HastaKayit(kayit);
        Assert.True(sonuc.Basarili, sonuc.Mesaj);
        Assert.False(auth.HastaKayit(kayit).Basarili);

        var giris = auth.GirisYap(eposta, "Deneme123");
        Assert.True(giris.Basarili, giris.Mesaj);
        Assert.Equal("Deneme Hasta", Oturum.AdSoyad);
        auth.CikisYap();
    }

    [VeritabaniFact]
    public void Triyaj_GogusAgrisi_KardiyolojiOnerir_VeDoktorlariGetirir()
    {
        var sonuc = new TriyajManager().Oner("Göğsümde baskı var, nefes alamıyorum");
        Assert.True(sonuc.Basarili, sonuc.Mesaj);
        Assert.Equal("Kardiyoloji", sonuc.Veri![0].Poliklinik);
        Assert.NotEmpty(sonuc.Veri[0].Doktorlar);
    }

    [VeritabaniFact]
    public void Triyaj_EslesmeYoksa_DahiliyeVarsayilan()
    {
        var sonuc = new TriyajManager().Oner("kendimi pek iyi hissetmiyorum");
        Assert.True(sonuc.Basarili);
        Assert.True(sonuc.Veri![0].VarsayilanOneri);
        Assert.Equal("Dahiliye", sonuc.Veri[0].Poliklinik);
    }

    [VeritabaniFact]
    public void Randevu_CakismaEngellenir_IptalSonrasiSlotBosalir_SmsVeBildirimAkisi()
    {
        var auth = new AuthManager();
        var randevu = new RandevuManager();

        // 1) Hasta randevu alır (Dr. Ahmet Demir, Kardiyoloji, DoktorId 3)
        Assert.True(auth.GirisYap("pelin.yildiz@klinik.com", Sifre).Basarili);
        var slotlar = randevu.MusaitSlotlar(3, SonrakiPazartesi(0));
        Assert.True(slotlar.Basarili, slotlar.Mesaj);
        var bos = slotlar.Veri!.Where(s => !s.Dolu && s.SlotBaslangic.Hour >= 13).Skip(1).First();

        var al = randevu.RandevuAl(3, bos.SlotBaslangic, "Çarpıntı", 2);
        Assert.True(al.Basarili, al.Mesaj);
        Assert.True(randevu.MusaitSlotlar(3, bos.SlotBaslangic).Veri!.Single(s => s.SlotBaslangic == bos.SlotBaslangic).Dolu);

        // Öğle arası ve yarım slot reddedilir
        Assert.False(randevu.RandevuAl(3, SonrakiPazartesi(12, 20), null, null).Basarili);
        Assert.False(randevu.RandevuAl(3, bos.SlotBaslangic.AddMinutes(5), null, null).Basarili);
        auth.CikisYap();

        // 2) Başka hasta aynı saati alamaz
        Assert.True(auth.GirisYap("emre.polat@mail.com", Sifre).Basarili);
        var cakisma = randevu.RandevuAl(3, bos.SlotBaslangic, null, null);
        Assert.False(cakisma.Basarili);
        Assert.Contains("doldu", cakisma.Mesaj);
        auth.CikisYap();

        // 3) Yönetici o günün SMS'lerini gönderir, hasta adına 'İptal' yanıtı simüle edilir
        Assert.True(auth.GirisYap("selin.aydin@klinik.com", Sifre).Basarili);
        string? gelenSms = null;
        void Dinle(object? _, SmsGonderildiEventArgs e) { if (e.Mesaj.Contains("Pelin Yıldız")) gelenSms = e.Mesaj; }
        SimuleSmsGonderici.Ornek.SmsGonderildi += Dinle;
        var sms = new SmsManager();
        var gonder = sms.HatirlatmalariGonder(bos.SlotBaslangic.Date);
        SimuleSmsGonderici.Ornek.SmsGonderildi -= Dinle;
        Assert.True(gonder.Basarili, gonder.Mesaj);
        Assert.NotNull(gelenSms);

        var smsKaydi = sms.Listele(DateTime.Today).Veri!.First(s => s.RandevuId == al.Veri);
        var yanit = sms.YanitIsle(smsKaydi.SmsId, SmsYaniti.Iptal);
        Assert.True(yanit.Basarili, yanit.Mesaj);
        Assert.Equal(RandevuDurum.IptalEdildi, yanit.Veri);
        Assert.False(sms.YanitIsle(smsKaydi.SmsId, SmsYaniti.Geliyorum).Basarili);   // ikinci yanıt kabul edilmez
        auth.CikisYap();

        // 4) Doktor bildirimi alır; slot yeniden boştur ve ikinci hasta alabilir
        Assert.True(auth.GirisYap("ahmet.demir@klinik.com", Sifre).Basarili);
        var bildirimler = new BildirimManager().YenileriAl();
        Assert.Contains(bildirimler, b => b.RandevuId == al.Veri && b.Baslik.Contains("iptal"));
        Assert.Empty(new BildirimManager().YenileriAl());   // okundu işaretlendi
        auth.CikisYap();

        Assert.True(auth.GirisYap("emre.polat@mail.com", Sifre).Basarili);
        var tekrar = randevu.RandevuAl(3, bos.SlotBaslangic, null, null);
        Assert.True(tekrar.Basarili, tekrar.Mesaj);
        auth.CikisYap();
    }

    [VeritabaniFact]
    public void Yetki_HastaDoktorTakviminiGoremez_DoktorSadeceKendiTakvimini()
    {
        var auth = new AuthManager();
        var randevu = new RandevuManager();
        Assert.True(auth.GirisYap("pelin.yildiz@klinik.com", Sifre).Basarili);
        Assert.False(randevu.DoktorTakvimi(DateTime.Today, DateTime.Today.AddDays(7)).Basarili);
        Assert.False(new RaporManager().Dashboard(DateTime.Today.AddDays(-30), DateTime.Today).Basarili);
        auth.CikisYap();

        Assert.True(auth.GirisYap("mehmet.yilmaz@klinik.com", Sifre).Basarili);
        var takvim = randevu.DoktorTakvimi(DateTime.Today.AddDays(-30), DateTime.Today.AddDays(8), doktorId: 5);
        Assert.True(takvim.Basarili);
        Assert.All(takvim.Veri!, r => Assert.Equal(Oturum.DoktorId, r.DoktorId));
        auth.CikisYap();
    }

    [VeritabaniFact]
    public void Muayene_KaydedilirReceteNoUretilir_RandevuTamamlanir()
    {
        var auth = new AuthManager();
        Assert.True(auth.GirisYap("mehmet.yilmaz@klinik.com", Sifre).Basarili);
        var gecmis = new RandevuManager().DoktorTakvimi(DateTime.Today.AddDays(-21), DateTime.Today).Veri!
            .First(r => r.DurumId == RandevuDurum.Gelmedi);

        var muayene = new MuayeneManager();
        var ekran = muayene.EkranVerisi(gecmis.RandevuId);
        Assert.True(ekran.Basarili, ekran.Mesaj);

        var tani = muayene.Tanilar().First(t => t.IcdKodu == "J02.9");
        var ilac = muayene.Ilaclar().First();
        Assert.False(muayene.Kaydet(new MuayeneKayitDto { RandevuId = gecmis.RandevuId }).Basarili);   // tanı zorunlu

        var kayit = muayene.Kaydet(new MuayeneKayitDto
        {
            RandevuId = gecmis.RandevuId,
            Sikayet = "Boğaz ağrısı",
            Notlar = "Bol sıvı, istirahat",
            TaniIdleri = { tani.TaniId },
            ReceteSatirlari = { new ReceteSatirDto { IlacId = ilac.IlacId, IlacAdi = ilac.Ad, Doz = "500 mg", KullanimSekli = "Günde 3 kez, tok", Adet = 1, GunSayisi = 5 } }
        });
        Assert.True(kayit.Basarili, kayit.Mesaj);

        var ozet = muayene.Ozet(kayit.Veri).Veri!;
        Assert.StartsWith("RX-", ozet.ReceteNo);
        Assert.Single(ozet.Ilaclar);
        Assert.Contains(ozet.Tanilar, t => t.StartsWith("J02.9"));
        Assert.Equal(RandevuDurum.Tamamlandi, new RandevuManager().DoktorTakvimi(gecmis.BaslangicZamani, gecmis.BaslangicZamani.AddMinutes(1)).Veri!.Single().DurumId);
        auth.CikisYap();
    }

    [VeritabaniFact]
    public void Dashboard_VeriDoner()
    {
        var auth = new AuthManager();
        Assert.True(auth.GirisYap("selin.aydin@klinik.com", Sifre).Basarili);
        var d = new RaporManager().Dashboard(DateTime.Today.AddDays(-30), DateTime.Today);
        Assert.True(d.Basarili, d.Mesaj);
        Assert.Equal(8, d.Veri!.PoliklinikYogunluk.Count);
        Assert.True(d.Veri.Ozet.AyRandevu > 100);
        Assert.NotEmpty(d.Veri.GunlukRandevu);
        auth.CikisYap();
    }

    [VeritabaniFact]
    public void Semptom_EkleTanimlaTriyajdaBul_AyniAdIkinciKezAnlasilirMesajlaReddedilir()
    {
        var auth = new AuthManager();
        Assert.True(auth.GirisYap("selin.aydin@klinik.com", Sifre).Basarili);
        var y = new YonetimManager();

        var tekrar = y.SemptomEkle("BAŞ AĞRISI");
        Assert.False(tekrar.Basarili);
        Assert.Contains("zaten var", tekrar.Mesaj);

        var ad = "Test semptomu " + Guid.NewGuid().ToString("N")[..6];
        var ekle = y.SemptomEkle(ad);
        Assert.True(ekle.Basarili, ekle.Mesaj);
        var pol = y.Poliklinikler().First(p => p.Ad == "Göz Hastalıkları").PoliklinikId;
        var kayit = y.SemptomTanimKaydet(ekle.Veri, new[] { "gözüm seğiriyor", "Gözüm Seğiriyor" },
            new List<AkilliKlinik.Entities.Concrete.SemptomPoliklinik> { new() { PoliklinikId = pol, Agirlik = 8 } });
        Assert.True(kayit.Basarili, kayit.Mesaj);

        var oneri = new TriyajManager().Oner("iki gündür gözüm çok seğiriyor");
        Assert.True(oneri.Basarili, oneri.Mesaj);
        Assert.Equal("Göz Hastalıkları", oneri.Veri![0].Poliklinik);

        Assert.True(y.SemptomSil(ekle.Veri).Basarili);
        auth.CikisYap();
    }
}
