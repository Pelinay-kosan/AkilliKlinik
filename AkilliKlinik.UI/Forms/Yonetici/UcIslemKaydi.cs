using System.Globalization;
using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.UI.Helpers;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace AkilliKlinik.UI.Forms.Yonetici;

/// <summary>İşlem kaydı (denetim izi): kim, ne zaman, ne yaptı. Tarih aralığı, arama ve işlem türüne göre süzülür; dışa aktarılır.</summary>
public class UcIslemKaydi : UcTemel
{
    private static readonly CultureInfo Tr = new("tr-TR");
    private readonly DuyuruManager _m = new();
    private readonly DateEdit _bas = new() { Width = 120, Margin = new Padding(8, 6, 4, 0) };
    private readonly DateEdit _bit = new() { Width = 120, Margin = new Padding(4, 6, 8, 0) };
    private readonly TextEdit _ara = new() { Width = 220, Margin = new Padding(8, 6, 8, 0) };
    private readonly CheckEdit _sadeceHatali = new() { Text = "Yalnızca hatalı girişler", Width = 190, Margin = new Padding(8, 8, 0, 0) };
    private readonly GridControl _grid;
    private readonly GridView _gv;
    private readonly LabelControl _ozet = new() { Dock = DockStyle.Bottom, AutoSizeMode = LabelAutoSizeMode.None, Height = 26 };
    private List<IslemLoguDto> _tum = new();

    public UcIslemKaydi()
    {
        _bas.DateTime = DateTime.Today.AddDays(-7);
        _bit.DateTime = DateTime.Today;
        _ara.Properties.NullValuePrompt = "Kullanıcı, işlem veya ayrıntı ara...";
        _ara.Properties.ContextImageOptions.SvgImage = Ikon.Svg(Ikon.Arama);
        _ara.Properties.ContextImageOptions.SvgImageSize = new Size(16, 16);

        Dugme("Getir", Ikon.Yenile, Yenile);
        DugmeCubugu.Controls.Add(_bas);
        DugmeCubugu.Controls.Add(_bit);
        DugmeCubugu.Controls.Add(_ara);
        DugmeCubugu.Controls.Add(_sadeceHatali);
        Dugme("Excel / PDF", Ikon.Excel, () => GridYardimci.DisaAktar(_grid, "IslemKaydi"));
        _ara.EditValueChanged += (_, _) => Goster();
        _sadeceHatali.CheckedChanged += (_, _) => Goster();

        _grid = GridYardimci.Olustur(out _gv);
        _gv.OptionsView.ShowGroupPanel = true;
        _gv.RowCellStyle += (_, e) =>
        {
            if (_gv.GetRow(e.RowHandle) is not IslemLoguDto l) return;
            if (l.Islem == "HataliGiris") { e.Appearance.ForeColor = Tema.Tehlike; }
            else if (e.Column.FieldName == nameof(IslemLoguDto.IslemAciklama) && l.Islem is "Giris" or "Cikis") e.Appearance.ForeColor = Tema.SoluMetin;
        };
        _ozet.Appearance.ForeColor = Tema.SoluMetin;
        _ozet.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        Controls.Add(_ozet);
        IcerikEkle(_grid);
    }

    public override void Yenile()
    {
        var s = _m.IslemKaydi(_bas.DateTime, _bit.DateTime);
        if (!s.Basarili) { Mesaj.Uyari(s.Mesaj); return; }
        _tum = s.Veri!;
        Goster();
    }

    private void Goster()
    {
        var f = (_ara.Text ?? "").Trim();
        var liste = _tum
            .Where(l => !_sadeceHatali.Checked || l.Islem == "HataliGiris")
            .Where(l => f.Length == 0 || Icerir(l.KullaniciAdSoyad, f) || Icerir(l.IslemAciklama, f) || Icerir(l.Detay, f) || Icerir(l.RolAdi, f))
            .ToList();
        _grid.DataSource = liste;
        GridYardimci.Kolonlar(_gv,
            (nameof(IslemLoguDto.Tarih), "Zaman"), (nameof(IslemLoguDto.KullaniciAdSoyad), "Kullanıcı"), (nameof(IslemLoguDto.RolAdi), "Rol"),
            (nameof(IslemLoguDto.IslemAciklama), "İşlem"), (nameof(IslemLoguDto.Detay), "Ayrıntı"));
        GridYardimci.TarihBicimi(_gv, nameof(IslemLoguDto.Tarih), "dd.MM.yyyy HH:mm:ss");
        _gv.BestFitColumns();
        int hatali = _tum.Count(l => l.Islem == "HataliGiris");
        _ozet.Text = $"  {liste.Count} kayıt gösteriliyor (toplam {_tum.Count})" + (hatali > 0 ? $"  ·  {hatali} hatalı giriş denemesi" : "")
                     + (_tum.Count >= 2000 ? "  ·  en yeni 2000 kayıt; aralığı daraltın" : "");
    }

    private static bool Icerir(string? metin, string aranan)
        => metin != null && Tr.CompareInfo.IndexOf(metin, aranan, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
}
