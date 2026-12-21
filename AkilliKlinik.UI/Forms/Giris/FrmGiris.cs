using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.UI.Helpers;
using AkilliKlinik.UI.Forms.Ortak;
using static AkilliKlinik.UI.Helpers.Olcek;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using DevExpress.XtraLayout.Utils;

namespace AkilliKlinik.UI.Forms.Giris;

/// <summary>Rol bazlı giriş ekranı. Başarılı girişte DialogResult.OK döner; hangi panelin açılacağına Program.cs karar verir.</summary>
public class FrmGiris : XtraForm
{
    /// <summary>Ekran ölçeği %100 değilse form ve içeriği bir kez ölçeklenir (bkz. Olcek).</summary>
    protected override void OnLoad(EventArgs e)
    {
        Olcek.FormuOlcekle(this);
        base.OnLoad(e);
    }

    private readonly AuthManager _auth = new();
    private readonly TextEdit _txtEposta = new();
    private readonly TextEdit _txtSifre = new();
    private readonly CheckEdit _chkGoster = new() { Text = "Şifreyi göster" };
    private readonly SimpleButton _btnGiris = new() { Text = "Giriş Yap" };
    private readonly LabelControl _lblHata = new() { AutoSizeMode = LabelAutoSizeMode.Vertical };
    private readonly HyperlinkLabelControl _lnkKayit = new() { Text = "Hesabınız yok mu? <href>Hasta olarak kayıt olun</href>" };

    public FrmGiris()
    {
        Text = "Akıllı Klinik - Giriş";
        Size = new Size(940, 580);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        IconOptions.SvgImage = Ikon.Svg(Ikon.Saglik);

        Controls.Add(FormAlaniOlustur());
        Controls.Add(BannerOlustur());

        // Sağ üstte açık/koyu tema anahtarı (güneş / ay)
        var anahtar = new Forms.Ortak.TemaAnahtari();
        Controls.Add(anahtar);
        anahtar.Location = new Point(ClientSize.Width - anahtar.Width - 18, 14);
        anahtar.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        anahtar.BringToFront();
        new DevExpress.Utils.ToolTipController().SetToolTip(anahtar, "Açık / koyu tema");

        _txtEposta.Properties.NullValuePrompt = "ornek@klinik.com";
        _txtSifre.Properties.UseSystemPasswordChar = true;
        _txtSifre.Properties.NullValuePrompt = "Şifreniz";
        _chkGoster.CheckedChanged += (_, _) => _txtSifre.Properties.UseSystemPasswordChar = !_chkGoster.Checked;
        Tema.BirincilDugme(_btnGiris);
        _btnGiris.ImageOptions.SvgImage = Ikon.Svg(Ikon.Kullanici);
        _btnGiris.Click += (_, _) => GirisYap();
        _lnkKayit.HyperlinkClick += (_, _) => KayitAc();
        AcceptButton = _btnGiris;

        _lblHata.Appearance.ForeColor = Tema.Tehlike;
        _lblHata.Appearance.Font = Tema.Yazi(9.5f);
        _txtEposta.EditValueChanged += (_, _) => _lblHata.Text = "";
        _txtSifre.EditValueChanged += (_, _) => _lblHata.Text = "";
        Animasyon.BelirerekAc(this, 350);
    }

    private static Control BannerOlustur() => new MarkaPaneli { Dock = DockStyle.Left, Width = 380 };

    private Control FormAlaniOlustur()
    {
        var lc = new LayoutControl { Dock = DockStyle.Fill };
        lc.Root.Padding = new DevExpress.XtraLayout.Utils.Padding(48, 48, 60, 30);
        lc.Root.GroupBordersVisible = false;

        var lblBaslik = new LabelControl { Text = "Hoş geldiniz" };
        lblBaslik.Appearance.Font = Tema.Baslik(20f);
        var lblAlt = new LabelControl { Text = "Devam etmek için hesabınızla giriş yapın." };
        lblAlt.Appearance.ForeColor = Color.Gray;

        var demo = new LabelControl
        {
            Text = "Demo: pelin.yildiz@klinik.com · mehmet.yilmaz@klinik.com · selin.aydin@klinik.com  (şifre: Demo123!)",
            AutoSizeMode = LabelAutoSizeMode.Vertical
        };
        demo.Appearance.ForeColor = Color.Gray;
        demo.Appearance.Font = new Font("Segoe UI", 8.25f);

        Ekle(lc, lblBaslik, null);
        Ekle(lc, lblAlt, null);
        lc.Root.AddItem(new EmptySpaceItem { SizeConstraintsType = SizeConstraintsType.Custom, MinSize = new Size(1, 20), MaxSize = new Size(0, 20) });
        Ekle(lc, _txtEposta, "E-posta");
        Ekle(lc, _txtSifre, "Şifre");
        Ekle(lc, _chkGoster, null);
        Ekle(lc, _lblHata, null);
        var btn = Ekle(lc, _btnGiris, null);
        btn.SizeConstraintsType = SizeConstraintsType.Custom;
        btn.MinSize = new Size(100, 46);
        btn.MaxSize = new Size(0, 46);
        Ekle(lc, _lnkKayit, null);
        lc.Root.AddItem(new EmptySpaceItem());
        Ekle(lc, demo, null);
        return lc;
    }

