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
        private DurumRozeti rozetSeciliArac = null!;
        private ComboBox cmbYeniDurum = null!;
        private Button btnDurumKaydet = null!;
        private Button btnHaritadaGor = null!;
        private Button btnKonumGuncelle = null!;
        private Label lblKonumBilgi = null!;

        private OzetKarti kartToplam = null!;
        private OzetKarti kartMusait = null!;
        private OzetKarti kartGorevde = null!;
        private OzetKarti kartBakimda = null!;

        private Guid? sonSeciliAracId;
        private string? sonSeciliAracDurumu;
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

            btnFirmaCikis = Tema.YumusakButon("Çıkış Yap", Tema.TehlikeYumusak, Tema.Tehlike, Tema.TehlikeKenarlik, 108, 36);
            btnFirmaCikis.Click += btnFirmaCikis_Click;

            btnFirmaRezervasyonAc = Tema.Buton("Gelen Talepler", Tema.AnaVurgu, 148, 36);
            btnFirmaRezervasyonAc.Click += btnFirmaRezervasyonAc_Click;

            Button btnCanliTakip = Tema.YumusakButon("Canlı Takip", Tema.AnaVurguYumusak, Tema.AnaVurgu, Tema.AnaVurguKenarlik, 128, 36);
            btnCanliTakip.Click += (s, e) => HaritaPenceresi.CanliTakipAc(this);

            Tema.UstBarButonlariEkle(pnlUstBar, btnFirmaCikis, btnFirmaRezervasyonAc, btnCanliTakip);

            // =========================================================
            // 2. SOL YÜZEN KART (DİNAMİK DİKEY YERLEŞİM — DPI GÜVENLİ)
            // =========================================================
            Panel pnlSolDis = Tema.SolKartOlustur("Filoya Araç Ekle", "Yeni araç bilgilerini girip filoya kaydedin", out Panel pnlSol, 376);
            const int x = 16;
            const int w = 314;
            const int yarim = 152;
            const int sagX = x + yarim + 10;
            int y = 10;

            var lblBolum = Tema.BolumBasligi("Araç Kimliği", x, y);
            pnlSol.Controls.Add(lblBolum);
            y = lblBolum.Bottom + 8;

            var l1 = Tema.AlanBasligi("Plaka", x, y);
            pnlSol.Controls.Add(l1);
            txtPlaka = Tema.YuvarlakMetinKutusuEkle(pnlSol, x, l1.Bottom + 3, w, "06 ABC 123", 34);
            Dogrulama.KutuyaBagla(txtPlaka, Dogrulama.Plaka);
            txtPlaka.Leave += (s, e) => { if (Dogrulama.Plaka(txtPlaka.Text) == null) txtPlaka.Text = Dogrulama.PlakaBicimle(txtPlaka.Text); };
            y = txtPlaka.Parent!.Bottom + 8;

            var l2 = Tema.AlanBasligi("Araç Türü", x, y);
            pnlSol.Controls.Add(l2);
            cmbFirmaAracTuru = Tema.SecimKutusu(x, l2.Bottom + 3, w);
            cmbFirmaAracTuru.Items.Add("Tümü");
            foreach (var tur in Etiketler.AracTurleri) cmbFirmaAracTuru.Items.Add(tur.Ad);
            cmbFirmaAracTuru.SelectedIndex = 0;
            cmbFirmaAracTuru.SelectedIndexChanged += (s, e) => ListeyiFiltrele();
            pnlSol.Controls.Add(cmbFirmaAracTuru);
            y = cmbFirmaAracTuru.Bottom + 8;

            var l3a = Tema.AlanBasligi("Marka", x, y);
            var l3b = Tema.AlanBasligi("Model", sagX, y);
            pnlSol.Controls.Add(l3a);
            pnlSol.Controls.Add(l3b);
            txtMarka = Tema.YuvarlakMetinKutusuEkle(pnlSol, x, l3a.Bottom + 3, yarim, "isteğe bağlı", 34);
            txtModel = Tema.YuvarlakMetinKutusuEkle(pnlSol, sagX, l3a.Bottom + 3, yarim, "isteğe bağlı", 34);
            Dogrulama.KutuyaBagla(txtMarka, Dogrulama.MarkaModel);
            Dogrulama.KutuyaBagla(txtModel, Dogrulama.MarkaModel);
            y = txtMarka.Parent!.Bottom + 8;

            var l4a = Tema.AlanBasligi("Model Yılı", x, y);
            var l4b = Tema.AlanBasligi("Kapasite (kişi)", sagX, y);
            pnlSol.Controls.Add(l4a);
            pnlSol.Controls.Add(l4b);
            txtYil = Tema.YuvarlakMetinKutusuEkle(pnlSol, x, l4a.Bottom + 3, yarim, "isteğe bağlı", 34);
            txtKapasite = Tema.YuvarlakMetinKutusuEkle(pnlSol, sagX, l4a.Bottom + 3, yarim, "isteğe bağlı", 34);
            y = txtYil.Parent!.Bottom + 8;

            var l5 = Tema.AlanBasligi("Aracın Bulunduğu Konum", x, y);
            pnlSol.Controls.Add(l5);
            int sehirY = l5.Bottom + 3;
            Button btnHarita = Tema.Buton("Harita", Tema.IkincilButon, 80, 28);
            cmbSehir = Tema.SecimKutusu(x, sehirY + Math.Max(0, (btnHarita.Height - 25) / 2), w - btnHarita.Width - 8);
            btnHarita.Location = new Point(x + cmbSehir.Width + 8, sehirY);
            pnlSol.Controls.Add(cmbSehir);
            pnlSol.Controls.Add(btnHarita);
            y = Math.Max(cmbSehir.Bottom, btnHarita.Bottom) + 7;

            nudEnlem = Tema.YuvarlakSayiKutusuEkle(pnlSol, x, y, yarim, -90, 90, 4, 34);
            nudBoylam = Tema.YuvarlakSayiKutusuEkle(pnlSol, sagX, y, yarim, -180, 180, 4, 34);
            Sehirler.SecimKutusunuBagla(cmbSehir, nudEnlem, nudBoylam, btnHarita);
            y = nudEnlem.Parent!.Bottom + 8;

            var l6 = Tema.AlanBasligi("Başlangıç Durumu", x, y);
            pnlSol.Controls.Add(l6);
            cmbDurum = Tema.SecimKutusu(x, l6.Bottom + 3, w);
            foreach (var d in Etiketler.AracDurumlariSecilebilir) cmbDurum.Items.Add(d.Ad);
            cmbDurum.SelectedIndex = 0;
            pnlSol.Controls.Add(cmbDurum);
            y = cmbDurum.Bottom + 14;

            btnAracKaydet = Tema.Buton("Aracı Filoya Ekle", Tema.Basari, w, 40);
            btnAracKaydet.Location = new Point(x, y);
            btnAracKaydet.Click += btnAracKaydet_Click;
            pnlSol.Controls.Add(btnAracKaydet);
            pnlSol.AutoScrollMargin = new Size(0, 12);

            // =========================================================
            // 3. SAĞ ALAN (4'LÜ KPI ŞERİDİ + TABLO KARTI + EYLEM KARTI)
            // =========================================================
            Panel pnlSag = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10, 16, 18, 10),
                BackColor = Tema.ArkaPlan
            };

            kartToplam = new OzetKarti("Toplam Filo", "0", "Kayıtlı araç", Tema.AnaVurgu);
            kartMusait = new OzetKarti("Müsait", "0", "Sevke hazır", Tema.Basari);
            kartGorevde = new OzetKarti("Görevde / Yolda", "0", "Aktif görevde", Tema.Amber);
            kartBakimda = new OzetKarti("Bakımda", "0", "Servis dışı", Tema.MetinSoluk);
            TableLayoutPanel pnlOzet = Tema.OzetSeridiOlustur(kartToplam, kartMusait, kartGorevde, kartBakimda);

            YuvarlakPanel pnlTabloKart = Tema.TabloKartiOlustur("Araç Filom", out lblStokOzet, out FlowLayoutPanel sagAraclar);

            Button btnYenile = Tema.Buton("Yenile", Tema.Panel, 76, 34);
            btnYenile.Margin = new Padding(8, 0, 0, 0);
            btnYenile.Click += async (s, e) => await VerileriYenile();

            GirdiKapsayici aramaKutu = Tema.YuvarlakMetinKutusuOlustur(0, 0, 210, out txtStokArama, "Plaka / Marka ara...", 34);
            aramaKutu.Margin = new Padding(0, 0, 0, 0);
            txtStokArama.TextChanged += (s, e) => ListeyiFiltrele();

            // FlowDirection = RightToLeft: ilk eklenen en sağa yerleşir
            sagAraclar.Controls.Add(btnYenile);
            sagAraclar.Controls.Add(aramaKutu);

            dgvFirmaStok = Tema.Tablo();
            dgvFirmaStok.DataSource = aracTablosu;
            dgvFirmaStok.SelectionChanged += (s, e) => SecimiGoster();
            dgvFirmaStok.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) SeciliAraciHaritadaGoster(); };
            dgvFirmaStok.CellToolTipTextNeeded += (s, e) =>
                e.ToolTipText = KonumIpucu(dgvFirmaStok, araclar, e.RowIndex, e.ColumnIndex) ?? e.ToolTipText;

            pnlTabloKart.Controls.Add(dgvFirmaStok);
            dgvFirmaStok.BringToFront();

            // Tablonun altında: 2 satırlı TableLayoutPanel tabanlı seçili araç eylem kartı (ASLA ÇAKIŞMAZ / KESİLMEZ)
            Panel pnlAltBosluk = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 128,
                Padding = new Padding(0, 12, 0, 0),
                BackColor = Tema.ArkaPlan
            };

            YuvarlakPanel pnlDurumDegistir = new YuvarlakPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Tema.Panel,
                KartRengi = Tema.Panel,
                KenarlikRengi = Tema.Kenarlik,
                KoseYaricapi = 12,
                Golge = true,
                BaslikYuksekligi = 56,
                BaslikZemini = Tema.YuzeyIkincil,
                Padding = new Padding(12, 2, 14, 6)
            };
            pnlAltBosluk.Controls.Add(pnlDurumDegistir);

            var eylemGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            eylemGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            eylemGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            eylemGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 54f));
            eylemGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            // Satır 0 Sol: Seçili araç adı + durum rozeti
            var ustSol = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                WrapContents = false,
                BackColor = Tema.YuzeyIkincil,
                Padding = new Padding(2, 13, 8, 0),
                Margin = Padding.Empty
            };
            lblSeciliArac = new Label
            {
                Text = "İşlem yapmak için listeden araç seçiniz",
                ForeColor = Tema.MetinSoluk,
                BackColor = Tema.YuzeyIkincil,
                Font = new Font("Segoe UI Semibold", 9.8F, FontStyle.Bold),
                AutoSize = true,
                Margin = new Padding(0, 2, 8, 0)
            };
            rozetSeciliArac = new DurumRozeti { Margin = new Padding(0, 1, 0, 0), Visible = false };
            ustSol.Controls.Add(lblSeciliArac);
            ustSol.Controls.Add(rozetSeciliArac);

            // Satır 0 Sağ: Yeni durum seçici + Kaydet butonu
            var ustSag = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                WrapContents = false,
                BackColor = Tema.YuzeyIkincil,
                Padding = new Padding(8, 8, 0, 0),
                Margin = Padding.Empty
            };
            Label lblYeniDurum = new Label
            {
                Text = "Yeni durum:",
                ForeColor = Tema.MetinSoluk,
                BackColor = Tema.YuzeyIkincil,
                Font = new Font("Segoe UI Semibold", 8.6F, FontStyle.Bold),
                AutoSize = true,
                Margin = new Padding(0, 8, 8, 0)
            };
            cmbYeniDurum = Tema.SecimKutusu(0, 0, 145);
            cmbYeniDurum.Margin = new Padding(0, 5, 8, 0);
            btnDurumKaydet = Tema.Buton("Durumu Kaydet", Tema.AnaVurgu, 134, 34);
            btnDurumKaydet.Margin = new Padding(0, 0, 0, 0);
            btnDurumKaydet.Click += BtnDurumKaydet_Click;
            ustSag.Controls.Add(lblYeniDurum);
            ustSag.Controls.Add(cmbYeniDurum);
            ustSag.Controls.Add(btnDurumKaydet);

            // Satır 1 Sol: Konum bilgisi (Sütun 0 içinde kalır, sağdaki butonların üstüne ASLA taşmaz)
            lblKonumBilgi = new Label
            {
                Text = "",
                ForeColor = Tema.MetinSoluk,
                BackColor = Tema.Panel,
                Font = new Font("Segoe UI", 9F),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(2, 0, 12, 0),
                AutoEllipsis = true,
                Margin = Padding.Empty
            };

            // Satır 1 Sağ: Haritada Gör + Konumu Güncelle (sağa yaslı, üstteki Durumu Kaydet ile hizalı)
            var altSag = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                AutoSize = true,
                WrapContents = false,
                BackColor = Tema.Panel,
                Padding = new Padding(8, 9, 0, 0),
                Margin = Padding.Empty
            };
            btnKonumGuncelle = Tema.Buton("Konumu Güncelle", Tema.IkincilButon, 146, 34);
            btnKonumGuncelle.Margin = Padding.Empty;
            btnKonumGuncelle.Click += BtnKonumGuncelle_Click;
            btnHaritadaGor = Tema.Buton("Haritada Gör", Tema.IkincilButon, 118, 34);
            btnHaritadaGor.Margin = new Padding(0, 0, 8, 0);
            btnHaritadaGor.Click += (s, e) => SeciliAraciHaritadaGoster();
            altSag.Controls.Add(btnKonumGuncelle);
            altSag.Controls.Add(btnHaritadaGor);

            eylemGrid.Controls.Add(ustSol, 0, 0);
            eylemGrid.Controls.Add(ustSag, 1, 0);
            eylemGrid.Controls.Add(lblKonumBilgi, 0, 1);
            eylemGrid.Controls.Add(altSag, 1, 1);
            pnlDurumDegistir.Controls.Add(eylemGrid);

            DurumEtiketi = Tema.DurumCubugu();

            pnlSag.Controls.Add(pnlTabloKart);
            pnlSag.Controls.Add(pnlOzet);
            pnlSag.Controls.Add(pnlAltBosluk);
            pnlSag.Controls.Add(DurumEtiketi);

            SecimiGoster();

            Controls.Add(pnlSag);
            Controls.Add(pnlSolDis);
            Controls.Add(pnlUstBar);
        }

        private async Task AraclariYukle()
        {
            var aracGorevi = ApiIstemcisi.AraclariGetir();
            Task<List<Rezervasyon>> rezGorevi = ApiIstemcisi.RezervasyonlariGetir();
            araclar = await aracGorevi;

            try
            {
                var rezervasyonlar = await rezGorevi;
                int bekleyenSayisi = rezervasyonlar.Count(r => r.Status == "PENDING");
                string yeniMetin = bekleyenSayisi > 0 ? $"Gelen Talepler ({bekleyenSayisi})" : "Gelen Talepler";
                if (btnFirmaRezervasyonAc.Text != yeniMetin)
                {
                    btnFirmaRezervasyonAc.Text = yeniMetin;
                    Size olcu = TextRenderer.MeasureText(yeniMetin, btnFirmaRezervasyonAc.Font);
                    btnFirmaRezervasyonAc.Width = Math.Max(148, olcu.Width + 28);
                }
            }
            catch
            {
            }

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
            int gorevde = araclar.Count(a => a.Status is "RESERVED" or "EN_ROUTE" or "IN_USE");
            int bakimda = araclar.Count(a => a.Status == "MAINTENANCE");

            kartToplam.Guncelle(araclar.Count.ToString(), "Toplam kayıtlı");
            kartMusait.Guncelle(musait.ToString(), "Sevke hazır", Tema.MetinAna);
            kartGorevde.Guncelle(gorevde.ToString(), "Aktif görevde", Tema.MetinAna);
            kartBakimda.Guncelle(bakimda.ToString(), "Servis dışı", Tema.MetinAna);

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
                ? $"Son konum: {Sehirler.Adi(enlem, boylam)} ({HaritaPenceresi.KoordinatMetni(enlem, boylam)})" +
                  (arac.LocationUpdatedAt is DateTimeOffset z ? $" · {Etiketler.Zaman(z)}" : "")
                : arac != null ? "Konum kayıtlı değil" : "Bir araç seçildiğinde konum bilgileri burada görünür";

            if (arac == null)
            {
                lblSeciliArac.Text = "İşlem yapmak için listeden araç seçiniz";
                lblSeciliArac.ForeColor = Tema.MetinSoluk;
                rozetSeciliArac.Visible = false;
                cmbYeniDurum.Items.Clear();
                cmbYeniDurum.Enabled = false;
                Tema.ButonDurumu(btnDurumKaydet, false);
                gecilebilecekDurumlar = Array.Empty<(string, string)>();
                sonSeciliAracId = null;
                sonSeciliAracDurumu = null;
                return;
            }

            lblSeciliArac.Text = Etiketler.AracAdi(arac);
            lblSeciliArac.ForeColor = Tema.MetinAna;
            string durumAd = Etiketler.AracDurumu(arac.Status);
            var (zemin, yazi, kenar, nokta) = Etiketler.DurumRozetStili(durumAd);
            rozetSeciliArac.StilAyarla(durumAd, zemin, yazi, kenar, nokta);
            rozetSeciliArac.Visible = true;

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

        internal static string? KonumIpucu(DataGridView dgv, List<Arac> araclar, int satir, int sutun)
        {
            if (satir < 0 || sutun < 0 || dgv.Columns[sutun].Name != "Konum") return null;
            if (dgv.Rows[satir].Cells["Id"].Value is not Guid id) return null;
            Arac? a = araclar.FirstOrDefault(x => x.Id == id);
            return a?.Lat is double enlem && a.Lon is double boylam
                ? $"{HaritaPenceresi.KoordinatMetni(enlem, boylam)}\nÇift tıklayarak haritada görebilirsiniz."
                : null;
        }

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
            if (txtStokArama == null || cmbFirmaAracTuru == null || dgvFirmaStok == null) return;
            Guid? seciliId = TabloSecimi.SeciliId(dgvFirmaStok);

            var kosullar = new List<string>();
            int turIdx = cmbFirmaAracTuru.SelectedIndex;
            string? seciliTurAd = null;
            if (turIdx > 0 && turIdx <= Etiketler.AracTurleri.Length)
            {
                seciliTurAd = Etiketler.AracTurleri[turIdx - 1].Ad;
                string turKacis = seciliTurAd.Replace("'", "''");
                kosullar.Add($"[Araç Türü] = '{turKacis}'");
            }

            string aranan = txtStokArama.Text.Trim().Replace("'", "''").Replace("[", "[[]").Replace("%", "[%]").Replace("*", "[*]");
            if (!string.IsNullOrEmpty(aranan))
                kosullar.Add($"([Plaka] LIKE '%{aranan}%' OR [Marka / Model] LIKE '%{aranan}%' OR [Araç Türü] LIKE '%{aranan}%')");

            aracTablosu.DefaultView.RowFilter = string.Join(" AND ", kosullar);

            if (lblStokOzet != null)
            {
                int gorunen = aracTablosu.DefaultView.Count;
                int gorunenMusait = 0;
                foreach (DataRowView drv in aracTablosu.DefaultView)
                {
                    if (string.Equals(drv["Durum"]?.ToString(), Etiketler.AracDurumu("AVAILABLE"), StringComparison.Ordinal))
                        gorunenMusait++;
                }
                lblStokOzet.Text = seciliTurAd != null
                    ? $"({gorunen} {seciliTurAd} · {gorunenMusait} müsait)"
                    : $"({gorunen} araç · {gorunenMusait} müsait)";
            }

            TabloSecimi.Sec(dgvFirmaStok, seciliId);
            SecimiGoster();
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

            if (cmbFirmaAracTuru.SelectedIndex <= 0 || cmbFirmaAracTuru.SelectedIndex > Etiketler.AracTurleri.Length)
            {
                Tema.Uyari("Lütfen filoya eklenecek aracın türünü seçiniz (“Tümü” filtre seçeneğidir).");
                cmbFirmaAracTuru.Focus();
                return;
            }

            var girdi = new AracGirdisi
            {
                CompanyId = firmaId.Value,
                Plate = plaka,
                Type = Etiketler.AracTurleri[cmbFirmaAracTuru.SelectedIndex - 1].Kod,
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
