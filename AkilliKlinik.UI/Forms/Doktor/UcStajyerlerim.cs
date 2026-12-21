using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.BLL.Security;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.UI.Helpers;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace AkilliKlinik.UI.Forms.Doktor;

/// <summary>
/// Doktorun stajyerleri. Solda stajyer listesi (not sayısı rozetli), sağda seçili stajyerin profili,
/// hızlı not alanı (konu / hastalık + isteğe bağlı vaka hastası) ve notların zaman çizelgesi.
/// </summary>
public class UcStajyerlerim : UcTemel
{
    private static readonly string[] HizliKonular = { "Anamnez", "Fizik muayene", "Ayırıcı tanı", "Vaka sunumu", "Okuma ödevi", "Genel değerlendirme" };

    private readonly StajyerManager _m = new();
    private readonly XtraScrollableControl _liste = new() { Dock = DockStyle.Fill };
    private readonly LabelControl _listeOzet = new() { Dock = DockStyle.Bottom, AutoSizeMode = LabelAutoSizeMode.None, Height = 28 };
    private readonly ProfilBasligi _profil = new() { Dock = DockStyle.Top };
    private readonly TextEdit _konu = new();
    private readonly LookUpEdit _hasta = new();
    private readonly MemoEdit _icerik = new();
    private readonly LabelControl _sayac = new() { AutoSizeMode = LabelAutoSizeMode.Horizontal };
    private readonly SimpleButton _ekle = new() { Text = "Not ekle" };
    private readonly XtraScrollableControl _notlar = new() { Dock = DockStyle.Fill };
    private readonly LabelControl _notBaslik = NotYardimci.Baslik("Notlar", 11.5f);
    private readonly Panel _sag = new() { Dock = DockStyle.Fill, BackColor = Color.Transparent };
    private readonly LabelControl _bos = NotYardimci.BosDurum("");

    private List<StajyerListeDto> _stajyerler = new();
    private StajyerListeDto? _secili;

