using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.BLL.Security;
using AkilliKlinik.UI.Helpers;
using DevExpress.LookAndFeel;
using DevExpress.Utils.Animation;
using DevExpress.XtraSplashScreen;
using DevExpress.Utils.Menu;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;

namespace AkilliKlinik.UI.Forms.Ortak;

/// <summary>
/// Üç rol panelinin ortak iskeleti: üstte kullanıcı çubuğu, solda AccordionControl menü, sağda içerik alanı.
/// Menüden seçilen ekranlar UserControl olarak bir kez oluşturulur ve içerik alanına yüklenir.
/// </summary>
public abstract class FrmPanelTemel : XtraForm
{
    /// <summary>Ekran ölçeği %100 değilse form ve içeriği bir kez ölçeklenir (bkz. Olcek).</summary>
    protected override void OnLoad(EventArgs e)
    {
        Olcek.FormuOlcekle(this);
        base.OnLoad(e);
    }

    public bool CikisYapildi { get; private set; }

    protected readonly AccordionControl AnaMenu = new() { Dock = DockStyle.Left, Width = 270 };
    protected readonly PanelControl Icerik = new() { Dock = DockStyle.Fill, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, Padding = new System.Windows.Forms.Padding(14) };
    protected readonly PanelControl UstCubuk = new() { Dock = DockStyle.Top, Height = 64, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };

    private readonly LabelControl _lblEkranBasligi = new();
    private readonly LabelControl _lblKullanici = new();
    private readonly LabelControl _lblRol = new();
    private readonly TemaAnahtari _temaDugmesi = new();
    private readonly SearchControl _arama = new();
    private readonly ZilDugmesi _zil = new();
    private readonly System.Windows.Forms.Timer _bildirimZamanlayici = new() { Interval = 10000 };
    private readonly BildirimManager _bildirimler = new();
    private int _sonBildirimId = -1;
    private readonly string _rolBasligi;
    private readonly Dictionary<AccordionControlElement, Func<Control>> _ekranFabrikalari = new();
    private readonly Dictionary<AccordionControlElement, Control> _acikEkranlar = new();

    protected FrmPanelTemel(string rolBasligi)
    {
        _rolBasligi = rolBasligi;
        Text = $"Akıllı Klinik - {rolBasligi}";
        Size = new Size(1360, 820);
        MinimumSize = new Size(1100, 680);
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        IconOptions.SvgImage = Ikon.Svg(Ikon.Saglik);

        UstCubukOlustur(rolBasligi);
        AnaMenu.ElementClick += (_, e) => { if (_ekranFabrikalari.ContainsKey(e.Element)) EkranAc(e.Element); };
        AnaMenu.AllowItemSelection = true;
        // Menü filtrelemesi üst çubuktaki arama kutusundan yapılır (Ctrl+K)
        AnaMenu.ShowFilterControl = ShowFilterControl.Never;
        // Modern "hamburger" menü: sol üstteki düğmeyle daraltılıp yalnızca ikonlar gösterilebilir
        AnaMenu.ViewType = AccordionControlViewType.HamburgerMenu;
        AnaMenu.Appearance.Item.Normal.Font = Tema.Yazi(10.5f);
        AnaMenu.Appearance.Item.Normal.Options.UseFont = true;
        AnaMenu.Appearance.Group.Normal.Font = Tema.Baslik(9.5f);
        AnaMenu.Appearance.Group.Normal.Options.UseFont = true;

        AnaMenu.Appearance.Item.Pressed.ForeColor = Tema.Ana;
        AnaMenu.Appearance.Item.Pressed.Font = Tema.Baslik(10.5f);
        AnaMenu.Appearance.Item.Pressed.Options.UseForeColor = true;
        AnaMenu.Appearance.Item.Pressed.Options.UseFont = true;
        AnaMenu.Appearance.Item.Hovered.ForeColor = Tema.Ana;
        AnaMenu.Appearance.Item.Hovered.Options.UseForeColor = true;

        RenkleriUygula();
        Tema.Degisti += TemaDegisti;

        // Dock sırası: son eklenen önce yerleşir -> üst çubuk tam genişlik, sonra menü, sonra içerik
        Controls.Add(Icerik);
        Controls.Add(AnaMenu);
        Controls.Add(new RenkSeridi { Dock = DockStyle.Top, Height = 3 });
        Controls.Add(UstCubuk);

        var cikis = new AccordionControlElement(ElementStyle.Item) { Text = "Çıkış yap" };
        cikis.ImageOptions.SvgImage = Ikon.Svg(Ikon.Cikis);
        cikis.Click += (_, _) => CikisYap();

        MenuOlustur();
        var hesap = Grup("Hesabım");
        Oge(hesap, "Şifre değiştir", Ikon.Sifre, () => new UcSifreDegistir());
        hesap.Elements.Add(cikis);


        KeyPreview = true;
        Animasyon.BelirerekAc(this);
        _bildirimZamanlayici.Tick += (_, _) => BildirimleriYokla();
        Shown += (_, _) =>
        {
            IlkEkraniAc();
            BildirimleriYokla();
            _bildirimZamanlayici.Start();
            Animasyon.Bildirim(this, $"Hoş geldiniz, {Oturum.AdSoyad}", "Aradığınız ekranı Ctrl+K ile adını yazarak bulabilirsiniz.", Ikon.Ev);
        };
    }

