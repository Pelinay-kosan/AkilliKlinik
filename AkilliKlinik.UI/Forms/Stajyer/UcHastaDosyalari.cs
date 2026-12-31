using System.Globalization;
using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.BLL.YapayZeka;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.UI.Helpers;
using DevExpress.XtraEditors;

namespace AkilliKlinik.UI.Forms.Stajyer;

/// <summary>
/// Stajyerin hasta dosyaları: danışman doktorunun hastaları (salt okunur, T.C. maskeli).
/// Solda aranabilir liste, ortada hasta dosyası (sağlık bilgileri + muayene geçmişi),
/// sağda stajyerin bu hasta için tuttuğu çalışma notu ve doktorun bu vakayla ilgili notları.
/// </summary>
public class UcHastaDosyalari : UcTemel
{
    private static readonly CultureInfo Tr = new("tr-TR");
    private readonly StajyerManager _m = new();

    private readonly TextEdit _ara = new();
    private readonly CheckEdit _sadeceNotlu = new() { Text = "Yalnızca not aldıklarım" };
    private readonly XtraScrollableControl _liste = new() { Dock = DockStyle.Fill };
    private readonly LabelControl _listeOzet = new() { Dock = DockStyle.Bottom, AutoSizeMode = LabelAutoSizeMode.None, Height = 28 };

    private readonly ProfilBasligi _profil = new() { Dock = DockStyle.Top };
    private readonly FlowLayoutPanel _saglik = new() { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, BackColor = Color.Transparent, Padding = new Padding(0, 4, 0, 4) };
    private readonly LabelControl _sikayet = new() { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.Vertical, AllowHtmlString = true, Padding = new Padding(0, 2, 0, 10) };
    private readonly XtraScrollableControl _gecmis = new() { Dock = DockStyle.Fill };

    private readonly MemoEdit _not = new() { Dock = DockStyle.Fill };
    private readonly LabelControl _notDurum = new() { Dock = DockStyle.Bottom, AutoSizeMode = LabelAutoSizeMode.None, Height = 26 };
    private readonly SimpleButton _kaydet = new() { Text = "Notu kaydet", Dock = DockStyle.Bottom, Height = 36 };
    private readonly XtraScrollableControl _danisman = new() { Dock = DockStyle.Fill };

    private readonly Control _dosya;
    private readonly LabelControl _bos = NotYardimci.BosDurum("");

    private List<StajyerHastaDto> _hastalar = new();
    private StajyerHastaDto? _secili;
    private string _kayitliNot = "";
    private readonly Asistan _asistan = new();
    private StajyerHastaDosyasi? _dosyaVerisi;
    private YapayZekaPaneli _vaka = null!, _sorular = null!;
    private const string VakaBos = "Bu vakanın eğitim amaçlı açıklaması için \"Vakayı açıkla\"ya bas: hastalıklar ne anlama geliyor, nelere dikkat edilmeli, neler çalışılmalı.";
    private const string SoruBos = "Tanılara ve çalışma notuna göre kendini sınaman için 5 soru hazırlar.";