    public UcStajyerlerim()
    {
        Dugme("Yenile", Ikon.Yenile, Yenile);

        var govde = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent, Padding = new Padding(2, 4, 2, 2) };
        govde.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 320));
        govde.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        govde.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        govde.Controls.Add(ListeKarti(), 0, 0);
        govde.Controls.Add(DetayKarti(), 1, 0);
        IcerikEkle(govde);
    }

    private Control ListeKarti()
    {
        var kart = new Kart { Dock = DockStyle.Fill, UstVurgu = true, VurguRengi = Tema.Mor, Padding = new Padding(14, 16, 14, 12), Margin = new Padding(0, 0, 10, 0) };
        var ust = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = Color.Transparent };
        var baslik = NotYardimci.Baslik("Asistanlarım");
        baslik.Location = new Point(4, 2);
        ust.Controls.Add(baslik);
        _listeOzet.Appearance.ForeColor = Tema.SoluMetin;
        _listeOzet.Appearance.Font = Tema.Yazi(9f);
        _listeOzet.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        kart.Controls.Add(_liste);
        kart.Controls.Add(_listeOzet);
        kart.Controls.Add(ust);
        return kart;
    }

    private Control DetayKarti()
    {
        var kart = new Kart { Dock = DockStyle.Fill, UstVurgu = false, Padding = new Padding(16, 14, 16, 12), Margin = new Padding(0) };

        // Not yazma alanı
        var yazma = new Panel { Dock = DockStyle.Top, Height = 214, BackColor = Color.Transparent, Padding = new Padding(0, 10, 0, 8) };
        var yazBaslik = NotYardimci.Baslik("Yeni not", 11.5f);
        yazBaslik.Location = new Point(0, 12);

        _konu.Properties.NullValuePrompt = "Konu / hastalık (ör. Hipertansiyon takibi)";
        _konu.Properties.MaxLength = StajyerManager.KonuSiniri;
        _konu.Location = new Point(0, 42);

        _hasta.Properties.NullText = "Vaka hastası (isteğe bağlı)";
        _hasta.Properties.DisplayMember = nameof(StajyerHastaDto.AdSoyad);
        _hasta.Properties.ValueMember = nameof(StajyerHastaDto.HastaId);
        _hasta.Properties.Columns.Add(new LookUpColumnInfo(nameof(StajyerHastaDto.AdSoyad), "Hasta"));
        _hasta.Properties.Columns.Add(new LookUpColumnInfo(nameof(StajyerHastaDto.SonSikayet), "Son şikâyet"));
        _hasta.Properties.ShowHeader = false;
        _hasta.Properties.SearchMode = SearchMode.AutoFilter;
        _hasta.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
        _hasta.Properties.Buttons.Add(new EditorButton(ButtonPredefines.Delete) { ToolTip = "Hastayı kaldır" });
        _hasta.ButtonClick += (_, e) => { if (e.Button.Kind == ButtonPredefines.Delete) _hasta.EditValue = null; };
        _hasta.Location = new Point(0, 42);

        _icerik.Properties.NullValuePrompt = "Asistan hakkında notunuz: gözlem, geri bildirim, çalışması gereken konu... (Ctrl+Enter ile ekleyin)";
        _icerik.Properties.MaxLength = StajyerManager.DoktorNotuSiniri;
        _icerik.Location = new Point(0, 76);
        _icerik.Height = 76;
        _icerik.EditValueChanged += (_, _) => SayacGuncelle();
        _icerik.KeyDown += (_, e) => { if (e.Control && e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; NotEkle(); } };

        // Hızlı konu çipleri
        var hizli = new FlowLayoutPanel { Location = new Point(0, 160), Height = 32, WrapContents = false, BackColor = Color.Transparent, AutoSize = true };
        foreach (var k in HizliKonular)
        {
            var c = new HyperlinkLabelControl { Text = k, Margin = new Padding(0, 6, 14, 0) };
            c.Appearance.Font = Tema.Yazi(9f);
            c.HyperlinkClick += (_, _) => { _konu.Text = k; _icerik.Focus(); };
            hizli.Controls.Add(c);
        }

        _ekle.ImageOptions.SvgImage = Ikon.Svg(Ikon.Ekle);
        _ekle.Size = new Size(120, 34);
        Tema.BirincilDugme(_ekle);
        _ekle.Click += (_, _) => NotEkle();
        _sayac.Appearance.ForeColor = Tema.SoluMetin;
        _sayac.Appearance.Font = Tema.Yazi(8.5f);

        yazma.Controls.AddRange(new Control[] { yazBaslik, _konu, _hasta, _icerik, hizli, _ekle, _sayac });
        yazma.Resize += (_, _) =>
        {
            int w = yazma.Width;
            int yarim = (w - 10) / 2;
            _konu.Width = yarim;
            _hasta.Left = yarim + 10;
            _hasta.Width = w - yarim - 10;
            _icerik.Width = w;
            // Satırlar ölçeğe göre büyüdüğü için konumlar sabit değil, bir önceki kontrolün altından hesaplanır
            _hasta.Top = _konu.Top;
            _icerik.Top = Math.Max(_konu.Bottom, _hasta.Bottom) + 8;
            int alt = _icerik.Bottom + 8;
            hizli.Top = alt;
            _ekle.Location = new Point(w - _ekle.Width, alt);
            _sayac.Location = new Point(w - _ekle.Width - _sayac.Width - 12, alt + (_ekle.Height - _sayac.Height) / 2);
            int gereken = _ekle.Bottom + yazma.Padding.Bottom;
            if (yazma.Height < gereken) yazma.Height = gereken;
        };

        var notUst = new Panel { Dock = DockStyle.Top, Height = 34, BackColor = Color.Transparent };
        _notBaslik.Location = new Point(0, 6);
        notUst.Controls.Add(_notBaslik);

        _sag.Controls.Add(_notlar);
        _sag.Controls.Add(notUst);
        _sag.Controls.Add(yazma);
        _sag.Controls.Add(_profil);

        _bos.Dock = DockStyle.Fill;
        _bos.Visible = false;
        kart.Controls.Add(_sag);
        kart.Controls.Add(_bos);
        return kart;
    }

    public override void Yenile()
    {
        var s = _m.Stajyerlerim();
        if (!s.Basarili) { Mesaj.Uyari(s.Mesaj); return; }
        _stajyerler = s.Veri!;

        var hastalar = _m.DoktorunHastalari();
        if (hastalar.Basarili) _hasta.Properties.DataSource = hastalar.Veri;

        bool yok = _stajyerler.Count == 0;
        _bos.Text = "<b>Henüz size bağlı bir asistan yok.</b><br><br>Yönetici, Kullanıcılar ekranındaki <b>Yeni asistan</b> düğmesiyle sizi danışman olarak seçtiğinde asistanlarınız burada görünür.";
        _bos.Visible = yok;
        _sag.Visible = !yok;

        _secili = _stajyerler.FirstOrDefault(x => x.StajyerId == _secili?.StajyerId) ?? _stajyerler.FirstOrDefault();
        ListeyiCiz();
        if (_secili != null) DetayGoster();
    }

    private void ListeyiCiz()
    {
        var satirlar = new List<Control>();
        for (int i = 0; i < _stajyerler.Count; i++)
        {
            var st = _stajyerler[i];
            var satir = new KisiSatiri(st.AdSoyad, $"{OkulKisa(st.Okul)}  ·  {st.Donem ?? "Asistan"}", Tema.Vurgu(i + 1),
                st.NotSayisi > 0 ? $"{st.NotSayisi} not" : null, $"{st.GunSayisi}. gün")
            { Secili = st.StajyerId == _secili?.StajyerId };
            satir.Click += (_, _) => { _secili = st; ListeyiCiz(); DetayGoster(); };
            satirlar.Add(satir);
        }
        NotYardimci.Doldur(_liste, satirlar);
        _listeOzet.Text = $"  {_stajyerler.Count} asistan  ·  toplam {_stajyerler.Sum(x => x.NotSayisi)} not";
    }

    private void DetayGoster()
    {
        if (_secili == null) return;
        int sira = _stajyerler.IndexOf(_secili) + 1;
        var renk = Tema.Vurgu(sira);
        _profil.Ayarla(_secili.AdSoyad, $"{_secili.Okul}  ·  {_secili.Eposta}",
            (renk, Kart.Karistir(renk, Tema.Lacivert, 0.55)),
            $"{_secili.GunSayisi}. gün", _secili.Donem ?? "", $"Başlangıç {_secili.BaslangicTarihi:d MMM}");

        var n = _m.DoktorNotlari(_secili.StajyerId);
        if (!n.Basarili) { Mesaj.Uyari(n.Mesaj); return; }
        var notlar = n.Veri!;
        _notBaslik.Text = notlar.Count == 0 ? "Notlar" : $"Notlar  ({notlar.Count})";

        var kartlar = new List<Control>();
        for (int i = 0; i < notlar.Count; i++)
        {
            var not = notlar[i];
            var kart = new NotKarti(not.Konu, not.Icerik, not.Tarih, renk, not.HastaAdSoyad, silinebilir: true, sonMu: i == notlar.Count - 1);
            kart.Silindi += () => NotSil(not);
            kartlar.Add(kart);
        }
        NotYardimci.Doldur(_notlar, kartlar,
            NotYardimci.BosDurum($"{_secili.Ad} için henüz not almadınız.<br>Yukarıdan ilk notunuzu ekleyin; asistan da kendi ekranında görecek."));
    }

    private void NotEkle()
    {
        if (_secili == null) return;
        var sonuc = _m.DoktorNotuEkle(_secili.StajyerId, _hasta.EditValue as int?, _konu.Text, _icerik.Text);
        if (!sonuc.Basarili) { Mesaj.Uyari(sonuc.Mesaj); return; }
        _icerik.Text = "";
        _konu.Text = "";
        _hasta.EditValue = null;
        if (FindForm() is Form f) Animasyon.Bildirim(f, "Not eklendi", $"{_secili.AdSoyad} notu kendi ekranında görebilir.", Ikon.Onay);
        Yenile();
    }

    private void NotSil(StajyerDoktorNotuDto not)
    {
        if (!Mesaj.Onay($"\"{not.Konu}\" notu silinsin mi?")) return;
        if (Mesaj.Sonuc(_m.DoktorNotuSil(not.NotId), basariMesajiGoster: false)) Yenile();
    }

    private void SayacGuncelle()
    {
        int uzunluk = _icerik.Text?.Length ?? 0;
        _sayac.Text = uzunluk == 0 ? "" : $"{uzunluk} / {StajyerManager.DoktorNotuSiniri}";
        _sayac.Left = _ekle.Left - _sayac.Width - 12;
    }

    /// <summary>"Hacettepe Üniversitesi Tıp Fakültesi" → "Hacettepe Ü. Tıp"</summary>
    internal static string OkulKisa(string okul)
        => okul.Replace("Üniversitesi", "Ü.").Replace("Fakültesi", "").Trim();
}
