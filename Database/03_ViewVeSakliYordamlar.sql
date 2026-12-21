/* =============================================================
   03 - View'lar ve saklı yordamlar
   Randevu durumları: 1 Beklemede, 2 SMS Gönderildi, 3 Onaylandı,
                      4 İptal Edildi, 5 Tamamlandı, 6 Gelmedi
   ============================================================= */
USE AkilliKlinikDB;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/* ---------- VIEW'LAR ---------- */
CREATE OR ALTER VIEW dbo.vw_RandevuDetay AS
SELECT  r.RandevuId, r.BaslangicZamani, r.BitisZamani, r.DurumId, d.Ad AS Durum,
        r.HastaId, hk.Ad + N' ' + hk.Soyad AS HastaAdSoyad, hk.TcKimlikNo AS HastaTc, hk.Telefon AS HastaTelefon,
        r.DoktorId, dk.KullaniciId AS DoktorKullaniciId, dr.Unvan + N' ' + dk.Ad + N' ' + dk.Soyad AS DoktorAdSoyad,
        p.PoliklinikId, p.Ad AS Poliklinik, p.Renk AS PoliklinikRenk,
        r.Sikayet, r.OnerilenPoliklinikId, r.IptalNedeni, r.OlusturmaTarihi
FROM dbo.Randevular r
JOIN dbo.RandevuDurumlari d ON d.DurumId = r.DurumId
JOIN dbo.Hastalar h        ON h.HastaId = r.HastaId
JOIN dbo.Kullanicilar hk   ON hk.KullaniciId = h.KullaniciId
JOIN dbo.Doktorlar dr      ON dr.DoktorId = r.DoktorId
JOIN dbo.Kullanicilar dk   ON dk.KullaniciId = dr.KullaniciId
JOIN dbo.Poliklinikler p   ON p.PoliklinikId = dr.PoliklinikId;
GO

CREATE OR ALTER VIEW dbo.vw_PoliklinikYogunluk AS
SELECT  p.PoliklinikId, p.Ad AS Poliklinik,
        YEAR(r.BaslangicZamani) AS Yil, MONTH(r.BaslangicZamani) AS Ay,
        COUNT(*) AS RandevuSayisi,
        SUM(CASE WHEN r.DurumId = 5 THEN 1 ELSE 0 END) AS TamamlananSayisi
FROM dbo.Randevular r
JOIN dbo.Doktorlar dr    ON dr.DoktorId = r.DoktorId
JOIN dbo.Poliklinikler p ON p.PoliklinikId = dr.PoliklinikId
WHERE r.DurumId <> 4
GROUP BY p.PoliklinikId, p.Ad, YEAR(r.BaslangicZamani), MONTH(r.BaslangicZamani);
GO

CREATE OR ALTER VIEW dbo.vw_GelmemeOrani AS
SELECT  p.PoliklinikId, p.Ad AS Poliklinik, dr.DoktorId,
        dr.Unvan + N' ' + k.Ad + N' ' + k.Soyad AS DoktorAdSoyad,
        SUM(CASE WHEN r.DurumId = 5 THEN 1 ELSE 0 END) AS Gelen,
        SUM(CASE WHEN r.DurumId = 6 THEN 1 ELSE 0 END) AS Gelmeyen,
        CAST(100.0 * SUM(CASE WHEN r.DurumId = 6 THEN 1 ELSE 0 END)
             / NULLIF(SUM(CASE WHEN r.DurumId IN (5,6) THEN 1 ELSE 0 END), 0) AS DECIMAL(5,2)) AS GelmemeYuzdesi
FROM dbo.Randevular r
JOIN dbo.Doktorlar dr    ON dr.DoktorId = r.DoktorId
JOIN dbo.Kullanicilar k  ON k.KullaniciId = dr.KullaniciId
JOIN dbo.Poliklinikler p ON p.PoliklinikId = dr.PoliklinikId
GROUP BY p.PoliklinikId, p.Ad, dr.DoktorId, dr.Unvan, k.Ad, k.Soyad;
GO

/* ---------- MÜSAİT SLOTLAR ----------
   Bir doktorun bir gündeki tüm slotlarını döndürür; Dolu=1 olanlar arayüzde pasif gösterilir. */
