using System.ComponentModel;
using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.UI.Helpers;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraLayout;
using DevExpress.XtraTab;

namespace AkilliKlinik.UI.Forms.Yonetici;

/// <summary>
/// Doktor listesi + seçili doktorun bilgileri, haftalık çalışma planı ve izinleri.
/// Randevu slotları buradaki çalışma saati ve muayene süresinden üretilir.
/// </summary>
public class UcDoktorlar : UcTemel
{
    private readonly YonetimManager _yonetim = new();
    private readonly GridControl _grid;
    private readonly GridView _gv;
    private DoktorListeDto? _secili;

    // Bilgiler sekmesi
    private readonly LookUpEdit _poliklinik = new();
    private readonly ComboBoxEdit _unvan = new();
    private readonly SpinEdit _sure = new();

    // Çalışma saatleri sekmesi
    private readonly GridControl _gridSaat;
    private readonly GridView _gvSaat;
    private BindingList<CalismaGunu> _gunler = new();

    // İzinler sekmesi
    private readonly GridControl _gridIzin;
    private readonly GridView _gvIzin;
    private readonly DateEdit _izinBas = new(), _izinBit = new();
    private readonly TextEdit _izinAciklama = new();

    public UcDoktorlar()
    {
        _grid = GridYardimci.Olustur(out _gv);
        _gv.FocusedRowChanged += (_, _) => DoktorSec(_gv.GetFocusedRow() as DoktorListeDto);
        _gridSaat = GridYardimci.Olustur(out _gvSaat, duzenlenebilir: true);
        _gridIzin = GridYardimci.Olustur(out _gvIzin);
        _gvIzin.OptionsFind.AlwaysVisible = false;
        _gvIzin.OptionsView.ShowAutoFilterRow = false;
        _gvIzin.OptionsView.ShowGroupPanel = false;

        Dugme("Excel / PDF", Ikon.Excel, () => GridYardimci.DisaAktar(_grid, "Doktorlar"));

        var sekmeler = new XtraTabControl { Dock = DockStyle.Fill };
        sekmeler.TabPages.Add(Sekme("Bilgiler", BilgilerOlustur()));
        sekmeler.TabPages.Add(Sekme("Haftalık çalışma saatleri", SaatlerOlustur()));
        sekmeler.TabPages.Add(Sekme("İzinler", IzinlerOlustur()));

        var split = new SplitContainerControl { SplitterPosition = 560 };
        split.Panel1.Controls.Add(_grid);
        split.Panel2.Controls.Add(sekmeler);
        IcerikEkle(split);
    }

    private static XtraTabPage Sekme(string baslik, Control icerik)
    {
        var s = new XtraTabPage { Text = baslik };
        icerik.Dock = DockStyle.Fill;
        s.Controls.Add(icerik);
        return s;
    }

    // ---------------- Bilgiler ----------------
    private Control BilgilerOlustur()
    {
        _poliklinik.Properties.DisplayMember = nameof(Poliklinik.Ad);
        _poliklinik.Properties.ValueMember = nameof(Poliklinik.PoliklinikId);
        _poliklinik.Properties.Columns.Add(new LookUpColumnInfo(nameof(Poliklinik.Ad), "Poliklinik"));
        _poliklinik.Properties.ShowHeader = false;
        _unvan.Properties.Items.AddRange(new[] { "Dr.", "Uzm. Dr.", "Op. Dr.", "Doç. Dr.", "Prof. Dr." });
        _sure.Properties.MinValue = 5;
        _sure.Properties.MaxValue = 60;
        _sure.Properties.Increment = 5;
        _sure.Properties.IsFloatValue = false;

        var kaydet = new SimpleButton { Text = "Bilgileri kaydet" };
        kaydet.ImageOptions.SvgImage = Ikon.Svg(Ikon.Kaydet);
        Tema.BirincilDugme(kaydet);
        kaydet.Click += (_, _) => BilgileriKaydet();

        var lc = new LayoutControl();
        lc.Root.AddItem("Poliklinik", _poliklinik).TextLocation = Locations.Top;
        lc.Root.AddItem("Unvan", _unvan).TextLocation = Locations.Top;
        lc.Root.AddItem("Muayene süresi (dakika) - randevu aralığını belirler", _sure).TextLocation = Locations.Top;
        var k = lc.Root.AddItem("", kaydet);
        k.TextVisible = false;
        k.SizeConstraintsType = SizeConstraintsType.Custom;
        k.MinSize = k.MaxSize = new Size(180, 36);
        lc.Root.AddItem(new EmptySpaceItem());
        return lc;
    }

    private void BilgileriKaydet()
    {
        if (_secili == null) return;
        var sonuc = _yonetim.DoktorGuncelle(new AkilliKlinik.Entities.Concrete.Doktor
        {
            DoktorId = _secili.DoktorId,
            KullaniciId = _secili.KullaniciId,
            PoliklinikId = _poliklinik.EditValue is int p ? p : _secili.PoliklinikId,
            Unvan = _unvan.Text,
            MuayeneSuresiDk = Convert.ToByte(_sure.Value)
        });
        if (Mesaj.Sonuc(sonuc)) Yenile();
    }

