using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.BLL.YapayZeka;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.UI.Helpers;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

using static AkilliKlinik.UI.Helpers.Olcek;

namespace AkilliKlinik.UI.Forms.Yonetici;

/// <summary>
/// Duyurular: solda tüm duyurular (yayında olanlar renkli), sağda düzenleyici ve canlı önizleme.
/// Duyurular hedef role göre kullanıcıların ana sayfasında görünür.
/// </summary>
public class UcDuyurular : UcTemel
{
    private static readonly string[] Hedefler = { "Herkes", "Hastalar", "Doktorlar", "Yöneticiler", "Asistanlar" };
    private static readonly string[] Onemler = { "Bilgi", "Önemli", "Acil" };

    private readonly DuyuruManager _m = new();
    private readonly XtraScrollableControl _liste = new() { Dock = DockStyle.Fill };
    private readonly TextEdit _baslik = new();
    private readonly MemoEdit _icerik = new();
    private readonly ComboBoxEdit _hedef = new(), _onem = new();
    private readonly DateEdit _bas = new(), _bit = new();
    private readonly CheckEdit _aktif = new() { Text = "Yayında (pasif yaparsanız kimse görmez)", Checked = true };
    private readonly DuyuruKarti _onizleme = new() { Dock = DockStyle.Fill };
    private readonly LabelControl _duzenBaslik = NotYardimci.Baslik("Yeni duyuru", 12f);
    private List<DuyuruDto> _duyurular = new();
    private DuyuruDto? _secili;
    private readonly Asistan _asistan = new();
    private bool _taslakSuruyor;

