using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.BLL.YapayZeka;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.UI.Helpers;
using DevExpress.Utils;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;

namespace AkilliKlinik.UI.Forms.Doktor;

/// <summary>
/// Doktorun haftalık özeti: geçen haftayla karşılaştırmalı KPI kutucukları, günlere göre randevu durumu (yığılmış çubuk),
/// haftanın en sık tanıları ve hastaların son yorumları. Haftalar ileri / geri gezilebilir.
/// </summary>
public class UcHaftalikOzet : UcTemel
{
    private readonly DoktorAracManager _m = new();
    private readonly LabelControl _hafta = new() { AutoSizeMode = LabelAutoSizeMode.Horizontal, Margin = new Padding(14, 8, 14, 0) };
    private readonly FlowLayoutPanel _kutular = new() { Dock = DockStyle.Top, Height = 156, Padding = new Padding(2), BackColor = Color.Transparent, WrapContents = false, AutoScroll = true };
    private readonly ChartControl _gunler = Grafik(), _tanilar = Grafik();
    private readonly XtraScrollableControl _yorumlar = new() { Dock = DockStyle.Fill };
    private DateTime _haftaBasi = DoktorAracManager.HaftaBasi(DateTime.Today);
    private readonly Asistan _asistan = new();
    private readonly YapayZekaPaneli _yorum;
    private HaftalikOzetDto? _sonOzet;
    private const string YorumBos = "Haftanızın kısa bir yorumu için \"Haftamı yorumla\" düğmesine basın: geçen haftayla karşılaştırma, en yoğun gün, gelmeme oranı ve bir öneri.";

    public UcHaftalikOzet()
    {
        Dugme("Önceki hafta", "svgimages/icon builder/actions_arrow2left.svg", () => { _haftaBasi = _haftaBasi.AddDays(-7); Yenile(); });
        _hafta.Appearance.Font = Tema.Baslik(11f);
        DugmeCubugu.Controls.Add(_hafta);
        Dugme("Sonraki hafta", "svgimages/icon builder/actions_arrow2right.svg", () => { _haftaBasi = _haftaBasi.AddDays(7); Yenile(); });
        Dugme("Bu hafta", Ikon.Takvim, () => { _haftaBasi = DoktorAracManager.HaftaBasi(DateTime.Today); Yenile(); });

        var alt = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, BackColor = Color.Transparent, Padding = new Padding(0, 6, 0, 0) };
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        alt.RowStyles.Add(new RowStyle(SizeType.Percent, 36));
        alt.RowStyles.Add(new RowStyle(SizeType.Percent, 34));
        alt.RowStyles.Add(new RowStyle(SizeType.Percent, 30));

        var gunKart = Kartla(_gunler);
        alt.Controls.Add(gunKart, 0, 0);
        alt.SetRowSpan(gunKart, 3);

