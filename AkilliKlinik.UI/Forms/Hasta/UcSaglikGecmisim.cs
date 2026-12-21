using System.Globalization;
using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.BLL.Security;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.UI.Helpers;
using AkilliKlinik.UI.Raporlar;
using DevExpress.XtraEditors;

namespace AkilliKlinik.UI.Forms.Hasta;

/// <summary>
/// Hastanın sağlık geçmişi: tüm muayeneler zaman çizelgesi olarak, poliklinik rengiyle.
/// Her kartta tanılar ve doktor notu; reçetesi olan muayenede "PDF indir" ile rapor yeniden alınır.
/// </summary>
public class UcSaglikGecmisim : UcTemel
{
    private static readonly CultureInfo Tr = new("tr-TR");
    private readonly HastaHizmetManager _m = new();
    private readonly ProfilBasligi _profil = new() { Dock = DockStyle.Top };
    private readonly TextEdit _ara = new();
    private readonly FlowLayoutPanel _filtre = new() { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, BackColor = Color.Transparent, Padding = new Padding(0, 4, 0, 4) };
    private readonly XtraScrollableControl _liste = new() { Dock = DockStyle.Fill };
    private List<HastaGecmisDto> _tum = new();
    private string? _poliklinik;

    public UcSaglikGecmisim()
    {
        Dugme("Yenile", Ikon.Yenile, Yenile);

        var kart = new Kart { Dock = DockStyle.Fill, UstVurgu = true, VurguRengi = Tema.Zumrut, Padding = new Padding(18, 16, 18, 12), Margin = new Padding(0) };
        var ust = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = Color.Transparent };
        var baslik = NotYardimci.Baslik("Muayenelerim");
        baslik.Location = new Point(0, 6);
        _ara.Properties.NullValuePrompt = "Tanı, doktor veya not ara...";
        _ara.Properties.ContextImageOptions.SvgImage = Ikon.Svg(Ikon.Arama);
        _ara.Properties.ContextImageOptions.SvgImageSize = new Size(16, 16);
        _ara.Width = 300;
        _ara.EditValueChanged += (_, _) => Ciz();
        ust.Controls.Add(baslik);
        ust.Controls.Add(_ara);
        ust.Resize += (_, _) => _ara.Location = new Point(ust.Width - _ara.Width, 6);
        kart.Controls.Add(_liste);
        kart.Controls.Add(_filtre);
        kart.Controls.Add(ust);

        var bosluk = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent };
        var kap = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Padding = new Padding(2, 4, 2, 2) };
        kap.Controls.Add(kart);
        kap.Controls.Add(bosluk);
        kap.Controls.Add(_profil);
        IcerikEkle(kap);
    }

    public override void Yenile()
    {
        var s = _m.SaglikGecmisim();
        if (!s.Basarili) { Mesaj.Uyari(s.Mesaj); return; }
        _tum = s.Veri!;
        _poliklinik = null;

        var enSik = _tum.GroupBy(x => x.Poliklinik).OrderByDescending(g => g.Count()).FirstOrDefault()?.Key;
        var son = _tum.FirstOrDefault();
        _profil.Ayarla(Oturum.AdSoyad, son == null ? "Henüz tamamlanmış muayeneniz yok." : $"Son muayene: {son.MuayeneTarihi:d MMMM yyyy} · {son.Poliklinik}",
            (Tema.Zumrut, Tema.Mavi), $"{_tum.Count} muayene", $"{_tum.Count(x => x.ReceteNo != null)} reçete", enSik == null ? "" : $"En sık: {enSik}");

        FiltreleriCiz();
        Ciz();
    }

    private void FiltreleriCiz()
    {
        _filtre.SuspendLayout();
        foreach (Control c in _filtre.Controls.Cast<Control>().ToList()) c.Dispose();
        _filtre.Controls.Clear();
        var gruplar = _tum.GroupBy(x => x.Poliklinik).OrderByDescending(g => g.Count()).ToList();
        if (gruplar.Count > 1)
        {
            Link("Tümü", null, _tum.Count);
            foreach (var g in gruplar) Link(g.Key, g.Key, g.Count());
        }
        _filtre.ResumeLayout();
    }

    private void Link(string metin, string? poliklinik, int adet)
    {
        var l = new HyperlinkLabelControl { Text = $"{metin} ({adet})", Margin = new Padding(0, 4, 16, 4) };
        l.Appearance.Font = Tema.Yazi(9.25f, poliklinik == _poliklinik ? FontStyle.Bold : FontStyle.Regular);
        l.HyperlinkClick += (_, _) => { _poliklinik = poliklinik; FiltreleriCiz(); Ciz(); };
        _filtre.Controls.Add(l);
    }

    private void Ciz()
    {
        var filtre = (_ara.Text ?? "").Trim();
        var liste = _tum
            .Where(x => _poliklinik == null || x.Poliklinik == _poliklinik)
            .Where(x => filtre.Length == 0 || Icerir(x.Tanilar, filtre) || Icerir(x.Notlar, filtre) || Icerir(x.DoktorAdSoyad, filtre) || Icerir(x.Poliklinik, filtre))
            .ToList();

        var kartlar = new List<Control>();
        for (int i = 0; i < liste.Count; i++)
        {
            var m = liste[i];
            var satirlar = new List<string>();
            if (!string.IsNullOrWhiteSpace(m.Tanilar)) satirlar.Add("Tanı: " + m.Tanilar);
            if (!string.IsNullOrWhiteSpace(m.Notlar)) satirlar.Add("Doktor notu: " + m.Notlar);
            if (m.ReceteNo != null) satirlar.Add($"Reçete {m.ReceteNo} · {m.IlacSayisi} ilaç");
            var kart = new NotKarti($"{m.MuayeneTarihi:d MMMM yyyy}  ·  {m.Poliklinik}",
                satirlar.Count == 0 ? "Bu muayene için not girilmemiş." : string.Join("\n", satirlar),
                m.MuayeneTarihi, Renk(m.PoliklinikRenk), m.DoktorAdSoyad, sonMu: i == liste.Count - 1,
                baglanti: "⤓  Raporu PDF olarak aç");
            kart.BaglantiTiklandi += () => RaporAc(m);
            kartlar.Add(kart);
        }
        NotYardimci.Doldur(_liste, kartlar, NotYardimci.BosDurum(_tum.Count == 0
            ? "Henüz tamamlanmış bir muayeneniz yok.<br>Muayene olduktan sonra tanılarınız ve reçeteleriniz burada birikir."
            : "Aramanıza uyan muayene yok."));
    }

    private void RaporAc(HastaGecmisDto m)
    {
        var r = _m.MuayeneRaporum(m.MuayeneId);
        if (!r.Basarili) { Mesaj.Uyari(r.Mesaj); return; }
        MuayeneRaporu.Onizle(r.Veri!, FindForm());
    }

    private static Color Renk(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex)) return Tema.Ana;
        try { return ColorTranslator.FromHtml(hex); } catch { return Tema.Ana; }
    }

    private static bool Icerir(string? metin, string aranan)
        => metin != null && Tr.CompareInfo.IndexOf(metin, aranan, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
}
