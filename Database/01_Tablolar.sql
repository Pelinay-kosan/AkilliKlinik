/* =============================================================
   Akıllı Klinik Yönetim Sistemi - 01 Tablolar
   Çalıştırma sırası: 01 -> 02 -> 03 -> 04
   ============================================================= */
IF DB_ID(N'AkilliKlinikDB') IS NULL
    CREATE DATABASE AkilliKlinikDB COLLATE Turkish_CI_AS;
GO
USE AkilliKlinikDB;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/* ---------- 1. Kimlik ve roller ---------- */
CREATE TABLE dbo.Roller (
    RolId    TINYINT       NOT NULL CONSTRAINT PK_Roller PRIMARY KEY,
    RolAdi   NVARCHAR(30)  NOT NULL CONSTRAINT UQ_Roller_RolAdi UNIQUE
);

CREATE TABLE dbo.Kullanicilar (
    KullaniciId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Kullanicilar PRIMARY KEY,
    TcKimlikNo       CHAR(11)       NOT NULL CONSTRAINT UQ_Kullanicilar_Tc UNIQUE,
    Ad               NVARCHAR(50)   NOT NULL,
    Soyad            NVARCHAR(50)   NOT NULL,
    Eposta           NVARCHAR(100)  NOT NULL CONSTRAINT UQ_Kullanicilar_Eposta UNIQUE,
    Telefon          VARCHAR(15)    NOT NULL,
    SifreHash        VARCHAR(100)   NOT NULL,   -- Base64, PBKDF2-SHA256
    SifreSalt        VARCHAR(50)    NOT NULL,   -- Base64, 16 bayt
    RolId            TINYINT        NOT NULL CONSTRAINT FK_Kullanicilar_Roller REFERENCES dbo.Roller(RolId),
    AktifMi          BIT            NOT NULL CONSTRAINT DF_Kullanicilar_Aktif DEFAULT (1),
    OlusturmaTarihi  DATETIME2(0)   NOT NULL CONSTRAINT DF_Kullanicilar_Olusturma DEFAULT (SYSDATETIME()),
    SonGirisTarihi   DATETIME2(0)   NULL,
    CONSTRAINT CK_Kullanicilar_Tc CHECK (TcKimlikNo NOT LIKE '%[^0-9]%' AND LEFT(TcKimlikNo,1) <> '0')
);

CREATE TABLE dbo.IslemLoglari (
    LogId        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_IslemLoglari PRIMARY KEY,
    KullaniciId  INT            NULL CONSTRAINT FK_IslemLoglari_Kullanicilar REFERENCES dbo.Kullanicilar(KullaniciId),
    Islem        NVARCHAR(50)   NOT NULL,
    Detay        NVARCHAR(500)  NULL,
    Tarih        DATETIME2(0)   NOT NULL CONSTRAINT DF_IslemLoglari_Tarih DEFAULT (SYSDATETIME())
);

/* ---------- 2. Hasta ---------- */
CREATE TABLE dbo.Hastalar (
    HastaId           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Hastalar PRIMARY KEY,
    KullaniciId       INT            NOT NULL CONSTRAINT UQ_Hastalar_Kullanici UNIQUE
                                     CONSTRAINT FK_Hastalar_Kullanicilar REFERENCES dbo.Kullanicilar(KullaniciId),
    DogumTarihi       DATE           NOT NULL,
    Cinsiyet          CHAR(1)        NOT NULL CONSTRAINT CK_Hastalar_Cinsiyet CHECK (Cinsiyet IN ('K','E')),
    KanGrubu          VARCHAR(6)     NULL,
    Adres             NVARCHAR(250)  NULL,
    AcilDurumKisi     NVARCHAR(100)  NULL,
    AcilDurumTelefon  VARCHAR(15)    NULL
);

CREATE TABLE dbo.HastaSaglikBilgileri (
    BilgiId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_HastaSaglikBilgileri PRIMARY KEY,
    HastaId      INT            NOT NULL CONSTRAINT FK_HastaSaglik_Hastalar REFERENCES dbo.Hastalar(HastaId) ON DELETE CASCADE,
    Tur          VARCHAR(10)    NOT NULL CONSTRAINT CK_HastaSaglik_Tur CHECK (Tur IN ('Kronik','Alerji')),
    Ad           NVARCHAR(100)  NOT NULL,
    Aciklama     NVARCHAR(250)  NULL,
    KayitTarihi  DATETIME2(0)   NOT NULL CONSTRAINT DF_HastaSaglik_Kayit DEFAULT (SYSDATETIME())
);

