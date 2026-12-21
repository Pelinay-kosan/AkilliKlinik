using System.ComponentModel;
using AkilliKlinik.BLL.Abstract;
using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.BLL.YapayZeka;
using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.UI.Helpers;
using AkilliKlinik.UI.Raporlar;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraLayout;
using DevExpress.XtraTab;

namespace AkilliKlinik.UI.Forms.Doktor;

/// <summary>
/// Muayene ekranı: üstte hasta kimliği ve uyarılar (alerji / kronik hastalık), solda geçmiş muayeneler,
/// sağda şikâyet-bulgu-not, ICD-10 tanıları ve reçete. Kaydet ile randevu "Tamamlandı" olur; PDF özet/reçete alınır.
/// </summary>
public class FrmMuayene : XtraForm
{
    /// <summary>Ekran ölçeği %100 değilse form ve içeriği bir kez ölçeklenir (bkz. Olcek).</summary>
    protected override void OnLoad(EventArgs e)
    {
        Olcek.FormuOlcekle(this);
        base.OnLoad(e);
    }

    private readonly MuayeneManager _muayene = new();
    private readonly DoktorAracManager _arac = new();
    private readonly MuayeneEkranVerisi _veri = null!;
    private int? _muayeneId;
    private readonly Asistan _asistan = new();
    private List<Tani> _tumTanilar = new();
    private List<Ilac> _tumIlaclar = new();
    private YapayZekaPaneli? _gecmisOzeti;

    private readonly MemoEdit _sikayet = new(), _bulgular = new(), _notlar = new();
    private readonly SearchLookUpEdit _taniSec = new();
    private readonly GridControl _gridTani;
    private readonly GridView _gvTani;
    private readonly BindingList<TaniSatiri> _tanilar = new();
    private readonly GridControl _gridRecete;
    private readonly GridView _gvRecete;
    private readonly BindingList<ReceteSatirDto> _recete = new() { AllowNew = true, AllowRemove = true };
    private readonly SimpleButton _pdf = new() { Text = "PDF muayene özeti / reçete" };

    public bool Yuklendi { get; }

    public FrmMuayene(int randevuId)
    {
        var sonuc = _muayene.EkranVerisi(randevuId);
        if (!sonuc.Basarili) { Mesaj.Uyari(sonuc.Mesaj); return; }
        _veri = sonuc.Veri!;
        Yuklendi = true;
        _muayeneId = _veri.MevcutMuayene?.MuayeneId;
        _tumTanilar = _muayene.Tanilar();
        _tumIlaclar = _muayene.Ilaclar();

        Text = $"Muayene - {_veri.Hasta.AdSoyad} ({_veri.Randevu.BaslangicZamani:dd.MM.yyyy HH:mm})";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(1280, 820);
        MinimumSize = new Size(1100, 700);
        IconOptions.SvgImage = Ikon.Svg(Ikon.Saglik);

        _gridTani = GridYardimci.Olustur(out _gvTani, duzenlenebilir: true);
        _gridRecete = GridYardimci.Olustur(out _gvRecete, duzenlenebilir: true);

        Controls.Add(GovdeOlustur());
        Controls.Add(UstBilgiOlustur());
        Controls.Add(AltCubukOlustur());
        Doldur();
        // Muayene öncesi hasta geçmişi özeti pencere açılınca arka planda hazırlanır (internet yoksa anında kural tabanlı özet)
        Shown += (_, _) => _gecmisOzeti?.Baslat();
    }

