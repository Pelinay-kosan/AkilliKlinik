using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.Entities.Enums;

namespace AkilliKlinik.BLL.Security;

/// <summary>Giriş yapan kullanıcının bilgileri. Uygulama boyunca tek bir oturum vardır.</summary>
public static class Oturum
{
    public static Kullanici? Kullanici { get; private set; }
    public static int? HastaId { get; private set; }
    public static int? DoktorId { get; private set; }
    public static int? StajyerId { get; private set; }

    public static bool AcikMi => Kullanici != null;
    public static Rol? Rol => Kullanici?.RolId;
    public static string AdSoyad => Kullanici?.AdSoyad ?? "";

    internal static void Ac(Kullanici kullanici, int? hastaId, int? doktorId, int? stajyerId = null)
    {
        Kullanici = kullanici;
        HastaId = hastaId;
        DoktorId = doktorId;
        StajyerId = stajyerId;
    }

    public static void Kapat()
    {
        Kullanici = null;
        HastaId = null;
        DoktorId = null;
        StajyerId = null;
    }

    /// <summary>İşlemi yalnızca verilen rollerin yapabilmesini sağlar (arayüz atlatılsa bile BLL'de kontrol edilir).</summary>
    public static void YetkiGerekli(params Rol[] roller)
    {
        if (Kullanici == null)
            throw new YetkisizIslemException("Bu işlem için giriş yapmalısınız.");
        if (roller.Length > 0 && !roller.Contains(Kullanici.RolId))
            throw new YetkisizIslemException("Bu işlem için yetkiniz yok.");
    }
}

public class YetkisizIslemException : Exception
{
    public YetkisizIslemException(string mesaj) : base(mesaj) { }
}
