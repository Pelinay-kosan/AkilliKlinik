/* =============================================================
   06 - Bekleme listesi ve randevu değerlendirmeleri (güncelleme scripti)
   Tekrar tekrar çalıştırılabilir; uygulama açılışta kendiliğinden uygular.
   ============================================================= */
USE AkilliKlinikDB;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

/* Dolu güne bekleme: biri iptal edince sıradaki hastaya SMS + bildirim gider */
IF OBJECT_ID(N'dbo.BeklemeListesi', N'U') IS NULL
CREATE TABLE dbo.BeklemeListesi (
    KayitId          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_BeklemeListesi PRIMARY KEY,
    HastaId          INT            NOT NULL CONSTRAINT FK_Bekleme_Hastalar REFERENCES dbo.Hastalar(HastaId),
    DoktorId         INT            NOT NULL CONSTRAINT FK_Bekleme_Doktorlar REFERENCES dbo.Doktorlar(DoktorId),
    Tarih            DATE           NOT NULL,
    Durum            TINYINT        NOT NULL CONSTRAINT DF_Bekleme_Durum DEFAULT (0)
                                    CONSTRAINT CK_Bekleme_Durum CHECK (Durum IN (0, 1, 2)),   -- 0 Bekliyor, 1 Haber verildi, 2 İptal
    OlusturmaTarihi  DATETIME2(0)   NOT NULL CONSTRAINT DF_Bekleme_Olusturma DEFAULT (SYSDATETIME()),
    BildirimZamani   DATETIME2(0)   NULL,
    BosalanSaat      DATETIME2(0)   NULL
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Bekleme_Aktif')
    CREATE UNIQUE INDEX UX_Bekleme_Aktif ON dbo.BeklemeListesi (HastaId, DoktorId, Tarih) WHERE Durum = 0;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bekleme_DoktorTarih')
    CREATE INDEX IX_Bekleme_DoktorTarih ON dbo.BeklemeListesi (DoktorId, Tarih, Durum);
GO

/* Hastanın tamamlanan randevuya verdiği memnuniyet puanı */
IF OBJECT_ID(N'dbo.RandevuDegerlendirmeleri', N'U') IS NULL
CREATE TABLE dbo.RandevuDegerlendirmeleri (
    RandevuId  INT            NOT NULL CONSTRAINT PK_RandevuDegerlendirmeleri PRIMARY KEY
                              CONSTRAINT FK_Degerlendirme_Randevular REFERENCES dbo.Randevular(RandevuId),
    Puan       TINYINT        NOT NULL CONSTRAINT CK_Degerlendirme_Puan CHECK (Puan BETWEEN 1 AND 5),
    Yorum      NVARCHAR(500)  NULL,
    Tarih      DATETIME2(0)   NOT NULL CONSTRAINT DF_Degerlendirme_Tarih DEFAULT (SYSDATETIME())
);
GO

/* ---------- Demo: tamamlanan randevuların bir kısmına puan (yalnızca hiç değerlendirme yoksa) ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.RandevuDegerlendirmeleri)
BEGIN
    INSERT dbo.RandevuDegerlendirmeleri (RandevuId, Puan, Yorum, Tarih)
    SELECT r.RandevuId,
           CASE WHEN x.t < 55 THEN 5 WHEN x.t < 85 THEN 4 WHEN x.t < 95 THEN 3 ELSE 2 END,
           CASE WHEN x.t < 20 THEN N'Doktor çok ilgiliydi, her şeyi açıkça anlattı.'
                WHEN x.t < 35 THEN N'Randevu saatinde muayene oldum, teşekkürler.'
                WHEN x.t BETWEEN 90 AND 99 THEN N'Bekleme süresi biraz uzundu.'
                ELSE NULL END,
           DATEADD(HOUR, 3, r.BitisZamani)
    FROM dbo.Randevular r
    CROSS APPLY (SELECT ABS(CHECKSUM(r.RandevuId, N'puan')) % 100 AS t) x
    WHERE r.DurumId = 5 AND ABS(CHECKSUM(r.RandevuId)) % 10 < 6;
END
GO
