using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.UI.Helpers;

namespace AkilliKlinik.UI.Forms.Hasta;

public class FrmHastaPanel : FrmPanelTemel
{
    public FrmHastaPanel() : base("Hasta") { }

    protected override void MenuOlustur()
    {
        var genel = Grup("Genel");
        Oge(genel, "Ana sayfa", Ikon.Ev, () => new UcAnaSayfa(("Şikayetimi yaz, randevu al", Ikon.Arama), ("Randevularım", Ikon.Randevu), ("Sağlık bilgilerim", Ikon.Saglik), ("Sağlık geçmişim", Ikon.Liste)));

        var randevu = Grup("Randevu");
        Oge(randevu, "Şikayetimi yaz, randevu al", Ikon.Arama, () => new UcRandevuAl());
        Oge(randevu, "Randevularım", Ikon.Randevu, () => new UcRandevularim());

        var saglik = Grup("Sağlık");
        Oge(saglik, "Sağlık bilgilerim", Ikon.Saglik, () => new UcSaglikBilgilerim());
        Oge(saglik, "Sağlık geçmişim", Ikon.Liste, () => new UcSaglikGecmisim());
    }
}
