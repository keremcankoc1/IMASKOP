using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace afad
{
    // AFAD sevk paneli: araç talebi oluşturur, müsait araçları listeler ve seçilen aracı rezerve eder.
    public partial class AfadUygulamaPenceresi : UygulamaFormu
    {
        private readonly string aktifKullaniciAdi;

        private ComboBox cmbSehir = null!;
        private NumericUpDown nudEnlem = null!;
        private NumericUpDown nudBoylam = null!;
        private DateTimePicker dtpBaslangic = null!;
        private DateTimePicker dtpBitis = null!;
        private Label lblSeciliArac = null!;
        private Label lblSeciliAracDetay = null!;
        private DurumRozeti rozetSeciliDurum = null!;
        private Label lblAracSayaci = null!;
        private TextBox txtArama = null!;
        private CheckBox chkSadeceMusait = null!;
        private Button btnHaritadaGor = null!;

        private OzetKarti kartToplam = null!;
        private OzetKarti kartMusait = null!;
        private OzetKarti kartEnYakin = null!;
        private OzetKarti kartHedef = null!;

        private List<Arac> araclar = new();
        private Dictionary<Guid, string> firmaAdlari = new();
        private readonly DataTable aracTablosu = new();

        public AfadUygulamaPenceresi() : this("")
        {
        }

        public AfadUygulamaPenceresi(string kullaniciAdi)
        {
            InitializeComponent();

            aktifKullaniciAdi = string.IsNullOrWhiteSpace(kullaniciAdi)
                ? ApiIstemcisi.AktifKullanici?.Name ?? "Yetkili Personel"
                : kullaniciAdi.Trim();

            TabloyuHazirla();
            SadeArayuzuOlustur();
            VeriYukleyiciAyarla(AraclariYukle, otomatikYenilemeSaniyesi: 30);
        }

        private void TabloyuHazirla()
        {
            aracTablosu.Columns.Add("Id", typeof(Guid));
            aracTablosu.Columns.Add("Plaka", typeof(string));
            aracTablosu.Columns.Add("Firma", typeof(string));
            aracTablosu.Columns.Add("Araç Türü", typeof(string));
            aracTablosu.Columns.Add("Marka / Model", typeof(string));
            aracTablosu.Columns.Add("Kapasite (kişi)", typeof(string));
            aracTablosu.Columns.Add("Konum", typeof(string));
            aracTablosu.Columns.Add("Uzaklık (km)", typeof(int));
            aracTablosu.Columns.Add("Durum", typeof(string));
        }

        private void SadeArayuzuOlustur()
        {
            Tema.FormuHazirla(this, "AFAD - Lojistik ve Sevk Sistemi");

            // =========================================================
            // 1. ÜST BAR
            // =========================================================
            Panel pnlUstBar = Tema.UstBarOlustur($"AFAD | {aktifKullaniciAdi}");

            btnAfadCikis = Tema.YumusakButon("Çıkış Yap", Tema.TehlikeYumusak, Tema.Tehlike, Tema.TehlikeKenarlik, 108, 36);
            btnAfadCikis.Click += btnAfadCikis_Click;

            btnAfadRezervasyonAc = Tema.Buton("Rezervasyonlar", Tema.IkincilButon, 142, 36);
            btnAfadRezervasyonAc.Click += btnAfadRezervasyonAc_Click;

            Button btnCanliTakip = Tema.YumusakButon("Canlı Takip", Tema.AnaVurguYumusak, Tema.AnaVurgu, Tema.AnaVurguKenarlik, 128, 36);
            btnCanliTakip.Click += (s, e) => HaritaPenceresi.CanliTakipAc(this);

            Tema.UstBarButonlariEkle(pnlUstBar, btnAfadCikis, btnAfadRezervasyonAc, btnCanliTakip);

            // =========================================================
            // 2. SOL YÜZEN KART (DİNAMİK DİKEY YERLEŞİM)
            // =========================================================
            Panel pnlSolDis = Tema.SolKartOlustur("Araç Talebi ve Sevk", "Sevk konumu ve zaman aralığını belirleyin", out Panel pnlSol, 376);
            const int x = 16;
            const int w = 314;
            const int yarim = 152;
            const int sagX = x + yarim + 10;
            int y = 10;

            var lblBolum = Tema.BolumBasligi("Sevk Parametreleri", x, y);
            pnlSol.Controls.Add(lblBolum);
            y = lblBolum.Bottom + 8;

            var l1 = Tema.AlanBasligi("Araç Türü", x, y);
            pnlSol.Controls.Add(l1);
            cmbAracTuru = Tema.SecimKutusu(x, l1.Bottom + 3, w);
            cmbAracTuru.Items.Add("Tümü");
            foreach (var tur in Etiketler.AracTurleri) cmbAracTuru.Items.Add(tur.Ad);
            cmbAracTuru.SelectedIndex = 0;
            cmbAracTuru.SelectedIndexChanged += async (s, e) => await VerileriYenile();
            pnlSol.Controls.Add(cmbAracTuru);
            y = cmbAracTuru.Bottom + 8;

            var l2 = Tema.AlanBasligi("Sevk Edilecek Konum (enlem / boylam)", x, y);
            pnlSol.Controls.Add(l2);
            int sehirY = l2.Bottom + 3;
            Button btnHarita = Tema.Buton("Harita", Tema.IkincilButon, 80, 28);
            cmbSehir = Tema.SecimKutusu(x, sehirY + Math.Max(0, (btnHarita.Height - 25) / 2), w - btnHarita.Width - 8);
            btnHarita.Location = new Point(x + cmbSehir.Width + 8, sehirY);
            pnlSol.Controls.Add(cmbSehir);
            pnlSol.Controls.Add(btnHarita);
            y = Math.Max(cmbSehir.Bottom, btnHarita.Bottom) + 7;

            nudEnlem = Tema.YuvarlakSayiKutusuEkle(pnlSol, x, y, yarim, -90, 90, 4, 34);
            nudBoylam = Tema.YuvarlakSayiKutusuEkle(pnlSol, sagX, y, yarim, -180, 180, 4, 34);
            nudEnlem.ValueChanged += (s, e) => UzakliklariGuncelle();
            nudBoylam.ValueChanged += (s, e) => UzakliklariGuncelle();
            Sehirler.SecimKutusunuBagla(cmbSehir, nudEnlem, nudBoylam, btnHarita);
            y = nudEnlem.Parent!.Bottom + 8;

            DateTime varsayilanBaslangic = DateTime.Now.Date.AddHours(DateTime.Now.Hour + 1);

            var l3 = Tema.AlanBasligi("Görev Başlangıcı", x, y);
            pnlSol.Controls.Add(l3);
            dtpBaslangic = Tema.TarihSecici(x, l3.Bottom + 3, w);
            dtpBaslangic.Value = varsayilanBaslangic;
            pnlSol.Controls.Add(dtpBaslangic);
            y = dtpBaslangic.Bottom + 8;

            var l4 = Tema.AlanBasligi("Görev Bitişi", x, y);
            pnlSol.Controls.Add(l4);
            dtpBitis = Tema.TarihSecici(x, l4.Bottom + 3, w);
            dtpBitis.Value = varsayilanBaslangic.AddHours(8);
            pnlSol.Controls.Add(dtpBitis);
            y = dtpBitis.Bottom + 10;

            Button btnListele = Tema.Buton("Bu Tarihlerde Müsait Araçları Listele", Tema.IkincilButon, w, 34);
            btnListele.Location = new Point(x, y);
            btnListele.Click += async (s, e) =>
            {
                chkSadeceMusait.Checked = true;
                await VerileriYenile();
            };
            pnlSol.Controls.Add(btnListele);
            y = btnListele.Bottom + 12;

            // Seçili araç önizleme kartı (dinamik dikey yerleşim)
            YuvarlakPanel pnlSeciliArac = Tema.Kart(x, y, w, 108, Tema.YuzeyIkincil);
            pnlSeciliArac.KoseYaricapi = 10;
            Label lblSeciliBaslik = Tema.DetayBasligi("SEÇİLİ ARAÇ", 11);
            pnlSeciliArac.Controls.Add(lblSeciliBaslik);
            btnHaritadaGor = Tema.Buton("Haritada Gör", Tema.Panel, 96, 26);
            btnHaritadaGor.Font = new Font("Segoe UI Semibold", 8F, FontStyle.Bold);
            btnHaritadaGor.Location = new Point(w - btnHaritadaGor.Width - 10, 7);
            btnHaritadaGor.Click += (s, e) => SeciliAraciHaritadaGoster();
            pnlSeciliArac.Controls.Add(btnHaritadaGor);

            int sy = Math.Max(lblSeciliBaslik.Bottom + 8, btnHaritadaGor.Bottom + 4);
            lblSeciliArac = Tema.DetayDegeri("Listeden araç seçiniz", sy, w - 28);
            lblSeciliAracDetay = new Label
            {
                Text = "",
                ForeColor = Tema.MetinSoluk,
                Font = new Font("Segoe UI", 8.3F),
                Location = new Point(14, lblSeciliArac.Bottom + 2),
                Size = new Size(w - 28, 19),
                AutoEllipsis = true,
                BackColor = Color.Transparent
            };
            rozetSeciliDurum = new DurumRozeti { Location = new Point(14, lblSeciliAracDetay.Bottom + 6), Height = 24, Visible = false };
            pnlSeciliArac.Controls.AddRange(new Control[] { lblSeciliArac, lblSeciliAracDetay, rozetSeciliDurum });
            pnlSeciliArac.Height = rozetSeciliDurum.Bottom + 10;
            pnlSol.Controls.Add(pnlSeciliArac);
            y = pnlSeciliArac.Bottom + 12;

            btnSevkEmri = Tema.Buton("Firmaya Sevk Talebi Gönder", Tema.AnaVurgu, w, 40);
            btnSevkEmri.Location = new Point(x, y);
            btnSevkEmri.Click += button1_Click;
            pnlSol.Controls.Add(btnSevkEmri);
            pnlSol.AutoScrollMargin = new Size(0, 12);

            // =========================================================
            // 3. SAĞ ALAN (4'LÜ KPI ŞERİDİ + YÜZEN TABLO KARTI)
            // =========================================================
            Panel pnlSag = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10, 16, 18, 10),
                BackColor = Tema.ArkaPlan
            };

            kartToplam = new OzetKarti("Listelenen Araç", "0", "Aktif filtre sonucu", Tema.AnaVurgu);
            kartMusait = new OzetKarti("Müsait Araç", "0", "Sevke hazır", Tema.Basari);
            kartEnYakin = new OzetKarti("En Yakın Araç", "-", "Sevk hedefine göre", Tema.Amber);
            kartHedef = new OzetKarti("Sevk Hedefi", "Ankara", "Kuş uçuşu sıralama", Color.FromArgb(99, 102, 241));
            TableLayoutPanel pnlOzet = Tema.OzetSeridiOlustur(kartToplam, kartMusait, kartEnYakin, kartHedef);

            YuvarlakPanel pnlTabloKart = Tema.TabloKartiOlustur("Firma ve Araç Envanteri", out lblAracSayaci, out FlowLayoutPanel sagAraclar);

            Button btnYenile = Tema.Buton("Yenile", Tema.Panel, 76, 34);
            btnYenile.Margin = new Padding(8, 0, 0, 0);
            btnYenile.Click += async (s, e) => await VerileriYenile();

            GirdiKapsayici aramaKutu = Tema.YuvarlakMetinKutusuOlustur(0, 0, 190, out txtArama, "Plaka / Firma ara...", 34);
            aramaKutu.Margin = new Padding(10, 0, 0, 0);
            txtArama.TextChanged += (s, e) => AramayiUygula();

            chkSadeceMusait = new CheckBox
            {
                Text = "Yalnızca müsait",
                Checked = true,
                AutoSize = true,
                ForeColor = Tema.MetinSoluk,
                BackColor = Tema.YuzeyIkincil,
                Font = new Font("Segoe UI Semibold", 8.8F, FontStyle.Bold),
                Margin = new Padding(0, 8, 4, 0)
            };
            chkSadeceMusait.CheckedChanged += async (s, e) => await VerileriYenile();

            // FlowDirection = RightToLeft: en sağdan sola
            sagAraclar.Controls.Add(btnYenile);
            sagAraclar.Controls.Add(aramaKutu);
            sagAraclar.Controls.Add(chkSadeceMusait);

            dgwFirmaStoklari = Tema.Tablo();
            dgwFirmaStoklari.DataSource = aracTablosu;
            dgwFirmaStoklari.SelectionChanged += DgwFirmaStoklari_SelectionChanged;
            dgwFirmaStoklari.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) SeciliAraciHaritadaGoster(); };
            dgwFirmaStoklari.CellToolTipTextNeeded += (s, e) =>
                e.ToolTipText = FirmaUygulamaPenceresi.KonumIpucu(dgwFirmaStoklari, araclar, e.RowIndex, e.ColumnIndex) ?? e.ToolTipText;

            pnlTabloKart.Controls.Add(dgwFirmaStoklari);
            dgwFirmaStoklari.BringToFront();

            DurumEtiketi = Tema.DurumCubugu();

            pnlSag.Controls.Add(pnlTabloKart);
            pnlSag.Controls.Add(pnlOzet);
            pnlSag.Controls.Add(DurumEtiketi);

            Controls.Add(pnlSag);
            Controls.Add(pnlSolDis);
            Controls.Add(pnlUstBar);

            DgwFirmaStoklari_SelectionChanged(null, EventArgs.Empty);
        }

        private string? SeciliTurKodu() =>
            cmbAracTuru.SelectedIndex > 0 && cmbAracTuru.SelectedIndex <= Etiketler.AracTurleri.Length
                ? Etiketler.AracTurleri[cmbAracTuru.SelectedIndex - 1].Kod
                : null;

        private DateTimeOffset Baslangic => new DateTimeOffset(dtpBaslangic.Value);
        private DateTimeOffset Bitis => new DateTimeOffset(dtpBitis.Value);

        private async Task AraclariYukle()
        {
            bool sadeceMusait = chkSadeceMusait.Checked;
            if (sadeceMusait && Bitis <= Baslangic)
                throw new InvalidOperationException("Görev bitişi, başlangıçtan sonra olmalıdır.");

            string? turKodu = SeciliTurKodu();
            Task<List<Arac>> AraclariCek() => sadeceMusait
                ? ApiIstemcisi.AraclariGetir(turKodu, Baslangic, Bitis)
                : ApiIstemcisi.AraclariGetir(turKodu);

            var firmaGorevi = ApiIstemcisi.FirmalariGetir();
            List<Arac> gelenAraclar;
            try
            {
                gelenAraclar = await AraclariCek();
            }
            catch (ApiHatasi h) when (turKodu != null && h.HttpDurumu == 400 && h.Kod == "invalid_filter")
            {
                // Eski sunucu yeni araç türü filtresini henüz tanımıyorsa tüm araçları çekip yerel filtrele
                var tum = sadeceMusait
                    ? await ApiIstemcisi.AraclariGetir(null, Baslangic, Bitis)
                    : await ApiIstemcisi.AraclariGetir();
                gelenAraclar = tum.Where(a => string.Equals(a.Type, turKodu, StringComparison.OrdinalIgnoreCase)).ToList();
            }
            araclar = gelenAraclar;
            firmaAdlari = (await firmaGorevi).ToDictionary(f => f.Id, f => f.Name);

            Guid? seciliId = TabloSecimi.SeciliId(dgwFirmaStoklari);

            aracTablosu.Rows.Clear();
            foreach (Arac a in araclar)
            {
                string marka = string.Join(" ", new[] { a.Brand, a.Model }).Trim();
                aracTablosu.Rows.Add(
                    a.Id,
                    a.Plate,
                    FirmaAdi(a),
                    Etiketler.AracTuru(a.Type),
                    string.IsNullOrEmpty(marka) ? "-" : marka + (a.Year.HasValue ? $" ({a.Year})" : ""),
                    a.Passengers?.ToString() ?? "-",
                    Sehirler.Adi(a.Lat, a.Lon),
                    DBNull.Value,
                    Etiketler.AracDurumu(a.Status));
            }

            UzakliklariGuncelle();
            AramayiUygula();

            int musaitSayisi = araclar.Count(a => a.Status == "AVAILABLE");
            kartToplam.Guncelle(araclar.Count.ToString(), turKodu != null ? Etiketler.AracTuru(turKodu) : "Tüm türler");
            kartMusait.Guncelle(musaitSayisi.ToString(), "Sevke uygun");

            lblAracSayaci.Text = turKodu != null
                ? (sadeceMusait ? $"({araclar.Count} müsait {Etiketler.AracTuru(turKodu).ToLower()})" : $"({araclar.Count} {Etiketler.AracTuru(turKodu).ToLower()})")
                : (sadeceMusait ? $"({araclar.Count} müsait araç)" : $"({araclar.Count} araç)");

            TabloSecimi.Sec(dgwFirmaStoklari, seciliId);
            DgwFirmaStoklari_SelectionChanged(null, EventArgs.Empty);
        }

        private void UzakliklariGuncelle()
        {
            if (nudEnlem == null || nudBoylam == null) return;

            double enlem = (double)nudEnlem.Value;
            double boylam = (double)nudBoylam.Value;
            Guid? seciliId = TabloSecimi.SeciliId(dgwFirmaStoklari);

            int? enYakinKm = null;
            string enYakinPlaka = "";

            foreach (DataRow satir in aracTablosu.Rows)
            {
                Arac? a = araclar.FirstOrDefault(x => x.Id == (Guid)satir["Id"]);
                if (a?.Lat != null && a.Lon != null)
                {
                    int km = (int)Math.Round(Sehirler.MesafeKm(enlem, boylam, a.Lat.Value, a.Lon.Value));
                    satir["Uzaklık (km)"] = km;
                    if (enYakinKm == null || km < enYakinKm.Value)
                    {
                        enYakinKm = km;
                        enYakinPlaka = a.Plate;
                    }
                }
                else
                {
                    satir["Uzaklık (km)"] = DBNull.Value;
                }
            }

            if (kartHedef != null)
                kartHedef.Guncelle(Sehirler.Adi(enlem, boylam), HaritaPenceresi.KoordinatMetni(enlem, boylam));
            if (kartEnYakin != null)
                kartEnYakin.Guncelle(enYakinKm.HasValue ? $"{enYakinKm.Value} km" : "-",
                                     enYakinKm.HasValue ? enYakinPlaka : "Konumlu araç yok");

            aracTablosu.DefaultView.Sort = "[Uzaklık (km)] ASC";
            TabloSecimi.Sec(dgwFirmaStoklari, seciliId);
        }

        private void AramayiUygula()
        {
            string aranan = txtArama.Text.Trim().Replace("'", "''").Replace("[", "[[]").Replace("%", "[%]").Replace("*", "[*]");
            aracTablosu.DefaultView.RowFilter = string.IsNullOrEmpty(aranan)
                ? ""
                : $"[Plaka] LIKE '%{aranan}%' OR [Firma] LIKE '%{aranan}%' OR [Marka / Model] LIKE '%{aranan}%' OR [Konum] LIKE '%{aranan}%'";
        }

        private string FirmaAdi(Arac a) =>
            firmaAdlari.TryGetValue(a.CompanyId, out string? ad) ? ad : Etiketler.AracTuru(a.Type);

        private Arac? SeciliArac()
        {
            Guid? id = TabloSecimi.SeciliId(dgwFirmaStoklari);
            return id == null ? null : araclar.FirstOrDefault(a => a.Id == id);
        }

        private static bool SevkeUygunMu(Arac arac) =>
            arac.Status == "AVAILABLE";

        private void DgwFirmaStoklari_SelectionChanged(object? sender, EventArgs e)
        {
            Arac? arac = SeciliArac();
            bool uygun = arac != null && SevkeUygunMu(arac);
            if (arac != null)
            {
                lblSeciliArac.Text = Etiketler.AracAdi(arac);
                string durumAd = Etiketler.AracDurumu(arac.Status);
                lblSeciliAracDetay.Text = uygun
                    ? $"{FirmaAdi(arac)} · {Sehirler.Adi(arac.Lat, arac.Lon)}"
                    : $"Sevke uygun değil ({durumAd}) · {Sehirler.Adi(arac.Lat, arac.Lon)}";
                var (zemin, yazi, kenar, nokta) = Etiketler.DurumRozetStili(durumAd);
                rozetSeciliDurum.StilAyarla(durumAd, zemin, yazi, kenar, nokta);
                rozetSeciliDurum.Visible = true;
            }
            else
            {
                lblSeciliArac.Text = "Listeden araç seçiniz";
                lblSeciliAracDetay.Text = "Sevk için sağdaki tablodan satır seçin";
                rozetSeciliDurum.Visible = false;
            }

            Tema.ButonDurumu(btnSevkEmri, uygun);
            Tema.ButonDurumu(btnHaritadaGor, arac?.Lat != null && arac.Lon != null);
        }

        private void SeciliAraciHaritadaGoster()
        {
            if (SeciliArac() is not Arac arac) return;
            double enlem = (double)nudEnlem.Value, boylam = (double)nudBoylam.Value;
            HaritaPenceresi.Goster(this, "Araç ve Sevk Konumu",
                $"{Etiketler.AracAdi(arac)}  →  sevk konumu: {Sehirler.Adi(enlem, boylam)}",
                HaritaNoktasi.AracNoktasi(arac), HaritaNoktasi.SevkNoktasi(enlem, boylam));
        }

        private async void button1_Click(object? sender, EventArgs e)
        {
            Arac? arac = SeciliArac();
            if (arac == null)
            {
                Tema.Uyari("Lütfen listeden talep gönderilecek aracı seçiniz.");
                return;
            }
            if (!SevkeUygunMu(arac))
            {
                Tema.Uyari($"{arac.Plate} plakalı araç şu an “{Etiketler.AracDurumu(arac.Status)}” durumunda olduğu için sevk talebi gönderilemez.\nYalnızca “Müsait” durumdaki araçlara talep atılabilir.");
                return;
            }
            if (Bitis <= Baslangic)
            {
                Tema.Uyari("Görev bitişi, başlangıçtan sonra olmalıdır.");
                return;
            }

            double hedefEnlem = (double)nudEnlem.Value;
            double hedefBoylam = (double)nudBoylam.Value;
            string konum = Sehirler.Adi(hedefEnlem, hedefBoylam);
            DialogResult onay = MessageBox.Show(
                $"{Etiketler.AracAdi(arac)} ({Etiketler.AracTuru(arac.Type)}) aracı için\n" +
                $"{konum} ({HaritaPenceresi.KoordinatMetni(hedefEnlem, hedefBoylam)}) konumuna,\n" +
                $"{Etiketler.Zaman(Baslangic)} - {Etiketler.Zaman(Bitis)} aralığında sevk talebi gönderilsin mi?\n\n" +
                "Talep araç sahibi firmanın onay ekranına düşecektir.",
                "Sevk Talebi Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (onay != DialogResult.Yes) return;

            bool basarili = await IslemYap(btnSevkEmri, async () =>
            {
                // 1. Hedef konumun Türkiye sınırları içinde olduğunu doğrula
                string? hedefIl = await IlBulucu.IlBul(hedefEnlem, hedefBoylam);
                if (hedefIl == null)
                    throw new InvalidOperationException("Seçilen sevk konumu Türkiye sınırları dışında. Lütfen Türkiye içinde bir konum seçiniz.");

                // 2. Talebi açmadan önce backend'den aracın güncel durumunu canlı doğrula (yetim talep oluşmasın)
                Arac guncelArac = await ApiIstemcisi.AracGetir(arac.Id);
                if (!SevkeUygunMu(guncelArac))
                    throw new InvalidOperationException(
                        $"{guncelArac.Plate} plakalı araç şu an “{Etiketler.AracDurumu(guncelArac.Status)}” durumunda olduğu için talep gönderilemedi.");

                Talep talep = await ApiIstemcisi.TalepOlustur(new TalepGirdisi
                {
                    PickUpLat = hedefEnlem,
                    PickUpLon = hedefBoylam,
                    VehicleType = guncelArac.Type,
                    StartAt = Baslangic,
                    EndAt = Bitis
                });

                await ApiIstemcisi.TalebiEslestir(talep.Id, guncelArac.Id);
                string tekrarAnahtari = Guid.NewGuid().ToString();
                try
                {
                    await ApiIstemcisi.RezervasyonOlustur(talep.Id, guncelArac.Id, tekrarAnahtari);
                }
                catch (ApiHatasi h) when (h.Kod is "baglanti_zaman_asimi" or "baglanti_yok")
                {
                    await ApiIstemcisi.RezervasyonOlustur(talep.Id, guncelArac.Id, tekrarAnahtari);
                }
            });

            if (basarili)
                Tema.Bilgi($"{arac.Plate} plakalı araç için sevk talebi firmaya gönderildi.\nFirma onaylayıp sevk ettiğinde aracın durumu Rezervasyonlar ve Canlı Takip ekranlarında güncellenecektir.");

            await VerileriYenile();
        }

        private void Form1_Load(object? sender, EventArgs e) { }
        private void label1_Click(object? sender, EventArgs e) { }
        private void label4_Click(object? sender, EventArgs e) { }
        private void dgwFirmaStoklari_CellContentClick(object? sender, DataGridViewCellEventArgs e) { }

        private void btnAfadRezervasyonAc_Click(object? sender, EventArgs e)
        {
            Gec(new AfadRezervasyonPenceresi(aktifKullaniciAdi));
        }

        private void btnAfadCikis_Click(object? sender, EventArgs e)
        {
            GirisEkraninaDon();
        }
    }
}
