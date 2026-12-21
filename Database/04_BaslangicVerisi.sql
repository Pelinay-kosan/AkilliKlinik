/* =============================================================
   04 - Başlangıç ve demo verisi
   Tüm demo kullanıcıların şifresi: Demo123!
     Yönetici : selin.aydin@klinik.com
     Doktor   : mehmet.yilmaz@klinik.com (Dahiliye) ... (10 doktor)
     Hasta    : pelin.yildiz@klinik.com
   Demo randevuları çalıştırıldığı güne göre (son 3 hafta + önümüzdeki 1 hafta) üretilir.
   ============================================================= */
USE AkilliKlinikDB;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;

INSERT dbo.Roller (RolId, RolAdi) VALUES (1, N'Hasta'), (2, N'Doktor'), (3, N'Yonetici');

INSERT dbo.RandevuDurumlari (DurumId, Ad) VALUES
 (1, N'Beklemede'), (2, N'SMS Gönderildi'), (3, N'Onaylandı'),
 (4, N'İptal Edildi'), (5, N'Tamamlandı'), (6, N'Gelmedi');

INSERT dbo.Poliklinikler (Ad, Aciklama, Renk) VALUES
 (N'Dahiliye', N'İç hastalıkları', '#4F81BD'),
 (N'Kardiyoloji', N'Kalp ve damar hastalıkları', '#C0504D'),
 (N'Nöroloji', N'Sinir sistemi hastalıkları', '#8064A2'),
 (N'Ortopedi', N'Kemik, kas ve eklem hastalıkları', '#F79646'),
 (N'Kulak Burun Boğaz', N'KBB hastalıkları', '#4BACC6'),
 (N'Dermatoloji', N'Cilt hastalıkları', '#9BBB59'),
 (N'Göz Hastalıkları', N'Göz ve görme bozuklukları', '#2C4D75'),
 (N'Göğüs Hastalıkları', N'Akciğer ve solunum yolu hastalıkları', '#772C2A');

INSERT dbo.Kullanicilar (TcKimlikNo, Ad, Soyad, Eposta, Telefon, SifreHash, SifreSalt, RolId) VALUES
 ('10000000146', N'Selin', N'Aydın', N'selin.aydin@klinik.com', '05550000001', 'BEzjgapLq7EDPrp7f3+rtOE3YiJMeo3SiVv/DG9MH3A=', 'Hm1rJflGajXkcIyDLgc7/Q==', 3),
 ('20000000114', N'Mehmet', N'Yılmaz', N'mehmet.yilmaz@klinik.com', '05550000011', 'OIGlokKrW6DIGc5ptGBSeb0MP0pAaQoeYS+LEvAXKPQ=', 'nNdan0a46M3MpQckntbqNA==', 2),
 ('20000000282', N'Zeynep', N'Kaya', N'zeynep.kaya@klinik.com', '05550000012', '5tGajHu6fhYCNzXRI+X+bONaXYHJpDLy6IZ3WFy1KWM=', 'f9GIjLcAS2V2SuCxNHk4tA==', 2),
 ('20000000350', N'Ahmet', N'Demir', N'ahmet.demir@klinik.com', '05550000013', 'pOecrE4q/grrqqaRs6KgPF+42aWnewaGzOhVqcwQ5Jo=', 'cZaOhGCRa6CRk1sq/dJvqA==', 2),
 ('20000000428', N'Elif', N'Şahin', N'elif.sahin@klinik.com', '05550000014', 'HqaH1ZC9MTiraMs+NOh92msIdWxACetvbZFj/gJU2rw=', 'YfjlRasSmDHP8AOZV/EbbA==', 2),
 ('20000000596', N'Murat', N'Çelik', N'murat.celik@klinik.com', '05550000015', 'iBUGul1sMymo5oaYRTOtNZLWlNd8WR3VFcxh8s8z+CU=', 'MRS1taPjc1g2oD1rB/tA5w==', 2),
 ('20000000664', N'Ayşe', N'Öztürk', N'ayse.ozturk@klinik.com', '05550000016', 'K7m1/5KZerVq8aP2jtiR2IOVWVrpPPALRUW0ap6Dh9I=', 'a3oxefxSA1ZcJm5ChHE/lA==', 2),
 ('20000000732', N'Can', N'Arslan', N'can.arslan@klinik.com', '05550000017', 'LdTo4qnxzVB6v+Rr0TJRvPE5V/r1CdNQdQqT02vZcxs=', 'du0JEc+88Wy7KS97hJThwA==', 2),
 ('20000000800', N'Deniz', N'Koç', N'deniz.koc@klinik.com', '05550000018', 'xWO4Lx1rx4fCmvDz/9IjXfGsTBKzP6h+URWN1zYGhKQ=', 'esLEYFeIulOmzLfkWzFuFQ==', 2),
 ('20000000978', N'Burak', N'Kurt', N'burak.kurt@klinik.com', '05550000019', 'RagxEAAim4F1agmAkk9ZcpfJuwsv0KUTRhdzkBJbfpw=', 'krtQ/nqViNJ8ZPd4XiCcKQ==', 2),
 ('20000001036', N'Gizem', N'Aslan', N'gizem.aslan@klinik.com', '05550000020', 'Yksr8Qe25DBPZ+TY7JUaH/O3A3TAhdOApdvKT0/8imw=', 'PnDzdSVeZFDSkAr4QoGDaw==', 2),
 ('30000000182', N'Pelin', N'Yıldız', N'pelin.yildiz@klinik.com', '05551112233', 'm5cU1l5xP6LbTsc5ZkP8gnubpGEkSr1hJYW6a4jwsjo=', 'NVLMjJ8Rgrl/MnL4XhEhKg==', 1),
 ('30000000250', N'Emre', N'Polat', N'emre.polat@mail.com', '05551112234', 'Byol4EbYRS2HcmyphMQBcsSgoDofCGfCGaCX5x7/c8s=', 'lgEQYfXIXL+k/L3kCvgOWQ==', 1),
 ('30000000328', N'Merve', N'Güneş', N'merve.gunes@mail.com', '05551112235', 'hnRRkILgoUGWcqmxLcpT5HaniZtxg/ZXRcZp8YPeTxQ=', 'pelJp16IteRhj19xtUEMPA==', 1),
 ('30000000496', N'Okan', N'Taş', N'okan.tas@mail.com', '05551112236', 'FVKXlnI0hUK2mPgmhPL4pL46OWwGDubeFTJgUe0pDKs=', 'OETjgiqEsRFvJ9W3IyL5gg==', 1),
 ('30000000564', N'Buse', N'Erdem', N'buse.erdem@mail.com', '05551112237', 'WkRZ5PxGfveuUoT6wUYlAxhZbHBNUihH8Nhm3I0VV2w=', '80ZeReBvXAmVY/bvstCb2g==', 1),
 ('30000000632', N'Kerem', N'Aksoy', N'kerem.aksoy@mail.com', '05551112238', 'Cfe4ZaMeECguPIK+0tBb2+VumyrRBWJk0Q+GS8m1Q8A=', 'rzKdFwpjLq1YBCgacpGs/g==', 1),
 ('30000000700', N'Ece', N'Kılıç', N'ece.kilic@mail.com', '05551112239', 'wAJ9iu8506TBuCKX/p+Oexwm2LwnZjSBqN3G1yjWgAM=', '9deY99G0OZ6OzCer6VmknQ==', 1),
 ('30000000878', N'Tolga', N'Bulut', N'tolga.bulut@mail.com', '05551112240', 'eVgML5bIuTxN7qPbKB+k/+HWuxXvISunzV5OLYF0Css=', 'zmOhOvLBqAX7tycHmhfpLQ==', 1);

