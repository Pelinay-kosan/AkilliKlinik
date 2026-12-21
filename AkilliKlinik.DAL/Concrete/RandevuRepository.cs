using System.Data;
using AkilliKlinik.DAL.Abstract;
using AkilliKlinik.DAL.Infrastructure;
using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.Entities.Enums;
using Microsoft.Data.SqlClient;

namespace AkilliKlinik.DAL.Concrete;

public class RandevuRepository : IRandevuRepository
{
    public List<MusaitSlotDto> MusaitSlotlar(int doktorId, DateTime tarih)
        => DbHelper.Listele<MusaitSlotDto>("dbo.sp_MusaitSlotlar",
            new { DoktorId = doktorId, Tarih = tarih.Date }, CommandType.StoredProcedure);

    public int Olustur(int hastaId, int doktorId, DateTime baslangic, string? sikayet, int? onerilenPoliklinikId)
    {
        try
        {
            using var b = DbHelper.BaglantiAc();
            using var komut = DbHelper.KomutOlustur(b, null, "dbo.sp_RandevuOlustur", new
            {
                HastaId = hastaId,
                DoktorId = doktorId,
                BaslangicZamani = baslangic,
                Sikayet = sikayet,
                OnerilenPoliklinikId = onerilenPoliklinikId
            }, CommandType.StoredProcedure);

            var cikti = komut.Parameters.Add("@RandevuId", SqlDbType.Int);
            cikti.Direction = ParameterDirection.Output;
            komut.ExecuteNonQuery();
            return (int)cikti.Value;
        }
        catch (SqlException ex)
        {
            throw new VeriTabaniHatasi(ex.Number, ex.Message, ex);
        }
    }

    public Randevu? GetirIdIle(int randevuId)
        => DbHelper.Getir<Randevu>("SELECT * FROM dbo.Randevular WHERE RandevuId = @randevuId", new { randevuId });

    public RandevuDetayDto? GetirDetay(int randevuId)
        => DbHelper.Getir<RandevuDetayDto>("SELECT * FROM dbo.vw_RandevuDetay WHERE RandevuId = @randevuId", new { randevuId });

    public List<RandevuDetayDto> HastaRandevulari(int hastaId)
        => DbHelper.Listele<RandevuDetayDto>(
            "SELECT * FROM dbo.vw_RandevuDetay WHERE HastaId = @hastaId ORDER BY BaslangicZamani DESC", new { hastaId });

    public List<RandevuDetayDto> DoktorRandevulari(int doktorId, DateTime baslangic, DateTime bitis)
        => DbHelper.Listele<RandevuDetayDto>(@"
            SELECT * FROM dbo.vw_RandevuDetay
            WHERE DoktorId = @doktorId AND BaslangicZamani >= @baslangic AND BaslangicZamani < @bitis
            ORDER BY BaslangicZamani", new { doktorId, baslangic, bitis });

    public List<RandevuDetayDto> Listele(DateTime baslangic, DateTime bitis, int? poliklinikId = null, RandevuDurum? durum = null)
        => DbHelper.Listele<RandevuDetayDto>(@"
            SELECT * FROM dbo.vw_RandevuDetay
            WHERE BaslangicZamani >= @baslangic AND BaslangicZamani < @bitis
              AND (@poliklinikId IS NULL OR PoliklinikId = @poliklinikId)
              AND (@durum IS NULL OR DurumId = @durum)
            ORDER BY BaslangicZamani DESC
            OPTION (RECOMPILE)", new { baslangic, bitis, poliklinikId, durum });

    public void DurumGuncelle(int randevuId, RandevuDurum durum, string? iptalNedeni = null)
        => DbHelper.Calistir(@"
            UPDATE dbo.Randevular
               SET DurumId = @durum, IptalNedeni = ISNULL(@iptalNedeni, IptalNedeni), GuncellemeTarihi = SYSDATETIME()
             WHERE RandevuId = @randevuId", new { randevuId, durum, iptalNedeni });

    public int GelmeyenleriIsaretle()
        => DbHelper.Skaler<int>("dbo.sp_GelmeyenleriIsaretle", null, CommandType.StoredProcedure);

    public List<RandevuDetayDto> SmsBekleyenler(DateTime gun)
        => DbHelper.Listele<RandevuDetayDto>(@"
            SELECT * FROM dbo.vw_RandevuDetay
            WHERE CAST(BaslangicZamani AS DATE) = @gun AND DurumId = 1 AND BaslangicZamani > SYSDATETIME()
            ORDER BY BaslangicZamani", new { gun = gun.Date });
}
