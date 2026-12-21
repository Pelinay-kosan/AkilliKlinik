using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.BLL.Validation;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.UI.Helpers;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.DXErrorProvider;
using DevExpress.XtraLayout;
using DevExpress.XtraLayout.Utils;

namespace AkilliKlinik.UI.Forms.Giris;

/// <summary>Hasta kayıt ekranı. Doktor ve yönetici hesaplarını yönetici açar; burada yalnızca hasta kaydı yapılır.</summary>
public class FrmKayit : XtraForm
{
    /// <summary>Ekran ölçeği %100 değilse form ve içeriği bir kez ölçeklenir (bkz. Olcek).</summary>
    protected override void OnLoad(EventArgs e)
    {
        Olcek.FormuOlcekle(this);
        base.OnLoad(e);
    }

    public string KayitliEposta { get; private set; } = "";

    private readonly AuthManager _auth = new();
    private readonly DXValidationProvider _dogrulama = new();

    private readonly TextEdit _txtTc = new();
    private readonly TextEdit _txtAd = new();
    private readonly TextEdit _txtSoyad = new();
    private readonly TextEdit _txtEposta = new();
    private readonly TextEdit _txtTelefon = new();
    private readonly DateEdit _dtDogum = new();
    private readonly RadioGroup _rgCinsiyet = new();
    private readonly ComboBoxEdit _cmbKan = new();
    private readonly MemoEdit _memoAdres = new();
    private readonly TextEdit _txtSifre = new();
    private readonly TextEdit _txtSifreTekrar = new();
    private readonly LabelControl _lblSifreGuc = new();
    private readonly SimpleButton _btnKaydet = new() { Text = "Kayıt Ol" };
    private readonly SimpleButton _btnVazgec = new() { Text = "Vazgeç" };

    public FrmKayit()
    {
        Text = "Hasta Kaydı";
        Size = new Size(640, 640);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;

        AlanlariHazirla();
        Controls.Add(LayoutOlustur());
        DogrulamaKurallari();

        _btnKaydet.Click += (_, _) => Kaydet();
        // Vazgeç, hatalı alan olsa bile formu kapatabilmeli (otomatik doğrulama odağı tutmasın)
        _btnVazgec.CausesValidation = false;
        AutoValidate = AutoValidate.EnableAllowFocusChange;
        _btnVazgec.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        FormClosing += (_, e) => { if (DialogResult != DialogResult.OK) e.Cancel = false; };
        AcceptButton = _btnKaydet;
        CancelButton = _btnVazgec;
    }

    private void AlanlariHazirla()
    {
        _txtTc.Properties.MaxLength = 11;
        _txtTc.KeyPress += SadeceRakam;
        _txtTelefon.Properties.MaxLength = 11;
        _txtTelefon.Properties.NullValuePrompt = "05XXXXXXXXX";
        _txtTelefon.KeyPress += SadeceRakam;
        _txtEposta.Properties.NullValuePrompt = "ornek@mail.com";

        _dtDogum.Properties.MaxValue = DateTime.Today;
        _dtDogum.Properties.MinValue = new DateTime(1900, 1, 1);
        _dtDogum.Properties.NullValuePrompt = "gg.aa.yyyy";

        _rgCinsiyet.Properties.Items.Add(new RadioGroupItem("K", "Kadın"));
        _rgCinsiyet.Properties.Items.Add(new RadioGroupItem("E", "Erkek"));
        _rgCinsiyet.Properties.Columns = 2;
        _rgCinsiyet.EditValue = "K";

        _cmbKan.Properties.Items.AddRange(new[] { "", "A Rh+", "A Rh-", "B Rh+", "B Rh-", "AB Rh+", "AB Rh-", "0 Rh+", "0 Rh-" });
        _cmbKan.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;

        _txtSifre.Properties.UseSystemPasswordChar = true;
        _txtSifreTekrar.Properties.UseSystemPasswordChar = true;
        _txtSifre.EditValueChanged += (_, _) => SifreGucuGoster();
        _lblSifreGuc.Text = "En az 8 karakter, en az bir harf ve bir rakam.";
        _lblSifreGuc.Appearance.ForeColor = Color.Gray;

        _btnKaydet.ImageOptions.SvgImage = Ikon.Svg(Ikon.Kullanici);
        Tema.BirincilDugme(_btnKaydet);
    }

