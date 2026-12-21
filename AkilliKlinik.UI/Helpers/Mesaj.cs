using DevExpress.XtraEditors;

namespace AkilliKlinik.UI.Helpers;

/// <summary>Tüm uygulamada aynı görünümde mesaj kutuları.</summary>
public static class Mesaj
{
    public static void Bilgi(string metin, string baslik = "Bilgi")
        => XtraMessageBox.Show(metin, baslik, MessageBoxButtons.OK, MessageBoxIcon.Information);

    public static void Uyari(string metin, string baslik = "Uyarı")
        => XtraMessageBox.Show(metin, baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public static void Hata(string metin, string baslik = "Hata")
        => XtraMessageBox.Show(metin, baslik, MessageBoxButtons.OK, MessageBoxIcon.Error);

    public static bool Onay(string metin, string baslik = "Onay")
        => XtraMessageBox.Show(metin, baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    /// <summary>BLL'den dönen sonucu gösterir; başarılıysa true döner.</summary>
    public static bool Sonuc(AkilliKlinik.BLL.Results.IslemSonucu sonuc, bool basariMesajiGoster = true)
    {
        if (!sonuc.Basarili) Uyari(sonuc.Mesaj);
        else if (basariMesajiGoster) Bilgi(sonuc.Mesaj);
        return sonuc.Basarili;
    }
}
