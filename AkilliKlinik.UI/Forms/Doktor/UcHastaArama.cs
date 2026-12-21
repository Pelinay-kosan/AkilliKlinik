using System.Globalization;
using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.BLL.YapayZeka;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.Entities.Enums;
using AkilliKlinik.UI.Forms.Hasta;
using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.UI.Helpers;
using DevExpress.XtraEditors;

namespace AkilliKlinik.UI.Forms.Doktor;

/// <summary>
/// Hasta arama ve hasta kartı: ad, T.C. veya telefonla ara; solda sonuçlar, sağda hastanın kartı
/// (kimlik, kronik hastalık ve alerjiler, tüm muayeneleri ve randevuları).
/// </summary>
public class UcHastaArama : UcTemel
{
    private readonly DoktorAracManager _m = new();
    private readonly TextEdit _ara = new();
    private readonly XtraScrollableControl _liste = new() { Dock = DockStyle.Fill };
    private readonly LabelControl _listeOzet = new() { Dock = DockStyle.Bottom, AutoSizeMode = LabelAutoSizeMode.None, Height = 28 };
    private readonly System.Windows.Forms.Timer _gecikme = new() { Interval = 300 };

    private readonly ProfilBasligi _profil = new() { Dock = DockStyle.Top };
    private readonly FlowLayoutPanel _saglik = new() { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, BackColor = Color.Transparent, Padding = new Padding(0, 6, 0, 6) };
    private readonly XtraScrollableControl _gecmis = new() { Dock = DockStyle.Fill };
    private readonly XtraScrollableControl _randevular = new() { Dock = DockStyle.Fill };
    private readonly Control _kart;
    private readonly LabelControl _bos = NotYardimci.BosDurum("<b>Hasta arayın</b><br><br>Adını, T.C. kimlik numarasının başını veya telefonunu yazın.");

    private List<HastaListeDto> _sonuclar = new();
    private int? _seciliId;
    private readonly Asistan _asistan = new();
    private HastaKartiVerisi? _kartVerisi;
    private YapayZekaPaneli _ozet = null!;
    private const string OzetBos = "Hastanın alerjileri, kronik hastalıkları ve muayene geçmişinin kısa özeti için \"Geçmişi özetle\"ye basın.";