-- Doktorlar (KullaniciId 2-11)
INSERT dbo.Doktorlar (KullaniciId, PoliklinikId, Unvan, MuayeneSuresiDk) VALUES
 (2, 1, N'Uzm. Dr.', 15), (3, 1, N'Dr.', 20), (4, 2, N'Doç. Dr.', 20), (5, 2, N'Uzm. Dr.', 20),
 (6, 3, N'Prof. Dr.', 20), (7, 4, N'Uzm. Dr.', 15), (8, 5, N'Uzm. Dr.', 15), (9, 6, N'Dr.', 20),
 (10, 7, N'Uzm. Dr.', 15), (11, 8, N'Doç. Dr.', 20);

-- Çalışma saatleri: hafta içi 09:00-17:00, öğle arası 12:00-13:00
INSERT dbo.DoktorCalismaSaatleri (DoktorId, Gun, BaslangicSaati, BitisSaati, OgleArasiBaslangic, OgleArasiBitis)
SELECT d.DoktorId, g.Gun, '09:00', '17:00', '12:00', '13:00'
FROM dbo.Doktorlar d CROSS JOIN (VALUES (1),(2),(3),(4),(5)) g(Gun);
-- Dahiliye'de cumartesi yarım gün nöbet (demo hafta sonuna denk gelirse de randevu alınabilsin)
INSERT dbo.DoktorCalismaSaatleri (DoktorId, Gun, BaslangicSaati, BitisSaati) VALUES (1, 6, '09:00', '13:00'), (2, 7, '10:00', '14:00');

-- Hastalar (KullaniciId 12-19)
INSERT dbo.Hastalar (KullaniciId, DogumTarihi, Cinsiyet, KanGrubu, Adres, AcilDurumKisi, AcilDurumTelefon) VALUES
 (12, '2001-04-12', 'K', 'A Rh+', N'Kadıköy, İstanbul', N'Ali Yıldız', '05559990001'),
 (13, '1985-09-30', 'E', '0 Rh+', N'Çankaya, Ankara', NULL, NULL),
 (14, '1993-01-17', 'K', 'B Rh-', N'Bornova, İzmir', NULL, NULL),
 (15, '1960-06-05', 'E', 'AB Rh+', N'Nilüfer, Bursa', N'Seda Taş', '05559990004'),
 (16, '1999-11-21', 'K', 'A Rh-', N'Muratpaşa, Antalya', NULL, NULL),
 (17, '1978-03-08', 'E', '0 Rh-', N'Selçuklu, Konya', NULL, NULL),
 (18, '2004-07-14', 'K', 'B Rh+', N'Tepebaşı, Eskişehir', NULL, NULL),
 (19, '1955-12-02', 'E', 'A Rh+', N'Atakum, Samsun', N'Nur Bulut', '05559990008');

