using System.Drawing.Drawing2D;
using AkilliKlinik.UI.Helpers;
using DevExpress.XtraEditors;

using static AkilliKlinik.UI.Helpers.Olcek;

namespace AkilliKlinik.UI.Forms.Ortak;

/// <summary>
/// Yuvarlak köşeli, gölgeli kart. Ana sayfa kutucukları ve kısayollar için.
/// Tiklaninca atanırsa fareyle üzerine gelindiğinde gölgesi büyür, kenarı vurgu rengine döner ve tıklanabilir olur.
/// </summary>
public class Kart : XtraUserControl
{
    private const int GolgePayi = 6;
    private double _vurgu;          // 0 = normal, 1 = fare üzerinde (animasyonlu)
    private bool _uzerinde;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Color VurguRengi { get; set; } = Tema.Ana;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool UstVurgu { get; set; } = true;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Action? Tiklaninca { get; set; }
    /// <summary>Atanırsa kart iki renkli degrade zeminle ve köşe süsleriyle çizilir (yazılar beyaz olmalı).</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public (Color Bas, Color Son)? Gradyan { get; set; }

    public Kart()
    {
        DoubleBuffered = true;
        Padding = new System.Windows.Forms.Padding(18, 16, 18, 14);
        Margin = new System.Windows.Forms.Padding(8);
        Appearance.BackColor = Color.Transparent;
        Appearance.Options.UseBackColor = true;
    }

    // İçteki etiketler fare olaylarını yutmasın: hepsini karta bağla
    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        e.Control!.MouseEnter += (_, _) => FareDurumu();
        e.Control.MouseLeave += (_, _) => FareDurumu();
        e.Control.Click += (_, _) => Tiklaninca?.Invoke();
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); FareDurumu(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); FareDurumu(); }
    protected override void OnClick(EventArgs e) { base.OnClick(e); Tiklaninca?.Invoke(); }

    private void FareDurumu()
    {
        if (Tiklaninca == null) return;
        bool simdi = ClientRectangle.Contains(PointToClient(Cursor.Position));
        if (simdi == _uzerinde) return;
        _uzerinde = simdi;
        Cursor = simdi ? Cursors.Hand : Cursors.Default;
        foreach (Control c in Controls) c.Cursor = Cursor;
        double bas = _vurgu, hedef = simdi ? 1 : 0;
        Animasyon.Calistir(180, p => { if (IsDisposed) return; _vurgu = bas + (hedef - bas) * p; Invalidate(); });
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new Rectangle(1, 1, Width - GolgePayi, Height - GolgePayi);

        // Yumuşak gölge: birkaç kat yarı saydam yuvarlak dikdörtgen
        int katman = 3 + (int)(3 * _vurgu);
        for (int i = katman; i >= 1; i--)
        {
            using var gYol = Yuvarlak(new Rectangle(r.X + i / 2, r.Y + i, r.Width, r.Height), 12);
            var golgeRengi = Gradyan is { } gg ? gg.Bas : Color.FromArgb(20, 40, 60);
            using var gFirca = new SolidBrush(Color.FromArgb(Tema.KoyuMu ? 30 : (int)((Gradyan.HasValue ? 16 : 10) + 10 * _vurgu), golgeRengi));
            g.FillPath(gFirca, gYol);
        }

        using var yol = Yuvarlak(r, 12);
        if (Gradyan is { } gr)
        {
            var (bas, son) = gr;
            // Degrade zemin + sağ üstte yarı saydam süs daireleri
            var aydinlat = 0.12 * _vurgu;
            using (var firca = new LinearGradientBrush(r, Karistir(bas, Color.White, aydinlat), Karistir(son, Color.White, aydinlat), LinearGradientMode.ForwardDiagonal))
                g.FillPath(firca, yol);
            g.SetClip(yol);
            using (var sus = new SolidBrush(Color.FromArgb(28, Color.White)))
            {
                g.FillEllipse(sus, r.Right - S(90), r.Y - S(50), S(150), S(150));
                g.FillEllipse(sus, r.Right - S(40), r.Bottom - S(60), S(90), S(90));
            }
            using (var halka = new Pen(Color.FromArgb(40, Color.White), 2f))
                g.DrawEllipse(halka, r.Right - 120, r.Y + 20, 70, 70);
            g.ResetClip();
            return;
        }
        using (var zemin = new SolidBrush(Tema.KartZemini)) g.FillPath(zemin, yol);
        var normalKenar = Tema.KoyuMu ? Color.FromArgb(70, 70, 74) : Color.FromArgb(226, 231, 237);
        using (var kenar = new Pen(Karistir(normalKenar, VurguRengi, _vurgu), 1f + (float)_vurgu)) g.DrawPath(kenar, yol);
        if (UstVurgu)
        {
            g.SetClip(yol);
            using var vurgu = new SolidBrush(VurguRengi);
            g.FillRectangle(vurgu, 0, 0, Width, 4);
            g.ResetClip();
        }
    }

    internal static Color Karistir(Color a, Color b, double t) => Color.FromArgb(
        (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));

    protected override void OnResize(EventArgs e) { base.OnResize(e); Invalidate(); }

    internal static GraphicsPath Yuvarlak(Rectangle r, int yaricap)
    {
        int d = yaricap * 2;
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}

