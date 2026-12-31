using AkilliKlinik.BLL.Abstract;
using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.BLL.YapayZeka;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.UI.Helpers;
using DevExpress.Utils;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;

namespace AkilliKlinik.UI.Forms.Yonetici;

/// <summary>
/// Yönetici dashboard'u: üstte KPI kutucukları, altta 4 ChartControl (günlük randevu trendi, poliklinik yoğunluğu,
/// randevu durum dağılımı, polikliniklere göre gelmeme oranı). Tarih aralığı hazır düğmelerle veya elle seçilir.
/// </summary>
public class UcDashboard : UcTemel
{
    private readonly RaporManager _rapor = new();
    private readonly DateEdit _bas = new() { Width = 130 }, _bit = new() { Width = 130 };
    private readonly FlowLayoutPanel _kutular = new() { Dock = DockStyle.Top, Height = 160, WrapContents = false, BackColor = Color.Transparent, Padding = new System.Windows.Forms.Padding(0, 4, 0, 0) };
    private readonly ChartControl _trend = Grafik(), _yogunluk = Grafik(), _durum = Grafik(), _gelmeme = Grafik();
    private bool _yukleniyor;
    private readonly Asistan _asistan = new();
    private readonly YapayZekaPaneli _yorum;
    private DashboardVerisi? _sonVeri;
    private List<AdSayiDto> _sonDurumlar = new();
    private const string YorumBos = "\"Panoyu yorumla\" ile seçili dönemin kısa yorumunu alın: en yoğun poliklinikler, iptal ve gelmeme oranları, günlük eğilim ve bir öneri.";

    public UcDashboard()
    {
        DugmeCubugu.Controls.Add(new LabelControl { Text = "Tarih:", Padding = new System.Windows.Forms.Padding(0, 8, 4, 0), AutoSizeMode = LabelAutoSizeMode.Horizontal });
        DugmeCubugu.Controls.Add(_bas);
        DugmeCubugu.Controls.Add(new LabelControl { Text = "–", Padding = new System.Windows.Forms.Padding(4, 8, 4, 0), AutoSizeMode = LabelAutoSizeMode.Horizontal });
        DugmeCubugu.Controls.Add(_bit);
        _bas.Margin = _bit.Margin = new System.Windows.Forms.Padding(0, 2, 8, 0);
        var bugun = DateTime.Today;
        Aralik(new DateTime(bugun.Year, bugun.Month, 1).AddMonths(-1), bugun.AddDays(7));
        _bas.EditValueChanged += (_, _) => { if (!_yukleniyor) Yenile(); };
        _bit.EditValueChanged += (_, _) => { if (!_yukleniyor) Yenile(); };

        Dugme("Son 7 gün", Ikon.Takvim, () => Aralik(bugun.AddDays(-6), bugun));
        Dugme("Bu ay", Ikon.Takvim, () => Aralik(new DateTime(bugun.Year, bugun.Month, 1), bugun.AddDays(7)));
        Dugme("Son 3 ay", Ikon.Takvim, () => Aralik(bugun.AddMonths(-3), bugun.AddDays(7)));
        Dugme("Grafikleri PDF'e aktar", Ikon.Pdf, PdfAktar);

        var tablo = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Color.Transparent };
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        tablo.Controls.Add(Kartla(_trend), 0, 0);
        tablo.Controls.Add(Kartla(_durum), 1, 0);
        tablo.Controls.Add(Kartla(_yogunluk), 0, 1);
        tablo.Controls.Add(Kartla(_gelmeme), 1, 1);

        _yorum = new YapayZekaPaneli("Panonun yorumu", "Panoyu yorumla", YorumBos)
        {
            Dock = DockStyle.Top,
            Height = 170,
            Margin = new System.Windows.Forms.Padding(8),
            Is = () => _sonVeri == null ? new AsistanCevabi("Önce pano verileri yüklenmeli.", false)
                : _asistan.PanoYorumu(_sonVeri, _bas.DateTime, _bit.DateTime, _sonDurumlar)
        };
        var yorumKap = new Panel { Dock = DockStyle.Top, Height = 186, BackColor = Color.Transparent, Padding = new System.Windows.Forms.Padding(8, 4, 14, 8) };
        _yorum.Dock = DockStyle.Fill;
        yorumKap.Controls.Add(_yorum);

