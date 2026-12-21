using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.UI.Helpers;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using DevExpress.XtraLayout.Utils;

namespace AkilliKlinik.UI.Forms.Ortak;

public class UcSifreDegistir : XtraUserControl
{
    private readonly TextEdit _eski = Sifre();
    private readonly TextEdit _yeni = Sifre();
    private readonly TextEdit _tekrar = Sifre();
    private readonly SimpleButton _btn = new() { Text = "Şifreyi değiştir" };

    public UcSifreDegistir()
    {
        var lc = new LayoutControl { Dock = DockStyle.Fill };
        lc.Root.Padding = new DevExpress.XtraLayout.Utils.Padding(24);
        var grup = lc.Root.AddGroup("Şifre değiştir");
        foreach (var (etiket, kontrol) in new (string, Control)[] { ("Mevcut şifre", _eski), ("Yeni şifre", _yeni), ("Yeni şifre (tekrar)", _tekrar) })
            grup.AddItem(etiket, kontrol).TextLocation = Locations.Top;
        var b = grup.AddItem("", _btn);
        b.TextVisible = false;
        b.SizeConstraintsType = SizeConstraintsType.Custom;
        b.MinSize = b.MaxSize = new Size(180, 36);
        grup.AddItem(new EmptySpaceItem());
        lc.Root.AddItem(new EmptySpaceItem(), grup, InsertType.Right);
        lc.Root.AddItem(new EmptySpaceItem());
        Controls.Add(lc);

        _btn.ImageOptions.SvgImage = Ikon.Svg(Ikon.Sifre);
        Tema.BirincilDugme(_btn);
        _btn.Click += (_, _) =>
        {
            if (Mesaj.Sonuc(new AuthManager().SifreDegistir(_eski.Text, _yeni.Text, _tekrar.Text)))
                _eski.Text = _yeni.Text = _tekrar.Text = "";
        };
    }

    private static TextEdit Sifre()
    {
        var t = new TextEdit();
        t.Properties.UseSystemPasswordChar = true;
        return t;
    }
}
