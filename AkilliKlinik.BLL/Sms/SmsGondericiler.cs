namespace AkilliKlinik.BLL.Sms;

/// <summary>
/// SMS sağlayıcı soyutlaması. Projede simülasyon sağlayıcısı kullanılır; gerçek bir SMS firmasına geçmek için
/// bu arayüzü uygulayan tek bir sınıf yazmak yeterlidir (iş mantığı değişmez).
/// </summary>
public interface ISmsGonderici
{
    bool Gonder(string telefon, string mesaj);
}

public class SmsGonderildiEventArgs : EventArgs
{
    public string Telefon { get; init; } = "";
    public string Mesaj { get; init; } = "";
    public DateTime Zaman { get; init; } = DateTime.Now;
}

/// <summary>
/// Gerçek SMS göndermez; mesajı bir olay (event) ile yayınlar. SMS Simülasyon Ekranı bu olaya abone olup
/// mesajı telefon görünümünde gösterir. Tek örnek (singleton) olduğu için tüm uygulama aynı "telefonu" dinler.
/// </summary>
public sealed class SimuleSmsGonderici : ISmsGonderici
{
    public static SimuleSmsGonderici Ornek { get; } = new();
    private SimuleSmsGonderici() { }

    public event EventHandler<SmsGonderildiEventArgs>? SmsGonderildi;

    public bool Gonder(string telefon, string mesaj)
    {
        SmsGonderildi?.Invoke(this, new SmsGonderildiEventArgs { Telefon = telefon, Mesaj = mesaj });
        return true;
    }
}
