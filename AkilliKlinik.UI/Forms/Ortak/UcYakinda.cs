using DevExpress.XtraEditors;

namespace AkilliKlinik.UI.Forms.Ortak;

/// <summary>Henüz yazılmamış ekranlar için geçici yer tutucu.</summary>
public class UcYakinda : XtraUserControl
{
    public UcYakinda(string aciklama)
    {
        var lbl = new LabelControl
        {
            Text = aciklama,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        lbl.Appearance.Font = new Font("Segoe UI", 13f);
        lbl.Appearance.ForeColor = Color.Gray;
        lbl.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        lbl.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        Controls.Add(lbl);
    }
}