    public UcDuyurular()
    {
        Dugme("Yeni duyuru", Ikon.Ekle, Yeni);
        Tema.BirincilDugme(Dugme("Kaydet", Ikon.Kaydet, Kaydet));
        Dugme("Sil", Ikon.Sil, Sil);
        SimpleButton? taslak = null;
        taslak = Dugme("✨ Yapay zekâ ile taslak yaz", Ikon.YapayZeka, () => TaslakYaz(taslak!));
        YapayZekaPaneli.MorDugme(taslak);
        taslak.ToolTip = "Konuyu birkaç kelimeyle yazın; başlık ve metni sizin için taslak olarak hazırlar. Kaydetmeden önce düzenleyebilirsiniz.";

        var govde = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent, Padding = new Padding(2, 4, 2, 2) };
        govde.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 380));
        govde.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        govde.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var listeKart = new Kart { Dock = DockStyle.Fill, UstVurgu = true, VurguRengi = Tema.Pembe, Padding = new Padding(14, 16, 14, 12), Margin = new Padding(0, 0, 10, 0) };
        var lb = NotYardimci.Baslik("Duyurular");
        lb.Dock = DockStyle.Top;
        lb.AutoSizeMode = LabelAutoSizeMode.Vertical;
        lb.Padding = new Padding(2, 0, 0, 8);
        listeKart.Controls.Add(_liste);
        listeKart.Controls.Add(lb);
        govde.Controls.Add(listeKart, 0, 0);
        govde.Controls.Add(Duzenleyici(), 1, 0);
        IcerikEkle(govde);
    }

    private Control Duzenleyici()
    {
        var kart = new Kart { Dock = DockStyle.Fill, UstVurgu = true, VurguRengi = Tema.Mor, Padding = new Padding(18, 16, 18, 14), Margin = new Padding(0) };
        var form = new TableLayoutPanel { Dock = DockStyle.Top, Height = 330, ColumnCount = 2, RowCount = 6, BackColor = Color.Transparent };
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        form.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        form.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        form.RowStyles.Add(new RowStyle(SizeType.Absolute, 120));
        form.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        form.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        form.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

        _duzenBaslik.Margin = new Padding(0, 4, 0, 0);
        form.Controls.Add(_duzenBaslik, 0, 0);
        form.SetColumnSpan(_duzenBaslik, 2);

        _baslik.Properties.MaxLength = 120;
        _baslik.Properties.NullValuePrompt = "Başlık (ör. Yılbaşı çalışma saatleri)";
        _icerik.Properties.MaxLength = 1000;
        _icerik.Properties.NullValuePrompt = "Duyuru metni";
        _hedef.Properties.Items.AddRange(Hedefler);
        _hedef.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _onem.Properties.Items.AddRange(Onemler);
        _onem.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _bit.Properties.NullText = "Süresiz";
        _bit.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;

        var b = Alan("Başlık", _baslik); form.Controls.Add(b, 0, 1); form.SetColumnSpan(b, 2);
        var i = Alan("Metin", _icerik); form.Controls.Add(i, 0, 2); form.SetColumnSpan(i, 2);
        form.Controls.Add(Alan("Kimler görsün?", _hedef), 0, 3);
        form.Controls.Add(Alan("Önem", _onem), 1, 3);
        form.Controls.Add(Alan("Yayın başlangıcı", _bas), 0, 4);
        form.Controls.Add(Alan("Yayın bitişi", _bit), 1, 4);
        form.Controls.Add(_aktif, 0, 5);
        form.SetColumnSpan(_aktif, 2);

        foreach (var e in new BaseEdit[] { _baslik, _icerik, _hedef, _onem, _bas, _bit, _aktif })
            e.EditValueChanged += (_, _) => OnizlemeGuncelle();

        var on = NotYardimci.Baslik("Önizleme: kullanıcıların ana sayfasında böyle görünür", 10f);
        on.Dock = DockStyle.Top;
        on.AutoSizeMode = LabelAutoSizeMode.Vertical;
        on.Padding = new Padding(0, 12, 0, 6);
        on.Appearance.ForeColor = Tema.SoluMetin;
        var onKap = new Panel { Dock = DockStyle.Top, Height = 110, BackColor = Color.Transparent };
        onKap.Controls.Add(_onizleme);

        kart.Controls.Add(onKap);
        kart.Controls.Add(on);
        kart.Controls.Add(form);
        return kart;
    }

    /// <summary>Konu girilir, taslak arka planda hazırlanır ve başlık/metin alanlarına yazılır (kaydetmez).</summary>
    private async void TaslakYaz(SimpleButton dugme)
    {
        if (_taslakSuruyor) return;
        var varsayilan = !string.IsNullOrWhiteSpace(_icerik.Text) ? _icerik.Text.Trim() : (_baslik.Text ?? "").Trim();
        var konu = XtraInputBox.Show("Duyurunun konusu veya notlarınız (ör. \"31 Aralık'ta poliklinikler 13:00'e kadar açık\"):",
            "✨ Yapay zekâ ile duyuru taslağı", varsayilan);
        if (string.IsNullOrWhiteSpace(konu)) return;
        string hedef = _hedef.Text, onem = _onem.Text;

        _taslakSuruyor = true;
        var eski = dugme.Text;
        dugme.Text = "Taslak hazırlanıyor...";
        dugme.Enabled = false;
        DuyuruTaslagi t;
        try
        {
            t = await Task.Run(() => _asistan.DuyuruYaz(konu, hedef, onem));
        }
        catch (Exception ex)
        {
            HataKaydi.Yaz(ex, "DuyuruTaslagi");
            if (!IsDisposed) Mesaj.Uyari("Taslak hazırlanamadı: " + ex.Message, "Yapay zekâ");
            return;
        }
        finally
        {
            _taslakSuruyor = false;
            if (!dugme.IsDisposed) { dugme.Text = eski; dugme.Enabled = true; }
        }
        if (IsDisposed) return;
        if (string.IsNullOrWhiteSpace(t.Baslik)) { Mesaj.Uyari(t.Not ?? "Taslak hazırlanamadı.", "Yapay zekâ"); return; }

        _baslik.Text = t.Baslik;
        _icerik.Text = t.Metin.Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
        if (FindForm() is Form f)
            Animasyon.Bildirim(f, "Duyuru taslağı hazır", t.YapayZekaIle ? "Gemini taslağı yazdı. Kontrol edip Kaydet'e basın." : (t.Not ?? "Şablonla hazırlandı."), Ikon.YapayZeka);
    }

    private static Control Alan(string etiket, Control editor)
    {
        var p = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Margin = new Padding(0, 0, 10, 4) };
        var l = new LabelControl { Text = etiket, Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.Vertical, Padding = new Padding(0, 0, 0, 3) };
        l.Appearance.ForeColor = Tema.SoluMetin;
        editor.Dock = DockStyle.Fill;
        p.Controls.Add(editor);
        p.Controls.Add(l);
        return p;
    }

    public override void Yenile()
    {
        var s = _m.Listele();
        if (!s.Basarili) { Mesaj.Uyari(s.Mesaj); return; }
        _duyurular = s.Veri!;
        ListeyiCiz();
        if (_secili != null && _duyurular.FirstOrDefault(x => x.DuyuruId == _secili.DuyuruId) is { } secilen) Goster(secilen);
        else Yeni();
    }

    private void ListeyiCiz()
    {
        var satirlar = new List<Control>();
        foreach (var d in _duyurular)
        {
            var renk = !d.YayindaMi ? Tema.SoluMetin : d.Onem switch { 2 => Tema.Tehlike, 1 => Tema.Turuncu, _ => Tema.Mavi };
            var alt = $"{d.Hedef} · {d.BaslangicTarihi:d MMM}" + (d.BitisTarihi is DateTime b ? $" – {b:d MMM}" : " – süresiz");
            var satir = new KisiSatiri(d.Baslik, alt, renk, d.YayindaMi ? d.OnemMetni : (d.AktifMi ? "Zamanı dışında" : "Pasif"),
                simge: d.Onem == 2 ? "!" : d.Onem == 1 ? "★" : "i") { Secili = d.DuyuruId == _secili?.DuyuruId };
            satir.Click += (_, _) => { Goster(d); ListeyiCiz(); };
            satirlar.Add(satir);
        }
        NotYardimci.Doldur(_liste, satirlar, NotYardimci.BosDurum("Henüz duyuru yok.<br>Sağdaki formu doldurup Kaydet'e basın."));
    }

    private void Yeni()
    {
        _secili = null;
        _duzenBaslik.Text = "Yeni duyuru";
        _baslik.Text = "";
        _icerik.Text = "";
        _hedef.SelectedIndex = 0;
        _onem.SelectedIndex = 0;
        _bas.DateTime = DateTime.Today;
        _bit.EditValue = null;
        _aktif.Checked = true;
        ListeyiCiz();
        OnizlemeGuncelle();
        _baslik.Focus();
    }

    private void Goster(DuyuruDto d)
    {
        _secili = d;
        _duzenBaslik.Text = "Duyuruyu düzenle";
        _baslik.Text = d.Baslik;
        _icerik.Text = d.Icerik;
        _hedef.SelectedIndex = d.HedefRolId ?? 0;
        _onem.SelectedIndex = d.Onem;
        _bas.DateTime = d.BaslangicTarihi;
        _bit.EditValue = d.BitisTarihi;
        _aktif.Checked = d.AktifMi;
        OnizlemeGuncelle();
    }

    private DuyuruDto FormdanOku() => new()
    {
        DuyuruId = _secili?.DuyuruId ?? 0,
        Baslik = _baslik.Text,
        Icerik = _icerik.Text,
        HedefRolId = _hedef.SelectedIndex <= 0 ? null : (byte)_hedef.SelectedIndex,
        Onem = (byte)Math.Max(0, _onem.SelectedIndex),
        BaslangicTarihi = _bas.DateTime == DateTime.MinValue ? DateTime.Today : _bas.DateTime,
        BitisTarihi = _bit.EditValue is DateTime b ? b : null,
        AktifMi = _aktif.Checked,
        OlusturanKullaniciId = _secili?.OlusturanKullaniciId ?? 0
    };

    private void OnizlemeGuncelle()
    {
        var d = FormdanOku();
        if (string.IsNullOrWhiteSpace(d.Baslik)) d.Baslik = "Başlık";
        if (string.IsNullOrWhiteSpace(d.Icerik)) d.Icerik = "Duyuru metni burada görünecek.";
        _onizleme.Ayarla(d);
    }

    private void Kaydet()
    {
        var s = _m.Kaydet(FormdanOku());
        if (!Mesaj.Sonuc(s)) return;
        _secili = new DuyuruDto { DuyuruId = s.Veri };
        Yenile();
    }

    private void Sil()
    {
        if (_secili == null || _secili.DuyuruId == 0) return;
        if (!Mesaj.Onay($"\"{_secili.Baslik}\" duyurusu silinsin mi?")) return;
        if (Mesaj.Sonuc(_m.Sil(_secili.DuyuruId), basariMesajiGoster: false)) { _secili = null; Yenile(); }
    }
}