INSERT dbo.HastaSaglikBilgileri (HastaId, Tur, Ad, Aciklama) VALUES
 (1, 'Alerji', N'Penisilin', N'Döküntü ve nefes darlığı'),
 (1, 'Kronik', N'Astım', N'Hafif, inhaler kullanıyor'),
 (2, 'Kronik', N'Tip 2 Diyabet', N'Metformin kullanıyor'),
 (4, 'Kronik', N'Hipertansiyon', NULL),
 (4, 'Kronik', N'Koroner arter hastalığı', N'2019 stent'),
 (4, 'Alerji', N'Aspirin', NULL),
 (6, 'Alerji', N'Polen', N'Mevsimsel'),
 (8, 'Kronik', N'KOAH', NULL);

-- Semptomlar, anahtar kelimeler ve poliklinik ağırlıkları
INSERT dbo.Semptomlar (Ad) VALUES
 (N'Baş ağrısı'),
 (N'Baş dönmesi'),
 (N'Uyuşma ve karıncalanma'),
 (N'Bayılma'),
 (N'Unutkanlık'),
 (N'Titreme (el)'),
 (N'Göğüs ağrısı'),
 (N'Çarpıntı'),
 (N'Tansiyon yüksekliği'),
 (N'Ayaklarda şişlik'),
 (N'Nefes darlığı'),
 (N'Öksürük'),
 (N'Hırıltı'),
 (N'Ateş'),
 (N'Halsizlik'),
 (N'Karın ağrısı'),
 (N'Bulantı ve kusma'),
 (N'İshal'),
 (N'Kabızlık'),
 (N'Sık idrara çıkma'),
 (N'Kilo kaybı'),
 (N'Bel ağrısı'),
 (N'Boyun ağrısı'),
 (N'Diz ağrısı'),
 (N'Eklem ağrısı'),
 (N'Kırık şüphesi'),
 (N'Kas ağrısı'),
 (N'Boğaz ağrısı'),
 (N'Kulak ağrısı'),
 (N'İşitme kaybı'),
 (N'Burun tıkanıklığı'),
 (N'Burun kanaması'),
 (N'Kaşıntı'),
 (N'Döküntü'),
 (N'Sivilce'),
 (N'Ben değişikliği'),
 (N'Saç dökülmesi'),
 (N'Bulanık görme'),
 (N'Göz kızarıklığı'),
 (N'Göz ağrısı');

INSERT dbo.SemptomAnahtarKelimeleri (SemptomId, Kelime) VALUES
 (1, N'baş ağrı'),
 (1, N'başım ağrı'),
 (1, N'migren'),
 (1, N'başım zonkl'),
 (2, N'baş dönme'),
 (2, N'başım dön'),
 (2, N'vertigo'),
 (2, N'denge'),
 (3, N'uyuşma'),
 (3, N'uyuşuyor'),
 (3, N'karıncalan'),
 (4, N'bayıl'),
 (4, N'bilinç kayb'),
 (5, N'unutkan'),
 (5, N'hafıza'),
 (6, N'elim titri'),
 (6, N'ellerim titri'),
 (6, N'titreme'),
 (7, N'göğüs ağrı'),
 (7, N'göğsüm ağrı'),
 (7, N'göğsümde ağrı'),
 (7, N'göğsümde baskı'),
 (8, N'çarpıntı'),
 (8, N'kalbim hızlı'),
 (8, N'kalp atış'),
 (9, N'tansiyon'),
 (9, N'hipertansiyon'),
 (10, N'ayaklarım şiş'),
 (10, N'ayakta şişlik'),
 (10, N'bacaklarım şiş'),
 (10, N'ödem'),
 (11, N'nefes darlığı'),
 (11, N'nefes alamı'),
 (11, N'nefesim daral'),
 (11, N'solunum'),
 (12, N'öksürük'),
 (12, N'öksürüyorum'),
 (12, N'balgam'),
 (13, N'hırıltı'),
 (13, N'hışıltı'),
 (14, N'ateş'),
 (14, N'ateşim'),
 (15, N'halsiz'),
 (15, N'yorgun'),
 (15, N'bitkin'),
 (16, N'karın ağrı'),
 (16, N'karnım ağrı'),
 (16, N'mide ağrı'),
 (16, N'midem ağrı'),
 (17, N'bulantı'),
 (17, N'mide bulan'),
 (17, N'kusma'),
 (17, N'kusuyorum'),
 (18, N'ishal'),
 (19, N'kabız'),
 (20, N'sık idrar'),
 (20, N'çok su içiyorum'),
 (20, N'ağız kuruluğu'),
 (21, N'kilo kayb'),
 (21, N'kilo veriyorum'),
 (21, N'zayıflıyorum'),
 (22, N'bel ağrı'),
 (22, N'belim'),
 (22, N'bel fıtığı'),
 (23, N'boyun ağrı'),
 (23, N'boynum'),
 (23, N'boyun fıtığı'),
 (24, N'diz ağrı'),
 (24, N'dizim'),
 (24, N'dizlerim'),
 (24, N'diz kapağ'),
 (25, N'eklem'),
 (25, N'omuz ağrı'),
 (25, N'omzum'),
 (25, N'bilek ağrı'),
 (25, N'bileğim'),
 (26, N'kırık'),
 (26, N'düştüm'),
 (26, N'burkul'),
 (26, N'çatlak'),
 (27, N'kas ağrı'),
 (27, N'kaslarım'),
 (27, N'tutulma'),
 (28, N'boğaz ağrı'),
 (28, N'boğazım ağrı'),
 (28, N'yutkun'),
 (28, N'bademcik'),
 (29, N'kulak ağrı'),
 (29, N'kulağım'),
 (29, N'kulak akıntı'),
 (30, N'işitme'),
 (30, N'duyamıyorum'),
 (30, N'kulak çınla'),
 (30, N'çınlama'),
 (31, N'burun tıkan'),
 (31, N'burnum tıkan'),
 (31, N'sinüzit'),
 (31, N'geniz akıntı'),
 (31, N'horlama'),
 (32, N'burun kanam'),
 (32, N'burnum kana'),
 (33, N'kaşıntı'),
 (33, N'kaşınıyor'),
 (34, N'döküntü'),
 (34, N'kızarıklık'),
 (34, N'kurdeşen'),
 (35, N'sivilce'),
 (35, N'akne'),
 (36, N'ben değiş'),
 (36, N'benim değiş'),
 (36, N'benlerim'),
 (36, N'leke'),
 (37, N'saç dökül'),
 (37, N'saçım dökül'),
 (38, N'bulanık'),
 (38, N'göremiyorum'),
 (38, N'görme'),
 (39, N'göz kızar'),
 (39, N'gözüm kızar'),
 (39, N'göz kaşın'),
 (39, N'gözüm kaşın'),
 (39, N'çapak'),
 (40, N'göz ağrı'),
 (40, N'gözüm ağrı'),
 (40, N'gözümde ağrı'),
 (40, N'gözüm yanı');

