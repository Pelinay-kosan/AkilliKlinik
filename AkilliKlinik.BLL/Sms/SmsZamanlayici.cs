using AkilliKlinik.BLL.Concrete;

namespace AkilliKlinik.BLL.Sms;

/// <summary>
/// Arka plan servisi: her dakika kontrol eder.
///  - Saat GonderimSaati'ni geçtiyse ve bugün henüz gönderilmediyse günün randevularına hatırlatma SMS'i yollar.
///  - Saat GunSonuSaati'ni geçtiyse gelmeyen randevuları 'Gelmedi' olarak işaretler.
/// Uygulama açıkken (yönetici paneli) çalışır. Sunumda beklememek için SMS ekranındaki "Şimdi gönder" düğmesi kullanılır.
/// </summary>
public sealed class SmsZamanlayici : IDisposable
{
    public TimeSpan GonderimSaati { get; set; } = new(8, 0, 0);
    public TimeSpan GunSonuSaati { get; set; } = new(19, 0, 0);

    public event EventHandler<string>? Calisti;

    private readonly SmsManager _sms;
    private readonly RandevuManager _randevu;
    private System.Threading.Timer? _timer;
    private DateTime _sonSmsGunu = DateTime.MinValue;
    private DateTime _sonGunSonu = DateTime.MinValue;
    private int _calisiyor;

    public SmsZamanlayici() : this(new SmsManager(), new RandevuManager()) { }

    public SmsZamanlayici(SmsManager sms, RandevuManager randevu)
    {
        _sms = sms;
        _randevu = randevu;
    }

    public void Baslat() => _timer = new System.Threading.Timer(_ => Kontrol(), null, TimeSpan.FromSeconds(5), TimeSpan.FromMinutes(1));

    public void Durdur() => _timer?.Change(Timeout.Infinite, Timeout.Infinite);

    public void Kontrol()
    {
        // Önceki tur bitmeden yenisi başlamasın
        if (Interlocked.Exchange(ref _calisiyor, 1) == 1) return;
        try
        {
            var simdi = DateTime.Now;
            if (simdi.TimeOfDay >= GonderimSaati && _sonSmsGunu != simdi.Date)
            {
                var sonuc = _sms.HatirlatmalariGonder(simdi.Date);
                if (sonuc.Basarili) _sonSmsGunu = simdi.Date;
                Calisti?.Invoke(this, sonuc.Mesaj);
            }
            if (simdi.TimeOfDay >= GunSonuSaati && _sonGunSonu != simdi.Date)
            {
                var sonuc = _randevu.GelmeyenleriIsaretle();
                if (sonuc.Basarili) _sonGunSonu = simdi.Date;
                Calisti?.Invoke(this, sonuc.Mesaj);
            }
        }
        finally
        {
            Interlocked.Exchange(ref _calisiyor, 0);
        }
    }

    public void Dispose() => _timer?.Dispose();
}
