using AkilliKlinik.BLL.Abstract;
using AkilliKlinik.BLL.Results;
using AkilliKlinik.BLL.Security;
using AkilliKlinik.DAL.Abstract;
using AkilliKlinik.DAL.Concrete;
using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.Entities.Enums;

namespace AkilliKlinik.BLL.Concrete;

/// <summary>Doktor panelindeki zamanlayıcı bunu birkaç saniyede bir çağırır; dönen her bildirim AlertControl ile gösterilir.</summary>
public class BildirimManager : IBildirimService
{
    private readonly IBildirimRepository _bildirimler;

    public BildirimManager() : this(new BildirimRepository()) { }
    public BildirimManager(IBildirimRepository bildirimler) => _bildirimler = bildirimler;

    public List<Bildirim> YenileriAl()
    {
        if (Oturum.Kullanici == null) return new();
        var yeniler = _bildirimler.Okunmamislar(Oturum.Kullanici.KullaniciId);
        _bildirimler.OkunduIsaretle(yeniler.Select(b => b.BildirimId));
        return yeniler;
    }

    /// <summary>Zil menüsü: son bildirimler (okunmuş/okunmamış).</summary>
    public List<Bildirim> Sonlar(int adet = 20)
        => Oturum.Kullanici == null ? new() : _bildirimler.Sonlar(Oturum.Kullanici.KullaniciId, adet);

    public void TumunuOkundu()
    {
        if (Oturum.Kullanici != null) _bildirimler.TumunuOkundu(Oturum.Kullanici.KullaniciId);
    }

    /// <summary>Uygulama içinden bildirim üretmek için (iptal, bekleme listesi, duyuru vb.).</summary>
    public void Gonder(int aliciKullaniciId, string baslik, string mesaj, int? randevuId = null)
        => _bildirimler.Ekle(new Bildirim { AliciKullaniciId = aliciKullaniciId, Baslik = baslik, Mesaj = mesaj, RandevuId = randevuId });
}

public class RaporManager : ManagerTemel, IRaporService
{
    private readonly IRaporRepository _rapor;

    public RaporManager() : this(new RaporRepository()) { }
    public RaporManager(IRaporRepository rapor) => _rapor = rapor;

    /// <param name="baslangic">Dahil</param>
    /// <param name="bitis">Dahil (son gün)</param>
    public IslemSonucu<DashboardVerisi> Dashboard(DateTime baslangic, DateTime bitis) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Yonetici);
        if (bitis < baslangic) return IslemSonucu<DashboardVerisi>.Hata("Bitiş tarihi başlangıçtan önce olamaz.");
        var bas = baslangic.Date;
        var bit = bitis.Date.AddDays(1);
        return IslemSonucu<DashboardVerisi>.Tamam(new DashboardVerisi
        {
            Ozet = _rapor.Ozet(bas, bit),
            PoliklinikYogunluk = _rapor.PoliklinikYogunluk(bas, bit),
            GelmemeOrani = _rapor.GelmemeOrani(bas, bit),
            GunlukRandevu = _rapor.GunlukRandevu(bas, bit),
            DurumDagilimi = _rapor.DurumDagilimi(bas, bit)
        });
    });
}