        _yorum = new YapayZekaPaneli("Haftanın yorumu", "Haftamı yorumla", YorumBos)
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(8),
            Is = () => _sonOzet == null ? new AsistanCevabi("Önce haftanın verileri yüklenmeli.", false) : _asistan.HaftalikYorum(_sonOzet)
        };
        alt.Controls.Add(_yorum, 1, 1);
        alt.Controls.Add(Kartla(_tanilar), 1, 0);

        var yorumKart = new Kart { Dock = DockStyle.Fill, UstVurgu = true, VurguRengi = Color.FromArgb(245, 166, 35), Padding = new Padding(14, 12, 14, 10), Margin = new Padding(8) };
        var yb = NotYardimci.Baslik("Hastaların son yorumları", 11f);
        yb.Dock = DockStyle.Top;
        yb.AutoSizeMode = LabelAutoSizeMode.Vertical;
        yb.Padding = new Padding(0, 0, 0, 6);
        yorumKart.Controls.Add(_yorumlar);
        yorumKart.Controls.Add(yb);
        alt.Controls.Add(yorumKart, 1, 2);

        var kap = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        kap.Controls.Add(alt);
        kap.Controls.Add(_kutular);
        IcerikEkle(kap);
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
        var k = new Kart { Dock = DockStyle.Fill, UstVurgu = false, Padding = new Padding(12, 10, 16, 16) };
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

    public override void Yenile()
    {
        var s = _m.HaftalikOzet(_haftaBasi);
        if (!s.Basarili) { Mesaj.Uyari(s.Mesaj); return; }
        var o = s.Veri!;
        _sonOzet = o;
        _yorum.Temizle(YorumBos);
        _hafta.Text = $"{o.HaftaBasi:d MMMM} – {o.HaftaBasi.AddDays(6):d MMMM yyyy}";

        Kutular(o);
        GunGrafigi(o);
        TaniGrafigi(o);

        var kartlar = new List<Control>();
        for (int i = 0; i < o.SonYorumlar.Count; i++)
        {
            var y = o.SonYorumlar[i];
            kartlar.Add(new NotKarti(new string('★', y.Puan) + new string('☆', 5 - y.Puan), y.Yorum ?? "", y.Tarih,
                Color.FromArgb(245, 166, 35), y.HastaAdSoyad, sonMu: i == o.SonYorumlar.Count - 1));
        }
        NotYardimci.Doldur(_yorumlar, kartlar, NotYardimci.BosDurum("Henüz yorum yok."));
    }

    private void Kutular(HaftalikOzetDto o)
    {
        foreach (Control c in _kutular.Controls.Cast<Control>().ToList()) c.Dispose();
        _kutular.Controls.Clear();

        static string Degisim(int simdi, int once)
        {
            if (once == 0) return simdi == 0 ? "Geçen hafta da randevu yoktu" : "Geçen hafta randevu yoktu";
            var fark = 100.0 * (simdi - once) / once;
            return fark switch { > 0.5 => $"▲ Geçen haftaya göre %{fark:0} fazla", < -0.5 => $"▼ Geçen haftaya göre %{-fark:0} az", _ => "Geçen haftayla aynı" };
        }

        double gelmemeOrani = o.Tamamlanan + o.Gelmedi == 0 ? 0 : 100.0 * o.Gelmedi / (o.Tamamlanan + o.Gelmedi);
        var kutular = new[]
        {
            OzetKutusu.Olustur("Bu haftaki randevu", o.Toplam.ToString(), Degisim(o.Toplam, o.GecenHaftaToplam), Tema.Gradyanlar[0], Ikon.Takvim),
            OzetKutusu.Olustur("Muayene edilen", o.Tamamlanan.ToString(), Degisim(o.Tamamlanan, o.GecenHaftaTamamlanan), Tema.Gradyanlar[1], Ikon.Onay),
            OzetKutusu.Olustur("Gelmeme oranı", $"%{gelmemeOrani:0}", $"{o.Gelmedi} hasta gelmedi",
                gelmemeOrani > 15 ? (Color.FromArgb(192, 40, 50), Color.FromArgb(240, 98, 90)) : Tema.Gradyanlar[2], Ikon.Iptal),
            OzetKutusu.Olustur("Hasta memnuniyeti", o.OrtalamaPuan is decimal p ? $"{p:0.0} / 5" : "-",
                o.PuanSayisi == 0 ? "Son 4 haftada değerlendirme yok" : $"Son 4 haftada {o.PuanSayisi} değerlendirme",
                (Color.FromArgb(245, 166, 35), Color.FromArgb(232, 67, 147)), Ikon.Kullanicilar)
        };
        foreach (var k in kutular) _kutular.Controls.Add(k);
    }

    private void GunGrafigi(HaftalikOzetDto o)
    {
        _gunler.Series.Clear();
        var veri = o.Gunler.Select(g => new { Gun = g.Gun.ToString("ddd dd"), g.Tamamlanan, g.Bekleyen, g.Gelmedi, g.Iptal }).ToList();
        (string Ad, string Alan, Color Renk)[] seriler =
        {
            ("Tamamlandı", "Tamamlanan", Tema.Basari),
            ("Bekliyor", "Bekleyen", Tema.Mavi),
            ("Gelmedi", "Gelmedi", Color.Purple),
            ("İptal", "Iptal", Tema.Tehlike)
        };
        foreach (var (ad, alan, renk) in seriler)
        {
            var sr = new Series(ad, ViewType.StackedBar) { ArgumentDataMember = "Gun", DataSource = veri };
            sr.ValueDataMembers.AddRange(alan);
            sr.View.Color = renk;
            _gunler.Series.Add(sr);
        }
        _gunler.Legend.Visibility = DefaultBoolean.True;
        _gunler.Legend.AlignmentHorizontal = LegendAlignmentHorizontal.Right;
        _gunler.Legend.AlignmentVertical = LegendAlignmentVertical.Top;
        if (_gunler.Diagram is XYDiagram xy) { xy.AxisX.GridLines.Visible = false; xy.AxisY.GridLines.Visible = true; }
        Baslik(_gunler, "Günlere göre randevular", "Durumlarına göre; bugün ve sonrası 'Bekliyor'");
    }

    private void TaniGrafigi(HaftalikOzetDto o)
    {
        _tanilar.Series.Clear();
        var veri = o.EnSikTanilar.OrderBy(t => t.Sayi).ToList();
        var sr = new Series("Tanı", ViewType.Bar) { ArgumentDataMember = nameof(AdSayiDto.Ad), DataSource = veri };
        sr.ValueDataMembers.AddRange(nameof(AdSayiDto.Sayi));
        sr.View.Color = Tema.Mor;
        sr.LabelsVisibility = DefaultBoolean.True;
        _tanilar.Series.Add(sr);
        if (_tanilar.Diagram is XYDiagram xy) { xy.Rotated = true; xy.AxisX.GridLines.Visible = false; xy.AxisY.Visibility = DefaultBoolean.False; }
        Baslik(_tanilar, "Haftanın en sık tanıları", veri.Count == 0 ? "Bu hafta tanı girilmiş muayene yok" : "Bu hafta koyduğunuz tanılar");
    }
}