/* ---------- 3. Poliklinik ve doktor ---------- */
CREATE TABLE dbo.Poliklinikler (
    PoliklinikId  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Poliklinikler PRIMARY KEY,
    Ad            NVARCHAR(60)   NOT NULL CONSTRAINT UQ_Poliklinikler_Ad UNIQUE,
    Aciklama      NVARCHAR(250)  NULL,
    Renk          CHAR(7)        NOT NULL CONSTRAINT DF_Poliklinikler_Renk DEFAULT ('#4F81BD'),
    AktifMi       BIT            NOT NULL CONSTRAINT DF_Poliklinikler_Aktif DEFAULT (1)
);

CREATE TABLE dbo.Doktorlar (
    DoktorId         INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Doktorlar PRIMARY KEY,
    KullaniciId      INT            NOT NULL CONSTRAINT UQ_Doktorlar_Kullanici UNIQUE
                                    CONSTRAINT FK_Doktorlar_Kullanicilar REFERENCES dbo.Kullanicilar(KullaniciId),
    PoliklinikId     INT            NOT NULL CONSTRAINT FK_Doktorlar_Poliklinikler REFERENCES dbo.Poliklinikler(PoliklinikId),
    Unvan            NVARCHAR(30)   NOT NULL,
    MuayeneSuresiDk  TINYINT        NOT NULL CONSTRAINT DF_Doktorlar_Sure DEFAULT (15)
                                    CONSTRAINT CK_Doktorlar_Sure CHECK (MuayeneSuresiDk BETWEEN 5 AND 60)
);

CREATE TABLE dbo.DoktorCalismaSaatleri (
    CalismaId           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DoktorCalismaSaatleri PRIMARY KEY,
    DoktorId            INT       NOT NULL CONSTRAINT FK_Calisma_Doktorlar REFERENCES dbo.Doktorlar(DoktorId) ON DELETE CASCADE,
    Gun                 TINYINT   NOT NULL CONSTRAINT CK_Calisma_Gun CHECK (Gun BETWEEN 1 AND 7), -- 1=Pazartesi ... 7=Pazar
    BaslangicSaati      TIME(0)   NOT NULL,
    BitisSaati          TIME(0)   NOT NULL,
    OgleArasiBaslangic  TIME(0)   NULL,
    OgleArasiBitis      TIME(0)   NULL,
    CONSTRAINT UQ_Calisma_DoktorGun UNIQUE (DoktorId, Gun),
    CONSTRAINT CK_Calisma_Saat CHECK (BitisSaati > BaslangicSaati),
    CONSTRAINT CK_Calisma_Ogle CHECK (
        (OgleArasiBaslangic IS NULL AND OgleArasiBitis IS NULL) OR
        (OgleArasiBaslangic >= BaslangicSaati AND OgleArasiBitis <= BitisSaati AND OgleArasiBitis > OgleArasiBaslangic))
);

CREATE TABLE dbo.DoktorIzinleri (
    IzinId           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DoktorIzinleri PRIMARY KEY,
    DoktorId         INT            NOT NULL CONSTRAINT FK_Izin_Doktorlar REFERENCES dbo.Doktorlar(DoktorId) ON DELETE CASCADE,
    BaslangicTarihi  DATE           NOT NULL,
    BitisTarihi      DATE           NOT NULL,
    Aciklama         NVARCHAR(200)  NULL,
    CONSTRAINT CK_Izin_Tarih CHECK (BitisTarihi >= BaslangicTarihi)
);

/* ---------- 4. Akıllı triyaj ---------- */
CREATE TABLE dbo.Semptomlar (
    SemptomId  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Semptomlar PRIMARY KEY,
    Ad         NVARCHAR(80)  NOT NULL CONSTRAINT UQ_Semptomlar_Ad UNIQUE
);

