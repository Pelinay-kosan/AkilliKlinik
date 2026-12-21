using System.Drawing.Drawing2D;
using AkilliKlinik.UI.Helpers;
using DevExpress.XtraEditors;

using static AkilliKlinik.UI.Helpers.Olcek;

namespace AkilliKlinik.UI.Forms.Ortak;

/// <summary>Stajyer ve not ekranlarının ortak, elle çizilen parçaları.</summary>
public static class NotYardimci
{
    /// <summary>"az önce", "3 saat önce", "dün 14:20", "12 Aralık" gibi okunur zaman.</summary>
    public static string GoreliZaman(DateTime t)
    {
        var fark = DateTime.Now - t;
        if (fark.TotalMinutes < 1) return "az önce";
        if (fark.TotalMinutes < 60) return $"{(int)fark.TotalMinutes} dk önce";
        if (t.Date == DateTime.Today) return $"{(int)fark.TotalHours} saat önce";
        if (t.Date == DateTime.Today.AddDays(-1)) return $"dün {t:HH:mm}";
        if (fark.TotalDays < 7) return $"{t:dddd HH:mm}";
        return t.Year == DateTime.Today.Year ? t.ToString("d MMMM") : t.ToString("d MMMM yyyy");
    }

    public static string BasHarfler(string adSoyad)
    {
        // Unvanlar ("Dr.", "Uzm.") atlanır: "Dr. Mehmet Yılmaz" → "MY"
        var parcalar = adSoyad.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                              .Where(p => !p.EndsWith('.')).ToArray();
        if (parcalar.Length == 0) return "?";
        var ilk = parcalar[0][0].ToString();
        return parcalar.Length == 1 ? ilk : ilk + parcalar[^1][0];
    }

    /// <summary>Dock=Top kartları kaydırılabilir alana doğru sırayla (üstte ilk) yerleştirir.</summary>
    public static void Doldur(XtraScrollableControl alan, IReadOnlyList<Control> kontroller, Control? bosDurum = null)
    {
        using var kilit = CizimKilidi.Kilitle(alan);   // liste yeniden kurulurken boş/yarım hâli görünmesin
        alan.SuspendLayout();
        foreach (Control c in alan.Controls.Cast<Control>().ToList()) { if (c != bosDurum) c.Dispose(); }
        alan.Controls.Clear();
        if (kontroller.Count == 0 && bosDurum != null)
        {
            bosDurum.Dock = DockStyle.Fill;
            alan.Controls.Add(bosDurum);
        }
        for (int i = kontroller.Count - 1; i >= 0; i--)
        {
            kontroller[i].Dock = DockStyle.Top;
            alan.Controls.Add(kontroller[i]);
        }
        alan.ResumeLayout();
        alan.VerticalScroll.Value = 0;
    }

    public static LabelControl BosDurum(string metin)
    {
        var l = new LabelControl { Text = metin, AutoSizeMode = LabelAutoSizeMode.None, AllowHtmlString = true };
        l.Appearance.Font = Tema.Yazi(10.5f);
        l.Appearance.ForeColor = Tema.SoluMetin;
        l.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        l.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        l.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        return l;
    }

    public static LabelControl Baslik(string metin, float punto = 12f)
    {
        var l = new LabelControl { Text = metin, AutoSizeMode = LabelAutoSizeMode.Horizontal, BackColor = Color.Transparent };
        l.Appearance.Font = Tema.Baslik(punto);
        l.Appearance.ForeColor = Tema.Metin;
        return l;
    }

    internal static void BasHarfDairesi(Graphics g, Rectangle r, string adSoyad, Color renk, bool beyazZemin = false, string? hazirMetin = null)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (beyazZemin)
        {
            using var b = new SolidBrush(Color.FromArgb(235, 255, 255, 255));
            g.FillEllipse(b, r);
        }
        else
        {
            using var b = new LinearGradientBrush(r, renk, Kart.Karistir(renk, Color.White, 0.25), 45f);
            g.FillEllipse(b, r);
        }
        using var f = Tema.Baslik(r.Height * 0.32f);
        TextRenderer.DrawText(g, hazirMetin ?? BasHarfler(adSoyad).ToUpper(new System.Globalization.CultureInfo("tr-TR")), f, r,
            beyazZemin ? renk : Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}

/// <summary>Listede bir kişi: baş harf dairesi, ad, alt satır, sağda rozet. Seçili ve üzerine gelme durumları renklidir.</summary>
public sealed class KisiSatiri : Control
{
    private readonly string _ad, _alt;
    private readonly string? _rozet, _sagMetin, _simge;
    private readonly Color _renk;
    private bool _uzerinde;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Secili { get; set; }
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public object? Etiket { get; set; }

