using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using LibVLCSharp.Shared; // VLC Çekirdek Kütüphanesi
using System.Configuration; // App.config okuyucu
using System.Diagnostics; // YENİ: Python'u arka planda çalıştırmak için
using System.Threading.Tasks; // YENİ: Arayüz donmasın diye asenkron motor

namespace AracTakipSistemi
{
    public partial class AnaEkran : Form
    {
        private int aktifHareketID = 0;
        private System.Windows.Forms.Timer tmrCanliBildirim;
        private int sonGosterilenBildirimID = 0;
        private bool isAdmin = false;
        private bool isGuvenlik = false; // Güvenlik kilit mekanizması
        private int secilenPersonelID = 0;

        private bool yetkiYeniKayit = true, yetkiCikisGuncelle = true, yetkiBildirimGonder = true, yetkiBildirimRaporu = false, yetkiAracRaporu = true;

        private TabControl tabControl;
        private TabPage tabKayit, tabRapor, tabBildirimRapor, tabPersonelYonetim;
        private TextBox txtKisi, txtSirket, txtFirma, txtPlaka, txtDorse, txtNeden;
        private TextBox txtGirisSaati, txtCikisSaati, txtGirisKm, txtCikisKm, txtAciklama;
        private Button btnBul, btnKaydet, btnTemizle, btnGirisSimdi, btnCikisSimdi;
        private TextBox txtGorusulecekKisi, txtBildirimMesaji;
        private ComboBox cmbHedefKonum;
        private Button btnBildirimGonder;
        private DataGridView dgvLobiBildirimler;
        private TextBox txtArama;
        private DateTimePicker dtpBaslangic, dtpBitis;
        private Button btnAra, btnTumu, btnExcel;
        private DataGridView dgvRapor;
        private Label lblIcerideki, lblBugun;
        private DataGridView dgvAdminBildirimRaporu;
        private Button btnAdminBildirimExcel;
        private TextBox txtPAdSoyad, txtPKadi, txtPSifre;
        private ComboBox cmbPYetki;
        private Button btnPersonelKaydet, btnPersonelTemizle;
        private DataGridView dgvPersonel;

        // VLC Hafıza Yönetim Değişkenleri
        private LibVLC _libVLC;
        private MediaPlayer _mediaPlayer;

        public AnaEkran()
        {
            this.Text = $"Araç Takip Sistemi - Hoşgeldin: {AktifKullanici.AdSoyad} | Yetki: {AktifKullanici.YetkiTipi}";
            this.WindowState = FormWindowState.Maximized;
            this.BackColor = Color.FromArgb(240, 244, 249);

            VeritabanindanYetkileriYukle();
            sonGosterilenBildirimID = VeritabaniIslemleri.EnSonBildirimID();

            ArayuzuOlustur();
            DinamikArayuzKilitleriniUygula();

            TmrCanliBildirim_Tick(null, null);
            PersonelListesiniYenile();

            // Form yüklenirken Wowza Cloud yayınını başlat
            KamerayiBaslat();
            this.FormClosing += (s, e) => KamerayiDurdur();
        }

        private void KamerayiBaslat()
        {
            if (videoViewKamera == null) return;
            try
            {
                Core.Initialize();
                _libVLC = new LibVLC();
                _mediaPlayer = new MediaPlayer(_libVLC);
                videoViewKamera.MediaPlayer = _mediaPlayer;
                string url = ConfigurationManager.AppSettings["KameraURL"];
                string user = ConfigurationManager.AppSettings["KameraKullanici"];
                string pass = ConfigurationManager.AppSettings["KameraSifre"];
                if (!string.IsNullOrWhiteSpace(url))
                {
                    var media = new Media(_libVLC, url, FromType.FromLocation);
                    if (!string.IsNullOrWhiteSpace(user)) { media.AddOption($":rtsp-user={user}"); media.AddOption($":rtsp-pwd={pass}"); }
                    media.AddOption(":network-caching=300"); _mediaPlayer.Play(media);
                }
            }
            catch (Exception ex) { Console.WriteLine("Kamera Başlatılamadı: " + ex.Message); }
        }

