using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.UI.Helpers;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraLayout;

namespace AkilliKlinik.UI.Forms.Yonetici;

/// <summary>Poliklinik listesi (sol) ve seçili polikliniğin düzenleme formu (sağ).</summary>
public class UcPoliklinikler : UcTemel
{
    private readonly YonetimManager _yonetim = new();
    private readonly GridControl _grid;
    private readonly GridView _gv;

    private readonly TextEdit _txtAd = new();
    private readonly MemoEdit _memoAciklama = new();
    private readonly ColorPickEdit _renk = new();
    private readonly CheckEdit _chkAktif = new() { Text = "Aktif (hastalar bu polikliniğe randevu alabilir)" };
    private Poliklinik _secili = new();

    public UcPoliklinikler()
    {
        _grid = GridYardimci.Olustur(out _gv);
        _gv.FocusedRowChanged += (_, _) => Goster(_gv.GetFocusedRow() as Poliklinik);
        _gv.RowCellStyle += (_, e) =>
        {
            // Renk sütununun hücresini polikliniğin kendi rengiyle boya
            if (e.Column.FieldName == nameof(Poliklinik.Renk) && e.CellValue is string hex && hex.StartsWith('#'))
            {
                e.Appearance.BackColor = ColorTranslator.FromHtml(hex);
                e.Appearance.ForeColor = Color.White;
            }
        };

        Dugme("Yeni poliklinik", Ikon.Ekle, () => Goster(new Poliklinik()));
        Dugme("Kaydet", Ikon.Kaydet, Kaydet);
        Dugme("Excel / PDF", Ikon.Excel, () => GridYardimci.DisaAktar(_grid, "Poliklinikler"));

        var split = new SplitContainerControl { SplitterPosition = 620 };
        split.Panel1.Controls.Add(_grid);
        split.Panel2.Controls.Add(FormOlustur());
        IcerikEkle(split);
    }

    private Control FormOlustur()
    {
        var lc = new LayoutControl { Dock = DockStyle.Fill };
        var g = lc.Root.AddGroup("Poliklinik bilgileri");
        g.AddItem("Poliklinik adı", _txtAd).TextLocation = Locations.Top;
        var a = g.AddItem("Açıklama", _memoAciklama);
        a.TextLocation = Locations.Top;
        a.SizeConstraintsType = DevExpress.XtraLayout.SizeConstraintsType.Custom;
        a.MinSize = new Size(100, 80);
        a.MaxSize = new Size(0, 80);
        g.AddItem("Takvim ve grafik rengi", _renk).TextLocation = Locations.Top;
        g.AddItem("", _chkAktif).TextVisible = false;
        lc.Root.AddItem(new EmptySpaceItem());
        return lc;
    }

    public override void Yenile()
    {
        var liste = _yonetim.Poliklinikler(sadeceAktif: false);
        _grid.DataSource = liste;
        GridYardimci.Kolonlar(_gv, (nameof(Poliklinik.Ad), "Poliklinik"), (nameof(Poliklinik.Aciklama), "Açıklama"),
            (nameof(Poliklinik.Renk), "Renk"), (nameof(Poliklinik.AktifMi), "Aktif"));
        Goster(_gv.GetFocusedRow() as Poliklinik);
    }

    private void Goster(Poliklinik? p)
    {
        _secili = p ?? new Poliklinik();
        _txtAd.Text = _secili.Ad;
        _memoAciklama.Text = _secili.Aciklama;
        _renk.Color = ColorTranslator.FromHtml(string.IsNullOrEmpty(_secili.Renk) ? "#4F81BD" : _secili.Renk);
        _chkAktif.Checked = _secili.AktifMi;
        if (p == null || p.PoliklinikId == 0) _txtAd.Focus();
    }

    private void Kaydet()
    {
        var p = new Poliklinik
        {
            PoliklinikId = _secili.PoliklinikId,
            Ad = _txtAd.Text,
            Aciklama = string.IsNullOrWhiteSpace(_memoAciklama.Text) ? null : _memoAciklama.Text.Trim(),
            Renk = $"#{_renk.Color.R:X2}{_renk.Color.G:X2}{_renk.Color.B:X2}",
            AktifMi = _chkAktif.Checked
        };
        if (Mesaj.Sonuc(_yonetim.PoliklinikKaydet(p))) Yenile();
    }
}
