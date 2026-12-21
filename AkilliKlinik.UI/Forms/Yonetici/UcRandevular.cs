using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.Entities.Enums;
using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.UI.Helpers;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace AkilliKlinik.UI.Forms.Yonetici;

/// <summary>Tüm randevular: tarih / poliklinik / durum filtresi, renkli durumlar, gruplama, Excel ve PDF dışa aktarma, iptal.</summary>
public class UcRandevular : UcTemel
{
    private readonly RandevuManager _randevu = new();
    private readonly DateEdit _bas = new() { Width = 125 }, _bit = new() { Width = 125 };
    private readonly LookUpEdit _poliklinik = new() { Width = 190 };
    private readonly ImageComboBoxEdit _durum = new() { Width = 150 };
    private readonly GridControl _grid;
    private readonly GridView _gv;

    public UcRandevular()
    {
        foreach (var (etiket, kontrol) in new (string, Control)[] { ("Tarih:", _bas), ("–", _bit), ("Poliklinik:", _poliklinik), ("Durum:", _durum) })
        {
            DugmeCubugu.Controls.Add(new LabelControl { Text = etiket, Padding = new System.Windows.Forms.Padding(4, 8, 4, 0), AutoSizeMode = LabelAutoSizeMode.Horizontal });
            kontrol.Margin = new System.Windows.Forms.Padding(0, 2, 6, 0);
            DugmeCubugu.Controls.Add(kontrol);
        }
        _bas.DateTime = DateTime.Today.AddDays(-7);
        _bit.DateTime = DateTime.Today.AddDays(7);

        var polikler = new YonetimManager().Poliklinikler();
        polikler.Insert(0, new Poliklinik { PoliklinikId = 0, Ad = "Tümü" });
        _poliklinik.Properties.DataSource = polikler;
        _poliklinik.Properties.DisplayMember = nameof(Poliklinik.Ad);
        _poliklinik.Properties.ValueMember = nameof(Poliklinik.PoliklinikId);
        _poliklinik.Properties.PopulateColumns();
        foreach (DevExpress.XtraEditors.Controls.LookUpColumnInfo c in _poliklinik.Properties.Columns) c.Visible = c.FieldName == nameof(Poliklinik.Ad);
        _poliklinik.Properties.ShowHeader = false;
        _poliklinik.EditValue = 0;

        _durum.Properties.Items.Add(new DevExpress.XtraEditors.Controls.ImageComboBoxItem("Tümü", null));
        foreach (var (ad, d) in new[] { ("Beklemede", RandevuDurum.Beklemede), ("SMS Gönderildi", RandevuDurum.SmsGonderildi), ("Onaylandı", RandevuDurum.Onaylandi),
                                        ("İptal Edildi", RandevuDurum.IptalEdildi), ("Tamamlandı", RandevuDurum.Tamamlandi), ("Gelmedi", RandevuDurum.Gelmedi) })
            _durum.Properties.Items.Add(new DevExpress.XtraEditors.Controls.ImageComboBoxItem(ad, d));
        _durum.SelectedIndex = 0;

        foreach (var e in new BaseEdit[] { _bas, _bit, _poliklinik, _durum }) e.EditValueChanged += (_, _) => { if (IsHandleCreated) Yenile(); };

        Dugme("Yenile", Ikon.Yenile, Yenile);
        Tema.BirincilDugme(Dugme("Excel / PDF", Ikon.Excel, () => GridYardimci.DisaAktar(_grid, "Randevular")));
        Dugme("Seçili randevuyu iptal et", Ikon.Iptal, IptalEt);

        _grid = GridYardimci.Olustur(out _gv);
        _gv.RowStyle += (_, e) =>
        {
            if (e.RowHandle < 0 || _gv.GetRow(e.RowHandle) is not RandevuDetayDto r) return;
            e.Appearance.ForeColor = Hasta.UcRandevularim.DurumRengi(r.DurumId);
        };
        _gv.OptionsView.ShowFooter = true;
        IcerikEkle(_grid);
    }

    public override void Yenile()
    {
        int? pol = _poliklinik.EditValue is int p && p > 0 ? p : null;
        var durum = _durum.EditValue as RandevuDurum?;
        var sonuc = _randevu.Listele(_bas.DateTime.Date, _bit.DateTime.Date.AddDays(1), pol, durum);
        if (!sonuc.Basarili) { Mesaj.Uyari(sonuc.Mesaj); return; }
        _grid.DataSource = sonuc.Veri;
        GridYardimci.Kolonlar(_gv, (nameof(RandevuDetayDto.BaslangicZamani), "Tarih / saat"), (nameof(RandevuDetayDto.HastaAdSoyad), "Hasta"),
            (nameof(RandevuDetayDto.HastaTelefon), "Telefon"), (nameof(RandevuDetayDto.Poliklinik), "Poliklinik"), (nameof(RandevuDetayDto.DoktorAdSoyad), "Doktor"),
            (nameof(RandevuDetayDto.Durum), "Durum"), (nameof(RandevuDetayDto.Sikayet), "Şikâyet"), (nameof(RandevuDetayDto.IptalNedeni), "İptal nedeni"));
        GridYardimci.TarihBicimi(_gv, nameof(RandevuDetayDto.BaslangicZamani), "dd.MM.yyyy ddd HH:mm");
        var ilk = _gv.Columns[nameof(RandevuDetayDto.BaslangicZamani)];
        ilk.SummaryItem.SummaryType = DevExpress.Data.SummaryItemType.Count;
        ilk.SummaryItem.DisplayFormat = "{0} randevu";
        ilk.SortOrder = DevExpress.Data.ColumnSortOrder.Ascending;
    }

    private void IptalEt()
    {
        if (_gv.GetFocusedRow() is not RandevuDetayDto r) { Mesaj.Uyari("Önce listeden bir randevu seçin."); return; }
        var neden = XtraInputBox.Show($"{r.HastaAdSoyad} · {r.BaslangicZamani:dd MMMM yyyy HH:mm} · {r.DoktorAdSoyad}\nİptal nedeni:", "Randevu iptali", "Klinik tarafından iptal edildi");
        if (neden == null) return;
        if (Mesaj.Sonuc(_randevu.Iptal(r.RandevuId, neden))) Yenile();
    }
}