    public UcHastaArama()
    {
        Dugme("Yenile", Ikon.Yenile, Yenile);

        var govde = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent, Padding = new Padding(2, 4, 2, 2) };
        govde.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 330));
        govde.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        govde.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        govde.Controls.Add(AramaKarti(), 0, 0);
        _kart = KartAlani();
        var sag = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Margin = new Padding(0) };
        _bos.Dock = DockStyle.Fill;
        sag.Controls.Add(_kart);
        sag.Controls.Add(_bos);
        _kart.Visible = false;
        govde.Controls.Add(sag, 1, 0);
        IcerikEkle(govde);

        _gecikme.Tick += (_, _) => { _gecikme.Stop(); Ara(); };
    }

    private Control AramaKarti()
    {
        var kart = new Kart { Dock = DockStyle.Fill, UstVurgu = true, VurguRengi = Tema.Lacivert, Padding = new Padding(14, 16, 14, 12), Margin = new Padding(0, 0, 10, 0) };
        var ust = new Panel { Dock = DockStyle.Top, Height = 78, BackColor = Color.Transparent };
        var baslik = NotYardimci.Baslik("Hasta ara");
        baslik.Location = new Point(2, 0);
        _ara.Location = new Point(0, 34);
        _ara.Properties.NullValuePrompt = "Ad, T.C. veya telefon...";
        _ara.Properties.ContextImageOptions.SvgImage = Ikon.Svg(Ikon.Arama);
        _ara.Properties.ContextImageOptions.SvgImageSize = new Size(16, 16);
        _ara.EditValueChanged += (_, _) => { _gecikme.Stop(); _gecikme.Start(); };
        _ara.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { _gecikme.Stop(); Ara(); e.SuppressKeyPress = true; } };
        ust.Controls.AddRange(new Control[] { baslik, _ara });
        ust.Resize += (_, _) => _ara.Width = ust.Width - 2;
        _listeOzet.Appearance.ForeColor = Tema.SoluMetin;
        _listeOzet.Appearance.Font = Tema.Yazi(9f);
        _listeOzet.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        kart.Controls.Add(_liste);
        kart.Controls.Add(_listeOzet);
        kart.Controls.Add(ust);
        return kart;
    }

    private Control KartAlani()
    {
        var kap = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        var alt = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent, Padding = new Padding(0, 4, 0, 0) };
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        alt.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var gecmisKart = new Kart { Dock = DockStyle.Fill, UstVurgu = true, VurguRengi = Tema.Ana, Padding = new Padding(16, 14, 14, 12), Margin = new Padding(0, 0, 10, 0) };
        var gb = NotYardimci.Baslik("Muayene geçmişi", 11f);
        gb.Dock = DockStyle.Top;
        gb.AutoSizeMode = LabelAutoSizeMode.Vertical;
        gb.Padding = new Padding(0, 0, 0, 6);
        gecmisKart.Controls.Add(_gecmis);
        gecmisKart.Controls.Add(gb);

        var randevuKart = new Kart { Dock = DockStyle.Fill, UstVurgu = true, VurguRengi = Tema.Mavi, Padding = new Padding(16, 14, 14, 12), Margin = new Padding(0) };
        var rb = NotYardimci.Baslik("Randevular", 11f);
        rb.Dock = DockStyle.Top;
        rb.AutoSizeMode = LabelAutoSizeMode.Vertical;
        rb.Padding = new Padding(0, 0, 0, 6);
        randevuKart.Controls.Add(_randevular);
        randevuKart.Controls.Add(rb);
        _ozet = new YapayZekaPaneli("Hasta geçmişi özeti", "Geçmişi özetle", OzetBos)
        {
            Dock = DockStyle.Top,
            Height = 230,
            Is = () =>
            {
                var kv = _kartVerisi;
                if (kv == null) return new AsistanCevabi("Önce bir hasta seçin.", false);
                return _asistan.HastaOzeti(kv.Hasta.Yas, kv.Hasta.Cinsiyet == "K" ? "kadın" : "erkek", kv.KronikHastaliklar, kv.Alerjiler, kv.Gecmis);
            }
        };
        var sagSutun = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Margin = new Padding(0) };
        randevuKart.Margin = new Padding(0, 10, 0, 0);
        sagSutun.Controls.Add(randevuKart);
        sagSutun.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent });
        sagSutun.Controls.Add(_ozet);

        alt.Controls.Add(gecmisKart, 0, 0);
        alt.Controls.Add(sagSutun, 1, 0);
        kap.Controls.Add(alt);
        kap.Controls.Add(_saglik);
        kap.Controls.Add(_profil);
        return kap;
    }

    public override void Yenile()
    {
        Ara();
        if (_seciliId is int id) KartGoster(id);
    }

    private void Ara()
    {
        var s = _m.HastaAra(_ara.Text);
        if (!s.Basarili) { Mesaj.Uyari(s.Mesaj); return; }
        _sonuclar = s.Veri!;
        var satirlar = new List<Control>();
        for (int i = 0; i < _sonuclar.Count; i++)
        {
            var h = _sonuclar[i];
            var satir = new KisiSatiri(h.AdSoyad, $"{h.Yas} yaş · {(h.Cinsiyet == "K" ? "K" : "E")} · {h.TcKimlikNo}", Tema.Vurgu(h.HastaId), h.KanGrubu)
            { Secili = h.HastaId == _seciliId };
            satir.Etiket = h.HastaId;
            satir.Click += (_, _) => HastaSec(h.HastaId);
            satirlar.Add(satir);
        }
        NotYardimci.Doldur(_liste, satirlar, NotYardimci.BosDurum("Aramaya uyan hasta yok."));
        _listeOzet.Text = (_ara.Text ?? "").Trim().Length < 2 ? $"  İlk {_sonuclar.Count} hasta gösteriliyor" : $"  {_sonuclar.Count} sonuç";
    }

    /// <summary>Listeyi yeniden sorgulamadan yalnızca seçimi günceller; sağdaki kart tek seferde çizilir.</summary>
    private void HastaSec(int hastaId)
    {
        if (_seciliId == hastaId) return;
        _seciliId = hastaId;
        foreach (var satir in _liste.Controls.OfType<KisiSatiri>())
        {
            satir.Secili = satir.Etiket is int id && id == hastaId;
            satir.Invalidate();
        }
        using (CizimKilidi.Kilitle(_kart)) KartGoster(hastaId);
    }

    private void KartGoster(int hastaId)
    {
        var s = _m.HastaKarti(hastaId);
        if (!s.Basarili) { Mesaj.Uyari(s.Mesaj); return; }
        var k = s.Veri!;
        var h = k.Hasta;
        if (_kartVerisi?.Hasta.HastaId != h.HastaId) _ozet.Temizle(OzetBos);
        _kartVerisi = k;
        _bos.Visible = false;
        _kart.Visible = true;

        var renk = Tema.Vurgu(h.HastaId);
        var siradaki = k.Randevular.Where(r => r.BaslangicZamani > DateTime.Now && r.DurumId is RandevuDurum.Beklemede or RandevuDurum.SmsGonderildi or RandevuDurum.Onaylandi)
                                   .OrderBy(r => r.BaslangicZamani).FirstOrDefault();
        _profil.Ayarla(h.AdSoyad, $"T.C. {h.TcKimlikNo}  ·  {h.Yas} yaş, {(h.Cinsiyet == "K" ? "kadın" : "erkek")}  ·  {h.Telefon}",
            (renk, Kart.Karistir(renk, Tema.Lacivert, 0.55)),
            h.KanGrubu is { Length: > 0 } kg ? $"Kan grubu {kg}" : "",
            k.BanaGelenSayisi > 0 ? $"Size {k.BanaGelenSayisi} kez geldi" : "İlk kez görüyorsunuz",
            siradaki == null ? "" : $"Sıradaki: {siradaki.BaslangicZamani:d MMM HH:mm}");

        _saglik.SuspendLayout();
        foreach (Control c in _saglik.Controls.Cast<Control>().ToList()) c.Dispose();
        _saglik.Controls.Clear();
        foreach (var x in k.KronikHastaliklar) _saglik.Controls.Add(new EtiketHap(x.Ad, Tema.Mor, x.Aciklama));
        foreach (var x in k.Alerjiler) _saglik.Controls.Add(new EtiketHap("⚠ " + x.Ad, Tema.Tehlike, x.Aciklama));
        if (_saglik.Controls.Count == 0) _saglik.Controls.Add(new EtiketHap("Kayıtlı kronik hastalık / alerji yok", Tema.Basari));
        _saglik.ResumeLayout();

        var gecmis = new List<Control>();
        for (int i = 0; i < k.Gecmis.Count; i++)
        {
            var m = k.Gecmis[i];
            var satirlar = new List<string>();
            if (!string.IsNullOrWhiteSpace(m.Tanilar)) satirlar.Add("Tanı: " + m.Tanilar);
            if (!string.IsNullOrWhiteSpace(m.Notlar)) satirlar.Add("Not: " + m.Notlar);
            if (m.ReceteNo != null) satirlar.Add($"Reçete {m.ReceteNo} · {m.IlacSayisi} ilaç");
            Color pr;
            try { pr = string.IsNullOrWhiteSpace(m.PoliklinikRenk) ? Tema.Ana : ColorTranslator.FromHtml(m.PoliklinikRenk); } catch { pr = Tema.Ana; }
            gecmis.Add(new NotKarti($"{m.MuayeneTarihi:d MMM yyyy}  ·  {m.Poliklinik}", satirlar.Count == 0 ? "Not girilmemiş." : string.Join("\n", satirlar),
                m.MuayeneTarihi, pr, m.DoktorAdSoyad, sonMu: i == k.Gecmis.Count - 1));
        }
        NotYardimci.Doldur(_gecmis, gecmis, NotYardimci.BosDurum("Tamamlanmış muayenesi yok."));

        var rlar = new List<Control>();
        foreach (var r in k.Randevular.OrderByDescending(r => r.BaslangicZamani).Take(30))
        {
            var satir = new KisiSatiri($"{r.BaslangicZamani:d MMMM yyyy, HH:mm}", $"{r.Poliklinik} · {r.DoktorAdSoyad}", UcRandevularim.DurumRengi(r.DurumId), r.Durum,
                simge: r.BaslangicZamani.ToString("dd"));
            rlar.Add(satir);
        }
        NotYardimci.Doldur(_randevular, rlar, NotYardimci.BosDurum("Randevusu yok."));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _gecikme.Dispose();
        base.Dispose(disposing);
    }
}
