namespace AkilliKlinik.UI.Forms.Ortak;

/// <summary>
/// Her menü ekranının bir cümlelik açıklaması. Menü ipuçlarında, ekran aramasında ve
/// Ana sayfadaki kısayol kutucuklarında aynı metin kullanılır; kullanıcı "bu ne işe yarar" diye aramaz.
/// </summary>
public static class EkranRehberi
{
    private static readonly Dictionary<string, string> Aciklamalar = new()
    {
        ["Ana sayfa"] = "Günün özeti ve sık kullanılan işlemler",
        ["Şikayetimi yaz, randevu al"] = "Şikâyetinizi yazın, sistem uygun polikliniği ve boş saatleri önersin",
        ["Randevularım"] = "Randevularınızı görün, iptal edin, tamamlananları puanlayın; bekleme listenizi takip edin",
        ["Sağlık bilgilerim"] = "Kronik hastalık ve alerjilerinizi doktorunuz için kaydedin",
        ["Takvimim"] = "Haftalık randevu takviminiz; randevuya çift tıklayıp muayeneye başlayın",
        ["Bugünkü hastalarım"] = "Bugün sırası gelen hastalar ve SMS onay durumları",
        ["Dashboard"] = "Grafiklerle randevu, poliklinik yoğunluğu ve gelmeme oranları",
        ["Randevular"] = "Tüm randevuları filtreleyin, Excel veya PDF olarak dışa aktarın",
        ["SMS simülasyonu"] = "Hatırlatma SMS'lerini gönderin, hasta yanıtlarını canlı izleyin",
        ["Kullanıcılar"] = "Hasta, doktor ve yönetici hesaplarını yönetin",
        ["Doktorlar ve çalışma saatleri"] = "Doktor bilgileri, haftalık çalışma saatleri ve izinler",
        ["Poliklinikler"] = "Poliklinikleri ekleyin, düzenleyin, pasife alın",
        ["Semptom eşleştirme"] = "Akıllı triyajın hangi şikâyeti hangi polikliniğe yönlendireceğini ayarlayın",
        ["Yapay zekâ ayarı"] = "Gemini anahtarını girin; triyaj ve muayene özeti yapay zekâyla çalışsın",
        ["Demo verisini sıfırla"] = "Veritabanını sunum için örnek verilerle baştan kurun",
        ["Sağlık geçmişim"] = "Tüm muayeneleriniz, tanılarınız ve reçete raporlarınız tek bir zaman çizelgesinde",
        ["Hasta ara"] = "Ad, T.C. veya telefonla hasta bulun; geçmişini, alerjilerini ve randevularını görün",
        ["Haftalık özetim"] = "Haftanızın randevuları, en sık tanılar ve hasta memnuniyeti grafiklerle",
        ["Duyurular"] = "Hastalara, doktorlara veya herkese ana sayfada görünen duyurular yayınlayın",
        ["İşlem kaydı"] = "Kim, ne zaman, ne yaptı: girişler, randevular, hesap işlemleri",
        ["Asistanlarım"] = "Asistanlarınızın yanına konu ve vaka bazlı notlar alın",
        ["Hasta dosyaları"] = "Danışman doktorunun hastalarını incele, her hasta için çalışma notu tut",
        ["Danışmanımın notları"] = "Danışman doktorunun senin için yazdığı geri bildirimler ve ödevler",
        ["Şifre değiştir"] = "Hesabınızın şifresini güncelleyin"
    };

    public static string Aciklama(string ekran) => Aciklamalar.TryGetValue(ekran, out var a) ? a : "";
}
