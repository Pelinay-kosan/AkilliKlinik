/* =============================================================
   08 - "Stajyer" rolünün görünen adı "Asistan" olur.
   Tekrar çalıştırılabilir; tablo ve sütun adları değişmez.
   ============================================================= */
USE AkilliKlinikDB;
GO
SET NOCOUNT ON;
GO
UPDATE dbo.Roller SET RolAdi = N'Asistan' WHERE RolId = 4 AND RolAdi <> N'Asistan';
GO