INSERT dbo.SemptomPoliklinik (SemptomId, PoliklinikId, Agirlik) VALUES
 (1, 3, 8),
 (1, 1, 3),
 (1, 7, 2),
 (2, 3, 6),
 (2, 5, 6),
 (2, 1, 3),
 (3, 3, 9),
 (3, 4, 3),
 (4, 3, 6),
 (4, 2, 6),
 (5, 3, 9),
 (6, 3, 8),
 (7, 2, 10),
 (7, 8, 4),
 (7, 1, 2),
 (8, 2, 10),
 (8, 1, 2),
 (9, 2, 7),
 (9, 1, 6),
 (10, 2, 7),
 (10, 1, 4),
 (11, 8, 9),
 (11, 2, 6),
 (12, 8, 9),
 (12, 5, 4),
 (12, 1, 2),
 (13, 8, 9),
 (14, 1, 8),
 (14, 5, 3),
 (15, 1, 9),
 (16, 1, 10),
 (17, 1, 9),
 (17, 3, 2),
 (18, 1, 10),
 (19, 1, 10),
 (20, 1, 9),
 (21, 1, 9),
 (22, 4, 9),
 (22, 3, 4),
 (23, 4, 8),
 (23, 3, 4),
 (24, 4, 10),
 (25, 4, 9),
 (25, 1, 2),
 (26, 4, 10),
 (27, 4, 6),
 (27, 1, 4),
 (28, 5, 10),
 (28, 1, 3),
 (29, 5, 10),
 (30, 5, 10),
 (31, 5, 10),
 (32, 5, 9),
 (32, 2, 2),
 (33, 6, 10),
 (34, 6, 10),
 (34, 1, 2),
 (35, 6, 10),
 (36, 6, 9),
 (37, 6, 10),
 (38, 7, 10),
 (38, 3, 3),
 (39, 7, 10),
 (40, 7, 9),
 (40, 3, 2);

INSERT dbo.Tanilar (IcdKodu, Ad) VALUES
 ('I10', N'Esansiyel (primer) hipertansiyon'),
 ('I20.9', N'Angina pektoris, tanımlanmamış'),
 ('I25.1', N'Aterosklerotik kalp hastalığı'),
 ('I48', N'Atriyal fibrilasyon ve flatter'),
 ('I50.9', N'Kalp yetmezliği, tanımlanmamış'),
 ('R00.2', N'Çarpıntı'),
 ('R07.4', N'Göğüs ağrısı, tanımlanmamış'),
 ('E11.9', N'Tip 2 diabetes mellitus, komplikasyonsuz'),
 ('E03.9', N'Hipotiroidi, tanımlanmamış'),
 ('E78.5', N'Hiperlipidemi, tanımlanmamış'),
 ('D50.9', N'Demir eksikliği anemisi'),
 ('K21.9', N'Gastro-özofageal reflü hastalığı'),
 ('K29.7', N'Gastrit, tanımlanmamış'),
 ('K58.9', N'İrritabl bağırsak sendromu'),
 ('K59.0', N'Kabızlık'),
 ('A09', N'Gastroenterit ve kolit'),
 ('N39.0', N'İdrar yolu enfeksiyonu'),
 ('R50.9', N'Ateş, tanımlanmamış'),
 ('R53', N'Halsizlik ve yorgunluk'),
 ('J00', N'Akut nazofarenjit (soğuk algınlığı)'),
 ('J02.9', N'Akut farenjit'),
 ('J03.9', N'Akut tonsillit'),
 ('J01.9', N'Akut sinüzit'),
 ('J30.4', N'Alerjik rinit'),
 ('H66.9', N'Otitis media'),
 ('H61.2', N'Buşon (kulak kiri tıkacı)'),
 ('H81.1', N'Benign paroksismal pozisyonel vertigo'),
 ('J20.9', N'Akut bronşit'),
 ('J45.9', N'Astım'),
 ('J44.9', N'Kronik obstrüktif akciğer hastalığı'),
 ('J18.9', N'Pnömoni, tanımlanmamış'),
 ('G43.9', N'Migren'),
 ('G44.2', N'Gerilim tipi baş ağrısı'),
 ('G40.9', N'Epilepsi'),
 ('G62.9', N'Polinöropati'),
 ('G56.0', N'Karpal tünel sendromu'),
 ('G20', N'Parkinson hastalığı'),
 ('M54.5', N'Bel ağrısı'),
 ('M54.2', N'Boyun ağrısı'),
 ('M51.1', N'Lomber disk hernisi'),
 ('M17.9', N'Diz osteoartriti'),
 ('M75.1', N'Rotator manşet sendromu'),
 ('S93.4', N'Ayak bileği burkulması'),
 ('M79.1', N'Miyalji'),
 ('L20.9', N'Atopik dermatit'),
 ('L50.9', N'Ürtiker'),
 ('L70.0', N'Akne vulgaris'),
 ('L63.9', N'Alopesi areata'),
 ('B35.1', N'Tırnak mantarı'),
 ('H10.9', N'Konjonktivit'),
 ('H52.1', N'Miyopi'),
 ('H40.9', N'Glokom'),
 ('H25.9', N'Senil katarakt'),
 ('H04.1', N'Kuru göz sendromu');

