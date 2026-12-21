using AkilliKlinik.BLL.Results;
using AkilliKlinik.BLL.Security;
using AkilliKlinik.DAL.Infrastructure;

namespace AkilliKlinik.BLL.Concrete;

/// <summary>Tüm manager'lar için ortak hata yönetimi: hatalar kullanıcıya anlaşılır mesaj olarak döner.</summary>
public abstract class ManagerTemel
{
    protected static IslemSonucu<T> Calistir<T>(Func<IslemSonucu<T>> islem)
    {
        try { return islem(); }
        catch (Exception ex) { return IslemSonucu<T>.Hata(HataMesaji(ex)); }
    }

    protected static IslemSonucu Calistir(Func<IslemSonucu> islem)
    {
        try { return islem(); }
        catch (Exception ex) { return IslemSonucu.Hata(HataMesaji(ex)); }
    }

    public static string HataMesaji(Exception ex) => ex switch
    {
        YetkisizIslemException y => y.Message,
        VeriTabaniHatasi { IsKuraliHatasi: true } v => v.Message,          // saklı yordamın Türkçe mesajı
        VeriTabaniHatasi { BenzersizlikIhlali: true } => "Aynı bilgilere sahip bir kayıt zaten var; tekrar eden bir değer girilmiş olabilir.",
        VeriTabaniHatasi { IliskiIhlali: true } => "Bu kayıt başka kayıtlarla ilişkili olduğu için işlem yapılamadı.",
        VeriTabaniHatasi v => "Veritabanı hatası: " + v.Message,
        _ => "Beklenmeyen hata: " + ex.Message
    };
}