CREATE OR ALTER PROCEDURE dbo.sp_MusaitSlotlar
    @DoktorId INT,
    @Tarih    DATE
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Gun TINYINT = (DATEDIFF(DAY, '19000101', @Tarih) % 7) + 1;  -- 1 = Pazartesi
    DECLARE @Sure INT, @Bas TIME(0), @Bit TIME(0), @OBas TIME(0), @OBit TIME(0);

    SELECT @Sure = MuayeneSuresiDk FROM dbo.Doktorlar WHERE DoktorId = @DoktorId;
    SELECT @Bas = BaslangicSaati, @Bit = BitisSaati, @OBas = OgleArasiBaslangic, @OBit = OgleArasiBitis
    FROM dbo.DoktorCalismaSaatleri WHERE DoktorId = @DoktorId AND Gun = @Gun;

    IF @Bas IS NULL OR @Sure IS NULL
       OR EXISTS (SELECT 1 FROM dbo.DoktorIzinleri WHERE DoktorId = @DoktorId AND @Tarih BETWEEN BaslangicTarihi AND BitisTarihi)
    BEGIN
        SELECT CAST(NULL AS DATETIME2(0)) AS SlotBaslangic, CAST(NULL AS DATETIME2(0)) AS SlotBitis,
               CAST(NULL AS BIT) AS Dolu, CAST(NULL AS NVARCHAR(30)) AS Neden WHERE 1 = 0;
        RETURN;
    END;

    DECLARE @GunBas DATETIME2(0) = DATEADD(MINUTE, DATEDIFF(MINUTE, '00:00', @Bas), CAST(@Tarih AS DATETIME2(0)));
    DECLARE @GunBit DATETIME2(0) = DATEADD(MINUTE, DATEDIFF(MINUTE, '00:00', @Bit), CAST(@Tarih AS DATETIME2(0)));
    DECLARE @SlotSayisi INT = DATEDIFF(MINUTE, @GunBas, @GunBit) / @Sure;

    ;WITH Sayilar AS (
        SELECT TOP (@SlotSayisi) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS n
        FROM sys.all_objects
    ), Slotlar AS (
        SELECT DATEADD(MINUTE, n * @Sure, @GunBas) AS SlotBaslangic,
               DATEADD(MINUTE, (n + 1) * @Sure, @GunBas) AS SlotBitis
        FROM Sayilar
    )
    SELECT s.SlotBaslangic, s.SlotBitis,
           CAST(CASE WHEN r.RandevuId IS NOT NULL OR s.SlotBaslangic <= SYSDATETIME() THEN 1 ELSE 0 END AS BIT) AS Dolu,
           CASE WHEN r.RandevuId IS NOT NULL THEN N'Dolu'
                WHEN s.SlotBaslangic <= SYSDATETIME() THEN N'Geçmiş saat'
                ELSE N'Boş' END AS Neden
    FROM Slotlar s
    LEFT JOIN dbo.Randevular r
           ON r.DoktorId = @DoktorId AND r.DurumId <> 4 AND r.BaslangicZamani = s.SlotBaslangic
    WHERE @OBas IS NULL
       OR NOT (CAST(s.SlotBaslangic AS TIME(0)) < @OBit AND CAST(s.SlotBitis AS TIME(0)) > @OBas)
    ORDER BY s.SlotBaslangic;
END;
GO

/* ---------- RANDEVU OLUŞTUR ----------
   Kurallar veritabanında da doğrulanır; slot kilitlenerek kontrol edildiği için yarış durumu oluşmaz. */
