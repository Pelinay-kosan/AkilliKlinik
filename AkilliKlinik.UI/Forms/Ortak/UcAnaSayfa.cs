using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.BLL.Security;
using AkilliKlinik.Entities.Enums;
using AkilliKlinik.UI.Helpers;
using DevExpress.XtraEditors;

namespace AkilliKlinik.UI.Forms.Ortak;

/// <summary>
/// Her rolün açılış ekranı: selamlama, role özel özet kutucukları ve sık kullanılan ekranlara kısayollar.
/// </summary>
public class UcAnaSayfa : XtraUserControl, IYenilenebilir
{
    // Üstte degrade karşılama şeridi (selam + tarih)
    private readonly Kart _karsilama = new() { Dock = DockStyle.Top, Height = 138, UstVurgu = false, Gradyan = (Tema.Ana, Tema.Mor) };
    private readonly LabelControl _selam = new() { Location = new Point(30, 26), AutoSizeMode = LabelAutoSizeMode.Horizontal, BackColor = Color.Transparent };
    private readonly LabelControl _alt = new() { Location = new Point(33, 74), AutoSizeMode = LabelAutoSizeMode.Horizontal, BackColor = Color.Transparent };
    private readonly Panel _karsilamaAltBosluk = new() { Dock = DockStyle.Top, Height = 14, BackColor = Color.Transparent };
    private readonly Panel _duyurular = new() { Dock = DockStyle.Top, Height = 0, BackColor = Color.Transparent, Padding = new System.Windows.Forms.Padding(2, 0, 2, 6) };
    private readonly FlowLayoutPanel _kutular = new() { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new System.Windows.Forms.Padding(2), BackColor = Color.Transparent };
    private readonly LabelControl _kisayolBaslik = new() { Text = "Hızlı işlemler", Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.Vertical, Padding = new System.Windows.Forms.Padding(10, 18, 10, 8) };
    private readonly FlowLayoutPanel _kisayollar = new() { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new System.Windows.Forms.Padding(6, 0, 0, 0), BackColor = Color.Transparent };
    private readonly LabelControl _ipucu = new() { Text = "  İpucu: Ctrl+K ile istediğiniz ekranı adını yazarak hemen açabilirsiniz.", Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.Vertical, Padding = new System.Windows.Forms.Padding(12, 22, 10, 10) };
    private readonly (string Baslik, string Ikon)[] _kisayolListesi;

    public UcAnaSayfa(params (string Baslik, string Ikon)[] kisayollar)
    {
        _kisayolListesi = kisayollar;
        _selam.Appearance.Font = Tema.Baslik(21f);
        _selam.Appearance.ForeColor = Color.White;
        _alt.Appearance.Font = Tema.Yazi(11f);
        _alt.Appearance.ForeColor = Color.FromArgb(225, 240, 245);
        _karsilama.Controls.Add(_selam);
        _karsilama.Controls.Add(_alt);
        _kisayolBaslik.Appearance.Font = Tema.Baslik(12f);

        var kaydirma = new XtraScrollableControl { Dock = DockStyle.Fill };
        // Dock=Top kontrolleri ters sırayla eklenir
        kaydirma.Controls.Add(_ipucu);
        kaydirma.Controls.Add(_kisayollar);
        kaydirma.Controls.Add(_kisayolBaslik);
        kaydirma.Controls.Add(_kutular);
        kaydirma.Controls.Add(_duyurular);
        kaydirma.Controls.Add(_karsilamaAltBosluk);
        kaydirma.Controls.Add(_karsilama);
        Controls.Add(kaydirma);

        foreach (var (baslik, ikon) in kisayollar)
            _kisayollar.Controls.Add(KisayolOlustur(baslik, ikon, _kisayollar.Controls.Count));

        _ipucu.Appearance.Font = Tema.Yazi(9.5f);
        _ipucu.Appearance.ForeColor = Tema.SoluMetin;
        _ipucu.ImageOptions.SvgImage = Ikon.Svg(Ikon.Arama);
        _ipucu.ImageOptions.SvgImageSize = new Size(16, 16);
        _ipucu.ImageAlignToText = ImageAlignToText.LeftCenter;
    }

