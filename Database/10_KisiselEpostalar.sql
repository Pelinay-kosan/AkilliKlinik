/* =============================================================
   10 - Demo hesapların e-postaları kişinin adıyla olur:
        yonetici@klinik.com -> selin.aydin@klinik.com (Selin Aydın)
        hasta@klinik.com    -> pelin.yildiz@klinik.com (Pelin Yıldız)
   Tekrar çalıştırılabilir; yeni adres zaten kullanılıyorsa dokunmaz.
   ============================================================= */
USE AkilliKlinikDB;
GO
SET NOCOUNT ON;
GO
IF NOT EXISTS (SELECT 1 FROM dbo.Kullanicilar WHERE Eposta = N'selin.aydin@klinik.com')
    UPDATE dbo.Kullanicilar SET Eposta = N'selin.aydin@klinik.com' WHERE Eposta = N'yonetici@klinik.com';
IF NOT EXISTS (SELECT 1 FROM dbo.Kullanicilar WHERE Eposta = N'pelin.yildiz@klinik.com')
    UPDATE dbo.Kullanicilar SET Eposta = N'pelin.yildiz@klinik.com' WHERE Eposta = N'hasta@klinik.com';
GO
