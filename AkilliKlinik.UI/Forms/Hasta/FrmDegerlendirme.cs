using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.UI.Helpers;
using DevExpress.XtraEditors;

namespace AkilliKlinik.UI.Forms.Hasta;

/// <summary>Tamamlanan randevu için memnuniyet puanı: 5 yıldız + isteğe bağlı yorum.</summary>
public class FrmDegerlendirme : XtraForm
{
    /// <summary>Ekran ölçeği %100 değilse form ve içeriği bir kez ölçeklenir (bkz. Olcek).</summary>
    protected override void OnLoad(EventArgs e)
    {
        Olcek.FormuOlcekle(this);
        base.OnLoad(e);
    }

    private readonly RandevuDetayDto _r;
    private readonly YildizSecici _yildiz = new();
    private readonly LabelControl _aciklama = new() { AutoSizeMode = LabelAutoSizeMode.None };
    private readonly MemoEdit _yorum = new();
    private readonly SimpleButton _gonder = new() { Text = "Gönder", Enabled = false };

    public FrmDegerlendirme(RandevuDetayDto r)
    {
        _r = r;
        Text = "Randevuyu değerlendir";
        Size = new Size(480, 430);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;

        var baslik = new ProfilBasligi { Dock = DockStyle.Top, Height = 104 };
        baslik.Ayarla(r.DoktorAdSoyad, $"{r.BaslangicZamani:d MMMM yyyy, HH:mm}  ·  {r.Poliklinik}", (Tema.Turuncu, Tema.Pembe));

        var govde = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 12, 20, 16) };
        var soru = new LabelControl { Text = "Muayeneden ne kadar memnun kaldınız?", Location = new Point(20, 10), AutoSizeMode = LabelAutoSizeMode.Horizontal };
        soru.Appearance.Font = Tema.Baslik(11f);
        _yildiz.Location = new Point(20, 38);
        _aciklama.Location = new Point(250, 50);
        _aciklama.Size = new Size(180, 22);
        _aciklama.Appearance.Font = Tema.Baslik(10.5f);
        _aciklama.Appearance.ForeColor = Color.FromArgb(220, 140, 20);
        _yildiz.Degisti += () => { _aciklama.Text = _yildiz.Aciklama; _gonder.Enabled = _yildiz.Puan > 0; };

        _yorum.Location = new Point(20, 96);
        _yorum.Size = new Size(420, 90);
        _yorum.Properties.MaxLength = HastaHizmetManager.YorumSiniri;
        _yorum.Properties.NullValuePrompt = "Eklemek istedikleriniz (isteğe bağlı)";

        _gonder.Location = new Point(320, 200);
        _gonder.Size = new Size(120, 36);
        _gonder.ImageOptions.SvgImage = Ikon.Svg(Ikon.Onay);
        Tema.BirincilDugme(_gonder);
        _gonder.Click += (_, _) => Gonder();
        var vazgec = new SimpleButton { Text = "Vazgeç", Location = new Point(210, 200), Size = new Size(100, 36), DialogResult = DialogResult.Cancel };

        govde.Controls.AddRange(new Control[] { soru, _yildiz, _aciklama, _yorum, _gonder, vazgec });
        Controls.Add(govde);
        Controls.Add(baslik);
        AcceptButton = _gonder;
        CancelButton = vazgec;
        Shown += (_, _) => _yildiz.Focus();
    }

    private void Gonder()
    {
        if (!Mesaj.Sonuc(new HastaHizmetManager().Degerlendir(_r.RandevuId, _yildiz.Puan, _yorum.Text))) return;
        DialogResult = DialogResult.OK;
        Close();
    }
}
