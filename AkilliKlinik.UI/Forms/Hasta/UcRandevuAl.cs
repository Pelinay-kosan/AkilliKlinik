using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.UI.Helpers;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace AkilliKlinik.UI.Forms.Hasta;

/// <summary>
/// Akıllı triyaj + randevu sihirbazı. Sol kart: şikâyet ve poliklinik önerileri. Sağ kart: doktor, gün şeridi ve saatler.
/// Alt çubuk: seçim özeti ve onay. Tüm metinler kelime kaydırmalı; hiçbir öğe diğerinin üstüne taşmaz.
/// Yapay zekâ çağrısı arka planda yapılır, ekran donmaz.
/// </summary>
public class UcRandevuAl : UcTemel
{
    private static readonly System.Globalization.CultureInfo Tr = new("tr-TR");
    private static readonly string[] Ornekler =
    {
        "İki gündür başım ağrıyor, midem bulanıyor.",
        "Göğsümde baskı ve çarpıntı var.",
        "Üç gündür öksürük ve ateşim var.",
        "Dizim ağrıyor, merdiven çıkamıyorum.",
        "Cildimde kaşıntılı kızarıklık çıktı."
    };

    private readonly TriyajManager _triyaj = new();
    private readonly RandevuManager _randevu = new();
    private readonly YonetimManager _yonetim = new();

    // Sol
    private readonly AdimBasligi _adim1 = new("1", "Şikâyetiniz", "Kendi cümlelerinizle yazın · Ctrl+Enter");
    private readonly AdimBasligi _adim2 = new("2", "Önerilen poliklinikler", "Birine tıklayın");
    private readonly MemoEdit _sikayet = new() { Dock = DockStyle.Top, Height = 104 };
    private readonly SimpleButton _oner = new() { Text = "Poliklinik öner", Width = 170, Height = 36 };
    private readonly SimpleButton _temizle = new() { Text = "Temizle", Width = 100, Height = 36 };
    private readonly UyariSeridi _sonuc = new();
    private readonly XtraScrollableControl _oneriler = new() { Dock = DockStyle.Fill };
    private readonly LookUpEdit _baskaPoliklinik = new() { Dock = DockStyle.Bottom };

    // Sağ
    private readonly AdimBasligi _adim3 = new("3", "Doktor", "");
    private readonly AdimBasligi _adim4 = new("4", "Gün", $"En fazla {RandevuManager.EnFazlaIleriGun} gün sonrası");
    private readonly AdimBasligi _adim5 = new("5", "Saat", "");
    private readonly FlowLayoutPanel _doktorlar = new() { Dock = DockStyle.Top, Height = 72, AutoScroll = true, BackColor = Color.Transparent, Padding = new Padding(0, 0, 0, 4) };
    private readonly FlowLayoutPanel _gunler = new() { Dock = DockStyle.Fill, WrapContents = false, BackColor = Color.Transparent };
    private readonly FlowLayoutPanel _saatler = new() { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.Transparent, Padding = new Padding(0, 2, 0, 0) };
    private readonly SimpleButton _bekleme = new() { Text = "Bu gün dolu: bekleme listesine gir, yer açılınca SMS ile haber verelim", Dock = DockStyle.Bottom, Height = 40, Visible = false };

    // Alt çubuk
    private readonly LabelControl _ozet = new() { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None, AllowHtmlString = true };
    private readonly SimpleButton _onayla = new() { Text = "Randevuyu onayla", Dock = DockStyle.Right, Width = 210, Enabled = false };

    private int? _onerilenPoliklinikId;
    private DoktorListeDto? _doktor;
    private DateTime _gun = DateTime.Today;
    private DateTime _ilkGorunenGun = DateTime.Today;
    private DateTime? _secilenSaat;
    private bool _triyajSuruyor;

    public UcRandevuAl()
    {
        DugmeCubugu.Visible = false;

        var govde = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent, Padding = new Padding(0, 2, 0, 0) };
        govde.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        govde.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        govde.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        govde.Controls.Add(SolKart(), 0, 0);
        govde.Controls.Add(SagKart(), 1, 0);