CREATE OR ALTER PROCEDURE dbo.sp_RandevuOlustur
    @HastaId              INT,
    @DoktorId             INT,
    @BaslangicZamani      DATETIME2(0),
    @Sikayet              NVARCHAR(1000) = NULL,
    @OnerilenPoliklinikId INT = NULL,
    @RandevuId            INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Tarih DATE = CAST(@BaslangicZamani AS DATE);
    DECLARE @Gun TINYINT = (DATEDIFF(DAY, '19000101', @Tarih) % 7) + 1;
    DECLARE @Saat TIME(0) = CAST(@BaslangicZamani AS TIME(0));
    DECLARE @Sure INT, @Bas TIME(0), @Bit TIME(0), @OBas TIME(0), @OBit TIME(0);

    IF @BaslangicZamani <= SYSDATETIME()
        THROW 50001, N'Geçmiş bir saate randevu alınamaz.', 1;

    SELECT @Sure = MuayeneSuresiDk FROM dbo.Doktorlar WHERE DoktorId = @DoktorId;
    SELECT @Bas = BaslangicSaati, @Bit = BitisSaati, @OBas = OgleArasiBaslangic, @OBit = OgleArasiBitis
    FROM dbo.DoktorCalismaSaatleri WHERE DoktorId = @DoktorId AND Gun = @Gun;

    IF @Bas IS NULL OR @Saat < @Bas OR DATEADD(MINUTE, @Sure, @Saat) > @Bit
       OR DATEDIFF(MINUTE, @Bas, @Saat) % @Sure <> 0
        THROW 50002, N'Seçilen saat doktorun çalışma saatleri dışında.', 1;

    IF @OBas IS NOT NULL AND @Saat < @OBit AND DATEADD(MINUTE, @Sure, @Saat) > @OBas
        THROW 50003, N'Seçilen saat öğle arasına denk geliyor.', 1;

    IF EXISTS (SELECT 1 FROM dbo.DoktorIzinleri WHERE DoktorId = @DoktorId AND @Tarih BETWEEN BaslangicTarihi AND BitisTarihi)
        THROW 50004, N'Doktor bu tarihte izinli.', 1;

    BEGIN TRAN;
        IF EXISTS (SELECT 1 FROM dbo.Randevular WITH (UPDLOCK, HOLDLOCK)
                   WHERE DoktorId = @DoktorId AND BaslangicZamani = @BaslangicZamani AND DurumId <> 4)
        BEGIN
            ROLLBACK;
            THROW 50005, N'Bu saat az önce doldu. Lütfen başka bir saat seçin.', 1;
        END;

        IF EXISTS (SELECT 1 FROM dbo.Randevular WITH (UPDLOCK, HOLDLOCK)
                   WHERE HastaId = @HastaId AND BaslangicZamani = @BaslangicZamani AND DurumId <> 4)
        BEGIN
            ROLLBACK;
            THROW 50006, N'Bu saatte başka bir randevunuz var.', 1;
        END;

        INSERT dbo.Randevular (HastaId, DoktorId, BaslangicZamani, BitisZamani, DurumId, Sikayet, OnerilenPoliklinikId)
        VALUES (@HastaId, @DoktorId, @BaslangicZamani, DATEADD(MINUTE, @Sure, @BaslangicZamani), 1, @Sikayet, @OnerilenPoliklinikId);

        SET @RandevuId = SCOPE_IDENTITY();
    COMMIT;
END;
GO

/* ---------- AKILLI TRİYAJ ----------
   fn_IfadeEslesir: Anahtar ifadenin kelimeleri metinde AYNI SIRAYLA, kelime başında ve aralarında
   en fazla 1 kelime olacak şekilde geçiyorsa 1 döner.
   Örn. "başım ağrı" ifadesi "başım çok ağrıyor" metniyle eşleşir, "ağrıyor ... başım" ile eşleşmez.
   Turkish_CI_AS harmanlaması sayesinde büyük/küçük harf ve İ/ı farkı sorun olmaz. */
CREATE OR ALTER FUNCTION dbo.fn_IfadeEslesir (@M NVARCHAR(1002), @Ifade NVARCHAR(60))
RETURNS BIT
AS
BEGIN
    DECLARE @Kalan NVARCHAR(62) = LTRIM(RTRIM(@Ifade)) + N' ';
    DECLARE @Kelime NVARCHAR(60), @Bosluk INT, @Poz INT, @Onceki INT = 0;

    WHILE LEN(@Kalan) > 0
    BEGIN
        SET @Bosluk = CHARINDEX(N' ', @Kalan);
        SET @Kelime = LEFT(@Kalan, @Bosluk - 1);
        SET @Kalan  = LTRIM(SUBSTRING(@Kalan, @Bosluk + 1, 100));
        IF @Kelime = N'' CONTINUE;

        SET @Poz = CHARINDEX(N' ' + @Kelime, @M, @Onceki + 1);
        IF @Poz = 0 RETURN 0;
        -- önceki kelime ile bu kelime arasında en fazla 1 kelime olabilir
        IF @Onceki > 0 AND LEN(SUBSTRING(@M, @Onceki + 1, @Poz - @Onceki - 1))
                         - LEN(REPLACE(SUBSTRING(@M, @Onceki + 1, @Poz - @Onceki - 1), N' ', N'')) > 1
            RETURN 0;
        SET @Onceki = @Poz;
    END;
    RETURN 1;
END;
GO

/* sp_TriyajOner: poliklinik puanı = eşleşen semptomların ağırlık toplamı; en iyi 3 poliklinik döner. */
CREATE OR ALTER PROCEDURE dbo.sp_TriyajOner
    @Metin NVARCHAR(1000)
