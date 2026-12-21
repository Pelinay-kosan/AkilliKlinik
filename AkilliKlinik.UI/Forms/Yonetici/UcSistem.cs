using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.UI.Helpers;
using DevExpress.XtraEditors;

namespace AkilliKlinik.UI.Forms.Yonetici;

/// <summary>Sistem işlemleri: sunum öncesi demo verisini baştan yükleme.</summary>
public class UcSistem : UcTemel
{
    public UcSistem()
    {
        Dugme("Demo verisini sıfırla", Ikon.Yenile, Sifirla);

        var bilgi = new LabelControl
        {
            AllowHtmlString = true,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Dock = DockStyle.Top,
            Padding = new System.Windows.Forms.Padding(16),
            Text = "<size=+2><b>Demo verisini sıfırla</b></size><br><br>" +
                   "Veritabanı silinir ve Database klasöründeki scriptlerle baştan kurulur. " +
                   "Bugünün tarihine göre son 3 haftanın muayeneleri ve önümüzdeki haftanın randevuları yeniden üretilir; " +
                   "her poliklinikte o bölüme uygun şikâyet, bulgu, tanı ve notlar bulunur.<br><br>" +
                   "<color=Firebrick>Elle girilen tüm kayıtlar (yeni hastalar, randevular, muayeneler, semptom değişiklikleri) silinir.</color><br>" +
                   "Sunumdan hemen önce çalıştırmanız önerilir. Tüm demo kullanıcıların şifresi: <b>Demo123!</b>"
        };
        IcerikEkle(bilgi);
    }

    private void Sifirla()
    {
        if (!Mesaj.Onay("Veritabanı silinip demo verisiyle baştan kurulacak. Elle girilen tüm kayıtlar kaybolacak.\n\nDevam edilsin mi?", "Demo verisini sıfırla"))
            return;
        if (Program.VeritabaniKur(sifirla: true))
            Mesaj.Bilgi("Demo verisi yüklendi. Değişikliklerin tüm ekranlara yansıması için çıkış yapıp tekrar giriş yapmanız önerilir.");
    }

    public override void Yenile() { }
}