INSERT dbo.Ilaclar (Ad, EtkenMadde, Form) VALUES
 (N'Parol 500 mg', N'Parasetamol', N'Tablet'),
 (N'Arveles 25 mg', N'Deksketoprofen', N'Tablet'),
 (N'Majezik 100 mg', N'Flurbiprofen', N'Tablet'),
 (N'Augmentin 1000 mg', N'Amoksisilin + Klavulanik asit', N'Tablet'),
 (N'Klacid 500 mg', N'Klaritromisin', N'Tablet'),
 (N'Cipro 500 mg', N'Siprofloksasin', N'Tablet'),
 (N'Desloratadin 5 mg', N'Desloratadin', N'Tablet'),
 (N'Aerius Şurup', N'Desloratadin', N'Şurup'),
 (N'Ventolin İnhaler', N'Salbutamol', N'İnhaler'),
 (N'Seretide Diskus', N'Flutikazon + Salmeterol', N'İnhaler'),
 (N'Nexium 40 mg', N'Esomeprazol', N'Tablet'),
 (N'Lansor 30 mg', N'Lansoprazol', N'Kapsül'),
 (N'Metpamid 10 mg', N'Metoklopramid', N'Tablet'),
 (N'Buscopan 10 mg', N'Hiyosin butilbromür', N'Tablet'),
 (N'Glifor 1000 mg', N'Metformin', N'Tablet'),
 (N'Euthyrox 50 mcg', N'Levotiroksin', N'Tablet'),
 (N'Ferro Sanol', N'Demir sülfat', N'Kapsül'),
 (N'Beloc Zok 50 mg', N'Metoprolol', N'Tablet'),
 (N'Coraspin 100 mg', N'Asetilsalisilik asit', N'Tablet'),
 (N'Lipitor 20 mg', N'Atorvastatin', N'Tablet'),
 (N'Norvasc 5 mg', N'Amlodipin', N'Tablet'),
 (N'Delix 5 mg', N'Ramipril', N'Tablet'),
 (N'Relpax 40 mg', N'Eletriptan', N'Tablet'),
 (N'Lyrica 75 mg', N'Pregabalin', N'Kapsül'),
 (N'Muscoril 4 mg', N'Tiyokolşikosid', N'Kapsül'),
 (N'Voltaren Jel', N'Diklofenak', N'Jel'),
 (N'Fucidin Krem', N'Fusidik asit', N'Krem'),
 (N'Benzamycin Jel', N'Eritromisin + Benzoil peroksit', N'Jel'),
 (N'Tobradex Göz Damlası', N'Tobramisin + Deksametazon', N'Damla'),
 (N'Refresh Göz Damlası', N'Karboksimetilselüloz', N'Damla');

/* ---------- Demo randevular ----------
   Son 21 gün: hafta içi her doktora saat başı randevular (Tamamlandı / Gelmedi / İptal karışık).
   Poliklinik yoğunluğu farklı görünsün diye her poliklinikte doluluk oranı farklıdır. */