    // ---------------- Üst: hasta kimliği ve uyarılar ----------------
    private Control UstBilgiOlustur()
    {
        var h = _veri.Hasta;
        var panel = new PanelControl { Dock = DockStyle.Top, Height = 96, Padding = new System.Windows.Forms.Padding(12, 8, 12, 8) };

        var kimlik = new LabelControl
        {
            AllowHtmlString = true,
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Text = $"<size=+4><b>{h.AdSoyad}</b></size>   {h.Yas} yaş, {h.Cinsiyet}" +
                   $"   |   T.C. {h.TcKimlikNo}   |   Kan grubu: {h.KanGrubu ?? "-"}   |   Tel: {h.Telefon}"
        };

        var alerji = _veri.Alerjiler.Count == 0 ? "Bilinen alerji yok" : string.Join(", ", _veri.Alerjiler.Select(a => a.Ad));
        var kronik = _veri.KronikHastaliklar.Count == 0 ? "Yok" : string.Join(", ", _veri.KronikHastaliklar.Select(k => k.Ad));
        var uyari = new LabelControl
        {
            AllowHtmlString = true,
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Padding = new System.Windows.Forms.Padding(0, 6, 0, 0),
            Text = (_veri.Alerjiler.Count > 0 ? $"<color=Firebrick><b>⚠ ALERJİ: {alerji}</b></color>" : $"<color=Gray>{alerji}</color>") +
                   $"     <b>Kronik hastalıklar:</b> {kronik}"
        };
        panel.Controls.Add(uyari);
        panel.Controls.Add(kimlik);
        return panel;
    }

    // ---------------- Gövde ----------------
    private Control GovdeOlustur()
    {
        var split = new SplitContainerControl { Dock = DockStyle.Fill, SplitterPosition = 400 };
        split.Panel1.Controls.Add(GecmisOlustur());

        var sekmeler = new XtraTabControl { Dock = DockStyle.Fill };
        sekmeler.TabPages.Add(Sekme("Şikâyet, bulgular ve notlar", NotlarOlustur()));
        sekmeler.TabPages.Add(Sekme("Tanılar (ICD-10)", TanilarOlustur()));
        sekmeler.TabPages.Add(Sekme("Reçete", ReceteOlustur()));
        split.Panel2.Controls.Add(sekmeler);
        return split;
    }

    private static XtraTabPage Sekme(string baslik, Control icerik)
    {
        var s = new XtraTabPage { Text = baslik, Padding = new System.Windows.Forms.Padding(6) };
        icerik.Dock = DockStyle.Fill;
        s.Controls.Add(icerik);
        return s;
    }

    private Control GecmisOlustur()
    {
        var grid = GridYardimci.Olustur(out var gv);
        gv.OptionsView.ShowGroupPanel = false;
        gv.OptionsView.ShowAutoFilterRow = false;
        gv.OptionsView.RowAutoHeight = true;
        grid.DataSource = _veri.Gecmis;
        GridYardimci.Kolonlar(gv, (nameof(HastaGecmisDto.MuayeneTarihi), "Tarih"), (nameof(HastaGecmisDto.Poliklinik), "Poliklinik"),
            (nameof(HastaGecmisDto.Tanilar), "Tanılar"), (nameof(HastaGecmisDto.Notlar), "Not"));
        GridYardimci.TarihBicimi(gv, nameof(HastaGecmisDto.MuayeneTarihi), "dd.MM.yyyy");
        var memo = new RepositoryItemMemoEdit { WordWrap = true };
        grid.RepositoryItems.Add(memo);
        gv.Columns[nameof(HastaGecmisDto.Tanilar)].ColumnEdit = memo;
        gv.Columns[nameof(HastaGecmisDto.Notlar)].ColumnEdit = memo;

        var g = new GroupControl { Text = $"Geçmiş muayeneler ({_veri.Gecmis.Count})", Dock = DockStyle.Fill };
        grid.Dock = DockStyle.Fill;
        g.Controls.Add(grid);

        var h = _veri.Hasta;
        _gecmisOzeti = new YapayZekaPaneli("Muayene öncesi hasta özeti", "Yeniden özetle",
            "Hastanın alerjileri, kronik hastalıkları ve geçmiş muayeneleri burada kısa bir özet olarak görünecek.")
        {
            Dock = DockStyle.Top,
            Height = 250,
            Is = () => _asistan.HastaOzeti(h.Yas, h.Cinsiyet, _veri.KronikHastaliklar, _veri.Alerjiler, _veri.Gecmis,
                sonSikayet: _veri.Randevu.Sikayet)
        };
        var kap = new Panel { Dock = DockStyle.Fill };
        var ara = new Panel { Dock = DockStyle.Top, Height = 8 };
        kap.Controls.Add(g);
        kap.Controls.Add(ara);
        kap.Controls.Add(_gecmisOzeti);
        return kap;
    }

