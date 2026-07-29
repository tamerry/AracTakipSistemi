using System;
using System.Drawing;
using System.Windows.Forms;
using LibVLCSharp.WinForms; // VLC Motoru Kütüphanesi

namespace AracTakipSistemi
{
    public partial class AnaEkran : Form
    {
        private VideoView videoViewKamera;

        private void ArayuzuOlustur()
        {
            tabControl = new TabControl { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 12), Padding = new Point(25, 12) };

            Color bgFerah = Color.FromArgb(240, 244, 249);
            tabKayit = new TabPage("📝 YENİ KAYIT / ÇIKIŞ GÜNCELLE") { BackColor = bgFerah };
            tabRapor = new TabPage("📊 ARAÇ GİRİŞ ÇIKIŞ RAPORLAMA") { BackColor = bgFerah };
            tabBildirimRapor = new TabPage("🛎️ BİLDİRİM RAPORLAMA") { BackColor = bgFerah };
            tabPersonelYonetim = new TabPage("👥 PERSONEL YÖNETİMİ") { BackColor = bgFerah };

            tabControl.TabPages.Add(tabKayit);
            if (yetkiAracRaporu) tabControl.TabPages.Add(tabRapor);
            if (yetkiBildirimRaporu) tabControl.TabPages.Add(tabBildirimRapor);
            if (isAdmin) tabControl.TabPages.Add(tabPersonelYonetim);

            Panel pnlAltBar = new Panel { Dock = DockStyle.Bottom, Height = 65, BackColor = Color.FromArgb(43, 85, 143), Padding = new Padding(10, 10, 25, 10) };
            Button btnCikis = new Button { Text = "❌ PROGRAMI KAPAT", Dock = DockStyle.Right, Width = 210, BackColor = Color.IndianRed, ForeColor = Color.White, Font = new Font("Segoe UI", 11.5F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
            btnCikis.FlatAppearance.BorderSize = 0;
            btnCikis.Click += (s, e) => { if (CustomMessageBox.Show("Programı kapatmak istediğinize emin misiniz?", "Çıkış Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes) Application.Exit(); };
            pnlAltBar.Controls.Add(btnCikis);

            Panel pnlBosluk = new Panel { Dock = DockStyle.Right, Width = 15, BackColor = Color.Transparent };
            pnlAltBar.Controls.Add(pnlBosluk);

            Button btnOturumKapat = new Button { Text = "🔒 OTURUMU KAPAT", Dock = DockStyle.Right, Width = 210, BackColor = Color.DarkOrange, ForeColor = Color.White, Font = new Font("Segoe UI", 11.5F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
            btnOturumKapat.FlatAppearance.BorderSize = 0;
            btnOturumKapat.Click += BtnOturumKapat_Click;
            pnlAltBar.Controls.Add(btnOturumKapat);

            this.Controls.Add(pnlAltBar); this.Controls.Add(tabControl); tabControl.BringToFront();
            tabControl.SelectedIndexChanged += TabControl_SelectedIndexChanged;

            Panel pnlOuter = new Panel { Dock = DockStyle.Fill, Padding = new Padding(30) }; tabKayit.Controls.Add(pnlOuter);
            TableLayoutPanel tlpAna = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 1, ColumnCount = 2 }; tlpAna.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45F)); tlpAna.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55F)); tlpAna.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); pnlOuter.Controls.Add(tlpAna);
            TableLayoutPanel tlpSolAna = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.White, RowCount = 2, ColumnCount = 1, Padding = new Padding(10, 20, 20, 10), Margin = new Padding(0, 0, 15, 0) }; tlpSolAna.RowStyles.Add(new RowStyle(SizeType.Percent, 85F)); tlpSolAna.RowStyles.Add(new RowStyle(SizeType.Percent, 15F)); tlpAna.Controls.Add(tlpSolAna, 0, 0);

