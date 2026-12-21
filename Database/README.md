# AkilliKlinikDB kurulumu

1. SSMS'i açın ve SQL Server'a bağlanın (ör. `.\SQLEXPRESS`).
2. Scriptleri **sırasıyla** açıp çalıştırın (F5):
   - `01_Tablolar.sql` – veritabanını ve 22 tabloyu oluşturur
   - `02_Indexler.sql` – çakışma önleyen filtreli UNIQUE index'ler
   - `03_ViewVeSakliYordamlar.sql` – view'lar, slot / randevu / triyaj / SMS yordamları
   - `04_BaslangicVerisi.sql` – poliklinik, doktor, semptom, ICD-10, ilaç ve demo randevular
3. Baştan kurmak için: `DROP DATABASE AkilliKlinikDB;` ve tekrar 1. adım.

Demo randevular scriptin çalıştırıldığı güne göre üretilir (son 3 hafta + önümüzdeki 1 hafta).
Sunumdan bir gün önce scriptleri yeniden çalıştırırsanız grafikler ve takvim güncel görünür.

## Demo kullanıcılar (şifre hepsinde `Demo123!`)

| Rol | E-posta |
| --- | --- |
| Yönetici | selin.aydin@klinik.com |
| Doktor (Dahiliye) | mehmet.yilmaz@klinik.com |
| Doktor (Kardiyoloji) | ahmet.demir@klinik.com |
| Hasta | pelin.yildiz@klinik.com |

## Hızlı test

```sql
EXEC sp_TriyajOner N'İki gündür başım çok ağrıyor ve midem bulanıyor';
EXEC sp_MusaitSlotlar @DoktorId = 1, @Tarih = '2026-12-14';
```