    private Control NotlarOlustur()
    {
        var lc = new LayoutControl();
        foreach (var (baslik, memo, yukseklik) in new[] { ("Şikâyet (hastanın ifadesi)", _sikayet, 110), ("Muayene bulguları", _bulgular, 170), ("Doktor notu / öneriler", _notlar, 150) })
        {
            var item = lc.Root.AddItem(baslik, memo);
            item.TextLocation = Locations.Top;
            item.SizeConstraintsType = SizeConstraintsType.Custom;
            item.MinSize = new Size(100, yukseklik);
            item.MaxSize = new Size(0, yukseklik);
        }
        // Gemini ile madde madde klinik özet (anahtar yoksa ne yapılacağını söyler)
        var ozetle = new SimpleButton { Text = "✨  Yapay zekâ ile özetle" };
        ozetle.ImageOptions.SvgImage = Ikon.Svg(Ikon.YapayZeka);
        ozetle.ToolTip = "Şikâyet, bulgu, not, tanı ve reçeteden kısa bir klinik özet çıkarır. Özeti kontrol edip notlara ekleyebilirsiniz.";
        ozetle.Click += (_, _) => YapayZekaOzeti();
        var oi = lc.Root.AddItem("", ozetle);
        oi.TextVisible = false;
        oi.SizeConstraintsType = SizeConstraintsType.Custom;
        oi.MinSize = new Size(220, 38);
        oi.MaxSize = new Size(260, 38);

        // Notlardan katalogdaki tanı ve ilaçları önerir; hekim seçtiklerini tek tıkla ekler
        var oner = new SimpleButton { Text = "✨  Tanı ve reçete öner" };
        oner.ImageOptions.SvgImage = Ikon.Svg(Ikon.YapayZeka);
        YapayZekaPaneli.MorDugme(oner);
        oner.ToolTip = "Şikâyet, bulgu ve notlara göre ICD-10 tanı ve ilaç önerir. Alerjisi olan ilaçlar önerilmez. Son karar hekimindir.";
        oner.Click += (_, _) => TaniReceteOner(oner);
        var ri = lc.Root.AddItem("", oner);
        ri.TextVisible = false;
        ri.SizeConstraintsType = SizeConstraintsType.Custom;
        ri.MinSize = new Size(220, 38);
        ri.MaxSize = new Size(260, 38);
        lc.Root.AddItem(new EmptySpaceItem());
        return lc;
    }

    private bool _ozetSuruyor;

    /// <summary>Yapay zekâ özeti arka planda istenir: istek sürerken (en fazla ~15 sn) pencere donmaz.</summary>
    private async void YapayZekaOzeti()
    {
        if (_ozetSuruyor) return;
        _gvTani.CloseEditor();
        _gvRecete.CloseEditor();
        var ilacAdlari = _tumIlaclar.ToDictionary(i => i.IlacId, i => i.Ad);
        var kayit = new MuayeneKayitDto { Sikayet = Bos(_sikayet.Text), Bulgular = Bos(_bulgular.Text), Notlar = Bos(_notlar.Text) };
        var tanilar = _tanilar.Select(t => t.Gorunen).ToList();
        var ilaclar = _recete.Where(r => r.IlacId > 0).Select(r => $"{(ilacAdlari.TryGetValue(r.IlacId, out var ad) ? ad : r.IlacAdi)} {r.Doz} {r.KullanimSekli}".Trim()).ToList();

        _ozetSuruyor = true;
        var eskiBaslik = Text;
        Text = eskiBaslik + "  —  yapay zekâ özeti hazırlanıyor...";
        UseWaitCursor = true;
        AkilliKlinik.BLL.Results.IslemSonucu<string> sonuc;
        try
        {
            sonuc = await Task.Run(() => _muayene.YapayZekaOzeti(kayit, tanilar, ilaclar));
        }
        finally
        {
            _ozetSuruyor = false;
            if (!IsDisposed) { UseWaitCursor = false; Text = eskiBaslik; }
        }
        if (IsDisposed) return;
        if (!sonuc.Basarili) { Mesaj.Uyari(sonuc.Mesaj, "Yapay zekâ"); return; }

        var kutu = new MemoEdit { Text = sonuc.Veri!.Replace("\r\n", "\n").Replace("\n", Environment.NewLine), Size = new Size(560, 240) };
        kutu.Properties.ScrollBars = ScrollBars.Vertical;
        var cevap = XtraDialog.Show(this, kutu, "✨ Yapay zekâ özeti — kontrol edip düzenleyebilirsiniz. Notlara eklensin mi?", MessageBoxButtons.YesNo);
        if (cevap != DialogResult.Yes) return;
        var ek = $"Yapay zekâ özeti ({DateTime.Now:dd.MM.yyyy HH:mm}):{Environment.NewLine}{kutu.Text.Trim()}";
        _notlar.Text = string.IsNullOrWhiteSpace(_notlar.Text) ? ek : _notlar.Text.TrimEnd() + Environment.NewLine + Environment.NewLine + ek;
    }