    public UcHastaDosyalari()
    {
        Dugme("Yenile", Ikon.Yenile, Yenile);

        var govde = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent, Padding = new Padding(2, 4, 2, 2) };
        govde.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 320));
        govde.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        govde.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        govde.Controls.Add(ListeKarti(), 0, 0);
        _dosya = DosyaAlani();
        var sagKap = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Margin = new Padding(0) };
        _bos.Dock = DockStyle.Fill;
        _bos.Visible = false;
        sagKap.Controls.Add(_dosya);
        sagKap.Controls.Add(_bos);
        govde.Controls.Add(sagKap, 1, 0);
        IcerikEkle(govde);
    }

    // ------------------------------------------------------------------ Sol: liste
    private Control ListeKarti()
    {
        var kart = new Kart { Dock = DockStyle.Fill, UstVurgu = true, VurguRengi = Tema.Mavi, Padding = new Padding(14, 16, 14, 12), Margin = new Padding(0, 0, 10, 0) };
        var ust = new Panel { Dock = DockStyle.Top, Height = 104, BackColor = Color.Transparent };
        var baslik = NotYardimci.Baslik("Hasta dosyaları");
        baslik.Location = new Point(2, 0);
        _ara.Location = new Point(0, 34);
        _ara.Properties.NullValuePrompt = "Hasta veya şikâyet ara...";
        _ara.Properties.ContextImageOptions.SvgImage = Ikon.Svg(Ikon.Arama);
        _ara.Properties.ContextImageOptions.SvgImageSize = new Size(16, 16);
        _ara.EditValueChanged += (_, _) => ListeyiCiz();
        _sadeceNotlu.Location = new Point(0, 70);
        _sadeceNotlu.Width = 220;
        _sadeceNotlu.CheckedChanged += (_, _) => ListeyiCiz();
        ust.Controls.AddRange(new Control[] { baslik, _ara, _sadeceNotlu });
        ust.Resize += (_, _) => _ara.Width = ust.Width - 2;

        _listeOzet.Appearance.ForeColor = Tema.SoluMetin;
        _listeOzet.Appearance.Font = Tema.Yazi(9f);
        _listeOzet.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        kart.Controls.Add(_liste);
        kart.Controls.Add(_listeOzet);
        kart.Controls.Add(ust);
        return kart;
    }

    // ------------------------------------------------------------------ Sağ: dosya
    private Control DosyaAlani()
    {
        var kap = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };

        var alt = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent, Padding = new Padding(0, 8, 0, 0) };
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 380));
        alt.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Orta: sağlık bilgileri + muayene geçmişi
        var orta = new Kart { Dock = DockStyle.Fill, UstVurgu = true, VurguRengi = Tema.Ana, Padding = new Padding(16, 16, 14, 12), Margin = new Padding(0, 0, 10, 0) };
        var saglikBaslik = NotYardimci.Baslik("Sağlık bilgileri", 11f);
        saglikBaslik.Dock = DockStyle.Top;
        saglikBaslik.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _sikayet.Appearance.Font = Tema.Yazi(9.75f);
        _sikayet.Appearance.ForeColor = Tema.Metin;
        _sikayet.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        var gecmisBaslik = NotYardimci.Baslik("Muayene geçmişi", 11f);
        gecmisBaslik.Dock = DockStyle.Top;
        gecmisBaslik.AutoSizeMode = LabelAutoSizeMode.Vertical;
        gecmisBaslik.Padding = new Padding(0, 6, 0, 6);
        _vaka = new YapayZekaPaneli("Vaka açıklaması", "Vakayı açıkla", VakaBos)
        {
            Dock = DockStyle.Top,
            Height = 210,
            Is = () =>
            {
                var d = _dosyaVerisi;
                if (d == null) return new AsistanCevabi("Önce bir hasta seçin.", false);
                return _asistan.HastaOzeti(d.Hasta.Yas, d.Hasta.Cinsiyet == "K" ? "kadın" : "erkek", d.KronikHastaliklar, d.Alerjiler, d.Gecmis,
                    egitim: true, sonSikayet: d.Hasta.SonSikayet);
            }
        };
        orta.Controls.Add(_gecmis);
        orta.Controls.Add(gecmisBaslik);
        orta.Controls.Add(_vaka);
        orta.Controls.Add(_sikayet);
        orta.Controls.Add(_saglik);
        orta.Controls.Add(saglikBaslik);

        // Sağ: çalışma notu + danışman notları
        var sag = new Kart { Dock = DockStyle.Fill, UstVurgu = true, VurguRengi = Tema.Turuncu, Padding = new Padding(16, 16, 16, 12), Margin = new Padding(0) };
        var notBaslik = NotYardimci.Baslik("Çalışma notum", 11f);
        notBaslik.Dock = DockStyle.Top;
        notBaslik.AutoSizeMode = LabelAutoSizeMode.Vertical;
        var notAciklama = new LabelControl { Text = "Bu hastayla ilgili çalışacağın konular, sorular, okuma listesi. Yalnızca sen ve danışmanın görür.", Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.Vertical, Padding = new Padding(0, 2, 0, 8) };
        notAciklama.Appearance.ForeColor = Tema.SoluMetin;
        notAciklama.Appearance.Font = Tema.Yazi(8.75f);
        notAciklama.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;

        var notKap = new Panel { Dock = DockStyle.Top, Height = 200, BackColor = Color.Transparent };
        _not.Properties.MaxLength = StajyerManager.CalismaNotuSiniri;
        _not.Properties.NullValuePrompt = "ör. Çalışılacaklar: ... / Sonraki kontrolde bak: ...  (Ctrl+S ile kaydet)";
        _not.EditValueChanged += (_, _) => NotDurumuGoster();
        _not.KeyDown += (_, e) => { if (e.Control && e.KeyCode == Keys.S) { e.SuppressKeyPress = true; NotKaydet(sessiz: false); } };
        _kaydet.ImageOptions.SvgImage = Ikon.Svg(Ikon.Kaydet);
        Tema.BirincilDugme(_kaydet);
        _kaydet.Click += (_, _) => NotKaydet(sessiz: false);
        _notDurum.Appearance.Font = Tema.Yazi(8.75f);
        _notDurum.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        notKap.Controls.Add(_not);
        notKap.Controls.Add(_notDurum);
        notKap.Controls.Add(_kaydet);

        var danismanBaslik = NotYardimci.Baslik("Danışmanının bu vakadaki notları", 10.5f);
        danismanBaslik.Dock = DockStyle.Top;
        danismanBaslik.AutoSizeMode = LabelAutoSizeMode.Vertical;
        danismanBaslik.Padding = new Padding(0, 14, 0, 6);

        _sorular = new YapayZekaPaneli("Çalışma soruları", "Soru üret", SoruBos)
        {
            Dock = DockStyle.Top,
            Height = 220,
            Is = () =>
            {
                var d = _dosyaVerisi;
                if (d == null) return new AsistanCevabi("Önce bir hasta seçin.", false);
                var not = (string?)Invoke(new Func<string>(() => _not.Text ?? ""));
                var tanilar = d.Gecmis.SelectMany(g => (g.Tanilar ?? "").Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
                return _asistan.CalismaSorulari(not, tanilar, d.KronikHastaliklar.Select(k => k.Ad));
            }
        };
        var soruAra = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent };

        sag.Controls.Add(_danisman);
        sag.Controls.Add(danismanBaslik);
        sag.Controls.Add(_sorular);
        sag.Controls.Add(soruAra);
        sag.Controls.Add(notKap);
        sag.Controls.Add(notAciklama);
        sag.Controls.Add(notBaslik);

        alt.Controls.Add(orta, 0, 0);
        alt.Controls.Add(sag, 1, 0);
        kap.Controls.Add(alt);
        kap.Controls.Add(_profil);
        return kap;
    }

    public override void Yenile()
    {
        if (_secili != null && NotDegistiMi()) NotKaydet(sessiz: true);
        var s = _m.Hastalar();
        if (!s.Basarili) { Mesaj.Uyari(s.Mesaj); return; }
        _hastalar = s.Veri!;

        bool yok = _hastalar.Count == 0;
        _bos.Text = "<b>Danışman doktorunun henüz hastası yok.</b><br><br>Doktorunun randevu kaydı olan hastalar burada listelenir.";
        _bos.Visible = yok;
        _dosya.Visible = !yok;

        _secili = _hastalar.FirstOrDefault(x => x.HastaId == _secili?.HastaId) ?? _hastalar.FirstOrDefault();
        ListeyiCiz();
        if (_secili != null) DosyaGoster();
    }

    private void ListeyiCiz()
    {
        var filtre = (_ara.Text ?? "").Trim();
        var gosterilen = _hastalar
            .Where(h => !_sadeceNotlu.Checked || !string.IsNullOrEmpty(h.CalismaNotu))
            .Where(h => filtre.Length == 0 || Icerir(h.AdSoyad, filtre) || Icerir(h.SonSikayet, filtre))
            .ToList();

        var satirlar = new List<Control>();
        foreach (var h in gosterilen)
        {
            int sira = _hastalar.IndexOf(h);
            var alt = $"{h.Yas} yaş · {(h.Cinsiyet == "K" ? "Kadın" : "Erkek")}"
                      + (h.SiradakiRandevu is DateTime sr ? $" · randevu {sr:d MMM}" : h.SonRandevu is DateTime son ? $" · son {son:d MMM}" : "");
            var satir = new KisiSatiri(h.AdSoyad, alt, Tema.Vurgu(sira), string.IsNullOrEmpty(h.CalismaNotu) ? null : "✎ not")
            { Secili = h.HastaId == _secili?.HastaId };
            satir.Click += (_, _) => HastaSec(h);
            satirlar.Add(satir);
        }
        NotYardimci.Doldur(_liste, satirlar, NotYardimci.BosDurum("Aramana uyan hasta yok."));
        _listeOzet.Text = $"  {_hastalar.Count} hasta  ·  {_hastalar.Count(h => !string.IsNullOrEmpty(h.CalismaNotu))} tanesinde notun var";
    }

    private void HastaSec(StajyerHastaDto h)
    {
        if (h.HastaId == _secili?.HastaId) return;
        if (NotDegistiMi()) NotKaydet(sessiz: true);   // hasta değişirken not kaybolmasın
        _secili = _hastalar.FirstOrDefault(x => x.HastaId == h.HastaId) ?? h;
        ListeyiCiz();
        using (CizimKilidi.Kilitle(_dosya)) DosyaGoster();
    }

    private void DosyaGoster()
    {
        if (_secili == null) return;
        var d = _m.HastaDosyasi(_secili.HastaId);
        if (!d.Basarili) { Mesaj.Uyari(d.Mesaj); return; }
        var dosya = d.Veri!;
        var h = dosya.Hasta;
        _dosyaVerisi = dosya;
        _vaka.Temizle(VakaBos);
        _sorular.Temizle(SoruBos);
        int sira = _hastalar.FindIndex(x => x.HastaId == h.HastaId);
        var renk = Tema.Vurgu(sira);

        _profil.Ayarla(h.AdSoyad,
            $"T.C. {h.MaskeliTc}  ·  {h.Yas} yaş, {(h.Cinsiyet == "K" ? "kadın" : "erkek")}  ·  {h.RandevuSayisi} randevu",
            (renk, Kart.Karistir(renk, Tema.Lacivert, 0.55)),
            h.KanGrubu is { Length: > 0 } kg ? $"Kan grubu {kg}" : "",
            h.SiradakiRandevu is DateTime sr ? $"Sıradaki: {sr:d MMM HH:mm}" : "");

        // Sağlık bilgileri: kronik (mor) + alerji (kırmızı)
        _saglik.SuspendLayout();
        foreach (Control c in _saglik.Controls.Cast<Control>().ToList()) c.Dispose();
        _saglik.Controls.Clear();
        foreach (var k in dosya.KronikHastaliklar) _saglik.Controls.Add(new EtiketHap(k.Ad, Tema.Mor, k.Aciklama));
        foreach (var a in dosya.Alerjiler) _saglik.Controls.Add(new EtiketHap("⚠ " + a.Ad, Tema.Tehlike, a.Aciklama));
        if (_saglik.Controls.Count == 0)
        {
            var yok = new LabelControl { Text = "Kayıtlı kronik hastalık veya alerji yok.", AutoSizeMode = LabelAutoSizeMode.Horizontal, Margin = new Padding(0, 4, 0, 8) };
            yok.Appearance.ForeColor = Tema.SoluMetin;
            _saglik.Controls.Add(yok);
        }
        _saglik.ResumeLayout();
        _sikayet.Text = string.IsNullOrWhiteSpace(h.SonSikayet) ? "" : $"<color=gray>Son şikâyeti:</color>  {h.SonSikayet.Replace("<", "‹").Replace(">", "›")}";

        // Muayene geçmişi
        var kartlar = new List<Control>();
        for (int i = 0; i < dosya.Gecmis.Count; i++)
        {
            var m = dosya.Gecmis[i];
            var icerik = string.Join("\n", new[]
            {
                string.IsNullOrWhiteSpace(m.Tanilar) ? null : "Tanı: " + m.Tanilar,
                string.IsNullOrWhiteSpace(m.Notlar) ? null : "Not: " + m.Notlar
            }.Where(x => x != null));
            kartlar.Add(new NotKarti($"{m.MuayeneTarihi:d MMMM yyyy}  ·  {m.Poliklinik}", icerik.Length == 0 ? "Muayene notu girilmemiş." : icerik,
                m.MuayeneTarihi, Tema.Ana, m.DoktorAdSoyad, sonMu: i == dosya.Gecmis.Count - 1));
        }
        NotYardimci.Doldur(_gecmis, kartlar, NotYardimci.BosDurum("Bu hastanın henüz tamamlanmış muayenesi yok."));

        // Çalışma notu
        _kayitliNot = h.CalismaNotu ?? "";
        _not.Text = _kayitliNot;
        _secili.CalismaNotu = h.CalismaNotu;
        _secili.NotTarihi = h.NotTarihi;
        NotDurumuGoster();

        // Danışman notları (bu vaka)
        var dn = new List<Control>();
        for (int i = 0; i < dosya.DanismanNotlari.Count; i++)
        {
            var n = dosya.DanismanNotlari[i];
            dn.Add(new NotKarti(n.Konu, n.Icerik, n.Tarih, Tema.Turuncu, sonMu: i == dosya.DanismanNotlari.Count - 1));
        }
        NotYardimci.Doldur(_danisman, dn, NotYardimci.BosDurum("Danışmanın bu hasta için henüz not yazmadı."));
    }

    private bool NotDegistiMi() => (_not.Text ?? "").Trim() != _kayitliNot.Trim();

    private void NotDurumuGoster()
    {
        if (NotDegistiMi())
        {
            _notDurum.Text = "●  Kaydedilmedi (hasta değiştirince otomatik kaydedilir)";
            _notDurum.Appearance.ForeColor = Tema.Uyari;
        }
        else
        {
            _notDurum.Text = _secili?.NotTarihi is DateTime t ? $"✓  Kaydedildi · {NotYardimci.GoreliZaman(t)}" : "Henüz not yok";
            _notDurum.Appearance.ForeColor = _secili?.NotTarihi != null ? Tema.Basari : Tema.SoluMetin;
        }
    }

    private void NotKaydet(bool sessiz)
    {
        if (_secili == null) return;
        var metin = (_not.Text ?? "").Trim();
        var sonuc = _m.CalismaNotuKaydet(_secili.HastaId, metin);
        if (!sonuc.Basarili) { Mesaj.Uyari(sonuc.Mesaj); return; }
        _kayitliNot = metin;
        _secili.CalismaNotu = metin.Length == 0 ? null : metin;
        _secili.NotTarihi = metin.Length == 0 ? null : DateTime.Now;
        NotDurumuGoster();
        if (!sessiz)
        {
            ListeyiCiz();
            if (FindForm() is Form f) Animasyon.Bildirim(f, "Çalışma notu", sonuc.Mesaj, Ikon.Onay);
        }
    }

    private static bool Icerir(string? metin, string aranan)
        => metin != null && Tr.CompareInfo.IndexOf(metin, aranan, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;

    protected override void Dispose(bool disposing)
    {
        // Ekrandan çıkarken kaydedilmemiş not kaybolmasın
        if (disposing && _secili != null && NotDegistiMi())
        {
            try { _m.CalismaNotuKaydet(_secili.HastaId, (_not.Text ?? "").Trim()); } catch { /* sessiz */ }
        }
        base.Dispose(disposing);
    }
}
