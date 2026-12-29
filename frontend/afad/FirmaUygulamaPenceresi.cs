using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace afad
{
    // Firma araç paneli: firmanın araç filosunu listeler, yeni araç ekler ve seçili aracın durumunu değiştirir.
    // Backend stok adedi değil, plakalı tekil araç tutar (POST, GET ve PUT /api/vehicles).
    public partial class FirmaUygulamaPenceresi : UygulamaFormu
    {
        private TextBox txtPlaka = null!;
        private TextBox txtMarka = null!;
        private TextBox txtModel = null!;
        private TextBox txtYil = null!;
        private TextBox txtKapasite = null!;
        private ComboBox cmbSehir = null!;
        private NumericUpDown nudEnlem = null!;
        private NumericUpDown nudBoylam = null!;
        private ComboBox cmbDurum = null!;
        private TextBox txtStokArama = null!;
        private Label lblStokOzet = null!;
        private Label lblSeciliArac = null!;
        private ComboBox cmbYeniDurum = null!;
        private Button btnDurumKaydet = null!;
        private Button btnHaritadaGor = null!;
        private Button btnKonumGuncelle = null!;
        private Label lblKonumBilgi = null!;
        private Guid? sonSeciliAracId;
        private string? sonSeciliAracDurumu;
        // Seçili aracın mevcut durumundan geçebileceği durumlar (açılır listedeki sırayla)
        private (string Kod, string Ad)[] gecilebilecekDurumlar = Array.Empty<(string, string)>();

        private List<Arac> araclar = new();
        private readonly DataTable aracTablosu = new();

        public FirmaUygulamaPenceresi()
        {
            InitializeComponent();

            aracTablosu.Columns.Add("Id", typeof(Guid));
            aracTablosu.Columns.Add("Plaka", typeof(string));
            aracTablosu.Columns.Add("Araç Türü", typeof(string));
            aracTablosu.Columns.Add("Marka / Model", typeof(string));
            aracTablosu.Columns.Add("Yıl", typeof(string));
            aracTablosu.Columns.Add("Kapasite (kişi)", typeof(string));
            aracTablosu.Columns.Add("Konum", typeof(string));
            aracTablosu.Columns.Add("Durum", typeof(string));

            SadeArayuzuOlustur();
            VeriYukleyiciAyarla(AraclariYukle, otomatikYenilemeSaniyesi: 30);
        }

        private void SadeArayuzuOlustur()
        {
            Tema.FormuHazirla(this, "Firma - Araç Filosu Yönetimi");

            // =========================================================
            // 1. ÜST BAR
            // =========================================================
            string ad = ApiIstemcisi.AktifKullanici?.Name ?? "Firma";
            Panel pnlUstBar = Tema.UstBarOlustur($"FİRMA | {ad}");

            btnFirmaCikis = Tema.Buton("Çıkış Yap", Tema.Tehlike, 120, 36);
            btnFirmaCikis.Click += btnFirmaCikis_Click;

            btnFirmaRezervasyonAc = Tema.Buton("Gelen Talepler", Tema.AnaVurgu, 165, 36);
            btnFirmaRezervasyonAc.Click += btnFirmaRezervasyonAc_Click;

            Button btnCanliTakip = Tema.Buton("Canlı Takip", Tema.IkincilButon, 130, 36);
            btnCanliTakip.Click += (s, e) => HaritaPenceresi.CanliTakipAc(this);
            Button btnCanliSimulasyon = Tema.Buton("Canlı Simülasyon", Tema.IkincilButon, 150, 36);
            btnCanliSimulasyon.Click += (s, e) => HaritaPenceresi.CanliTakipAc(this, simulasyon: true);

            Tema.UstBarButonlariEkle(pnlUstBar, btnFirmaCikis, btnFirmaRezervasyonAc, btnCanliTakip, btnCanliSimulasyon);

            // =========================================================
            // 2. SOL PANEL (ARAÇ EKLEME FORMU)
            // =========================================================
            Panel pnlSol = Tema.SolPanelOlustur("Filoya Araç Ekle");

            pnlSol.Controls.Add(Tema.AlanBasligi("Plaka", 20, 58));
            txtPlaka = Tema.MetinKutusu(20, 80, 278, "06 ABC 123");
            Dogrulama.KutuyaBagla(txtPlaka, Dogrulama.Plaka);
            // Kutudan çıkınca plaka standart biçime getirilir: "06abc123" -> "06 ABC 123"
            txtPlaka.Leave += (s, e) => { if (Dogrulama.Plaka(txtPlaka.Text) == null) txtPlaka.Text = Dogrulama.PlakaBicimle(txtPlaka.Text); };
            pnlSol.Controls.Add(txtPlaka);

            pnlSol.Controls.Add(Tema.AlanBasligi("Araç Türü", 20, 118));
            cmbFirmaAracTuru = Tema.SecimKutusu(20, 140, 278);
            foreach (var tur in Etiketler.AracTurleri) cmbFirmaAracTuru.Items.Add(tur.Ad);
            cmbFirmaAracTuru.SelectedIndex = 0;
            pnlSol.Controls.Add(cmbFirmaAracTuru);

            pnlSol.Controls.Add(Tema.AlanBasligi("Marka", 20, 178));
            pnlSol.Controls.Add(Tema.AlanBasligi("Model", 165, 178));
            txtMarka = Tema.MetinKutusu(20, 200, 133, "isteğe bağlı");
            txtModel = Tema.MetinKutusu(165, 200, 133, "isteğe bağlı");
            Dogrulama.KutuyaBagla(txtMarka, Dogrulama.MarkaModel);
            Dogrulama.KutuyaBagla(txtModel, Dogrulama.MarkaModel);
            pnlSol.Controls.Add(txtMarka);
            pnlSol.Controls.Add(txtModel);

            pnlSol.Controls.Add(Tema.AlanBasligi("Model Yılı", 20, 238));
            pnlSol.Controls.Add(Tema.AlanBasligi("Kapasite (kişi)", 165, 238));
            txtYil = Tema.MetinKutusu(20, 260, 133, "isteğe bağlı");
            txtKapasite = Tema.MetinKutusu(165, 260, 133, "isteğe bağlı");
            pnlSol.Controls.Add(txtYil);
            pnlSol.Controls.Add(txtKapasite);

            pnlSol.Controls.Add(Tema.AlanBasligi("Aracın Bulunduğu Konum", 20, 298));
            cmbSehir = Tema.SecimKutusu(20, 320, 190);
            Button btnHarita = Tema.Buton("Harita", Tema.IkincilButon, 80, 30);
            btnHarita.Location = new Point(218, 319);
            pnlSol.Controls.Add(btnHarita);
            nudEnlem = Tema.SayiKutusu(20, 358, 133, -90, 90, 4);
            nudBoylam = Tema.SayiKutusu(165, 358, 133, -180, 180, 4);
            pnlSol.Controls.Add(cmbSehir);
            pnlSol.Controls.Add(nudEnlem);
            pnlSol.Controls.Add(nudBoylam);
            Sehirler.SecimKutusunuBagla(cmbSehir, nudEnlem, nudBoylam, btnHarita);

            pnlSol.Controls.Add(Tema.AlanBasligi("Durum", 20, 398));
            cmbDurum = Tema.SecimKutusu(20, 420, 278);
            foreach (var d in Etiketler.AracDurumlariSecilebilir) cmbDurum.Items.Add(d.Ad);
            cmbDurum.SelectedIndex = 0;
            pnlSol.Controls.Add(cmbDurum);

            btnAracKaydet = Tema.Buton("Aracı Filoya Ekle", Tema.Basari, 278, 42);
            btnAracKaydet.Location = new Point(20, 466);
            btnAracKaydet.Click += btnAracKaydet_Click;
            pnlSol.Controls.Add(btnAracKaydet);

            // =========================================================
            // 3. SAĞ PANEL (ARAÇ LİSTESİ)
            // =========================================================
            Panel pnlSag = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(24, 18, 24, 8),
                BackColor = Tema.ArkaPlan
            };

            Panel pnlTabloUst = Tema.TabloUstBar("Araç Filom", out lblStokOzet);

            txtStokArama = new TextBox
            {
                Width = 200,
                Font = new Font("Segoe UI", 9.5F),
                BackColor = Tema.Panel,
                ForeColor = Tema.MetinAna,
                BorderStyle = BorderStyle.FixedSingle,
                PlaceholderText = "Plaka / Marka ara...",
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(pnlTabloUst.Width - 200, 8)
            };
            txtStokArama.TextChanged += (s, e) => ListeyiFiltrele();
            pnlTabloUst.Controls.Add(txtStokArama);

            dgvFirmaStok = Tema.Tablo();
            dgvFirmaStok.DataSource = aracTablosu;
            dgvFirmaStok.SelectionChanged += (s, e) => SecimiGoster();
            // Satıra çift tıklayınca aracın konumu haritada açılır; Konum hücresinin üstünde koordinat görünür
            dgvFirmaStok.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) SeciliAraciHaritadaGoster(); };
            dgvFirmaStok.CellToolTipTextNeeded += (s, e) =>
                e.ToolTipText = KonumIpucu(dgvFirmaStok, araclar, e.RowIndex, e.ColumnIndex) ?? e.ToolTipText;

            // Tablonun altında: seçili aracın durumunu değiştirme şeridi
            Panel pnlDurumDegistir = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 94,
                BackColor = Tema.Panel,
                Padding = new Padding(0, 6, 0, 0)
            };
            lblSeciliArac = new Label
            {
                Text = "Durumunu değiştirmek için listeden araç seçiniz",
                ForeColor = Tema.MetinSoluk,
                Font = new Font("Segoe UI", 9.5F),
                Location = new Point(12, 17),
                Size = new Size(320, 20),
                AutoEllipsis = true
            };
            pnlDurumDegistir.Controls.Add(lblSeciliArac);

            // İkinci satır: aracın son konumu, haritada gösterme ve konumu güncelleme
            lblKonumBilgi = new Label
            {
                Text = "",
                ForeColor = Tema.MetinSoluk,
                Font = new Font("Segoe UI", 9F),
                Location = new Point(12, 59),
                Size = new Size(320, 20),
                AutoEllipsis = true
            };
            pnlDurumDegistir.Controls.Add(lblKonumBilgi);
            btnHaritadaGor = Tema.Buton("Haritada Gör", Tema.IkincilButon, 110, 34);
            btnHaritadaGor.Location = new Point(342, 51);
            btnHaritadaGor.Click += (s, e) => SeciliAraciHaritadaGoster();
            pnlDurumDegistir.Controls.Add(btnHaritadaGor);
            btnKonumGuncelle = Tema.Buton("Konumu Güncelle", Tema.IkincilButon, 150, 34);
            btnKonumGuncelle.Location = new Point(462, 51);
            btnKonumGuncelle.Click += BtnKonumGuncelle_Click;
            pnlDurumDegistir.Controls.Add(btnKonumGuncelle);
            // "Yeni durum:" yazısı ile kutu arasında yüksek DPI'da da çakışmayacak kadar boşluk bırakılır
            pnlDurumDegistir.Controls.Add(Tema.AlanBasligi("Yeni durum:", 342, 17));
            cmbYeniDurum = Tema.SecimKutusu(440, 13, 130);
            pnlDurumDegistir.Controls.Add(cmbYeniDurum);
            btnDurumKaydet = Tema.Buton("Durumu Kaydet", Tema.AnaVurgu, 140, 34);
            btnDurumKaydet.Location = new Point(580, 9);
            btnDurumKaydet.Click += BtnDurumKaydet_Click;
            pnlDurumDegistir.Controls.Add(btnDurumKaydet);

            DurumEtiketi = Tema.DurumCubugu();

            // Dock sırası: son eklenen en dışa yerleşir (durum çubuğu en altta, değiştirme şeridi onun üstünde)
            pnlSag.Controls.Add(dgvFirmaStok);
            pnlSag.Controls.Add(pnlTabloUst);
            pnlSag.Controls.Add(pnlDurumDegistir);
            pnlSag.Controls.Add(DurumEtiketi);

            SecimiGoster();

            Controls.Add(pnlSag);
            Controls.Add(pnlSol);
            Controls.Add(pnlUstBar);
        }

        // GET /api/vehicles: firma hesabına yalnızca kendi araçları döner
        private async Task AraclariYukle()
        {
            araclar = await ApiIstemcisi.AraclariGetir();
            Guid? seciliId = TabloSecimi.SeciliId(dgvFirmaStok);

            aracTablosu.Rows.Clear();
            foreach (Arac a in araclar)
            {
                string marka = string.Join(" ", new[] { a.Brand, a.Model }).Trim();
                aracTablosu.Rows.Add(
                    a.Id,
                    a.Plate,
                    Etiketler.AracTuru(a.Type),
                    string.IsNullOrEmpty(marka) ? "-" : marka,
                    a.Year?.ToString() ?? "-",
                    a.Passengers?.ToString() ?? "-",
                    Sehirler.Adi(a.Lat, a.Lon),
                    Etiketler.AracDurumu(a.Status));
            }

            int musait = araclar.Count(a => a.Status == "AVAILABLE");
            lblStokOzet.Text = $"({araclar.Count} araç · {musait} müsait)";

            ListeyiFiltrele();
            TabloSecimi.Sec(dgvFirmaStok, seciliId);
            SecimiGoster();
        }

        private Arac? SeciliArac()
        {
            Guid? id = TabloSecimi.SeciliId(dgvFirmaStok);
            return id == null ? null : araclar.FirstOrDefault(a => a.Id == id);
        }

        private void SecimiGoster()
        {
            Arac? arac = SeciliArac();
            Tema.ButonDurumu(btnHaritadaGor, arac?.Lat != null && arac.Lon != null);
            Tema.ButonDurumu(btnKonumGuncelle, arac != null);
            lblKonumBilgi.Text = arac?.Lat is double enlem && arac.Lon is double boylam
                ? $"Konum: {Sehirler.Adi(enlem, boylam)} ({HaritaPenceresi.KoordinatMetni(enlem, boylam)})" +
                  (arac.LocationUpdatedAt is DateTimeOffset z ? $" · {Etiketler.Zaman(z)}" : "")
                : arac != null ? "Konum kayıtlı değil" : "";

            if (arac == null)
            {
                lblSeciliArac.Text = "Durumunu değiştirmek için listeden araç seçiniz";
                lblSeciliArac.ForeColor = Tema.MetinSoluk;
                cmbYeniDurum.Items.Clear();
                cmbYeniDurum.Enabled = false;
                Tema.ButonDurumu(btnDurumKaydet, false);
                gecilebilecekDurumlar = Array.Empty<(string, string)>();
                sonSeciliAracId = null;
                sonSeciliAracDurumu = null;
                return;
            }

            lblSeciliArac.Text = $"{Etiketler.AracAdi(arac)} · {Etiketler.AracDurumu(arac.Status)}";
            lblSeciliArac.ForeColor = Tema.MetinAna;

            // Liste yalnızca başka araç seçilince ya da aracın durumu değişince yeniden kurulur;
            // otomatik yenileme kullanıcının seçmekte olduğu yeni durumu ezmez
            if (sonSeciliAracId != arac.Id || sonSeciliAracDurumu != arac.Status)
            {
                gecilebilecekDurumlar = Etiketler.GecilebilecekDurumlar(arac.Status);
                cmbYeniDurum.Items.Clear();
                foreach (var d in gecilebilecekDurumlar) cmbYeniDurum.Items.Add(d.Ad);
                if (cmbYeniDurum.Items.Count > 0) cmbYeniDurum.SelectedIndex = 0;
                sonSeciliAracId = arac.Id;
                sonSeciliAracDurumu = arac.Status;
            }
            cmbYeniDurum.Enabled = gecilebilecekDurumlar.Length > 0;
            Tema.ButonDurumu(btnDurumKaydet, gecilebilecekDurumlar.Length > 0);
        }

        private void SeciliAraciHaritadaGoster()
        {
            if (SeciliArac() is not Arac arac) return;
            string bilgi = arac.Lat is double enlem && arac.Lon is double boylam
                ? $"{Etiketler.AracAdi(arac)}  ·  {Sehirler.Adi(enlem, boylam)}  ({HaritaPenceresi.KoordinatMetni(enlem, boylam)})"
                : Etiketler.AracAdi(arac);
            HaritaPenceresi.Goster(this, "Araç Konumu", bilgi, HaritaNoktasi.AracNoktasi(arac));
        }

        // Haritadan yeni konum seçilir ve PATCH /api/vehicles/{id}/location ile gönderilir;
        // canlı takip ekranı aracı yeni konumunda gösterir
        private async void BtnKonumGuncelle_Click(object? sender, EventArgs e)
        {
            if (SeciliArac() is not Arac arac) return;
            using var harita = new HaritaPenceresi(arac.Lat ?? 39.0, arac.Lon ?? 35.0);
            if (harita.ShowDialog(this) != DialogResult.OK || harita.SeciliEnlem is not double enlem
                || harita.SeciliBoylam is not double boylam)
                return;

            enlem = Math.Round(enlem, 6);
            boylam = Math.Round(boylam, 6);
            bool basarili = await IslemYap(btnKonumGuncelle, () => ApiIstemcisi.AracKonumunuGuncelle(arac.Id, enlem, boylam));
            if (basarili)
                Tema.Bilgi($"{arac.Plate} plakalı aracın konumu {harita.SeciliIl ?? Sehirler.Adi(enlem, boylam)} olarak güncellendi.");
            await VerileriYenile();
        }

        // Konum sütununun üstüne gelince aracın tam koordinatını gösterir
        internal static string? KonumIpucu(DataGridView dgv, List<Arac> araclar, int satir, int sutun)
        {
            if (satir < 0 || sutun < 0 || dgv.Columns[sutun].Name != "Konum") return null;
            if (dgv.Rows[satir].Cells["Id"].Value is not Guid id) return null;
            Arac? a = araclar.FirstOrDefault(x => x.Id == id);
            return a?.Lat is double enlem && a.Lon is double boylam
                ? $"{HaritaPenceresi.KoordinatMetni(enlem, boylam)}\nÇift tıklayarak haritada görebilirsiniz."
                : null;
        }

        // PATCH /api/vehicles/{id}/status: sunucu geçiş kuralına uymayan değişikliği reddeder (409)
        private async void BtnDurumKaydet_Click(object? sender, EventArgs e)
        {
            Arac? arac = SeciliArac();
            if (arac == null || cmbYeniDurum.SelectedIndex < 0 || cmbYeniDurum.SelectedIndex >= gecilebilecekDurumlar.Length)
            {
                Tema.Uyari("Lütfen bir araç ve yeni durumunu seçiniz.");
                return;
            }

            var yeni = gecilebilecekDurumlar[cmbYeniDurum.SelectedIndex];
            using var nedenPenceresi = new NedenPenceresi(
                $"{arac.Plate}: {Etiketler.AracDurumu(arac.Status)} → {yeni.Ad}");
            if (nedenPenceresi.ShowDialog(this) != DialogResult.OK) return;

            bool basarili = await IslemYap(btnDurumKaydet,
                () => ApiIstemcisi.AracDurumunuDegistir(arac, yeni.Kod, nedenPenceresi.Neden));
            if (basarili)
                Tema.Bilgi($"{arac.Plate} plakalı aracın durumu “{yeni.Ad}” olarak güncellendi.");

            sonSeciliAracId = null;
            await VerileriYenile();
        }

        private void ListeyiFiltrele()
        {
            string aranan = txtStokArama.Text.Trim().Replace("'", "''").Replace("[", "[[]").Replace("%", "[%]").Replace("*", "[*]");
            aracTablosu.DefaultView.RowFilter = string.IsNullOrEmpty(aranan)
                ? ""
                : $"[Plaka] LIKE '%{aranan}%' OR [Marka / Model] LIKE '%{aranan}%' OR [Araç Türü] LIKE '%{aranan}%'";
        }

        private static bool SayiOku(TextBox txt, string alanAdi, int min, int max, out int? deger)
        {
            deger = null;
            string metin = txt.Text.Trim();
            if (metin.Length == 0) return true;

            if (int.TryParse(metin, out int sayi) && sayi >= min && sayi <= max)
            {
                deger = sayi;
                return true;
            }

            Tema.Uyari($"{alanAdi} {min} ile {max} arasında bir sayı olmalıdır (boş bırakılabilir).");
            txt.Focus();
            return false;
        }

        private static string? BosIseNull(TextBox txt) =>
            string.IsNullOrWhiteSpace(txt.Text) ? null : txt.Text.Trim();

        private void FirmaUygulamaPenceresi_Load(object? sender, EventArgs e) { }

        private async void btnAracKaydet_Click(object? sender, EventArgs e)
        {
            Guid? firmaId = ApiIstemcisi.AktifKullanici?.CompanyId;
            if (firmaId == null)
            {
                Tema.Uyari("Firma bilgisi bulunamadı. Lütfen çıkış yapıp tekrar giriş yapınız.");
                return;
            }

            if (!Dogrulama.HepsiGecerliMi(
                    (txtPlaka, Dogrulama.Plaka),
                    (txtMarka, Dogrulama.MarkaModel),
                    (txtModel, Dogrulama.MarkaModel)))
                return;
            string plaka = Dogrulama.PlakaBicimle(txtPlaka.Text);

            if (!SayiOku(txtYil, "Model yılı", 1950, DateTime.Now.Year + 1, out int? yil)) return;
            if (!SayiOku(txtKapasite, "Kapasite", 0, 1000, out int? kapasite)) return;

            var girdi = new AracGirdisi
            {
                CompanyId = firmaId.Value,
                Plate = plaka,
                Type = Etiketler.AracTurleri[cmbFirmaAracTuru.SelectedIndex].Kod,
                Brand = BosIseNull(txtMarka),
                Model = BosIseNull(txtModel),
                Year = yil,
                Passengers = kapasite,
                Lat = (double)nudEnlem.Value,
                Lon = (double)nudBoylam.Value,
                Status = Etiketler.AracDurumlariSecilebilir[cmbDurum.SelectedIndex].Kod
            };

            bool basarili = await IslemYap(btnAracKaydet, () => ApiIstemcisi.AracEkle(girdi));
            if (!basarili) return;

            Tema.Bilgi($"{plaka.ToUpperInvariant()} plakalı {Etiketler.AracTuru(girdi.Type).ToLower()} filoya eklendi.");
            txtPlaka.Clear();
            txtMarka.Clear();
            txtModel.Clear();
            txtYil.Clear();
            txtKapasite.Clear();
            await VerileriYenile();
        }

        private void btnFirmaRezervasyonAc_Click(object? sender, EventArgs e)
        {
            Gec(new FirmaRezervasyonPenceresi());
        }

        private void btnFirmaCikis_Click(object? sender, EventArgs e)
        {
            GirisEkraninaDon();
        }
    }
}
