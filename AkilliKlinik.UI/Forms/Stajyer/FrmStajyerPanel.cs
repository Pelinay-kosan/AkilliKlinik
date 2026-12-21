using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.UI.Helpers;

namespace AkilliKlinik.UI.Forms.Stajyer;

public class FrmStajyerPanel : FrmPanelTemel
{
    public FrmStajyerPanel() : base("Asistan") { }

    protected override void MenuOlustur()
    {
        var genel = Grup("Genel");
        Oge(genel, "Ana sayfa", Ikon.Ev, () => new UcAnaSayfa(("Hasta dosyaları", Ikon.Kullanicilar), ("Danışmanımın notları", Ikon.Liste)));

        var egitim = Grup("Eğitim");
        Oge(egitim, "Hasta dosyaları", Ikon.Kullanicilar, () => new UcHastaDosyalari());
        Oge(egitim, "Danışmanımın notları", Ikon.Liste, () => new UcDanismanNotlari());
    }
}
