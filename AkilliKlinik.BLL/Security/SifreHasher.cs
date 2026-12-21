using System.Security.Cryptography;
using System.Text;

namespace AkilliKlinik.BLL.Security;

/// <summary>
/// Şifreler asla düz metin saklanmaz. Her kullanıcıya 16 baytlık rastgele salt üretilir ve
/// PBKDF2 (HMAC-SHA256, 100.000 tur) ile 32 baytlık hash hesaplanır. İkisi de Base64 olarak saklanır.
/// Tur sayısı, kaba kuvvet saldırısını her deneme için yavaşlatır; salt, aynı şifrelerin aynı hash'i üretmesini engeller.
/// </summary>
public static class SifreHasher
{
    public const int TurSayisi = 100_000;
    private const int SaltBoyutu = 16;
    private const int HashBoyutu = 32;

    public static (string Hash, string Salt) Olustur(string sifre)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltBoyutu);
        var hash = Hesapla(sifre, salt);
        return (Convert.ToBase64String(hash), Convert.ToBase64String(salt));
    }

    public static bool Dogrula(string sifre, string kayitliHash, string kayitliSalt)
    {
        try
        {
            var salt = Convert.FromBase64String(kayitliSalt);
            var beklenen = Convert.FromBase64String(kayitliHash);
            var hesaplanan = Hesapla(sifre, salt);
            // Sabit süreli karşılaştırma: zamanlama saldırısını önler
            return CryptographicOperations.FixedTimeEquals(hesaplanan, beklenen);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static byte[] Hesapla(string sifre, byte[] salt)
        => Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(sifre), salt, TurSayisi, HashAlgorithmName.SHA256, HashBoyutu);
}