        var kap = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        kap.Controls.Add(govde);
        kap.Controls.Add(AltCubuk());
        IcerikEkle(kap);
        DoktorlariGoster(new(), null);
    }

    // ---------------- Yerleşim ----------------
    private Control SolKart()
    {
        var kart = new Kart { Dock = DockStyle.Fill, UstVurgu = true, VurguRengi = Tema.Ana, Margin = new Padding(0, 0, 10, 0), Padding = new Padding(18, 14, 18, 14) };

        _sikayet.Properties.NullValuePrompt = "Örnek: \"İki gündür başım çok ağrıyor, midem bulanıyor.\"";
        _sikayet.Properties.ShowNullValuePromptWhenFocused = true;
        _sikayet.Properties.MaxLength = 1000;
        _sikayet.Properties.ScrollBars = ScrollBars.Vertical;
        _sikayet.KeyDown += (_, e) => { if (e.Control && e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; TriyajYap(); } };
        _sikayet.EditValueChanged += (_, _) => _adim1.Tamam = false;

        var ornekler = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = true, BackColor = Color.Transparent, Padding = new Padding(0, 6, 0, 0) };
        var ornekEtiket = new LabelControl { Text = "Hızlı örnek:", AutoSizeMode = LabelAutoSizeMode.Horizontal, Margin = new Padding(0, 5, 6, 0) };
        ornekEtiket.Appearance.ForeColor = Tema.SoluMetin;
        ornekler.Controls.Add(ornekEtiket);
        foreach (var (kisa, uzun) in new[] { ("Baş ağrısı", Ornekler[0]), ("Göğüs/çarpıntı", Ornekler[1]), ("Öksürük, ateş", Ornekler[2]), ("Diz ağrısı", Ornekler[3]), ("Cilt", Ornekler[4]) })
        {
            var cip = new EtiketHap(kisa, Tema.Ana, uzun) { Cursor = Cursors.Hand, Margin = new Padding(0, 0, 6, 6) };
            cip.Click += (_, _) => { _sikayet.Text = uzun; _sikayet.Focus(); _sikayet.SelectionStart = uzun.Length; };
            ornekler.Controls.Add(cip);
        }

        var dugmeler = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 50, BackColor = Color.Transparent, Padding = new Padding(0, 8, 0, 0) };
        _oner.ImageOptions.SvgImage = Ikon.Svg(Ikon.YapayZeka);
        Tema.BirincilDugme(_oner);
        _oner.Click += (_, _) => TriyajYap();
        _temizle.ImageOptions.SvgImage = Ikon.Svg(Ikon.Yenile);
        _temizle.Click += (_, _) => Temizle();
        dugmeler.Controls.Add(_oner);
        dugmeler.Controls.Add(_temizle);

        _baskaPoliklinik.Properties.NullText = "Öneri istemiyorsanız polikliniği kendiniz seçin...";
        _baskaPoliklinik.Properties.DisplayMember = nameof(Poliklinik.Ad);
        _baskaPoliklinik.Properties.ValueMember = nameof(Poliklinik.PoliklinikId);
        _baskaPoliklinik.Properties.Columns.Add(new LookUpColumnInfo(nameof(Poliklinik.Ad), "Poliklinik"));
        _baskaPoliklinik.Properties.ShowHeader = false;
        _baskaPoliklinik.EditValueChanged += (_, _) =>
        {
            if (_baskaPoliklinik.EditValue is int pid && _baskaPoliklinik.GetSelectedDataRow() is Poliklinik p)
            {
                foreach (var k in _oneriler.Controls.OfType<OneriKarti>()) k.Secili = false;
                _adim2.Tamam = true;
                DoktorlariGoster(_yonetim.Doktorlar(pid), p.Ad);
            }
        };
        var bosluk = new Panel { Dock = DockStyle.Bottom, Height = 8, BackColor = Color.Transparent };

        NotYardimci.Doldur(_oneriler, Array.Empty<Control>(), NotYardimci.BosDurum("Şikâyetinizi yazıp <b>Poliklinik öner</b>'e basın.<br>Uygun bölümler burada uyum oranıyla listelenir."));

        // Dock=Top: son eklenen en üstte durur, bu yüzden ters sırayla eklenir
        kart.Controls.Add(_oneriler);
        kart.Controls.Add(bosluk);
        kart.Controls.Add(_baskaPoliklinik);
        kart.Controls.Add(_adim2);
        kart.Controls.Add(_sonuc);
        kart.Controls.Add(dugmeler);
        kart.Controls.Add(ornekler);
        kart.Controls.Add(_sikayet);
        kart.Controls.Add(_adim1);
        return kart;
    }

    private Control SagKart()
    {
        var kart = new Kart { Dock = DockStyle.Fill, UstVurgu = true, VurguRengi = Tema.Mor, Margin = new Padding(0), Padding = new Padding(18, 14, 18, 14) };

        // Gün şeridi: ‹ [günler] ›
        var serit = new Panel { Dock = DockStyle.Top, Height = 78, BackColor = Color.Transparent };
        var geri = OkDugmesi("‹", -1);
        geri.Dock = DockStyle.Left;
        var ileri = OkDugmesi("›", +1);
        ileri.Dock = DockStyle.Right;
        serit.Controls.Add(_gunler);
        serit.Controls.Add(geri);
        serit.Controls.Add(ileri);
        serit.Resize += (_, _) => GunleriCiz();

        _bekleme.ImageOptions.SvgImage = Ikon.Svg(Ikon.Zil);
        _bekleme.Appearance.ForeColor = Tema.Ana;
        _bekleme.Click += (_, _) => BeklemeyeGir();

        kart.Controls.Add(_saatler);
        kart.Controls.Add(_bekleme);
        kart.Controls.Add(_adim5);
        kart.Controls.Add(serit);
        kart.Controls.Add(_adim4);
        kart.Controls.Add(_doktorlar);
        kart.Controls.Add(_adim3);
        return kart;
    }

    private SimpleButton OkDugmesi(string metin, int yon)
    {
        var b = new SimpleButton { Text = metin, Width = 30 };
        b.Appearance.Font = Tema.Baslik(14f);
        b.Click += (_, _) =>
        {
            int adim = Math.Max(1, GorunenGunSayisi() - 1) * yon;
            var yeni = _ilkGorunenGun.AddDays(adim);
            var son = DateTime.Today.AddDays(RandevuManager.EnFazlaIleriGun);
            if (yeni < DateTime.Today) yeni = DateTime.Today;
            if (yeni.AddDays(GorunenGunSayisi() - 1) > son) yeni = son.AddDays(-(GorunenGunSayisi() - 1));
            if (yeni < DateTime.Today) yeni = DateTime.Today;
            _ilkGorunenGun = yeni;
            GunleriCiz();
        };
        return b;
    }

    private Control AltCubuk()
    {
        var kart = new Kart { Dock = DockStyle.Bottom, Height = 84, UstVurgu = false, Margin = new Padding(0), Padding = new Padding(20, 14, 18, 18) };
        _ozet.Appearance.Font = Tema.Yazi(10.5f);
        _ozet.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _ozet.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _onayla.ImageOptions.SvgImage = Ikon.Svg(Ikon.Onay);
        Tema.BirincilDugme(_onayla);
        _onayla.Click += (_, _) => Onayla();
        kart.Controls.Add(_ozet);
        kart.Controls.Add(_onayla);
        var ust = new Panel { Dock = DockStyle.Bottom, Height = 10, BackColor = Color.Transparent };
        var dis = new Panel { Dock = DockStyle.Bottom, Height = 94, BackColor = Color.Transparent };
        kart.Dock = DockStyle.Fill;
        dis.Controls.Add(kart);
        dis.Controls.Add(ust);
        ust.Dock = DockStyle.Top;
        return dis;
    }

    // ---------------- Triyaj ----------------
    private async void TriyajYap()
    {
        if (_triyajSuruyor) return;
        var metin = _sikayet.Text;
        if (string.IsNullOrWhiteSpace(metin)) { _sonuc.Goster(UyariSeridi.Tur.Uyari, "Şikâyet boş", "Lütfen şikâyetinizi birkaç kelimeyle yazın veya hızlı örneklerden birini seçin."); return; }

        _triyajSuruyor = true;
        _oner.Enabled = false;
        _oner.Text = "Değerlendiriliyor...";
        _sonuc.Goster(UyariSeridi.Tur.Bekliyor, "Şikâyetiniz değerlendiriliyor", "Belirtileriniz poliklinik tanımlarıyla karşılaştırılıyor. Yapay zekâ açıksa birkaç saniye sürebilir; bu sırada ekranı kullanmaya devam edebilirsiniz.");
        try
        {
            var sonuc = await Task.Run(() => _triyaj.Oner(metin));
            if (IsDisposed) return;
            if (!sonuc.Basarili) { _sonuc.Goster(UyariSeridi.Tur.Uyari, "Öneri alınamadı", sonuc.Mesaj); return; }
            OnerileriGoster(sonuc.Veri!, sonuc.Mesaj);
        }
        catch (Exception ex)
        {
            HataKaydi.Yaz(ex, "Triyaj");
            _sonuc.Goster(UyariSeridi.Tur.Uyari, "Öneri alınamadı", ex.Message);
        }
        finally
        {
            _triyajSuruyor = false;
            if (!IsDisposed) { _oner.Enabled = true; _oner.Text = "Poliklinik öner"; }
        }
    }

    private void OnerileriGoster(List<TriyajSonucDto> oneriler, string mesaj)
    {
        _onerilenPoliklinikId = oneriler.FirstOrDefault(o => !o.VarsayilanOneri)?.PoliklinikId;
        _adim1.Tamam = true;

        bool acil = oneriler.Any(o => o.AcilUyari), yz = oneriler.Any(o => o.YapayZeka), varsayilan = oneriler.Any(o => o.VarsayilanOneri);
        var (tur, baslik) = acil ? (UyariSeridi.Tur.Acil, "Acil durum olabilir")
            : varsayilan ? (UyariSeridi.Tur.Uyari, "Net bir eşleşme bulunamadı")
            : yz ? (UyariSeridi.Tur.YapayZeka, "Yapay zekâ değerlendirmesi")
            : (UyariSeridi.Tur.Basari, "Size uygun bölümler bulundu");
        _sonuc.Goster(tur, baslik, mesaj.Replace("⚠", "").Replace("✨", "").Replace("Yapay zekâ değerlendirmesi: ", "").Trim());

        var kartlar = new List<Control>();
        for (int i = 0; i < oneriler.Count; i++)
        {
            var o = oneriler[i];
            var neden = o.VarsayilanOneri ? "Genel değerlendirme için önerilir; doktorunuz gerekirse sizi doğru bölüme yönlendirir."
                : string.IsNullOrWhiteSpace(o.EslesenSemptomlar) ? "" : (o.YapayZeka ? o.EslesenSemptomlar! : "Eşleşen belirtiler: " + o.EslesenSemptomlar);
            var k = new OneriKarti(o.Poliklinik, (int)Math.Round(o.UyumYuzdesi), neden, o.YapayZeka, i == 0 && !o.VarsayilanOneri) { Etiket = o };
            k.Click += (_, _) => OneriSec(k);
            kartlar.Add(k);
        }
        NotYardimci.Doldur(_oneriler, kartlar, NotYardimci.BosDurum("Öneri bulunamadı. Polikliniği aşağıdan kendiniz seçebilirsiniz."));
        _baskaPoliklinik.EditValue = null;
        if (kartlar.FirstOrDefault() is OneriKarti ilk) OneriSec(ilk);
    }

    private void OneriSec(OneriKarti k)
    {
        foreach (var x in _oneriler.Controls.OfType<OneriKarti>()) x.Secili = x == k;
        _adim2.Tamam = true;
        if (k.Etiket is TriyajSonucDto o) DoktorlariGoster(o.Doktorlar, o.Poliklinik);
    }

    // ---------------- Doktor ----------------
    private void DoktorlariGoster(List<DoktorListeDto> doktorlar, string? poliklinik)
    {
        _doktorlar.SuspendLayout();
        foreach (Control c in _doktorlar.Controls.Cast<Control>().ToList()) c.Dispose();
        _doktorlar.Controls.Clear();
        _adim3.Aciklama = poliklinik == null ? "Önce poliklinik seçin" : $"{poliklinik} · {doktorlar.Count} doktor";
        _adim3.Tamam = false;

        if (poliklinik == null || doktorlar.Count == 0)
        {
            var l = new LabelControl
            {
                Text = poliklinik == null ? "Poliklinik seçildiğinde doktorlar burada görünür." : "Bu poliklinikte şu an aktif doktor yok. Başka bir öneri seçin.",
                AutoSizeMode = LabelAutoSizeMode.Horizontal,
                Margin = new Padding(2, 14, 0, 0)
            };
            l.Appearance.ForeColor = Tema.SoluMetin;
            _doktorlar.Controls.Add(l);
        }
        int i = 0;
        foreach (var d in doktorlar)
        {
            var satir = new KisiSatiri(d.AdSoyad, $"{d.Poliklinik} · {d.MuayeneSuresiDk} dk muayene", Tema.Vurgu(i++)) { Width = 270, Etiket = d, Margin = new Padding(0, 0, 8, 0) };
            satir.Click += (_, _) => DoktorSec(satir);
            _doktorlar.Controls.Add(satir);
        }
        _doktorlar.ResumeLayout();

        _doktor = null;
        if (_doktorlar.Controls.OfType<KisiSatiri>().FirstOrDefault() is { } ilk) DoktorSec(ilk);
        else { GunleriCiz(); SlotlariYukle(); }
    }

    private void DoktorSec(KisiSatiri satir)
    {
        foreach (var s in _doktorlar.Controls.OfType<KisiSatiri>()) { s.Secili = s == satir; s.Invalidate(); }
        _doktor = satir.Etiket as DoktorListeDto;
        _adim3.Tamam = _doktor != null;
        GunleriCiz();
        SlotlariYukle();
    }

    // ---------------- Gün ----------------
    private int GorunenGunSayisi() => Math.Max(3, (_gunler.Width - 4) / 64);

    private void GunleriCiz()
    {
        _gunler.SuspendLayout();
        foreach (Control c in _gunler.Controls.Cast<Control>().ToList()) c.Dispose();
        _gunler.Controls.Clear();
        var son = DateTime.Today.AddDays(RandevuManager.EnFazlaIleriGun);
        for (int i = 0; i < GorunenGunSayisi(); i++)
        {
            var gun = _ilkGorunenGun.AddDays(i);
            if (gun > son) break;
            var cip = new GunCipi(gun) { Secili = gun == _gun };
            cip.Click += (_, _) => { _gun = cip.Gun; foreach (var g in _gunler.Controls.OfType<GunCipi>()) g.Secili = g == cip; SlotlariYukle(); };
            _gunler.Controls.Add(cip);
        }
        _gunler.ResumeLayout();
        _gunler.Invalidate(true);
        _adim4.Aciklama = $"{_gun.ToString("d MMMM dddd", Tr)} seçili · en fazla {RandevuManager.EnFazlaIleriGun} gün sonrası";
    }

    // ---------------- Saat ----------------
    private void SlotlariYukle()
    {
        _secilenSaat = null;
        _bekleme.Visible = false;
        _adim5.Tamam = false;
        _saatler.SuspendLayout();
        foreach (Control c in _saatler.Controls.Cast<Control>().ToList()) c.Dispose();
        _saatler.Controls.Clear();
        try
        {
            if (_doktor == null) { _adim5.Aciklama = "Doktor seçildiğinde boş saatler burada görünür"; return; }

            var sonuc = _randevu.MusaitSlotlar(_doktor.DoktorId, _gun);
            if (!sonuc.Basarili) { _adim5.Aciklama = sonuc.Mesaj; return; }
            var slotlar = sonuc.Veri!;
            int bos = slotlar.Count(s => !s.Dolu);
            _adim5.Aciklama = slotlar.Count == 0 ? "Doktorun bu gün çalışma saati yok, başka bir gün seçin" : $"{bos} boş saat · soluk saatler dolu veya geçmiş";

            var gelecek = slotlar.Where(s => s.SlotBaslangic > DateTime.Now).ToList();
            _bekleme.Visible = gelecek.Count > 0 && gelecek.All(s => s.Dolu);

            if (slotlar.Count == 0)
            {
                var l = new LabelControl { Text = "Bu gün için randevu verilmiyor.", AutoSizeMode = LabelAutoSizeMode.Horizontal, Margin = new Padding(2, 10, 0, 0) };
                l.Appearance.ForeColor = Tema.SoluMetin;
                _saatler.Controls.Add(l);
                return;
            }

            foreach (var (baslik, grup) in new[] { ("Sabah", slotlar.Where(s => s.SlotBaslangic.Hour < 12).ToList()), ("Öğleden sonra", slotlar.Where(s => s.SlotBaslangic.Hour >= 12).ToList()) })
            {
                if (grup.Count == 0) continue;
                var gb = new LabelControl { Text = baslik, AutoSizeMode = LabelAutoSizeMode.Horizontal, Margin = new Padding(4, 8, 0, 2) };
                gb.Appearance.Font = Tema.Baslik(9f);
                gb.Appearance.ForeColor = Tema.SoluMetin;
                _saatler.Controls.Add(gb);
                _saatler.SetFlowBreak(gb, true);
                SaatCipi? sonCip = null;
                foreach (var slot in grup)
                {
                    var cip = new SaatCipi(slot.SlotBaslangic, slot.Saat, slot.Dolu, slot.Dolu ? slot.Neden : "Boş · seçmek için tıklayın");
                    if (!slot.Dolu) cip.Click += (_, _) => SaatSec(cip);
                    _saatler.Controls.Add(cip);
                    sonCip = cip;
                }
                if (sonCip != null) _saatler.SetFlowBreak(sonCip, true);
            }
        }
        catch (Exception ex)
        {
            HataKaydi.Yaz(ex, "Randevu saatleri");
            _adim5.Aciklama = "Saatler yüklenemedi: " + ex.Message;
        }
        finally
        {
            _saatler.ResumeLayout();
            _saatler.Invalidate(true);
            OzetiGuncelle();
        }
    }

    private void SaatSec(SaatCipi cip)
    {
        foreach (var c in _saatler.Controls.OfType<SaatCipi>()) c.Secili = c == cip;
        _secilenSaat = cip.Baslangic;
        _adim5.Tamam = true;
        OzetiGuncelle();
    }

    private void OzetiGuncelle()
    {
        _onayla.Enabled = _doktor != null && _secilenSaat != null;
        _ozet.Text = _onayla.Enabled
            ? $"<b>{_doktor!.AdSoyad}</b>  ·  {_doktor.Poliklinik}<br><color=11,122,135><b>{_secilenSaat!.Value.ToString("d MMMM yyyy dddd, HH:mm", Tr)}</b></color>"
            : "<color=110,122,138>Şikâyetinizi yazın, bir poliklinik ve doktor seçin, ardından boş bir saate tıklayın.</color>";
    }

    private void Onayla()
    {
        if (_doktor == null || _secilenSaat == null) return;
        if (!Mesaj.Onay($"{_secilenSaat.Value.ToString("d MMMM yyyy dddd HH:mm", Tr)} tarihinde {_doktor.AdSoyad} ({_doktor.Poliklinik}) için randevu alınsın mı?")) return;

        var sonuc = _randevu.RandevuAl(_doktor.DoktorId, _secilenSaat.Value,
            string.IsNullOrWhiteSpace(_sikayet.Text) ? null : _sikayet.Text, _onerilenPoliklinikId);
        if (sonuc.Basarili)
            Mesaj.Bilgi(sonuc.Mesaj + "\nRandevu günü sabah hatırlatma SMS'i gönderilecek; gelip gelmeyeceğinizi SMS ile bildirebilirsiniz.", "Randevu oluşturuldu");
        else
            Mesaj.Uyari(sonuc.Mesaj);
        SlotlariYukle();   // başarısızsa (ör. aynı anda başkası aldıysa) güncel durumu göster
    }

    private void BeklemeyeGir()
    {
        if (_doktor == null) return;
        if (!Mesaj.Onay($"{_gun.ToString("d MMMM yyyy dddd", Tr)} günü {_doktor.AdSoyad} için bekleme listesine girilsin mi?\n\nO gün bir randevu iptal edilirse sıradaki hastaya SMS ve bildirim gider.")) return;
        Mesaj.Sonuc(new HastaHizmetManager().BeklemeListesineEkle(_doktor.DoktorId, _gun));
    }

    private void Temizle()
    {
        _sikayet.Text = "";
        _sonuc.Gizle();
        _onerilenPoliklinikId = null;
        _adim1.Tamam = _adim2.Tamam = false;
        NotYardimci.Doldur(_oneriler, Array.Empty<Control>(), NotYardimci.BosDurum("Şikâyetinizi yazıp <b>Poliklinik öner</b>'e basın.<br>Uygun bölümler burada uyum oranıyla listelenir."));
        _baskaPoliklinik.EditValue = null;
        _gun = _ilkGorunenGun = DateTime.Today;
        DoktorlariGoster(new(), null);
        _sikayet.Focus();
    }

    public override void Yenile()
    {
        _baskaPoliklinik.Properties.DataSource = _yonetim.Poliklinikler();
        if (_gun < DateTime.Today) _gun = _ilkGorunenGun = DateTime.Today;
        GunleriCiz();
        SlotlariYukle();
    }
}
