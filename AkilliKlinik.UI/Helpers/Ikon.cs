using DevExpress.Utils.Svg;

namespace AkilliKlinik.UI.Helpers;

/// <summary>DevExpress'in hazır SVG ikon kütüphanesinden ikon alır. Yol bulunamazsa ikon olmadan devam edilir.</summary>
public static class Ikon
{
    public static SvgImage? Svg(string yol)
    {
        // "a.svg|b.svg": ilk bulunan aday kullanılır, sürümde olmayan ikon yüzünden boş kutu kalmaz
        foreach (var parca in yol.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            foreach (var aday in new[] { parca, parca.Replace(" ", "%20"), parca.Replace("%20", " ") })
            {
                try
                {
                    var svg = DevExpress.Images.ImageResourceCache.Default.GetSvgImage(aday);
                    if (svg != null) return svg;
                }
                catch { }
            }
        }
        return null;
    }

    public const string Randevu = "svgimages/scheduling/today.svg";
    public const string Takvim = "svgimages/scheduling/calendar.svg";
    public const string Liste = "svgimages/business objects/bo_task.svg";
    public const string Kullanici = "svgimages/business objects/bo_employee.svg";
    public const string Kullanicilar = "svgimages/business objects/bo_user.svg|svgimages/business objects/bo_employee.svg";
    public const string Saglik = "svgimages/outlook inspired/doctor.svg";
    public const string Grafik = "svgimages/chart/chart.svg";
    public const string Ayar = "svgimages/setup/properties.svg";
    public const string Sifre = "svgimages/icon builder/security_key.svg";
    public const string Sms = "svgimages/icon builder/actions_send.svg";
    public const string Bina = "svgimages/business objects/bo_organization.svg";
    public const string Arama = "svgimages/icon builder/actions_zoom.svg";
    public const string Ekle = "svgimages/icon builder/actions_add.svg";
    public const string Sil = "svgimages/icon builder/actions_delete.svg";
    public const string Kaydet = "svgimages/save/save.svg";
    public const string Yenile = "svgimages/icon builder/actions_refresh.svg";
    public const string Excel = "svgimages/export/exporttoxlsx.svg";
    public const string Pdf = "svgimages/export/exporttopdf.svg";
    public const string Onay = "svgimages/icon builder/actions_checkcircled.svg";
    public const string Iptal = "svgimages/icon builder/actions_deletecircled.svg";
    public const string Tema = "svgimages/icon builder/actions_palette.svg";
    public const string YapayZeka = "svgimages/icon builder/actions_lightning.svg|svgimages/icon builder/actions_lightbulb.svg|svgimages/icon builder/actions_star.svg|svgimages/icon builder/actions_info.svg|svgimages/setup/properties.svg";
    public const string Zil = "svgimages/icon builder/actions_bell.svg";
    public const string Ev = "svgimages/icon builder/actions_home.svg";
    public const string Cikis = "svgimages/icon builder/actions_arrow4left.svg";
}