    private Kart KisayolOlustur(string baslik, string ikon, int sira)
    {
        // Her kısayol paletten kendi rengini alır: üstte renk şeridi + renkli ikon dairesi
        var renk = Tema.Vurgu(sira);
        var kart = new Kart { Size = new Size(340, 100), UstVurgu = true, VurguRengi = renk };
        kart.Tiklaninca = () => (FindForm() as FrmPanelTemel)?.Git(baslik);
        var simge = new IkonDairesi { Location = new Point(18, 26), Size = new Size(48, 48), Renk = renk, Ikon = ikon };
        var lblBaslik = new LabelControl { Text = baslik, Location = new Point(80, 24), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(240, 24) };
        lblBaslik.Appearance.Font = Tema.Baslik(11f);
        lblBaslik.Appearance.ForeColor = Tema.Metin;
        var lblAciklama = new LabelControl { Text = EkranRehberi.Aciklama(baslik), Location = new Point(80, 50), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(240, 38) };
        lblAciklama.Appearance.Font = Tema.Yazi(9f);
        lblAciklama.Appearance.ForeColor = Tema.SoluMetin;
        lblAciklama.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        kart.Controls.AddRange(new Control[] { simge, lblBaslik, lblAciklama });
        return kart;
    }

    public void Yenile()
    {
        var saat = DateTime.Now.Hour;
        var selam = saat < 12 ? "Günaydın" : saat < 18 ? "İyi günler" : "İyi akşamlar";
        var ad = Oturum.Kullanici?.Ad ?? "";
        _selam.Text = Oturum.Rol == Rol.Doktor ? $"{selam}, Dr. {ad}" : $"{selam}, {ad}";
        _alt.Text = $"{DateTime.Now:d MMMM yyyy, dddd}  ·  {AltMesaj()}";

        DuyurulariGoster();

        foreach (Control c in _kutular.Controls.Cast<Control>().ToList()) c.Dispose();
        _kutular.Controls.Clear();
        try
        {
            int i = 0;
            foreach (var k in Kutular()) _kutular.Controls.Add(KutuOlustur(k, i++));
        }
        catch (Exception ex)
        {
            _kutular.Controls.Add(KutuOlustur(("Özet yüklenemedi", "-", ex.Message, Tema.Tehlike, Ikon.Iptal, null), 0));
        }
    }

    /// <summary>Kullanıcının rolüne yönelik yayındaki duyurular (en fazla 3), acil olanlar üstte.</summary>
    private void DuyurulariGoster()
    {
        foreach (Control c in _duyurular.Controls.Cast<Control>().ToList()) c.Dispose();
        _duyurular.Controls.Clear();
        var liste = new DuyuruManager().Yayindakiler().OrderByDescending(d => d.Onem).ThenByDescending(d => d.BaslangicTarihi).Take(3).ToList();
        for (int i = liste.Count - 1; i >= 0; i--)
        {
            var k = new AkilliKlinik.UI.Forms.Yonetici.DuyuruKarti { Dock = DockStyle.Top };
            k.Ayarla(liste[i]);
            _duyurular.Controls.Add(k);
        }
        _duyurular.Height = liste.Count == 0 ? 0 : liste.Count * 96 + 6;
    }

    private static string AltMesaj() => Oturum.Rol switch
    {
        Rol.Hasta => "Sağlığınız için bugün ne yapmak istersiniz?",
        Rol.Doktor => "Bugünkü hastalarınız ve takviminiz aşağıda.",
        Rol.Stajyer => "Bugün hangi vakayı çalışmak istersin?",
        _ => "Kliniğin bugünkü durumu bir bakışta."
    };

