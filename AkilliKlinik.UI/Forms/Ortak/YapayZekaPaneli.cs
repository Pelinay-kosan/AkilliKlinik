using System.ComponentModel;
using System.Drawing.Drawing2D;
using AkilliKlinik.BLL.YapayZeka;
using AkilliKlinik.UI.Helpers;
using DevExpress.XtraEditors;

namespace AkilliKlinik.UI.Forms.Ortak;

/// <summary>
/// Doktor, stajyer ve yönetici ekranlarındaki "yapay zekâ asistanı" kutusu: mor-mavi degrade çerçeve, başlık, tek düğme,
/// sonuç alanı ve kaynak satırı ("Gemini ile hazırlandı" ya da "çevrimdışı özet"). İş her zaman arka planda yürür,
/// arayüz donmaz; çalışırken düğme pasifleşir ve "hazırlanıyor" animasyonu görünür.
/// </summary>
public sealed class YapayZekaPaneli : Panel
{
    private readonly LabelControl _baslik, _kaynak;
    private readonly MemoEdit _metin;
    private readonly SimpleButton _dugme;
    private readonly System.Windows.Forms.Timer _nokta = new() { Interval = 350 };
    private int _noktaSayisi;
    private bool _calisiyor;
    private string _dugmeMetni;

    /// <summary>Düğmeye basılınca çalışacak iş (arka planda). Atanmazsa düğme gizlenir.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<AsistanCevabi>? Is { get; set; }

    /// <summary>Sonuç gösterildikten sonra (arayüz iş parçacığında) çağrılır.</summary>
    public event Action<AsistanCevabi>? Tamamlandi;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Sonuc => _metin.Text;

    public YapayZekaPaneli(string baslik, string dugmeMetni, string bosMetin)
    {
        DoubleBuffered = true;
        Padding = new Padding(14, 10, 14, 10);
        _dugmeMetni = dugmeMetni;

        _baslik = new LabelControl
        {
            Text = "✨  " + baslik,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        _baslik.Appearance.Font = Tema.Baslik(11f);
        _baslik.Appearance.ForeColor = Tema.Mor;
        _baslik.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;

        _dugme = new SimpleButton { Text = dugmeMetni, Dock = DockStyle.Right, Width = 150 };
        _dugme.ImageOptions.SvgImage = Ikon.Svg(Ikon.YapayZeka);
        _dugme.ImageOptions.SvgImageSize = new Size(16, 16);
        MorDugme(_dugme);
        _dugme.Click += (_, _) => Baslat();

        var ust = new Panel { Dock = DockStyle.Top, Height = 34, BackColor = Color.Transparent };
        ust.Controls.Add(_baslik);
        ust.Controls.Add(_dugme);

        _metin = new MemoEdit { Dock = DockStyle.Fill, Text = bosMetin };
        _metin.Properties.ReadOnly = true;
        _metin.Properties.WordWrap = true;
        _metin.Properties.ScrollBars = ScrollBars.Vertical;
        _metin.Properties.Appearance.Font = Tema.Yazi(10f);
        _metin.Properties.Appearance.ForeColor = Tema.SoluMetin;
        _metin.Properties.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        _metin.Properties.Appearance.BackColor = Tema.KartZemini;
        _metin.Properties.Appearance.Options.UseBackColor = true;

        _kaynak = new LabelControl
        {
            Dock = DockStyle.Bottom,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Text = "Yapay zekâ önerileri karar desteğidir; son karar kullanıcınındır.",
            Padding = new Padding(0, 4, 0, 0)
        };
        _kaynak.Appearance.Font = Tema.Yazi(8.5f, FontStyle.Italic);
        _kaynak.Appearance.ForeColor = Tema.SoluMetin;
        _kaynak.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;

        var ara = new Panel { Dock = DockStyle.Top, Height = 6, BackColor = Color.Transparent };
        Controls.Add(_metin);
        Controls.Add(_kaynak);
        Controls.Add(ara);
        Controls.Add(ust);

        _nokta.Tick += (_, _) =>
        {
            _noktaSayisi = (_noktaSayisi + 1) % 4;
            _dugme.Text = "Hazırlanıyor" + new string('.', _noktaSayisi);
        };
        Disposed += (_, _) => _nokta.Dispose();
    }

    /// <summary>Düğme yerine koddan tetiklemek için (ör. hasta seçilince otomatik özet).</summary>
    public async void Baslat()
    {
        var isi = Is;
        if (isi == null || _calisiyor) return;
        _calisiyor = true;
        _dugme.Enabled = false;
        _nokta.Start();
        _metin.Properties.Appearance.ForeColor = Tema.SoluMetin;
        _metin.Text = "Yapay zekâ hazırlıyor, bu sırada başka işlem yapabilirsiniz...";
        var sw = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            var c = await Task.Run(isi);
            if (IsDisposed) return;
            Goster(c);
            PerformansKaydi.Yaz("Yapay zekâ: " + _baslik.Text.Trim('✨', ' ') + (c.YapayZekaIle ? "" : " (yedek)"), sw.ElapsedMilliseconds);
            Tamamlandi?.Invoke(c);
        }
        catch (Exception ex)
        {
            HataKaydi.Yaz(ex, "YapayZekaPaneli: " + _baslik.Text);
            if (!IsDisposed) Goster(new AsistanCevabi("İşlem tamamlanamadı: " + ex.Message, false));
        }
        finally
        {
            _calisiyor = false;
            _nokta.Stop();
            if (!IsDisposed) { _dugme.Enabled = true; _dugme.Text = _dugmeMetni; }
        }
    }