        // Küçük pencerede grafikler ezilmesin: gövde kaydırılabilir, grafik tablosu en az 640 px yükseklikte kalır
        tablo.Dock = DockStyle.Top;
        var govde = new XtraScrollableControl { Dock = DockStyle.Fill, AutoScroll = true };
        govde.Controls.Add(tablo);
        govde.Controls.Add(yorumKap);
        govde.Controls.Add(_kutular);
        govde.Resize += (_, _) =>
            tablo.Height = Math.Max(govde.ClientSize.Height - _kutular.Height - yorumKap.Height, Olcek.S(640));
        IcerikEkle(govde);
    }

    private void Aralik(DateTime bas, DateTime bit)
    {
        _yukleniyor = true;
        _bas.DateTime = bas;
        _bit.DateTime = bit;
        _yukleniyor = false;
        if (IsHandleCreated) Yenile();
    }

    private static ChartControl Grafik()
    {
        var c = new ChartControl { Dock = DockStyle.Fill };
        c.AutoLayout = false;   // küçük grafiklerde başlık ve açıklama gizlenmesin
        c.BorderOptions.Visibility = DefaultBoolean.False;
        c.Legend.Visibility = DefaultBoolean.False;
        try { c.AnimationStartMode = ChartAnimationMode.OnDataChanged; } catch { }
        return c;
    }

    private static Kart Kartla(Control c)
    {
        var k = new Kart { Dock = DockStyle.Fill, UstVurgu = false, Padding = new System.Windows.Forms.Padding(12, 10, 16, 16) };
        k.Controls.Add(c);
        return k;
    }

    private static void Baslik(ChartControl c, string metin, string alt)
    {
        c.Titles.Clear();
        c.Titles.Add(new ChartTitle { Text = metin, Font = Tema.Baslik(11.5f), Alignment = StringAlignment.Near, TextColor = Tema.Metin });
        c.Titles.Add(new ChartTitle { Text = alt, Font = Tema.Yazi(8.5f), Alignment = StringAlignment.Near, TextColor = Tema.SoluMetin });
        c.BackColor = Tema.KartZemini;
    }

    private int _yuklemeNo;

    /// <summary>
    /// Pano verisi arka planda çekilir; arayüz bu sırada donmaz, imleç takılmaz. Kullanıcı bu arada tarihi
    /// değiştirirse yalnızca en son istenen aralığın sonucu ekrana basılır.
    /// </summary>
    public override async void Yenile()
    {
        int no = ++_yuklemeNo;
        DateTime bas = _bas.DateTime, bit = _bit.DateTime;
        _yorum.Temizle("Pano verileri yükleniyor…");
        try
        {
            // Durum sayıları da raporla birlikte gelir; tüm randevu ayrıntıları artık çekilmiyor
            var sonuc = await Task.Run(() => _rapor.Dashboard(bas, bit));
            if (no != _yuklemeNo || IsDisposed) return;
            if (!sonuc.Basarili) { Mesaj.Uyari(sonuc.Mesaj); return; }
            using (CizimKilidi.Kilitle(this))
                Doldur(sonuc.Veri!);
        }
        catch (Exception ex)
        {
            if (IsDisposed) return;
            HataKaydi.Yaz(ex, "Dashboard yükleme");
            Mesaj.Hata("Pano verileri yüklenemedi:\n" + ex.Message);
        }
    }

    private void Doldur(DashboardVerisi d)
    {
        var dagilim = d.DurumDagilimi;
        KutulariDoldur(d, dagilim);
        _sonVeri = d;
        _sonDurumlar = dagilim.Select(x => new AdSayiDto { Ad = x.Durum, Sayi = x.Adet }).ToList();
        _yorum.Temizle(YorumBos);

        // 1) Günlük randevu trendi
        _trend.Series.Clear();
        var s1 = new Series("Randevu", ViewType.SplineArea) { ArgumentDataMember = nameof(GunlukRandevuDto.Tarih), DataSource = d.GunlukRandevu };
        s1.ValueDataMembers.AddRange(nameof(GunlukRandevuDto.RandevuSayisi));
        if (s1.View is SplineAreaSeriesView sv) { sv.Color = Color.FromArgb(150, Tema.Ana); sv.Border.Color = Tema.Ana; sv.Border.Thickness = 2; }
        _trend.Series.Add(s1);
        if (_trend.Diagram is XYDiagram xy1) { xy1.AxisX.Label.TextPattern = "{A:dd.MM}"; xy1.AxisY.Title.Text = ""; xy1.AxisX.GridLines.Visible = false; }
        Baslik(_trend, "Günlük randevu sayısı", $"{_bas.DateTime:dd.MM.yyyy} – {_bit.DateTime:dd.MM.yyyy}  ·  toplam {d.GunlukRandevu.Sum(x => x.RandevuSayisi)} randevu");

        // 2) Durum dağılımı (halka)
        _durum.Series.Clear();
        var durumlar = dagilim.Select(x => new { x.Durum, Id = x.DurumId, x.Adet }).OrderByDescending(x => x.Adet).ToList();
        var s2 = new Series("Durum", ViewType.Doughnut) { ArgumentDataMember = "Durum", DataSource = durumlar };
        s2.ValueDataMembers.AddRange("Adet");
        // Halka üzerindeki etiketler üst üste biniyordu: değerler sağdaki açıklamada gösterilir
        s2.LabelsVisibility = DefaultBoolean.False;
        s2.LegendTextPattern = "{A}: {V} ({VP:p0})";
        _durum.Legend.Visibility = DefaultBoolean.True;
        _durum.Legend.AlignmentHorizontal = LegendAlignmentHorizontal.Right;
        _durum.Legend.AlignmentVertical = LegendAlignmentVertical.Center;
        _durum.Legend.Direction = LegendDirection.TopToBottom;
        _durum.CustomDrawSeriesPoint -= DurumRengi;
        _durum.CustomDrawSeriesPoint += DurumRengi;
        _durum.Series.Add(s2);
        Baslik(_durum, "Randevu durumları", "SMS onayı, iptal ve gelmeme dağılımı");

        // 3) Poliklinik yoğunluğu (kendi renkleriyle)
        _yogunluk.Series.Clear();
        var s3 = new Series("Poliklinik", ViewType.Bar) { ArgumentDataMember = nameof(PoliklinikYogunlukDto.Poliklinik), DataSource = d.PoliklinikYogunluk.OrderByDescending(x => x.RandevuSayisi).ToList() };
        s3.ValueDataMembers.AddRange(nameof(PoliklinikYogunlukDto.RandevuSayisi));
        s3.LabelsVisibility = DefaultBoolean.True;
        _yogunluk.CustomDrawSeriesPoint -= PoliklinikRengi;
        _yogunluk.CustomDrawSeriesPoint += PoliklinikRengi;
        _yogunluk.Series.Add(s3);
        if (_yogunluk.Diagram is XYDiagram xy3) { xy3.AxisX.Label.Angle = -25; xy3.AxisX.GridLines.Visible = false; }
        Baslik(_yogunluk, "Poliklinik yoğunluğu", "En çok randevu alan bölümler");

        // 4) Gelmeme oranı (yığılmış: gelen / gelmeyen)
        _gelmeme.Series.Clear();
        var veri = d.GelmemeOrani.OrderByDescending(x => x.GelmemeYuzdesi).ToList();
        var gelen = new Series("Geldi", ViewType.StackedBar) { ArgumentDataMember = nameof(GelmemeOraniDto.Poliklinik), DataSource = veri };
        gelen.ValueDataMembers.AddRange(nameof(GelmemeOraniDto.Gelen));
        var gelmeyen = new Series("Gelmedi", ViewType.StackedBar) { ArgumentDataMember = nameof(GelmemeOraniDto.Poliklinik), DataSource = veri };
        gelmeyen.ValueDataMembers.AddRange(nameof(GelmemeOraniDto.Gelmeyen));
        gelen.View.Color = Tema.Basari;
        gelmeyen.View.Color = Tema.Tehlike;
        _gelmeme.Series.AddRange(new[] { gelen, gelmeyen });
        if (_gelmeme.Diagram is XYDiagram xy4) { xy4.Rotated = true; xy4.AxisY.GridLines.Visible = true; }
        _gelmeme.Legend.Visibility = DefaultBoolean.True;
        _gelmeme.Legend.AlignmentHorizontal = LegendAlignmentHorizontal.Right;
        _gelmeme.Legend.AlignmentVertical = LegendAlignmentVertical.Bottom;
        Baslik(_gelmeme, "Gelmeme oranı", "SMS hatırlatmasına rağmen gelmeyen hastalar");
    }

    private void KutulariDoldur(DashboardVerisi d, List<DurumSayiDto> dagilim)
    {
        foreach (Control c in _kutular.Controls.Cast<Control>().ToList()) c.Dispose();
        _kutular.Controls.Clear();
        var o = d.Ozet;
        int toplam = dagilim.Sum(x => x.Adet);
        int onay = dagilim.Where(x => x.DurumId is Entities.Enums.RandevuDurum.Onaylandi or Entities.Enums.RandevuDurum.Tamamlandi).Sum(x => x.Adet);
        var smsYanit = toplam == 0 ? 0 : 100.0 * onay / toplam;
        foreach (var (baslik, deger, alt, renk, ikon) in new[]
        {
            ("Seçili aralıkta randevu", toplam.ToString(), $"{_bas.DateTime:dd.MM} – {_bit.DateTime:dd.MM}", Tema.Ana, Ikon.Randevu),
            ("Bugünkü randevu", o.BugunRandevu.ToString(), $"{o.BugunOnaylanan} tanesi SMS ile onaylandı", Color.SteelBlue, Ikon.Takvim),
            ("Onay / tamamlanma", $"%{smsYanit:0}", "Onaylanan veya muayenesi yapılan", Tema.Basari, Ikon.Onay),
            ("Gelmeme oranı", $"%{o.GelmemeYuzdesi:0.#}", "Bu ay", o.GelmemeYuzdesi > 15 ? Tema.Tehlike : Tema.Uyari, Ikon.Iptal),
            ("Aktif doktor / hasta", $"{o.AktifDoktor} / {o.ToplamHasta}", "Sistemde kayıtlı", Color.MediumPurple, Ikon.Kullanicilar)
        })
        {
            int sira = _kutular.Controls.Count;
            var gradyan = renk == Tema.Tehlike ? (Color.FromArgb(192, 40, 50), Color.FromArgb(240, 98, 90)) : Tema.Gradyanlar[sira % Tema.Gradyanlar.Length];
            var k = new Kart { Size = new Size(236, 136), UstVurgu = false, VurguRengi = gradyan.Item1, Gradyan = gradyan };
            var lb = new LabelControl { Text = baslik, Location = new Point(18, 20), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(200, 20), BackColor = Color.Transparent };
            lb.Appearance.Font = Tema.Baslik(9.5f);
            lb.Appearance.ForeColor = Color.FromArgb(240, 248, 252);
            var ld = new LabelControl { Location = new Point(18, 44), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(156, 44), BackColor = Color.Transparent };
            ld.Appearance.Font = Tema.Baslik(24f);
            ld.Appearance.ForeColor = Color.White;
            var la = new LabelControl { Text = alt, Location = new Point(18, 94), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(200, 30), BackColor = Color.Transparent };
            la.Appearance.Font = Tema.Yazi(8.5f);
            la.Appearance.ForeColor = Color.FromArgb(228, 240, 246);
            var ic = new IkonDairesi { Location = new Point(176, 46), Size = new Size(40, 40), Renk = Color.White, Ikon = ikon };
            k.Controls.AddRange(new Control[] { lb, ld, la, ic });
            Animasyon.Say(ld, deger);
            _kutular.Controls.Add(k);
        }
    }

    private static void DurumRengi(object? sender, CustomDrawSeriesPointEventArgs e)
    {
        var ad = e.SeriesPoint.Argument;
        var durum = ad switch
        {
            "Beklemede" => Entities.Enums.RandevuDurum.Beklemede,
            "SMS Gönderildi" => Entities.Enums.RandevuDurum.SmsGonderildi,
            "Onaylandı" => Entities.Enums.RandevuDurum.Onaylandi,
            "İptal Edildi" => Entities.Enums.RandevuDurum.IptalEdildi,
            "Tamamlandı" => Entities.Enums.RandevuDurum.Tamamlandi,
            _ => Entities.Enums.RandevuDurum.Gelmedi
        };
        e.SeriesDrawOptions.Color = Hasta.UcRandevularim.DurumRengi(durum);
    }

    private static void PoliklinikRengi(object? sender, CustomDrawSeriesPointEventArgs e)
    {
        if (e.SeriesPoint.Tag is PoliklinikYogunlukDto p && !string.IsNullOrWhiteSpace(p.Renk))
        {
            try { e.SeriesDrawOptions.Color = ColorTranslator.FromHtml(p.Renk); } catch { }
        }
    }

    private void PdfAktar()
    {
        using var dlg = new SaveFileDialog { Filter = "PDF dosyası (*.pdf)|*.pdf", FileName = $"Dashboard_{DateTime.Now:yyyyMMdd_HHmm}" };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        // Her grafik ayrı sayfa olarak tek PDF'te birleşir
        var link = new DevExpress.XtraPrintingLinks.CompositeLink(new DevExpress.XtraPrinting.PrintingSystem());
        foreach (var c in new[] { _trend, _durum, _yogunluk, _gelmeme })
            link.Links.Add(new DevExpress.XtraPrinting.PrintableComponentLink { Component = c });
        link.Landscape = true;
        link.CreateDocument();
        link.PrintingSystem.ExportToPdf(dlg.FileName);
        if (Mesaj.Onay("PDF kaydedildi. Şimdi açılsın mı?"))
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(dlg.FileName) { UseShellExecute = true });
    }
}
