/* =============================================================
   02 - Index'ler (çakışma önleme + performans)
   ============================================================= */
USE AkilliKlinikDB;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
-- İptal edilmemiş randevularda aynı doktor + aynı başlangıç saati tekrar edemez (DurumId 4 = İptal Edildi)
CREATE UNIQUE INDEX UX_Randevu_Doktor_Saat ON dbo.Randevular (DoktorId, BaslangicZamani) WHERE DurumId <> 4;
-- Hasta aynı saatte iki farklı doktora randevu alamaz
CREATE UNIQUE INDEX UX_Randevu_Hasta_Saat  ON dbo.Randevular (HastaId,  BaslangicZamani) WHERE DurumId <> 4;

CREATE INDEX IX_Randevular_Baslangic ON dbo.Randevular (BaslangicZamani) INCLUDE (DoktorId, HastaId, DurumId);
CREATE INDEX IX_Doktorlar_Poliklinik ON dbo.Doktorlar (PoliklinikId);
CREATE INDEX IX_Bildirimler_Okunmamis ON dbo.Bildirimler (AliciKullaniciId) WHERE OkunduMu = 0;
CREATE INDEX IX_Sms_Randevu ON dbo.SmsKayitlari (RandevuId);
CREATE INDEX IX_HastaSaglik_Hasta ON dbo.HastaSaglikBilgileri (HastaId);
GO