/// <summary>Ana sayfadaki duyuru kartı: önem rengine göre sol şerit ve megafon simgesi, başlık, metin ve tarih.</summary>
public sealed class DuyuruKarti : Control
{
    private DuyuruDto _d = new();

    public DuyuruKarti()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        Height = 96;
    }

    public void Ayarla(DuyuruDto d) { _d = d; Invalidate(); }

    public static Color Renk(byte onem) => onem switch { 2 => Tema.Tehlike, 1 => Tema.Turuncu, _ => Tema.Mavi };

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var renk = Renk(_d.Onem);
        var r = new Rectangle(0, 0, Width - 1, Height - S(8));
        using (var yol = Kart.Yuvarlak(r, 12))
        {
            using var b = new SolidBrush(Color.FromArgb(Tema.KoyuMu ? 50 : 18, renk));
            g.FillPath(b, yol);
            using var p = new Pen(Color.FromArgb(Tema.KoyuMu ? 110 : 70, renk));
            g.DrawPath(p, yol);
        }
        using (var serit = new SolidBrush(renk)) g.FillRectangle(serit, r.X + 1, r.Y + 14, 4, r.Height - 28);

        // Megafon simgesi (çizgi)
        var m = new Rectangle(S(18), r.Y + S(16), S(30), S(30));
        using (var daire = new SolidBrush(Color.FromArgb(Tema.KoyuMu ? 80 : 40, renk))) g.FillEllipse(daire, m);
        using (var kalem = new Pen(renk, 1.8f) { LineJoin = System.Drawing.Drawing2D.LineJoin.Round })
        {
            var cx = m.X + 8; var cy = m.Y + 15;
            g.DrawPolygon(kalem, new[] { new PointF(cx, cy - 3), new PointF(cx + 4, cy - 3), new PointF(cx + 12, cy - 8), new PointF(cx + 12, cy + 8), new PointF(cx + 4, cy + 3), new PointF(cx, cy + 3) });
            g.DrawLine(kalem, cx + 3, cy + 3, cx + 5, cy + 8);
        }

        using var fb = Tema.Baslik(10.5f);
        var etiket = _d.OnemMetni.ToUpper(new System.Globalization.CultureInfo("tr-TR"));
        using var fe = Tema.Baslik(7.5f);
        int ew = TextRenderer.MeasureText(etiket, fe).Width + 12;
        var er = new Rectangle(S(60), r.Y + S(13), ew, S(18));
        using (var ey = Kart.Yuvarlak(er, 9))
        using (var eb = new SolidBrush(renk))
            g.FillPath(eb, ey);
        TextRenderer.DrawText(g, etiket, fe, er, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, _d.Baslik, fb, new Rectangle(S(60) + ew + S(8), r.Y + S(12), Width - ew - S(190), S(22)), Tema.Metin, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        using var ft = Tema.Yazi(8.5f);
        TextRenderer.DrawText(g, _d.BitisTarihi is DateTime bitis ? $"{bitis:d MMMM}'e kadar" : _d.BaslangicTarihi.ToString("d MMMM"), ft,
            new Rectangle(Width - S(130), r.Y + S(14), S(116), S(18)), Tema.SoluMetin, TextFormatFlags.Right | TextFormatFlags.NoPadding);
        using var fi = Tema.Yazi(9.5f);
        TextRenderer.DrawText(g, _d.Icerik, fi, new Rectangle(S(60), r.Y + S(38), Width - S(76), r.Height - S(44)), Tema.Metin,
            TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
    }
}
