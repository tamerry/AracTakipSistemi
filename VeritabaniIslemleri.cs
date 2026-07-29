using System;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Configuration;

namespace AracTakipSistemi
{
    public static class VeritabaniIslemleri
    {
        public static string BaglantiCumlesi
        {
            get { return ConfigurationManager.ConnectionStrings["AnaBaglanti"].ConnectionString; }
        }

        public static SqlConnection BaglantiGetir()
        {
            SqlConnection baglanti = new SqlConnection(BaglantiCumlesi);
            baglanti.Open();
            return baglanti;
        }

        private static int DegerBulVeyaEkle(SqlConnection conn, string tabloAdi, string sutunAdi, string idSutunAdi, string deger)
        {
            if (string.IsNullOrWhiteSpace(deger)) deger = "Belirtilmedi";

            string checkQuery = $"SELECT {idSutunAdi} FROM {tabloAdi} WHERE {sutunAdi} = @deger";
            using (SqlCommand cmdCheck = new SqlCommand(checkQuery, conn))
            {
                cmdCheck.Parameters.AddWithValue("@deger", deger);
                object result = cmdCheck.ExecuteScalar();
                if (result != null) return Convert.ToInt32(result);
            }

            string insertQuery = $"INSERT INTO {tabloAdi} ({sutunAdi}) VALUES (@deger); SELECT SCOPE_IDENTITY();";
            using (SqlCommand cmdInsert = new SqlCommand(insertQuery, conn))
            {
                cmdInsert.Parameters.AddWithValue("@deger", deger);
                return Convert.ToInt32(cmdInsert.ExecuteScalar());
            }
        }