    /// <summary>Her panel kendi menüsünü burada kurar (Grup + Oge).</summary>
    protected abstract void MenuOlustur();

    private void UstCubukOlustur(string rolBasligi)
    {
        // Sol: logo + uygulama adı | ekran başlığı
        var logo = new LabelControl
        {
            Text = "Akıllı Klinik",
            Location = new Point(18, 16),
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            ImageAlignToText = ImageAlignToText.LeftCenter
        };
        logo.ImageOptions.SvgImage = Ikon.Svg(Ikon.Saglik);
        logo.ImageOptions.SvgImageSize = new Size(30, 30);
        logo.Appearance.Font = Tema.Baslik(15f);
        logo.Appearance.ForeColor = Tema.Ana;

        var ayirici = new LabelControl { Text = "|", Location = new Point(210, 16), AutoSizeMode = LabelAutoSizeMode.Horizontal };
        ayirici.Appearance.Font = Tema.Yazi(16f);
        ayirici.Appearance.ForeColor = Color.Silver;

        _lblEkranBasligi.Appearance.Font = Tema.Baslik(13.5f);
        _lblEkranBasligi.Location = new Point(232, 20);

        // Sağ: tema seçimi, tarih, kullanıcı rozeti
        _lblKullanici.Text = Oturum.AdSoyad;
        _lblKullanici.Appearance.Font = Tema.Baslik(10.5f);
        _lblKullanici.AutoSizeMode = LabelAutoSizeMode.Horizontal;
        _lblRol.Text = $"{rolBasligi}  ·  {DateTime.Today:d MMMM yyyy, dddd}";
        _lblRol.Appearance.Font = Tema.Yazi(9f);
        _lblRol.Appearance.ForeColor = Tema.SoluMetin;
        _lblRol.AutoSizeMode = LabelAutoSizeMode.Horizontal;
        var avatar = new Avatar { Text = Oturum.AdSoyad, Size = new Size(40, 40) };

        new DevExpress.Utils.ToolTipController().SetToolTip(_temaDugmesi, "Açık / koyu tema (seçiminiz hatırlanır)");

        _arama.Client = AnaMenu;   // yazdıkça soldaki menü süzülür
        _arama.Properties.NullValuePrompt = "Ekran ara...  (Ctrl+K)";
        _arama.Properties.ShowNullValuePromptWhenFocused = true;
        _arama.Size = new Size(300, 34);
        _arama.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; AramadanAc(); }
            else if (e.KeyCode == Keys.Escape) { _arama.Text = ""; Icerik.Focus(); }
        };
        _arama.ToolTip = "Ekran adının bir kısmını yazıp Enter'a basın. Örnek: randevu, takvim, şifre";

        _lblEkranBasligi.AllowHtmlString = true;

        _zil.Click += (_, _) => BildirimMenusuGoster();
        new DevExpress.Utils.ToolTipController().SetToolTip(_zil, "Bildirimler");

        foreach (Control c in new Control[] { logo, ayirici, _lblEkranBasligi, _arama, _temaDugmesi, _zil, avatar, _lblKullanici, _lblRol })
            UstCubuk.Controls.Add(c);
        _temaDugmesi.BringToFront();   // başlık veya arama kutusu üstüne binip tıklamayı yutmasın

        void Yerlestir()
        {
            int sag = UstCubuk.Width - 18;
            avatar.Location = new Point(sag - avatar.Width, 12);
            int metinGenislik = Math.Max(_lblKullanici.Width, _lblRol.Width);
            _lblKullanici.Location = new Point(avatar.Left - 10 - metinGenislik, 12);
            _lblRol.Location = new Point(avatar.Left - 10 - metinGenislik, 34);
            _zil.Location = new Point(_lblKullanici.Left - 18 - _zil.Width, 13);
            _temaDugmesi.Location = new Point(_zil.Left - 12 - _temaDugmesi.Width, 14);
            _arama.Location = new Point(_temaDugmesi.Left - 14 - _arama.Width, 15);
            ayirici.Left = logo.Right + 12;
            _lblEkranBasligi.Left = ayirici.Right + 12;
        }
        UstCubuk.Resize += (_, _) => Yerlestir();
        UstCubuk.Layout += (_, _) => Yerlestir();
    }

    private void TemaDegisti()
    {
        if (IsDisposed) return;
        RenkleriUygula();
        // Elle verilmiş yazı/zemin renkleri yeni temaya çevrilsin (koyu temada koyu yazı kalmasın)
        Tema.RenkleriCevir(this);
        foreach (var ekran in _acikEkranlar.Values) if (ekran.Parent == null) Tema.RenkleriCevir(ekran);
        // Kartlar ve özel çizimler yeni tema renkleriyle yeniden çizilsin
        foreach (Form f in Application.OpenForms) f.Refresh();
    }

    private void RenkleriUygula()
    {
        Icerik.Appearance.BackColor = Tema.IcerikZemini;
        Icerik.Appearance.Options.UseBackColor = true;
        _lblKullanici.Appearance.ForeColor = Tema.Metin;
        _lblEkranBasligi.Appearance.ForeColor = Tema.Metin;
    }

    /// <summary>
    /// 5 saniyede bir yeni bildirimleri kontrol eder: zil rozetini günceller, yeni gelenleri sağ altta kayan bildirimle gösterir.
    /// (Ör. hasta SMS ile randevusunu onaylayınca doktorun ekranına anında düşer.)
    /// </summary>
    private bool _yoklamaSuruyor;

    /// <summary>Bildirimleri arka planda sorgular; sorgu sürerken arayüz donmaz.</summary>
    private async void BildirimleriYokla()
    {
        if (_yoklamaSuruyor) return;
        _yoklamaSuruyor = true;
        try
        {
            var son = await Task.Run(() => _bildirimler.Sonlar(20));
            if (IsDisposed) return;
            var okunmamis = son.Count(b => !b.OkunduMu);
            if (_sonBildirimId < 0)
            {
                if (okunmamis > 0) Animasyon.Bildirim(this, "Bildirimleriniz", $"{okunmamis} okunmamış bildiriminiz var. Sağ üstteki zile tıklayarak görebilirsiniz.", Ikon.Zil);
            }
            else
            {
                foreach (var b in son.Where(b => b.BildirimId > _sonBildirimId).OrderBy(b => b.BildirimId).Take(3))
                    Animasyon.Bildirim(this, b.Baslik, b.Mesaj, Ikon.Zil);
            }
            _sonBildirimId = son.Count == 0 ? 0 : Math.Max(_sonBildirimId, son.Max(b => b.BildirimId));
            _zil.Sayi = okunmamis;
        }
        catch { /* veritabanı anlık erişilemezse sonraki turda tekrar dener */ }
        finally { _yoklamaSuruyor = false; }
    }

    private void BildirimMenusuGoster()
    {
        List<AkilliKlinik.Entities.Concrete.Bildirim> son;
        try { son = _bildirimler.Sonlar(12); } catch { return; }
        var menu = new DXPopupMenu();
        if (son.Count == 0)
            menu.Items.Add(new DXMenuItem("Henüz bildiriminiz yok") { Enabled = false });
        foreach (var b in son)
        {
            var oge = new DXMenuItem($"{(b.OkunduMu ? "" : "●  ")}{b.Baslik}  —  {b.Mesaj}   ({GoreliZaman(b.OlusturmaTarihi)})");
            if (!b.OkunduMu) oge.Appearance.Font = Tema.Baslik(9.5f);
            oge.ImageOptions.SvgImage = Ikon.Svg(b.Baslik.Contains("iptal", StringComparison.OrdinalIgnoreCase) ? Ikon.Iptal : Ikon.Onay);
            menu.Items.Add(oge);
        }
        DevExpress.Utils.Menu.MenuManagerHelper.ShowMenu(menu, LookAndFeel, null, _zil, new Point(_zil.Width - 420, _zil.Height));
        try { _bildirimler.TumunuOkundu(); } catch { }
        _zil.Sayi = 0;
    }

    private static string GoreliZaman(DateTime t)
    {
        var fark = DateTime.Now - t;
        if (fark.TotalMinutes < 1) return "az önce";
        if (fark.TotalHours < 1) return $"{(int)fark.TotalMinutes} dk önce";
        if (fark.TotalDays < 1) return $"{(int)fark.TotalHours} sa önce";
        return t.ToString("dd MMM HH:mm");
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData is (Keys.Control | Keys.K) or (Keys.Control | Keys.F))
        {
            _arama.Focus();
            _arama.SelectAll();
            return true;
        }
        if (keyData == Keys.F5 && Icerik.Controls.Count > 0 && Icerik.Controls[0] is IYenilenebilir y)
        {
            y.Yenile();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>Arama kutusuna yazılan metni içeren ilk ekranı (ad veya açıklamada) açar.</summary>
    private void AramadanAc()
    {
        var tr = new System.Globalization.CultureInfo("tr-TR");
        var aranan = _arama.Text.Trim();
        if (aranan.Length == 0) return;
        bool Icerir(string metin) => tr.CompareInfo.IndexOf(metin, aranan, System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) >= 0;
        var oge = _ekranFabrikalari.Keys.FirstOrDefault(k => Icerir(k.Text))
                  ?? _ekranFabrikalari.Keys.FirstOrDefault(k => Icerir(EkranRehberi.Aciklama(k.Text)));
        if (oge == null) { Animasyon.Bildirim(this, "Ekran bulunamadı", $"\"{aranan}\" ile eşleşen bir ekran yok."); return; }
        _arama.Text = "";
        EkranAc(oge);
    }

    /// <summary>Ana sayfadaki kısayollar için: başlığı verilen menü ekranını açar.</summary>
    public void Git(string menuBasligi)
    {
        var oge = _ekranFabrikalari.Keys.FirstOrDefault(k => k.Text == menuBasligi);
        if (oge != null) EkranAc(oge);
    }

    protected AccordionControlElement Grup(string baslik)
    {
        var grup = new AccordionControlElement(ElementStyle.Group) { Text = baslik, Expanded = true };
        AnaMenu.Elements.Add(grup);
        return grup;
    }

    protected AccordionControlElement Oge(AccordionControlElement grup, string baslik, string ikon, Func<Control> ekran)
    {
        var oge = new AccordionControlElement(ElementStyle.Item) { Text = baslik, Hint = EkranRehberi.Aciklama(baslik) };
        oge.ImageOptions.SvgImage = Ikon.Svg(ikon);
        grup.Elements.Add(oge);
        _ekranFabrikalari[oge] = ekran;
        return oge;
    }

    protected void EkranAc(AccordionControlElement oge)
    {
        if (Icerik.Controls.Count > 0 && _acikEkranlar.TryGetValue(oge, out var acik) && Icerik.Controls[0] == acik) return;

        // Not: Eskiden burada kayan geçiş (TransitionManager) ve "yükleniyor" katmanı vardı. İkisi de ekranın
        // ekran görüntüsünü alıp ayrı pencere açtığından, veri yüklenirken geçişlerde donma hissi yaratıyordu.
        // Şimdi ekran önce hemen gösterilir ve çizilir, veri hemen ardından (aynı mesaj döngüsünde) yüklenir.
        Control ekran;
        try
        {
            if (_acikEkranlar.TryGetValue(oge, out var mevcut)) ekran = mevcut;
            else
            {
                ekran = PerformansKaydi.Olc($"Ekran oluşturma: {oge.Text}", () => _ekranFabrikalari[oge]());
                ekran.Dock = DockStyle.Fill;
                _acikEkranlar[oge] = ekran;
            }
        }
        catch (Exception ex)
        {
            HataKaydi.Yaz(ex, $"Ekran oluşturma: {oge.Text}");
            Mesaj.Hata($"\"{oge.Text}\" ekranı açılamadı:\n{ex.Message}\n\nAyrıntı hatalar.log dosyasına yazıldı.");
            return;
        }

        // Ekran değiştirilirken çizim durdurulur: eski ekran, yeni ekranın boş iskeleti ve verinin gelişi ayrı ayrı
        // görünmez ("git-gel" titremesi); veri yüklenince yeni ekran tek seferde çizilir.
        using var kilit = CizimKilidi.Kilitle(Icerik);
        Icerik.SuspendLayout();
        Icerik.Controls.Clear();
        Icerik.Controls.Add(ekran);
        Icerik.ResumeLayout();
        var grup = oge.OwnerElement?.Text;
        _lblEkranBasligi.Text = grup == null ? oge.Text : $"<color=128,138,150>{grup}  ›</color>  {oge.Text}";
        AnaMenu.SelectedElement = oge;

        if (ekran is not IYenilenebilir yenilenebilir) return;
        var eskiImlec = Cursor.Current;
        Cursor.Current = Cursors.WaitCursor;
        try
        {
            PerformansKaydi.AcikEkran = oge.Text;
            PerformansKaydi.Olc($"Ekran verisi yükleme: {oge.Text}", () => { yenilenebilir.Yenile(); return 0; });
        }
        catch (Exception ex)
        {
            // Ekran verisi yüklenemedi: ayrıntıyı kaydet, kullanıcıya anlaşılır mesaj göster (uygulama çökmesin)
            HataKaydi.Yaz(ex, $"Ekran açılışı: {oge.Text}");
            Mesaj.Hata($"\"{oge.Text}\" ekranının verisi yüklenemedi:\n{ex.Message}\n\nAyrıntı hatalar.log dosyasına yazıldı.");
        }
        finally
        {
            Cursor.Current = eskiImlec;
        }
    }

    private void IlkEkraniAc()
    {
        var ilk = _ekranFabrikalari.Keys.FirstOrDefault();
        if (ilk != null) EkranAc(ilk);
    }

    private void CikisYap()
    {
        if (!Mesaj.Onay("Oturumu kapatmak istiyor musunuz?")) return;
        new AuthManager().CikisYap();
        CikisYapildi = true;
        Close();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        Tema.Degisti -= TemaDegisti;
        _bildirimZamanlayici.Stop();
        _bildirimZamanlayici.Dispose();
        base.OnFormClosed(e);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (!CikisYapildi && e.CloseReason == CloseReason.UserClosing && !Mesaj.Onay("Uygulamadan çıkmak istiyor musunuz?"))
            e.Cancel = true;
    }
}

/// <summary>Ekran her açıldığında verisini yenilemek isteyen UserControl'ler bunu uygular.</summary>
public interface IYenilenebilir
{
    void Yenile();
}

/// <summary>Üst çubuğun altındaki ince renk şeridi: turkuazdan mora, mordan pembeye akan marka degradesi.</summary>
internal class RenkSeridi : Control
{
    public RenkSeridi()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Width <= 0) return;
        using var firca = new System.Drawing.Drawing2D.LinearGradientBrush(ClientRectangle, Tema.Ana, Tema.Pembe, 0f);
        firca.InterpolationColors = new System.Drawing.Drawing2D.ColorBlend
        {
            Colors = new[] { Tema.Ana, Tema.Mavi, Tema.Mor, Tema.Pembe },
            Positions = new[] { 0f, 0.35f, 0.7f, 1f }
        };
        e.Graphics.FillRectangle(firca, ClientRectangle);
    }

    protected override void OnResize(EventArgs e) { base.OnResize(e); Invalidate(); }
}
