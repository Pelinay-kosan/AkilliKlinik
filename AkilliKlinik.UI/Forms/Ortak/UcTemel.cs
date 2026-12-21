using AkilliKlinik.UI.Helpers;
using DevExpress.XtraEditors;

namespace AkilliKlinik.UI.Forms.Ortak;

/// <summary>Ekranlar için ortak taban: üstte düğme çubuğu, Yenile() ile veri yükleme.</summary>
public abstract class UcTemel : XtraUserControl, IYenilenebilir
{
    protected readonly FlowLayoutPanel DugmeCubugu = new()
    {
        Dock = DockStyle.Top,
        Height = 48,
        Padding = new System.Windows.Forms.Padding(8, 8, 8, 4),
        WrapContents = false,
        BackColor = Color.Transparent
    };

    protected UcTemel()
    {
        Controls.Add(DugmeCubugu);
    }

    /// <summary>İçerik kontrolünü düğme çubuğunun altına yerleştirir.</summary>
    protected void IcerikEkle(Control icerik)
    {
        icerik.Dock = DockStyle.Fill;
        Controls.Add(icerik);
        icerik.BringToFront();
    }

    protected SimpleButton Dugme(string metin, string ikon, Action tiklama)
    {
        var d = new SimpleButton { Text = metin, AutoSize = true, Height = 34, MinimumSize = new Size(0, 34) };
        d.ImageOptions.SvgImage = Ikon.Svg(ikon);
        d.ImageOptions.SvgImageSize = new Size(18, 18);
        d.Click += (_, _) =>
        {
            Cursor = Cursors.WaitCursor;
            try { tiklama(); }
            finally { Cursor = Cursors.Default; }
        };
        d.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
        DugmeCubugu.Controls.Add(d);
        return d;
    }

    public abstract void Yenile();
}
