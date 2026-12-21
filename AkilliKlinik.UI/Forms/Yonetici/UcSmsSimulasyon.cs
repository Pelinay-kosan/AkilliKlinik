using System.Drawing.Drawing2D;
using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.BLL.Sms;
using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.Entities.Enums;
using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.UI.Helpers;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

using static AkilliKlinik.UI.Helpers.Olcek;

namespace AkilliKlinik.UI.Forms.Yonetici;

/// <summary>
/// SMS Simülasyon Ekranı. Solda seçilen günün SMS kayıtları, sağda hastanın telefonu.
/// "Hatırlatmaları gönder" o günün bekleyen randevularına SMS atar; telefonda GELİYORUM / İPTAL'e basmak
/// hastanın yanıtını simüle eder: randevu durumu değişir ve doktora anında bildirim düşer.
/// </summary>
public class UcSmsSimulasyon : UcTemel
{
    private readonly SmsManager _sms = new();
    private readonly DateEdit _gun = new() { Width = 150, Margin = new System.Windows.Forms.Padding(0, 2, 8, 0) };
    private readonly GridControl _grid;
    private readonly GridView _gv;
    private readonly TelefonGorunumu _telefon = new() { Dock = DockStyle.Fill };
    private readonly SimpleButton _geliyorum = new() { Text = "GELİYORUM" };
    private readonly SimpleButton _iptal = new() { Text = "İPTAL" };
    private readonly LabelControl _ozet = new() { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.Vertical, Padding = new System.Windows.Forms.Padding(10, 8, 10, 8), AllowHtmlString = true };

    public UcSmsSimulasyon()
    {
        DugmeCubugu.Controls.Add(new LabelControl { Text = "Gün:", Padding = new System.Windows.Forms.Padding(0, 8, 4, 0), AutoSizeMode = LabelAutoSizeMode.Horizontal });
        DugmeCubugu.Controls.Add(_gun);
        _gun.DateTime = DateTime.Today;
        _gun.EditValueChanged += (_, _) => Yenile();
        Tema.BirincilDugme(Dugme("Hatırlatma SMS'lerini şimdi gönder", Ikon.Sms, Gonder));
        Dugme("Yenile", Ikon.Yenile, Yenile);

        _grid = GridYardimci.Olustur(out _gv);
        _gv.FocusedRowChanged += (_, _) => SeciliyiGoster(animasyonlu: true);
        _gv.RowStyle += (_, e) =>
        {
            if (e.RowHandle < 0 || _gv.GetRow(e.RowHandle) is not SmsKaydi s) return;
            if (s.YanitMetni == "Geliyorum") e.Appearance.ForeColor = Tema.Basari;
            else if (s.YanitMetni == "İptal") e.Appearance.ForeColor = Tema.Tehlike;
        };

        // Sağ: telefon ve yanıt düğmeleri
        var sag = new PanelControl { Dock = DockStyle.Right, Width = 380, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        var dugmeler = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 58, ColumnCount = 2, Padding = new System.Windows.Forms.Padding(40, 6, 40, 10), BackColor = Color.Transparent };
        dugmeler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        dugmeler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        foreach (var (d, renk, yanit) in new[] { (_geliyorum, Tema.Basari, SmsYaniti.Geliyorum), (_iptal, Tema.Tehlike, SmsYaniti.Iptal) })
        {
            d.Dock = DockStyle.Fill;
            d.Margin = new System.Windows.Forms.Padding(4);
            d.Appearance.BackColor = renk;
            d.Appearance.ForeColor = Color.White;
            d.Appearance.Font = Tema.Baslik(10.5f);
            d.Appearance.Options.UseBackColor = d.Appearance.Options.UseForeColor = d.Appearance.Options.UseFont = true;
            d.AppearanceDisabled.BackColor = Color.FromArgb(200, 205, 210);
            d.AppearanceDisabled.ForeColor = Color.White;
            d.AppearanceDisabled.Options.UseBackColor = d.AppearanceDisabled.Options.UseForeColor = true;
            d.Click += (_, _) => Yanitla(yanit);
            dugmeler.Controls.Add(d);
        }
        sag.Controls.Add(_telefon);
        sag.Controls.Add(dugmeler);

        var govde = new PanelControl { BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        govde.Controls.Add(_grid);
        govde.Controls.Add(sag);
        govde.Controls.Add(_ozet);
        IcerikEkle(govde);

        // Simülasyon sağlayıcısı her SMS'i bu olayla yayınlar; telefon anında "titreyerek" gösterir
        SimuleSmsGonderici.Ornek.SmsGonderildi += SmsGeldi;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) SimuleSmsGonderici.Ornek.SmsGonderildi -= SmsGeldi;
        base.Dispose(disposing);
    }

    private void SmsGeldi(object? sender, SmsGonderildiEventArgs e)
    {
        if (IsDisposed || !IsHandleCreated) return;
        BeginInvoke(() => _telefon.Titret());
    }