/// <summary>Ad-soyad baş harflerini marka renginde daire içinde gösterir (kullanıcı rozeti).</summary>
public class Avatar : Control
{
    public Avatar()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Size = new Size(40, 40);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        using var b = new SolidBrush(Tema.Ana);
        e.Graphics.FillEllipse(b, 0, 0, Width - 1, Height - 1);
        var harfler = string.Concat(Text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(k => char.ToUpper(k[0], new System.Globalization.CultureInfo("tr-TR"))));
        using var f = Tema.Baslik(Height / 3.2f);
        TextRenderer.DrawText(e.Graphics, harfler, f, ClientRectangle, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
}

/// <summary>Açık renkli daire içinde SVG ikon (kısayol kutucukları için).</summary>
public class IkonDairesi : Control
{
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Color Renk { get; set; } = Tema.Ana;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string? Ikon { get; set; }

    public IkonDairesi()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var b = new SolidBrush(Color.FromArgb(Tema.KoyuMu ? 60 : 32, Renk));
        e.Graphics.FillEllipse(b, 0, 0, Width - 1, Height - 1);
        var svg = Ikon == null ? null : Helpers.Ikon.Svg(Ikon);
        if (svg == null) return;
        double olcek = Width * 0.5 / Math.Max(1, svg.Width);
        using var resim = DevExpress.Utils.Svg.SvgImageExtension.Render(svg, null, olcek, DevExpress.Utils.DefaultBoolean.Default, DevExpress.Utils.DefaultBoolean.Default);
        if (resim != null) e.Graphics.DrawImage(resim, (Width - resim.Width) / 2, (Height - resim.Height) / 2);
    }
}

/// <summary>Üst çubuktaki bildirim zili: okunmamış sayısı kırmızı rozetle gösterilir, yeni bildirim gelince zil kısa süre sallanır.</summary>
public class ZilDugmesi : Control
{
    private int _sayi;
    private double _salinim;   // 0..1 animasyon ilerlemesi
    private bool _uzerinde;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public int Sayi
    {
        get => _sayi;
        set
        {
            if (value > _sayi) Salla();
            _sayi = value;
            Invalidate();
        }
    }

    public ZilDugmesi()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Size = new Size(42, 38);
        Cursor = Cursors.Hand;
    }

    public void Salla() => Animasyon.Calistir(700, p => { if (!IsDisposed) { _salinim = p; Invalidate(); } }, () => { _salinim = 0; Invalidate(); });

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _uzerinde = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _uzerinde = false; Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (_uzerinde)
        {
            using var z = new SolidBrush(Color.FromArgb(Tema.KoyuMu ? 50 : 22, Tema.Ana));
            g.FillEllipse(z, 2, 2, S(34), S(34));
        }
        var svg = Helpers.Ikon.Svg(Helpers.Ikon.Zil);
        if (svg != null)
        {
            var durum = g.Save();
            // Sönümlenen sarkaç hareketi
            float aci = (float)(Math.Sin(_salinim * Math.PI * 8) * 18 * (1 - _salinim));
            g.TranslateTransform(19, 8);
            g.RotateTransform(aci);
            g.TranslateTransform(-19, -8);
            using var resim = DevExpress.Utils.Svg.SvgImageExtension.Render(svg, null, 22.0 / Math.Max(1, svg.Width), DevExpress.Utils.DefaultBoolean.Default, DevExpress.Utils.DefaultBoolean.Default);
            if (resim != null) g.DrawImage(resim, 8, 8);
            g.Restore(durum);
        }
        if (_sayi <= 0) return;
        var metin = _sayi > 9 ? "9+" : _sayi.ToString();
        var r = new Rectangle(Width - S(20), 2, S(18), S(18));
        using (var kirmizi = new SolidBrush(Tema.Tehlike)) g.FillEllipse(kirmizi, r);
        using var f = Tema.Baslik(7.5f);
        TextRenderer.DrawText(g, metin, f, r, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}