    /// <summary>Özet kutucuğu: her biri farklı degrade renkte, beyaz yazılı; tehlike durumları kırmızı degradeyle.</summary>
    private Kart KutuOlustur((string Baslik, string Deger, string Alt, Color Renk, string Ikon, string? Hedef) k, int sira)
    {
        var gradyan = k.Renk == Tema.Tehlike
            ? (Color.FromArgb(192, 40, 50), Color.FromArgb(240, 98, 90))
            : Tema.Gradyanlar[sira % Tema.Gradyanlar.Length];
        var kart = new Kart { Size = new Size(270, 148), UstVurgu = false, VurguRengi = gradyan.Item1, Gradyan = gradyan };
        if (k.Hedef != null) kart.Tiklaninca = () => (FindForm() as FrmPanelTemel)?.Git(k.Hedef);
        var ikon = new IkonDairesi { Location = new Point(18, 16), Size = new Size(38, 38), Renk = Color.White, Ikon = k.Ikon };
        var baslik = new LabelControl { Text = k.Baslik, Location = new Point(64, 25), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(190, 22), BackColor = Color.Transparent };
        baslik.Appearance.Font = Tema.Baslik(10f);
        baslik.Appearance.ForeColor = Color.FromArgb(240, 248, 252);
        var deger = new LabelControl { Location = new Point(18, 58), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(236, 42), BackColor = Color.Transparent };
        deger.Appearance.Font = Tema.Baslik(k.Deger.Length > 12 ? 14f : 24f);
        deger.Appearance.ForeColor = Color.White;
        deger.Appearance.TextOptions.Trimming = DevExpress.Utils.Trimming.EllipsisCharacter;
        var alt = new LabelControl { Text = k.Alt, Location = new Point(18, 102), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(236, 34), BackColor = Color.Transparent };
        alt.Appearance.Font = Tema.Yazi(9f);
        alt.Appearance.ForeColor = Color.FromArgb(228, 240, 246);
        alt.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        alt.Appearance.TextOptions.Trimming = DevExpress.Utils.Trimming.EllipsisCharacter;
        kart.Controls.AddRange(new Control[] { ikon, baslik, deger, alt });
        Animasyon.Say(deger, k.Deger);
        return kart;
    }

    private static string UcStajyerlerimKisa(string okul) => okul.Replace("Üniversitesi", "Ü.").Replace("Fakültesi", "").Trim();

