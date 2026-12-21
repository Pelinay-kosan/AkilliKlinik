/* =============================================================
   09 - Demo yönetici hesabını bir kez onarır.
   Giriş "E-posta veya şifre hatalı" diyorsa yönetici kaydı
   çekirdek veriden sapmış demektir. Bu betik yalnızca İLK
   çalıştırmada hesabı selin.aydin@klinik.com / Demo123! haline
   getirir, aktif eder ve rolünü Yönetici yapar; sonra
   IslemLoglari'na bir işaret bırakır ve bir daha dokunmaz.
   ============================================================= */
USE AkilliKlinikDB;
GO
SET NOCOUNT ON;
GO
IF NOT EXISTS (SELECT 1 FROM dbo.IslemLoglari WHERE Islem = N'YoneticiOnarimi')
BEGIN
    DECLARE @id INT = (SELECT TOP 1 KullaniciId FROM dbo.Kullanicilar WHERE Eposta IN (N'selin.aydin@klinik.com', N'yonetici@klinik.com'));
    IF @id IS NULL
        SET @id = (SELECT KullaniciId FROM dbo.Kullanicilar WHERE TcKimlikNo = '10000000146');

    IF @id IS NULL
    BEGIN
        INSERT dbo.Kullanicilar (TcKimlikNo, Ad, Soyad, Eposta, Telefon, SifreHash, SifreSalt, RolId)
        VALUES ('10000000146', N'Selin', N'Aydın', N'selin.aydin@klinik.com', '05550000001',
                'BEzjgapLq7EDPrp7f3+rtOE3YiJMeo3SiVv/DG9MH3A=', 'Hm1rJflGajXkcIyDLgc7/Q==', 3);
        SET @id = SCOPE_IDENTITY();
    END
    ELSE
        UPDATE dbo.Kullanicilar
           SET Eposta    = N'selin.aydin@klinik.com',
               SifreHash = 'BEzjgapLq7EDPrp7f3+rtOE3YiJMeo3SiVv/DG9MH3A=',
               SifreSalt = 'Hm1rJflGajXkcIyDLgc7/Q==',
               RolId     = 3,
               AktifMi   = 1
         WHERE KullaniciId = @id;

    INSERT dbo.IslemLoglari (KullaniciId, Islem, Detay)
    VALUES (@id, N'YoneticiOnarimi', N'Demo yönetici hesabı onarıldı (selin.aydin@klinik.com / Demo123!).');
END
GO