        // AccessViolationException Veri Kilitlenme Kalkanı
        private void KamerayiDurdur()
        {
            try
            {
                if (_mediaPlayer != null)
                {
                    if (_mediaPlayer.IsPlaying) _mediaPlayer.Stop();
                    if (videoViewKamera != null) videoViewKamera.MediaPlayer = null;
                    _mediaPlayer.Dispose(); _mediaPlayer = null;
                }
                if (_libVLC != null) { _libVLC.Dispose(); _libVLC = null; }
            }
            catch (Exception ex) { Console.WriteLine("Hafıza temizleme pas geçildi: " + ex.Message); }
        }

        private void VeritabanindanYetkileriYukle()
        {
            try
            {
                string rol = AktifKullanici.YetkiTipi ?? "Güvenlik";
                if (rol.ToUpper(new System.Globalization.CultureInfo("tr-TR")).Contains("ADM") || rol.ToUpper(System.Globalization.CultureInfo.InvariantCulture).Contains("ADM")) { rol = "Admin"; isAdmin = true; }
                else if (rol.ToUpper(new System.Globalization.CultureInfo("tr-TR")).Contains("LOB")) { rol = "Lobi"; } else { rol = "Güvenlik"; isGuvenlik = true; }
                DataRow drYetki = VeritabaniIslemleri.RolYetkileriniGetir(rol);
                if (drYetki != null)
                {
                    yetkiYeniKayit = Convert.ToBoolean(drYetki["YeniKayitAcabilir"]); yetkiCikisGuncelle = Convert.ToBoolean(drYetki["CikisGuncelyebilir"]); yetkiBildirimGonder = Convert.ToBoolean(drYetki["BildirimGonderebilir"]); yetkiBildirimRaporu = Convert.ToBoolean(drYetki["BildirimRaporuGorebilir"]); yetkiAracRaporu = Convert.ToBoolean(drYetki["AracRaporuGorebilir"]);
                }
                if (isAdmin) { yetkiYeniKayit = true; yetkiCikisGuncelle = true; yetkiBildirimGonder = true; yetkiBildirimRaporu = true; yetkiAracRaporu = true; }
            }
            catch { yetkiYeniKayit = false; yetkiCikisGuncelle = false; yetkiBildirimGonder = true; yetkiBildirimRaporu = false; if (isAdmin) { yetkiYeniKayit = true; yetkiCikisGuncelle = true; yetkiBildirimGonder = true; yetkiBildirimRaporu = true; yetkiAracRaporu = true; } }
        }

        private void DinamikArayuzKilitleriniUygula()
        {
            if (!yetkiYeniKayit) { txtKisi.ReadOnly = true; txtFirma.ReadOnly = true; txtPlaka.ReadOnly = true; txtDorse.ReadOnly = true; txtNeden.ReadOnly = true; txtGirisSaati.ReadOnly = true; txtGirisKm.ReadOnly = true; Color kilitliRenk = Color.FromArgb(240, 242, 245); txtKisi.BackColor = kilitliRenk; txtFirma.BackColor = kilitliRenk; txtPlaka.BackColor = kilitliRenk; txtDorse.BackColor = kilitliRenk; txtNeden.BackColor = kilitliRenk; txtGirisSaati.BackColor = kilitliRenk; txtGirisKm.BackColor = kilitliRenk; btnBul.Enabled = false; btnGirisSimdi.Enabled = false; btnBul.BackColor = Color.LightGray; }
            if (!yetkiCikisGuncelle) { txtCikisSaati.ReadOnly = true; txtCikisKm.ReadOnly = true; txtCikisSaati.BackColor = Color.FromArgb(240, 242, 245); txtCikisKm.BackColor = Color.FromArgb(240, 242, 245); btnCikisSimdi.Enabled = false; }
            if (!yetkiYeniKayit || !yetkiCikisGuncelle) { txtAciklama.ReadOnly = true; txtAciklama.BackColor = Color.FromArgb(240, 242, 245); btnKaydet.Enabled = false; btnTemizle.Enabled = false; btnKaydet.BackColor = Color.DarkGray; btnTemizle.BackColor = Color.DarkGray; }
            if (yetkiBildirimGonder) { txtGorusulecekKisi.ReadOnly = false; cmbHedefKonum.Enabled = true; btnBildirimGonder.Enabled = true; txtGorusulecekKisi.BackColor = Color.FromArgb(245, 248, 252); btnBildirimGonder.BackColor = Color.FromArgb(52, 98, 158); }
            else { txtGorusulecekKisi.ReadOnly = true; cmbHedefKonum.Enabled = false; btnBildirimGonder.Enabled = false; txtGorusulecekKisi.BackColor = Color.FromArgb(240, 242, 245); btnBildirimGonder.BackColor = Color.DarkGray; }
        }