DECLARE @Bugun DATE = CAST(SYSDATETIME() AS DATE);
DECLARE @Vaka TABLE (PoliklinikId INT, No INT, Sikayet NVARCHAR(300), Bulgu NVARCHAR(300), Notu NVARCHAR(300), IcdKodu VARCHAR(10));
INSERT @Vaka VALUES
 (1, 1, N'3 gündür ateşim var, halsizim ve iştahım yok', N'Ateş 38.2°C, boğaz hafif hiperemik, akciğer sesleri doğal.', N'Bol sıvı, istirahat. Ateş 3 günden uzun sürerse kontrol.', 'R50.9'),
 (1, 2, N'Midem yanıyor, yemekten sonra ekşime oluyor', N'Epigastrik hassasiyet, defans yok.', N'Baharatlı ve geç saatte yemekten kaçınılmalı. PPI 4 hafta.', 'K21.9'),
 (1, 3, N'Sürekli yorgunum, çabuk üşüyorum', N'Cilt kuru, TSH yüksek saptandı.', N'Tiroid hormon replasmanı başlandı, 6 hafta sonra TSH kontrolü.', 'E03.9'),
 (1, 4, N'İdrar yaparken yanma ve sık idrara çıkma', N'Suprapubik hassasiyet, tam idrarda lökosit (+).', N'Antibiyotik 7 gün, bol su. Kültür sonucuyla kontrol.', 'N39.0'),
 (1, 5, N'Şeker hastalığım var, ilaçlarımı yazdırmam ve tahlil yaptırmam gerekiyor', N'HbA1c %7.4, kan basıncı 130/80.', N'Diyet ve egzersize uyum, metformin devam. 3 ay sonra HbA1c.', 'E11.9'),
 (2, 1, N'Merdiven çıkarken göğsümde sıkışma oluyor', N'EKG''de belirgin ST değişikliği yok, TA 145/90.', N'Efor testi ve ekokardiyografi planlandı.', 'I20.9'),
 (2, 2, N'Kalbim çarpıyor, bazen nefesim daralıyor', N'Nabız düzensiz, EKG''de atriyal fibrilasyon.', N'Hız kontrolü ve antikoagülan değerlendirmesi. Holter takılacak.', 'I48'),
 (2, 3, N'Tansiyonum sık sık yükseliyor, ensem ağrıyor', N'TA 160/100, kalp sesleri ritmik.', N'Tuz kısıtlaması, antihipertansif başlandı. Ev ölçümü kaydı.', 'I10'),
 (2, 4, N'Kolesterolüm yüksek çıktı, ne yapmam gerektiğini öğrenmek istiyorum', N'LDL 182 mg/dL, kardiyak muayene doğal.', N'Statin başlandı, 8 hafta sonra lipid profili.', 'E78.5'),
 (2, 5, N'Göğsümün sol tarafında batma tarzı ağrı', N'Palpasyonla artan ağrı, EKG normal.', N'Kas-iskelet kaynaklı düşünüldü. Ağrı kesici, gerekirse kontrol.', 'R07.4'),
 (3, 1, N'Başımın bir tarafı zonkluyor, ışıktan rahatsız oluyorum', N'Nörolojik muayene doğal.', N'Migren tanısı. Atak tedavisi ve tetikleyici günlüğü.', 'G43.9'),
 (3, 2, N'Ellerimde uyuşma ve karıncalanma var, geceleri artıyor', N'Tinel ve Phalen testleri pozitif.', N'EMG istendi, gece ateli önerildi.', 'G56.0'),
 (3, 3, N'Akşamları başım bant gibi sıkıyor', N'Boyun kaslarında spazm, nörolojik muayene normal.', N'Stres yönetimi, ağrı kesici gerektiğinde.', 'G44.2'),
 (3, 4, N'Ayaklarımda yanma ve uyuşma var', N'Distal duyu kaybı, refleksler azalmış.', N'Vitamin B12 ve şeker taraması istendi.', 'G62.9'),
 (3, 5, N'Başım dönüyor, yatarken dönünce artıyor', N'Dix-Hallpike testi pozitif.', N'Epley manevrası uygulandı, egzersizler anlatıldı.', 'H81.1'),
 (4, 1, N'Belim ağrıyor, sağ bacağıma vuruyor', N'Düz bacak kaldırma testi sağda 40°''de pozitif.', N'Lomber MR istendi, istirahat ve fizik tedavi.', 'M51.1'),
 (4, 2, N'Dizim ağrıyor, merdiven inerken zorlanıyorum', N'Dizde krepitasyon, hafif efüzyon.', N'Kilo kontrolü, kuadriseps egzersizleri.', 'M17.9'),
 (4, 3, N'Ayak bileğimi burktum, şişti', N'Lateral malleol çevresinde ödem, kırık bulgusu yok.', N'Buz, elevasyon, elastik bandaj 1 hafta.', 'S93.4'),
 (4, 4, N'Omzumu kaldıramıyorum, gece ağrıyor', N'Abdüksiyon ağrılı, impingement testleri pozitif.', N'Fizik tedavi ve ağrı kesici. Ultrason planlandı.', 'M75.1'),
 (4, 5, N'Boynum tutuldu, başımı çeviremiyorum', N'Paravertebral kas spazmı, nörolojik defisit yok.', N'Kas gevşetici, sıcak uygulama.', 'M54.2'),
 (5, 1, N'Boğazım çok ağrıyor, yutkunamıyorum', N'Tonsiller hipertrofik ve eksüdalı.', N'Antibiyotik 10 gün, gargara.', 'J03.9'),
 (5, 2, N'Kulağım ağrıyor ve tıkalı hissediyorum', N'Kulak zarı hiperemik ve bombe.', N'Antibiyotik ve ağrı kesici, 10 gün sonra kontrol.', 'H66.9'),
 (5, 3, N'Burnum sürekli akıyor, hapşırıyorum', N'Konkalar soluk ve ödemli.', N'Antihistaminik ve burun spreyi, alerji testi önerildi.', 'J30.4'),
 (5, 4, N'Alnımda ve yanaklarımda basınç, burnum tıkalı', N'Sinüs bölgesinde hassasiyet, pürülan akıntı.', N'Antibiyotik ve burun yıkama.', 'J01.9'),
 (5, 5, N'Kulağım duymuyor, uğulduyor', N'Dış kulak yolunda buşon.', N'Buşon temizlendi, işitme rahatladı.', 'H61.2'),
 (6, 1, N'Vücudumda kaşıntılı kabarıklıklar çıktı', N'Gövdede yaygın ürtikeryal plaklar.', N'Antihistaminik, olası tetikleyiciler sorgulandı.', 'L50.9'),
 (6, 2, N'Yüzümde sivilceler çoğaldı', N'Alında ve yanaklarda papülopüstüler lezyonlar.', N'Topikal tedavi 8 hafta, yağsız ürünler önerildi.', 'L70.0'),
 (6, 3, N'Ellerim kuruyor, çatlıyor ve kaşınıyor', N'Ellerde eritemli, likenifiye plaklar.', N'Nemlendirici ve kortizonlu krem kısa süreli.', 'L20.9'),
 (6, 4, N'Ayak tırnağım kalınlaştı ve renk değiştirdi', N'Tırnakta distal onikoliz ve sarı renk değişimi.', N'Mantar kültürü alındı, topikal tedavi başlandı.', 'B35.1'),
 (6, 5, N'Saçımda yuvarlak bir kel bölge oluştu', N'Oksipital bölgede 2 cm alopesi alanı.', N'Topikal tedavi, 6 hafta sonra kontrol.', 'L63.9'),
 (7, 1, N'Gözüm kızardı, çapaklanıyor', N'Bulber konjonktivada hiperemi, mukopürülan akıntı.', N'Antibiyotikli damla 7 gün, el hijyeni.', 'H10.9'),
 (7, 2, N'Gözlerim kuruyor ve yanıyor, bilgisayarda artıyor', N'Schirmer testi düşük.', N'Suni gözyaşı, ekran molası önerildi.', 'H04.1'),
 (7, 3, N'Uzağı bulanık görüyorum', N'Görme keskinliği 0.5, refraksiyon -1.50.', N'Gözlük reçetesi verildi.', 'H52.1'),
 (7, 4, N'Göz tansiyonum var, son zamanlarda gözlerim ağrıyor', N'Göz içi basıncı 24 mmHg.', N'Damla tedavisi, görme alanı testi planlandı.', 'H40.9'),
 (7, 5, N'Görmem giderek bulanıklaşıyor, ışıklar dağılıyor', N'Lenste nükleer opasite.', N'Katarakt ameliyatı için değerlendirme.', 'H25.9'),
 (8, 1, N'Bir haftadır öksürüğüm geçmiyor, balgam çıkarıyorum', N'Dinlemekle yaygın ronküs.', N'Bol sıvı, balgam söktürücü; ateş olursa kontrol.', 'J20.9'),
 (8, 2, N'Nefes darlığım var, göğsümden hışıltı geliyor', N'Ekspiryum uzun, yaygın wheezing.', N'Kurtarıcı inhaler ve kontrol edici tedavi düzenlendi.', 'J45.9'),
 (8, 3, N'Sigara içiyorum, sabahları öksürük ve nefes darlığı', N'SFT''de obstrüksiyon.', N'Sigarayı bırakma polikliniğine yönlendirildi, inhaler başlandı.', 'J44.9'),
 (8, 4, N'Ateşim ve göğüs ağrım var, öksürükle artıyor', N'Sağ alt zonda krepitan raller.', N'Akciğer grafisi çekildi, antibiyotik başlandı.', 'J18.9'),
 (8, 5, N'Gece öksürük nöbetlerim oluyor', N'Solunum sesleri doğal, PEF değişken.', N'Astım ön tanısı, SFT ve reversibilite testi istendi.', 'J45.9');


