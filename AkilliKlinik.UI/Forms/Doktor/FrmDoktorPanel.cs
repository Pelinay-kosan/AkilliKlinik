using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.UI.Helpers;

namespace AkilliKlinik.UI.Forms.Doktor;

public class FrmDoktorPanel : FrmPanelTemel
{
    public FrmDoktorPanel() : base("Doktor") { }

    protected override void MenuOlustur()
    {
        var genel = Grup("Genel");
        Oge(genel, "Ana sayfa", Ikon.Ev, () => new UcAnaSayfa(("Bugünkü hastalarım", Ikon.Liste), ("Takvimim", Ikon.Takvim), ("Hasta ara", Ikon.Arama), ("Haftalık özetim", Ikon.Grafik), ("Asistanlarım", Ikon.Kullanicilar)));

        var muayene = Grup("Muayene");
        Oge(muayene, "Takvimim", Ikon.Takvim, () => new UcTakvim());
        Oge(muayene, "Bugünkü hastalarım", Ikon.Liste, () => new UcBugunkuHastalar());
        Oge(muayene, "Hasta ara", Ikon.Arama, () => new UcHastaArama());
        Oge(muayene, "Haftalık özetim", Ikon.Grafik, () => new UcHaftalikOzet());

        var egitim = Grup("Eğitim");
        Oge(egitim, "Asistanlarım", Ikon.Kullanicilar, () => new UcStajyerlerim());
    }
}
