/* =============================================================
   07 - Reçete şablonları ve duyurular (güncelleme scripti)
   Tekrar tekrar çalıştırılabilir; uygulama açılışta kendiliğinden uygular.
   ============================================================= */
USE AkilliKlinikDB;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

/* Doktorun sık yazdığı reçeteleri tek tıkla eklemesi için şablonlar */
IF OBJECT_ID(N'dbo.ReceteSablonlari', N'U') IS NULL
CREATE TABLE dbo.ReceteSablonlari (
    SablonId         INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ReceteSablonlari PRIMARY KEY,
    DoktorId         INT            NOT NULL CONSTRAINT FK_Sablon_Doktorlar REFERENCES dbo.Doktorlar(DoktorId),
    Ad               NVARCHAR(80)   NOT NULL,
    OlusturmaTarihi  DATETIME2(0)   NOT NULL CONSTRAINT DF_Sablon_Olusturma DEFAULT (SYSDATETIME()),
    KullanimSayisi   INT            NOT NULL CONSTRAINT DF_Sablon_Kullanim DEFAULT (0),
    CONSTRAINT UQ_Sablon_DoktorAd UNIQUE (DoktorId, Ad)
);
GO
IF OBJECT_ID(N'dbo.ReceteSablonIlaclari', N'U') IS NULL
CREATE TABLE dbo.ReceteSablonIlaclari (
    SatirId        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ReceteSablonIlaclari PRIMARY KEY,
    SablonId       INT            NOT NULL CONSTRAINT FK_RSI_Sablon REFERENCES dbo.ReceteSablonlari(SablonId) ON DELETE CASCADE,
    IlacId         INT            NOT NULL CONSTRAINT FK_RSI_Ilaclar REFERENCES dbo.Ilaclar(IlacId),
    Doz            NVARCHAR(50)   NOT NULL,
    KullanimSekli  NVARCHAR(100)  NOT NULL,
    Adet           TINYINT        NOT NULL CONSTRAINT CK_RSI_Adet CHECK (Adet > 0),
    GunSayisi      TINYINT        NULL
);
GO

