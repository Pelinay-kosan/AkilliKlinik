using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.BLL.Security;
using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.UI.Helpers;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraLayout;

namespace AkilliKlinik.UI.Forms.Hasta;

/// <summary>Hastanın kronik hastalık ve alerji bilgileri; doktor muayene ekranında bunları görür.</summary>
public class UcSaglikBilgilerim : UcTemel
{
    private readonly YonetimManager _yonetim = new();
    private readonly GridControl _grid;
    private readonly GridView _gv;
    private readonly RadioGroup _tur = new();
    private readonly TextEdit _ad = new();
    private readonly TextEdit _aciklama = new();

    public UcSaglikBilgilerim()
    {
        _grid = GridYardimci.Olustur(out _gv);
        _gv.OptionsView.ShowAutoFilterRow = false;
        _gv.OptionsFind.AlwaysVisible = false;
        _gv.RowCellStyle += (_, e) =>
        {
            if (e.Column.FieldName == nameof(HastaSaglikBilgisi.Tur) && e.CellValue as string == "Alerji")
                e.Appearance.ForeColor = Color.Firebrick;
        };

        Dugme("Yenile", Ikon.Yenile, Yenile);

        _tur.Properties.Items.AddRange(new[]
        {
            new RadioGroupItem("Kronik", "Kronik hastalık"),
            new RadioGroupItem("Alerji", "Alerji")
        });
        _tur.EditValue = "Kronik";
        _ad.Properties.NullValuePrompt = "ör. Tip 2 diyabet, Penisilin alerjisi";
        _aciklama.Properties.NullValuePrompt = "ör. 2019'dan beri, günde 2 kez metformin";

        var ekle = new SimpleButton { Text = "Ekle" };
        ekle.ImageOptions.SvgImage = Ikon.Svg(Ikon.Ekle);
        ekle.Click += (_, _) => Ekle();

        var bilgi = new LabelControl
        {
            Text = "Bu bilgiler muayene sırasında doktorunuzun ekranında gösterilir. Yanlış girilen bir kaydın silinmesi için doktorunuza veya sekretere başvurun.",
            AutoSizeMode = LabelAutoSizeMode.Vertical
        };
        bilgi.Appearance.ForeColor = Color.Gray;

        var lc = new LayoutControl { Dock = DockStyle.Fill };
        var g = lc.Root.AddGroup("Yeni bilgi ekle");
        var t = g.AddItem("Tür", _tur);
        t.SizeConstraintsType = SizeConstraintsType.Custom;
        t.MinSize = new Size(100, 34);
        t.MaxSize = new Size(0, 34);
        g.AddItem("Hastalık / alerji", _ad).TextLocation = Locations.Top;
        g.AddItem("Açıklama", _aciklama).TextLocation = Locations.Top;
        g.AddItem("", ekle).TextVisible = false;
        lc.Root.AddItem("", bilgi).TextVisible = false;
        lc.Root.AddItem(new EmptySpaceItem());

        var split = new SplitContainerControl { SplitterPosition = 640 };
        split.Panel1.Controls.Add(_grid);
        split.Panel2.Controls.Add(lc);
        IcerikEkle(split);
    }

    private void Ekle()
    {
        var sonuc = _yonetim.SaglikBilgisiEkle(new HastaSaglikBilgisi
        {
            Tur = _tur.EditValue as string ?? "Kronik",
            Ad = _ad.Text,
            Aciklama = string.IsNullOrWhiteSpace(_aciklama.Text) ? null : _aciklama.Text.Trim()
        });
        if (!Mesaj.Sonuc(sonuc, basariMesajiGoster: false)) return;
        _ad.Text = _aciklama.Text = "";
        Yenile();
    }

    public override void Yenile()
    {
        if (Oturum.HastaId is not int hastaId) return;
        _grid.DataSource = _yonetim.SaglikBilgileri(hastaId);
        GridYardimci.Kolonlar(_gv, (nameof(HastaSaglikBilgisi.Tur), "Tür"), (nameof(HastaSaglikBilgisi.Ad), "Hastalık / alerji"),
            (nameof(HastaSaglikBilgisi.Aciklama), "Açıklama"), (nameof(HastaSaglikBilgisi.KayitTarihi), "Kayıt tarihi"));
        GridYardimci.TarihBicimi(_gv, nameof(HastaSaglikBilgisi.KayitTarihi), "dd.MM.yyyy");
    }
}
