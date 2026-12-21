using System.ComponentModel;
using System.Drawing.Drawing2D;
using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.UI.Helpers;
using static AkilliKlinik.UI.Helpers.Olcek;

namespace AkilliKlinik.UI.Forms.Hasta;

/// <summary>Randevu sihirbazının adım başlığı: numaralı daire (tamamlanınca onay işareti), başlık ve kısa açıklama.</summary>
public sealed class AdimBasligi : Control
{
    private readonly string _no, _baslik;
    private string _aciklama;
    private bool _tamam;

    public AdimBasligi(string no, string baslik, string aciklama)
    {
        _no = no; _baslik = baslik; _aciklama = aciklama;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        Dock = DockStyle.Top;
        Height = 46;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Tamam { get => _tamam; set { if (_tamam == value) return; _tamam = value; Invalidate(); } }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Aciklama { get => _aciklama; set { _aciklama = value; Invalidate(); } }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var renk = _tamam ? Tema.Basari : Tema.Ana;
        var d = new Rectangle(0, S(8), S(28), S(28));
        using (var b = new SolidBrush(renk)) g.FillEllipse(b, d);
        using (var f = Tema.Baslik(10f))
            TextRenderer.DrawText(g, _tamam ? "✓" : _no, f, d, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        using var fb = Tema.Baslik(11.5f);
        var bw = TextRenderer.MeasureText(g, _baslik, fb).Width;
        TextRenderer.DrawText(g, _baslik, fb, new Point(S(38), S(10)), Tema.Metin, TextFormatFlags.NoPadding);
        using var fa = Tema.Yazi(9f);
        TextRenderer.DrawText(g, _aciklama, fa, new Rectangle(S(48) + bw, S(13), Math.Max(0, Width - bw - S(52)), fa.Height + S(2)), Tema.SoluMetin, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
    }
}

/// <summary>Triyaj sonucu / uyarı şeridi: renkli sol şerit, simge ve kelime kaydırmalı metin. Yüksekliği metne göre kendini ayarlar; asla taşmaz.</summary>
public sealed class UyariSeridi : Control
{
    public enum Tur { Bilgi, Basari, YapayZeka, Uyari, Acil, Bekliyor }
    private Tur _tur;
    private string _baslik = "", _metin = "";

    public UyariSeridi()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        Dock = DockStyle.Top;
        Visible = false;
    }

    public void Goster(Tur tur, string baslik, string metin)
    {
        _tur = tur; _baslik = baslik; _metin = metin;
        Visible = true;
        YukseklikAyarla();
        Invalidate();
    }

    public void Gizle() { Visible = false; Height = 0; }

    private Color Renk => _tur switch
    {
        Tur.Acil => Tema.Tehlike,
        Tur.Uyari => Tema.Turuncu,
        Tur.YapayZeka => Tema.Mor,
        Tur.Basari => Tema.Basari,
        _ => Tema.Mavi
    };

    private string Simge => _tur switch { Tur.Acil => "!", Tur.Uyari => "!", Tur.YapayZeka => "✦", Tur.Basari => "✓", Tur.Bekliyor => "…", _ => "i" };

    protected override void OnSizeChanged(EventArgs e) { base.OnSizeChanged(e); if (Visible) YukseklikAyarla(); }

    private int MetinGenisligi => Math.Max(S(60), Width - S(64));

    private void YukseklikAyarla()
    {
        using var f = Tema.Yazi(9.5f);
        var h = TextRenderer.MeasureText(_metin, f, new Size(MetinGenisligi, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding).Height;
        var yeni = S(14 + 22 + 14 + 8) + h;   // üst boşluk + başlık + metin + alt boşluk + kart arası
        if (Height != yeni) Height = yeni;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var renk = Renk;
        var r = new Rectangle(0, 0, Width - 1, Height - S(9));
        using (var yol = Kart.Yuvarlak(r, 10))
        {
            using var b = new SolidBrush(Color.FromArgb(Tema.KoyuMu ? 48 : 20, renk));
            g.FillPath(b, yol);
            using var p = new Pen(Color.FromArgb(Tema.KoyuMu ? 120 : 80, renk));
            g.DrawPath(p, yol);
        }
        using (var s = new SolidBrush(renk)) g.FillRectangle(s, 1, S(10), S(4), r.Height - S(20));
        var d = new Rectangle(S(16), S(13), S(26), S(26));
        using (var b = new SolidBrush(renk)) g.FillEllipse(b, d);
        using (var f = Tema.Baslik(10.5f))
            TextRenderer.DrawText(g, Simge, f, d, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        using (var fb = Tema.Baslik(10.5f))
            TextRenderer.DrawText(g, _baslik, fb, new Rectangle(S(52), S(14), MetinGenisligi, S(22)), renk, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        using var fm = Tema.Yazi(9.5f);
        TextRenderer.DrawText(g, _metin, fm, new Rectangle(S(52), S(38), MetinGenisligi, r.Height - S(40)), Tema.Metin, TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
    }
}

/// <summary>Önerilen poliklinik kartı: ad, uyum çubuğu ve yüzdesi, gerekçe (kaydırmalı, en fazla 2 satır). Seçili kart vurgulanır.</summary>
public sealed class OneriKarti : Control
{
    private readonly string _ad, _neden;
    private readonly int _uyum;
    private readonly bool _yz, _ilk;
    private bool _secili, _uzerinde;

    public OneriKarti(string ad, int uyum, string neden, bool yapayZeka, bool ilk)
    {
        _ad = ad; _uyum = Math.Clamp(uyum, 0, 100); _neden = neden; _yz = yapayZeka; _ilk = ilk;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        Dock = DockStyle.Top;
        Height = 92;
        Cursor = Cursors.Hand;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Secili { get => _secili; set { _secili = value; Invalidate(); } }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? Etiket { get; set; }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _uzerinde = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _uzerinde = false; Invalidate(); }

    private Color UyumRengi => _uyum >= 75 ? Tema.Basari : _uyum >= 50 ? Tema.Ana : _uyum >= 30 ? Tema.Turuncu : Tema.SoluMetin;

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new Rectangle(0, 0, Width - 2, Height - S(9));
        var renk = UyumRengi;
        using (var yol = Kart.Yuvarlak(r, S(10)))
        {
            var zemin = _secili ? Color.FromArgb(Tema.KoyuMu ? 60 : 24, Tema.Ana)
                : _uzerinde ? Color.FromArgb(Tema.KoyuMu ? 30 : 10, Tema.Ana)
                : Color.FromArgb(Tema.KoyuMu ? 18 : 255, Tema.KoyuMu ? Color.White : Tema.KartZemini);
            using var b = new SolidBrush(zemin);
            g.FillPath(b, yol);
            using var p = new Pen(_secili ? Tema.Ana : Color.FromArgb(Tema.KoyuMu ? 60 : 40, Tema.SoluMetin), _secili ? 2f : 1f);
            g.DrawPath(p, yol);
        }

        // Sağ üst: yüzde
        using var fy = Tema.Baslik(13f);
        var yuzde = $"%{_uyum}";
        var yw = TextRenderer.MeasureText(g, yuzde, fy).Width;
        TextRenderer.DrawText(g, yuzde, fy, new Point(r.Right - yw - S(12), S(10)), renk, TextFormatFlags.NoPadding);

        // Ad + rozet
        using var fa = Tema.Baslik(11.5f);
        var aw = Math.Min(TextRenderer.MeasureText(g, _ad, fa).Width, r.Width - yw - S(140));
        TextRenderer.DrawText(g, _ad, fa, new Rectangle(S(14), S(11), aw, S(24)), Tema.Metin, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        string? rozet = _ilk ? "En uygun" : null;
        if (rozet != null)
        {
            using var fr = Tema.Baslik(7.5f);
            var rw = TextRenderer.MeasureText(g, rozet, fr).Width + S(14);
            var rr = new Rectangle(S(22) + aw, S(13), rw, S(18));
            using (var ry = Kart.Yuvarlak(rr, S(9))) using (var rb = new SolidBrush(_yz ? Tema.Mor : Tema.Basari)) g.FillPath(rb, ry);
            TextRenderer.DrawText(g, rozet, fr, rr, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        // Uyum çubuğu
        var cubuk = new Rectangle(S(14), S(40), r.Width - S(28), S(6));
        using (var cy = Kart.Yuvarlak(cubuk, S(3))) using (var cb = new SolidBrush(Color.FromArgb(Tema.KoyuMu ? 50 : 30, Tema.SoluMetin))) g.FillPath(cb, cy);
        var dolu = new Rectangle(cubuk.X, cubuk.Y, Math.Max(S(6), cubuk.Width * _uyum / 100), cubuk.Height);
        using (var dy = Kart.Yuvarlak(dolu, S(3))) using (var db = new SolidBrush(renk)) g.FillPath(db, dy);

        // Gerekçe
        using var fn = Tema.Yazi(9f);
        TextRenderer.DrawText(g, _neden, fn, new Rectangle(S(14), S(52), r.Width - S(28), r.Height - S(54)), Tema.SoluMetin,
            TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
    }
}

/// <summary>Gün şeridindeki tek gün: kısa gün adı, büyük gün numarası, ay. Seçili gün dolu renkle, bugün alt çizgiyle gösterilir.</summary>
public sealed class GunCipi : Control
{
    private static readonly System.Globalization.CultureInfo Tr = new("tr-TR");
    private bool _secili, _uzerinde;
    public DateTime Gun { get; }

    public GunCipi(DateTime gun)
    {
        Gun = gun.Date;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        Size = new Size(58, 70);
        Margin = new Padding(3, 2, 3, 2);
        Cursor = Cursors.Hand;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Secili { get => _secili; set { _secili = value; Invalidate(); } }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _uzerinde = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _uzerinde = false; Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new Rectangle(1, 1, Width - 3, Height - 3);
        bool haftaSonu = Gun.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
        using (var yol = Kart.Yuvarlak(r, S(12)))
        {
            if (_secili)
            {
                using var lg = new LinearGradientBrush(r, Tema.Ana, Tema.Mor, 45f);
                g.FillPath(lg, yol);
            }
            else
            {
                using var b = new SolidBrush(_uzerinde ? Color.FromArgb(Tema.KoyuMu ? 40 : 16, Tema.Ana) : Color.FromArgb(Tema.KoyuMu ? 20 : 255, Tema.KoyuMu ? Color.White : Tema.KartZemini));
                g.FillPath(b, yol);
                using var p = new Pen(Color.FromArgb(Tema.KoyuMu ? 60 : 45, Tema.SoluMetin));
                g.DrawPath(p, yol);
            }
        }
        var ust = _secili ? Color.White : haftaSonu ? Tema.Tehlike : Tema.SoluMetin;
        var orta = _secili ? Color.White : Tema.Metin;
        using var f1 = Tema.Baslik(8f);
        using var f2 = Tema.Baslik(15f);
        using var f3 = Tema.Yazi(8f);
        var flag = TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding;
        TextRenderer.DrawText(g, Gun.ToString("ddd", Tr).ToUpper(Tr), f1, new Rectangle(0, S(6), Width, f1.Height + 2), ust, flag);
        TextRenderer.DrawText(g, Gun.Day.ToString(), f2, new Rectangle(0, S(21), Width, f2.Height + 2), orta, flag);
        TextRenderer.DrawText(g, Gun.Date == DateTime.Today ? "Bugün" : Gun.ToString("MMM", Tr), f3, new Rectangle(0, S(48), Width, f3.Height + 2), _secili ? Color.White : Tema.SoluMetin, flag);
    }
}

/// <summary>Saat seçimi düğmesi: boş, dolu (soluk ve üstü çizili) veya seçili.</summary>
public sealed class SaatCipi : Control
{
    private bool _secili, _uzerinde;
    public DateTime Baslangic { get; }
    public bool Dolu { get; }

    public SaatCipi(DateTime baslangic, string saat, bool dolu, string? ipucu)
    {
        Baslangic = baslangic; Dolu = dolu; Text = saat;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        Size = new Size(84, 40);
        Margin = new Padding(4);
        Cursor = dolu ? Cursors.No : Cursors.Hand;
        if (!string.IsNullOrEmpty(ipucu)) new ToolTip().SetToolTip(this, ipucu);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Secili { get => _secili; set { _secili = value; Invalidate(); } }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _uzerinde = !Dolu; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _uzerinde = false; Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new Rectangle(1, 1, Width - 3, Height - 3);
        using (var yol = Kart.Yuvarlak(r, S(10)))
        {
            if (_secili)
            {
                using var lg = new LinearGradientBrush(r, Tema.Ana, Tema.Mor, 0f);
                g.FillPath(lg, yol);
            }
            else if (Dolu)
            {
                using var b = new SolidBrush(Color.FromArgb(Tema.KoyuMu ? 14 : 120, Tema.KoyuMu ? Color.White : Tema.IcerikZemini));
                g.FillPath(b, yol);
            }
            else
            {
                using var b = new SolidBrush(_uzerinde ? Color.FromArgb(Tema.KoyuMu ? 60 : 30, Tema.Ana) : Color.FromArgb(Tema.KoyuMu ? 34 : 16, Tema.Ana));
                g.FillPath(b, yol);
                using var p = new Pen(Color.FromArgb(_uzerinde ? 200 : 110, Tema.Ana), _uzerinde ? 1.6f : 1f);
                g.DrawPath(p, yol);
            }
        }
        var renk = _secili ? Color.White : Dolu ? Color.FromArgb(Tema.KoyuMu ? 90 : 150, Tema.SoluMetin) : Tema.KoyuMu ? Color.White : Tema.AnaKoyu;
        using var f = Dolu ? Tema.Yazi(10f, FontStyle.Strikeout) : Tema.Baslik(10.5f);
        TextRenderer.DrawText(g, Text, f, r, renk, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}