AS
BEGIN
    SET NOCOUNT ON;
    -- Noktalama işaretlerini boşluğa çevir, çoklu boşlukları teke indir, başa/sona boşluk ekle
    DECLARE @M NVARCHAR(1002) = N' ' + TRANSLATE(ISNULL(@Metin, N''), N'.,;:!?()-"''/', N'            ') + N' ';
    WHILE CHARINDEX(N'  ', @M) > 0 SET @M = REPLACE(@M, N'  ', N' ');

    ;WITH Eslesen AS (
        SELECT DISTINCT s.SemptomId, s.Ad
        FROM dbo.SemptomAnahtarKelimeleri k
        JOIN dbo.Semptomlar s ON s.SemptomId = k.SemptomId
        WHERE dbo.fn_IfadeEslesir(@M, k.Kelime) = 1
    ), Puanlar AS (
        SELECT sp.PoliklinikId, SUM(sp.Agirlik) AS Puan,
               STRING_AGG(e.Ad, N', ') AS EslesenSemptomlar
        FROM Eslesen e
        JOIN dbo.SemptomPoliklinik sp ON sp.SemptomId = e.SemptomId
        GROUP BY sp.PoliklinikId
    )
    SELECT TOP (3) p.PoliklinikId, p.Ad AS Poliklinik, pu.Puan,
           CAST(100.0 * pu.Puan / SUM(pu.Puan) OVER () AS DECIMAL(5,1)) AS UyumYuzdesi,
           pu.EslesenSemptomlar
    FROM Puanlar pu
    JOIN dbo.Poliklinikler p ON p.PoliklinikId = pu.PoliklinikId AND p.AktifMi = 1
    ORDER BY pu.Puan DESC, p.Ad;
END;
GO

/* ---------- SMS YANITI İŞLE ----------
   'GELIYORUM' -> Onaylandı (3), 'IPTAL' -> İptal Edildi (4); doktora bildirim oluşturur. */
CREATE OR ALTER PROCEDURE dbo.sp_SmsYanitIsle
    @SmsId INT,
    @Yanit VARCHAR(10)   -- 'GELIYORUM' | 'IPTAL'
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Yanit NOT IN ('GELIYORUM','IPTAL')
        THROW 50010, N'Geçersiz SMS yanıtı.', 1;

    DECLARE @RandevuId INT, @DoktorKullaniciId INT, @Hasta NVARCHAR(101), @Zaman DATETIME2(0), @DurumId TINYINT;

    SELECT @RandevuId = s.RandevuId FROM dbo.SmsKayitlari s WHERE s.SmsId = @SmsId AND s.Durum = 'Gonderildi';
    IF @RandevuId IS NULL
        THROW 50011, N'SMS bulunamadı veya zaten yanıtlanmış.', 1;

    SELECT @DoktorKullaniciId = v.DoktorKullaniciId, @Hasta = v.HastaAdSoyad, @Zaman = v.BaslangicZamani, @DurumId = v.DurumId
    FROM dbo.vw_RandevuDetay v WHERE v.RandevuId = @RandevuId;

    IF @DurumId NOT IN (1, 2)
        THROW 50012, N'Bu randevunun durumu artık SMS ile değiştirilemez.', 1;

    BEGIN TRAN;
        UPDATE dbo.SmsKayitlari
           SET Durum = 'Yanitlandi',
               YanitMetni = CASE @Yanit WHEN 'GELIYORUM' THEN N'Geliyorum' ELSE N'İptal' END,
               YanitZamani = SYSDATETIME()
         WHERE SmsId = @SmsId;

        UPDATE dbo.Randevular
           SET DurumId = CASE @Yanit WHEN 'GELIYORUM' THEN 3 ELSE 4 END,
               IptalNedeni = CASE @Yanit WHEN 'IPTAL' THEN N'Hasta SMS ile iptal etti' ELSE IptalNedeni END,
               GuncellemeTarihi = SYSDATETIME()
         WHERE RandevuId = @RandevuId;

        INSERT dbo.Bildirimler (AliciKullaniciId, RandevuId, Baslik, Mesaj)
        VALUES (@DoktorKullaniciId, @RandevuId,
                CASE @Yanit WHEN 'GELIYORUM' THEN N'Randevu onaylandı' ELSE N'Randevu iptal edildi' END,
                @Hasta + N', ' + FORMAT(@Zaman, 'dd.MM.yyyy HH:mm') + N' randevusunu '
                       + CASE @Yanit WHEN 'GELIYORUM' THEN N'onayladı.' ELSE N'iptal etti.' END);
    COMMIT;

    SELECT @RandevuId AS RandevuId, CASE @Yanit WHEN 'GELIYORUM' THEN 3 ELSE 4 END AS YeniDurumId;
END;
GO

/* ---------- GÜN SONU: GELMEDİ İŞARETLE ---------- */
CREATE OR ALTER PROCEDURE dbo.sp_GelmeyenleriIsaretle
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE r
       SET DurumId = 6, GuncellemeTarihi = SYSDATETIME()
      FROM dbo.Randevular r
     WHERE r.DurumId IN (1, 2, 3)
       AND r.BitisZamani < SYSDATETIME()
       AND NOT EXISTS (SELECT 1 FROM dbo.Muayeneler m WHERE m.RandevuId = r.RandevuId);
    SELECT @@ROWCOUNT AS IsaretlenenSayisi;
END;
GO
