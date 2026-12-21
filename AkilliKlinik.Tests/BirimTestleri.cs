using AkilliKlinik.BLL.Security;
using AkilliKlinik.BLL.Validation;

namespace AkilliKlinik.Tests;

/// <summary>Veritabanı gerektirmeyen saf iş kuralı testleri.</summary>
public class SifreHasherTestleri
{
    [Fact]
    public void DogruSifre_Dogrulanir()
    {
        var (hash, salt) = SifreHasher.Olustur("Klinik2026!");
        Assert.True(SifreHasher.Dogrula("Klinik2026!", hash, salt));
    }

    [Fact]
    public void YanlisSifre_Reddedilir()
    {
        var (hash, salt) = SifreHasher.Olustur("Klinik2026!");
        Assert.False(SifreHasher.Dogrula("klinik2026!", hash, salt));
    }

    [Fact]
    public void AyniSifre_FarkliSaltIle_FarkliHashUretir()
    {
        var a = SifreHasher.Olustur("Demo123!");
        var b = SifreHasher.Olustur("Demo123!");
        Assert.NotEqual(a.Salt, b.Salt);
        Assert.NotEqual(a.Hash, b.Hash);
    }

    [Fact]
    public void DemoVerisindekiHash_CSharpIleDogrulanir()
    {
        // 04_BaslangicVerisi.sql içindeki yönetici kaydı (Python'da üretildi) C# PBKDF2 ile aynı sonucu vermeli
        Assert.True(SifreHasher.Dogrula("Demo123!", "BEzjgapLq7EDPrp7f3+rtOE3YiJMeo3SiVv/DG9MH3A=", "Hm1rJflGajXkcIyDLgc7/Q=="));
    }

    [Fact]
    public void BozukBase64_HataVermez_FalseDoner()
        => Assert.False(SifreHasher.Dogrula("x", "bozuk!!", "bozuk!!"));
}

public class DogrulayiciTestleri
{
    [Theory]
    [InlineData("10000000146", true)]   // demo yönetici
    [InlineData("30000000182", true)]   // demo hasta
    [InlineData("10000000147", false)]  // son hane yanlış
    [InlineData("01234567890", false)]  // 0 ile başlayamaz
    [InlineData("1234567890", false)]   // 10 hane
    [InlineData("1000000014a", false)]
    [InlineData(null, false)]
    public void TcKimlik(string? tc, bool beklenen) => Assert.Equal(beklenen, Dogrulayici.TcKimlikGecerliMi(tc));

    [Theory]
    [InlineData("0555 111 22 33", "05551112233")]
    [InlineData("+90 (555) 111-22-33", "05551112233")]
    [InlineData("5551112233", "05551112233")]
    public void Telefon_Normallestirilir(string girdi, string beklenen)
    {
        var sonuc = Dogrulayici.TelefonNormallestir(girdi);
        Assert.Equal(beklenen, sonuc);
        Assert.True(Dogrulayici.TelefonGecerliMi(sonuc));
    }

    [Theory]
    [InlineData("kisa1", false)]
    [InlineData("sadeceharf", false)]
    [InlineData("12345678", false)]
    [InlineData("Klinik2026", true)]
    public void SifreKurali(string sifre, bool gecerli) => Assert.Equal(gecerli, Dogrulayici.SifreHatasi(sifre) == null);

    [Theory]
    [InlineData("pelin.yildiz@klinik.com", true)]
    [InlineData("hasta@klinik", false)]
    [InlineData("hasta klinik.com", false)]
    public void Eposta(string eposta, bool gecerli) => Assert.Equal(gecerli, Dogrulayici.EpostaGecerliMi(eposta));
}
