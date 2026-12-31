using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace afad
{
    public partial class UygulamaLoginPenceresi : Form
    {
        private DurumRozeti rozetSunucu = null!;
        private Label lblSunucuHost = null!;
        private Button btnFirmaKaydi = null!;

        public UygulamaLoginPenceresi()
        {
            InitializeComponent();
            SadeArayuzuOlustur();
        }

        private void SadeArayuzuOlustur()
        {
            Controls.Clear();

            Text = "IMASKOP - Sisteme Giriş";
            Tema.IkonAyarla(this);
            ClientSize = new Size(468, 576);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Tema.ArkaPlan;
            Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);

            YuvarlakPanel pnlKart = new YuvarlakPanel
            {
                Location = new Point(34, 28),
                Size = new Size(400, 520),
                KartRengi = Tema.Panel,
                BackColor = Tema.Panel,
                KenarlikRengi = Tema.Kenarlik,
                KoseYaricapi = 12,
                Golge = true,
                BaslikYuksekligi = 84,
                BaslikZemini = Tema.YuzeyIkincil
            };
            Controls.Add(pnlKart);

            // Overlay tarzı #F8FAFC üst başlık şeridi + AFAD renkli İMASKOP logosu
            int baslikSol = 28;
            if (Tema.UygulamaLogosu != null)
            {
                var picLogo = new PictureBox
                {
                    Image = Tema.UygulamaLogosu,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Location = new Point(26, 20),
                    Size = new Size(44, 44),
                    BackColor = Color.Transparent
                };
                pnlKart.Controls.Add(picLogo);
                baslikSol = picLogo.Right + 12;
            }

            var lblMarka = new Label
            {
                Text = "IMASKOP",
                ForeColor = Tema.MetinAna,
                Font = new Font("Segoe UI Semibold", 16.5F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(baslikSol, 16),
                BackColor = Color.Transparent
            };
            pnlKart.Controls.Add(lblMarka);

            DurumRozeti rozetSistem = new DurumRozeti();
            rozetSistem.StilAyarla("AFAD · FİLO", Tema.AnaVurguYumusak, Tema.AnaVurgu, Tema.AnaVurguKenarlik);
            rozetSistem.Location = new Point(lblMarka.Right + 10, lblMarka.Top + Math.Max(0, (lblMarka.Height - rozetSistem.Height) / 2));
            pnlKart.Controls.Add(rozetSistem);

            pnlKart.Controls.Add(new Label
            {
                Text = "Araç Sevk, Canlı Takip ve Rezervasyon Sistemi",
                ForeColor = Tema.MetinSoluk,
                Font = new Font("Segoe UI", 8.6F),
                AutoSize = true,
                Location = new Point(baslikSol + 1, 52),
                BackColor = Color.Transparent
            });

            // Dinamik dikey yerleşimli gövde
            int y = 100;
            const int x = 28;
            const int w = 340;

            var lblBolum = Tema.BolumBasligi("Oturum Bilgileri", x, y);
            pnlKart.Controls.Add(lblBolum);
            y = lblBolum.Bottom + 12;

            var l1 = Tema.AlanBasligi("E-posta", x, y);
            pnlKart.Controls.Add(l1);
            txtKullaniciAdi = Tema.YuvarlakMetinKutusuEkle(pnlKart, x, l1.Bottom + 5, w, "ornek@kurum.gov.tr", 38);
            Dogrulama.KutuyaBagla(txtKullaniciAdi, Dogrulama.Eposta);
            y = txtKullaniciAdi.Parent!.Bottom + 12;

            var l2 = Tema.AlanBasligi("Parola", x, y);
            pnlKart.Controls.Add(l2);
            txtSifre = Tema.YuvarlakMetinKutusuEkle(pnlKart, x, l2.Bottom + 5, w, "Parolanızı giriniz", 38);
            txtSifre.UseSystemPasswordChar = true;
            y = txtSifre.Parent!.Bottom + 18;

            btnGirisYap = Tema.Buton("Giriş Yap", Tema.AnaVurgu, w, 42);
            btnGirisYap.Location = new Point(x, y);
            btnGirisYap.Click += btnGirisYap_Click;
            pnlKart.Controls.Add(btnGirisYap);
            AcceptButton = btnGirisYap;
            y = btnGirisYap.Bottom + 16;

            pnlKart.Controls.Add(new Panel { Location = new Point(x, y), Size = new Size(w, 1), BackColor = Tema.Kenarlik });
            y += 14;

            var l3 = new Label
            {
                Text = "Lojistik firması hesabınız yok mu?",
                ForeColor = Tema.MetinSoluk,
                Font = new Font("Segoe UI", 8.6F),
                AutoSize = true,
                Location = new Point(x, y),
                BackColor = Color.Transparent
            };
            pnlKart.Controls.Add(l3);

            btnFirmaKaydi = Tema.Buton("Firma Hesabı Oluştur", Tema.IkincilButon, w, 38);
            btnFirmaKaydi.Location = new Point(x, l3.Bottom + 6);
            btnFirmaKaydi.Click += BtnFirmaKaydi_Click;
            pnlKart.Controls.Add(btnFirmaKaydi);
            y = btnFirmaKaydi.Bottom + 16;

            YuvarlakPanel pnlSunucu = Tema.Kart(x, y, w, 70, Tema.YuzeyIkincil);
            pnlSunucu.KoseYaricapi = 10;
            rozetSunucu = new DurumRozeti { Location = new Point(12, 10) };
            rozetSunucu.StilAyarla("Sunucuya bağlanılıyor...", Tema.AmberYumusak, Color.FromArgb(180, 83, 9), Tema.AmberKenarlik, Tema.Amber);
            lblSunucuHost = new Label
            {
                Text = "İlk açılışta uyanma ~1 dk sürebilir",
                ForeColor = Tema.MetinSoluk,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 8.2F),
                Location = new Point(14, rozetSunucu.Bottom + 6),
                Size = new Size(w - 28, 20),
                AutoEllipsis = true
            };
            pnlSunucu.Controls.Add(rozetSunucu);
            pnlSunucu.Controls.Add(lblSunucuHost);
            pnlSunucu.Height = lblSunucuHost.Bottom + 11;
            pnlKart.Controls.Add(pnlSunucu);

            pnlKart.Height = pnlSunucu.Bottom + 22;
            ClientSize = new Size(468, pnlKart.Bottom + 28);

            Shown += async (s, e) => await SunucuyuKontrolEt();
        }

        // Render'ın ücretsiz sunucusu uykudaysa açılışta uyandırır, kullanıcı girişe kadar hazır olur
        private async Task SunucuyuKontrolEt()
        {
            rozetSunucu.StilAyarla("Sunucuya bağlanılıyor...", Tema.AmberYumusak, Color.FromArgb(180, 83, 9), Tema.AmberKenarlik, Tema.Amber);
            lblSunucuHost.Text = "İlk açılışta uyanma ~1 dk sürebilir";

            bool hazir = await ApiIstemcisi.SunucuHazirMi();
            if (IsDisposed) return;

            if (hazir)
            {
                rozetSunucu.StilAyarla("Sunucu hazır", Tema.BasariYumusak, Color.FromArgb(21, 128, 61), Tema.BasariKenarlik, Tema.Basari);
                lblSunucuHost.Text = new Uri(ApiIstemcisi.TemelAdres).Host;
            }
            else
            {
                rozetSunucu.StilAyarla("Sunucuya ulaşılamadı", Tema.TehlikeYumusak, Color.FromArgb(185, 28, 28), Tema.TehlikeKenarlik, Tema.Tehlike);
                lblSunucuHost.Text = ApiIstemcisi.TemelAdres;
            }
        }

        // Çıkış yapıldığında giriş ekranı yeniden kullanılır
        public void EkraniSifirla()
        {
            txtSifre.Clear();
            Tema.ButonDurumu(btnGirisYap, true);
            Tema.ButonDurumu(btnFirmaKaydi, true);
        }

        private void UygulamaLoginPenceresi_Load(object? sender, EventArgs e) { }

        private async void btnGirisYap_Click(object? sender, EventArgs e)
        {
            string email = txtKullaniciAdi.Text.Trim();
            string parola = txtSifre.Text;

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(parola))
            {
                Tema.Uyari("Lütfen e-posta ve parolanızı giriniz.");
                return;
            }
            if (Dogrulama.Eposta(email) is string epostaHatasi)
            {
                Tema.Uyari(epostaHatasi);
                txtKullaniciAdi.Focus();
                return;
            }

            Tema.ButonDurumu(btnGirisYap, false);
            btnGirisYap.Text = "Giriş yapılıyor...";
            UseWaitCursor = true;
            try
            {
                Kullanici kullanici = await ApiIstemcisi.GirisYap(email, parola);
                PaneleGec(kullanici);
            }
            catch (Exception ex)
            {
                Tema.Hata(ex);
            }
            finally
            {
                UseWaitCursor = false;
                btnGirisYap.Text = "Giriş Yap";
                Tema.ButonDurumu(btnGirisYap, true);
            }
        }

        private void PaneleGec(Kullanici kullanici)
        {
            Form panel;
            if (kullanici.Role == "COMPANY")
            {
                if (kullanici.CompanyId == null)
                {
                    using var firmaBilgi = new FirmaBilgiPenceresi();
                    if (firmaBilgi.ShowDialog(this) != DialogResult.OK || ApiIstemcisi.AktifKullanici?.CompanyId == null)
                    {
                        ApiIstemcisi.OturumuKapat();
                        return;
                    }
                }
                panel = new FirmaUygulamaPenceresi();
            }
            else
            {
                panel = new AfadUygulamaPenceresi(kullanici.Name);
            }

            txtSifre.Clear();
            panel.Show();
            Hide();
        }

        private void BtnFirmaKaydi_Click(object? sender, EventArgs e)
        {
            using var kayit = new FirmaKayitPenceresi();
            if (kayit.ShowDialog(this) != DialogResult.OK) return;

            txtKullaniciAdi.Text = kayit.Email;
            txtSifre.Text = kayit.Parola;
            btnGirisYap_Click(btnGirisYap, EventArgs.Empty);
        }
    }
}
