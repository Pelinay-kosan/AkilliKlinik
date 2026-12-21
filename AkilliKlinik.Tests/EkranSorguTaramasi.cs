using AkilliKlinik.DAL.Concrete;
using AkilliKlinik.DAL.Infrastructure;
using Xunit.Abstractions;

namespace AkilliKlinik.Tests;

/// <summary>Ekranların kullandığı tüm okuma sorgularını demo verisi üzerinde çalıştırır; hata veren sorguyu adıyla bildirir.</summary>
[Collection("Veritabani")]
public class EkranSorguTaramasi(ITestOutputHelper cikti)
{
    [VeritabaniFact]
    public void TumOkumaSorgulariCalisir()
    {
        int Id(string sql) => DbHelper.Skaler<int>(sql);
        var doktor = Id("SELECT TOP 1 DoktorId FROM Doktorlar");
        var hasta = Id("SELECT TOP 1 HastaId FROM Hastalar");
        var muayene = Id("SELECT TOP 1 MuayeneId FROM Muayeneler");
        var semptom = Id("SELECT TOP 1 SemptomId FROM Semptomlar");
        var kullanici = Id("SELECT TOP 1 KullaniciId FROM Kullanicilar");
        DateTime b = DateTime.Today.AddMonths(-3), s = DateTime.Today.AddMonths(1);
        var hatalar = new List<string>();
        void Dene(string ad, Func<object?> f)
        {
            try { var r = f(); cikti.WriteLine($"OK  {ad}: {(r is System.Collections.ICollection c ? c.Count + " satır" : r)}"); }
            catch (Exception ex) { hatalar.Add($"{ad}: {ex.Message}"); cikti.WriteLine($"HATA {ad}: {ex.Message}"); }
        }
        Dene("Kullanicilar", () => new KullaniciRepository().Listele());
        Dene("Hastalar", () => new HastaRepository().Listele());
        Dene("SaglikBilgileri", () => new HastaRepository().SaglikBilgileri(hasta));
        Dene("Poliklinikler", () => new PoliklinikRepository().Listele(false));
        Dene("Doktorlar", () => new DoktorRepository().Listele(null, false));
        Dene("CalismaSaatleri", () => new DoktorRepository().CalismaSaatleri(doktor));
        Dene("Izinler", () => new DoktorRepository().Izinler(doktor));
        Dene("Semptomlar", () => new TriyajRepository().Semptomlar());
        Dene("AnahtarKelimeler", () => new TriyajRepository().AnahtarKelimeler(semptom));
        Dene("Eslesmeler", () => new TriyajRepository().Eslesmeler(semptom));
        Dene("TriyajOner", () => new TriyajRepository().Oner("başım ağrıyor"));
        Dene("MusaitSlotlar", () => new RandevuRepository().MusaitSlotlar(doktor, DateTime.Today.AddDays(1)));
        Dene("HastaRandevulari", () => new RandevuRepository().HastaRandevulari(hasta));
        Dene("DoktorRandevulari", () => new RandevuRepository().DoktorRandevulari(doktor, b, s));
        Dene("RandevuListele", () => new RandevuRepository().Listele(b, s));
        Dene("SmsBekleyenler", () => new RandevuRepository().SmsBekleyenler(DateTime.Today));
        Dene("Tanilar", () => new MuayeneRepository().Tanilar());
        Dene("Ilaclar", () => new MuayeneRepository().Ilaclar());
        Dene("MuayeneTanilari", () => new MuayeneRepository().MuayeneTanilari(muayene));
        Dene("ReceteSatirlari", () => new MuayeneRepository().ReceteSatirlari(muayene));
        Dene("HastaGecmisi", () => new MuayeneRepository().HastaGecmisi(hasta));
        Dene("SmsListele", () => new SmsRepository().Listele(b, s));
        Dene("Okunmamislar", () => new BildirimRepository().Okunmamislar(kullanici));
        Dene("BildirimSonlar", () => new BildirimRepository().Sonlar(kullanici, 20));
        Dene("PoliklinikYogunluk", () => new RaporRepository().PoliklinikYogunluk(b, s));
        Dene("GelmemeOrani", () => new RaporRepository().GelmemeOrani(b, s));
        Dene("GunlukRandevu", () => new RaporRepository().GunlukRandevu(b, s));
        Dene("Stajyerler", () => new StajyerRepository().Listele());
        Dene("StajyerHastalari", () => new StajyerRepository().DoktorHastalari(doktor, null));
        Dene("BeklemeListesi", () => new HastaHizmetRepository().HastaBeklemeleri(hasta));
        Dene("HastaPuanlari", () => new HastaHizmetRepository().HastaPuanlari(hasta));
        Dene("ReceteSablonlari", () => new DoktorAracRepository().Sablonlar(doktor));
        Dene("DoktorGunlukOzet", () => new DoktorAracRepository().GunlukOzet(doktor, b, s));
        Dene("EnSikTanilar", () => new DoktorAracRepository().EnSikTanilar(doktor, b, s, 5));
        Dene("SonYorumlar", () => new DoktorAracRepository().SonYorumlar(doktor, 3));
        Dene("Duyurular", () => new DuyuruRepository().Listele());
        Dene("IslemKaydi", () => new LogOkumaRepository().Listele(b, s));
        Assert.Empty(hatalar);
    }
}