CREATE TABLE dbo.SemptomAnahtarKelimeleri (
    KelimeId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SemptomAnahtarKelimeleri PRIMARY KEY,
    SemptomId  INT            NOT NULL CONSTRAINT FK_Kelime_Semptomlar REFERENCES dbo.Semptomlar(SemptomId) ON DELETE CASCADE,
    Kelime     NVARCHAR(60)   NOT NULL,
    CONSTRAINT UQ_Kelime UNIQUE (SemptomId, Kelime)
);

CREATE TABLE dbo.SemptomPoliklinik (
    SemptomId     INT      NOT NULL CONSTRAINT FK_SP_Semptomlar REFERENCES dbo.Semptomlar(SemptomId) ON DELETE CASCADE,
    PoliklinikId  INT      NOT NULL CONSTRAINT FK_SP_Poliklinikler REFERENCES dbo.Poliklinikler(PoliklinikId) ON DELETE CASCADE,
    Agirlik       TINYINT  NOT NULL CONSTRAINT CK_SP_Agirlik CHECK (Agirlik BETWEEN 1 AND 10),
    CONSTRAINT PK_SemptomPoliklinik PRIMARY KEY (SemptomId, PoliklinikId)
);

/* ---------- 5. Randevu, muayene, reçete ---------- */
CREATE TABLE dbo.RandevuDurumlari (
    DurumId  TINYINT       NOT NULL CONSTRAINT PK_RandevuDurumlari PRIMARY KEY,
    Ad       NVARCHAR(30)  NOT NULL CONSTRAINT UQ_RandevuDurumlari_Ad UNIQUE
);

CREATE TABLE dbo.Randevular (
    RandevuId             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Randevular PRIMARY KEY,
    HastaId               INT            NOT NULL CONSTRAINT FK_Randevular_Hastalar REFERENCES dbo.Hastalar(HastaId),
    DoktorId              INT            NOT NULL CONSTRAINT FK_Randevular_Doktorlar REFERENCES dbo.Doktorlar(DoktorId),
    BaslangicZamani       DATETIME2(0)   NOT NULL,
    BitisZamani           DATETIME2(0)   NOT NULL,
    DurumId               TINYINT        NOT NULL CONSTRAINT DF_Randevular_Durum DEFAULT (1)
                                         CONSTRAINT FK_Randevular_Durumlar REFERENCES dbo.RandevuDurumlari(DurumId),
    Sikayet               NVARCHAR(1000) NULL,
    OnerilenPoliklinikId  INT            NULL CONSTRAINT FK_Randevular_OnerilenPol REFERENCES dbo.Poliklinikler(PoliklinikId),
    IptalNedeni           NVARCHAR(250)  NULL,
    OlusturmaTarihi       DATETIME2(0)   NOT NULL CONSTRAINT DF_Randevular_Olusturma DEFAULT (SYSDATETIME()),
    GuncellemeTarihi      DATETIME2(0)   NULL,
    CONSTRAINT CK_Randevular_Zaman CHECK (BitisZamani > BaslangicZamani)
);

CREATE TABLE dbo.Muayeneler (
    MuayeneId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Muayeneler PRIMARY KEY,
    RandevuId      INT             NOT NULL CONSTRAINT UQ_Muayeneler_Randevu UNIQUE
                                   CONSTRAINT FK_Muayeneler_Randevular REFERENCES dbo.Randevular(RandevuId),
    Sikayet        NVARCHAR(1000)  NULL,
    Bulgular       NVARCHAR(2000)  NULL,
    Notlar         NVARCHAR(2000)  NULL,
    MuayeneTarihi  DATETIME2(0)    NOT NULL CONSTRAINT DF_Muayeneler_Tarih DEFAULT (SYSDATETIME())
);

CREATE TABLE dbo.Tanilar (
    TaniId    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Tanilar PRIMARY KEY,
    IcdKodu   VARCHAR(10)    NOT NULL CONSTRAINT UQ_Tanilar_Icd UNIQUE,
    Ad        NVARCHAR(150)  NOT NULL
);

