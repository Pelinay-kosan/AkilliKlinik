using AkilliKlinik.Entities.Dtos;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;

namespace AkilliKlinik.UI.Raporlar;

/// <summary>
/// Muayene özeti ve reçete (A4) - DevExpress XtraReport ile kodla oluşturulur.
/// Önizleme penceresinden yazdırılabilir veya PDF olarak kaydedilebilir.
/// </summary>
public class MuayeneRaporu : XtraReport
{
    private const float Genislik = 700f;
    private static readonly Color Ana = Color.FromArgb(31, 78, 121);
    private readonly DetailBand _detay = new() { HeightF = 50 };
    private float _y;

    public MuayeneRaporu(MuayeneOzetiDto o)
    {
        PaperKind = DevExpress.Drawing.Printing.DXPaperKind.A4;
        Margins = new DevExpress.Drawing.DXMargins(60, 60, 50, 50);
        Font = new DevExpress.Drawing.DXFont("Segoe UI", 9.75f);
        DisplayName = $"Muayene_{o.HastaAdSoyad}_{o.MuayeneTarihi:yyyyMMdd}";
        Bands.AddRange(new Band[] { new TopMarginBand { HeightF = 50 }, _detay, AltBilgi() });

        // Başlık
        Etiket("AKILLI KLİNİK", 18, FontStyle.Bold, Ana, 32);
        Etiket(o.ReceteNo == null ? "Muayene Özeti" : "Muayene Özeti ve Reçete", 12, FontStyle.Regular, Color.DimGray, 24);
        Cizgi();

        // Kimlik tablosu
        var tablo = new XRTable { LocationF = new PointF(0, _y), WidthF = Genislik, Borders = BorderSide.None };
        tablo.BeginInit();
        Satir(tablo, "Hasta", o.HastaAdSoyad, "Muayene tarihi", o.MuayeneTarihi.ToString("dd.MM.yyyy HH:mm"));
        Satir(tablo, "T.C. kimlik no", o.HastaTc, "Doktor", o.DoktorAdSoyad);
        Satir(tablo, "Doğum tarihi", o.HastaDogumTarihi.ToString("dd.MM.yyyy"), "Poliklinik", o.Poliklinik);
        if (o.ReceteNo != null) Satir(tablo, "Reçete no", o.ReceteNo, "", "");
        tablo.EndInit();
        _detay.Controls.Add(tablo);
        _y += tablo.Rows.Count * 22 + 8;

        if (o.Alerjiler.Count > 0)
            Etiket("⚠ Alerjiler: " + string.Join(", ", o.Alerjiler), 10, FontStyle.Bold, Color.Firebrick, 22);

        Bolum("Şikâyet", o.Sikayet);
        Bolum("Muayene bulguları", o.Bulgular);
        Bolum("Tanılar (ICD-10)", o.Tanilar.Count == 0 ? null : string.Join(Environment.NewLine, o.Tanilar.Select(t => "• " + t)));

        if (o.Ilaclar.Count > 0)
        {
            BolumBasligi("Reçete");
            var r = new XRTable { LocationF = new PointF(0, _y), WidthF = Genislik, Borders = BorderSide.All, BorderColor = Color.Silver };
            r.BeginInit();
            ReceteSatiri(r, true, "İlaç", "Doz", "Kullanım şekli", "Kutu", "Gün");
            foreach (var i in o.Ilaclar)
                ReceteSatiri(r, false, i.IlacAdi, i.Doz, i.KullanimSekli, i.Adet.ToString(), i.GunSayisi?.ToString() ?? "-");
            r.EndInit();
            _detay.Controls.Add(r);
            _y += r.Rows.Count * 24 + 12;
        }

        Bolum("Doktor notu / öneriler", o.Notlar);

        // İmza
        _y += 30;
        var imza = new XRLabel
        {
            LocationF = new PointF(Genislik - 260, _y),
            SizeF = new SizeF(260, 60),
            Multiline = true,
            TextAlignment = TextAlignment.TopCenter,
            Text = $"{o.DoktorAdSoyad}\n{o.Poliklinik}\n\nİmza / Kaşe",
            Borders = BorderSide.Top,
            BorderColor = Color.Gray
        };
        _detay.Controls.Add(imza);
    }

