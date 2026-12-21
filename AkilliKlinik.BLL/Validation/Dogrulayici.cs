using System.Text.RegularExpressions;

namespace AkilliKlinik.BLL.Validation;

/// <summary>Kayıt ve profil formlarındaki alanların iş kuralları. Arayüz de aynı kuralları gösterir ama asıl kontrol buradadır.</summary>
public static partial class Dogrulayici
{
    /// <summary>
    /// T.C. kimlik numarası algoritması: 11 hane, ilk hane 0 olamaz,
    /// 10. hane = ((1,3,5,7,9. hanelerin toplamı × 7) − (2,4,6,8. hanelerin toplamı)) mod 10,
    /// 11. hane = ilk 10 hanenin toplamı mod 10.
    /// </summary>
    public static bool TcKimlikGecerliMi(string? tc)
    {
        if (tc is null || tc.Length != 11 || !tc.All(char.IsAsciiDigit) || tc[0] == '0') return false;
        var d = tc.Select(c => c - '0').ToArray();
        int tek = d[0] + d[2] + d[4] + d[6] + d[8];
        int cift = d[1] + d[3] + d[5] + d[7];
        int hane10 = ((tek * 7 - cift) % 10 + 10) % 10;
        int hane11 = d.Take(10).Sum() % 10;
        return d[9] == hane10 && d[10] == hane11;
    }

    public static bool EpostaGecerliMi(string? eposta)
        => !string.IsNullOrWhiteSpace(eposta) && EpostaRegex().IsMatch(eposta);

    /// <summary>05XXXXXXXXX biçiminde 11 haneli cep telefonu.</summary>
    public static bool TelefonGecerliMi(string? telefon)
        => telefon is not null && TelefonRegex().IsMatch(telefon);

    /// <summary>En az 8 karakter, en az bir harf ve bir rakam.</summary>
    public static string? SifreHatasi(string? sifre)
    {
        if (string.IsNullOrEmpty(sifre) || sifre.Length < 8) return "Şifre en az 8 karakter olmalıdır.";
        if (!sifre.Any(char.IsLetter)) return "Şifre en az bir harf içermelidir.";
        if (!sifre.Any(char.IsDigit)) return "Şifre en az bir rakam içermelidir.";
        return null;
    }

    /// <summary>Telefonu boşluk, parantez ve tirelerden arındırır; +90 / 90 ile başlıyorsa 0'a çevirir.</summary>
    public static string TelefonNormallestir(string telefon)
    {
        var rakamlar = new string(telefon.Where(char.IsAsciiDigit).ToArray());
        if (rakamlar.StartsWith("90") && rakamlar.Length == 12) rakamlar = "0" + rakamlar[2..];
        if (rakamlar.Length == 10 && rakamlar[0] == '5') rakamlar = "0" + rakamlar;
        return rakamlar;
    }

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]{2,}$")]
    private static partial Regex EpostaRegex();

    [GeneratedRegex(@"^05\d{9}$")]
    private static partial Regex TelefonRegex();
}
