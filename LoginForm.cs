using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AracTakipSistemi
{
    public partial class LoginForm : Form
    {
        // Formu sürüklemek için Windows API'leri
        [DllImport("user32.DLL", EntryPoint = "ReleaseCapture")]
        private static extern void ReleaseCapture();
        [DllImport("user32.DLL", EntryPoint = "SendMessage")]
        private static extern void SendMessage(System.IntPtr hWnd, int wMsg, int wParam, int lParam);

        private TextBox txtKullaniciAdi;
        private TextBox txtSifre;
        private ComboBox cmbSirket;
        private Button btnGiris;
        private Button btnKapat;
        private CheckBox chkBeniHatirla;

        public LoginForm()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.Size = new Size(460, 660);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.DoubleBuffered = true;

            FormuOvalYap(this, 35);
            ArayuzuOlustur();
        }

        private void ArayuzuOlustur()
        {
            // --- 1. KULLANICI ADI GİRİŞİ (İkonlu Beyaz Panel) ---
            Panel pnlUser = CustomInputPanelOlustur(200, "👤");
            txtKullaniciAdi = new TextBox
            {
                Location = new Point(55, 12),
                Size = new Size(245, 22),
                BorderStyle = BorderStyle.None,
                BackColor = Color.White,
                ForeColor = Color.Gray,
                Font = new Font("Segoe UI", 12F, FontStyle.Regular),
                Text = "Kullanıcı Adı" // Placeholder
            };
            SetPlaceholder(txtKullaniciAdi, "Kullanıcı Adı", false);
            pnlUser.Controls.Add(txtKullaniciAdi);

            // --- 2. ŞİFRE GİRİŞİ (İkonlu Beyaz Panel) ---
            Panel pnlPass = CustomInputPanelOlustur(260, "🔒");
            txtSifre = new TextBox
            {
                Location = new Point(55, 12),
                Size = new Size(245, 22),
                BorderStyle = BorderStyle.None,
                BackColor = Color.White,
                ForeColor = Color.Gray,
                Font = new Font("Segoe UI", 12F, FontStyle.Regular),
                Text = "Şifre" // Placeholder
            };
            SetPlaceholder(txtSifre, "Şifre", true);
            pnlPass.Controls.Add(txtSifre);

            // --- 3. ŞİRKET SEÇİMİ (İkonlu Beyaz Panel) ---
            Panel pnlSirket = CustomInputPanelOlustur(320, "🏢");
            cmbSirket = new ComboBox
            {
                Location = new Point(53, 10),
                Size = new Size(250, 25),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(45, 55, 72),
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                DropDownStyle = ComboBoxStyle.DropDownList,
                DrawMode = DrawMode.OwnerDrawFixed
            };

            // Şirket listesi için şık tasarım (Beyaz konsept)
            cmbSirket.DrawItem += (s, ev) =>
            {
                if (ev.Index < 0) return;
                ev.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                bool isSelected = (ev.State & DrawItemState.Selected) == DrawItemState.Selected;

                using (SolidBrush brushBg = new SolidBrush(isSelected ? Color.FromArgb(230, 240, 255) : Color.White))
                {
                    ev.Graphics.FillRectangle(brushBg, ev.Bounds);
                }
                using (SolidBrush brushText = new SolidBrush(Color.FromArgb(45, 55, 72)))
                {
                    ev.Graphics.DrawString(cmbSirket.Items[ev.Index].ToString(), ev.Font, brushText, ev.Bounds.X + 2, ev.Bounds.Y + 3);
                }
            };

            // Veritabanından şirketleri çek
            try
            {
                List<string> sirketler = VeritabaniIslemleri.SirketleriGetir();
                foreach (string s in sirketler) cmbSirket.Items.Add(s);
            }
            catch { }
            pnlSirket.Controls.Add(cmbSirket);

            // --- 4. GİRİŞ BUTONU ---
            btnGiris = new Button
            {
                Text = "GİRİŞ YAP",
                Location = new Point(70, 395),
                Size = new Size(320, 45),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(52, 98, 158),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnGiris.FlatAppearance.BorderSize = 0;
            btnGiris.Click += BtnGiris_Click;
            this.Controls.Add(btnGiris);
            FormuOvalYap(btnGiris, 20);

            // --- 5. BENİ HATIRLA ---
            chkBeniHatirla = new CheckBox
            {
                Text = "Beni Hatırla",
                Location = new Point(75, 452),
                AutoSize = true,
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Regular),
                Cursor = Cursors.Hand
            };
            this.Controls.Add(chkBeniHatirla);

            // --- 6. KAPATMA BUTONU ---
            btnKapat = new Button
            {
                Text = "✕",
                Location = new Point(415, 12),
                Size = new Size(30, 30),
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                BackColor = Color.Transparent
            };
            btnKapat.FlatAppearance.BorderSize = 0;
            btnKapat.Click += (s, e) => Application.Exit();
            this.Controls.Add(btnKapat);

            this.AcceptButton = btnGiris;
        }

        private Panel CustomInputPanelOlustur(int topY, string iconChar)
        {
            Panel pnl = new Panel
            {
                Location = new Point(70, topY),
                Size = new Size(320, 45),
                BackColor = Color.White
            };
            FormuOvalYap(pnl, 10);

            Label lblIcon = new Label
            {
                Text = iconChar,
                Font = new Font("Segoe UI Emoji", 13F),
                ForeColor = Color.Gray,
                AutoSize = true,
                Location = new Point(12, 10),
                BackColor = Color.Transparent
            };
            pnl.Controls.Add(lblIcon);

            Panel separator = new Panel
            {
                BackColor = Color.Gainsboro,
                Width = 1,
                Height = 25,
                Location = new Point(45, 10)
            };
            pnl.Controls.Add(separator);

            this.Controls.Add(pnl);
            return pnl;
        }

        private void SetPlaceholder(TextBox textBox, string placeholder, bool isPassword)
        {
            textBox.GotFocus += (s, e) =>
            {
                if (textBox.Text == placeholder)
                {
                    textBox.Text = "";
                    textBox.ForeColor = Color.FromArgb(45, 55, 72);

                    // KULLANICI TIKLADIĞINDA YILDIZLAMAYI AÇ
                    if (isPassword) textBox.PasswordChar = '*';
                }
            };

            textBox.LostFocus += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(textBox.Text))
                {
                    // EĞER KUTU BOŞ BIRAKILDIYSA YILDIZLAMAYI İPTAL ET VE METNİ GERİ YAZ
                    if (isPassword) textBox.PasswordChar = '\0'; // '\0' maskelemeyi kaldırır

                    textBox.Text = placeholder;
                    textBox.ForeColor = Color.Gray;
                }
            };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            // 1. Ana Arka Plan Mavi Gradyan
            using (LinearGradientBrush lgbForm = new LinearGradientBrush(this.ClientRectangle, Color.FromArgb(63, 114, 179), Color.FromArgb(32, 65, 113), 45F))
            {
                e.Graphics.FillRectangle(lgbForm, this.ClientRectangle);
            }

            // 2. Glassmorphism (Buzlu Cam) Kart Efekti
            Rectangle cardRect = new Rectangle(40, 100, 380, 420);
            using (SolidBrush cardBrush = new SolidBrush(Color.FromArgb(35, 255, 255, 255)))
            {
                GraphicsPath cardPath = GetRoundedRectanglePath(cardRect, 30);
                e.Graphics.FillPath(cardBrush, cardPath);
            }

            // 3. Üstteki Avatar İkonu
            int avatarSize = 80;
            Rectangle avatarRect = new Rectangle((this.Width - avatarSize) / 2, 60, avatarSize, avatarSize);

            using (SolidBrush avatarBrush = new SolidBrush(Color.FromArgb(63, 114, 179)))
            {
                e.Graphics.FillEllipse(avatarBrush, avatarRect);
            }
            using (Pen avatarPen = new Pen(Color.White, 2.5f))
            {
                e.Graphics.DrawEllipse(avatarPen, avatarRect);
                e.Graphics.DrawEllipse(avatarPen, avatarRect.X + 25, avatarRect.Y + 18, 30, 30);
                e.Graphics.DrawArc(avatarPen, avatarRect.X + 15, avatarRect.Y + 50, 50, 40, 180, 180);
            }

            // 4. Başlık ve Metinler
            string title = "GÜVENLİK GİRİŞİ";
            Font titleFont = new Font("Segoe UI", 18F, FontStyle.Bold);
            SizeF titleSize = e.Graphics.MeasureString(title, titleFont);
            e.Graphics.DrawString(title, titleFont, Brushes.White, (this.Width - titleSize.Width) / 2, 150);

            Font smallFont = new Font("Segoe UI", 9.5F, FontStyle.Regular);
            e.Graphics.DrawString("Şifremi Unuttum?", smallFont, Brushes.White, 275, 455);

            // Alt Çizgi
            using (Pen linePen = new Pen(Color.FromArgb(100, 255, 255, 255), 1.5f))
            {
                e.Graphics.DrawLine(linePen, 60, 570, 400, 570);
            }

            string bottomText = "Sisteme kayıtlı değil misiniz? YÖNETİCİYE BAŞVURUN";
            SizeF bottomSize = e.Graphics.MeasureString(bottomText, smallFont);
            e.Graphics.DrawString(bottomText, smallFont, Brushes.White, (this.Width - bottomSize.Width) / 2, 595);
        }

        // =========================================================================
        // GİRİŞ KONTROLÜ VE YÖNLENDİRME
        // =========================================================================
        private void BtnGiris_Click(object sender, EventArgs e)
        {
            // Placeholder'ları gerçek veriymiş gibi sanıp kırılmasın diye kalkan
            if (string.IsNullOrWhiteSpace(txtKullaniciAdi.Text) || txtKullaniciAdi.Text == "Kullanıcı Adı" ||
                string.IsNullOrWhiteSpace(txtSifre.Text) || txtSifre.Text == "Şifre" ||
                cmbSirket.SelectedIndex == -1)
            {
                CustomMessageBox.Show("Lütfen Kullanıcı Adı, Şifre ve Şirket alanlarını eksiksiz doldurunuz!",
                                "Eksik Bilgi Uyarısı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                string kAdi = txtKullaniciAdi.Text.Trim();
                string sifre = txtSifre.Text.Trim();
                string secilenSirket = cmbSirket.Text;

                // Veritabanı sınıfından güvenli sorguyu çağırıyoruz
                System.Data.DataRow drKullanici = VeritabaniIslemleri.GirisYapVeKullaniciyiGetir(kAdi, sifre);

                if (drKullanici != null)
                {
                    // Bilgileri statik sınıfımıza yüklüyoruz
                    AktifKullanici.KullaniciID = Convert.ToInt32(drKullanici["KullaniciID"]);
                    AktifKullanici.AdSoyad = drKullanici["AdSoyad"].ToString();
                    AktifKullanici.YetkiTipi = drKullanici["YetkiTipi"].ToString();

                    AktifKullanici.SirketID = drKullanici["SirketID"] != DBNull.Value ? Convert.ToInt32(drKullanici["SirketID"]) : (int?)null;
                    AktifKullanici.DepoID = drKullanici["DepoID"] != DBNull.Value ? Convert.ToInt32(drKullanici["DepoID"]) : (int?)null;

                    AktifKullanici.SecilenSirket = secilenSirket;

                    // Başarılı giriş sonrası Ana Ekran'a geçiş
                    AnaEkran ana = new AnaEkran();
                    ana.Show();
                    this.Hide();
                }
                else
                {
                    CustomMessageBox.Show("Hatalı kullanıcı adı veya şifre girdiniz!", "Giriş Başarısız", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                CustomMessageBox.Show("Sisteme giriş yapılırken teknik bir hata oluştu:\n" + ex.Message,
                                "Bağlantı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Formu üstten veya boşluktan sürükleme desteği
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(this.Handle, 0x112, 0xf012, 0);
            }
        }

        // =========================================================================
        // OVAL KÖŞE MOTORU (GDI+)
        // =========================================================================
        private void FormuOvalYap(Control ctrl, int yaricap)
        {
            ctrl.Region = Region.FromHrgn(CreateRoundRectRgn(0, 0, ctrl.Width, ctrl.Height, yaricap, yaricap));
        }

        [DllImport("gdi32.dll", EntryPoint = "CreateRoundRectRgn")]
        private static extern IntPtr CreateRoundRectRgn(int nLeftRect, int nTopRect, int nRightRect, int nBottomRect, int nWidthEllipse, int nHeightEllipse);

        private GraphicsPath GetRoundedRectanglePath(Rectangle bounds, int radius)
        {
            int diameter = radius * 2;
            Size size = new Size(diameter, diameter);
            Rectangle arc = new Rectangle(bounds.Location, size);
            GraphicsPath path = new GraphicsPath();

            if (radius == 0) { path.AddRectangle(bounds); return path; }

            path.AddArc(arc, 180, 90);
            arc.X = bounds.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = bounds.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = bounds.Left;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}