        private void BtnOturumKapat_Click(object sender, EventArgs e)
        {
            if (CustomMessageBox.Show("Oturumu kapatıp giriş ekranına dönmek istediğinize emin misiniz?", "Oturumu Kapat", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                KamerayiDurdur(); // Çökmeyi önlemek için en önce kamera kapatılır
                AktifKullanici.KullaniciID = 0; AktifKullanici.AdSoyad = null; AktifKullanici.YetkiTipi = null; AktifKullanici.SirketID = null; AktifKullanici.DepoID = null; AktifKullanici.SecilenSirket = null;
                if (tmrCanliBildirim != null) tmrCanliBildirim.Stop();
                LoginForm login = new LoginForm(); login.Show(); this.Close();
            }
        }

        private void TmrCanliBildirim_Tick(object sender, EventArgs e)
        {
            try
            {
                DataTable dtPopup = VeritabaniIslemleri.YeniBildirimleriGetir(sonGosterilenBildirimID);
                foreach (DataRow row in dtPopup.Rows)
                {
                    int bildirimId = Convert.ToInt32(row["BildirimID"]); string saat = row["Saat"].ToString(); string healer = row["HedefDepartman"].ToString(); string mesaj = row["Mesaj"].ToString();
                    bool gosterilecekMi = false; string kullaniciYetkisi = AktifKullanici.YetkiTipi != null ? AktifKullanici.YetkiTipi.ToUpper() : ""; string secilenSirket = AktifKullanici.SecilenSirket != null ? AktifKullanici.SecilenSirket.ToUpper() : ""; string hedefKonum = helperClear(healer);
                    if (hedefKonum == "TÜM BİRİMLER") { gosterilecekMi = true; } else if (isAdmin) { gosterilecekMi = true; } else if (hedefKonum == secilenSirket || secilenSirket.Contains(hedefKonum) || hedefKonum.Contains(secilenSirket)) { gosterilecekMi = true; } else if (hedefKonum.Contains(kullaniciYetkisi) || kullaniciYetkisi.Contains(hedefKonum)) { gosterilecekMi = true; }
                    if (gosterilecekMi) { CustomMessageBox.Show($"{mesaj}\n\nSaat: {saat}\nHedef: {healer}", "📢 YENİ BİLDİRİM GELDİ", MessageBoxButtons.OK, MessageBoxIcon.Information); }
                    if (bildirimId > sonGosterilenBildirimID) { sonGosterilenBildirimID = bildirimId; }
                }
                if (dgvLobiBildirimler != null) { string girenSirket = AktifKullanici.SecilenSirket != null ? AktifKullanici.SecilenSirket : ""; DataTable dtLobi = VeritabaniIslemleri.GelenBildirimleriGetir(girenSirket); dgvLobiBildirimler.DataSource = dtLobi; if (dgvLobiBildirimler.Columns.Count > 0) { dgvLobiBildirimler.Columns["Saat"].FillWeight = 15; dgvLobiBildirimler.Columns["Konum"].FillWeight = 25; if (dgvLobiBildirimler.Columns["Gelen Anons / Bildirim"] != null) dgvLobiBildirimler.Columns["Gelen Anons / Bildirim"].FillWeight = 60; } }
                if (yetkiBildirimRaporu && dgvAdminBildirimRaporu != null) { DataTable dtAdmin = VeritabaniIslemleri.TumBildirimleriGetir(); dgvAdminBildirimRaporu.DataSource = dtAdmin; if (dgvAdminBildirimRaporu.Columns.Count > 0) { dgvAdminBildirimRaporu.Columns["No"].FillWeight = 10; dgvAdminBildirimRaporu.Columns["Gönderen"].FillWeight = 20; dgvAdminBildirimRaporu.Columns["Kişi"].FillWeight = 20; dgvAdminBildirimRaporu.Columns["Hedef Konum"].FillWeight = 20; dgvAdminBildirimRaporu.Columns["Tarih/Saat"].FillWeight = 20; if (dgvAdminBildirimRaporu.Columns["Mesaj İçeriği"] != null) dgvAdminBildirimRaporu.Columns["Mesaj İçeriği"].FillWeight = 60; } }
            }
            catch { }
        }

        private void PersonelListesiniYenile()
        {
            try
            {
                if (dgvPersonel != null && isAdmin)
                {
                    dgvPersonel.DataSource = VeritabaniIslemleri.KullanicilariGetir();
                    if (dgvPersonel.Columns.Count > 0)
                    {
                        // SIRA NUMARASI YÖNTEMİ: WinForms otomatik yerleşim çökmesini %100 çözer
                        dgvPersonel.Columns[0].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                        dgvPersonel.Columns[0].Width = 60;
                    }
                }
            }
            catch { }
        }

        // =========================================================================
        // YENİ: KULLANICI YETKİ METNİNİ SİSTEM İÇİN TEMİZLEME MOTORU
        // =========================================================================
        private string helperClear(string input)
        {
            return input != null ? input.ToUpper(new System.Globalization.CultureInfo("tr-TR")).Trim() : "";
        }

        // =========================================================================
        // YENİ: İÇERİYE YENİ BİLDİRİM GÖNDERME EVENTİ
        // =========================================================================
        private void BtnBildirimGonder_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtBildirimMesaji.Text) || string.IsNullOrWhiteSpace(cmbHedefKonum.Text))
            {
                CustomMessageBox.Show("Lütfen hedef konumu seçin ve mesaj alanının dolu olduğundan emin olun.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                VeritabaniIslemleri.BildirimGonder(AktifKullanici.KullaniciID, txtGorusulecekKisi.Text, cmbHedefKonum.Text, txtBildirimMesaji.Text);
                CustomMessageBox.Show("Bildirim başarıyla hedef departmana iletildi!", "İletildi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                txtGorusulecekKisi.Clear();
                cmbHedefKonum.SelectedIndex = -1;
            }
            catch (Exception ex)
            {
                CustomMessageBox.Show("Bildirim gönderilemedi: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnPersonelKaydet_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtPAdSoyad.Text) || string.IsNullOrWhiteSpace(txtPKadi.Text) || string.IsNullOrWhiteSpace(txtPSifre.Text) || cmbPYetki.SelectedIndex == -1) { CustomMessageBox.Show("Lütfen tüm personel alanlarını eksiksiz doldurunuz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            try { if (secilenPersonelID == 0) { VeritabaniIslemleri.PersonelEkle(txtPAdSoyad.Text.Trim(), txtPKadi.Text.Trim(), txtPSifre.Text.Trim(), cmbPYetki.Text); CustomMessageBox.Show("Yeni personel sisteme başarıyla kaydedildi!", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information); } else { VeritabaniIslemleri.PersonelGuncelle(secilenPersonelID, txtPAdSoyad.Text.Trim(), txtPKadi.Text.Trim(), txtPSifre.Text.Trim(), cmbPYetki.Text); CustomMessageBox.Show("Personel bilgileri başarıyla güncellendi!", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information); } BtnPersonelTemizle_Click(null, null); PersonelListesiniYenile(); } catch (Exception ex) { CustomMessageBox.Show("Hata:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void dgvPersonel_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0) { secilenPersonelID = Convert.ToInt32(dgvPersonel.Rows[e.RowIndex].Cells[0].Value); txtPAdSoyad.Text = dgvPersonel.Rows[e.RowIndex].Cells["Personel Ad Soyad"].Value.ToString(); txtPKadi.Text = dgvPersonel.Rows[e.RowIndex].Cells["Kullanıcı Adı"].Value.ToString(); txtPSifre.Text = dgvPersonel.Rows[e.RowIndex].Cells["Sistem Şifresi"].Value.ToString(); cmbPYetki.Text = dgvPersonel.Rows[e.RowIndex].Cells["Yetki Rolü"].Value.ToString(); btnPersonelKaydet.Text = "📝 BİLGİLERİ GÜNCELLE"; btnPersonelKaydet.BackColor = Color.FromArgb(43, 85, 143); }
        }

        private void BtnPersonelTemizle_Click(object sender, EventArgs e) { secilenPersonelID = 0; txtPAdSoyad.Clear(); txtPKadi.Clear(); txtPSifre.Clear(); cmbPYetki.SelectedIndex = -1; btnPersonelKaydet.Text = "👤 PERSONELİ KAYDET"; btnPersonelKaydet.BackColor = Color.FromArgb(52, 98, 158); txtPAdSoyad.Focus(); }
        private void BtnAdminBildirimExcel_Click(object sender, EventArgs e) { if (dgvAdminBildirimRaporu == null || dgvAdminBildirimRaporu.Rows.Count == 0) return; SaveFileDialog sfd = new SaveFileDialog() { Filter = "CSV (Excel) Dosyası|*.csv", FileName = "BildirimTrafigi_Raporu_" + DateTime.Now.ToString("dd_MM_yyyy") + ".csv" }; if (sfd.ShowDialog() == DialogResult.OK) { try { StringBuilder sb = new StringBuilder(); string[] sutunlar = new string[dgvAdminBildirimRaporu.Columns.Count]; for (int i = 0; i < dgvAdminBildirimRaporu.Columns.Count; i++) sutunlar[i] = dgvAdminBildirimRaporu.Columns[i].HeaderText; sb.AppendLine(string.Join(";", sutunlar)); foreach (DataGridViewRow row in dgvAdminBildirimRaporu.Rows) { string[] hucreler = new string[row.Cells.Count]; for (int i = 0; i < row.Cells.Count; i++) hucreler[i] = row.Cells[i].Value?.ToString()?.Replace(";", ",") ?? ""; sb.AppendLine(string.Join(";", hucreler)); } File.WriteAllText(sfd.FileName, "\uFEFF" + sb.ToString(), Encoding.UTF8); CustomMessageBox.Show("Tüm Bildirim Trafiği başarıyla Excel'e aktarıldı!", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information); } catch (Exception ex) { CustomMessageBox.Show("Hata:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error); } } }
        private void BtnKaydet_Click(object sender, EventArgs e) { if (!PlakaGecerliMi(txtPlaka.Text)) { CustomMessageBox.Show("Lütfen geçerli bir araç plakası giriniz!", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; } if (!string.IsNullOrWhiteSpace(txtDorse.Text) && !PlakaGecerliMi(txtDorse.Text)) { CustomMessageBox.Show("Girdiğiniz dorse plakası geçersiz!", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; } int depoId = AktifKullanici.DepoID ?? 1; int kullaniciId = AktifKullanici.KullaniciID; int? girisKm = int.TryParse(txtGirisKm.Text, out int gKm) ? gKm : (int?)null; int? cikisKm = int.TryParse(txtCikisKm.Text, out int cKm) ? cKm : (int?)null; DateTime girisZamani = DateTime.TryParse(txtGirisSaati.Text, out DateTime dtg) ? dtg : DateTime.Now; DateTime cikisZamani = DateTime.TryParse(txtCikisSaati.Text, out DateTime dtc) ? dtc : DateTime.Now; try { if (aktifHareketID == 0) { VeritabaniIslemleri.YeniGirisKaydet(depoId, txtPlaka.Text, txtKisi.Text, txtFirma.Text, txtDorse.Text, txtNeden.Text, girisZamani, girisKm, kullaniciId, txtSirket.Text, txtAciklama.Text); string otomatikAnons = $"{txtKisi.Text} kişisi {txtFirma.Text} firmasından geldi. {txtSirket.Text} ile görüşmek için."; VeritabaniIslemleri.BildirimGonder(kullaniciId, "Yetkili", txtSirket.Text, otomatikAnons); CustomMessageBox.Show($"Yeni araç giriş kaydı oluşturuldu ve {txtSirket.Text} ekranına canlı anons gönderildi!", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information); } else { if (string.IsNullOrWhiteSpace(txtCikisSaati.Text)) { CustomMessageBox.Show("Lütfen aracın çıkışını vermek için Çıkış Zamanını doldurunuz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; } VeritabaniIslemleri.CikisGuncelle(aktifHareketID, txtDorse.Text, txtNeden.Text, cikisZamani, cikisKm, kullaniciId, txtAciklama.Text); CustomMessageBox.Show("Aracın çıkış işlemi güncellendi!", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information); } BtnTemizle_Click(null, null); } catch (Exception ex) { CustomMessageBox.Show("Hata:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error); } }
        private void BtnTemizle_Click(object sender, EventArgs e) { txtKisi.Clear(); txtFirma.Clear(); txtPlaka.Clear(); txtDorse.Clear(); txtNeden.Clear(); txtGirisSaati.Clear(); txtCikisSaati.Clear(); txtGirisKm.Clear(); txtCikisKm.Clear(); txtAciklama.Clear(); txtSirket.Text = AktifKullanici.SecilenSirket; aktifHareketID = 0; txtPlaka.Focus(); }
        private void TabControl_SelectedIndexChanged(object sender, EventArgs e) { if (tabControl.SelectedIndex == 1 && yetkiAracRaporu) { lblIcerideki.Text = $"İçerideki Araç: {VeritabaniIslemleri.IceridekiAracSayisi()}"; lblBugun.Text = $"Bugün Gelen: {VeritabaniIslemleri.GunlukGirisSayisi()}"; } }
        private void dgvRapor_CellDoubleClick_Custom(object sender, DataGridViewCellEventArgs e) { if (e.RowIndex >= 0) { string secilenPlaka = dgvRapor.Rows[e.RowIndex].Cells["Araç Plaka"].Value.ToString(); tabControl.SelectedIndex = 0; txtPlaka.Text = secilenPlaka; BtnBul_Click(null, null); } }
        private void BtnTumu_Click(object sender, EventArgs e) { try { txtArama.Clear(); dtpBaslangic.Value = DateTime.Now.AddDays(-30); dtpBitis.Value = DateTime.Now; dgvRapor.DataSource = VeritabaniIslemleri.RaporGetir(""); } catch (Exception ex) { CustomMessageBox.Show("Hata:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error); } }
        private void BtnAra_Click(object sender, EventArgs e) { try { dgvRapor.DataSource = VeritabaniIslemleri.RaporGetir(txtArama.Text.Trim().ToUpper(), dtpBaslangic.Value, dtpBitis.Value); } catch (Exception ex) { CustomMessageBox.Show("Hata:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error); } }
        private bool PlakaGecerliMi(string plaka) { string temizPlaka = plaka.Replace(" ", "").Replace("-", "").ToUpper(); return Regex.IsMatch(temizPlaka, @"^(?=.*[A-Z])(?=.*\d)[A-Z\d]{5,10}$"); }

        private void BtnBul_Click(object sender, EventArgs e) { string arananPlaka = txtPlaka.Text.Trim().ToUpper(); if (!PlakaGecerliMi(arananPlaka)) { CustomMessageBox.Show("Lütfen geçerli bir araç plakası giriniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; } try { DataRow kayit = VeritabaniIslemleri.IceridekiAraciBul(arananPlaka); if (kayit != null) { aktifHareketID = Convert.ToInt32(kayit["HareketID"]); txtKisi.Text = kayit["AdSoyad"].ToString(); txtFirma.Text = kayit["FirmaAdi"].ToString(); txtDorse.Text = kayit["DorsePlaka"].ToString(); txtNeden.Text = kayit["GelisNedeni"].ToString(); txtGirisSaati.Text = Convert.ToDateTime(kayit["GirisZamani"]).ToString("dd.MM.yyyy HH:mm"); txtGirisKm.Text = kayit["GirisKm"] != DBNull.Value ? kayit["GirisKm"].ToString() : ""; txtSirket.Text = kayit["GidilenSirket"].ToString(); txtAciklama.Text = kayit["Aciklama1"] != DBNull.Value ? kayit["Aciklama1"].ToString() : ""; txtCikisSaati.Clear(); txtCikisKm.Clear(); } else { CustomMessageBox.Show("İçeride bulunan kayıt bulunamadı.", "Kayıt Yok", MessageBoxButtons.OK, MessageBoxIcon.Information); } } catch (Exception ex) { CustomMessageBox.Show("Hata:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error); } }
        // =========================================================================
        // ON-DEMAND YAPAY ZEKA (SNAPSHOT MİMARİSİ)
        // =========================================================================
        private async void BtnPlakaOku_Click(object sender, EventArgs e)
        {
            Button btn = (Button)sender;
            btn.Enabled = false;
            btn.Text = "⏳ Bekle...";
            btn.BackColor = Color.DarkOrange;

            try
            {
                // Kamera o an açık değilse işlem yapma
                if (_mediaPlayer == null || !_mediaPlayer.IsPlaying)
                {
                    CustomMessageBox.Show("Kamera şu an aktif değil!", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // 1. VLC Üzerinden O Anki Görüntünün Fotoğrafını (Snapshot) Çek
                string resimYolu = Path.Combine(Application.StartupPath, "anlik_kare.jpg");
                _mediaPlayer.TakeSnapshot(0, resimYolu, 0, 0);

                // Dosyanın diske yazılması için ufacık bir pay (Yarım saniye)
                await Task.Delay(500);

                if (!File.Exists(resimYolu))
                {
                    CustomMessageBox.Show("Kameradan fotoğraf alınamadı. Lütfen yayını kontrol edin.", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                string sonuc = "";

                // 2. Fotoğrafı Python'a Gönder (Kamera bağlantısı olmadan)
                await Task.Run(() =>
                {
                    ProcessStartInfo start = new ProcessStartInfo();
                    start.FileName = "python";
                    // Python dosyasına resmin yolunu argüman olarak gönderiyoruz
                    start.Arguments = $"\"{Path.Combine(Application.StartupPath, "KameraGozcusu.py")}\" \"{resimYolu}\"";
                    start.UseShellExecute = false;
                    start.RedirectStandardOutput = true;
                    start.RedirectStandardError = true;
                    start.CreateNoWindow = true;

                    using (Process process = Process.Start(start))
                    {
                        sonuc = process.StandardOutput.ReadToEnd();
                        string pythonHatalari = process.StandardError.ReadToEnd();
                        process.WaitForExit();

                        if (process.ExitCode != 0) throw new Exception("Python Çöktü:\n" + pythonHatalari);
                    }
                });

                // 3. Sonucu İşle
                if (sonuc.Contains("BULUNDU:"))
                {
                    string plaka = sonuc.Split(new string[] { "BULUNDU:" }, StringSplitOptions.None)[1].Trim();
                    txtPlaka.Text = plaka;
                    BtnBul_Click(null, null); // Veritabanından geçmişi getir
                }
                else
                {
                    CustomMessageBox.Show("Fotoğrafta okunabilir netlikte bir araç plakası bulunamadı.", "Plaka Bulunamadı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                CustomMessageBox.Show("Hata:\n\n" + ex.Message, "Sistem Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btn.Enabled = true;
                btn.Text = "📸 Oku";
                btn.BackColor = Color.FromArgb(52, 98, 158);
            }
        }

        private void BtnExcel_Click(object sender, EventArgs e) { if (dgvRapor.Rows.Count == 0) return; SaveFileDialog sfd = new SaveFileDialog() { Filter = "CSV (Excel) Dosyası|*.csv", FileName = "AracRaporu_" + DateTime.Now.ToString("dd_MM_yyyy") + ".csv" }; if (sfd.ShowDialog() == DialogResult.OK) { try { StringBuilder sb = new StringBuilder(); string[] sutunlar = new string[dgvRapor.Columns.Count]; for (int i = 0; i < dgvRapor.Columns.Count; i++) sutunlar[i] = dgvRapor.Columns[i].HeaderText; sb.AppendLine(string.Join(";", sutunlar)); foreach (DataGridViewRow row in dgvRapor.Rows) { string[] hucreler = new string[row.Cells.Count]; for (int i = 0; i < row.Cells.Count; i++) hucreler[i] = row.Cells[i].Value?.ToString()?.Replace(";", ",") ?? ""; sb.AppendLine(string.Join(";", hucreler)); } File.WriteAllText(sfd.FileName, "\uFEFF" + sb.ToString(), Encoding.UTF8); CustomMessageBox.Show("Veriler başarıyla Excel'e aktarıldı!", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information); } catch (Exception ex) { CustomMessageBox.Show("Hata:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error); } } }
    }
}