        public static DataRow IceridekiAraciBul(string plaka)
        {
            using (SqlConnection conn = BaglantiGetir())
            {
                string query = @"
                    SELECT TOP 1 
                        h.HareketID, k.AdSoyad, f.FirmaAdi, h.DorsePlaka, h.GelisNedeni, h.GirisZamani, h.GirisKm, h.GidilenSirket, h.Aciklama1
                    FROM AracHareketleri h
                    INNER JOIN Araclar a ON h.AracID = a.AracID
                    INNER JOIN Kisiler k ON h.KisiID = k.KisiID
                    INNER JOIN Firmalar f ON h.FirmaID = f.FirmaID
                    WHERE a.Plaka = @plaka AND h.CikisZamani IS NULL
                    ORDER BY h.GirisZamani DESC";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@plaka", plaka);
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();
                        da.Fill(dt);
                        if (dt.Rows.Count > 0) return dt.Rows[0];
                        return null;
                    }
                }
            }
        }

        public static void YeniGirisKaydet(int depoId, string plaka, string kisi, string firma, string dorse, string neden, DateTime girisZamani, int? girisKm, int kullaniciId, string gidilenSirket, string aciklama)
        {
            using (SqlConnection conn = BaglantiGetir())
            {
                int firmaId = DegerBulVeyaEkle(conn, "Firmalar", "FirmaAdi", "FirmaID", firma);
                int kisiId = DegerBulVeyaEkle(conn, "Kisiler", "AdSoyad", "KisiID", kisi);
                int aracId = DegerBulVeyaEkle(conn, "Araclar", "Plaka", "AracID", plaka.ToUpper());

                string insertHareket = @"INSERT INTO AracHareketleri 
                    (DepoID, AracID, KisiID, FirmaID, GirisYapanKullaniciID, DorsePlaka, GelisNedeni, GirisZamani, GirisKm, GidilenSirket, Aciklama1) 
                    VALUES (@Depo, @Arac, @Kisi, @Firma, @Kullanici, @Dorse, @Neden, @GirisZamani, @GirisKm, @GidilenSirket, @Aciklama)";

                using (SqlCommand cmd = new SqlCommand(insertHareket, conn))
                {
                    cmd.Parameters.AddWithValue("@Depo", depoId);
                    cmd.Parameters.AddWithValue("@Arac", aracId);
                    cmd.Parameters.AddWithValue("@Kisi", kisiId);
                    cmd.Parameters.AddWithValue("@Firma", firmaId);
                    cmd.Parameters.AddWithValue("@Kullanici", kullaniciId);
                    cmd.Parameters.AddWithValue("@Dorse", string.IsNullOrWhiteSpace(dorse) ? (object)DBNull.Value : dorse.ToUpper());
                    cmd.Parameters.AddWithValue("@Neden", string.IsNullOrWhiteSpace(neden) ? (object)DBNull.Value : neden);
                    cmd.Parameters.AddWithValue("@GirisZamani", girisZamani);
                    cmd.Parameters.AddWithValue("@GirisKm", girisKm.HasValue ? (object)girisKm.Value : DBNull.Value);
                    cmd.Parameters.AddWithValue("@GidilenSirket", string.IsNullOrWhiteSpace(gidilenSirket) ? (object)DBNull.Value : gidilenSirket);
                    cmd.Parameters.AddWithValue("@Aciklama", string.IsNullOrWhiteSpace(aciklama) ? (object)DBNull.Value : aciklama);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static void CikisGuncelle(int hareketId, string dorse, string neden, DateTime cikisZamani, int? cikisKm, int kullaniciId, string aciklama)
        {
            using (SqlConnection conn = BaglantiGetir())
            {
                string updateQuery = @"UPDATE AracHareketleri 
                                       SET CikisZamani = @CikisZamani, 
                                           CikisYapanKullaniciID = @Kullanici,
                                           DorsePlaka = @Dorse,
                                           GelisNedeni = @Neden,
                                           CikisKm = @CikisKm,
                                           Aciklama1 = @Aciklama
                                       WHERE HareketID = @HareketID";

                using (SqlCommand cmd = new SqlCommand(updateQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@HareketID", hareketId);
                    cmd.Parameters.AddWithValue("@Kullanici", kullaniciId);
                    cmd.Parameters.AddWithValue("@CikisZamani", cikisZamani);
                    cmd.Parameters.AddWithValue("@Dorse", string.IsNullOrWhiteSpace(dorse) ? (object)DBNull.Value : dorse.ToUpper());
                    cmd.Parameters.AddWithValue("@Neden", string.IsNullOrWhiteSpace(neden) ? (object)DBNull.Value : neden);
                    cmd.Parameters.AddWithValue("@CikisKm", cikisKm.HasValue ? (object)cikisKm.Value : DBNull.Value);
                    cmd.Parameters.AddWithValue("@Aciklama", string.IsNullOrWhiteSpace(aciklama) ? (object)DBNull.Value : aciklama);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static DataTable RaporGetir(string arananPlaka = "", DateTime? baslangic = null, DateTime? bitis = null)
        {
            using (SqlConnection conn = BaglantiGetir())
            {
                string query = @"
                    SELECT 
                        h.HareketID AS [Kayıt No],
                        a.Plaka AS [Araç Plaka],
                        k.AdSoyad AS [Sürücü],
                        f.FirmaAdi AS [Geldiği Firma],
                        h.GidilenSirket AS [Gidilen Şirket],
                        h.DorsePlaka AS [Dorse],
                        h.GelisNedeni AS [Geliş Nedeni],
                        h.GirisZamani AS [Giriş Zamanı],
                        h.CikisZamani AS [Çıkış Zamanı],
                        h.GirisKm AS [Giriş KM],
                        h.CikisKm AS [Çıkış KM],
                        h.Aciklama1 AS [Açıklama]
                    FROM AracHareketleri h
                    INNER JOIN Araclar a ON h.AracID = a.AracID
                    INNER JOIN Kisiler k ON h.KisiID = k.KisiID
                    INNER JOIN Firmalar f ON h.FirmaID = f.FirmaID
                    WHERE 1=1 ";

                if (!string.IsNullOrWhiteSpace(arananPlaka)) query += " AND a.Plaka LIKE @plaka ";
                if (baslangic.HasValue && bitis.HasValue) query += " AND h.GirisZamani >= @baslangic AND h.GirisZamani <= @bitis ";

                query += " ORDER BY h.GirisZamani DESC";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    if (!string.IsNullOrWhiteSpace(arananPlaka)) cmd.Parameters.AddWithValue("@plaka", "%" + arananPlaka + "%");
                    if (baslangic.HasValue && bitis.HasValue)
                    {
                        cmd.Parameters.AddWithValue("@baslangic", baslangic.Value.Date);
                        cmd.Parameters.AddWithValue("@bitis", bitis.Value.Date.AddDays(1).AddSeconds(-1));
                    }

                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();
                        da.Fill(dt);
                        return dt;
                    }
                }
            }
        }

        public static int IceridekiAracSayisi()
        {
            using (SqlConnection conn = BaglantiGetir())
            {
                using (SqlCommand cmd = new SqlCommand("SELECT COUNT(HareketID) FROM AracHareketleri WHERE CikisZamani IS NULL", conn))
                { return Convert.ToInt32(cmd.ExecuteScalar()); }
            }
        }

        public static int GunlukGirisSayisi()
        {
            using (SqlConnection conn = BaglantiGetir())
            {
                using (SqlCommand cmd = new SqlCommand("SELECT COUNT(HareketID) FROM AracHareketleri WHERE CAST(GirisZamani AS DATE) = CAST(GETDATE() AS DATE)", conn))
                { return Convert.ToInt32(cmd.ExecuteScalar()); }
            }
        }

        public static System.Collections.Generic.List<string> SirketleriGetir()
        {
            var liste = new System.Collections.Generic.List<string>();
            try
            {
                using (SqlConnection conn = BaglantiGetir())
                {
                    using (SqlCommand cmd = new SqlCommand("SELECT SirketAdi FROM Sirketler ORDER BY SirketAdi", conn))
                    using (SqlDataReader dr = cmd.ExecuteReader())
                    {
                        while (dr.Read()) liste.Add(dr["SirketAdi"].ToString());
                    }
                }
            }
            catch { }
            return liste;
        }

        public static void BildirimGonder(int gonderenId, string gorusulecekKisi, string departman, string mesaj)
        {
            using (SqlConnection conn = BaglantiGetir())
            {
                string query = @"INSERT INTO Bildirimler (GonderenKullaniciID, GorusulecekKisi, HedefDepartman, Mesaj, GonderimZamani) 
                                 VALUES (@Gonderen, @Kisi, @Departman, @Mesaj, GETDATE())";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Gonderen", gonderenId);
                    cmd.Parameters.AddWithValue("@Kisi", string.IsNullOrWhiteSpace(gorusulecekKisi) ? (object)DBNull.Value : gorusulecekKisi);
                    cmd.Parameters.AddWithValue("@Departman", string.IsNullOrWhiteSpace(departman) ? (object)DBNull.Value : departman);
                    cmd.Parameters.AddWithValue("@Mesaj", mesaj);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static DataTable GelenBildirimleriGetir(string aktifSirket)
        {
            using (SqlConnection conn = BaglantiGetir())
            {
                string query = @"SELECT TOP 30 
                                    FORMAT(GonderimZamani, 'HH:mm') AS [Saat], 
                                    HedefDepartman AS [Konum],
                                    Mesaj AS [Gelen Anons / Bildirim]
                                 FROM Bildirimler 
                                 WHERE HedefDepartman = @Sirket 
                                    OR HedefDepartman = 'TÜM BİRİMLER'
                                    OR HedefDepartman LIKE '%Lobi%'
                                    OR HedefDepartman LIKE '%Resepsiyon%'
                                 ORDER BY BildirimID DESC";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Sirket", aktifSirket);
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();
                        da.Fill(dt);
                        return dt;
                    }
                }
            }
        }

        public static int EnSonBildirimID()
        {
            try
            {
                using (SqlConnection conn = BaglantiGetir())
                {
                    using (SqlCommand cmd = new SqlCommand("SELECT ISNULL(MAX(BildirimID), 0) FROM Bildirimler", conn))
                    { return Convert.ToInt32(cmd.ExecuteScalar()); }
                }
            }
            catch { return 0; }
        }

        public static DataTable YeniBildirimleriGetir(int sonId)
        {
            using (SqlConnection conn = BaglantiGetir())
            {
                string query = @"SELECT BildirimID, FORMAT(GonderimZamani, 'HH:mm') AS Saat, HedefDepartman, Mesaj 
                                 FROM Bildirimler 
                                 WHERE BildirimID > @sonId 
                                 ORDER BY BildirimID ASC";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@sonId", sonId);
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();
                        da.Fill(dt);
                        return dt;
                    }
                }
            }
        }
        // =========================================================================
        // YENİ: VERİTABANINDAN ROLÜN YETKİ HARİTASINI GETİRİR
        // =========================================================================
        public static DataRow RolYetkileriniGetir(string rolAdi)
        {
            using (SqlConnection conn = BaglantiGetir())
            {
                string query = "SELECT TOP 1 * FROM YetkiHaritasi WHERE RolAdi = @Rol";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    // Büyük/küçük harf uyuşmazlığı olmasın diye veritabanındaki gibi temiz gönderiyoruz
                    cmd.Parameters.AddWithValue("@Rol", rolAdi);
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();
                        da.Fill(dt);
                        if (dt.Rows.Count > 0) return dt.Rows[0];
                        return null;
                    }
                }
            }
        }
        // =========================================================================
        // YENİ: ADMİN İÇİN PERSONEL (KULLANICI) YÖNETİM METOTLARI
        // =========================================================================
        public static DataTable KullanicilariGetir()
        {
            using (SqlConnection conn = BaglantiGetir())
            {
                string query = @"SELECT 
                                    KullaniciID AS [ID], 
                                    AdSoyad AS [Personel Ad Soyad], 
                                    KullaniciAdi AS [Kullanıcı Adı], 
                                    Sifre AS [Sistem Şifresi], 
                                    YetkiTipi AS [Yetki Rolü] 
                                 FROM Kullanicilar 
                                 ORDER BY KullaniciID DESC";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }

        public static void PersonelEkle(string adSoyad, string kullaniciAdi, string sifre, string yetkiTipi)
        {
            using (SqlConnection conn = BaglantiGetir())
            {
                string query = @"INSERT INTO Kullanicilar (AdSoyad, KullaniciAdi, Sifre, YetkiTipi) 
                                 VALUES (@Ad, @Kadi, @Sifre, @Yetki)";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Ad", adSoyad);
                    cmd.Parameters.AddWithValue("@Kadi", kullaniciAdi);
                    cmd.Parameters.AddWithValue("@Sifre", sifre);
                    cmd.Parameters.AddWithValue("@Yetki", yetkiTipi);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static void PersonelGuncelle(int kullaniciId, string adSoyad, string kullaniciAdi, string sifre, string yetkiTipi)
        {
            using (SqlConnection conn = BaglantiGetir())
            {
                string query = @"UPDATE Kullanicilar 
                                 SET AdSoyad = @Ad, KullaniciAdi = @Kadi, Sifre = @Sifre, YetkiTipi = @Yetki 
                                 WHERE KullaniciID = @ID";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@ID", kullaniciId);
                    cmd.Parameters.AddWithValue("@Ad", adSoyad);
                    cmd.Parameters.AddWithValue("@Kadi", kullaniciAdi);
                    cmd.Parameters.AddWithValue("@Sifre", sifre);
                    cmd.Parameters.AddWithValue("@Yetki", yetkiTipi);
                    cmd.ExecuteNonQuery();
                }
            }
        }
        // =========================================================================
        // YENİ: SİSTEME GÜVENLİ GİRİŞ YAPMAYI SAĞLAYAN KONTROL MOTORU
        // =========================================================================
        public static DataRow GirisYapVeKullaniciyiGetir(string kullaniciAdi, string sifre)
        {
            using (SqlConnection conn = BaglantiGetir())
            {
                // AktifMi = 1 kontrolü ile sadece hesabı silinmemiş/açık personellerin girmesi sağlanır
                string query = @"SELECT KullaniciID, AdSoyad, YetkiTipi, SirketID, DepoID 
                                 FROM Kullanicilar 
                                 WHERE KullaniciAdi = @kAdi AND Sifre = @sifre AND AktifMi = 1";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@kAdi", kullaniciAdi);
                    cmd.Parameters.AddWithValue("@sifre", sifre);

                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();
                        da.Fill(dt);

                        // Eğer kayıt eşleştiyse ilk satırı (Kullanıcı bilgilerini) geri döndür
                        if (dt.Rows.Count > 0)
                        {
                            return dt.Rows[0];
                        }

                        // Şifre yanlışsa null döndür
                        return null;
                    }
                }
            }
        }

        // =========================================================================
        // YENİ: ADMİN İÇİN RAPORLARIN YANINA GELEN BİLDİRİM TRAFİĞİ VERİSİ
        // =========================================================================
        public static DataTable TumBildirimleriGetir()
        {
            using (SqlConnection conn = BaglantiGetir())
            {
                string query = @"SELECT 
                                    b.BildirimID AS [No], 
                                    ISNULL(k.AdSoyad, 'Sistem') AS [Gönderen],
                                    b.GorusulecekKisi AS [Kişi],
                                    b.HedefDepartman AS [Hedef Konum],
                                    b.Mesaj AS [Mesaj İçeriği],
                                    b.GonderimZamani AS [Tarih/Saat]
                                 FROM Bildirimler b
                                 LEFT JOIN Kullanicilar k ON b.GonderenKullaniciID = k.KullaniciID
                                 ORDER BY b.BildirimID DESC";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }
    }
}