;WITH Gunler AS (
    SELECT TOP (21) CAST(DATEADD(DAY, -ROW_NUMBER() OVER (ORDER BY (SELECT NULL)), @Bugun) AS DATE) AS Tarih
    FROM sys.all_objects
), Saatler AS (
    SELECT s FROM (VALUES (CAST('09:00' AS TIME(0))),('10:00'),('11:00'),('13:00'),('14:00'),('15:00'),('16:00')) v(s)
), Doluluk AS (
    SELECT PoliklinikId, Oran FROM (VALUES (1,90),(2,80),(3,55),(4,75),(5,60),(6,45),(7,50),(8,65)) v(PoliklinikId, Oran)
), Aday AS (
    SELECT d.DoktorId, d.MuayeneSuresiDk,
           DATEADD(MINUTE, DATEDIFF(MINUTE, '00:00', s.s), CAST(g.Tarih AS DATETIME2(0))) AS Baslangic,
           ABS(CHECKSUM(d.DoktorId, g.Tarih, s.s)) AS Tohum, o.Oran
    FROM Gunler g
    CROSS JOIN Saatler s
    CROSS JOIN dbo.Doktorlar d
    JOIN Doluluk o ON o.PoliklinikId = d.PoliklinikId
    WHERE (DATEDIFF(DAY, '19000101', g.Tarih) % 7) < 5
), Secilen AS (
    SELECT DoktorId, MuayeneSuresiDk, Baslangic, Tohum,
           (Tohum / 7) % 8 + 1 AS HastaId,
           CASE WHEN (Tohum / 13) % 100 < 80 THEN 5 WHEN (Tohum / 13) % 100 < 92 THEN 6 ELSE 4 END AS DurumId
    FROM Aday
    WHERE Tohum % 100 < Oran
), Tekil AS (
    SELECT *, ROW_NUMBER() OVER (PARTITION BY HastaId, Baslangic ORDER BY DoktorId) AS rn FROM Secilen
)
INSERT dbo.Randevular (HastaId, DoktorId, BaslangicZamani, BitisZamani, DurumId, Sikayet, IptalNedeni, OlusturmaTarihi)
SELECT t.HastaId, t.DoktorId, t.Baslangic, DATEADD(MINUTE, t.MuayeneSuresiDk, t.Baslangic), t.DurumId,
       v.Sikayet, CASE WHEN t.DurumId = 4 THEN N'Hasta telefonla iptal etti' END,
       DATEADD(DAY, -3, t.Baslangic)
