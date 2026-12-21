namespace AkilliKlinik.Entities.Enums;

/// <summary>Kullanıcı rolleri. Değerler dbo.Roller tablosundaki RolId ile aynıdır.</summary>
public enum Rol : byte
{
    Hasta = 1,
    Doktor = 2,
    Yonetici = 3,
    Stajyer = 4
}

/// <summary>Randevu durumları. Değerler dbo.RandevuDurumlari tablosundaki DurumId ile aynıdır.</summary>
public enum RandevuDurum : byte
{
    Beklemede = 1,
    SmsGonderildi = 2,
    Onaylandi = 3,
    IptalEdildi = 4,
    Tamamlandi = 5,
    Gelmedi = 6
}

public enum SaglikBilgiTuru
{
    Kronik,
    Alerji
}

public enum SmsYaniti
{
    Geliyorum,
    Iptal
}