    private static LayoutControlItem Ekle(LayoutControl lc, Control kontrol, string? etiket)
    {
        var item = lc.Root.AddItem(etiket ?? "", kontrol);
        item.TextVisible = etiket != null;
        item.TextLocation = Locations.Top;
        return item;
    }

    private void GirisYap()
    {
        _btnGiris.Enabled = false;
        Cursor = Cursors.WaitCursor;
        try
        {
            var sonuc = _auth.GirisYap(_txtEposta.Text, _txtSifre.Text);
            if (!sonuc.Basarili)
            {
                _txtSifre.Text = "";
                _lblHata.Text = "⚠  " + sonuc.Mesaj;   // metin değişikliği temizlemesin diye şifre silindikten sonra yazılır
                Animasyon.Salla(this);
                _txtSifre.Focus();
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        }
        finally
        {
            Cursor = Cursors.Default;
            _btnGiris.Enabled = true;
        }
    }

    private void KayitAc()
    {
        using var kayit = new FrmKayit();
        if (kayit.ShowDialog(this) == DialogResult.OK)
        {
            _txtEposta.Text = kayit.KayitliEposta;
            _txtSifre.Focus();
        }
    }
}

/// <summary>Giriş ekranının sol tarafı: marka renginde degrade zemin, logo, slogan ve öne çıkan özellikler.</summary>
internal class MarkaPaneli : Control
{
    private static readonly string[] Ozellikler =
    {
        "Şikâyetinize göre akıllı poliklinik önerisi",
        "Çakışmasız, saniyeler içinde online randevu",
        "SMS ile hatırlatma ve tek dokunuşla onay",
        "Dijital muayene, PDF reçete ve raporlar"
    };

    private readonly System.Windows.Forms.Timer _zamanlayici = new() { Interval = 33 };
    private readonly System.Diagnostics.Stopwatch _saat = System.Diagnostics.Stopwatch.StartNew();
    private double Gecen => _saat.Elapsed.TotalSeconds;

    public MarkaPaneli()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        // Arka plandaki daireler yavaşça süzülür, özellik maddeleri sırayla kayarak belirir
        _zamanlayici.Tick += (_, _) => Invalidate();
        _zamanlayici.Start();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _zamanlayici.Stop(); _zamanlayici.Dispose(); }
        base.Dispose(disposing);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using (var zemin = new System.Drawing.Drawing2D.LinearGradientBrush(ClientRectangle, Tema.Ana, Tema.Mor, 60f))
        {
            // Turkuazdan laciverte, oradan mora akan marka degradesi
            zemin.InterpolationColors = new System.Drawing.Drawing2D.ColorBlend
            {
                Colors = new[] { Tema.Ana, Tema.AnaKoyu, Tema.Lacivert, Tema.Mor },
                Positions = new[] { 0f, 0.4f, 0.75f, 1f }
            };
            g.FillRectangle(zemin, ClientRectangle);
        }

