using System.Globalization;
using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.UI.Helpers;
using DevExpress.XtraEditors;

namespace AkilliKlinik.UI.Forms.Stajyer;

/// <summary>Danışman doktorun stajyer hakkında yazdığı tüm notlar: zaman çizelgesi + konuya göre filtre.</summary>
public class UcDanismanNotlari : UcTemel
{
    private static readonly CultureInfo Tr = new("tr-TR");
    private readonly StajyerManager _m = new();
    private readonly ProfilBasligi _profil = new() { Dock = DockStyle.Top };
    private readonly TextEdit _ara = new();
    private readonly FlowLayoutPanel _konular = new() { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, BackColor = Color.Transparent, Padding = new Padding(0, 4, 0, 4) };
    private readonly XtraScrollableControl _notlar = new() { Dock = DockStyle.Fill };
    private List<StajyerDoktorNotuDto> _tum = new();
    private string? _konuFiltresi;

    public UcDanismanNotlari()
    {
        Dugme("Yenile", Ikon.Yenile, Yenile);

        var kart = new Kart { Dock = DockStyle.Fill, UstVurgu = true, VurguRengi = Tema.Turuncu, Padding = new Padding(18, 16, 18, 12), Margin = new Padding(0) };
        var ust = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = Color.Transparent };
        var baslik = NotYardimci.Baslik("Danışmanımın notları");
        baslik.Location = new Point(0, 6);
        _ara.Properties.NullValuePrompt = "Notlarda ara...";
        _ara.Properties.ContextImageOptions.SvgImage = Ikon.Svg(Ikon.Arama);
        _ara.Properties.ContextImageOptions.SvgImageSize = new Size(16, 16);
        _ara.Width = 280;
        _ara.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _ara.EditValueChanged += (_, _) => Ciz();
        ust.Controls.Add(baslik);
        ust.Controls.Add(_ara);
        ust.Resize += (_, _) => _ara.Location = new Point(ust.Width - _ara.Width, 6);
        kart.Controls.Add(_notlar);
        kart.Controls.Add(_konular);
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
        var p = _m.Profilim();
        if (!p.Basarili) { Mesaj.Uyari(p.Mesaj); return; }
        var s = p.Veri!;
        _profil.Ayarla("Dr. " + s.DoktorAdSoyad, $"Danışman doktorun  ·  {s.Poliklinik}",
            (Tema.Turuncu, Tema.Pembe), $"Stajının {s.GunSayisi}. günü", s.Donem ?? "");

        var n = _m.DanismanNotlarim();
        if (!n.Basarili) { Mesaj.Uyari(n.Mesaj); return; }
        _tum = n.Veri!;
        _konuFiltresi = null;
        KonulariCiz();
        Ciz();
    }

    private void KonulariCiz()
    {
        _konular.SuspendLayout();
        foreach (Control c in _konular.Controls.Cast<Control>().ToList()) c.Dispose();
        _konular.Controls.Clear();
        var gruplar = _tum.GroupBy(x => x.Konu).OrderByDescending(g => g.Count()).Take(10).ToList();
        if (gruplar.Count > 1)
        {
            KonuLinki("Tümü", null, _tum.Count);
            foreach (var g in gruplar) KonuLinki(g.Key, g.Key, g.Count());
        }
        _konular.ResumeLayout();
    }

    private void KonuLinki(string metin, string? konu, int adet)
    {
        var l = new HyperlinkLabelControl { Text = $"{metin} ({adet})", Margin = new Padding(0, 4, 16, 4) };
        l.Appearance.Font = Tema.Yazi(9.25f, konu == _konuFiltresi ? FontStyle.Bold : FontStyle.Regular);
        l.HyperlinkClick += (_, _) => { _konuFiltresi = konu; KonulariCiz(); Ciz(); };
        _konular.Controls.Add(l);
    }

    private void Ciz()
    {
        var filtre = (_ara.Text ?? "").Trim();
        var liste = _tum
            .Where(x => _konuFiltresi == null || x.Konu == _konuFiltresi)
            .Where(x => filtre.Length == 0 || Icerir(x.Konu, filtre) || Icerir(x.Icerik, filtre) || Icerir(x.HastaAdSoyad, filtre))
            .ToList();
        var kartlar = new List<Control>();
        for (int i = 0; i < liste.Count; i++)
        {
            var x = liste[i];
            kartlar.Add(new NotKarti(x.Konu, x.Icerik, x.Tarih, Tema.Vurgu(Math.Abs(x.Konu.GetHashCode()) % 7), x.HastaAdSoyad, sonMu: i == liste.Count - 1));
        }
        NotYardimci.Doldur(_notlar, kartlar, NotYardimci.BosDurum(_tum.Count == 0
            ? "Danışmanın henüz senin için not yazmadı.<br>Geri bildirimleri ve okuma ödevleri burada görünecek."
            : "Aramana uyan not yok."));
    }

    private static bool Icerir(string? metin, string aranan)
        => metin != null && Tr.CompareInfo.IndexOf(metin, aranan, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
}