    /// <summary>Oturumdaki role göre özet kutucukları.</summary>
    private static List<(string, string, string, Color, string, string?)> Kutular()
    {
        var liste = new List<(string, string, string, Color, string, string?)>();
        switch (Oturum.Rol)
        {
            case Rol.Hasta:
            {
                var r = new RandevuManager().Randevularim().Veri ?? new();
                var aktif = new[] { RandevuDurum.Beklemede, RandevuDurum.SmsGonderildi, RandevuDurum.Onaylandi };
                var yaklasan = r.Where(x => x.BaslangicZamani >= DateTime.Now && aktif.Contains(x.DurumId)).OrderBy(x => x.BaslangicZamani).ToList();
                var siradaki = yaklasan.FirstOrDefault();
                liste.Add(("Sıradaki randevum", siradaki == null ? "Yok" : siradaki.BaslangicZamani.ToString("dd MMM, HH:mm"),
                    siradaki == null ? "Şikâyetinizi yazarak hemen randevu alabilirsiniz." : $"{siradaki.Poliklinik} · {siradaki.DoktorAdSoyad}", Tema.Ana, Ikon.Randevu, "Randevularım"));
                liste.Add(("Yaklaşan randevular", yaklasan.Count.ToString(), "Onay bekleyen ve onaylanan", Color.SteelBlue, Ikon.Takvim, "Randevularım"));
                liste.Add(("Tamamlanan muayeneler", r.Count(x => x.DurumId == RandevuDurum.Tamamlandi).ToString(), "Tüm zamanlar", Tema.Basari, Ikon.Saglik, "Randevularım"));
                var saglik = Oturum.HastaId is int hid ? new YonetimManager().SaglikBilgileri(hid) : new();
                liste.Add(("Sağlık kayıtlarım", saglik.Count.ToString(),
                    saglik.Count(x => x.Tur == "Alerji") is var a and > 0 ? $"{a} alerji kaydı var" : "Kronik hastalık ve alerji", Tema.Uyari, Ikon.Liste, "Sağlık bilgilerim"));
                break;
            }
            case Rol.Doktor:
            {
                var r = new RandevuManager().DoktorTakvimi(DateTime.Today, DateTime.Today.AddDays(1)).Veri ?? new();
                r = r.Where(x => x.DurumId != RandevuDurum.IptalEdildi).ToList();
                var bekleyen = r.Where(x => x.DurumId is RandevuDurum.Beklemede or RandevuDurum.SmsGonderildi or RandevuDurum.Onaylandi).OrderBy(x => x.BaslangicZamani).ToList();
                var siradaki = bekleyen.FirstOrDefault(x => x.BitisZamani >= DateTime.Now);
                liste.Add(("Bugünkü randevular", r.Count.ToString(), $"{r.Count(x => x.DurumId == RandevuDurum.Onaylandi)} hasta SMS ile onayladı", Tema.Ana, Ikon.Takvim, "Takvimim"));
                liste.Add(("Sıradaki hasta", siradaki == null ? "Yok" : siradaki.BaslangicZamani.ToString("HH:mm"),
                    siradaki != null ? siradaki.HastaAdSoyad
                        : bekleyen.Count > 0 ? $"{bekleyen.Count} randevunun saati geçti, işaretlenmedi" : "Bugün bekleyen hasta kalmadı.", Color.SteelBlue, Ikon.Kullanici, "Bugünkü hastalarım"));
                liste.Add(("Bekleyen", bekleyen.Count.ToString(), "Henüz muayene edilmedi", Tema.Uyari, Ikon.Liste, "Bugünkü hastalarım"));
                liste.Add(("Tamamlanan", r.Count(x => x.DurumId == RandevuDurum.Tamamlandi).ToString(), $"{r.Count(x => x.DurumId == RandevuDurum.Gelmedi)} hasta gelmedi", Tema.Basari, Ikon.Onay, "Bugünkü hastalarım"));
                break;
            }
            case Rol.Stajyer:
            {
                var m = new StajyerManager();
                var p = m.Profilim();
                if (!p.Basarili) throw new InvalidOperationException(p.Mesaj);
                var s = p.Veri!;
                var hastalar = m.Hastalar().Veri ?? new();
                var notlar = m.DanismanNotlarim().Veri ?? new();
                var son = notlar.FirstOrDefault();
                liste.Add(("Danışman doktorum", "Dr. " + s.DoktorAdSoyad, s.Poliklinik, Tema.Ana, Ikon.Kullanici, "Danışmanımın notları"));
                liste.Add(("Hasta dosyaları", hastalar.Count.ToString(), $"{hastalar.Count(h => !string.IsNullOrEmpty(h.CalismaNotu))} tanesinde çalışma notun var", Color.SteelBlue, Ikon.Kullanicilar, "Hasta dosyaları"));
                liste.Add(("Danışman notları", notlar.Count.ToString(), son == null ? "Henüz not yok" : $"Son: {son.Konu}", Tema.Uyari, Ikon.Liste, "Danışmanımın notları"));
                liste.Add(("Eğitim günü", s.GunSayisi.ToString(), $"{s.Donem ?? "Asistan"} · {UcStajyerlerimKisa(s.Okul)}", Tema.Basari, Ikon.Takvim, null));
                break;
            }
            default:
            {
                var bas = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                var d = new RaporManager().Dashboard(bas, DateTime.Today.AddDays(1));
                if (!d.Basarili) throw new InvalidOperationException(d.Mesaj);
                var o = d.Veri!.Ozet;
                liste.Add(("Bugünkü randevular", o.BugunRandevu.ToString(), $"{o.BugunOnaylanan} tanesi SMS ile onaylandı", Tema.Ana, Ikon.Randevu, "Randevular"));
                liste.Add(("Bu ayki randevular", o.AyRandevu.ToString(), $"{DateTime.Today:MMMM yyyy}", Color.SteelBlue, Ikon.Takvim, "Dashboard"));
                liste.Add(("Gelmeme oranı", $"%{o.GelmemeYuzdesi:0.#}", "Bu ay, SMS hatırlatmasına rağmen", o.GelmemeYuzdesi > 15 ? Tema.Tehlike : Tema.Uyari, Ikon.Iptal, "Dashboard"));
                liste.Add(("Aktif doktor / hasta", $"{o.AktifDoktor} / {o.ToplamHasta}", "Sistemde kayıtlı", Tema.Basari, Ikon.Kullanicilar, "Kullanıcılar"));
                break;
            }
        }
        return liste;
    }
}
