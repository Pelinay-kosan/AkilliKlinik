using System.Data;
using AkilliKlinik.DAL.Abstract;
using AkilliKlinik.DAL.Infrastructure;
using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.Entities.Dtos;

namespace AkilliKlinik.DAL.Concrete;

public class TriyajRepository : ITriyajRepository
{
    public List<TriyajSonucDto> Oner(string sikayetMetni)
        => DbHelper.Listele<TriyajSonucDto>("dbo.sp_TriyajOner", new { Metin = sikayetMetni }, CommandType.StoredProcedure);

    public List<Semptom> Semptomlar()
        => DbHelper.Listele<Semptom>("SELECT * FROM dbo.Semptomlar ORDER BY Ad");

    public List<SemptomAnahtarKelime> AnahtarKelimeler(int semptomId)
        => DbHelper.Listele<SemptomAnahtarKelime>(
            "SELECT * FROM dbo.SemptomAnahtarKelimeleri WHERE SemptomId = @semptomId ORDER BY Kelime", new { semptomId });

    public List<SemptomPoliklinik> Eslesmeler(int semptomId)
        => DbHelper.Listele<SemptomPoliklinik>(
            "SELECT * FROM dbo.SemptomPoliklinik WHERE SemptomId = @semptomId ORDER BY Agirlik DESC", new { semptomId });

    public int SemptomEkle(string ad)
        => DbHelper.Skaler<int>("INSERT dbo.Semptomlar (Ad) VALUES (@ad); SELECT CAST(SCOPE_IDENTITY() AS INT);", new { ad });

    public void SemptomSil(int semptomId)
        => DbHelper.Calistir("DELETE dbo.Semptomlar WHERE SemptomId = @semptomId", new { semptomId });

    public void SemptomTanimKaydet(int semptomId, IEnumerable<string> kelimeler, IEnumerable<SemptomPoliklinik> eslesmeler)
        => DbHelper.Transaction((b, tx) =>
        {
            DbHelper.Calistir(b, tx, "DELETE dbo.SemptomAnahtarKelimeleri WHERE SemptomId = @semptomId", new { semptomId });
            DbHelper.Calistir(b, tx, "DELETE dbo.SemptomPoliklinik WHERE SemptomId = @semptomId", new { semptomId });
            foreach (var kelime in kelimeler)
                DbHelper.Calistir(b, tx, "INSERT dbo.SemptomAnahtarKelimeleri (SemptomId, Kelime) VALUES (@semptomId, @kelime)",
                    new { semptomId, kelime });
            foreach (var e in eslesmeler)
                DbHelper.Calistir(b, tx, "INSERT dbo.SemptomPoliklinik (SemptomId, PoliklinikId, Agirlik) VALUES (@semptomId, @PoliklinikId, @Agirlik)",
                    new { semptomId, e.PoliklinikId, e.Agirlik });
            return 0;
        });
}