    public override void Yenile()
    {
        var sonuc = _sms.Listele(_gun.DateTime);
        if (!sonuc.Basarili) { Mesaj.Uyari(sonuc.Mesaj); return; }
        var liste = sonuc.Veri!;
        var secili = (_gv.GetFocusedRow() as SmsKaydi)?.SmsId;
        _grid.DataSource = liste;
        GridYardimci.Kolonlar(_gv, (nameof(SmsKaydi.GonderimZamani), "Gönderim"), (nameof(SmsKaydi.HastaAdSoyad), "Hasta"),
            (nameof(SmsKaydi.Telefon), "Telefon"), (nameof(SmsKaydi.DoktorAdSoyad), "Doktor"), (nameof(SmsKaydi.RandevuZamani), "Randevu"),
            (nameof(SmsKaydi.YanitMetni), "Yanıt"), (nameof(SmsKaydi.RandevuDurumu), "Randevu durumu"));
        GridYardimci.TarihBicimi(_gv, nameof(SmsKaydi.GonderimZamani), "HH:mm:ss");
        GridYardimci.TarihBicimi(_gv, nameof(SmsKaydi.RandevuZamani), "dd.MM HH:mm");
        if (secili != null)
        {
            int h = _gv.LocateByValue(nameof(SmsKaydi.SmsId), secili.Value);
            if (h >= 0) _gv.FocusedRowHandle = h;
        }

        int gelen = liste.Count(s => s.YanitMetni == "Geliyorum"), iptal = liste.Count(s => s.YanitMetni == "İptal"), bekleyen = liste.Count(s => s.Durum == "Gonderildi");
        _ozet.Text = $"<b>{_gun.DateTime:dd MMMM yyyy}</b> için <b>{liste.Count}</b> SMS gönderildi:  " +
                     $"<color=46,139,87><b>{gelen}</b> onay</color>  ·  <color=200,50,50><b>{iptal}</b> iptal</color>  ·  <color=230,140,20><b>{bekleyen}</b> yanıt bekliyor</color>" +
                     "<br><color=128,128,128>Listeden bir SMS seçin, sağdaki telefonda hastanın yerine GELİYORUM veya İPTAL'e basın. Doktora anında bildirim gider.</color>";
        SeciliyiGoster(animasyonlu: false);
    }

    private void SeciliyiGoster(bool animasyonlu)
    {
        var s = _gv.GetFocusedRow() as SmsKaydi;
        _telefon.Goster(s, animasyonlu);
        bool acik = s is { Durum: "Gonderildi" } && s.RandevuDurumu is not ("İptal Edildi" or "Tamamlandı" or "Gelmedi");
        _geliyorum.Enabled = _iptal.Enabled = acik;
    }

    private void Gonder()
    {
        var sonuc = _sms.HatirlatmalariGonder(_gun.DateTime);
        if (!sonuc.Basarili) { Mesaj.Uyari(sonuc.Mesaj); return; }
        Yenile();
        if (FindForm() is Form f) Animasyon.Bildirim(f, "SMS gönderimi", sonuc.Mesaj, Ikon.Sms);
        if (sonuc.Veri > 0 && _gv.RowCount > 0) _gv.FocusedRowHandle = 0;
    }

    private void Yanitla(SmsYaniti yanit)
    {
        if (_gv.GetFocusedRow() is not SmsKaydi s) return;
        var sonuc = _sms.YanitIsle(s.SmsId, yanit);
        if (!sonuc.Basarili) { Mesaj.Uyari(sonuc.Mesaj); return; }
        Yenile();
        _telefon.Goster(_gv.GetFocusedRow() as SmsKaydi, animasyonlu: true);
        if (FindForm() is Form f) Animasyon.Bildirim(f, yanit == SmsYaniti.Geliyorum ? "Randevu onaylandı" : "Randevu iptal edildi", sonuc.Mesaj, yanit == SmsYaniti.Geliyorum ? Ikon.Onay : Ikon.Iptal);
    }
}

/// <summary>Akıllı telefon çizimi: SMS ve yanıtı mesaj balonları olarak gösterir; yeni mesajda kayarak belirir.</summary>
internal class TelefonGorunumu : Control
{
    private SmsKaydi? _sms;
    private double _giris = 1;   // 0 → 1 balon belirme animasyonu
    private double _titreme;

