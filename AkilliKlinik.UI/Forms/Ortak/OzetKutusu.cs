using AkilliKlinik.UI.Helpers;
using DevExpress.XtraEditors;

namespace AkilliKlinik.UI.Forms.Ortak;

/// <summary>Degrade KPI kutucuğu (başlık, sayaçla büyüyen değer, alt açıklama, ikon). Dashboard ve özet ekranları kullanır.</summary>
public static class OzetKutusu
{
    public static Kart Olustur(string baslik, string deger, string alt, (Color Bas, Color Son) gradyan, string ikon, int genislik = 236)
    {
        var k = new Kart { Size = new Size(genislik, 136), UstVurgu = false, VurguRengi = gradyan.Bas, Gradyan = gradyan };
        var lb = new LabelControl { Text = baslik, Location = new Point(18, 20), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(genislik - 36, 20), BackColor = Color.Transparent };
        lb.Appearance.Font = Tema.Baslik(9.5f);
        lb.Appearance.ForeColor = Color.FromArgb(240, 248, 252);
        var ld = new LabelControl { Location = new Point(18, 44), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(genislik - 80, 44), BackColor = Color.Transparent };
        ld.Appearance.Font = Tema.Baslik(deger.Length > 9 ? 16f : 24f);
        ld.Appearance.ForeColor = Color.White;
        var la = new LabelControl { Text = alt, Location = new Point(18, 94), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(genislik - 36, 30), BackColor = Color.Transparent };
        la.Appearance.Font = Tema.Yazi(8.5f);
        la.Appearance.ForeColor = Color.FromArgb(228, 240, 246);
        la.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        var ic = new IkonDairesi { Location = new Point(genislik - 60, 46), Size = new Size(40, 40), Renk = Color.White, Ikon = ikon };
        k.Controls.AddRange(new Control[] { lb, ld, la, ic });
        Animasyon.Say(ld, deger);
        return k;
    }
}
