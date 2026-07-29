using System;

namespace AracTakipSistemi
{
    public static class AktifKullanici
    {
        public static int KullaniciID { get; set; }
        public static string? AdSoyad { get; set; }   // Soru işareti eklendi
        public static string? YetkiTipi { get; set; } // Soru işareti eklendi
        public static int? SirketID { get; set; }
        public static int? DepoID { get; set; }
        public static string? SecilenSirket { get; set; }
    }
}