            TableLayoutPanel tlpForm = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 11 }; tlpForm.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35F)); tlpForm.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65F)); for (int i = 0; i < 10; i++) tlpForm.RowStyles.Add(new RowStyle(SizeType.Percent, 8F)); tlpForm.RowStyles.Add(new RowStyle(SizeType.Percent, 20F)); tlpSolAna.Controls.Add(tlpForm, 0, 0);
            EkleLabelVeTextBox(tlpForm, "Kişi (Sürücü):", out txtKisi, 0); EkleLabelVeTextBox(tlpForm, "Gidilen Şirket:", out txtSirket, 1); txtSirket.Text = AktifKullanici.SecilenSirket; txtSirket.ReadOnly = true; txtSirket.BackColor = Color.WhiteSmoke; EkleLabelVeTextBox(tlpForm, "Geldiği Firma:", out txtFirma, 2);
            Label lblPlaka = new Label { Text = "Araç Plaka:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, Font = new Font("Segoe UI", 12F, FontStyle.Bold), ForeColor = Color.FromArgb(43, 85, 143) }; tlpForm.Controls.Add(lblPlaka, 0, 3);

            // =========================================================================
            // YAPAY ZEKA GÜNCELLEMESİ: Plaka Satırı 3 parçaya bölündü (Textbox | Bul | Oku)
            // =========================================================================
            TableLayoutPanel tlpPlakaGrup = new TableLayoutPanel { Anchor = AnchorStyles.Left | AnchorStyles.Right, Height = 36, Margin = new Padding(10, 0, 30, 0), ColumnCount = 3, RowCount = 1 };
            tlpPlakaGrup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tlpPlakaGrup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            tlpPlakaGrup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            tlpForm.Controls.Add(tlpPlakaGrup, 1, 3);

            txtPlaka = new TextBox { Anchor = AnchorStyles.Left | AnchorStyles.Right, Font = new Font("Segoe UI", 13F), CharacterCasing = CharacterCasing.Upper, BackColor = Color.White, Margin = new Padding(0, 0, 5, 0) };

            btnBul = new Button { Text = "🔍 Bul", Anchor = AnchorStyles.Left | AnchorStyles.Right, Height = 34, Font = new Font("Segoe UI", 11F, FontStyle.Bold), BackColor = Color.FromArgb(149, 184, 219), ForeColor = Color.FromArgb(32, 67, 115), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Margin = new Padding(5, 0, 0, 0) };
            btnBul.FlatAppearance.BorderSize = 0;
            btnBul.Click += BtnBul_Click;

            Button btnPlakaOku = new Button { Text = "📸 Oku", Anchor = AnchorStyles.Left | AnchorStyles.Right, Height = 34, Font = new Font("Segoe UI", 11F, FontStyle.Bold), BackColor = Color.FromArgb(52, 98, 158), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Margin = new Padding(5, 0, 0, 0) };
            btnPlakaOku.FlatAppearance.BorderSize = 0;
            btnPlakaOku.Click += BtnPlakaOku_Click; // Mantık (AnaEkran.cs) dosyasını tetikler

            tlpPlakaGrup.Controls.Add(txtPlaka, 0, 0);
            tlpPlakaGrup.Controls.Add(btnBul, 1, 0);
            tlpPlakaGrup.Controls.Add(btnPlakaOku, 2, 0);

            EkleLabelVeTextBox(tlpForm, "Dorse Plaka:", out txtDorse, 4); txtDorse.CharacterCasing = CharacterCasing.Upper; EkleLabelVeTextBox(tlpForm, "Geliş Nedeni:", out txtNeden, 5);
            EkleZamanGrubu(tlpForm, "Giriş Zamanı:", out txtGirisSaati, out btnGirisSimdi, 6, (s, e) => txtGirisSaati.Text = DateTime.Now.ToString("dd.MM.yyyy HH:mm")); EkleZamanGrubu(tlpForm, "Çıkış Zamanı:", out txtCikisSaati, out btnCikisSimdi, 7, (s, e) => txtCikisSaati.Text = DateTime.Now.ToString("dd.MM.yyyy HH:mm"));
            EkleLabelVeTextBox(tlpForm, "Giriş KM:", out txtGirisKm, 8); EkleLabelVeTextBox(tlpForm, "Çıkış KM:", out txtCikisKm, 9); EkleLabelVeTextBoxMultiline(tlpForm, "Açıklama / Not:", out txtAciklama, 10);

            TableLayoutPanel tlpButonlar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Padding = new Padding(0, 10, 30, 20) }; tlpButonlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F)); tlpButonlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 5F)); tlpButonlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35F)); tlpSolAna.Controls.Add(tlpButonlar, 0, 1);
            btnKaydet = new Button { Text = "💾 KAYDET / GÜNCELLE", Anchor = AnchorStyles.Left | AnchorStyles.Right, Height = 55, BackColor = Color.FromArgb(52, 98, 158), ForeColor = Color.White, Font = new Font("Segoe UI", 13F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand }; btnKaydet.FlatAppearance.BorderSize = 0; btnKaydet.Click += BtnKaydet_Click; tlpButonlar.Controls.Add(btnKaydet, 0, 0);
            btnTemizle = new Button { Text = "🗑 TEMİZLE", Anchor = AnchorStyles.Left | AnchorStyles.Right, Height = 55, BackColor = Color.IndianRed, ForeColor = Color.White, Font = new Font("Segoe UI", 13F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand }; btnTemizle.FlatAppearance.BorderSize = 0; btnTemizle.Click += BtnTemizle_Click; tlpButonlar.Controls.Add(btnTemizle, 2, 0);

            TableLayoutPanel tlpSagSplit = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Margin = new Padding(15, 0, 0, 0) }; tlpSagSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F)); tlpSagSplit.RowStyles.Add(new RowStyle(SizeType.Percent, 50F)); tlpSagSplit.RowStyles.Add(new RowStyle(SizeType.Percent, 50F)); tlpAna.Controls.Add(tlpSagSplit, 1, 0);

            // =========================================================================
            // SADECE GÜVENLİK ROLÜNDE KAMERA GELİR / DİĞERLERİNDE GEÇMİŞ BİLDİRİMLER
            // =========================================================================
            if (isGuvenlik)
            {
                Panel pnlKamera = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(0, 0, 0, 15), Padding = new Padding(15) }; tlpSagSplit.Controls.Add(pnlKamera, 0, 0);
                Label lblKamera = new Label { Text = "📹 CANLI KAMERA (GİRİŞ KAPISI)", Dock = DockStyle.Top, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 14F, FontStyle.Bold), ForeColor = Color.FromArgb(43, 85, 143), Height = 35 }; pnlKamera.Controls.Add(lblKamera);
                videoViewKamera = new VideoView { Dock = DockStyle.Fill, BackColor = Color.Black }; pnlKamera.Controls.Add(videoViewKamera); videoViewKamera.BringToFront();
            }
            else
            {
                TableLayoutPanel tlpLobiKart = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.White, RowCount = 2, ColumnCount = 1, Padding = new Padding(20, 15, 20, 15), Margin = new Padding(0, 0, 0, 15) }; tlpLobiKart.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F)); tlpLobiKart.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F)); tlpLobiKart.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); tlpSagSplit.Controls.Add(tlpLobiKart, 0, 0);
                Label lblLobiBaslik = new Label { Text = "📜 GEÇMİŞ BİLDİRİMLER", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 14F, FontStyle.Bold), ForeColor = Color.FromArgb(43, 85, 143) }; tlpLobiKart.Controls.Add(lblLobiBaslik, 0, 0);
                dgvLobiBildirimler = new DataGridView { Dock = DockStyle.Fill, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, AllowUserToAddRows = false, ReadOnly = true, SelectionMode = DataGridViewSelectionMode.FullRowSelect, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal, EnableHeadersVisualStyles = false, RowHeadersVisible = false, RowTemplate = { Height = 40 } };
                dgvLobiBildirimler.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None; dgvLobiBildirimler.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(43, 85, 143); dgvLobiBildirimler.ColumnHeadersDefaultCellStyle.ForeColor = Color.White; dgvLobiBildirimler.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 11, FontStyle.Bold); dgvLobiBildirimler.ColumnHeadersHeight = 40;
                dgvLobiBildirimler.DefaultCellStyle.BackColor = Color.White; dgvLobiBildirimler.DefaultCellStyle.ForeColor = Color.Black; dgvLobiBildirimler.DefaultCellStyle.Font = new Font("Segoe UI", 11); dgvLobiBildirimler.DefaultCellStyle.SelectionBackColor = Color.FromArgb(149, 184, 219); dgvLobiBildirimler.DefaultCellStyle.SelectionForeColor = Color.FromArgb(32, 67, 115); dgvLobiBildirimler.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 248, 252);
                tlpLobiKart.Controls.Add(dgvLobiBildirimler, 0, 1);
            }

            TableLayoutPanel tlpSagAltKart = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.White, RowCount = 3, ColumnCount = 1, Padding = new Padding(20, 15, 20, 15), Margin = new Padding(0, 15, 0, 0) }; tlgSagAltKartClearFix(tlpSagAltKart); tlpSagSplit.Controls.Add(tlpSagAltKart, 0, 1);
            Label lblSagAltBaslik = new Label { Text = "🔔 İÇERİYE YENİ BİLDİRİM GÖNDER", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 14F, FontStyle.Bold), ForeColor = Color.FromArgb(43, 85, 143) }; tlpSagAltKart.Controls.Add(lblSagAltBaslik, 0, 0);
            TableLayoutPanel tlpBildirimForm = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, Padding = new Padding(0, 10, 0, 0) }; tlgBildirimFormClearFix(tlpBildirimForm); tlpSagAltKart.Controls.Add(tlpBildirimForm, 0, 1);
            EkleLabelVeTextBox(tlpBildirimForm, "Görüşülecek Kişi:", out txtGorusulecekKisi, 0);
            Label lblKonum = new Label { Text = "Hedef Konum:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, Font = new Font("Segoe UI", 11F, FontStyle.Bold), ForeColor = Color.FromArgb(45, 55, 72) }; tlpBildirimForm.Controls.Add(lblKonum, 0, 1);
            cmbHedefKonum = new ComboBox { Anchor = AnchorStyles.Left | AnchorStyles.Right, Font = new Font("Segoe UI", 12F), DropDownStyle = ComboBoxStyle.DropDown, Margin = new Padding(10, 0, 30, 0) }; cmbHedefKonum.Items.AddRange(new string[] { "Lobi / Resepsiyon", "İnsan Kaynakları", "Yönetim Katı", "Muhasebe", "Depo Sorumlusu", "Üretim Sahası", "TÜM BİRİMLER" }); tlpBildirimForm.Controls.Add(cmbHedefKonum, 1, 1);
            EkleLabelVeTextBoxMultiline(tlpBildirimForm, "Oluşan Mesaj:", out txtBildirimMesaji, 2); txtBildirimMesaji.BackColor = Color.FromArgb(245, 248, 252);
            btnBildirimGonder = new Button { Text = "🚀 BİLDİRİMİ İÇERİYE GÖNDER", Anchor = AnchorStyles.Left | AnchorStyles.Right, Height = 45, BackColor = Color.FromArgb(52, 98, 158), ForeColor = Color.White, Font = new Font("Segoe UI", 12F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Margin = new Padding(0, 5, 30, 0) }; btnBildirimGonder.FlatAppearance.BorderSize = 0; btnBildirimGonder.Click += BtnBildirimGonder_Click; tlpSagAltKart.Controls.Add(btnBildirimGonder, 0, 2);

            // --- 2. SEKME ---
            if (yetkiAracRaporu)
            {
                TableLayoutPanel tlpRaporAna = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, BackColor = bgFerah }; tlpRaporAna.RowStyles.Add(new RowStyle(SizeType.Absolute, 90F)); tlpRaporAna.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); tabRapor.Controls.Add(tlpRaporAna);
                TableLayoutPanel tlpArama = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.White, ColumnCount = 3, RowCount = 1, Padding = new Padding(10) }; tlpArama.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65F)); tlpArama.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F)); tlpArama.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 15F)); tlpRaporAna.Controls.Add(tlpArama, 0, 0);
                FlowLayoutPanel flpSol = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(10, 15, 0, 0) }; Label lblAra = new Label() { Text = "Plaka:", Font = new Font("Segoe UI", 11, FontStyle.Bold), ForeColor = Color.FromArgb(43, 85, 143), AutoSize = true, Margin = new Padding(0, 5, 5, 0) }; txtArama = new TextBox() { Width = 110, Font = new Font("Segoe UI", 11), Margin = new Padding(0, 0, 15, 0) }; Label lblBas = new Label() { Text = "Tarih:", Font = new Font("Segoe UI", 11, FontStyle.Bold), ForeColor = Color.FromArgb(43, 85, 143), AutoSize = true, Margin = new Padding(0, 5, 5, 0) }; dtpBaslangic = new DateTimePicker() { Format = DateTimePickerFormat.Short, Width = 130, Font = new Font("Segoe UI", 11), Margin = new Padding(0, 0, 5, 0) }; dtpBaslangic.Value = DateTime.Now.AddDays(-7); Label lblTire = new Label() { Text = "-", Font = new Font("Segoe UI", 11, FontStyle.Bold), AutoSize = true, Margin = new Padding(0, 5, 5, 0) }; dtpBitis = new DateTimePicker() { Format = DateTimePickerFormat.Short, Width = 130, Font = new Font("Segoe UI", 11), Margin = new Padding(0, 0, 15, 0) }; btnAra = new Button() { Text = "🔍 ARA", Size = new Size(100, 32), Font = new Font("Segoe UI", 10, FontStyle.Bold), BackColor = Color.FromArgb(52, 98, 158), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Margin = new Padding(0, 0, 5, 0) }; btnAra.FlatAppearance.BorderSize = 0; btnTumu = new Button() { Text = "📋 TÜMÜ", Size = new Size(100, 32), Font = new Font("Segoe UI", 10, FontStyle.Bold), BackColor = Color.FromArgb(149, 184, 219), ForeColor = Color.FromArgb(32, 67, 115), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand }; btnTumu.FlatAppearance.BorderSize = 0; btnAra.Click += BtnAra_Click; btnTumu.Click += BtnTumu_Click; flpSol.Controls.Add(lblAra); flpSol.Controls.Add(txtArama); flpSol.Controls.Add(lblBas); flpSol.Controls.Add(dtpBaslangic); flpSol.Controls.Add(lblTire); flpSol.Controls.Add(dtpBitis); flpSol.Controls.Add(btnAra); flpSol.Controls.Add(btnTumu); tlpArama.Controls.Add(flpSol, 0, 0);
                FlowLayoutPanel flpOrta = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(10, 10, 0, 0) }; lblIcerideki = new Label() { Text = "İçerideki Araç: 0", Font = new Font("Segoe UI", 11, FontStyle.Bold), ForeColor = Color.Crimson, AutoSize = true, Margin = new Padding(0, 0, 0, 3) }; lblBugun = new Label() { Text = "Bugün Gelen: 0", Font = new Font("Segoe UI", 11, FontStyle.Bold), ForeColor = Color.SeaGreen, AutoSize = true }; flpOrta.Controls.Add(lblIcerideki); flpOrta.Controls.Add(lblBugun); tlpArama.Controls.Add(flpOrta, 1, 0);
                Panel pnlExcel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 12, 15, 0) }; btnExcel = new Button { Text = "📥 ARAÇ EXCEL", Dock = DockStyle.Top, Height = 38, BackColor = Color.FromArgb(43, 85, 143), ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand }; btnExcel.FlatAppearance.BorderSize = 0; btnExcel.Click += BtnExcel_Click; pnlExcel.Controls.Add(btnExcel); tlpArama.Controls.Add(pnlExcel, 2, 0);
                dgvRapor = new DataGridView { Dock = DockStyle.Fill, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, AllowUserToAddRows = false, ReadOnly = true, SelectionMode = DataGridViewSelectionMode.FullRowSelect, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal, EnableHeadersVisualStyles = false, RowHeadersVisible = false, RowTemplate = { Height = 45 } };
                dgvRapor.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None; dgvRapor.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(43, 85, 143); dgvRapor.ColumnHeadersDefaultCellStyle.ForeColor = Color.White; dgvRapor.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 12, FontStyle.Bold); dgvRapor.ColumnHeadersHeight = 50; dgvRapor.DefaultCellStyle.BackColor = Color.White; dgvRapor.DefaultCellStyle.ForeColor = Color.Black; dgvRapor.DefaultCellStyle.Font = new Font("Segoe UI", 11); dgvRapor.DefaultCellStyle.SelectionBackColor = Color.FromArgb(149, 184, 219); dgvRapor.DefaultCellStyle.SelectionForeColor = Color.FromArgb(32, 67, 115); dgvRapor.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 248, 252); dgvRapor.CellDoubleClick += dgvRapor_CellDoubleClick_Custom; tlpRaporAna.Controls.Add(dgvRapor, 0, 1);
            }

            // --- 3. SEKME ---
            if (yetkiBildirimRaporu)
            {
                TableLayoutPanel tlpBildirimRaporAna = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 }; tlpBildirimRaporAna.RowStyles.Add(new RowStyle(SizeType.Absolute, 70F)); tlpBildirimRaporAna.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); tabBildirimRapor.Controls.Add(tlpBildirimRaporAna);
                Panel pnlBildirimExcel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(15, 15, 15, 10), BackColor = Color.White }; btnAdminBildirimExcel = new Button { Text = "📥 BİLDİRİM EXCEL", Dock = DockStyle.Right, Width = 200, BackColor = Color.FromArgb(43, 85, 143), ForeColor = Color.White, Font = new Font("Segoe UI", 11, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand }; btnAdminBildirimExcel.FlatAppearance.BorderSize = 0; btnAdminBildirimExcel.Click += BtnAdminBildirimExcel_Click; pnlBildirimExcel.Controls.Add(btnAdminBildirimExcel); tlpBildirimRaporAna.Controls.Add(pnlBildirimExcel, 0, 0);
                dgvAdminBildirimRaporu = new DataGridView { Dock = DockStyle.Fill, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, AllowUserToAddRows = false, ReadOnly = true, SelectionMode = DataGridViewSelectionMode.FullRowSelect, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal, EnableHeadersVisualStyles = false, RowHeadersVisible = false, RowTemplate = { Height = 45 } };
                dgvAdminBildirimRaporu.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None; dgvAdminBildirimRaporu.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(43, 85, 143); dgvAdminBildirimRaporu.ColumnHeadersDefaultCellStyle.ForeColor = Color.White; dgvAdminBildirimRaporu.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 12, FontStyle.Bold); dgvAdminBildirimRaporu.ColumnHeadersHeight = 50; dgvAdminBildirimRaporu.DefaultCellStyle.BackColor = Color.White; dgvAdminBildirimRaporu.DefaultCellStyle.ForeColor = Color.Black; dgvAdminBildirimRaporu.DefaultCellStyle.Font = new Font("Segoe UI", 11); dgvAdminBildirimRaporu.DefaultCellStyle.SelectionBackColor = Color.FromArgb(149, 184, 219); dgvAdminBildirimRaporu.DefaultCellStyle.SelectionForeColor = Color.FromArgb(32, 67, 115); dgvAdminBildirimRaporu.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 248, 252); tlpBildirimRaporAna.Controls.Add(dgvAdminBildirimRaporu, 0, 1);
            }

            // --- 4. SEKME (PERSONEL) ---
            if (isAdmin)
            {
                Panel pnlPersonelOuter = new Panel { Dock = DockStyle.Fill, Padding = new Padding(30) }; tabPersonelYonetim.Controls.Add(pnlPersonelOuter);
                TableLayoutPanel tlpPersonelAna = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 1, ColumnCount = 2 }; tlpPersonelAna.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35F)); tlpPersonelAna.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65F)); tlpPersonelAna.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); pnlPersonelOuter.Controls.Add(tlpPersonelAna);
                TableLayoutPanel tlpPersonelSol = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.White, RowCount = 2, ColumnCount = 1, Padding = new Padding(15, 20, 20, 15), Margin = new Padding(0, 0, 15, 0) }; tlpPersonelSol.RowStyles.Add(new RowStyle(SizeType.Percent, 80F)); tlpPersonelSol.RowStyles.Add(new RowStyle(SizeType.Percent, 20F)); tlpPersonelAna.Controls.Add(tlpPersonelSol, 0, 0);
                TableLayoutPanel tlpPersonelForm = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4 }; tlpPersonelForm.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F)); tlpPersonelForm.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F)); for (int i = 0; i < 4; i++) tlpPersonelForm.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F)); tlpPersonelSol.Controls.Add(tlpPersonelForm, 0, 0);
                EkleLabelVeTextBox(tlpPersonelForm, "Adı Soyadı:", out txtPAdSoyad, 0); EkleLabelVeTextBox(tlpPersonelForm, "Kullanıcı Adı:", out txtPKadi, 1); EkleLabelVeTextBox(tlpPersonelForm, "Sistem Şifresi:", out txtPSifre, 2);
                Label lblPYetki = new Label { Text = "Yetki Rolü:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, Font = new Font("Segoe UI", 11F, FontStyle.Bold), ForeColor = Color.FromArgb(43, 85, 143) }; tlpPersonelForm.Controls.Add(lblPYetki, 0, 3);
                cmbPYetki = new ComboBox { Anchor = AnchorStyles.Left | AnchorStyles.Right, Font = new Font("Segoe UI", 12F), DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(10, 0, 30, 0) }; cmbPYetki.Items.AddRange(new string[] { "Admin", "Güvenlik", "Lobi" }); tlpPersonelForm.Controls.Add(cmbPYetki, 1, 3);
                TableLayoutPanel tlpPersonelButonlar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Padding = new Padding(0, 10, 30, 10) }; tlpPersonelButonlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55F)); tlpPersonelButonlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 5F)); tlpPersonelButonlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F)); tlpPersonelSol.Controls.Add(tlpPersonelButonlar, 0, 1);
                btnPersonelKaydet = new Button { Text = "👤 PERSONELİ KAYDET", Anchor = AnchorStyles.Left | AnchorStyles.Right, Height = 48, BackColor = Color.FromArgb(52, 98, 158), ForeColor = Color.White, Font = new Font("Segoe UI", 11F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand }; btnPersonelKaydet.FlatAppearance.BorderSize = 0; btnPersonelKaydet.Click += BtnPersonelKaydet_Click; tlpPersonelButonlar.Controls.Add(btnPersonelKaydet, 0, 0);
                btnPersonelTemizle = new Button { Text = "🗑 TEMİZLE", Anchor = AnchorStyles.Left | AnchorStyles.Right, Height = 48, BackColor = Color.IndianRed, ForeColor = Color.White, Font = new Font("Segoe UI", 11F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand }; btnPersonelTemizle.FlatAppearance.BorderSize = 0; btnPersonelTemizle.Click += BtnPersonelTemizle_Click; tlpPersonelButonlar.Controls.Add(btnPersonelTemizle, 2, 0);
                dgvPersonel = new DataGridView { Dock = DockStyle.Fill, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, AllowUserToAddRows = false, ReadOnly = true, SelectionMode = DataGridViewSelectionMode.FullRowSelect, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal, EnableHeadersVisualStyles = false, RowHeadersVisible = false, RowTemplate = { Height = 42 } };
                dgvPersonel.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None; dgvPersonel.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(43, 85, 143); dgvPersonel.ColumnHeadersDefaultCellStyle.ForeColor = Color.White; dgvPersonel.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 11, FontStyle.Bold); dgvPersonel.ColumnHeadersHeight = 45; dgvPersonel.DefaultCellStyle.BackColor = Color.White; dgvPersonel.DefaultCellStyle.ForeColor = Color.Black; dgvPersonel.DefaultCellStyle.Font = new Font("Segoe UI", 10); dgvPersonel.DefaultCellStyle.SelectionBackColor = Color.FromArgb(149, 184, 219); dgvPersonel.DefaultCellStyle.SelectionForeColor = Color.FromArgb(32, 67, 115); dgvPersonel.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 248, 252); dgvPersonel.CellDoubleClick += dgvPersonel_CellDoubleClick; tlpPersonelAna.Controls.Add(dgvPersonel, 1, 0);
            }
        }

        private void tlgSagAltKartClearFix(TableLayoutPanel panel) { panel.ColumnStyles.Clear(); panel.RowStyles.Clear(); panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F)); panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F)); panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F)); }
        private void tlgBildirimFormClearFix(TableLayoutPanel panel) { panel.ColumnStyles.Clear(); panel.RowStyles.Clear(); panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F)); panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70F)); panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F)); panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F)); panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); }
        private void EkleLabelVeTextBox(TableLayoutPanel parent, string etiketMetni, out TextBox kutu, int row) { Label lbl = new Label { Text = etiketMetni, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, Font = new Font("Segoe UI", 11F, FontStyle.Bold), ForeColor = Color.FromArgb(43, 85, 143) }; parent.Controls.Add(lbl, 0, row); kutu = new TextBox { Anchor = AnchorStyles.Left | AnchorStyles.Right, Font = new Font("Segoe UI", 12F), BackColor = Color.FromArgb(245, 248, 252), Margin = new Padding(10, 0, 30, 0), BorderStyle = BorderStyle.FixedSingle }; parent.Controls.Add(kutu, 1, row); }
        private void EkleLabelVeTextBoxMultiline(TableLayoutPanel parent, string etiketMetni, out TextBox kutu, int row) { Label lbl = new Label { Text = etiketMetni, Dock = DockStyle.Fill, TextAlign = ContentAlignment.TopRight, Font = new Font("Segoe UI", 11F, FontStyle.Bold), ForeColor = Color.FromArgb(43, 85, 143), Margin = new Padding(0, 10, 0, 0) }; parent.Controls.Add(lbl, 0, row); kutu = new TextBox { Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right, Font = new Font("Segoe UI", 11F), BackColor = Color.FromArgb(245, 248, 252), Margin = new Padding(10, 0, 30, 0), Multiline = true, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.FixedSingle }; parent.Controls.Add(kutu, 1, row); }
        private void EkleZamanGrubu(TableLayoutPanel parent, string etiketMetni, out TextBox kutu, out Button btnSimdi, int row, EventHandler clickEvent) { Label lbl = new Label { Text = etiketMetni, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, Font = new Font("Segoe UI", 11F, FontStyle.Bold), ForeColor = Color.FromArgb(43, 85, 143) }; parent.Controls.Add(lbl, 0, row); TableLayoutPanel tlpGrup = new TableLayoutPanel { Anchor = AnchorStyles.Left | AnchorStyles.Right, Height = 36, Margin = new Padding(10, 0, 30, 0), ColumnCount = 2, RowCount = 1 }; tlpGrup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70F)); tlpGrup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F)); parent.Controls.Add(tlpGrup, 1, row); kutu = new TextBox { Anchor = AnchorStyles.Left | AnchorStyles.Right, Font = new Font("Segoe UI", 12F), BackColor = Color.FromArgb(245, 248, 252), Margin = new Padding(0, 0, 5, 0), BorderStyle = BorderStyle.FixedSingle }; btnSimdi = new Button { Text = "⏱ Şimdi", Anchor = AnchorStyles.Left | AnchorStyles.Right, Height = 34, Font = new Font("Segoe UI", 10F, FontStyle.Bold), BackColor = Color.FromArgb(149, 184, 219), ForeColor = Color.FromArgb(32, 67, 115), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Margin = new Padding(5, 0, 0, 0) }; btnSimdi.FlatAppearance.BorderSize = 0; btnSimdi.Click += clickEvent; tlpGrup.Controls.Add(kutu, 0, 0); tlpGrup.Controls.Add(btnSimdi, 1, 0); }
    }
}