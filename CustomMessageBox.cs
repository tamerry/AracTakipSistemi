using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AracTakipSistemi
{
    public class CustomMessageBox : Form
    {
        // Oval köşe ve sürükleme motorları
        [DllImport("gdi32.dll", EntryPoint = "CreateRoundRectRgn")]
        private static extern IntPtr CreateRoundRectRgn(int nLeft, int nTop, int nRight, int nBottom, int nWidthEllipse, int nHeightEllipse);

        [DllImport("user32.DLL", EntryPoint = "ReleaseCapture")]
        private static extern void ReleaseCapture();
        [DllImport("user32.DLL", EntryPoint = "SendMessage")]
        private static extern void SendMessage(System.IntPtr hWnd, int wMsg, int wParam, int lParam);

        private Button btnOk, btnYes, btnNo;

        // Gizli Yapıcı Metot
        private CustomMessageBox(string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon)
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.BackColor = Color.White;
            this.Size = new Size(480, 230);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.TopMost = true;
            this.Region = Region.FromHrgn(CreateRoundRectRgn(0, 0, this.Width, this.Height, 25, 25));

            // --- 1. ÜST BAŞLIK ALANI ---
            Panel pnlTitle = new Panel { Dock = DockStyle.Top, Height = 50, BackColor = Color.FromArgb(43, 85, 143) };
            pnlTitle.MouseDown += PnlTitle_MouseDown;
            this.Controls.Add(pnlTitle);

            Label lblTitle = new Label { Text = caption, ForeColor = Color.White, Font = new Font("Segoe UI", 12.5F, FontStyle.Bold), AutoSize = true, Location = new Point(15, 12) };
            lblTitle.MouseDown += PnlTitle_MouseDown;
            pnlTitle.Controls.Add(lblTitle);

            // --- 2. GÖRSEL İKONLAR (Düzeltildi) ---
            Label lblIcon = new Label
            {
                Font = new Font("Segoe UI Emoji", 38F), // Çok az küçültüldü
                AutoSize = true,
                Location = new Point(25, 65), // Yukarı ve sola hizalandı
                BackColor = Color.Transparent // Arka plan ezmesi engellendi
            };

            if (icon == MessageBoxIcon.Information) { lblIcon.Text = "💡"; lblIcon.ForeColor = Color.SteelBlue; }
            else if (icon == MessageBoxIcon.Warning) { lblIcon.Text = "⚠️"; lblIcon.ForeColor = Color.DarkOrange; }
            else if (icon == MessageBoxIcon.Error) { lblIcon.Text = "❌"; lblIcon.ForeColor = Color.Crimson; }
            else if (icon == MessageBoxIcon.Question) { lblIcon.Text = "❓"; lblIcon.ForeColor = Color.Teal; }
            else { lblIcon.Text = "📢"; lblIcon.ForeColor = Color.Gray; }

            this.Controls.Add(lblIcon);

            // --- 3. MESAJ METNİ (Düzeltildi) ---
            Label lblMessage = new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 11.5F),
                ForeColor = Color.FromArgb(45, 55, 72),
                Location = new Point(115, 60), // İkondan yeterince uzağa, sağa kaydırıldı
                Size = new Size(345, 95), // Yazı alanı genişletildi
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.Transparent // Çakışma durumu kökten çözüldü
            };
            this.Controls.Add(lblMessage);
            lblMessage.BringToFront(); // Yazıyı en öne getirir

            // --- 4. ALT BUTON BÖLÜMÜ ---
            Panel pnlButtons = new Panel { Dock = DockStyle.Bottom, Height = 65, BackColor = Color.WhiteSmoke };
            this.Controls.Add(pnlButtons);

            if (buttons == MessageBoxButtons.OK)
            {
                btnOk = CreateButton("TAMAM", Color.FromArgb(52, 98, 158), DialogResult.OK);
                btnOk.Location = new Point(330, 12);
                pnlButtons.Controls.Add(btnOk);
                this.AcceptButton = btnOk;
            }
            else if (buttons == MessageBoxButtons.YesNo)
            {
                btnNo = CreateButton("HAYIR", Color.IndianRed, DialogResult.No);
                btnNo.Location = new Point(330, 12);
                pnlButtons.Controls.Add(btnNo);

                btnYes = CreateButton("EVET", Color.SeaGreen, DialogResult.Yes);
                btnYes.Location = new Point(190, 12);
                pnlButtons.Controls.Add(btnYes);
            }

            pnlButtons.Paint += (s, e) => { e.Graphics.DrawLine(new Pen(Color.LightGray, 1), 0, 0, pnlButtons.Width, 0); };
        }

        private Button CreateButton(string text, Color backColor, DialogResult result)
        {
            Button btn = new Button
            {
                Text = text,
                Size = new Size(130, 42),
                FlatStyle = FlatStyle.Flat,
                BackColor = backColor,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                DialogResult = result
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.Region = Region.FromHrgn(CreateRoundRectRgn(0, 0, btn.Width, btn.Height, 15, 15));
            return btn;
        }

        private void PnlTitle_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(this.Handle, 0x112, 0xf012, 0);
            }
        }

        public static DialogResult Show(string text, string caption, MessageBoxButtons buttons = MessageBoxButtons.OK, MessageBoxIcon icon = MessageBoxIcon.Information)
        {
            using (CustomMessageBox cmb = new CustomMessageBox(text, caption, buttons, icon))
            {
                System.Media.SystemSounds.Beep.Play();
                return cmb.ShowDialog();
            }
        }
    }
}