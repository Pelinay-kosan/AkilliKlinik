namespace AkilliKlinik.BLL.Results;

/// <summary>
/// Arayüze dönen tüm işlemlerin standart sonucu. UI exception yakalamak yerine Basarili alanına bakar
/// ve Mesaj'ı kullanıcıya gösterir.
/// </summary>
public class IslemSonucu
{
    public bool Basarili { get; protected init; }
    public string Mesaj { get; protected init; } = "";

    public static IslemSonucu Tamam(string mesaj = "İşlem başarılı.") => new() { Basarili = true, Mesaj = mesaj };
    public static IslemSonucu Hata(string mesaj) => new() { Basarili = false, Mesaj = mesaj };
}

public class IslemSonucu<T> : IslemSonucu
{
    public T? Veri { get; private init; }

    public static IslemSonucu<T> Tamam(T veri, string mesaj = "İşlem başarılı.") => new() { Basarili = true, Mesaj = mesaj, Veri = veri };
    public new static IslemSonucu<T> Hata(string mesaj) => new() { Basarili = false, Mesaj = mesaj };
}
