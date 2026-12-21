using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.Entities.Enums;
using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.UI.Helpers;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace AkilliKlinik.UI.Forms.Hasta;

/// <summary>
/// Hastanın tüm randevuları; durumlar renkli, yaklaşan randevular iptal edilebilir, tamamlananlar puanlanabilir.
/// Altta bekleme listesindeki günler ve "yer açıldı" haberleri.
/// </summary>
public class UcRandevularim : UcTemel
{
    private readonly RandevuManager _randevu = new();
    private readonly GridControl _grid;
    private readonly GridView _gv;
    private readonly CheckEdit _gecmis = new() { Text = "Geçmiş randevuları da göster", Width = 230, Margin = new System.Windows.Forms.Padding(8, 8, 0, 0) };
    private List<RandevuDetayDto> _tum = new();
    private readonly HastaHizmetManager _hizmet = new();
    private readonly GridControl _gridBekleme;
    private readonly GridView _gvBekleme;
    private readonly GroupControl _bekleme = new() { Text = "Bekleme listem", Dock = DockStyle.Bottom, Height = 170 };

    public UcRandevularim()
    {
        _grid = GridYardimci.Olustur(out _gv);
        _gv.OptionsView.ShowGroupPanel = false;
        _gv.RowCellStyle += (_, e) =>
        {
            if (_gv.GetRow(e.RowHandle) is not RandevuDetayDto r) return;
            if (e.Column.FieldName == nameof(RandevuDetayDto.PuanYildiz))
            {
                e.Appearance.ForeColor = Color.FromArgb(230, 150, 20);
                e.Appearance.Font = new Font(e.Appearance.Font.FontFamily, 11f);
                return;
            }
            if (e.Column.FieldName != nameof(RandevuDetayDto.Durum)) return;
            e.Appearance.ForeColor = DurumRengi(r.DurumId);
            e.Appearance.Font = new Font(e.Appearance.Font, FontStyle.Bold);
        };

        Dugme("Randevuyu iptal et", Ikon.Iptal, IptalEt);
        Tema.BirincilDugme(Dugme("Değerlendir", Ikon.Onay, Degerlendir));
        Dugme("Yenile", Ikon.Yenile, Yenile);
        Dugme("Excel / PDF", Ikon.Excel, () => GridYardimci.DisaAktar(_grid, "Randevularim"));
        _gecmis.CheckedChanged += (_, _) => Goster();
        DugmeCubugu.Controls.Add(_gecmis);

        _gridBekleme = GridYardimci.Olustur(out _gvBekleme);
        _gvBekleme.OptionsView.ShowGroupPanel = false;
        _gvBekleme.RowCellStyle += (_, e) =>
        {
            if (e.Column.FieldName == nameof(BeklemeKaydiDto.DurumMetni) && _gvBekleme.GetRow(e.RowHandle) is BeklemeKaydiDto b && b.Durum == 1)
            {
                e.Appearance.ForeColor = Tema.Basari;
                e.Appearance.Font = new Font(e.Appearance.Font, FontStyle.Bold);
            }
        };
        var cik = new SimpleButton { Text = "Listeden çık", Dock = DockStyle.Right, Width = 130 };
        cik.ImageOptions.SvgImage = Ikon.Svg(Ikon.Iptal);
        cik.Click += (_, _) => BeklemedenCik();
        var ipucu = new LabelControl
        {
            Text = "Dolu bir gün için \"Şikayetimi yaz, randevu al\" ekranından bekleme listesine girebilirsiniz. Yer açılınca SMS ile haber veririz.",
            Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.Vertical, Padding = new System.Windows.Forms.Padding(4, 2, 4, 4)
        };
        ipucu.Appearance.ForeColor = Tema.SoluMetin;
        _bekleme.Controls.Add(_gridBekleme);
        _bekleme.Controls.Add(cik);
        _bekleme.Controls.Add(ipucu);
        Controls.Add(_bekleme);
        IcerikEkle(_grid);
    }

    public static Color DurumRengi(RandevuDurum d) => d switch
    {
        RandevuDurum.Beklemede => Color.SteelBlue,
        RandevuDurum.SmsGonderildi => Color.DarkOrange,
        RandevuDurum.Onaylandi => Color.SeaGreen,
        RandevuDurum.IptalEdildi => Color.Firebrick,
        RandevuDurum.Tamamlandi => Color.DimGray,
        RandevuDurum.Gelmedi => Color.Purple,
        _ => Color.Black
    };