    private bool _oneriSuruyor;

    /// <summary>"Tanı ve reçete öner": arka planda çalışır, sonuçları onay kutulu bir listede gösterir.</summary>
    private async void TaniReceteOner(SimpleButton dugme)
    {
        if (_oneriSuruyor) return;
        _oneriSuruyor = true;
        var eskiMetin = dugme.Text;
        dugme.Text = "Öneriler hazırlanıyor...";
        dugme.Enabled = false;
        string sik = _sikayet.Text, bul = _bulgular.Text, not = _notlar.Text;
        var alerjiler = _veri.Alerjiler.Select(a => a.Ad).ToList();
        TaniReceteOnerisi o;
        try
        {
            o = await Task.Run(() => _asistan.TaniReceteOner(sik, bul, not, _tumTanilar, _tumIlaclar, alerjiler));
        }
        catch (Exception ex)
        {
            HataKaydi.Yaz(ex, "TaniReceteOner");
            if (!IsDisposed) Mesaj.Uyari("Öneri hazırlanamadı: " + ex.Message, "Yapay zekâ");
            return;
        }
        finally
        {
            _oneriSuruyor = false;
            if (!dugme.IsDisposed) { dugme.Text = eskiMetin; dugme.Enabled = true; }
        }
        if (IsDisposed) return;
        if (o.Tanilar.Count == 0 && o.Ilaclar.Count == 0)
        {
            Mesaj.Bilgi(o.Aciklama + (o.Not == null ? "" : "\n\n" + o.Not), "Yapay zekâ önerisi");
            return;
        }

        var liste = new DevExpress.XtraEditors.CheckedListBoxControl { Dock = DockStyle.Fill, CheckOnClick = true };
        liste.Appearance.Font = Tema.Yazi(10f);
        foreach (var t in o.Tanilar) liste.Items.Add(t, "Tanı:  " + t.Gorunen, CheckState.Checked, true);
        foreach (var i in o.Ilaclar) liste.Items.Add(i, $"İlaç:  {i.Ad}" + (string.IsNullOrWhiteSpace(i.EtkenMadde) ? "" : $"  ({i.EtkenMadde})"), CheckState.Checked, true);
        var aciklama = new LabelControl
        {
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Padding = new System.Windows.Forms.Padding(2, 2, 2, 8),
            Text = (string.IsNullOrWhiteSpace(o.Aciklama) ? "" : o.Aciklama + "\n") +
                   (o.YapayZekaIle ? "✓ Gemini ile hazırlandı. Eklemek istediklerinizi işaretli bırakın." : "ⓘ " + o.Not)
        };
        aciklama.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        aciklama.Appearance.ForeColor = o.YapayZekaIle ? Tema.Metin : Tema.Uyari;
        var kap = new Panel { Size = new Size(560, 260) };
        kap.Controls.Add(liste);
        kap.Controls.Add(aciklama);
        if (XtraDialog.Show(this, kap, "✨ Tanı ve reçete önerisi — son karar hekimindir", MessageBoxButtons.OKCancel) != DialogResult.OK) return;

        int tani = 0, ilac = 0;
        _gvRecete.CloseEditor();
        foreach (DevExpress.XtraEditors.Controls.CheckedListBoxItem oge in liste.Items)
        {
            if (oge.CheckState != CheckState.Checked) continue;
            if (oge.Value is Tani t && _tanilar.All(x => x.TaniId != t.TaniId))
            {
                _tanilar.Add(new TaniSatiri { TaniId = t.TaniId, Gorunen = t.Gorunen, Ana = _tanilar.Count == 0 });
                tani++;
            }
            else if (oge.Value is Ilac i && _recete.All(r => r.IlacId != i.IlacId))
            {
                _recete.Add(new ReceteSatirDto { IlacId = i.IlacId, IlacAdi = i.Ad, Doz = "1 tablet", KullanimSekli = "", Adet = 1 });
                ilac++;
            }
        }
        if (tani + ilac > 0)
            Animasyon.Bildirim(this, "Öneriler eklendi", $"{tani} tanı, {ilac} ilaç eklendi." + (ilac > 0 ? " Reçete sekmesinde kullanım şeklini girin." : ""), Ikon.Onay);
    }

