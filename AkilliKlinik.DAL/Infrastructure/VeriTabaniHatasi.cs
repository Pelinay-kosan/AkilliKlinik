namespace AkilliKlinik.DAL.Infrastructure;

/// <summary>
/// DAL dışına SqlException sızdırmamak için kullanılan hata tipi.
/// Kod: SQL hata numarası (50001-50012 saklı yordam iş kuralları, 2601/2627 UNIQUE ihlali, 547 FK ihlali).
/// </summary>
public class VeriTabaniHatasi : Exception
{
    public int Kod { get; }

    public VeriTabaniHatasi(int kod, string mesaj, Exception? ic = null) : base(mesaj, ic)
    {
        Kod = kod;
    }

    /// <summary>Saklı yordamın THROW ile fırlattığı, kullanıcıya gösterilebilir iş kuralı hatası mı?</summary>
    public bool IsKuraliHatasi => Kod >= 50000;
    public bool BenzersizlikIhlali => Kod is 2601 or 2627;
    public bool IliskiIhlali => Kod == 547;
}
