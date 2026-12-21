namespace AkilliKlinik.Entities.Concrete;

/// <summary>Bir doktorun yanında staj yapan tıp öğrencisi. Kullanıcı hesabı Rol.Stajyer'dir.</summary>
public class Stajyer
{
    public int StajyerId { get; set; }
    public int KullaniciId { get; set; }
    public int DoktorId { get; set; }
    public string Okul { get; set; } = "";
    public string? Donem { get; set; }
    public DateTime BaslangicTarihi { get; set; }
}

/// <summary>Doktorun stajyeri hakkında aldığı not. İsteğe bağlı olarak bir hastaya (vakaya) bağlanır.</summary>
public class StajyerDoktorNotu
{
    public int NotId { get; set; }
    public int StajyerId { get; set; }
    public int? HastaId { get; set; }
    public string Konu { get; set; } = "";
    public string Icerik { get; set; } = "";
    public DateTime Tarih { get; set; }
}