        // Dekoratif yarı saydam daireler
        double t = Gecen;
        using (var daire = new SolidBrush(Color.FromArgb(22, Color.White)))
        using (var kucuk = new SolidBrush(Color.FromArgb(14, Color.White)))
        {
            g.FillEllipse(daire, Width - S(160f) + (float)(Math.Sin(t * 0.6) * 18), -S(80f) + (float)(Math.Cos(t * 0.5) * 14), S(260f), S(260f));
            g.FillEllipse(daire, -S(90f) + (float)(Math.Cos(t * 0.45) * 16), Height - S(170f) + (float)(Math.Sin(t * 0.55) * 12), S(240f), S(240f));
            g.FillEllipse(kucuk, Width - S(120f) + (float)(Math.Sin(t * 0.9 + 1) * 22), Height / 2f + (float)(Math.Cos(t * 0.7) * 30), S(90f), S(90f));
            // Kalp atışı çizgisi (EKG) alttan akar
            using var ekg = new Pen(Color.FromArgb(55, Color.White), 2f);
            var noktalar = new List<PointF>();
            float taban = Height - S(90f), kayma = (float)(t * 60 % 160);
            for (float x = -160; x < Width + 160; x += 160)
            {
                float b = x + kayma;
                noktalar.AddRange(new[] { new PointF(b, taban), new PointF(b + 60, taban), new PointF(b + 70, taban - 8), new PointF(b + 80, taban + 6),
                    new PointF(b + 88, taban - 34), new PointF(b + 96, taban + 16), new PointF(b + 104, taban), new PointF(b + 160, taban) });
            }
            g.DrawLines(ekg, noktalar.ToArray());
        }

        // Logo: beyaz daire içinde marka renginde sağlık artısı ve küçük bir nabız çizgisi (ikon kütüphanesine bağlı değil)
        var logo = new RectangleF(S(40f), S(56f), S(72f), S(72f));
        g.FillEllipse(Brushes.White, logo);
        float m = logo.Width, kol = m * 0.17f, uzun = m * 0.52f;
        float cx = logo.X + m / 2, cy = logo.Y + m / 2;
        using (var arti = new SolidBrush(Tema.Ana))
        using (var dikey = Kart.Yuvarlak(Rectangle.Round(new RectangleF(cx - kol / 2, cy - uzun / 2, kol, uzun)), (int)(kol / 3)))
        using (var yatay = Kart.Yuvarlak(Rectangle.Round(new RectangleF(cx - uzun / 2, cy - kol / 2, uzun, kol)), (int)(kol / 3)))
        {
            g.FillPath(arti, dikey);
            g.FillPath(arti, yatay);
        }
        using (var nabiz = new Pen(Color.White, Math.Max(1.5f, m * 0.035f)) { LineJoin = System.Drawing.Drawing2D.LineJoin.Round })
            g.DrawLines(nabiz, new[]
            {
                new PointF(cx - uzun / 2 + kol * 0.2f, cy), new PointF(cx - kol * 0.6f, cy), new PointF(cx - kol * 0.25f, cy - kol * 0.35f),
                new PointF(cx + kol * 0.05f, cy + kol * 0.35f), new PointF(cx + kol * 0.35f, cy), new PointF(cx + uzun / 2 - kol * 0.2f, cy)
            });

        var duz = TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding;
        using (var f = Tema.Baslik(24f))
            TextRenderer.DrawText(g, "Akıllı Klinik", f, new Rectangle(S(40), S(148), Width - S(70), f.Height + S(6)), Color.White, duz);
        using (var f = Tema.Yazi(12f))
            TextRenderer.DrawText(g, "Yönetim Sistemi", f, new Rectangle(S(42), S(192), Width - S(70), f.Height + S(4)), Color.FromArgb(210, 240, 242), duz);

        int y = S(250);
        using (var f = Tema.Yazi(10.5f))
        using (var tik = Tema.Baslik(11f))
        using (var tikZemin = new SolidBrush(Color.FromArgb(50, Color.White)))
            for (int i = 0; i < Ozellikler.Length; i++)
            {
                // Her madde 0.35 sn arayla 0.5 sn içinde soldan kayarak belirir
                double p = Math.Clamp((t - 0.3 - i * 0.35) / 0.5, 0, 1);
                p = Animasyon.YumusakCikis(p);
                int a = (int)(255 * p);
                float dx = (float)((1 - p) * -S(24f));
                using var tikFirca = new SolidBrush(Color.FromArgb((int)(50 * p), Color.White));
                using var yaziFirca = new SolidBrush(Color.FromArgb(a, Color.White));
                g.FillEllipse(tikFirca, S(40f) + dx, y, S(24f), S(24f));
                g.DrawString("✓", tik, yaziFirca, new RectangleF(S(40f) + dx, y, S(24f), S(24f)), new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
                g.DrawString(Ozellikler[i], f, yaziFirca, new RectangleF(S(76f) + dx, y + S(2f), Width - S(100f), S(40f)));
                y += S(44);
            }

        using (var f = Tema.Yazi(8.5f))
            TextRenderer.DrawText(g, $"Dönem Projesi · {DateTime.Today:yyyy}", f, new Rectangle(S(40), Height - S(44), Width - S(60), f.Height + S(4)), Color.FromArgb(190, 230, 233), duz);
    }
}