    private Control TanilarOlustur()
    {
        _taniSec.Properties.DataSource = _tumTanilar;
        _taniSec.Properties.DisplayMember = nameof(Tani.Gorunen);
        _taniSec.Properties.ValueMember = nameof(Tani.TaniId);
        _taniSec.Properties.NullText = "Tanı aramak için ICD kodu veya ad yazın (ör. J02, farenjit)...";
        _taniSec.Properties.PopupView.OptionsBehavior.AutoPopulateColumns = true;
        _taniSec.Properties.PopulateViewColumns();
        if (_taniSec.Properties.PopupView is GridView pv)
        {
            GridYardimci.Kolonlar(pv, (nameof(Tani.IcdKodu), "ICD-10"), (nameof(Tani.Ad), "Tanı"));
            pv.Columns[nameof(Tani.IcdKodu)].Width = 70;
        }
        _taniSec.EditValueChanged += (_, _) =>
        {
            if (_taniSec.GetSelectedDataRow() is not Tani t) return;
            if (_tanilar.All(x => x.TaniId != t.TaniId))
                _tanilar.Add(new TaniSatiri { TaniId = t.TaniId, Gorunen = t.Gorunen, Ana = _tanilar.Count == 0 });
            BeginInvoke(() => _taniSec.EditValue = null);
        };

        _gridTani.DataSource = _tanilar;
        GridYardimci.Kolonlar(_gvTani, (nameof(TaniSatiri.Ana), "Ana tanı"), (nameof(TaniSatiri.Gorunen), "Tanı"));
        _gvTani.Columns[nameof(TaniSatiri.Gorunen)].OptionsColumn.AllowEdit = false;
        _gvTani.Columns[nameof(TaniSatiri.Ana)].Width = 70;
        _gvTani.OptionsView.ShowGroupPanel = false;
        _gvTani.CellValueChanging += (_, e) =>
        {
            // Tek bir ana tanı olabilir
            if (e.Column.FieldName != nameof(TaniSatiri.Ana) || e.Value is not true) return;
            foreach (var t in _tanilar) t.Ana = false;
            _gvTani.RefreshData();
        };
        _gvTani.KeyDown += (_, e) => { if (e.KeyCode == Keys.Delete) TaniSil(); };

        var sil = new SimpleButton { Text = "Seçili tanıyı çıkar" };
        sil.ImageOptions.SvgImage = Ikon.Svg(Ikon.Sil);
        sil.Click += (_, _) => TaniSil();

        var lc = new LayoutControl();
        var s = lc.Root.AddItem("Tanı ekle", _taniSec);
        s.TextLocation = Locations.Top;
        lc.Root.AddItem("", _gridTani).TextVisible = false;
        var b = lc.Root.AddItem("", sil);
        b.TextVisible = false;
        b.SizeConstraintsType = SizeConstraintsType.Custom;
        b.MinSize = b.MaxSize = new Size(190, 34);
        return lc;
    }

    private void TaniSil()
    {
        if (_gvTani.GetFocusedRow() is not TaniSatiri t) return;
        _tanilar.Remove(t);
        if (_tanilar.Count > 0 && !_tanilar.Any(x => x.Ana)) { _tanilar[0].Ana = true; _gvTani.RefreshData(); }
    }