    // ---------------- Çalışma saatleri ----------------
    private Control SaatlerOlustur()
    {
        _gvSaat.OptionsView.ShowGroupPanel = false;
        _gvSaat.OptionsCustomization.AllowSort = false;
        _gvSaat.OptionsCustomization.AllowFilter = false;

        var saat = new RepositoryItemTimeEdit();
        saat.DisplayFormat.FormatType = FormatType.DateTime;
        saat.DisplayFormat.FormatString = "HH:mm";
        saat.EditFormat.FormatType = FormatType.DateTime;
        saat.EditFormat.FormatString = "HH:mm";
        _gridSaat.RepositoryItems.Add(saat);

        _gridSaat.DataSource = _gunler;
        GridYardimci.Kolonlar(_gvSaat,
            (nameof(CalismaGunu.GunAdi), "Gün"), (nameof(CalismaGunu.Calisiyor), "Çalışıyor"),
            (nameof(CalismaGunu.Baslangic), "Başlangıç"), (nameof(CalismaGunu.Bitis), "Bitiş"),
            (nameof(CalismaGunu.OgleArasiVar), "Öğle arası"),
            (nameof(CalismaGunu.OgleBaslangic), "Öğle başı"), (nameof(CalismaGunu.OgleBitis), "Öğle sonu"));
        _gvSaat.Columns[nameof(CalismaGunu.GunAdi)].OptionsColumn.AllowEdit = false;
        foreach (var alan in new[] { nameof(CalismaGunu.Baslangic), nameof(CalismaGunu.Bitis), nameof(CalismaGunu.OgleBaslangic), nameof(CalismaGunu.OgleBitis) })
            _gvSaat.Columns[alan].ColumnEdit = saat;

        // Çalışılmayan günlerde saat hücreleri soluk görünür
        _gvSaat.RowCellStyle += (_, e) =>
        {
            if (_gvSaat.GetRow(e.RowHandle) is CalismaGunu { Calisiyor: false } && e.Column.FieldName != nameof(CalismaGunu.Calisiyor))
                e.Appearance.ForeColor = Color.Silver;
        };

        var kaydet = new SimpleButton { Text = "Çalışma saatlerini kaydet", Dock = DockStyle.Bottom, Height = 38 };
        kaydet.ImageOptions.SvgImage = Ikon.Svg(Ikon.Kaydet);
        Tema.BirincilDugme(kaydet);
        kaydet.Click += (_, _) => SaatleriKaydet();

        var bilgi = new LabelControl
        {
            Text = "Randevu slotları başlangıçtan bitişe kadar muayene süresi aralıklarıyla üretilir; öğle arası atlanır. Değişiklik mevcut randevuları etkilemez.",
            Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.Vertical, Padding = new System.Windows.Forms.Padding(4, 4, 4, 8)
        };
        bilgi.Appearance.ForeColor = Color.Gray;

        var panel = new PanelControl { BorderStyle = BorderStyles.NoBorder };
        panel.Controls.Add(_gridSaat);
        panel.Controls.Add(bilgi);
        panel.Controls.Add(kaydet);
        return panel;
    }

    private void SaatleriKaydet()
    {
        if (_secili == null) return;
        _gvSaat.CloseEditor();
        _gvSaat.UpdateCurrentRow();
        var saatler = _gunler.Where(g => g.Calisiyor).Select(g => new DoktorCalismaSaati
        {
            DoktorId = _secili.DoktorId,
            Gun = g.Gun,
            BaslangicSaati = g.Baslangic.TimeOfDay,
            BitisSaati = g.Bitis.TimeOfDay,
            OgleArasiBaslangic = g.OgleArasiVar ? g.OgleBaslangic.TimeOfDay : null,
            OgleArasiBitis = g.OgleArasiVar ? g.OgleBitis.TimeOfDay : null
        }).ToList();
        Mesaj.Sonuc(_yonetim.CalismaSaatleriKaydet(_secili.DoktorId, saatler));
    }

