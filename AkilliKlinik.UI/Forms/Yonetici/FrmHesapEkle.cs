using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.Entities.Enums;
using AkilliKlinik.UI.Helpers;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraLayout;

namespace AkilliKlinik.UI.Forms.Yonetici;

/// <summary>Yöneticinin doktor, stajyer veya yeni yönetici (sekreter) hesabı açtığı pencere.</summary>
public class FrmHesapEkle : XtraForm
{
    /// <summary>Ekran ölçeği %100 değilse form ve içeriği bir kez ölçeklenir (bkz. Olcek).</summary>
    protected override void OnLoad(EventArgs e)
    {
        Olcek.FormuOlcekle(this);
        base.OnLoad(e);
    }

    private readonly bool _doktor;
    private readonly bool _stajyer;
    private readonly LookUpEdit _danisman = new();
    private readonly TextEdit _okul = new();
    private readonly ComboBoxEdit _donem = new();
    private readonly TextEdit _tc = new(), _ad = new(), _soyad = new(), _eposta = new(), _telefon = new(), _sifre = new();
    private readonly LookUpEdit _poliklinik = new();
    private readonly ComboBoxEdit _unvan = new();
    private readonly SpinEdit _sure = new();
    private readonly SimpleButton _kaydet = new() { Text = "Hesabı oluştur" };

    public FrmHesapEkle(bool doktor) : this(doktor ? Rol.Doktor : Rol.Yonetici) { }

    public FrmHesapEkle(Rol rol)
    {
        _doktor = rol == Rol.Doktor;
        _stajyer = rol == Rol.Stajyer;
        bool doktor = _doktor;
        Text = rol switch { Rol.Doktor => "Yeni doktor hesabı", Rol.Stajyer => "Yeni asistan hesabı", _ => "Yeni yönetici hesabı" };
        Size = new Size(520, doktor || _stajyer ? 560 : 440);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;

        _tc.Properties.MaxLength = 11;
        _telefon.Properties.NullValuePrompt = "05XXXXXXXXX";
        _sifre.Properties.NullValuePrompt = "İlk şifre (kullanıcı sonra değiştirebilir)";

        var lc = new LayoutControl { Dock = DockStyle.Fill };
        lc.Root.Padding = new DevExpress.XtraLayout.Utils.Padding(12);
        var ad = lc.Root.AddItem("Ad", _ad);
        lc.Root.AddItem("Soyad", _soyad, ad, DevExpress.XtraLayout.Utils.InsertType.Right);
        lc.Root.AddItem("T.C. Kimlik No", _tc);
        lc.Root.AddItem("E-posta", _eposta);
        lc.Root.AddItem("Telefon", _telefon);
        lc.Root.AddItem("İlk şifre", _sifre);

        if (doktor)
        {
            _poliklinik.Properties.DataSource = new YonetimManager().Poliklinikler();
            _poliklinik.Properties.DisplayMember = nameof(Poliklinik.Ad);
            _poliklinik.Properties.ValueMember = nameof(Poliklinik.PoliklinikId);
            _poliklinik.Properties.Columns.Add(new LookUpColumnInfo(nameof(Poliklinik.Ad), "Poliklinik"));
            _poliklinik.Properties.ShowHeader = false;
            _poliklinik.Properties.NullText = "Poliklinik seçin";

            _unvan.Properties.Items.AddRange(new[] { "Dr.", "Uzm. Dr.", "Op. Dr.", "Doç. Dr.", "Prof. Dr." });
            _unvan.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            _unvan.SelectedIndex = 1;

            _sure.Properties.MinValue = 5;
            _sure.Properties.MaxValue = 60;
            _sure.Properties.Increment = 5;
            _sure.Properties.IsFloatValue = false;
            _sure.EditValue = 15;

            lc.Root.AddItem("Poliklinik", _poliklinik);
            var u = lc.Root.AddItem("Unvan", _unvan);
            lc.Root.AddItem("Muayene süresi (dk)", _sure, u, DevExpress.XtraLayout.Utils.InsertType.Right);
        }

        if (_stajyer)
        {
            _danisman.Properties.DataSource = new YonetimManager().Doktorlar();
            _danisman.Properties.DisplayMember = nameof(DoktorListeDto.AdSoyad);
            _danisman.Properties.ValueMember = nameof(DoktorListeDto.DoktorId);
            _danisman.Properties.Columns.Add(new LookUpColumnInfo(nameof(DoktorListeDto.AdSoyad), "Doktor"));
            _danisman.Properties.Columns.Add(new LookUpColumnInfo(nameof(DoktorListeDto.Poliklinik), "Poliklinik"));
            _danisman.Properties.ShowHeader = false;
            _danisman.Properties.NullText = "Danışman doktor seçin";

            _okul.Properties.NullValuePrompt = "ör. Hacettepe Üniversitesi Tıp Fakültesi";
            _donem.Properties.Items.AddRange(new[] { "Dönem 4", "Dönem 5", "Dönem 6 (İntörn)" });
            _donem.SelectedIndex = 2;

            lc.Root.AddItem("Danışman doktor", _danisman);
            var o = lc.Root.AddItem("Okul / fakülte", _okul);
            lc.Root.AddItem("Dönem", _donem, o, DevExpress.XtraLayout.Utils.InsertType.Right);
        }

        lc.Root.AddItem(new EmptySpaceItem());
        var k = lc.Root.AddItem("", _kaydet);
        k.TextVisible = false;
        k.SizeConstraintsType = SizeConstraintsType.Custom;
        k.MinSize = k.MaxSize = new Size(0, 38);
        foreach (var item in lc.Root.Items.OfType<LayoutControlItem>()) item.TextLocation = Locations.Top;
        Controls.Add(lc);

        _kaydet.ImageOptions.SvgImage = Ikon.Svg(Ikon.Kaydet);
        Tema.BirincilDugme(_kaydet);
        _kaydet.Click += (_, _) => Kaydet();
        AcceptButton = _kaydet;
    }

    private void Kaydet()
    {
        var auth = new AuthManager();
        var sonuc = _stajyer
            ? auth.StajyerHesabiOlustur(new StajyerKayitDto
            {
                TcKimlikNo = _tc.Text, Ad = _ad.Text, Soyad = _soyad.Text, Eposta = _eposta.Text, Telefon = _telefon.Text,
                Sifre = _sifre.Text, DoktorId = _danisman.EditValue is int d ? d : 0, Okul = _okul.Text, Donem = _donem.Text
            })
            : _doktor
            ? auth.DoktorHesabiOlustur(new DoktorKayitDto
            {
                TcKimlikNo = _tc.Text, Ad = _ad.Text, Soyad = _soyad.Text, Eposta = _eposta.Text, Telefon = _telefon.Text,
                Sifre = _sifre.Text, PoliklinikId = _poliklinik.EditValue is int id ? id : 0,
                Unvan = _unvan.Text, MuayeneSuresiDk = Convert.ToByte(_sure.Value)
            })
            : auth.YoneticiHesabiOlustur(_tc.Text, _ad.Text, _soyad.Text, _eposta.Text, _telefon.Text, _sifre.Text);

        if (!Mesaj.Sonuc(sonuc)) return;
        DialogResult = DialogResult.OK;
        Close();
    }
}