    public TelefonGorunumu()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
    }

    public void Goster(SmsKaydi? sms, bool animasyonlu)
    {
        _sms = sms;
        if (!animasyonlu) { _giris = 1; Invalidate(); return; }
        Animasyon.Calistir(450, p => { if (!IsDisposed) { _giris = p; Invalidate(); } });
    }

    public void Titret() => Animasyon.Calistir(500, p => { if (!IsDisposed) { _titreme = p; Invalidate(); } }, () => { _titreme = 0; Invalidate(); });

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int w = Math.Min(S(300), Width - S(40)), h = Math.Min(S(560), Height - S(20));
        int x = (Width - w) / 2 + (int)(Math.Sin(_titreme * Math.PI * 14) * 4 * (1 - _titreme)), y = (Height - h) / 2;

        using (var kasa = Kart.Yuvarlak(new Rectangle(x, y, w, h), 34))
        using (var siyah = new SolidBrush(Color.FromArgb(28, 30, 34)))
            g.FillPath(siyah, kasa);
        var ekran = new Rectangle(x + S(10), y + S(12), w - S(20), h - S(24));
        using (var ekranYol = Kart.Yuvarlak(ekran, 26))
        using (var ekranZemin = new SolidBrush(Color.FromArgb(245, 246, 248)))
            g.FillPath(ekranZemin, ekranYol);
        using (var centik = new SolidBrush(Color.FromArgb(28, 30, 34)))
            g.FillEllipse(centik, x + w / 2 - S(6), y + S(18), S(12), S(12));

        // Üst bilgi çubuğu
        using var kucuk = Tema.Yazi(8.5f);
        using var baslik = Tema.Baslik(10.5f);
        TextRenderer.DrawText(g, DateTime.Now.ToString("HH:mm"), kucuk, new Rectangle(ekran.X + S(18), ekran.Y + S(8), S(60), S(18)), Color.FromArgb(60, 60, 60), TextFormatFlags.Left);
        TextRenderer.DrawText(g, "Akıllı Klinik", baslik, new Rectangle(ekran.X, ekran.Y + S(30), ekran.Width, S(22)), Color.FromArgb(40, 40, 40), TextFormatFlags.HorizontalCenter);
        TextRenderer.DrawText(g, _sms?.Telefon ?? "", kucuk, new Rectangle(ekran.X, ekran.Y + S(52), ekran.Width, S(18)), Color.Gray, TextFormatFlags.HorizontalCenter);
        using (var cizgi = new Pen(Color.FromArgb(225, 228, 232))) g.DrawLine(cizgi, ekran.X + 8, ekran.Y + 76, ekran.Right - 8, ekran.Y + 76);

        if (_sms == null)
        {
            TextRenderer.DrawText(g, "Listeden bir SMS seçin", Tema.Yazi(10f), new Rectangle(ekran.X, ekran.Y + S(200), ekran.Width, S(30)), Color.Gray, TextFormatFlags.HorizontalCenter);
            return;
        }

        int by = ekran.Y + 90;
        using var yazi = Tema.Yazi(9.5f);
        // Gelen mesaj (sol, gri balon)
        by = Balon(g, _sms.MesajMetni, yazi, ekran, by, solda: true, Color.FromArgb(229, 231, 235), Color.FromArgb(30, 30, 30), _giris, _sms.GonderimZamani);
        // Yanıt (sağ, renkli balon)
        if (_sms.YanitMetni != null)
        {
            var renk = _sms.YanitMetni == "Geliyorum" ? Tema.Basari : Tema.Tehlike;
            Balon(g, _sms.YanitMetni.ToUpper(new System.Globalization.CultureInfo("tr-TR")), yazi, ekran, by + 8, solda: false, renk, Color.White, _giris, _sms.YanitZamani);
        }
        else
        {
            TextRenderer.DrawText(g, "Yanıt bekleniyor…", kucuk, new Rectangle(ekran.X, by + S(10), ekran.Width - S(16), S(18)), Color.Gray, TextFormatFlags.Right);
        }
    }

    private static int Balon(Graphics g, string metin, Font f, Rectangle ekran, int y, bool solda, Color zemin, Color yaziRengi, double giris, DateTime? zaman)
    {
        int maxW = ekran.Width - 70;
        var olcu = TextRenderer.MeasureText(g, metin, f, new Size(maxW - 24, 0), TextFormatFlags.WordBreak);
        int bw = olcu.Width + 24, bh = olcu.Height + 18;
        int bx = solda ? ekran.X + 14 : ekran.Right - 14 - bw;
        int kayma = (int)((1 - giris) * 24);
        var r = new Rectangle(bx, y + kayma, bw, bh);
        int alfa = (int)(255 * giris);
        using (var yol = Kart.Yuvarlak(r, 14))
        using (var b = new SolidBrush(Color.FromArgb(alfa, zemin)))
            g.FillPath(b, yol);
        TextRenderer.DrawText(g, metin, f, new Rectangle(r.X + S(12), r.Y + S(9), bw - S(24), bh - S(18)), giris < 0.5 ? zemin : yaziRengi, TextFormatFlags.WordBreak);
        if (zaman != null)
        {
            using var k = Tema.Yazi(7.5f);
            TextRenderer.DrawText(g, zaman.Value.ToString("HH:mm"), k, new Rectangle(r.X, r.Bottom + 2, bw, S(14)), Color.Gray, solda ? TextFormatFlags.Left : TextFormatFlags.Right);
        }
        return r.Bottom + 18;
    }
}