    private Control ReceteOlustur()
    {
        var ilaclar = _tumIlaclar;
        var ilacSec = new RepositoryItemSearchLookUpEdit
        {
            DataSource = ilaclar,
            DisplayMember = nameof(Ilac.Ad),
            ValueMember = nameof(Ilac.IlacId),
            NullText = "(ilaç seçin)"
        };
        ilacSec.PopulateViewColumns();
        if (ilacSec.PopupView is GridView ipv)
            GridYardimci.Kolonlar(ipv, (nameof(Ilac.Ad), "İlaç"), (nameof(Ilac.EtkenMadde), "Etken madde"), (nameof(Ilac.Form), "Form"));

        var kullanim = new RepositoryItemComboBox();
        kullanim.Items.AddRange(new[] { "Günde 1 x 1", "Günde 2 x 1", "Günde 3 x 1", "Sabah aç karnına 1 x 1", "Tok karnına 2 x 1", "Tok karnına 3 x 1", "Gece yatarken 1 x 1", "Ağrı olduğunda, günde en fazla 3 kez" });
        var adet = new RepositoryItemSpinEdit { MinValue = 1, MaxValue = 10, IsFloatValue = false };
        var gun = new RepositoryItemSpinEdit { MinValue = 0, MaxValue = 90, IsFloatValue = false };
        _gridRecete.RepositoryItems.AddRange(new RepositoryItem[] { ilacSec, kullanim, adet, gun });

        _gridRecete.DataSource = _recete;
        GridYardimci.Kolonlar(_gvRecete, (nameof(ReceteSatirDto.IlacId), "İlaç"), (nameof(ReceteSatirDto.Doz), "Doz"),
            (nameof(ReceteSatirDto.KullanimSekli), "Kullanım şekli"), (nameof(ReceteSatirDto.Adet), "Kutu"), (nameof(ReceteSatirDto.GunSayisi), "Gün"));
        _gvRecete.Columns[nameof(ReceteSatirDto.IlacId)].ColumnEdit = ilacSec;
        _gvRecete.Columns[nameof(ReceteSatirDto.KullanimSekli)].ColumnEdit = kullanim;
        _gvRecete.Columns[nameof(ReceteSatirDto.Adet)].ColumnEdit = adet;
        _gvRecete.Columns[nameof(ReceteSatirDto.GunSayisi)].ColumnEdit = gun;
        _gvRecete.Columns[nameof(ReceteSatirDto.IlacId)].Width = 260;
        _gvRecete.OptionsView.ShowGroupPanel = false;
        _gvRecete.OptionsView.NewItemRowPosition = NewItemRowPosition.Bottom;
        _gvRecete.NewItemRowText = "Yeni ilaç eklemek için tıklayın";
        _gvRecete.InitNewRow += (_, e) =>
        {
            _gvRecete.SetRowCellValue(e.RowHandle, nameof(ReceteSatirDto.Adet), (byte)1);
            _gvRecete.SetRowCellValue(e.RowHandle, nameof(ReceteSatirDto.Doz), "1 tablet");
        };
        _gvRecete.CellValueChanged += (_, e) =>
        {
            // İlaç adı PDF ve hata mesajları için satırda da tutulur
            if (e.Column.FieldName == nameof(ReceteSatirDto.IlacId) && _gvRecete.GetRow(e.RowHandle) is ReceteSatirDto s)
                s.IlacAdi = ilaclar.FirstOrDefault(i => i.IlacId == s.IlacId)?.Ad ?? "";
        };
        _gvRecete.KeyDown += (_, e) => { if (e.KeyCode == Keys.Delete && !_gvRecete.IsEditing) _gvRecete.DeleteSelectedRows(); };

        var alerjiNotu = new LabelControl
        {
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Padding = new System.Windows.Forms.Padding(2, 2, 2, 6),
            Text = _veri.Alerjiler.Count > 0
                ? "Dikkat - hastanın alerjileri: " + string.Join(", ", _veri.Alerjiler.Select(a => a.Ad))
                : "Satır silmek için Delete tuşunu kullanın. İlaç yazılmazsa reçete numarası oluşturulmaz."
        };
        if (_veri.Alerjiler.Count > 0) alerjiNotu.Appearance.ForeColor = Color.Firebrick;

        // Reçete şablonları: sık yazılan reçeteyi tek tıkla ekle / mevcut reçeteyi şablon olarak sakla
        var sablonCubugu = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, WrapContents = false, Padding = new System.Windows.Forms.Padding(0, 4, 0, 4) };
        var sablondan = new SimpleButton { Text = "Şablondan ekle", AutoSize = true, MinimumSize = new Size(0, 32), Margin = new System.Windows.Forms.Padding(0, 0, 8, 0) };
        sablondan.ImageOptions.SvgImage = Ikon.Svg(Ikon.Liste);
        sablondan.Click += (_, _) => SablonMenusu(sablondan);
        var kaydet = new SimpleButton { Text = "Şablon olarak kaydet", AutoSize = true, MinimumSize = new Size(0, 32) };
        kaydet.ImageOptions.SvgImage = Ikon.Svg(Ikon.Kaydet);
        kaydet.Click += (_, _) => SablonKaydet();
        sablonCubugu.Controls.Add(sablondan);
        sablonCubugu.Controls.Add(kaydet);