    /// <summary>Raporu önizleme penceresinde açar (yazdır / PDF olarak kaydet düğmeleri hazır gelir).</summary>
    public static void Onizle(MuayeneOzetiDto ozet, IWin32Window? sahip = null)
    {
        var rapor = new MuayeneRaporu(ozet);
        using var arac = new ReportPrintTool(rapor);
        arac.ShowPreviewDialog(sahip as Form ?? Form.ActiveForm, DevExpress.LookAndFeel.UserLookAndFeel.Default);
    }

    private static BottomMarginBand AltBilgi()
    {
        var b = new BottomMarginBand { HeightF = 50 };
        b.Controls.Add(new XRPageInfo
        {
            LocationF = new PointF(0, 10),
            SizeF = new SizeF(Genislik, 20),
            TextFormatString = "Akıllı Klinik Yönetim Sistemi  •  Oluşturulma: " + DateTime.Now.ToString("dd.MM.yyyy HH:mm") + "  •  Sayfa {0}/{1}",
            PageInfo = PageInfo.NumberOfTotal,
            TextAlignment = TextAlignment.MiddleCenter,
            ForeColor = Color.Gray,
            Font = new DevExpress.Drawing.DXFont("Segoe UI", 8)
        });
        return b;
    }

    private void Etiket(string metin, float punto, FontStyle stil, Color renk, float yukseklik)
    {
        _detay.Controls.Add(new XRLabel
        {
            LocationF = new PointF(0, _y),
            SizeF = new SizeF(Genislik, yukseklik),
            Text = metin,
            ForeColor = renk,
            Font = new DevExpress.Drawing.DXFont("Segoe UI", punto, (DevExpress.Drawing.DXFontStyle)stil)
        });
        _y += yukseklik;
    }

    private void Cizgi()
    {
        _detay.Controls.Add(new XRLine { LocationF = new PointF(0, _y + 2), SizeF = new SizeF(Genislik, 6), ForeColor = Ana, LineWidth = 2 });
        _y += 14;
    }

    private void BolumBasligi(string baslik)
    {
        _y += 6;
        Etiket(baslik.ToUpper(new System.Globalization.CultureInfo("tr-TR")), 10, FontStyle.Bold, Ana, 20);
    }

    private void Bolum(string baslik, string? icerik)
    {
        if (string.IsNullOrWhiteSpace(icerik)) return;
        BolumBasligi(baslik);
        var satirSayisi = Math.Max(1, icerik.Split('\n').Length + icerik.Length / 110);
        var yukseklik = satirSayisi * 17f + 4;
        _detay.Controls.Add(new XRLabel
        {
            LocationF = new PointF(0, _y),
            SizeF = new SizeF(Genislik, yukseklik),
            Text = icerik,
            Multiline = true,
            WordWrap = true,
            CanGrow = true
        });
        _y += yukseklik + 4;
    }

    private static void Satir(XRTable t, string b1, string d1, string b2, string d2)
    {
        var s = new XRTableRow { HeightF = 22 };
        s.Cells.AddRange(new[] { Hucre(b1, true, 0.9f), Hucre(d1, false, 1.6f), Hucre(b2, true, 0.9f), Hucre(d2, false, 1.6f) });
        t.Rows.Add(s);
    }

    private static XRTableCell Hucre(string metin, bool baslik, float agirlik) => new()
    {
        Text = metin,
        Weight = agirlik,
        ForeColor = baslik ? Color.DimGray : Color.Black,
        Font = new DevExpress.Drawing.DXFont("Segoe UI", 9.75f, baslik ? DevExpress.Drawing.DXFontStyle.Regular : DevExpress.Drawing.DXFontStyle.Bold),
        Padding = new PaddingInfo(2, 2, 2, 2)
    };

    private static void ReceteSatiri(XRTable t, bool baslik, params string[] degerler)
    {
        var agirliklar = new[] { 2.2f, 1f, 2f, 0.5f, 0.5f };
        var s = new XRTableRow { HeightF = 24 };
        for (int i = 0; i < degerler.Length; i++)
        {
            var h = new XRTableCell
            {
                Text = degerler[i],
                Weight = agirliklar[i],
                Padding = new PaddingInfo(4, 4, 2, 2),
                TextAlignment = i >= 3 ? TextAlignment.MiddleCenter : TextAlignment.MiddleLeft
            };
            if (baslik)
            {
                h.BackColor = Ana;
                h.ForeColor = Color.White;
                h.Font = new DevExpress.Drawing.DXFont("Segoe UI", 9.5f, DevExpress.Drawing.DXFontStyle.Bold);
            }
            s.Cells.Add(h);
        }
        t.Rows.Add(s);
    }
}
