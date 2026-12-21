/* =============================================================
   05 - Stajyerler (güncelleme scripti)
   Bu script tekrar tekrar çalıştırılabilir: eksik olanı ekler, var olana dokunmaz.
   Uygulama her açılışta 05 ve sonrasındaki scriptleri çalıştırır; böylece mevcut
   veritabanı "Demo verisini sıfırla" yapılmadan da güncellenir.
   Demo: Dr. Mehmet Yılmaz'ın 5 stajyeri (şifre: Demo123!)
     burak.aksoy@klinik.com, ece.yildirim@klinik.com, kaan.ozdemir@klinik.com,
     selin.tas@klinik.com, mert.gunes@klinik.com
   ============================================================= */
USE AkilliKlinikDB;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Roller WHERE RolId = 4)
    INSERT dbo.Roller (RolId, RolAdi) VALUES (4, N'Stajyer');
GO

IF OBJECT_ID(N'dbo.Stajyerler', N'U') IS NULL
CREATE TABLE dbo.Stajyerler (
    StajyerId        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Stajyerler PRIMARY KEY,
    KullaniciId      INT            NOT NULL CONSTRAINT UQ_Stajyerler_Kullanici UNIQUE
                                    CONSTRAINT FK_Stajyerler_Kullanicilar REFERENCES dbo.Kullanicilar(KullaniciId),
    DoktorId         INT            NOT NULL CONSTRAINT FK_Stajyerler_Doktorlar REFERENCES dbo.Doktorlar(DoktorId),
    Okul             NVARCHAR(120)  NOT NULL,
    Donem            NVARCHAR(40)   NULL,
    BaslangicTarihi  DATE           NOT NULL CONSTRAINT DF_Stajyerler_Baslangic DEFAULT (CAST(SYSDATETIME() AS DATE))
);
GO

/* Doktorun stajyeri hakkında aldığı notlar (konu + isteğe bağlı hasta) */
IF OBJECT_ID(N'dbo.StajyerDoktorNotlari', N'U') IS NULL
CREATE TABLE dbo.StajyerDoktorNotlari (
    NotId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_StajyerDoktorNotlari PRIMARY KEY,
    StajyerId  INT             NOT NULL CONSTRAINT FK_SDN_Stajyerler REFERENCES dbo.Stajyerler(StajyerId) ON DELETE CASCADE,
    HastaId    INT             NULL CONSTRAINT FK_SDN_Hastalar REFERENCES dbo.Hastalar(HastaId),
    Konu       NVARCHAR(100)   NOT NULL,
    Icerik     NVARCHAR(2000)  NOT NULL,
    Tarih      DATETIME2(0)    NOT NULL CONSTRAINT DF_SDN_Tarih DEFAULT (SYSDATETIME())
);
GO