        var p = new PanelControl { BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        _gridRecete.Dock = DockStyle.Fill;
        p.Controls.Add(_gridRecete);
        p.Controls.Add(alerjiNotu);
        p.Controls.Add(sablonCubugu);
        return p;
    }

    private void SablonMenusu(Control dugme)
    {
        var s = _arac.Sablonlarim();
        if (!s.Basarili) { Mesaj.Uyari(s.Mesaj); return; }
        var menu = new ContextMenuStrip { ShowImageMargin = false, Font = Tema.Yazi(9.75f) };
        if (s.Veri!.Count == 0)
            menu.Items.Add(new ToolStripMenuItem("Henüz şablonunuz yok. Reçeteyi yazıp \"Şablon olarak kaydet\"e basın.") { Enabled = false });
        foreach (var sablon in s.Veri!)
        {
            var oge = new ToolStripMenuItem($"{sablon.Ad}   ({sablon.Satirlar.Count} ilaç)") { ToolTipText = sablon.Ozet };
            oge.Click += (_, _) => SablonuEkle(sablon.SablonId, sablon.Ad);
            var sil = new ToolStripMenuItem("Bu şablonu sil");
            sil.Click += (_, _) => { if (Mesaj.Onay($"\"{sablon.Ad}\" şablonu silinsin mi?")) Mesaj.Sonuc(_arac.SablonSil(sablon.SablonId)); };
            oge.DropDownItems.Add(sil);
            menu.Items.Add(oge);
        }
        menu.Closed += (_, _) => BeginInvoke(new Action(menu.Dispose));
        menu.Show(dugme, new Point(0, dugme.Height));
    }

    private void SablonuEkle(int sablonId, string ad)
    {
        var s = _arac.SablonuKullan(sablonId);
        if (!s.Basarili) { Mesaj.Uyari(s.Mesaj); return; }
        _gvRecete.CloseEditor();
        var mevcut = _recete.Where(r => r.IlacId > 0).Select(r => r.IlacId).ToHashSet();
        int eklenen = 0;
        foreach (var satir in s.Veri!.Where(x => !mevcut.Contains(x.IlacId)))
        {
            _recete.Add(new ReceteSatirDto { IlacId = satir.IlacId, IlacAdi = satir.IlacAdi, Doz = satir.Doz, KullanimSekli = satir.KullanimSekli, Adet = satir.Adet, GunSayisi = satir.GunSayisi });
            eklenen++;
        }
        // Alerji uyarısı: şablondaki ilaç adı hastanın alerjisini içeriyorsa
        var riskli = s.Veri!.Where(x => _veri.Alerjiler.Any(a => x.IlacAdi.Contains(a.Ad, StringComparison.CurrentCultureIgnoreCase))).Select(x => x.IlacAdi).ToList();
        Animasyon.Bildirim(this, "Şablon eklendi", eklenen == 0 ? $"\"{ad}\" ilaçları zaten reçetede." : $"\"{ad}\" şablonundan {eklenen} ilaç eklendi.", Ikon.Onay);
        if (riskli.Count > 0) Mesaj.Uyari("Dikkat: hastanın alerji kaydıyla eşleşen ilaç olabilir:\n" + string.Join(", ", riskli));
    }

    private void SablonKaydet()
    {
        _gvRecete.CloseEditor();
        _gvRecete.UpdateCurrentRow();
        var ad = XtraInputBox.Show("Şablonun adı (ör. Üst solunum yolu enfeksiyonu).\nAynı adla kayıtlı şablon varsa güncellenir:", "Reçete şablonu", "");
        if (string.IsNullOrWhiteSpace(ad)) return;
        Mesaj.Sonuc(_arac.SablonKaydet(ad, _recete.ToList()));
    }