/* Yöneticinin tüm kullanıcılara veya bir role yayınladığı duyurular */
IF OBJECT_ID(N'dbo.Duyurular', N'U') IS NULL
CREATE TABLE dbo.Duyurular (
    DuyuruId              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Duyurular PRIMARY KEY,
    Baslik                NVARCHAR(120)  NOT NULL,
    Icerik                NVARCHAR(1000) NOT NULL,
    HedefRolId            TINYINT        NULL CONSTRAINT FK_Duyuru_Roller REFERENCES dbo.Roller(RolId),   -- NULL = herkes
    Onem                  TINYINT        NOT NULL CONSTRAINT DF_Duyuru_Onem DEFAULT (0)
                                         CONSTRAINT CK_Duyuru_Onem CHECK (Onem IN (0, 1, 2)),           -- 0 Bilgi, 1 Önemli, 2 Acil
    BaslangicTarihi       DATE           NOT NULL CONSTRAINT DF_Duyuru_Baslangic DEFAULT (CAST(SYSDATETIME() AS DATE)),
    BitisTarihi           DATE           NULL,
    AktifMi               BIT            NOT NULL CONSTRAINT DF_Duyuru_Aktif DEFAULT (1),
    OlusturanKullaniciId  INT            NOT NULL CONSTRAINT FK_Duyuru_Kullanicilar REFERENCES dbo.Kullanicilar(KullaniciId),
    OlusturmaTarihi       DATETIME2(0)   NOT NULL CONSTRAINT DF_Duyuru_Olusturma DEFAULT (SYSDATETIME()),
    CONSTRAINT CK_Duyuru_Tarih CHECK (BitisTarihi IS NULL OR BitisTarihi >= BaslangicTarihi)
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_IslemLoglari_Tarih')
    CREATE INDEX IX_IslemLoglari_Tarih ON dbo.IslemLoglari (Tarih DESC) INCLUDE (KullaniciId, Islem);
GO

/* ---------- Demo verisi ---------- */
DECLARE @mehmet INT = (SELECT d.DoktorId FROM dbo.Doktorlar d JOIN dbo.Kullanicilar k ON k.KullaniciId = d.KullaniciId
                       WHERE k.Eposta = N'mehmet.yilmaz@klinik.com');
IF @mehmet IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.ReceteSablonlari WHERE DoktorId = @mehmet)
BEGIN
    INSERT dbo.ReceteSablonlari (DoktorId, Ad, KullanimSayisi) VALUES
     (@mehmet, N'Üst solunum yolu enfeksiyonu', 12),
     (@mehmet, N'Gastrit / reflü', 8),
     (@mehmet, N'Ağrı - ateş', 15);

    INSERT dbo.ReceteSablonIlaclari (SablonId, IlacId, Doz, KullanimSekli, Adet, GunSayisi)
    SELECT s.SablonId, i.IlacId, v.Doz, v.Kullanim, v.Adet, v.Gun
    FROM (VALUES
        (N'Üst solunum yolu enfeksiyonu', N'Augmentin 1000 mg', N'1 tablet', N'Günde 2 kez, tok karnına', 1, 7),
        (N'Üst solunum yolu enfeksiyonu', N'Parol 500 mg',      N'1 tablet', N'Ateş olursa, günde en fazla 4 kez', 1, 5),
        (N'Üst solunum yolu enfeksiyonu', N'Desloratadin 5 mg', N'1 tablet', N'Günde 1 kez, akşam', 1, 10),
        (N'Gastrit / reflü',              N'Nexium 40 mg',      N'1 tablet', N'Sabah aç karnına', 2, 28),
        (N'Gastrit / reflü',              N'Metpamid 10 mg',    N'1 tablet', N'Yemeklerden önce, günde 3 kez', 1, 7),
        (N'Ağrı - ateş',                  N'Parol 500 mg',      N'1 tablet', N'Günde 3 kez', 1, 5),
        (N'Ağrı - ateş',                  N'Arveles 25 mg',     N'1 tablet', N'Ağrı olursa, günde en fazla 2 kez', 1, 5)
    ) v (Sablon, Ilac, Doz, Kullanim, Adet, Gun)
    JOIN dbo.ReceteSablonlari s ON s.DoktorId = @mehmet AND s.Ad = v.Sablon
    JOIN dbo.Ilaclar i ON i.Ad = v.Ilac;
END

DECLARE @yonetici INT = (SELECT TOP 1 KullaniciId FROM dbo.Kullanicilar WHERE RolId = 3 ORDER BY KullaniciId);
IF @yonetici IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Duyurular)
BEGIN
    INSERT dbo.Duyurular (Baslik, Icerik, HedefRolId, Onem, BaslangicTarihi, BitisTarihi, OlusturanKullaniciId) VALUES
     (N'Grip aşısı kampanyası', N'Ekim-Aralık döneminde 65 yaş üstü ve kronik hastalığı olan hastalarımız Dahiliye polikliniğinden randevu alarak ücretsiz grip aşısı olabilir.', 1, 1, DATEADD(DAY, -10, CAST(SYSDATETIME() AS DATE)), DATEADD(DAY, 45, CAST(SYSDATETIME() AS DATE)), @yonetici),
     (N'Yılbaşı çalışma saatleri', N'31 Aralık günü poliklinikler 13:00''e kadar hizmet verecektir. 1 Ocak resmî tatildir.', NULL, 0, DATEADD(DAY, -2, CAST(SYSDATETIME() AS DATE)), DATEADD(DAY, 25, CAST(SYSDATETIME() AS DATE)), @yonetici),
     (N'Sistem bakımı', N'Cumartesi 22:00-23:00 arasında planlı bakım yapılacaktır; bu sürede SMS hatırlatmaları gecikebilir.', 2, 2, CAST(SYSDATETIME() AS DATE), DATEADD(DAY, 6, CAST(SYSDATETIME() AS DATE)), @yonetici);
END
GO