    /// <param name="simge">Dairede baş harfler yerine gösterilecek kısa metin (ör. gün numarası).</param>
    public KisiSatiri(string ad, string alt, Color renk, string? rozet = null, string? sagMetin = null, string? simge = null)
    {
        _ad = ad; _alt = alt; _renk = renk; _rozet = rozet; _sagMetin = sagMetin; _simge = simge;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        Height = 62;
        Cursor = Cursors.Hand;
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _uzerinde = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _uzerinde = false; Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new Rectangle(0, 3, Width - S(4), Height - S(6));
        if (Secili || _uzerinde)
        {
            using var yol = Kart.Yuvarlak(r, 10);
            using var zemin = new SolidBrush(Color.FromArgb(Secili ? (Tema.KoyuMu ? 70 : 30) : (Tema.KoyuMu ? 38 : 14), _renk));
            g.FillPath(zemin, yol);
            if (Secili)
            {
                using var serit = new SolidBrush(_renk);
                g.FillRectangle(serit, r.X, r.Y + 12, 3, r.Height - 24);
            }
        }

        NotYardimci.BasHarfDairesi(g, new Rectangle(S(12), r.Y + (r.Height - S(40)) / 2, S(40), S(40)), _ad, _renk, hazirMetin: _simge);

        int sagBosluk = 16;
        if (_rozet != null)
        {
            using var fr = Tema.Baslik(8.5f);
            int w = Math.Max(24, TextRenderer.MeasureText(_rozet, fr).Width + 12);
            var rozet = new Rectangle(Width - w - S(14), r.Y + S(10), w, S(20));
            using (var rz = Kart.Yuvarlak(rozet, 10))
            using (var b = new SolidBrush(Color.FromArgb(Tema.KoyuMu ? 90 : 36, _renk)))
                g.FillPath(b, rz);
            TextRenderer.DrawText(g, _rozet, fr, rozet, Tema.KoyuMu ? Color.White : Kart.Karistir(_renk, Color.Black, 0.25),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            sagBosluk = w + 22;
        }

        using var f = Tema.Baslik(10.5f);
        TextRenderer.DrawText(g, _ad, f, new Rectangle(S(62), r.Y + S(9), Width - S(62) - sagBosluk, S(22)), Tema.Metin,
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        using var fa = Tema.Yazi(8.75f);
        // Sağdaki metnin gerçek genişliği kadar yer ayrılır; alt satır onun altına taşmaz
        int sagGenislik = _sagMetin == null ? 0 : TextRenderer.MeasureText(_sagMetin, fa).Width + S(10);
        TextRenderer.DrawText(g, _alt, fa, new Rectangle(S(62), r.Y + S(31), Width - S(62) - S(16) - sagGenislik, S(18)), Tema.SoluMetin,
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        if (_sagMetin != null)
            TextRenderer.DrawText(g, _sagMetin, fa, new Rectangle(Width - S(16) - sagGenislik, r.Y + S(31), sagGenislik, S(18)), Tema.SoluMetin,
                TextFormatFlags.Right | TextFormatFlags.NoPadding);
    }
}

/// <summary>
/// Zaman çizelgesi kartı: solda renkli nokta ve dikey çizgi, konu, isteğe bağlı hasta çipi, göreli tarih,
/// sarılan içerik ve (silinebilirse) sağ üstte ×. Yüksekliği metne göre kendini ayarlar.
/// </summary>
public sealed class NotKarti : Control
{
    private readonly string _konu, _icerik;
    private readonly string? _cip;
    private readonly DateTime _tarih;
    private readonly Color _renk;
    private readonly bool _silinebilir, _sonMu;
    private readonly string? _baglanti;
    private bool _carpiUstunde, _uzerinde, _baglantiUstunde;
    public event Action? Silindi;
    /// <summary>Kartın sağ altındaki bağlantı (ör. "PDF indir") tıklanınca.</summary>
    public event Action? BaglantiTiklandi;

    public NotKarti(string konu, string icerik, DateTime tarih, Color renk, string? cip = null, bool silinebilir = false, bool sonMu = false, string? baglanti = null)
    {
        _konu = konu; _icerik = icerik; _tarih = tarih; _renk = renk; _cip = cip; _silinebilir = silinebilir; _sonMu = sonMu; _baglanti = baglanti;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        Height = 96;
    }

    private static readonly int Sol = S(34);
    private Rectangle Kutu => new(Sol, S(4), Width - Sol - S(6), Height - S(12));
    private Rectangle Carpi => new(Kutu.Right - 28, Kutu.Y + 8, 20, 20);
    private Rectangle Baglanti
    {
        get
        {
            if (_baglanti == null) return Rectangle.Empty;
            using var f = Tema.Baslik(9f);
            int w = TextRenderer.MeasureText(_baglanti, f).Width + 8;
            return new Rectangle(Kutu.Right - w - S(12), Kutu.Bottom - S(26), w, S(20));
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (Width <= Sol + S(40)) return;
        using var f = Tema.Yazi(9.75f);
        var metin = TextRenderer.MeasureText(_icerik, f, new Size(Width - Sol - S(40), int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
        int yeni = S(12 + 10 + 24 + 6 + 16) + metin.Height + (_baglanti != null ? S(24) : 0);
        if (Math.Abs(yeni - Height) > 1) Height = yeni;
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _uzerinde = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _uzerinde = _carpiUstunde = _baglantiUstunde = false; Cursor = Cursors.Default; Invalidate(); }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var carpi = _silinebilir && Carpi.Contains(e.Location);
        var baglanti = _baglanti != null && Baglanti.Contains(e.Location);
        if (carpi == _carpiUstunde && baglanti == _baglantiUstunde) return;
        _carpiUstunde = carpi;
        _baglantiUstunde = baglanti;
        Cursor = carpi || baglanti ? Cursors.Hand : Cursors.Default;
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (_silinebilir && Carpi.Contains(e.Location)) Silindi?.Invoke();
        else if (_baglanti != null && Baglanti.Contains(e.Location)) BaglantiTiklandi?.Invoke();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        // Zaman çizgisi
        using (var cizgi = new Pen(Color.FromArgb(Tema.KoyuMu ? 70 : 45, _renk), 2))
            g.DrawLine(cizgi, 14, 0, 14, _sonMu ? 24 : Height);
        using (var halka = new SolidBrush(Color.FromArgb(Tema.KoyuMu ? 80 : 50, _renk))) g.FillEllipse(halka, S(5), S(14), S(18), S(18));
        using (var nokta = new SolidBrush(_renk)) g.FillEllipse(nokta, S(9), S(18), S(10), S(10));

        // Kart
        var k = Kutu;
        using (var yol = Kart.Yuvarlak(k, 10))
        {
            using var zemin = new SolidBrush(Tema.KoyuMu ? Color.FromArgb(_uzerinde ? 58 : 52, _uzerinde ? 58 : 52, _uzerinde ? 62 : 56)
                                                          : (_uzerinde ? Color.FromArgb(250, 252, 254) : Color.White));
            g.FillPath(zemin, yol);
            using var kenar = new Pen(Tema.KoyuMu ? Color.FromArgb(70, 70, 76) : Color.FromArgb(226, 232, 238));
            g.DrawPath(kenar, yol);
        }
        using (var ust = new SolidBrush(_renk)) g.FillRectangle(ust, k.X + 1, k.Y + 12, 3, 22);

        int x = k.X + S(14), y = k.Y + S(10);
        using var fk = Tema.Baslik(10.5f);
        var konuGen = TextRenderer.MeasureText(_konu, fk).Width;
        konuGen = Math.Min(konuGen, k.Width - 200);
        TextRenderer.DrawText(g, _konu, fk, new Rectangle(x, y + 2, konuGen + S(4), S(22)), Tema.Metin, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        x += konuGen + S(12);

        if (!string.IsNullOrEmpty(_cip))
        {
            using var fc = Tema.Yazi(8.5f);
            var cipMetin = "● " + _cip;
            int w = Math.Min(TextRenderer.MeasureText(cipMetin, fc).Width + 14, Math.Max(40, k.Right - x - 150));
            var cip = new Rectangle(x, y + 2, w, S(20));
            using (var cy = Kart.Yuvarlak(cip, 10))
            using (var cb = new SolidBrush(Color.FromArgb(Tema.KoyuMu ? 80 : 28, _renk)))
                g.FillPath(cb, cy);
            TextRenderer.DrawText(g, cipMetin, fc, cip, Tema.KoyuMu ? Color.White : Kart.Karistir(_renk, Color.Black, 0.3),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }

        using var ft = Tema.Yazi(8.5f);
        int tarihSag = _silinebilir ? k.Right - 36 : k.Right - 12;
        TextRenderer.DrawText(g, NotYardimci.GoreliZaman(_tarih), ft, new Rectangle(tarihSag - S(130), y + S(4), S(130), S(18)), Tema.SoluMetin, TextFormatFlags.Right | TextFormatFlags.NoPadding);

        if (_silinebilir && (_uzerinde || _carpiUstunde))
        {
            var c = Carpi;
            if (_carpiUstunde)
                using (var cb = new SolidBrush(Color.FromArgb(40, Tema.Tehlike))) g.FillEllipse(cb, c);
            using var p = new Pen(_carpiUstunde ? Tema.Tehlike : Tema.SoluMetin, 1.6f);
            g.DrawLine(p, c.X + 6, c.Y + 6, c.Right - 6, c.Bottom - 6);
            g.DrawLine(p, c.Right - 6, c.Y + 6, c.X + 6, c.Bottom - 6);
        }

        using var fi = Tema.Yazi(9.75f);
        TextRenderer.DrawText(g, _icerik, fi, new Rectangle(k.X + S(14), y + S(30), k.Width - S(28), k.Bottom - y - S(34) - (_baglanti != null ? S(24) : 0)), Tema.Metin,
            TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);

        if (_baglanti != null)
        {
            var b = Baglanti;
            using (var by = Kart.Yuvarlak(b, 10))
            using (var bb = new SolidBrush(Color.FromArgb(_baglantiUstunde ? (Tema.KoyuMu ? 90 : 40) : (Tema.KoyuMu ? 50 : 18), _renk)))
                g.FillPath(bb, by);
            using var fb = Tema.Baslik(9f);
            TextRenderer.DrawText(g, _baglanti, fb, b, Tema.KoyuMu ? Color.White : Kart.Karistir(_renk, Color.Black, 0.2),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }
}

/// <summary>Degrade profil başlığı: büyük baş harf dairesi, ad, alt bilgi ve sağda bilgi çipleri.</summary>
public sealed class ProfilBasligi : Control
{
    private string _ad = "", _alt = "";
    private string[] _cipler = Array.Empty<string>();
    private (Color Bas, Color Son) _gradyan = (Tema.Ana, Tema.Mor);

    public ProfilBasligi()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        Height = 112;
    }

    public void Ayarla(string ad, string alt, (Color, Color) gradyan, params string[] cipler)
    {
        _ad = ad; _alt = alt; _gradyan = gradyan; _cipler = cipler;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new Rectangle(0, 0, Width - 1, Height - S(8));
        using (var yol = Kart.Yuvarlak(r, 14))
        using (var b = new LinearGradientBrush(r, _gradyan.Bas, _gradyan.Son, 15f))
        {
            g.FillPath(b, yol);
            var eski = g.Clip;
            g.SetClip(yol);
            using var sus = new SolidBrush(Color.FromArgb(26, Color.White));
            g.FillEllipse(sus, r.Right - S(160), -S(70), S(220), S(220));
            g.FillEllipse(sus, r.Right - S(280), r.Bottom - S(40), S(120), S(120));
            g.Clip = eski;
        }

        NotYardimci.BasHarfDairesi(g, new Rectangle(S(20), (r.Height - S(64)) / 2, S(64), S(64)), _ad, _gradyan.Bas, beyazZemin: true);

        using var f = Tema.Baslik(17f);
        TextRenderer.DrawText(g, _ad, f, new Rectangle(S(100), r.Height / 2 - S(30), Width - S(120), S(32)), Color.White, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        using var fa = Tema.Yazi(9.75f);
        TextRenderer.DrawText(g, _alt, fa, new Rectangle(S(102), r.Height / 2 + S(4), Width - S(120), S(20)), Color.FromArgb(232, 244, 248), TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

        // Çipler sağdan sola
        using var fc = Tema.Yazi(8.75f);
        int x = r.Right - S(16);
        foreach (var cip in _cipler.Where(c => !string.IsNullOrWhiteSpace(c)))
        {
            int w = TextRenderer.MeasureText(cip, fc).Width + 18;
            if (x - w < 100 + 260) break;   // ada çakışmasın
            var cr = new Rectangle(x - w, r.Y + S(14), w, S(22));
            using (var cyol = Kart.Yuvarlak(cr, 11))
            using (var cb = new SolidBrush(Color.FromArgb(48, Color.White)))
                g.FillPath(cb, cyol);
            TextRenderer.DrawText(g, cip, fc, cr, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            x -= w + 8;
        }
    }
}

/// <summary>Salt okunur etiket (ör. kronik hastalık, alerji): renkli hap.</summary>
public sealed class EtiketHap : Control
{
    private readonly string _metin;
    private readonly Color _renk;

    public EtiketHap(string metin, Color renk, string? ipucu = null)
    {
        _metin = metin; _renk = renk;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        using var f = Tema.Yazi(9.25f);
        Size = new Size(TextRenderer.MeasureText(metin, f).Width + 26, 28);
        Margin = new Padding(0, 0, 8, 8);
        if (!string.IsNullOrWhiteSpace(ipucu)) new ToolTip().SetToolTip(this, ipucu);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var yol = Kart.Yuvarlak(r, 14))
        {
            using var b = new SolidBrush(Color.FromArgb(Tema.KoyuMu ? 70 : 26, _renk));
            g.FillPath(b, yol);
            using var p = new Pen(Color.FromArgb(Tema.KoyuMu ? 120 : 90, _renk));
            g.DrawPath(p, yol);
        }
        using var f = Tema.Yazi(9.25f);
        TextRenderer.DrawText(g, _metin, f, r, Tema.KoyuMu ? Color.White : Kart.Karistir(_renk, Color.Black, 0.3),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}

/// <summary>Beş yıldızlı puan seçici: fareyle üzerine gelince önizleme, tıklayınca seçim. Yıldızlar çizgiyle çizilir, seçilince dolar.</summary>
public sealed class YildizSecici : Control
{
    private static readonly string[] Aciklamalar = { "", "Çok kötü", "Kötü", "Orta", "İyi", "Mükemmel" };
    private int _puan, _onizleme;
    public event Action? Degisti;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public int Puan { get => _puan; set { _puan = Math.Clamp(value, 0, 5); Invalidate(); Degisti?.Invoke(); } }

    public string Aciklama => Aciklamalar[_onizleme > 0 ? _onizleme : _puan];

    public YildizSecici()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
        BackColor = Color.Transparent;
        Size = new Size(5 * 44, 44);
        Cursor = Cursors.Hand;
        TabStop = true;
    }

    private int YildizAt(Point p) => p.X < 0 ? 0 : Math.Clamp(p.X / (Width / 5) + 1, 1, 5);

    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); var y = YildizAt(e.Location); if (y != _onizleme) { _onizleme = y; Invalidate(); Degisti?.Invoke(); } }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _onizleme = 0; Invalidate(); Degisti?.Invoke(); }
    protected override void OnMouseClick(MouseEventArgs e) { base.OnMouseClick(e); Focus(); Puan = YildizAt(e.Location); }

    protected override bool IsInputKey(Keys keyData) => keyData is Keys.Left or Keys.Right || base.IsInputKey(keyData);
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Right or Keys.Up) Puan = Math.Min(5, _puan + 1);
        else if (e.KeyCode is Keys.Left or Keys.Down) Puan = Math.Max(1, _puan - 1);
        else if (e.KeyCode >= Keys.D1 && e.KeyCode <= Keys.D5) Puan = e.KeyCode - Keys.D0;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int gosterilen = _onizleme > 0 ? _onizleme : _puan;
        var altin = Color.FromArgb(245, 166, 35);
        int boyut = Width / 5;
        for (int i = 0; i < 5; i++)
        {
            var merkez = new PointF(i * boyut + boyut / 2f, Height / 2f);
            using var yol = Yildiz(merkez, boyut * 0.42f, boyut * 0.18f);
            if (i < gosterilen)
            {
                using var b = new SolidBrush(_onizleme > 0 && _onizleme != _puan ? Color.FromArgb(170, altin) : altin);
                g.FillPath(b, yol);
            }
            using var p = new Pen(i < gosterilen ? Kart.Karistir(altin, Color.Black, 0.15) : Tema.SoluMetin, 1.6f) { LineJoin = LineJoin.Round };
            g.DrawPath(p, yol);
        }
        if (Focused)
        {
            using var odak = new Pen(Color.FromArgb(80, Tema.Ana)) { DashStyle = DashStyle.Dot };
            g.DrawRectangle(odak, 0, 0, Width - 1, Height - 1);
        }
    }

    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    private static GraphicsPath Yildiz(PointF m, float dis, float ic)
    {
        var noktalar = new PointF[10];
        for (int i = 0; i < 10; i++)
        {
            double aci = -Math.PI / 2 + i * Math.PI / 5;
            float r = i % 2 == 0 ? dis : ic;
            noktalar[i] = new PointF(m.X + (float)(Math.Cos(aci) * r), m.Y + (float)(Math.Sin(aci) * r));
        }
        var yol = new GraphicsPath();
        yol.AddPolygon(noktalar);
        return yol;
    }
}
