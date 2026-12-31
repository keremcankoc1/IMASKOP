using System;
using System.Drawing;
using System.Windows.Forms;

namespace afad
{
    // Küçük giriş diyaloglarının harita-overlay tarzı ortak iskeleti (#F8FAFC başlık + yuvarlak girdiler + alt şerit)
    public class KucukPencere : Form
    {
        protected const int DiyalogGenislik = 476;
        protected const int IcerikGenislik = 428; // 476 - 2*24
        protected readonly Panel Govde;
        protected int SiradakiY = 88;
        protected readonly Button BtnKaydet;
        private readonly Button btnVazgec;

        public KucukPencere(string baslik, string aciklama, string kaydetMetni)
        {
            Text = baslik;
            Tema.IkonAyarla(this);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Tema.Panel;
            Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
            ClientSize = new Size(DiyalogGenislik, 220);

            Govde = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Panel };
            Controls.Add(Govde);

            Panel ustSerit = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(DiyalogGenislik, 74),
                BackColor = Tema.YuzeyIkincil
            };
            ustSerit.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Tema.Kenarlik });
            Label lblBaslik = new Label
            {
                Text = baslik,
                ForeColor = Tema.MetinAna,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI Semibold", 11.5F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(24, 14)
            };
            ustSerit.Controls.Add(lblBaslik);
            Label lblAciklama = new Label
            {
                Text = aciklama,
                ForeColor = Tema.MetinSoluk,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 8.5F),
                Location = new Point(24, lblBaslik.Bottom + 3),
                MaximumSize = new Size(IcerikGenislik, 0),
                AutoSize = true
            };
            ustSerit.Controls.Add(lblAciklama);
            ustSerit.Height = Math.Max(74, lblAciklama.Bottom + 13);
            Govde.Controls.Add(ustSerit);
            SiradakiY = ustSerit.Bottom + 16;

            BtnKaydet = Tema.Buton(kaydetMetni, Tema.AnaVurgu, 168, 38);
            btnVazgec = Tema.Buton("Vazgeç", Tema.IkincilButon, 112, 38);
            btnVazgec.DialogResult = DialogResult.Cancel;
            CancelButton = btnVazgec;
            AcceptButton = BtnKaydet;
        }

        protected TextBox MetinAlani(string baslik, string ipucu = "", bool parola = false)
        {
            Label lbl = Tema.AlanBasligi(baslik, 24, SiradakiY);
            Govde.Controls.Add(lbl);
            TextBox txt = Tema.YuvarlakMetinKutusuEkle(Govde, 24, lbl.Bottom + 4, IcerikGenislik, ipucu, 36);
            txt.UseSystemPasswordChar = parola;
            SiradakiY = txt.Parent!.Bottom + 12;
            return txt;
        }

        protected void Tamamla()
        {
            SiradakiY += 6;
            Panel altSerit = new Panel
            {
                Location = new Point(0, SiradakiY),
                Size = new Size(DiyalogGenislik, 66),
                BackColor = Tema.YuzeyIkincil,
                Padding = new Padding(24, 1, 24, 0)
            };
            altSerit.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Tema.Kenarlik });

            var akis = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                BackColor = Tema.YuzeyIkincil,
                Padding = new Padding(0, 13, 0, 0),
                Margin = Padding.Empty
            };
            BtnKaydet.Margin = new Padding(10, 0, 0, 0);
            btnVazgec.Margin = Padding.Empty;
            akis.Controls.Add(BtnKaydet);
            akis.Controls.Add(btnVazgec);
            altSerit.Controls.Add(akis);
            Govde.Controls.Add(altSerit);
            ClientSize = new Size(DiyalogGenislik, altSerit.Bottom);
        }

        protected void Kilitle(bool kilitli)
        {
            Tema.ButonDurumu(BtnKaydet, !kilitli);
            UseWaitCursor = kilitli;
        }
    }

    // POST /api/auth/register: lojistik firması için hesap açar
    public sealed class FirmaKayitPenceresi : KucukPencere
    {
        private readonly TextBox txtAd;
        private readonly TextBox txtEmail;
        private readonly TextBox txtParola;
        private readonly TextBox txtParolaTekrar;

        public string Email => txtEmail.Text.Trim();
        public string Parola => txtParola.Text;

        public FirmaKayitPenceresi()
            : base("Firma Hesabı Oluştur", "Lojistik firması yetkilisi için giriş hesabı açılır.", "Hesabı Oluştur")
        {
            txtAd = MetinAlani("Yetkili Adı Soyadı");
            txtEmail = MetinAlani("E-posta", "firma@ornek.com");
            txtParola = MetinAlani("Parola (en az 12 karakter)", "", parola: true);
            txtParolaTekrar = MetinAlani("Parola (tekrar)", "", parola: true);
            Dogrulama.KutuyaBagla(txtAd, Dogrulama.AdSoyad);
            Dogrulama.KutuyaBagla(txtEmail, Dogrulama.Eposta);
            Dogrulama.KutuyaBagla(txtParola, Dogrulama.Parola);
            Dogrulama.KutuyaBagla(txtParolaTekrar, s => s == txtParola.Text ? null : "Parolalar birbiriyle aynı değil.");
            Tamamla();

            BtnKaydet.Click += BtnKaydet_Click;
        }

        private async void BtnKaydet_Click(object? sender, EventArgs e)
        {
            if (!Dogrulama.HepsiGecerliMi(
                    (txtAd, Dogrulama.AdSoyad),
                    (txtEmail, Dogrulama.Eposta),
                    (txtParola, Dogrulama.Parola),
                    (txtParolaTekrar, t => t == Parola ? null : "Parolalar birbiriyle aynı değil.")))
                return;

            Kilitle(true);
            try
            {
                await ApiIstemcisi.FirmaHesabiAc(txtAd.Text.Trim(), Email, Parola);
                Tema.Bilgi("Hesabınız oluşturuldu. Şimdi giriş yapılıp firma bilgileriniz istenecek.");
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                Tema.Hata(ex);
            }
            finally
            {
                Kilitle(false);
            }
        }
    }

    // POST /api/companies: firma hesabının ilk girişinde firma bilgilerini kaydeder
    public sealed class FirmaBilgiPenceresi : KucukPencere
    {
        private readonly TextBox txtFirmaAdi;
        private readonly TextBox txtVergiNo;
        private readonly TextBox txtTelefon;
        private readonly TextBox txtAdres;
        private readonly ComboBox cmbSehir;
        private readonly NumericUpDown nudEnlem;
        private readonly NumericUpDown nudBoylam;

        public FirmaBilgiPenceresi()
            : base("Firma Bilgileri", "Araç ekleyebilmek için firmanızı bir kez kaydetmeniz gerekiyor.", "Firmayı Kaydet")
        {
            txtFirmaAdi = MetinAlani("Firma Adı");
            txtVergiNo = MetinAlani("Vergi Numarası");
            txtTelefon = MetinAlani("Telefon (isteğe bağlı)");
            txtAdres = MetinAlani("Adres (isteğe bağlı)");

            Label lblKonum = Tema.AlanBasligi("Firma Konumu", 24, SiradakiY);
            Govde.Controls.Add(lblKonum);
            Button btnHarita = Tema.Buton("Harita", Tema.IkincilButon, 88, 34);
            int sehirGen = IcerikGenislik - btnHarita.Width - 10;
            cmbSehir = Tema.SecimKutusu(24, lblKonum.Bottom + 5, sehirGen);
            Govde.Controls.Add(cmbSehir);
            btnHarita.Location = new Point(24 + sehirGen + 10, cmbSehir.Top + (cmbSehir.Height - btnHarita.Height) / 2);
            Govde.Controls.Add(btnHarita);
            int koordY = Math.Max(cmbSehir.Bottom, btnHarita.Bottom) + 10;
            int yari = (IcerikGenislik - 12) / 2;
            nudEnlem = Tema.YuvarlakSayiKutusuEkle(Govde, 24, koordY, yari, -90, 90, 4, 36);
            nudBoylam = Tema.YuvarlakSayiKutusuEkle(Govde, 24 + yari + 12, koordY, yari, -180, 180, 4, 36);
            Sehirler.SecimKutusunuBagla(cmbSehir, nudEnlem, nudBoylam, btnHarita);
            Dogrulama.KutuyaBagla(txtFirmaAdi, Dogrulama.FirmaAdi);
            Dogrulama.KutuyaBagla(txtVergiNo, Dogrulama.VergiNo);
            Dogrulama.KutuyaBagla(txtTelefon, Dogrulama.Telefon);
            Dogrulama.KutuyaBagla(txtAdres, Dogrulama.Adres);
            SiradakiY = nudEnlem.Parent!.Bottom + 14;
            Tamamla();

            BtnKaydet.Click += BtnKaydet_Click;
        }

        private static string? BosIseNull(TextBox txt) =>
            string.IsNullOrWhiteSpace(txt.Text) ? null : txt.Text.Trim();

        private async void BtnKaydet_Click(object? sender, EventArgs e)
        {
            if (!Dogrulama.HepsiGecerliMi(
                    (txtFirmaAdi, Dogrulama.FirmaAdi),
                    (txtVergiNo, Dogrulama.VergiNo),
                    (txtTelefon, Dogrulama.Telefon),
                    (txtAdres, Dogrulama.Adres)))
                return;

            string? adres = BosIseNull(txtAdres);
            if (adres == null)
            {
                string il = Sehirler.Adi((double)nudEnlem.Value, (double)nudBoylam.Value).TrimStart('≈', ' ');
                adres = cmbSehir.SelectedItem?.ToString() is string secili && secili != Sehirler.ElleGir ? secili : il;
            }

            Kilitle(true);
            try
            {
                await ApiIstemcisi.FirmaOlustur(new FirmaGirdisi
                {
                    Name = txtFirmaAdi.Text.Trim(),
                    TaxNumber = txtVergiNo.Text.Trim(),
                    Phone = BosIseNull(txtTelefon) is string tel ? Dogrulama.TelefonBicimle(tel) : null,
                    Address = adres,
                    Lat = (double)nudEnlem.Value,
                    Lon = (double)nudBoylam.Value
                });

                await ApiIstemcisi.BilgilerimiYenile();
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                Tema.Hata(ex);
            }
            finally
            {
                Kilitle(false);
            }
        }
    }

    // Araç durumu değişikliğinin nedeni (isteğe bağlı); sunucu bunu işlem kaydına (audit log) yazar
    public sealed class NedenPenceresi : KucukPencere
    {
        private readonly TextBox txtNeden;

        public string? Neden => string.IsNullOrWhiteSpace(txtNeden.Text) ? null : txtNeden.Text.Trim();

        public NedenPenceresi(string degisiklik)
            : base("Durum Değişikliği", degisiklik, "Durumu Kaydet")
        {
            txtNeden = MetinAlani("Neden (isteğe bağlı)", "ör. periyodik bakım, göreve çıktı");
            txtNeden.MaxLength = 300;
            Tamamla();
            BtnKaydet.Click += (s, e) => DialogResult = DialogResult.OK;
        }
    }
}
