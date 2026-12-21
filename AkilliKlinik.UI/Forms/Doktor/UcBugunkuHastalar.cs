using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.Entities.Enums;
using AkilliKlinik.UI.Forms.Hasta;
using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.UI.Helpers;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace AkilliKlinik.UI.Forms.Doktor;

/// <summary>Doktorun bugünkü hasta sırası. Çift tıklama veya "Muayeneye başla" muayene ekranını açar.</summary>
public class UcBugunkuHastalar : UcTemel
{
    private readonly RandevuManager _randevu = new();
    private readonly GridControl _grid;
    private readonly GridView _gv;

    public UcBugunkuHastalar()
    {
        _grid = GridYardimci.Olustur(out _gv);
        _gv.OptionsView.ShowGroupPanel = false;
        _gv.RowCellStyle += (_, e) =>
        {
            if (_gv.GetRow(e.RowHandle) is not RandevuDetayDto r) return;
            if (e.Column.FieldName == nameof(RandevuDetayDto.Durum))
            {
                e.Appearance.ForeColor = UcRandevularim.DurumRengi(r.DurumId);
                e.Appearance.Font = new Font(e.Appearance.Font, FontStyle.Bold);
            }
            // Sıradaki (saati yaklaşan, tamamlanmamış) hasta vurgulanır
            if (r.DurumId is RandevuDurum.Beklemede or RandevuDurum.SmsGonderildi or RandevuDurum.Onaylandi
                && r.BitisZamani >= DateTime.Now && r.BaslangicZamani <= DateTime.Now.AddMinutes(30))
                e.Appearance.BackColor = Color.FromArgb(255, 250, 225);
        };
        _gv.DoubleClick += (_, _) => { if (_gv.GetFocusedRow() is RandevuDetayDto r) MuayeneAc(r); };

        Dugme("Muayeneye başla", Ikon.Saglik, () => { if (_gv.GetFocusedRow() is RandevuDetayDto r) MuayeneAc(r); });
        Dugme("Gelmedi olarak işaretle", Ikon.Iptal, GelmediIsaretle);
        Dugme("Yenile", Ikon.Yenile, Yenile);
        Dugme("Excel / PDF", Ikon.Excel, () => GridYardimci.DisaAktar(_grid, "BugunkuHastalar"));
        IcerikEkle(_grid);
    }

    public override void Yenile()
    {
        var sonuc = _randevu.DoktorTakvimi(DateTime.Today, DateTime.Today.AddDays(1));
        if (!sonuc.Basarili) { Mesaj.Uyari(sonuc.Mesaj); return; }
        _grid.DataSource = sonuc.Veri!.Where(r => r.DurumId != RandevuDurum.IptalEdildi).OrderBy(r => r.BaslangicZamani).ToList();
        GridYardimci.Kolonlar(_gv,
            (nameof(RandevuDetayDto.BaslangicZamani), "Saat"), (nameof(RandevuDetayDto.HastaAdSoyad), "Hasta"),
            (nameof(RandevuDetayDto.HastaTc), "T.C."), (nameof(RandevuDetayDto.Durum), "Durum"),
            (nameof(RandevuDetayDto.Sikayet), "Şikâyet"), (nameof(RandevuDetayDto.HastaTelefon), "Telefon"));
        GridYardimci.TarihBicimi(_gv, nameof(RandevuDetayDto.BaslangicZamani), "HH:mm");
        _gv.BestFitColumns();
    }

    private void MuayeneAc(RandevuDetayDto r)
    {
        using var f = new FrmMuayene(r.RandevuId);
        if (!f.Yuklendi) return;
        f.ShowDialog(FindForm());
        Yenile();
    }

    private void GelmediIsaretle()
    {
        if (_gv.GetFocusedRow() is not RandevuDetayDto r) return;
        if (!Mesaj.Onay($"{r.HastaAdSoyad} ({r.BaslangicZamani:HH:mm}) 'Gelmedi' olarak işaretlensin mi?")) return;
        if (Mesaj.Sonuc(_randevu.DurumDegistir(r.RandevuId, RandevuDurum.Gelmedi), basariMesajiGoster: false)) Yenile();
    }
}
