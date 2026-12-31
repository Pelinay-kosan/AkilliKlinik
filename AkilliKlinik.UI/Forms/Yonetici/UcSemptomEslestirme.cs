using System.Drawing.Drawing2D;
using System.Globalization;
using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.UI.Helpers;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

using static AkilliKlinik.UI.Helpers.Olcek;

namespace AkilliKlinik.UI.Forms.Yonetici;

/// <summary>
/// Akıllı triyajın bilgi tabanı, üç sütunlu düzen:
///  sol   : aranabilir semptom listesi (her satırda ifade / poliklinik sayısı ve ana polikliniğin rengi),
///  orta  : seçili semptomun ifadeleri (etiket/çip olarak) ve yönlendirdiği poliklinikler (kaydırmalı ağırlık çubuğu),
///  sağ   : canlı triyaj testi; hastanın göreceği öneriler renkli çubuklarla.
/// </summary>
public class UcSemptomEslestirme : UcTemel
{
    private static readonly CultureInfo Tr = new("tr-TR");
    private readonly YonetimManager _yonetim = new();
    private readonly TriyajManager _triyaj = new();

    // Sol: liste
    private readonly TextEdit _ara = new();
    private readonly XtraScrollableControl _liste = new() { Dock = DockStyle.Fill };
    private readonly LabelControl _listeOzet = new() { Dock = DockStyle.Bottom, AutoSizeMode = LabelAutoSizeMode.None, Height = 28 };
    private List<SemptomOzet> _ozetler = new();

    // Orta: düzenleyici
    private readonly LabelControl _baslik = new() { AutoSizeMode = LabelAutoSizeMode.Horizontal };
    private readonly LabelControl _degisti = new() { AutoSizeMode = LabelAutoSizeMode.Horizontal, Visible = false };
    private readonly FlowLayoutPanel _ciplar = new() { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, BackColor = Color.Transparent, Padding = new Padding(0) };
    private readonly TextEdit _yeniIfade = new();
    private readonly FlowLayoutPanel _poliklinikSatirlari = new() { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Color.Transparent };
    private readonly LookUpEdit _poliklinikSec = new();
    private readonly LabelControl _bos = new() { AutoSizeMode = LabelAutoSizeMode.None, Dock = DockStyle.Fill, AllowHtmlString = true };
    private readonly Panel _duzenleyici = new() { Dock = DockStyle.Fill, BackColor = Color.Transparent };

    // Sağ: test
    private readonly MemoEdit _testSikayet = new();
    private readonly TestSonuclari _sonuclar = new() { Dock = DockStyle.Fill };

    private List<Poliklinik> _poliklinikler = new();
    private Semptom? _secili;
    private readonly List<string> _ifadeler = new();
    private readonly List<SemptomPoliklinik> _eslesmeler = new();
    private bool _kirli;
    private readonly AkilliKlinik.BLL.YapayZeka.Asistan _asistan = new();
    private readonly SimpleButton _yzDoldur = new() { Text = "✨  Yapay zekâ ile doldur" };
    private readonly LabelControl _yzNot = new() { AutoSizeMode = LabelAutoSizeMode.Horizontal, Text = "İfade ve poliklinikleri önerir; kaydetmeden önce düzenleyebilirsiniz." };
    private bool _yzSuruyor, _testSuruyor;

