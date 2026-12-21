namespace AkilliKlinik.Entities.Concrete;

public class Semptom
{
    public int SemptomId { get; set; }
    public string Ad { get; set; } = "";
    public override string ToString() => Ad;
}

public class SemptomAnahtarKelime
{
    public int KelimeId { get; set; }
    public int SemptomId { get; set; }
    public string Kelime { get; set; } = "";
}

public class SemptomPoliklinik
{
    public int SemptomId { get; set; }
    public int PoliklinikId { get; set; }
    public byte Agirlik { get; set; }
}