    // ---------------- İzinler ----------------
    private Control IzinlerOlustur()
    {
        _izinBas.DateTime = _izinBit.DateTime = DateTime.Today;
        _izinAciklama.Properties.NullValuePrompt = "Açıklama (yıllık izin, kongre ...)";

        var ekle = new SimpleButton { Text = "İzin ekle" };
        ekle.ImageOptions.SvgImage = Ikon.Svg(Ikon.Ekle);
        ekle.Click += (_, _) =>
        {
            if (_secili == null) return;
            if (Mesaj.Sonuc(_yonetim.IzinEkle(new DoktorIzni
            {
                DoktorId = _secili.DoktorId, BaslangicTarihi = _izinBas.DateTime.Date, BitisTarihi = _izinBit.DateTime.Date,
                Aciklama = string.IsNullOrWhiteSpace(_izinAciklama.Text) ? null : _izinAciklama.Text.Trim()
            }), basariMesajiGoster: false)) IzinleriYukle();
        };
        var sil = new SimpleButton { Text = "Seçili izni sil" };
        sil.ImageOptions.SvgImage = Ikon.Svg(Ikon.Sil);
        sil.Click += (_, _) =>
        {
            if (_gvIzin.GetFocusedRow() is DoktorIzni i && Mesaj.Onay("Seçili izin silinsin mi?")
                && Mesaj.Sonuc(_yonetim.IzinSil(i.IzinId), basariMesajiGoster: false)) IzinleriYukle();
        };

        var lc = new LayoutControl();
        var bas = lc.Root.AddItem("Başlangıç", _izinBas);
        var bit = lc.Root.AddItem("Bitiş", _izinBit, bas, DevExpress.XtraLayout.Utils.InsertType.Right);
        lc.Root.AddItem("Açıklama", _izinAciklama);
        var e = lc.Root.AddItem("", ekle);
        var s = lc.Root.AddItem("", sil, e, DevExpress.XtraLayout.Utils.InsertType.Right);
        e.TextVisible = s.TextVisible = false;
        var g = lc.Root.AddItem("", _gridIzin);
        g.TextVisible = false;
        _ = bit;
        return lc;
    }

    private void IzinleriYukle()
    {
        if (_secili == null) return;
        _gridIzin.DataSource = _yonetim.Izinler(_secili.DoktorId);
        GridYardimci.Kolonlar(_gvIzin, (nameof(DoktorIzni.BaslangicTarihi), "Başlangıç"), (nameof(DoktorIzni.BitisTarihi), "Bitiş"), (nameof(DoktorIzni.Aciklama), "Açıklama"));
        GridYardimci.TarihBicimi(_gvIzin, nameof(DoktorIzni.BaslangicTarihi), "dd.MM.yyyy");
        GridYardimci.TarihBicimi(_gvIzin, nameof(DoktorIzni.BitisTarihi), "dd.MM.yyyy");
    }

    // ---------------- Liste ----------------
    public override void Yenile()
    {
        var seciliId = _secili?.DoktorId;
        _poliklinik.Properties.DataSource = _yonetim.Poliklinikler(sadeceAktif: false);
        _grid.DataSource = _yonetim.Doktorlar(sadeceAktif: false);
        GridYardimci.Kolonlar(_gv,
            (nameof(DoktorListeDto.AdSoyad), "Doktor"), (nameof(DoktorListeDto.Poliklinik), "Poliklinik"),
            (nameof(DoktorListeDto.MuayeneSuresiDk), "Süre (dk)"), (nameof(DoktorListeDto.Telefon), "Telefon"),
            (nameof(DoktorListeDto.AktifMi), "Aktif"));

        if (seciliId != null)
        {
            var satir = _gv.LocateByValue(nameof(DoktorListeDto.DoktorId), seciliId.Value);
            if (satir >= 0) _gv.FocusedRowHandle = satir;
        }
        DoktorSec(_gv.GetFocusedRow() as DoktorListeDto);
    }

    private void DoktorSec(DoktorListeDto? d)
    {
        _secili = d;
        if (d == null) return;
        _poliklinik.EditValue = d.PoliklinikId;
        _unvan.Text = d.Unvan;
        _sure.Value = d.MuayeneSuresiDk;

        var kayitli = _yonetim.CalismaSaatleri(d.DoktorId).ToDictionary(c => c.Gun);
        _gunler = new BindingList<CalismaGunu>(Enumerable.Range(1, 7).Select(i =>
        {
            var gun = (byte)i;
            kayitli.TryGetValue(gun, out var c);
            return new CalismaGunu
            {
                Gun = gun,
                GunAdi = YonetimManager.GunAdi(gun),
                Calisiyor = c != null,
                Baslangic = Saat(c?.BaslangicSaati ?? new TimeSpan(9, 0, 0)),
                Bitis = Saat(c?.BitisSaati ?? new TimeSpan(17, 0, 0)),
                OgleArasiVar = c == null || c.OgleArasiBaslangic != null,
                OgleBaslangic = Saat(c?.OgleArasiBaslangic ?? new TimeSpan(12, 0, 0)),
                OgleBitis = Saat(c?.OgleArasiBitis ?? new TimeSpan(13, 0, 0))
            };
        }).ToList());
        _gridSaat.DataSource = _gunler;
        IzinleriYukle();
    }

    private static DateTime Saat(TimeSpan t) => DateTime.Today.Add(t);

    /// <summary>Çalışma saatleri tablosunun bir satırı (haftanın bir günü).</summary>
    public class CalismaGunu
    {
        public byte Gun { get; set; }
        public string GunAdi { get; set; } = "";
        public bool Calisiyor { get; set; }
        public DateTime Baslangic { get; set; }
        public DateTime Bitis { get; set; }
        public bool OgleArasiVar { get; set; }
        public DateTime OgleBaslangic { get; set; }
        public DateTime OgleBitis { get; set; }
    }
}
