using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace afad
{
    // AFAD ve firma rezervasyon ekranlarının ortak iskeleti:
    // GET /api/reservations listesi, 4'lü KPI özet şeridi, overlay tarzı detay kartı ve otomatik yenileme.
    public class RezervasyonEkrani : UygulamaFormu
    {
        protected DataGridView Liste = null!;
        protected List<Rezervasyon> Rezervasyonlar = new();
        protected Dictionary<Guid, Arac> Araclar = new();
        protected Dictionary<Guid, Talep> Talepler = new();
        protected Dictionary<Guid, string> FirmaAdlari = new();

        private readonly DataTable tablo = new();
        private Label lblSayac = null!;
        private TextBox txtArama = null!;
        private ComboBox cmbDurumFiltre = null!;
        private Label lblNo = null!;
        private Label lblArac = null!;
        private Label lblKonum = null!;
        private Label lblZaman = null!;
        private DurumRozeti rozetDurum = null!;
        private DurumRozeti rozetAracDurum = null!;
        private Label lblDurumBos = null!;
        protected Label LblDurumNotu = null!;
        private bool konumGosterilsin;
        private Button btnHaritada = null!;

        private OzetKarti kartToplam = null!;
        private OzetKarti kartBekleyen = null!;
        private OzetKarti kartOnayli = null!;
        private OzetKarti kartTamamlanan = null!;

        protected void EkraniKur(string pencereBasligi, string ustBarBasligi, Button[] ustButonlar,
                                 string tabloBasligi, Button[] islemButonlari, string bilgiNotu, bool sevkKonumuGoster)
        {
            konumGosterilsin = sevkKonumuGoster;
            TabloyuHazirla();
            Tema.FormuHazirla(this, pencereBasligi);

            // 1. ÜST BAR
            Panel pnlUstBar = Tema.UstBarOlustur(ustBarBasligi);
            Button btnCanliTakip = Tema.YumusakButon("Canlı Takip", Tema.AnaVurguYumusak, Tema.AnaVurgu, Tema.AnaVurguKenarlik, 128, 36);
            btnCanliTakip.Click += (s, e) => HaritaPenceresi.CanliTakipAc(this);
            Tema.UstBarButonlariEkle(pnlUstBar, ustButonlar.Append(btnCanliTakip).ToArray());

            // 2. SOL YÜZEN KART (DETAY KARTI VE İŞLEMLER — DİNAMİK DİKEY YERLEŞİM)
            Panel pnlSolDis = Tema.SolKartOlustur("Rezervasyon İşlemleri", "Seçili kaydın detayları ve durum akışı", out Panel pnlSol, 376);
            const int x = 16;
            const int w = 314;

            YuvarlakPanel pnlDetay = Tema.Kart(x, 8, w, 240, Tema.YuzeyIkincil);
            pnlDetay.KoseYaricapi = 10;
            int dy = 9;
            Label d1 = Tema.DetayBasligi("REZERVASYON NO", dy);
            lblNo = Tema.DetayDegeri("Seçim yapılmadı", d1.Bottom, w - 28);
            dy = lblNo.Bottom + 4;
            Label d2 = Tema.DetayBasligi("ARAÇ", dy);
            lblArac = Tema.DetayDegeri("-", d2.Bottom, w - 28);
            dy = lblArac.Bottom + 4;
            Label d3 = Tema.DetayBasligi("SEVK KONUMU", dy);
            lblKonum = Tema.DetayDegeri("-", d3.Bottom, w - 28);
            dy = lblKonum.Bottom + 4;
            Label d4 = Tema.DetayBasligi("GÖREV ZAMANI", dy);
            lblZaman = Tema.DetayDegeri("-", d4.Bottom, w - 28);
            dy = lblZaman.Bottom + 4;
            Label d5 = Tema.DetayBasligi("TALEP / ARAÇ DURUMU", dy);
            rozetDurum = new DurumRozeti { Location = new Point(14, d5.Bottom + 3), Height = 24, Visible = false };
            rozetAracDurum = new DurumRozeti { Location = new Point(14, d5.Bottom + 3), Height = 24, Visible = false };
            lblDurumBos = Tema.DetayDegeri("-", d5.Bottom + 2, w - 28);
            LblDurumNotu = new Label
            {
                Text = "",
                ForeColor = Tema.MetinSoluk,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 8.1F),
                Location = new Point(14, Math.Max(rozetDurum.Bottom, lblDurumBos.Bottom) + 5),
                Size = new Size(w - 28, 32)
            };
            pnlDetay.Controls.AddRange(new Control[] { d1, lblNo, d2, lblArac, d3, lblKonum, d4, lblZaman, d5, rozetDurum, rozetAracDurum, lblDurumBos, LblDurumNotu });
            pnlDetay.Height = LblDurumNotu.Bottom + 7;
            pnlSol.Controls.Add(pnlDetay);

            var lblIslem = Tema.BolumBasligi("Seçili Kayıt İşlemleri", x, pnlDetay.Bottom + 10);
            pnlSol.Controls.Add(lblIslem);
            btnHaritada = Tema.Buton("Konumları Haritada Göster", Tema.IkincilButon, w, 34);
            btnHaritada.Click += (s, e) => SeciliKonumlariGoster();

            int y = lblIslem.Bottom + 7;
            foreach (Button btn in islemButonlari.Append(btnHaritada))
            {
                btn.Width = w;
                btn.Height = Math.Min(btn.Height, 34);
                btn.Location = new Point(x, y);
                pnlSol.Controls.Add(btn);
                y = btn.Bottom + 6;
            }

            YuvarlakPanel pnlBilgi = Tema.Kart(x, y + 4, w, 46, Tema.AnaVurguYumusak);
            pnlBilgi.KenarlikRengi = Tema.AnaVurguKenarlik;
            pnlBilgi.KoseYaricapi = 10;
            Label lblBilgiNot = new Label
            {
                Text = bilgiNotu,
                ForeColor = Color.FromArgb(30, 64, 175),
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 8.1F),
                Location = new Point(12, 8),
                MaximumSize = new Size(w - 24, 0),
                AutoSize = true
            };
            pnlBilgi.Controls.Add(lblBilgiNot);
            pnlBilgi.Height = Math.Max(40, lblBilgiNot.Bottom + 8);
            pnlSol.Controls.Add(pnlBilgi);
            pnlSol.AutoScrollMargin = new Size(0, 10);

            // 3. SAĞ ALAN (4'LÜ KPI ŞERİDİ + YÜZEN TABLO KARTI)
            Panel pnlSag = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10, 16, 18, 10),
                BackColor = Tema.ArkaPlan
            };

            kartToplam = new OzetKarti("Toplam Kayıt", "0", "Tüm rezervasyonlar", Tema.AnaVurgu);
            kartBekleyen = new OzetKarti("Onay Bekliyor", "0", "Firma yanıtı bekleyen", Tema.Amber);
            kartOnayli = new OzetKarti("Onaylandı", "0", "Aktif görevde", Color.FromArgb(29, 78, 216));
            kartTamamlanan = new OzetKarti("Tamamlandı", "0", "Bitirilen sevkler", Tema.Basari);
            TableLayoutPanel pnlOzet = Tema.OzetSeridiOlustur(kartToplam, kartBekleyen, kartOnayli, kartTamamlanan);

            YuvarlakPanel pnlTabloKart = Tema.TabloKartiOlustur(tabloBasligi, out lblSayac, out FlowLayoutPanel sagAraclar);

            Button btnYenile = Tema.Buton("Yenile", Tema.Panel, 76, 34);
            btnYenile.Margin = new Padding(8, 0, 0, 0);
            btnYenile.Click += async (s, e) => await VerileriYenile();

            cmbDurumFiltre = new ComboBox
            {
                Width = 175,
                Font = new Font("Segoe UI", 9.2F),
                BackColor = Tema.Panel,
                ForeColor = Tema.MetinAna,
                FlatStyle = FlatStyle.Standard,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Margin = new Padding(8, 4, 0, 0)
            };
            cmbDurumFiltre.Items.AddRange(new object[]
            {
                "Tüm Durumlar", Etiketler.Beklemede, Etiketler.Onaylandi, Etiketler.Tamamlandi, Etiketler.IptalEdildi
            });
            cmbDurumFiltre.SelectedIndex = 0;
            cmbDurumFiltre.SelectedIndexChanged += (s, e) => FiltreyiUygula();

            GirdiKapsayici aramaKutu = Tema.YuvarlakMetinKutusuOlustur(0, 0, 185, out txtArama, "Plaka / No ara...", 34);
            aramaKutu.Margin = new Padding(0, 0, 0, 0);
            txtArama.TextChanged += (s, e) => FiltreyiUygula();

            sagAraclar.Controls.Add(btnYenile);
            sagAraclar.Controls.Add(cmbDurumFiltre);
            sagAraclar.Controls.Add(aramaKutu);

            Liste = Tema.Tablo();
            Liste.DataSource = tablo;
            Liste.DataBindingComplete += (s, e) =>
            {
                if (Liste.Columns.Contains("DurumKodu")) Liste.Columns["DurumKodu"]!.Visible = false;
            };
            Liste.SelectionChanged += (s, e) => SecimiGoster();
            Liste.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) SeciliKonumlariGoster(); };

            pnlTabloKart.Controls.Add(Liste);
            Liste.BringToFront();

            DurumEtiketi = Tema.DurumCubugu();

            pnlSag.Controls.Add(pnlTabloKart);
            pnlSag.Controls.Add(pnlOzet);
            pnlSag.Controls.Add(DurumEtiketi);

            Controls.Add(pnlSag);
            Controls.Add(pnlSolDis);
            Controls.Add(pnlUstBar);

            SecimiGoster();
            VeriYukleyiciAyarla(Yukle, otomatikYenilemeSaniyesi: 10);
        }

        private void TabloyuHazirla()
        {
            tablo.Columns.Add("Id", typeof(Guid));
            tablo.Columns.Add("DurumKodu", typeof(string));
            tablo.Columns.Add("Rezervasyon No", typeof(string));
            tablo.Columns.Add("Plaka", typeof(string));
            tablo.Columns.Add("Araç Türü", typeof(string));
            if (konumGosterilsin) tablo.Columns.Add("Firma", typeof(string));
            tablo.Columns.Add("Sevk Konumu", typeof(string));
            tablo.Columns.Add("Başlangıç", typeof(string));
            tablo.Columns.Add("Bitiş", typeof(string));
            tablo.Columns.Add("Araç Durumu", typeof(string));
            tablo.Columns.Add("Durum", typeof(string));
        }

        private async Task Yukle()
        {
            var rezervasyonGorevi = ApiIstemcisi.RezervasyonlariGetir();
            var aracGorevi = ApiIstemcisi.AraclariGetir();
            var talepGorevi = konumGosterilsin ? ApiIstemcisi.TalepleriGetir() : Task.FromResult(new List<Talep>());
            var firmaGorevi = konumGosterilsin ? ApiIstemcisi.FirmalariGetir() : Task.FromResult(new List<Firma>());
            await Task.WhenAll(rezervasyonGorevi, aracGorevi, talepGorevi, firmaGorevi);

            Rezervasyonlar = rezervasyonGorevi.Result;
            Araclar = aracGorevi.Result.ToDictionary(a => a.Id);
            Talepler = talepGorevi.Result.ToDictionary(t => t.Id);
            FirmaAdlari = firmaGorevi.Result.ToDictionary(f => f.Id, f => f.Name);

            Guid? seciliId = TabloSecimi.SeciliId(Liste);

            tablo.Rows.Clear();
            foreach (Rezervasyon r in Rezervasyonlar)
            {
                Araclar.TryGetValue(r.VehicleId, out Arac? arac);
                DataRow satir = tablo.NewRow();
                satir["Id"] = r.Id;
                satir["DurumKodu"] = r.Status;
                satir["Rezervasyon No"] = Etiketler.KisaNo(r.Id);
                satir["Plaka"] = arac?.Plate ?? "-";
                satir["Araç Türü"] = arac != null ? Etiketler.AracTuru(arac.Type) : "-";
                if (konumGosterilsin)
                    satir["Firma"] = FirmaAdlari.TryGetValue(r.CompanyId, out string? firma) ? firma : "-";
                satir["Sevk Konumu"] = SevkKoordinati(r) is (double enlem, double boylam) ? Sehirler.Adi(enlem, boylam) : "-";
                satir["Başlangıç"] = Etiketler.Zaman(r.StartAt);
                satir["Bitiş"] = Etiketler.Zaman(r.EndAt);
                satir["Araç Durumu"] = arac != null ? Etiketler.AracDurumu(arac.Status) : "-";
                satir["Durum"] = Etiketler.RezervasyonDurumu(r.Status);
                tablo.Rows.Add(satir);
            }

            int bekleyen = Rezervasyonlar.Count(r => r.Status == "PENDING");
            int onayli = Rezervasyonlar.Count(r => r.Status == "CONFIRMED");
            int tamamlanan = Rezervasyonlar.Count(r => r.Status == "COMPLETED");

            kartToplam.Guncelle(Rezervasyonlar.Count.ToString(), "Toplam kayıt");
            kartBekleyen.Guncelle(bekleyen.ToString(), "Yanıt bekleyen");
            kartOnayli.Guncelle(onayli.ToString(), "Aktif sevk");
            kartTamamlanan.Guncelle(tamamlanan.ToString(), "Başarıyla biten");

            lblSayac.Text = $"({Rezervasyonlar.Count} kayıt)";

            FiltreyiUygula();
            TabloSecimi.Sec(Liste, seciliId);
            SecimiGoster();
        }

        private void FiltreyiUygula()
        {
            var kosullar = new List<string>();

            string aranan = txtArama.Text.Trim().Replace("'", "''").Replace("[", "[[]").Replace("%", "[%]").Replace("*", "[*]");
            if (!string.IsNullOrEmpty(aranan))
                kosullar.Add($"([Plaka] LIKE '%{aranan}%' OR [Rezervasyon No] LIKE '%{aranan}%' OR [Sevk Konumu] LIKE '%{aranan}%'" +
                             (konumGosterilsin ? $" OR [Firma] LIKE '%{aranan}%'" : "") + ")");

            if (cmbDurumFiltre.SelectedIndex > 0)
                kosullar.Add($"[Durum] = '{cmbDurumFiltre.SelectedItem}'");

            Guid? seciliId = TabloSecimi.SeciliId(Liste);
            tablo.DefaultView.RowFilter = string.Join(" AND ", kosullar);
            TabloSecimi.Sec(Liste, seciliId);
        }

        protected Rezervasyon? SeciliRezervasyon()
        {
            Guid? id = TabloSecimi.SeciliId(Liste);
            return id == null ? null : Rezervasyonlar.FirstOrDefault(r => r.Id == id);
        }

        protected Arac? SeciliArac(Rezervasyon? r) =>
            r != null && Araclar.TryGetValue(r.VehicleId, out Arac? a) ? a : null;

        protected void SecimiGoster()
        {
            Rezervasyon? r = SeciliRezervasyon();
            Arac? arac = SeciliArac(r);
            if (r != null)
            {
                lblNo.Text = Etiketler.KisaNo(r.Id);
                string firma = FirmaAdlari.TryGetValue(r.CompanyId, out string? ad) ? " · " + ad : "";
                lblArac.Text = arac != null
                    ? $"{Etiketler.AracTuru(arac.Type)} · {Etiketler.AracAdi(arac)}{firma}"
                    : "-";
                lblKonum.Text = SevkKoordinati(r) is (double enlem, double boylam)
                    ? $"{Sehirler.Adi(enlem, boylam)}  ({HaritaPenceresi.KoordinatMetni(enlem, boylam)})"
                    : (konumGosterilsin ? "-" : "Sunucu konum göndermedi");
                lblZaman.Text = $"{Etiketler.Zaman(r.StartAt)} - {r.EndAt.ToLocalTime():HH:mm dd.MM}";

                string durumAd = Etiketler.RezervasyonDurumu(r.Status);
                var (zemin, yazi, kenar, nokta) = Etiketler.DurumRozetStili(durumAd);
                rozetDurum.StilAyarla(durumAd, zemin, yazi, kenar, nokta);
                rozetDurum.Visible = true;
                lblDurumBos.Visible = false;

                if (arac != null)
                {
                    string aracDurumAd = Etiketler.AracDurumu(arac.Status);
                    var (az, ay, ak, an) = Etiketler.DurumRozetStili(aracDurumAd);
                    rozetAracDurum.StilAyarla(aracDurumAd, az, ay, ak, an);
                    rozetAracDurum.Location = new Point(rozetDurum.Right + 6, rozetDurum.Top);
                    rozetAracDurum.Visible = true;
                }
                else
                {
                    rozetAracDurum.Visible = false;
                }
            }
            else
            {
                lblNo.Text = "Seçim yapılmadı";
                lblArac.Text = "-";
                lblKonum.Text = "-";
                lblZaman.Text = "-";
                rozetDurum.Visible = false;
                rozetAracDurum.Visible = false;
                lblDurumBos.Visible = true;
                LblDurumNotu.Text = "";
            }

            Tema.ButonDurumu(btnHaritada, r != null && (AracinKonumu(r) != null || SevkKoordinati(r) != null));
            ButonlariGuncelle(r);
        }

        private (double Enlem, double Boylam)? SevkKoordinati(Rezervasyon r)
        {
            if (r.PickUpLat is double enlem && r.PickUpLon is double boylam) return (enlem, boylam);
            return Talepler.TryGetValue(r.RequestId, out Talep? t) ? (t.PickUpLat, t.PickUpLon) : null;
        }

        private HaritaNoktasi? AracinKonumu(Rezervasyon r) =>
            Araclar.TryGetValue(r.VehicleId, out Arac? a) ? HaritaNoktasi.AracNoktasi(a) : null;

        private void SeciliKonumlariGoster()
        {
            if (SeciliRezervasyon() is not Rezervasyon r) return;
            HaritaNoktasi? sevk = SevkKoordinati(r) is (double enlem, double boylam)
                ? HaritaNoktasi.SevkNoktasi(enlem, boylam)
                : null;
            string bilgi = $"Rezervasyon {Etiketler.KisaNo(r.Id)}  ·  {Etiketler.Zaman(r.StartAt)}" +
                           (sevk == null ? "  ·  sevk konumu sunucudan gelmedi" : "");
            HaritaPenceresi.Goster(this, "Rezervasyon Konumları", bilgi, AracinKonumu(r), sevk);
        }

        protected virtual void ButonlariGuncelle(Rezervasyon? secili) { }

        protected async Task RezervasyonIslemiYap(Button buton, string soru, Func<Guid, Task<Rezervasyon>> islem, string basariMesaji)
        {
            Rezervasyon? r = SeciliRezervasyon();
            if (r == null)
            {
                Tema.Uyari("Lütfen listeden işlem yapılacak rezervasyonu seçiniz.");
                return;
            }

            if (MessageBox.Show(soru, "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            bool basarili = await IslemYap(buton, () => islem(r.Id));
            if (basarili) Tema.Bilgi(basariMesaji);

            await VerileriYenile();
            SecimiGoster();
        }
    }
}