FROM Tekil t
JOIN dbo.Doktorlar d ON d.DoktorId = t.DoktorId
JOIN @Vaka v ON v.PoliklinikId = d.PoliklinikId AND v.No = (t.Tohum / 101) % 5 + 1
WHERE t.rn = 1;

-- Tamamlanan randevular için şikâyete uygun muayene bulgusu, not ve tanı
INSERT dbo.Muayeneler (RandevuId, Sikayet, Bulgular, Notlar, MuayeneTarihi)
SELECT r.RandevuId, r.Sikayet, v.Bulgu, v.Notu, r.BaslangicZamani
FROM dbo.Randevular r
JOIN dbo.Doktorlar d ON d.DoktorId = r.DoktorId
JOIN @Vaka v ON v.PoliklinikId = d.PoliklinikId AND v.Sikayet = r.Sikayet
WHERE r.DurumId = 5;

INSERT dbo.MuayeneTanilari (MuayeneId, TaniId, AnaTaniMi)
SELECT m.MuayeneId, t.TaniId, 1
FROM dbo.Muayeneler m
JOIN dbo.Randevular r ON r.RandevuId = m.RandevuId
JOIN dbo.Doktorlar d ON d.DoktorId = r.DoktorId
JOIN @Vaka v ON v.PoliklinikId = d.PoliklinikId AND v.Sikayet = r.Sikayet
JOIN dbo.Tanilar t ON t.IcdKodu = v.IcdKodu;

/* Önümüzdeki 7 gün: her doktora 3 bekleyen randevu (SMS ve takvim demosu için).
   Demo hastanın (pelin.yildiz@klinik.com) da bugün/yarın bir randevusu olur. */
;WITH Gunler AS (
    SELECT TOP (8) CAST(DATEADD(DAY, ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1, @Bugun) AS DATE) AS Tarih
    FROM sys.all_objects
), Saatler AS (
    SELECT s FROM (VALUES (CAST('09:00' AS TIME(0))),('11:00'),('14:00'),('16:00')) v(s)
), Aday AS (
    SELECT d.DoktorId, d.MuayeneSuresiDk,
           DATEADD(MINUTE, DATEDIFF(MINUTE, '00:00', s.s), CAST(g.Tarih AS DATETIME2(0))) AS Baslangic,
           ABS(CHECKSUM(d.DoktorId, g.Tarih, s.s, 'gelecek')) AS Tohum
    FROM Gunler g CROSS JOIN Saatler s CROSS JOIN dbo.Doktorlar d
    JOIN dbo.DoktorCalismaSaatleri c ON c.DoktorId = d.DoktorId
         AND c.Gun = (DATEDIFF(DAY, '19000101', g.Tarih) % 7) + 1
         AND s.s >= c.BaslangicSaati AND s.s < c.BitisSaati
), Secilen AS (
    SELECT *, (Tohum / 7) % 8 + 1 AS HastaId FROM Aday
    WHERE Baslangic > SYSDATETIME() AND Tohum % 100 < 60
), Tekil AS (
    SELECT *, ROW_NUMBER() OVER (PARTITION BY HastaId, Baslangic ORDER BY DoktorId) AS rn FROM Secilen
)
-- Yaklaşık her altı randevudan biri kontrol, diğerleri yeni şikâyet
INSERT dbo.Randevular (HastaId, DoktorId, BaslangicZamani, BitisZamani, DurumId, Sikayet)
SELECT t.HastaId, t.DoktorId, t.Baslangic, DATEADD(MINUTE, t.MuayeneSuresiDk, t.Baslangic), 1,
       CASE WHEN (t.Tohum / 11) % 6 = 0 THEN N'Kontrol muayenesi: tetkik sonuçlarını göstermek istiyorum' ELSE v.Sikayet END
FROM Tekil t
JOIN dbo.Doktorlar d ON d.DoktorId = t.DoktorId
JOIN @Vaka v ON v.PoliklinikId = d.PoliklinikId AND v.No = (t.Tohum / 101) % 5 + 1
WHERE t.rn = 1;
GO
PRINT N'Demo verisi yüklendi. Tüm kullanıcıların şifresi: Demo123!';
GO