CREATE TABLE dbo.MuayeneTanilari (
    MuayeneId  INT  NOT NULL CONSTRAINT FK_MT_Muayeneler REFERENCES dbo.Muayeneler(MuayeneId) ON DELETE CASCADE,
    TaniId     INT  NOT NULL CONSTRAINT FK_MT_Tanilar REFERENCES dbo.Tanilar(TaniId),
    AnaTaniMi  BIT  NOT NULL CONSTRAINT DF_MT_AnaTani DEFAULT (0),
    CONSTRAINT PK_MuayeneTanilari PRIMARY KEY (MuayeneId, TaniId)
);

CREATE TABLE dbo.Ilaclar (
    IlacId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Ilaclar PRIMARY KEY,
    Ad          NVARCHAR(100)  NOT NULL CONSTRAINT UQ_Ilaclar_Ad UNIQUE,
    EtkenMadde  NVARCHAR(100)  NULL,
    Form        NVARCHAR(30)   NULL
);

CREATE TABLE dbo.Receteler (
    ReceteId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Receteler PRIMARY KEY,
    MuayeneId  INT           NOT NULL CONSTRAINT FK_Receteler_Muayeneler REFERENCES dbo.Muayeneler(MuayeneId),
    ReceteNo   VARCHAR(20)   NOT NULL CONSTRAINT UQ_Receteler_No UNIQUE,
    Tarih      DATETIME2(0)  NOT NULL CONSTRAINT DF_Receteler_Tarih DEFAULT (SYSDATETIME())
);

CREATE TABLE dbo.ReceteIlaclari (
    ReceteIlacId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ReceteIlaclari PRIMARY KEY,
    ReceteId       INT            NOT NULL CONSTRAINT FK_RI_Receteler REFERENCES dbo.Receteler(ReceteId) ON DELETE CASCADE,
    IlacId         INT            NOT NULL CONSTRAINT FK_RI_Ilaclar REFERENCES dbo.Ilaclar(IlacId),
    Doz            NVARCHAR(50)   NOT NULL,
    KullanimSekli  NVARCHAR(100)  NOT NULL,
    Adet           TINYINT        NOT NULL CONSTRAINT CK_RI_Adet CHECK (Adet > 0),
    GunSayisi      TINYINT        NULL
);

/* ---------- 6. SMS ve bildirim ---------- */
CREATE TABLE dbo.SmsKayitlari (
    SmsId           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SmsKayitlari PRIMARY KEY,
    RandevuId       INT            NOT NULL CONSTRAINT FK_Sms_Randevular REFERENCES dbo.Randevular(RandevuId),
    Telefon         VARCHAR(15)    NOT NULL,
    Tur             VARCHAR(12)    NOT NULL CONSTRAINT CK_Sms_Tur CHECK (Tur IN ('Hatirlatma','Bilgi')),
    MesajMetni      NVARCHAR(500)  NOT NULL,
    GonderimZamani  DATETIME2(0)   NOT NULL CONSTRAINT DF_Sms_Gonderim DEFAULT (SYSDATETIME()),
    Durum           VARCHAR(12)    NOT NULL CONSTRAINT DF_Sms_Durum DEFAULT ('Gonderildi')
                                   CONSTRAINT CK_Sms_Durum CHECK (Durum IN ('Gonderildi','Yanitlandi','ZamanAsimi')),
    YanitMetni      NVARCHAR(50)   NULL,
    YanitZamani     DATETIME2(0)   NULL
);

CREATE TABLE dbo.Bildirimler (
    BildirimId        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Bildirimler PRIMARY KEY,
    AliciKullaniciId  INT            NOT NULL CONSTRAINT FK_Bildirim_Kullanicilar REFERENCES dbo.Kullanicilar(KullaniciId),
    RandevuId         INT            NULL CONSTRAINT FK_Bildirim_Randevular REFERENCES dbo.Randevular(RandevuId),
    Baslik            NVARCHAR(100)  NOT NULL,
    Mesaj             NVARCHAR(500)  NOT NULL,
    OkunduMu          BIT            NOT NULL CONSTRAINT DF_Bildirim_Okundu DEFAULT (0),
    OlusturmaTarihi   DATETIME2(0)   NOT NULL CONSTRAINT DF_Bildirim_Olusturma DEFAULT (SYSDATETIME())
);
GO
