using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid.Localization;

namespace AkilliKlinik.UI.Helpers;

/// <summary>DevExpress'in kendi düğme ve mesaj metinlerini Türkçeleştirir (Tamam, İptal, Evet, Hayır ...).</summary>
public class TurkceYerellestirme : Localizer
{
    public static void Uygula()
    {
        Active = new TurkceYerellestirme();
        GridLocalizer.Active = new TurkceGridYerellestirme();
    }

    public override string GetLocalizedString(StringId id) => id switch
    {
        StringId.XtraMessageBoxOkButtonText => "Tamam",
        StringId.XtraMessageBoxCancelButtonText => "İptal",
        StringId.XtraMessageBoxYesButtonText => "Evet",
        StringId.XtraMessageBoxNoButtonText => "Hayır",
        StringId.XtraMessageBoxAbortButtonText => "Durdur",
        StringId.XtraMessageBoxRetryButtonText => "Yeniden dene",
        StringId.XtraMessageBoxIgnoreButtonText => "Yoksay",
        StringId.DateEditToday => "Bugün",
        StringId.DateEditClear => "Temizle",
        StringId.OK => "Tamam",
        StringId.Cancel => "İptal",
        _ => base.GetLocalizedString(id)
    };
}

/// <summary>Tablo (grid) arama çubuğu ve sütun menüsü metinlerini Türkçeleştirir.</summary>
public class TurkceGridYerellestirme : GridLocalizer
{
    public override string GetLocalizedString(GridStringId id) => id switch
    {
        GridStringId.FindControlFindButton => "Bul",
        GridStringId.FindControlClearButton => "Temizle",
        GridStringId.MenuColumnSortAscending => "Artan sırala",
        GridStringId.MenuColumnSortDescending => "Azalan sırala",
        GridStringId.MenuColumnClearSorting => "Sıralamayı kaldır",
        GridStringId.MenuColumnGroup => "Bu sütuna göre grupla",
        GridStringId.MenuColumnUnGroup => "Gruplamayı kaldır",
        GridStringId.MenuColumnColumnCustomization => "Sütun seçici",
        GridStringId.MenuColumnBestFit => "En uygun genişlik",
        GridStringId.MenuColumnBestFitAllColumns => "Tüm sütunlara en uygun genişlik",
        GridStringId.MenuColumnFilterEditor => "Filtre düzenleyici",
        _ => base.GetLocalizedString(id)
    };
}
