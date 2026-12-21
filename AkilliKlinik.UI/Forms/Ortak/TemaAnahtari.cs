using System.Drawing.Drawing2D;
using AkilliKlinik.UI.Helpers;

namespace AkilliKlinik.UI.Forms.Ortak;

/// <summary>
/// Açık / koyu tema anahtarı: kayan yuvarlak düğme. Solda güneş, sağda ay; ikonlar dolgusuz, çizgi şeklinde çizilir.
/// Tıklayınca (veya odaktayken Boşluk/Enter) düğme kayar, ardından tema değişir ve seçim kaydedilir.
/// </summary>
public class TemaAnahtari : Control
{
    private double _konum;      // 0 = açık (güneş, solda), 1 = koyu (ay, sağda)
    private bool _uzerinde;
    private bool _kayiyor;

    public TemaAnahtari()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
                 | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
        BackColor = Color.Transparent;
        Size = new Size(76, 36);
        Cursor = Cursors.Hand;
        TabStop = true;
        _konum = Tema.KoyuMu ? 1 : 0;
        Tema.Degisti += TemaDegisti;
    }

    private void TemaDegisti()
    {
        if (_kayiyor || IsDisposed) return;
        _konum = Tema.KoyuMu ? 1 : 0;
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) Tema.Degisti -= TemaDegisti;
        base.Dispose(disposing);
    }

    // Tıklama MouseUp'ta yakalanır (OnClick bazı kaplarda gelmeyebiliyor)
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location)) Cevir();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Space or Keys.Enter) { e.Handled = true; Cevir(); }
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _uzerinde = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _uzerinde = false; Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    private long _kaymaBasi;

    private void Cevir()
    {
        // Takılan bir animasyon sonraki tıklamaları en fazla 1 sn engeller
        if (_kayiyor && Environment.TickCount64 - _kaymaBasi < 1000) return;
        _kayiyor = true;
        _kaymaBasi = Environment.TickCount64;
        double bas = _konum, hedef = Tema.KoyuMu ? 0 : 1;
        // Tema animasyonun bitmesini beklemeden hemen değişir
        try { Tema.AcKoyuDegistir(); }
        catch (Exception ex) { HataKaydi.Yaz(ex, "Tema değiştirme"); }
        PerformansKaydi.Yaz($"Tema anahtarı: {(Tema.KoyuMu ? "koyu" : "açık")} temaya geçildi", 0);
        Animasyon.Calistir(240, p => { if (!IsDisposed) { _konum = bas + (hedef - bas) * p; Invalidate(); } }, () =>
        {
            _kayiyor = false;
            if (IsDisposed) return;
            _konum = Tema.KoyuMu ? 1 : 0;
            Invalidate();
        });
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        double t = _konum;

        // Ray (zemin): açıkta buz mavisi, koyuda gece laciverti
        var ray = new Rectangle(1, 1, Width - 3, Height - 3);
        using (var yol = Kart.Yuvarlak(ray, ray.Height / 2))
        {
            var zeminBas = Kart.Karistir(Color.FromArgb(225, 238, 250), Color.FromArgb(28, 36, 58), t);
            var zeminSon = Kart.Karistir(Color.FromArgb(205, 228, 245), Color.FromArgb(52, 46, 96), t);
            using (var firca = new LinearGradientBrush(ray, zeminBas, zeminSon, LinearGradientMode.Horizontal)) g.FillPath(firca, yol);
            var kenar = Focused || _uzerinde ? Tema.Ana : Kart.Karistir(Color.FromArgb(190, 210, 228), Color.FromArgb(80, 86, 120), t);
            using var kalem = new Pen(kenar, Focused ? 1.6f : 1f);
            g.DrawPath(kalem, yol);
        }

        // Rayın üstündeki soluk ikonlar: düğmenin olmadığı tarafı gösterir
        float cy = Height / 2f - 0.5f;
        var solMerkez = new PointF(4 + 14, cy);
        var sagMerkez = new PointF(Width - 4 - 15, cy);
        var soluk = Kart.Karistir(Color.FromArgb(120, 140, 165), Color.FromArgb(150, 160, 200), t);
        if (t > 0.05) Gunes(g, solMerkez, Color.FromArgb((int)(170 * t), soluk), 0.82f);
        if (t < 0.95) Ay(g, sagMerkez, Color.FromArgb((int)(170 * (1 - t)), soluk), 0.82f);

        // Kayan düğme
        float cap = Height - 10;
        float x = (float)(4 + (Width - 8 - cap - 1) * t);
        var dugme = new RectangleF(x, 4, cap, cap);
        using (var golge = new SolidBrush(Color.FromArgb(40, 0, 0, 0))) g.FillEllipse(golge, dugme.X, dugme.Y + 1.5f, cap, cap);
        using (var d = new SolidBrush(Kart.Karistir(Color.White, Color.FromArgb(64, 72, 104), t))) g.FillEllipse(d, dugme);

        // Düğmenin içindeki çizgi ikon: güneş → ay geçişi (yarıda yer değiştirir, hafif döner)
        var merkez = new PointF(dugme.X + cap / 2, dugme.Y + cap / 2);
        var cizgi = Kart.Karistir(Color.FromArgb(52, 64, 84), Color.FromArgb(236, 240, 250), t);
        if (t < 0.5) Gunes(g, merkez, Color.FromArgb((int)(255 * (1 - t * 2)), cizgi), 1f, (float)(t * 180));
        else Ay(g, merkez, Color.FromArgb((int)(255 * (t - 0.5) * 2), cizgi), 1f, (float)((1 - t) * -60));
    }

    /// <summary>Güneş: içi boş daire + 8 ışın.</summary>
    private static void Gunes(Graphics g, PointF m, Color renk, float olcek, float aci = 0)
    {
        using var p = new Pen(renk, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        float r = 4.2f * olcek;
        g.DrawEllipse(p, m.X - r, m.Y - r, r * 2, r * 2);
        for (int i = 0; i < 8; i++)
        {
            double a = (aci + i * 45) * Math.PI / 180;
            float r1 = 6.6f * olcek, r2 = 8.8f * olcek;
            g.DrawLine(p, m.X + (float)Math.Cos(a) * r1, m.Y + (float)Math.Sin(a) * r1, m.X + (float)Math.Cos(a) * r2, m.Y + (float)Math.Sin(a) * r2);
        }
    }

    /// <summary>Ay: hilal, yalnızca dış çizgisi (iki dairenin kesişmeyen yayları).</summary>
    private static void Ay(Graphics g, PointF m, Color renk, float olcek, float aci = 0)
    {
        var durum = g.Save();
        g.TranslateTransform(m.X, m.Y);
        g.RotateTransform(aci);
        float r = 7.2f * olcek;
        float ir = 6.0f * olcek;
        var dis = new RectangleF(-r, -r, r * 2, r * 2);
        var ic = new RectangleF(-r + 4.6f * olcek - ir + r, -r - 3.2f * olcek - ir + r, ir * 2, ir * 2);
        using var p = new Pen(renk, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        using var icYol = new GraphicsPath();
        icYol.AddEllipse(ic);
        using var disYol = new GraphicsPath();
        disYol.AddEllipse(dis);

        // Dış dairenin, iç dairenin dışında kalan yayı
        var eski = g.Clip;
        using (var bolge = new Region(new RectangleF(-50, -50, 100, 100)))
        {
            bolge.Exclude(icYol);
            g.Clip = bolge;
            g.DrawEllipse(p, dis);
        }
        // İç dairenin, dış dairenin içinde kalan yayı
        using (var bolge = new Region(disYol))
        {
            g.Clip = bolge;
            g.DrawEllipse(p, ic);
        }
        g.Clip = eski;
        g.Restore(durum);
    }
}
