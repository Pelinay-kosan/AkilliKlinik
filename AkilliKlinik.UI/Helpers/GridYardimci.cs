using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace AkilliKlinik.UI.Helpers;

/// <summary>Tüm listelerde aynı GridControl davranışı: arama paneli, otomatik filtre satırı, Excel/PDF dışa aktarma.</summary>
public static class GridYardimci
{
    public static GridControl Olustur(out GridView gv, bool duzenlenebilir = false)
    {
        var grid = new GridControl { Dock = DockStyle.Fill };
        gv = new GridView(grid);
        grid.MainView = gv;
        grid.ViewCollection.Add(gv);

        gv.OptionsBehavior.Editable = duzenlenebilir;
        gv.OptionsView.ShowGroupPanel = !duzenlenebilir;
        gv.OptionsView.ShowAutoFilterRow = !duzenlenebilir;
        gv.OptionsView.ColumnAutoWidth = true;
        gv.OptionsView.ShowIndicator = false;
        gv.OptionsFind.AlwaysVisible = !duzenlenebilir;
        gv.OptionsFind.FindNullPrompt = "Aramak için yazın...";
        gv.OptionsSelection.EnableAppearanceFocusedCell = duzenlenebilir;
        gv.GroupPanelText = "Gruplamak için bir sütun başlığını buraya sürükleyin";
        gv.RowHeight = 32;
        gv.OptionsView.ShowVerticalLines = DevExpress.Utils.DefaultBoolean.False;
        gv.Appearance.HeaderPanel.Font = Tema.Baslik(9.75f);
        gv.Appearance.HeaderPanel.Options.UseFont = true;
        gv.ColumnPanelRowHeight = 34;
        return grid;
    }

    /// <summary>Yalnızca verilen alanları, verilen sırayla ve başlıklarla gösterir.</summary>
    public static void Kolonlar(GridView gv, params (string Alan, string Baslik)[] kolonlar)
    {
        if (gv.Columns.Count == 0) gv.PopulateColumns();
        foreach (DevExpress.XtraGrid.Columns.GridColumn c in gv.Columns) c.Visible = false;
        int sira = 0;
        foreach (var (alan, baslik) in kolonlar)
        {
            // Grid henüz veriye bağlanmamışsa (ekran ilk açılırken) PopulateColumns kolon üretmez;
            // eksik kolonu alan adıyla kendimiz ekleriz, böylece Columns[alan] hiçbir zaman null olmaz.
            var c = gv.Columns.ColumnByFieldName(alan) ?? gv.Columns.AddField(alan);
            c.Caption = baslik;
            c.VisibleIndex = sira++;
        }
    }

    public static void TarihBicimi(GridView gv, string alan, string bicim = "dd.MM.yyyy HH:mm")
    {
        var c = gv.Columns.ColumnByFieldName(alan);
        if (c == null) return;
        c.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
        c.DisplayFormat.FormatString = bicim;
    }

    /// <summary>Kaydet penceresi açar; uzantıya göre Excel veya PDF olarak dışa aktarır.</summary>
    public static void DisaAktar(GridControl grid, string varsayilanAd)
    {
        using var dlg = new SaveFileDialog
        {
            Filter = "Excel dosyası (*.xlsx)|*.xlsx|PDF dosyası (*.pdf)|*.pdf",
            FileName = $"{varsayilanAd}_{DateTime.Now:yyyyMMdd_HHmm}"
        };
        if (dlg.ShowDialog() != DialogResult.OK) return;

        if (dlg.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            grid.ExportToPdf(dlg.FileName);
        else
            grid.ExportToXlsx(dlg.FileName);

        if (Mesaj.Onay("Dosya kaydedildi. Şimdi açılsın mı?"))
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(dlg.FileName) { UseShellExecute = true });
    }
}