    public UcSemptomEslestirme()
    {
        Dugme("Yeni semptom", Ikon.Ekle, YeniSemptom);
        Tema.BirincilDugme(Dugme("Kaydet", Ikon.Kaydet, Kaydet));
        Dugme("Semptomu sil", Ikon.Sil, SemptomuSil);

        var govde = new TableLayoutPanel { ColumnCount = 3, RowCount = 1, BackColor = Color.Transparent, Padding = new Padding(2, 4, 2, 2) };
        govde.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 300));
        govde.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        govde.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 390));
        govde.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        govde.Controls.Add(ListeKarti(), 0, 0);
        govde.Controls.Add(DuzenleyiciKarti(), 1, 0);
        govde.Controls.Add(TestKarti(), 2, 0);
        IcerikEkle(govde);
    }

    // ------------------------------------------------------------------ Sol sütun
    private Control ListeKarti()
    {
        var kart = KartOlustur(Tema.Ana);
        var ust = new Panel { Dock = DockStyle.Top, Height = 78, BackColor = Color.Transparent };
        var baslik = new LabelControl { Text = "Semptomlar", Location = new Point(2, 0), AutoSizeMode = LabelAutoSizeMode.Horizontal };
        baslik.Appearance.Font = Tema.Baslik(12f);
        baslik.Appearance.ForeColor = Tema.Metin;
        _ara.Location = new Point(0, 34);
        _ara.Width = 250;
        _ara.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
        _ara.Properties.NullValuePrompt = "Semptom ara...";
        _ara.Properties.ContextImageOptions.SvgImage = Ikon.Svg(Ikon.Arama);
        _ara.Properties.ContextImageOptions.SvgImageSize = new Size(16, 16);
        _ara.EditValueChanged += (_, _) => ListeyiCiz();
        ust.Controls.Add(baslik);
        ust.Controls.Add(_ara);
        ust.Resize += (_, _) => _ara.Width = ust.Width - 2;

        _listeOzet.Appearance.ForeColor = Tema.SoluMetin;
        _listeOzet.Appearance.Font = Tema.Yazi(9f);
        _listeOzet.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;

        kart.Controls.Add(_liste);
        kart.Controls.Add(_listeOzet);
        kart.Controls.Add(ust);
        return kart;
    }

    private void ListeyiCiz()
    {
        var filtre = (_ara.Text ?? "").Trim();
        var gosterilen = _ozetler
            .Where(o => filtre.Length == 0
                        || Tr.CompareInfo.IndexOf(o.Semptom.Ad, filtre, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0
                        || o.Ifadeler.Any(i => Tr.CompareInfo.IndexOf(i, filtre, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0))
            .ToList();

        _liste.SuspendLayout();
        foreach (Control c in _liste.Controls.Cast<Control>().ToList()) c.Dispose();
        _liste.Controls.Clear();
        // Dock=Top kontrolleri ters sırayla eklenir
        for (int i = gosterilen.Count - 1; i >= 0; i--)
        {
            var o = gosterilen[i];
            var satir = new SemptomSatiri(o, o.Semptom.SemptomId == _secili?.SemptomId) { Dock = DockStyle.Top };
            satir.Click += (_, _) => SemptomSecIstegi(o.Semptom);
            _liste.Controls.Add(satir);
        }
        _liste.ResumeLayout();
        int eksik = _ozetler.Count(o => o.Ifadeler.Count == 0 || o.Poliklinikler.Count == 0);
        _listeOzet.Text = $"  {_ozetler.Count} semptom" + (eksik > 0 ? $"  ·  {eksik} tanesi eksik tanımlı" : "  ·  hepsi tanımlı");
    }

    // ------------------------------------------------------------------ Orta sütun
    private Control DuzenleyiciKarti()
    {
        var kart = KartOlustur(Tema.Mor);
        kart.Margin = new Padding(10, 0, 10, 0);

        var kaydirma = new XtraScrollableControl { Dock = DockStyle.Fill };
        var icerik = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink, BackColor = Color.Transparent, Location = new Point(0, 0)
        };

        // Başlık + "kaydedilmedi" rozeti
        var baslikSatiri = new FlowLayoutPanel { AutoSize = true, BackColor = Color.Transparent, WrapContents = false, Margin = new Padding(0, 0, 0, 14) };
        _baslik.Appearance.Font = Tema.Baslik(18f);
        _baslik.Appearance.ForeColor = Tema.Metin;
        _degisti.Text = "●  Kaydedilmemiş değişiklik var";
        _degisti.Appearance.ForeColor = Tema.Uyari;
        _degisti.Appearance.Font = Tema.Baslik(9.5f);
        _degisti.Margin = new Padding(14, 12, 0, 0);
        baslikSatiri.Controls.Add(_baslik);
        baslikSatiri.Controls.Add(_degisti);
        icerik.Controls.Add(baslikSatiri);

        // Yapay zekâ: semptom adından ifade ve poliklinik önerisi (mevcutlara eklenir, kaydetmeden önce düzenlenebilir)
        var yzSatiri = new FlowLayoutPanel { AutoSize = true, BackColor = Color.Transparent, WrapContents = false, Margin = new Padding(0, 0, 0, 16) };
        _yzDoldur.Size = new Size(250, 34);
        _yzDoldur.ImageOptions.SvgImage = Ikon.Svg(Ikon.YapayZeka);
        _yzDoldur.ImageOptions.SvgImageSize = new Size(16, 16);
        YapayZekaPaneli.MorDugme(_yzDoldur);
        _yzDoldur.ToolTip = "Semptomun adına göre hastaların kullanabileceği ifadeleri ve ilgili poliklinikleri önerir. Mevcut tanımlar silinmez.";
        _yzDoldur.Click += (_, _) => YapayZekaIleDoldur();
        _yzNot.Appearance.Font = Tema.Yazi(8.75f, FontStyle.Italic);
        _yzNot.Appearance.ForeColor = Tema.SoluMetin;
        _yzNot.Margin = new Padding(10, 9, 0, 0);
        yzSatiri.Controls.Add(_yzDoldur);
        yzSatiri.Controls.Add(_yzNot);
        icerik.Controls.Add(yzSatiri);

        // İfadeler
        icerik.Controls.Add(BolumBasligi("Hastanın yazabileceği ifadeler", "Hasta şikâyetinde bu ifadelerden birini yazarsa semptom eşleşir. Araya bir kelime girebilir: \"başım çok ağrıyor\" → \"başım ağrıyor\"."));
        icerik.Controls.Add(_ciplar);
        var ifadeSatiri = new FlowLayoutPanel { AutoSize = true, BackColor = Color.Transparent, WrapContents = false, Margin = new Padding(0, 6, 0, 22) };
        _yeniIfade.Width = 320;
        _yeniIfade.Properties.NullValuePrompt = "Yeni ifade yazıp Enter'a basın, ör. \"midem bulanıyor\"";
        _yeniIfade.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; IfadeEkle(); } };
        var ekleIfade = KucukDugme("Ekle", Ikon.Ekle, IfadeEkle);
        ifadeSatiri.Controls.Add(_yeniIfade);
        ifadeSatiri.Controls.Add(ekleIfade);
        icerik.Controls.Add(ifadeSatiri);

        // Poliklinikler
        icerik.Controls.Add(BolumBasligi("Yönlendirdiği poliklinikler", "Çubuk, bu semptomun o polikliniğe ne kadar işaret ettiğini belirler (1 = zayıf, 10 = çok güçlü). Öneri puanı bu ağırlıkların toplamıdır."));
        icerik.Controls.Add(_poliklinikSatirlari);
        var polSatiri = new FlowLayoutPanel { AutoSize = true, BackColor = Color.Transparent, WrapContents = false, Margin = new Padding(0, 6, 0, 10) };
        _poliklinikSec.Width = 320;
        _poliklinikSec.Properties.DisplayMember = nameof(Poliklinik.Ad);
        _poliklinikSec.Properties.ValueMember = nameof(Poliklinik.PoliklinikId);
        _poliklinikSec.Properties.Columns.Add(new LookUpColumnInfo(nameof(Poliklinik.Ad), "Poliklinik"));
        _poliklinikSec.Properties.ShowHeader = false;
        _poliklinikSec.Properties.ShowFooter = false;
        _poliklinikSec.Properties.NullText = "Poliklinik seçin...";
        polSatiri.Controls.Add(_poliklinikSec);
        polSatiri.Controls.Add(KucukDugme("Ekle", Ikon.Ekle, PoliklinikEkle));
        icerik.Controls.Add(polSatiri);

        kaydirma.Controls.Add(icerik);
        kaydirma.Resize += (_, _) => GenislikAyarla(kaydirma.ClientSize.Width - 8);

        _bos.Text = "<size=+3><b>Bir semptom seçin</b></size><br><br><color=128,138,150>Soldaki listeden bir semptom seçin ya da üstteki <b>Yeni semptom</b> düğmesiyle ekleyin.</color>";
        _bos.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _bos.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _bos.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _bos.Appearance.ForeColor = Tema.Metin;

        _duzenleyici.Controls.Add(kaydirma);
        kart.Controls.Add(_duzenleyici);
        kart.Controls.Add(_bos);
        return kart;
    }

    private void GenislikAyarla(int genislik)
    {
        if (genislik < 300) return;
        _ciplar.MaximumSize = new Size(genislik, 0);
        foreach (Control c in _poliklinikSatirlari.Controls) c.Width = Math.Min(genislik, 640);
        _poliklinikSatirlari.MinimumSize = new Size(Math.Min(genislik, 640), 0);
    }

    private static Control BolumBasligi(string baslik, string aciklama)
    {
        var p = new Panel { Size = new Size(640, 58), BackColor = Color.Transparent, Margin = new Padding(0, 0, 0, 6) };
        var b = new LabelControl { Text = baslik, Location = new Point(0, 0), AutoSizeMode = LabelAutoSizeMode.Horizontal };
        b.Appearance.Font = Tema.Baslik(11.5f);
        b.Appearance.ForeColor = Tema.Metin;
        var a = new LabelControl { Text = aciklama, Location = new Point(0, 24), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(640, 34) };
        a.Appearance.Font = Tema.Yazi(9f);
        a.Appearance.ForeColor = Tema.SoluMetin;
        a.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        p.Controls.Add(b);
        p.Controls.Add(a);
        return p;
    }

    private static SimpleButton KucukDugme(string metin, string ikon, Action tik)
    {
        var d = new SimpleButton { Text = metin, Size = new Size(84, 30), Margin = new Padding(8, 0, 0, 0) };
        d.ImageOptions.SvgImage = Ikon.Svg(ikon);
        d.ImageOptions.SvgImageSize = new Size(16, 16);
        d.Click += (_, _) => tik();
        return d;
    }

    private void CiplariCiz()
    {
        _ciplar.SuspendLayout();
        foreach (Control c in _ciplar.Controls.Cast<Control>().ToList()) c.Dispose();
        _ciplar.Controls.Clear();
        if (_ifadeler.Count == 0)
        {
            var uyari = new LabelControl { Text = "Henüz ifade yok: bu semptom hiçbir şikâyetle eşleşmez.", AutoSizeMode = LabelAutoSizeMode.Horizontal };
            uyari.Appearance.ForeColor = Tema.Uyari;
            _ciplar.Controls.Add(uyari);
        }
        foreach (var ifade in _ifadeler)
        {
            var cip = new Cip(ifade);
            cip.Silindi += () => { _ifadeler.Remove(ifade); Degisti(); CiplariCiz(); };
            _ciplar.Controls.Add(cip);
        }
        _ciplar.ResumeLayout();
    }

    private void PoliklinikleriCiz()
    {
        _poliklinikSatirlari.SuspendLayout();
        foreach (Control c in _poliklinikSatirlari.Controls.Cast<Control>().ToList()) c.Dispose();
        _poliklinikSatirlari.Controls.Clear();
        if (_eslesmeler.Count == 0)
        {
            var uyari = new LabelControl { Text = "Henüz poliklinik yok: bu semptom eşleşse bile hiçbir yere yönlendirmez.", AutoSizeMode = LabelAutoSizeMode.Horizontal };
            uyari.Appearance.ForeColor = Tema.Uyari;
            _poliklinikSatirlari.Controls.Add(uyari);
        }
        foreach (var e in _eslesmeler.OrderByDescending(x => x.Agirlik))
        {
            var p = _poliklinikler.FirstOrDefault(x => x.PoliklinikId == e.PoliklinikId);
            var satir = new PoliklinikSatiri(p?.Ad ?? $"#{e.PoliklinikId}", Renk(p), e.Agirlik);
            satir.AgirlikDegisti += a => { e.Agirlik = a; Degisti(); };
            satir.Silindi += () => { _eslesmeler.Remove(e); Degisti(); PoliklinikleriCiz(); };
            _poliklinikSatirlari.Controls.Add(satir);
        }
        _poliklinikSatirlari.ResumeLayout();
        GenislikAyarla(_duzenleyici.Width - 40);
        // Zaten ekli olanlar seçicide görünmesin
        _poliklinikSec.Properties.DataSource = _poliklinikler.Where(p => _eslesmeler.All(e => e.PoliklinikId != p.PoliklinikId)).ToList();
        _poliklinikSec.EditValue = null;
    }

    private void IfadeEkle()
    {
        var ifade = (_yeniIfade.Text ?? "").Trim();
        if (_secili == null || ifade.Length == 0) return;
        if (ifade.Length < 3) { Mesaj.Uyari("İfade en az 3 harf olmalı."); return; }
        if (_ifadeler.Any(i => string.Compare(i, ifade, Tr, CompareOptions.IgnoreCase) == 0))
        {
            Mesaj.Uyari($"\"{ifade}\" zaten listede.");
            return;
        }
        _ifadeler.Add(ifade.ToLower(Tr));
        _yeniIfade.Text = "";
        Degisti();
        CiplariCiz();
        _yeniIfade.Focus();
    }

    private void PoliklinikEkle()
    {
        if (_secili == null || _poliklinikSec.EditValue is not int id) { Mesaj.Uyari("Önce listeden bir poliklinik seçin."); return; }
        _eslesmeler.Add(new SemptomPoliklinik { SemptomId = _secili.SemptomId, PoliklinikId = id, Agirlik = 5 });
        Degisti();
        PoliklinikleriCiz();
    }

    private async void YapayZekaIleDoldur()
    {
        if (_secili == null || _yzSuruyor) return;
        var semptom = _secili;
        var adlar = _poliklinikler.Select(p => p.Ad).ToList();
        _yzSuruyor = true;
        _yzDoldur.Enabled = false;
        _yzDoldur.Text = "Öneriler hazırlanıyor...";
        AkilliKlinik.BLL.YapayZeka.SemptomOnerisi o;
        try
        {
            o = await Task.Run(() => _asistan.SemptomEsle(semptom.Ad, adlar));
        }
        catch (Exception ex)
        {
            HataKaydi.Yaz(ex, "SemptomEsle");
            if (!IsDisposed) Mesaj.Uyari("Öneri hazırlanamadı: " + ex.Message, "Yapay zekâ");
            return;
        }
        finally
        {
            _yzSuruyor = false;
            if (!IsDisposed) { _yzDoldur.Enabled = true; _yzDoldur.Text = "✨  Yapay zekâ ile doldur"; }
        }
        if (IsDisposed || _secili?.SemptomId != semptom.SemptomId) return;

        int ifade = 0, pol = 0;
        foreach (var k in o.Kelimeler.Where(k => k.Length >= 3))
            if (!_ifadeler.Any(i => string.Compare(i, k, Tr, CompareOptions.IgnoreCase) == 0)) { _ifadeler.Add(k.ToLower(Tr)); ifade++; }
        foreach (var (ad, agirlik) in o.Poliklinikler)
        {
            var p = _poliklinikler.FirstOrDefault(x => x.Ad == ad);
            if (p == null || _eslesmeler.Any(e => e.PoliklinikId == p.PoliklinikId)) continue;
            _eslesmeler.Add(new SemptomPoliklinik { SemptomId = semptom.SemptomId, PoliklinikId = p.PoliklinikId, Agirlik = agirlik });
            pol++;
        }
        if (ifade + pol > 0) { Degisti(); CiplariCiz(); PoliklinikleriCiz(); }
        _yzNot.Text = o.YapayZekaIle
            ? $"✓ Gemini {ifade} ifade, {pol} poliklinik ekledi. Kontrol edip Kaydet'e basın."
            : $"ⓘ Çevrimdışı öneri: {ifade} ifade, {pol} poliklinik eklendi. {o.Not}";
        _yzNot.Appearance.ForeColor = o.YapayZekaIle ? Tema.Basari : Tema.Uyari;
    }

    private void Degisti()
    {
        _kirli = true;
        _degisti.Visible = true;
    }

    // ------------------------------------------------------------------ Sağ sütun
    private Control TestKarti()
    {
        var kart = KartOlustur(Tema.Turuncu);
        var ust = new Panel { Dock = DockStyle.Top, Height = 186, BackColor = Color.Transparent };
        var baslik = new LabelControl { Text = "Canlı triyaj testi", Location = new Point(2, 0), AutoSizeMode = LabelAutoSizeMode.Horizontal };
        baslik.Appearance.Font = Tema.Baslik(12f);
        baslik.Appearance.ForeColor = Tema.Metin;
        var alt = new LabelControl { Text = "Hastanın göreceği öneriyi burada deneyin.", Location = new Point(2, 26), AutoSizeMode = LabelAutoSizeMode.Horizontal };
        alt.Appearance.ForeColor = Tema.SoluMetin;
        alt.Appearance.Font = Tema.Yazi(9f);
        _testSikayet.Location = new Point(0, 52);
        _testSikayet.Size = new Size(340, 84);
        _testSikayet.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
        _testSikayet.Properties.NullValuePrompt = "ör. \"iki gündür göğsüm sıkışıyor ve nefes darlığım var\"";
        var test = new SimpleButton { Text = "Triyajı test et", Location = new Point(0, 144), Size = new Size(160, 34) };
        test.ImageOptions.SvgImage = Ikon.Svg(Ikon.Onay);
        Tema.BirincilDugme(test);
        test.Click += (_, _) => TriyajTest();
        var ornek = new HyperlinkLabelControl { AllowHtmlString = true, Text = "<href=x>Örnek şikâyet</href>", Location = new Point(176, 152), AutoSizeMode = LabelAutoSizeMode.Horizontal };
        string[] ornekler = { "başım çok ağrıyor ve midem bulanıyor", "iki gündür öksürüyorum, ateşim var", "dizim şişti, yürürken ağrıyor", "göğsümde baskı var, nefes almakta zorlanıyorum", "cildimde kaşıntılı kızarıklıklar çıktı" };
        int sira = 0;
        ornek.HyperlinkClick += (_, _) => { _testSikayet.Text = ornekler[sira++ % ornekler.Length]; TriyajTest(); };
        ust.Controls.AddRange(new Control[] { baslik, alt, _testSikayet, test, ornek });
        ust.Resize += (_, _) => _testSikayet.Width = ust.Width - 2;

        kart.Controls.Add(_sonuclar);
        kart.Controls.Add(ust);
        return kart;
    }

    /// <summary>Triyaj Gemini'ye gidebildiği için (en fazla ~15 sn) arka planda çalışır; ekran donmaz.</summary>
    private async void TriyajTest()
    {
        if (string.IsNullOrWhiteSpace(_testSikayet.Text)) { Mesaj.Uyari("Önce bir şikâyet yazın."); return; }
        if (_testSuruyor) return;
        if (_kirli) _sonuclar.Not = "Not: kaydedilmemiş değişiklikler teste yansımaz.";
        else _sonuclar.Not = null;
        var metin = _testSikayet.Text;
        _testSuruyor = true;
        UseWaitCursor = true;
        try
        {
            var sonuc = await Task.Run(() => _triyaj.Oner(metin));
            if (IsDisposed) return;
            if (!sonuc.Basarili) { Mesaj.Uyari(sonuc.Mesaj); return; }
            _sonuclar.Goster(sonuc.Veri!, sonuc.Mesaj, id => Renk(_poliklinikler.FirstOrDefault(p => p.PoliklinikId == id)));
        }
        catch (Exception ex) { HataKaydi.Yaz(ex, "TriyajTest"); }
        finally { _testSuruyor = false; if (!IsDisposed) UseWaitCursor = false; }
    }

    // ------------------------------------------------------------------ Veri
    public override void Yenile()
    {
        _poliklinikler = _yonetim.Poliklinikler(sadeceAktif: false);
        var semptomlar = _yonetim.Semptomlar().OrderBy(s => s.Ad, StringComparer.Create(Tr, true)).ToList();
        _ozetler = semptomlar.Select(s => new SemptomOzet(
            s,
            _yonetim.AnahtarKelimeler(s.SemptomId).Select(k => k.Kelime).ToList(),
            _yonetim.Eslesmeler(s.SemptomId),
            _poliklinikler)).ToList();

        var secili = _secili == null ? null : semptomlar.FirstOrDefault(s => s.SemptomId == _secili.SemptomId);
        SemptomYukle(secili ?? semptomlar.FirstOrDefault());
    }

    private void SemptomSecIstegi(Semptom s)
    {
        if (s.SemptomId == _secili?.SemptomId) return;
        if (_kirli && _secili != null)
        {
            var cevap = XtraMessageBox.Show($"\"{_secili.Ad}\" için kaydedilmemiş değişiklikler var. Kaydedilsin mi?", "Kaydedilmemiş değişiklik",
                MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (cevap == DialogResult.Cancel) return;
            if (cevap == DialogResult.Yes && !KaydetIc()) return;
        }
        SemptomYukle(s);
    }

    private void SemptomYukle(Semptom? s)
    {
        _secili = s;
        _kirli = false;
        _degisti.Visible = false;
        _ifadeler.Clear();
        _eslesmeler.Clear();
        _bos.Visible = s == null;
        _duzenleyici.Visible = s != null;
        if (s != null)
        {
            var o = _ozetler.FirstOrDefault(x => x.Semptom.SemptomId == s.SemptomId);
            _ifadeler.AddRange(o?.Ifadeler ?? new List<string>());
            _eslesmeler.AddRange((o?.Eslesmeler ?? new List<SemptomPoliklinik>())
                .Select(e => new SemptomPoliklinik { SemptomId = e.SemptomId, PoliklinikId = e.PoliklinikId, Agirlik = e.Agirlik }));
            _baslik.Text = s.Ad;
        }
        CiplariCiz();
        PoliklinikleriCiz();
        ListeyiCiz();
    }

    private void YeniSemptom()
    {
        var ad = XtraInputBox.Show("Semptom adı (ör. Mide bulantısı):", "Yeni semptom", "");
        if (string.IsNullOrWhiteSpace(ad)) return;
        var sonuc = _yonetim.SemptomEkle(ad);
        if (!sonuc.Basarili)
        {
            Mesaj.Uyari(sonuc.Mesaj);
            var ayni = _ozetler.FirstOrDefault(x => string.Compare(x.Semptom.Ad, ad.Trim(), Tr, CompareOptions.IgnoreCase) == 0);
            if (ayni != null) { _ara.Text = ""; SemptomSecIstegi(ayni.Semptom); }
            return;
        }
        _secili = new Semptom { SemptomId = sonuc.Veri, Ad = ad.Trim() };
        Yenile();
        // Yeni semptomun ilk ifadesi olarak adını öner
        _yeniIfade.Text = ad.Trim().ToLower(Tr);
        _yeniIfade.Focus();
        _yeniIfade.SelectAll();
    }

    private void SemptomuSil()
    {
        if (_secili == null) return;
        if (!Mesaj.Onay($"\"{_secili.Ad}\" semptomu, ifadeleri ve poliklinik eşleştirmeleriyle birlikte silinsin mi?")) return;
        if (Mesaj.Sonuc(_yonetim.SemptomSil(_secili.SemptomId), basariMesajiGoster: false))
        {
            _secili = null;
            Yenile();
        }
    }

    private void Kaydet() => KaydetIc();

    private bool KaydetIc()
    {
        if (_secili == null) return false;
        var sonuc = _yonetim.SemptomTanimKaydet(_secili.SemptomId, _ifadeler, _eslesmeler.ToList());
        if (!sonuc.Basarili) { Mesaj.Uyari(sonuc.Mesaj); return false; }
        if (FindForm() is Form f) Animasyon.Bildirim(f, "Kaydedildi", $"\"{_secili.Ad}\" güncellendi. Triyaj hemen yeni tanımı kullanır.", Ikon.Onay);
        Yenile();
        return true;
    }

    // ------------------------------------------------------------------ Yardımcılar
    private static Kart KartOlustur(Color vurgu) => new()
    {
        Dock = DockStyle.Fill, UstVurgu = true, VurguRengi = vurgu,
        Padding = new Padding(18, 18, 22, 18), Margin = new Padding(0)
    };

    private static Color Renk(Poliklinik? p)
    {
        if (p == null || string.IsNullOrWhiteSpace(p.Renk)) return Tema.Ana;
        try { return ColorTranslator.FromHtml(p.Renk); } catch { return Tema.Ana; }
    }

    private sealed class SemptomOzet
    {
        public SemptomOzet(Semptom s, List<string> ifadeler, List<SemptomPoliklinik> eslesmeler, List<Poliklinik> poliklinikler)
        {
            Semptom = s;
            Ifadeler = ifadeler;
            Eslesmeler = eslesmeler;
            Poliklinikler = eslesmeler.OrderByDescending(e => e.Agirlik)
                .Select(e => poliklinikler.FirstOrDefault(p => p.PoliklinikId == e.PoliklinikId))
                .Where(p => p != null).Select(p => p!).ToList();
        }
        public Semptom Semptom { get; }
        public List<string> Ifadeler { get; }
        public List<SemptomPoliklinik> Eslesmeler { get; }
        public List<Poliklinik> Poliklinikler { get; }
        public Color Renk => UcSemptomEslestirme.Renk(Poliklinikler.FirstOrDefault());
    }

    // ------------------------------------------------------------------ Özel çizilen kontroller

    /// <summary>Soldaki listede bir semptom satırı: renk şeridi, ad, "3 ifade · Nöroloji" alt yazısı.</summary>
    private sealed class SemptomSatiri : Control
    {
        private readonly SemptomOzet _o;
        private readonly bool _secili;
        private bool _uzerinde;

        public SemptomSatiri(SemptomOzet o, bool secili)
        {
            _o = o;
            _secili = secili;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = 58;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _uzerinde = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _uzerinde = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(0, 3, Width - S(4), Height - S(6));
            if (_secili || _uzerinde)
            {
                using var yol = Kart.Yuvarlak(r, 8);
                using var zemin = new SolidBrush(Color.FromArgb(_secili ? (Tema.KoyuMu ? 70 : 34) : (Tema.KoyuMu ? 40 : 16), _o.Renk));
                g.FillPath(zemin, yol);
            }
            using (var serit = new SolidBrush(_o.Renk)) g.FillRectangle(serit, r.X + 6, r.Y + 10, 4, r.Height - 20);

            using var f = Tema.Baslik(10.5f);
            TextRenderer.DrawText(g, _o.Semptom.Ad, f, new Rectangle(S(22), r.Y + S(7), Width - S(70), S(22)), Tema.Metin,
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            var altMetin = _o.Ifadeler.Count == 0 || _o.Poliklinikler.Count == 0
                ? "⚠ eksik tanım"
                : $"{_o.Ifadeler.Count} ifade  ·  {string.Join(", ", _o.Poliklinikler.Take(2).Select(p => p.Ad))}";
            using var fa = Tema.Yazi(8.75f);
            TextRenderer.DrawText(g, altMetin, fa, new Rectangle(S(22), r.Y + S(29), Width - S(40), S(18)),
                altMetin.StartsWith("⚠") ? Tema.Uyari : Tema.SoluMetin, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

            // Sağda poliklinik sayısı rozeti
            var rozet = new Rectangle(Width - S(40), r.Y + S(8), S(26), S(20));
            using (var rz = Kart.Yuvarlak(rozet, 10))
            using (var b = new SolidBrush(Color.FromArgb(Tema.KoyuMu ? 80 : 40, _o.Renk)))
                g.FillPath(b, rz);
            using var fr = Tema.Baslik(8.5f);
            TextRenderer.DrawText(g, _o.Poliklinikler.Count.ToString(), fr, rozet, Tema.Metin, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    /// <summary>Silinebilir ifade etiketi (çip): yuvarlak hap içinde metin ve ×.</summary>
    private sealed class Cip : Control
    {
        private readonly string _metin;
        private bool _carpiUstunde;
        public event Action? Silindi;

        public Cip(string metin)
        {
            _metin = metin;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            using var f = Tema.Yazi(9.75f);
            Size = new Size(TextRenderer.MeasureText(metin, f).Width + 44, 30);
            Margin = new Padding(0, 0, 8, 8);
        }

        private Rectangle Carpi => new(Width - 26, 6, 18, 18);

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var ustunde = Carpi.Contains(e.Location);
            if (ustunde == _carpiUstunde) return;
            _carpiUstunde = ustunde;
            Cursor = ustunde ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _carpiUstunde = false; Invalidate(); }
        protected override void OnMouseClick(MouseEventArgs e) { base.OnMouseClick(e); if (Carpi.Contains(e.Location)) Silindi?.Invoke(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var yol = Kart.Yuvarlak(r, 14))
            {
                using var zemin = new SolidBrush(Color.FromArgb(Tema.KoyuMu ? 70 : 28, Tema.Mor));
                g.FillPath(zemin, yol);
                using var kenar = new Pen(Color.FromArgb(Tema.KoyuMu ? 120 : 70, Tema.Mor));
                g.DrawPath(kenar, yol);
            }
            using var f = Tema.Yazi(9.75f);
            TextRenderer.DrawText(g, _metin, f, new Rectangle(S(12), 0, Width - S(40), Height), Tema.Metin, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            var c = Carpi;
            if (_carpiUstunde)
            {
                using var z = new SolidBrush(Color.FromArgb(50, Tema.Tehlike));
                g.FillEllipse(z, c);
            }
            using var p = new Pen(_carpiUstunde ? Tema.Tehlike : Tema.SoluMetin, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLine(p, c.X + 5, c.Y + 5, c.Right - 5, c.Bottom - 5);
            g.DrawLine(p, c.Right - 5, c.Y + 5, c.X + 5, c.Bottom - 5);
        }
    }

    /// <summary>Poliklinik satırı: renk noktası, ad, 1-10 kaydırmalı ağırlık, değer etiketi ve sil düğmesi.</summary>
    private sealed class PoliklinikSatiri : Panel
    {
        public event Action<byte>? AgirlikDegisti;
        public event Action? Silindi;
        private readonly Color _renk;
        private readonly LabelControl _deger = new() { AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(70, 24) };

        public PoliklinikSatiri(string ad, Color renk, byte agirlik)
        {
            _renk = renk;
            DoubleBuffered = true;
            BackColor = Color.Transparent;
            Size = new Size(640, 52);
            Margin = new Padding(0, 0, 0, 6);

            var lblAd = new LabelControl { Text = ad, Location = new Point(28, 15), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(170, 22) };
            lblAd.Appearance.Font = Tema.Baslik(10.5f);
            lblAd.Appearance.ForeColor = Tema.Metin;
            lblAd.Appearance.TextOptions.Trimming = DevExpress.Utils.Trimming.EllipsisCharacter;

            var cubuk = new TrackBarControl { Location = new Point(206, 8), Size = new Size(300, 36), Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top };
            cubuk.Properties.Minimum = 1;
            cubuk.Properties.Maximum = 10;
            cubuk.Properties.TickFrequency = 1;
            cubuk.Properties.SmallChange = 1;
            cubuk.Properties.LargeChange = 1;
            cubuk.Value = Math.Clamp((int)agirlik, 1, 10);

            _deger.Location = new Point(514, 15);
            _deger.Anchor = AnchorStyles.Right | AnchorStyles.Top;
            _deger.Appearance.Font = Tema.Baslik(10f);
            DegerYaz(cubuk.Value);
            cubuk.EditValueChanged += (_, _) => { DegerYaz(cubuk.Value); AgirlikDegisti?.Invoke((byte)cubuk.Value); };

            var sil = new SimpleButton { Location = new Point(596, 11), Size = new Size(32, 30), Anchor = AnchorStyles.Right | AnchorStyles.Top, PaintStyle = DevExpress.XtraEditors.Controls.PaintStyles.Light };
            sil.ImageOptions.SvgImage = Ikon.Svg(Ikon.Sil);
            sil.ImageOptions.SvgImageSize = new Size(16, 16);
            sil.Click += (_, _) => Silindi?.Invoke();
            new DevExpress.Utils.ToolTipController().SetToolTip(sil, "Bu polikliniği kaldır");

            Controls.AddRange(new Control[] { lblAd, cubuk, _deger, sil });
        }

        private void DegerYaz(int v)
        {
            var (metin, renk) = v >= 8 ? ("Güçlü", Tema.Basari) : v >= 4 ? ("Orta", Tema.Mavi) : ("Zayıf", Tema.SoluMetin);
            _deger.Text = $"{v}/10 {metin}";
            _deger.Appearance.ForeColor = renk;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var yol = Kart.Yuvarlak(r, 10))
            {
                using var zemin = new SolidBrush(Color.FromArgb(Tema.KoyuMu ? 40 : 14, _renk));
                g.FillPath(zemin, yol);
            }
            using var nokta = new SolidBrush(_renk);
            g.FillEllipse(nokta, S(10), Height / 2 - S(5), S(10), S(10));
        }

        protected override void OnResize(EventArgs e) { base.OnResize(e); Invalidate(); }
    }

    /// <summary>Test sonuçları: her öneri renkli yatay çubuk, uyum yüzdesi ve eşleşen semptomlar.</summary>
    private sealed class TestSonuclari : Control
    {
        private List<TriyajSonucDto> _veri = new();
        private string? _mesaj;
        private Func<int, Color> _renk = _ => Tema.Ana;
        private double _ilerleme = 1;
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public string? Not { get; set; }

        public TestSonuclari()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
        }

        public void Goster(List<TriyajSonucDto> veri, string? mesaj, Func<int, Color> renk)
        {
            _veri = veri;
            _mesaj = mesaj;
            _renk = renk;
            // Çubuklar soldan dolarak gelsin
            Animasyon.Calistir(500, p => { if (!IsDisposed) { _ilerleme = p; Invalidate(); } });
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int y = S(8);
            if (_veri.Count == 0)
            {
                using var f0 = Tema.Yazi(9.5f);
                TextRenderer.DrawText(g, "Bir şikâyet yazıp \"Triyajı test et\"e basın.\nSonuçlar burada çubuklarla görünür.", f0,
                    new Rectangle(0, S(20), Width, S(60)), Tema.SoluMetin, TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak);
                return;
            }
            if (!string.IsNullOrWhiteSpace(_mesaj))
            {
                using var fm = Tema.Yazi(9f);
                var olcu = TextRenderer.MeasureText(g, _mesaj, fm, new Size(Width - 4, 200), TextFormatFlags.WordBreak);
                var renk = _mesaj.Contains("112") ? Tema.Tehlike : _veri.Any(v => v.YapayZeka) ? Tema.Mor : Tema.SoluMetin;
                TextRenderer.DrawText(g, _mesaj, fm, new Rectangle(0, y, Width - S(4), olcu.Height), renk, TextFormatFlags.WordBreak);
                y += olcu.Height + 12;
            }
            using var fBaslik = Tema.Baslik(10.5f);
            using var fYuzde = Tema.Baslik(10f);
            using var fAlt = Tema.Yazi(8.75f);
            int sira = 1;
            foreach (var v in _veri)
            {
                var renk = _renk(v.PoliklinikId);
                TextRenderer.DrawText(g, $"{sira++}. {v.Poliklinik}", fBaslik, new Rectangle(0, y, Width - S(60), S(22)), Tema.Metin, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, $"%{v.UyumYuzdesi:0}", fYuzde, new Rectangle(Width - S(60), y, S(56), S(22)), renk, TextFormatFlags.Right | TextFormatFlags.NoPadding);
                y += S(24);
                var ray = new Rectangle(0, y, Width - S(6), S(10));
                using (var r1 = Kart.Yuvarlak(ray, 5))
                using (var b1 = new SolidBrush(Color.FromArgb(Tema.KoyuMu ? 50 : 26, renk)))
                    g.FillPath(b1, r1);
                int dolu = (int)(ray.Width * (double)Math.Clamp(v.UyumYuzdesi, 0, 100) / 100 * _ilerleme);
                if (dolu > 10)
                {
                    var d = new Rectangle(ray.X, ray.Y, dolu, ray.Height);
                    using var r2 = Kart.Yuvarlak(d, 5);
                    using var b2 = new LinearGradientBrush(d, Color.FromArgb(200, renk), renk, LinearGradientMode.Horizontal);
                    g.FillPath(b2, r2);
                }
                y += S(16);
                var alt = v.VarsayilanOneri ? "Eşleşen semptom yok; varsayılan öneri." : (v.YapayZeka ? "✨ " : "Eşleşen: ") + (v.EslesenSemptomlar ?? "-");
                alt += $"  ·  {v.Doktorlar.Count} doktor";
                var olcuAlt = TextRenderer.MeasureText(g, alt, fAlt, new Size(Width - 6, 80), TextFormatFlags.WordBreak);
                TextRenderer.DrawText(g, alt, fAlt, new Rectangle(0, y, Width - S(6), olcuAlt.Height), Tema.SoluMetin, TextFormatFlags.WordBreak);
                y += olcuAlt.Height + 18;
            }
            if (Not != null)
            {
                using var fn = Tema.Yazi(8.75f, FontStyle.Italic);
                TextRenderer.DrawText(g, Not, fn, new Rectangle(0, y, Width - S(6), S(36)), Tema.Uyari, TextFormatFlags.WordBreak);
            }
        }
    }
}