    public void Goster(AsistanCevabi c)
    {
        _metin.Properties.Appearance.ForeColor = Tema.Metin;
        _metin.Text = c.Metin.Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
        _kaynak.Text = c.YapayZekaIle
            ? $"✓ Gemini ile hazırlandı · {DateTime.Now:HH:mm}. Yapay zekâ önerileri karar desteğidir; son karar kullanıcınındır."
            : "ⓘ " + (c.Not ?? "Kural tabanlı özet.");
        _kaynak.Appearance.ForeColor = c.YapayZekaIle ? Tema.Basari : Tema.Uyari;
    }

    /// <summary>Başka bir kayda geçildiğinde eski sonucu temizler.</summary>
    public void Temizle(string bosMetin)
    {
        if (_calisiyor) return;
        _metin.Properties.Appearance.ForeColor = Tema.SoluMetin;
        _metin.Text = bosMetin;
        _kaynak.Text = "Yapay zekâ önerileri karar desteğidir; son karar kullanıcınındır.";
        _kaynak.Appearance.ForeColor = Tema.SoluMetin;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string DugmeMetni
    {
        get => _dugmeMetni;
        set { _dugmeMetni = value; if (!_calisiyor) _dugme.Text = value; }
    }

    public static void MorDugme(SimpleButton d)
    {
        d.Appearance.BackColor = Tema.Mor;
        d.Appearance.BackColor2 = Tema.Mavi;
        d.Appearance.GradientMode = LinearGradientMode.Horizontal;
        d.Appearance.ForeColor = Color.White;
        d.Appearance.Font = Tema.Baslik(9.5f);
        d.Appearance.Options.UseBackColor = true;
        d.Appearance.Options.UseForeColor = true;
        d.Appearance.Options.UseFont = true;
        d.AppearanceHovered.BackColor = Color.FromArgb(88, 72, 211);
        d.AppearanceHovered.ForeColor = Color.White;
        d.AppearanceHovered.Options.UseBackColor = true;
        d.AppearanceHovered.Options.UseForeColor = true;
        d.AppearanceDisabled.BackColor = Color.FromArgb(180, 172, 230);
        d.AppearanceDisabled.ForeColor = Color.White;
        d.AppearanceDisabled.Options.UseBackColor = true;
        d.AppearanceDisabled.Options.UseForeColor = true;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var p = Parent?.BackColor ?? Tema.IcerikZemini;
        e.Graphics.Clear(p == Color.Transparent ? Tema.KartZemini : p);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new Rectangle(1, 1, Width - 3, Height - 3);
        if (r.Width < 10 || r.Height < 10) return;
        using var yol = Kart.Yuvarlak(r, 12);
        using (var zemin = new SolidBrush(Tema.KartZemini)) e.Graphics.FillPath(zemin, yol);
        using (var ust = new LinearGradientBrush(new Rectangle(r.X, r.Y, r.Width, 4), Tema.Mor, Tema.Mavi, 0f))
        {
            e.Graphics.SetClip(yol);
            e.Graphics.FillRectangle(ust, r.X, r.Y, r.Width, 4);
            e.Graphics.ResetClip();
        }
        using var kalem = new Pen(new LinearGradientBrush(r, Color.FromArgb(150, Tema.Mor), Color.FromArgb(150, Tema.Mavi), 45f), 1.4f);
        e.Graphics.DrawPath(kalem, yol);
    }

    protected override void OnResize(EventArgs eventargs) { base.OnResize(eventargs); Invalidate(); }
}