    // ---------------- Alt çubuk ----------------
    private Control AltCubukOlustur()
    {
        var panel = new PanelControl { Dock = DockStyle.Bottom, Height = 56, Padding = new System.Windows.Forms.Padding(10) };
        var kaydet = new SimpleButton { Text = "Kaydet ve muayeneyi tamamla", Dock = DockStyle.Right, Width = 250 };
        kaydet.ImageOptions.SvgImage = Ikon.Svg(Ikon.Kaydet);
        Tema.BirincilDugme(kaydet);
        kaydet.Click += (_, _) => Kaydet();

        _pdf.Dock = DockStyle.Right;
        _pdf.Width = 230;
        _pdf.ImageOptions.SvgImage = Ikon.Svg(Ikon.Pdf);
        _pdf.Click += (_, _) => PdfGoster();

        var kapat = new SimpleButton { Text = "Kapat", Dock = DockStyle.Left, Width = 110, DialogResult = DialogResult.Cancel };
        CancelButton = kapat;

        var bosluk = new PanelControl { Dock = DockStyle.Right, Width = 10, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        panel.Controls.Add(_pdf);
        panel.Controls.Add(bosluk);
        panel.Controls.Add(kaydet);
        panel.Controls.Add(kapat);
        return panel;
    }

    private void Doldur()
    {
        var m = _veri.MevcutMuayene;
        _sikayet.Text = m?.Sikayet ?? _veri.Randevu.Sikayet ?? "";
        _bulgular.Text = m?.Bulgular ?? "";
        _notlar.Text = m?.Notlar ?? "";

        var tumTanilar = (List<Tani>)_taniSec.Properties.DataSource;
        foreach (var id in _veri.MevcutTanilar)
            if (tumTanilar.FirstOrDefault(t => t.TaniId == id) is { } t)
                _tanilar.Add(new TaniSatiri { TaniId = t.TaniId, Gorunen = t.Gorunen, Ana = _tanilar.Count == 0 });
        foreach (var r in _veri.MevcutRecete) _recete.Add(r);

        _pdf.Enabled = _muayeneId != null;
    }

    private void Kaydet()
    {
        _gvRecete.CloseEditor();
        _gvRecete.UpdateCurrentRow();
        _gvTani.CloseEditor();
        _gvTani.UpdateCurrentRow();

        var kayit = new MuayeneKayitDto
        {
            RandevuId = _veri.Randevu.RandevuId,
            Sikayet = Bos(_sikayet.Text),
            Bulgular = Bos(_bulgular.Text),
            Notlar = Bos(_notlar.Text),
            TaniIdleri = _tanilar.Select(t => t.TaniId).ToList(),
            AnaTaniId = _tanilar.FirstOrDefault(t => t.Ana)?.TaniId,
            ReceteSatirlari = _recete.Where(r => r.IlacId > 0 || !string.IsNullOrWhiteSpace(r.KullanimSekli)).ToList()
        };
        var sonuc = _muayene.Kaydet(kayit);
        if (!Mesaj.Sonuc(sonuc, basariMesajiGoster: false)) return;

        _muayeneId = sonuc.Veri;
        _pdf.Enabled = true;
        if (Mesaj.Onay(sonuc.Mesaj + "\n\nMuayene özeti / reçete PDF olarak görüntülensin mi?", "Muayene kaydedildi"))
            PdfGoster();
    }

    private static string? Bos(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private void PdfGoster()
    {
        if (_muayeneId is not int id) { Mesaj.Uyari("Önce muayeneyi kaydedin."); return; }
        var ozet = _muayene.Ozet(id);
        if (!ozet.Basarili) { Mesaj.Uyari(ozet.Mesaj); return; }
        MuayeneRaporu.Onizle(ozet.Veri!, this);
    }

    /// <summary>Tanı tablosunun satırı.</summary>
    public class TaniSatiri
    {
        public int TaniId { get; set; }
        public string Gorunen { get; set; } = "";
        public bool Ana { get; set; }
    }
}