    public override void Yenile()
    {
        var sonuc = _randevu.Randevularim();
        if (!sonuc.Basarili) { Mesaj.Uyari(sonuc.Mesaj); return; }
        _tum = sonuc.Veri!;
        Goster();
        BeklemeleriGoster();
    }

    private void BeklemeleriGoster()
    {
        var b = _hizmet.BeklemeListem();
        if (!b.Basarili) { _bekleme.Visible = false; return; }   // ör. tablo henüz yoksa ekranı bozmadan gizle
        _bekleme.Visible = true;
        _gridBekleme.DataSource = b.Veri;
        GridYardimci.Kolonlar(_gvBekleme,
            (nameof(BeklemeKaydiDto.Tarih), "Gün"), (nameof(BeklemeKaydiDto.Poliklinik), "Poliklinik"),
            (nameof(BeklemeKaydiDto.DoktorAdSoyad), "Doktor"), (nameof(BeklemeKaydiDto.DurumMetni), "Durum"));
        GridYardimci.TarihBicimi(_gvBekleme, nameof(BeklemeKaydiDto.Tarih), "dd.MM.yyyy dddd");
        _bekleme.Text = b.Veri!.Count == 0 ? "Bekleme listem (boş)" : $"Bekleme listem ({b.Veri.Count})";
    }

    private void BeklemedenCik()
    {
        if (_gvBekleme.GetFocusedRow() is not BeklemeKaydiDto k) return;
        if (k.Durum != 0) { Mesaj.Uyari("Bu kayıt artık beklemede değil."); return; }
        if (!Mesaj.Onay($"{k.Tarih:dd MMMM} · {k.DoktorAdSoyad} bekleme listesinden çıkılsın mı?")) return;
        if (Mesaj.Sonuc(_hizmet.BeklemedenCik(k.KayitId), basariMesajiGoster: false)) BeklemeleriGoster();
    }

    private void Degerlendir()
    {
        if (_gv.GetFocusedRow() is not RandevuDetayDto r) { Mesaj.Uyari("Önce listeden tamamlanmış bir randevu seçin."); return; }
        if (r.DurumId != RandevuDurum.Tamamlandi) { Mesaj.Uyari("Yalnızca tamamlanmış randevular değerlendirilebilir. Geçmiş randevuları görmek için kutuyu işaretleyin."); return; }
        if (r.Puan != null) { Mesaj.Bilgi($"Bu randevuya {r.Puan}/5 puan verdiniz. Teşekkürler!"); return; }
        using var f = new FrmDegerlendirme(r);
        if (f.ShowDialog(this) == DialogResult.OK) Yenile();
    }

    private void Goster()
    {
        var liste = _gecmis.Checked
            ? _tum.OrderByDescending(r => r.BaslangicZamani).ToList()
            : _tum.Where(r => r.BaslangicZamani >= DateTime.Today).OrderBy(r => r.BaslangicZamani).ToList();
        _grid.DataSource = liste;
        GridYardimci.Kolonlar(_gv,
            (nameof(RandevuDetayDto.BaslangicZamani), "Tarih / saat"), (nameof(RandevuDetayDto.Poliklinik), "Poliklinik"),
            (nameof(RandevuDetayDto.DoktorAdSoyad), "Doktor"), (nameof(RandevuDetayDto.Durum), "Durum"),
            (nameof(RandevuDetayDto.Sikayet), "Şikâyet"), (nameof(RandevuDetayDto.PuanYildiz), "Puanım"),
            (nameof(RandevuDetayDto.IptalNedeni), "İptal nedeni"));
        GridYardimci.TarihBicimi(_gv, nameof(RandevuDetayDto.BaslangicZamani), "dd.MM.yyyy ddd HH:mm");
        _gv.BestFitColumns();
    }

    private void IptalEt()
    {
        if (_gv.GetFocusedRow() is not RandevuDetayDto r) { Mesaj.Uyari("Önce listeden bir randevu seçin."); return; }
        var neden = XtraInputBox.Show($"{r.BaslangicZamani:dd MMMM yyyy HH:mm} - {r.DoktorAdSoyad}\nİptal nedeniniz (isteğe bağlı):", "Randevu iptali", "");
        if (neden == null) return;   // vazgeçildi
        if (Mesaj.Sonuc(_randevu.Iptal(r.RandevuId, neden))) Yenile();
    }
}