    private Control LayoutOlustur()
    {
        var lc = new LayoutControl { Dock = DockStyle.Fill };
        lc.Root.Padding = new DevExpress.XtraLayout.Utils.Padding(16);

        var kimlik = lc.Root.AddGroup("Kimlik bilgileri");
        var tc = kimlik.AddItem("T.C. Kimlik No", _txtTc);
        var ad = kimlik.AddItem("Ad", _txtAd);
        kimlik.AddItem("Soyad", _txtSoyad, ad, InsertType.Right);
        var dogum = kimlik.AddItem("Doğum tarihi", _dtDogum);
        kimlik.AddItem("Cinsiyet", _rgCinsiyet, dogum, InsertType.Right);
        kimlik.AddItem("Kan grubu", _cmbKan);

        var iletisim = lc.Root.AddGroup("İletişim");
        var eposta = iletisim.AddItem("E-posta", _txtEposta);
        iletisim.AddItem("Cep telefonu", _txtTelefon, eposta, InsertType.Right);
        var adres = iletisim.AddItem("Adres", _memoAdres);
        adres.SizeConstraintsType = SizeConstraintsType.Custom;
        adres.MinSize = new Size(100, 60);
        adres.MaxSize = new Size(0, 60);

        var guvenlik = lc.Root.AddGroup("Şifre");
        var sifre = guvenlik.AddItem("Şifre", _txtSifre);
        guvenlik.AddItem("Şifre (tekrar)", _txtSifreTekrar, sifre, InsertType.Right);
        guvenlik.AddItem("", _lblSifreGuc).TextVisible = false;

        lc.Root.AddItem(new EmptySpaceItem());
        var bosluk = lc.Root.AddItem(new EmptySpaceItem());
        var kaydet = lc.Root.AddItem("", _btnKaydet, bosluk, InsertType.Right);
        kaydet.TextVisible = false;
        kaydet.SizeConstraintsType = SizeConstraintsType.Custom;
        kaydet.MinSize = kaydet.MaxSize = new Size(140, 38);
        var vazgec = lc.Root.AddItem("", _btnVazgec, kaydet, InsertType.Right);
        vazgec.TextVisible = false;
        vazgec.SizeConstraintsType = SizeConstraintsType.Custom;
        vazgec.MinSize = vazgec.MaxSize = new Size(110, 38);
        _ = tc;
        return lc;
    }

    private void DogrulamaKurallari()
    {
        // Boş alan kontrolü arayüzde (kırmızı ikon), asıl iş kuralları BLL'de
        foreach (var (kontrol, mesaj) in new (Control, string)[]
                 {
                     (_txtTc, "T.C. kimlik numarası zorunludur."), (_txtAd, "Ad zorunludur."), (_txtSoyad, "Soyad zorunludur."),
                     (_txtEposta, "E-posta zorunludur."), (_txtTelefon, "Telefon zorunludur."), (_dtDogum, "Doğum tarihi zorunludur."),
                     (_txtSifre, "Şifre zorunludur."), (_txtSifreTekrar, "Şifre tekrarı zorunludur.")
                 })
        {
            _dogrulama.SetValidationRule(kontrol, new ConditionValidationRule
            {
                ConditionOperator = ConditionOperator.IsNotBlank,
                ErrorText = mesaj
            });
        }
        _dogrulama.ValidationMode = ValidationMode.Auto;
    }

    private void SifreGucuGoster()
    {
        var hata = Dogrulayici.SifreHatasi(_txtSifre.Text);
        _lblSifreGuc.Text = hata ?? "Şifre uygun.";
        _lblSifreGuc.Appearance.ForeColor = hata == null ? Color.SeaGreen : Color.IndianRed;
    }

    private static void SadeceRakam(object? sender, KeyPressEventArgs e)
    {
        if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true;
    }

    private void Kaydet()
    {
        if (!_dogrulama.Validate())
        {
            Mesaj.Uyari("Lütfen kırmızı ile işaretli alanları doldurun.");
            return;
        }

        var sonuc = _auth.HastaKayit(new HastaKayitDto
        {
            TcKimlikNo = _txtTc.Text.Trim(),
            Ad = _txtAd.Text,
            Soyad = _txtSoyad.Text,
            Eposta = _txtEposta.Text,
            Telefon = _txtTelefon.Text,
            DogumTarihi = _dtDogum.DateTime,
            Cinsiyet = _rgCinsiyet.EditValue as string ?? "K",
            KanGrubu = _cmbKan.Text,
            Adres = _memoAdres.Text,
            Sifre = _txtSifre.Text,
            SifreTekrar = _txtSifreTekrar.Text
        });

        if (!Mesaj.Sonuc(sonuc)) return;
        KayitliEposta = _txtEposta.Text.Trim().ToLowerInvariant();
        DialogResult = DialogResult.OK;
        Close();
    }
}