/* Stajyerin her hasta için tuttuğu çalışma notu (hasta başına bir not, güncellenebilir) */
IF OBJECT_ID(N'dbo.StajyerCalismaNotlari', N'U') IS NULL
CREATE TABLE dbo.StajyerCalismaNotlari (
    NotId             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_StajyerCalismaNotlari PRIMARY KEY,
    StajyerId         INT             NOT NULL CONSTRAINT FK_SCN_Stajyerler REFERENCES dbo.Stajyerler(StajyerId) ON DELETE CASCADE,
    HastaId           INT             NOT NULL CONSTRAINT FK_SCN_Hastalar REFERENCES dbo.Hastalar(HastaId),
    Icerik            NVARCHAR(4000)  NOT NULL,
    OlusturmaTarihi   DATETIME2(0)    NOT NULL CONSTRAINT DF_SCN_Olusturma DEFAULT (SYSDATETIME()),
    GuncellemeTarihi  DATETIME2(0)    NULL,
    CONSTRAINT UQ_SCN_StajyerHasta UNIQUE (StajyerId, HastaId)
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Stajyerler_Doktor')
    CREATE INDEX IX_Stajyerler_Doktor ON dbo.Stajyerler (DoktorId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SDN_Stajyer')
    CREATE INDEX IX_SDN_Stajyer ON dbo.StajyerDoktorNotlari (StajyerId, Tarih DESC);
GO

/* ---------- Demo verisi: yalnızca hiç stajyer yoksa ve Dr. Mehmet varsa ---------- */
DECLARE @doktorId INT = (SELECT d.DoktorId FROM dbo.Doktorlar d
                         JOIN dbo.Kullanicilar k ON k.KullaniciId = d.KullaniciId
                         WHERE k.Eposta = N'mehmet.yilmaz@klinik.com');

IF @doktorId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Stajyerler)
   AND NOT EXISTS (SELECT 1 FROM dbo.Kullanicilar WHERE Eposta = N'burak.aksoy@klinik.com')
BEGIN
    BEGIN TRAN;

    -- Şifre: Demo123! (Dr. Mehmet'in demo şifresiyle aynı hash/salt)
    DECLARE @hash VARCHAR(100) = 'OIGlokKrW6DIGc5ptGBSeb0MP0pAaQoeYS+LEvAXKPQ=',
            @salt VARCHAR(50)  = 'nNdan0a46M3MpQckntbqNA==';

    DECLARE @yeni TABLE (Sira INT, Okul NVARCHAR(120), Donem NVARCHAR(40), Gun INT, Eposta NVARCHAR(100));
    INSERT @yeni VALUES
     (1, N'Hacettepe Üniversitesi Tıp Fakültesi', N'Dönem 6 (İntörn)', 40, N'burak.aksoy@klinik.com'),
     (2, N'Ankara Üniversitesi Tıp Fakültesi',    N'Dönem 6 (İntörn)', 40, N'ece.yildirim@klinik.com'),
     (3, N'Gazi Üniversitesi Tıp Fakültesi',      N'Dönem 5',          21, N'kaan.ozdemir@klinik.com'),
     (4, N'İstanbul Üniversitesi Tıp Fakültesi',  N'Dönem 5',          21, N'selin.tas@klinik.com'),
     (5, N'Ege Üniversitesi Tıp Fakültesi',       N'Dönem 4',          7,  N'mert.gunes@klinik.com');

    INSERT dbo.Kullanicilar (TcKimlikNo, Ad, Soyad, Eposta, Telefon, SifreHash, SifreSalt, RolId) VALUES
     ('40000000150', N'Burak', N'Aksoy',    N'burak.aksoy@klinik.com',  '05550000041', @hash, @salt, 4),
     ('40000000228', N'Ece',   N'Yıldırım', N'ece.yildirim@klinik.com', '05550000042', @hash, @salt, 4),
     ('40000000396', N'Kaan',  N'Özdemir',  N'kaan.ozdemir@klinik.com', '05550000043', @hash, @salt, 4),
     ('40000000464', N'Selin', N'Taş',      N'selin.tas@klinik.com',    '05550000044', @hash, @salt, 4),
     ('40000000532', N'Mert',  N'Güneş',    N'mert.gunes@klinik.com',   '05550000045', @hash, @salt, 4);

    INSERT dbo.Stajyerler (KullaniciId, DoktorId, Okul, Donem, BaslangicTarihi)
    SELECT k.KullaniciId, @doktorId, y.Okul, y.Donem, DATEADD(DAY, -y.Gun, CAST(SYSDATETIME() AS DATE))
    FROM @yeni y JOIN dbo.Kullanicilar k ON k.Eposta = y.Eposta;

    -- Dr. Mehmet'in en sık gördüğü hastalar (notlara bağlamak için)
    DECLARE @hastalar TABLE (Sira INT IDENTITY(1,1), HastaId INT);
    INSERT @hastalar (HastaId)
    SELECT TOP (5) r.HastaId FROM dbo.Randevular r WHERE r.DoktorId = @doktorId
    GROUP BY r.HastaId ORDER BY COUNT(*) DESC, r.HastaId;

    DECLARE @s TABLE (Sira INT, StajyerId INT);
    INSERT @s SELECT y.Sira, s.StajyerId FROM @yeni y
              JOIN dbo.Kullanicilar k ON k.Eposta = y.Eposta
              JOIN dbo.Stajyerler s ON s.KullaniciId = k.KullaniciId;

    INSERT dbo.StajyerDoktorNotlari (StajyerId, HastaId, Konu, Icerik, Tarih)
    SELECT s.StajyerId, h.HastaId, n.Konu, n.Icerik, DATEADD(HOUR, -n.Saat, SYSDATETIME())
    FROM (VALUES
        (1, 1, N'Hipertansiyon takibi',  N'Ev tansiyon ölçüm kayıtlarını düzenli istemeyi unutmuyor. ACE inhibitörü yan etkilerini (öksürük) hastaya sormayı hatırlat.', 50),
        (1, NULL, N'Genel değerlendirme', N'Anamnez alma becerisi çok iyi. Sunumlarda ayırıcı tanıyı daha geniş tutmalı.', 120),
        (2, 2, N'Tip 2 diyabet',         N'HbA1c hedeflerini ve metformin doz titrasyonunu güzel anlattı. Diyabetik ayak muayenesini bir sonraki vizitte birlikte yapalım.', 26),
        (2, NULL, N'Okuma ödevi',         N'ADA 2026 kılavuzunun ilaç seçimi bölümünü cumaya kadar okuyup 10 dakikalık özet hazırlayacak.', 70),
        (3, 3, N'Demir eksikliği anemisi', N'Periferik yayma bulgularını yorumlamakta zorlandı; atlas üzerinden tekrar çalışsın.', 30),
        (4, 4, N'Gastroözofageal reflü',  N'Alarm semptomlarını eksiksiz sordu. PPI kullanım süresi konusunda hastayı iyi bilgilendirdi.', 8),
        (5, NULL, N'Uyum',                 N'İlk haftası. Poliklinik işleyişini ve muayene sırasını gözlemliyor; soru sormaktan çekinmemesi söylendi.', 4)
    ) n (StajyerSira, HastaSira, Konu, Icerik, Saat)
    JOIN @s s ON s.Sira = n.StajyerSira
    LEFT JOIN @hastalar h ON h.Sira = n.HastaSira
    WHERE n.HastaSira IS NULL OR h.HastaId IS NOT NULL;

    INSERT dbo.StajyerCalismaNotlari (StajyerId, HastaId, Icerik, OlusturmaTarihi)
    SELECT s.StajyerId, h.HastaId, n.Icerik, DATEADD(HOUR, -n.Saat, SYSDATETIME())
    FROM (VALUES
        (1, 1, N'Çalışılacaklar: JNC/ESH hipertansiyon evrelemesi, hedef organ hasarı taraması. Sonraki kontrolde mikroalbüminüri sonucuna bak.', 48),
        (2, 2, N'HbA1c %8,1 → hedef <%7. SGLT2 inhibitörlerinin kardiyorenal faydalarını oku.', 24)
    ) n (StajyerSira, HastaSira, Icerik, Saat)
    JOIN @s s ON s.Sira = n.StajyerSira
    JOIN @hastalar h ON h.Sira = n.HastaSira;

    COMMIT;
END
GO
