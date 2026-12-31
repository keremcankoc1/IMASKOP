using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace afad
{
    // Haritada gösterilecek tek bir nokta (ör. araç konumu, sevk konumu)
    public sealed record HaritaNoktasi(double Enlem, double Boylam, string Etiket, string Renk)
    {
        public const string AracRengi = "#2d73d2";   // mavi
        public const string SevkRengi = "#c62f2f";   // kırmızı

        // Konumu kayıtlı olmayan araç için null döner
        public static HaritaNoktasi? AracNoktasi(Arac a) =>
            a.Lat is double enlem && a.Lon is double boylam
                ? new HaritaNoktasi(enlem, boylam, $"{a.Plate} · {Sehirler.Adi(enlem, boylam)}", AracRengi)
                : null;

        public static HaritaNoktasi SevkNoktasi(double enlem, double boylam) =>
            new(enlem, boylam, $"Sevk konumu · {Sehirler.Adi(enlem, boylam)}", SevkRengi);
    }

    // OpenStreetMap haritası (Leaflet) WebView2 içinde açılır. Üç kullanım şekli vardır:
    //  - Seçim: kullanıcı tıklayarak iğne bırakır; seçilen koordinat ve il pencere kapanınca okunur.
    //  - Gösterim: verilen noktalar etiketleriyle gösterilir (ör. araç ve sevk konumu, aralarındaki mesafe).
    //  - Canlı takip: araçlar SSE akışından izlenir; pinlere tıklayarak istemci tarafı OSRM yol simülasyonu yönetilir.
    public sealed class HaritaPenceresi : Form
    {
        // Sayfa sanal bir https adresinden sunulur; harita karoları bu adresi "Referer" olarak görür
        private const string SanalAdres = "imaskop.harita";

        private readonly WebView2 tarayici;
        private readonly Label lblSecim;
        private readonly DurumRozeti rozetDurum;
        private readonly Button btnKullan = null!;
        private readonly double baslangicEnlem, baslangicBoylam;
        private readonly IReadOnlyList<HaritaNoktasi>? gosterilecek;
        private readonly bool canliMod;
        private readonly CancellationTokenSource canliIptal = new();
        private readonly Dictionary<string, CancellationTokenSource> rotaIptalleri = new();
        private int istekNo;

        // Canlı takip alt durum çubuğu bilgileri
        private string canliAkisDurumu = "Canlı konum akışına bağlanılıyor...";
        private bool canliVeriGeldi;
        private int sonAracSayisi;
        private int konumsuzAracSayisi;
        private DateTime sonGuncelleme;
        private int aktifSimSayisi;
        private int duraklatilanSimSayisi;
        private int ulasanSimSayisi;

        public double? SeciliEnlem { get; private set; }
        public double? SeciliBoylam { get; private set; }
        public string? SeciliIl { get; private set; }

        // Seçim modu
        public HaritaPenceresi(double enlem, double boylam) : this("Haritadan Konum Seç", "Harita yükleniyor...", null)
        {
            baslangicEnlem = enlem;
            baslangicBoylam = boylam;

            btnKullan = Tema.Buton("Bu Konumu Kullan", Tema.Basari, 170, 38);
            Button btnVazgec = Tema.Buton("Vazgeç", Tema.IkincilButon, 110, 38);
            btnVazgec.DialogResult = DialogResult.Cancel;
            btnKullan.Click += (s, e) => DialogResult = DialogResult.OK;
            Tema.ButonDurumu(btnKullan, false);
            AltButonlariEkle(btnVazgec, btnKullan);
            CancelButton = btnVazgec;
        }

        // Gösterim modu (noktalar verilir) ya da canlı takip modu (canli = true)
        private HaritaPenceresi(string baslik, string bilgi, IReadOnlyList<HaritaNoktasi>? noktalar,
                                bool canli = false)
        {
            gosterilecek = noktalar;
            canliMod = canli;

            Text = baslik;
            Tema.IkonAyarla(this);
            ClientSize = canli ? new Size(1120, 700) : new Size(960, 640);
            MinimumSize = new Size(900, 520);
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            BackColor = Tema.ArkaPlan;
            Font = new Font("Segoe UI", 9.5F);

            tarayici = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = Tema.ArkaPlan };
            rozetDurum = new DurumRozeti { Location = new Point(16, 19), Height = 24 };
            if (canli)
                rozetDurum.StilAyarla("Bağlanılıyor", Tema.AmberYumusak, Color.FromArgb(180, 83, 9), Tema.AmberKenarlik, Tema.Amber);
            else if (noktalar != null)
                rozetDurum.StilAyarla("Harita", Tema.AnaVurguYumusak, Tema.AnaVurgu, Tema.AnaVurguKenarlik, Tema.AnaVurgu);
            else
                rozetDurum.StilAyarla("Konum Seç", Tema.AnaVurguYumusak, Tema.AnaVurgu, Tema.AnaVurguKenarlik, Tema.AnaVurgu);

            lblSecim = new Label
            {
                Text = bilgi,
                ForeColor = Tema.MetinAna,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI Semibold", 9.6F, FontStyle.Bold),
                Location = new Point(rozetDurum.Right + 12, 21),
                Size = new Size(canli ? 840 : 480, 22),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AutoEllipsis = true
            };

            if (noktalar != null)
            {
                Button btnKapat = Tema.Buton("Kapat", Tema.IkincilButon, 110, 38);
                btnKapat.DialogResult = DialogResult.Cancel;
                Button btnGoogle = Tema.Buton("Google Haritalar'da Aç", Tema.AnaVurgu, 190, 38);
                btnGoogle.Click += (s, e) => GoogleHaritalardaAc(noktalar);
                AltButonlariEkle(btnKapat, btnGoogle);
                CancelButton = btnKapat;
            }
            else if (canli)
            {
                Button btnKapat = Tema.Buton("Kapat", Tema.IkincilButon, 110, 38);
                btnKapat.Click += (s, e) => Close();
                AltButonlariEkle(btnKapat);
                CancelButton = btnKapat;
                FormClosing += (s, e) =>
                {
                    int devamEden = aktifSimSayisi + duraklatilanSimSayisi;
                    if (devamEden > 0 && e.CloseReason == CloseReason.UserClosing)
                    {
                        DialogResult yanit = MessageBox.Show(
                            $"Devam eden {devamEden} adet araç simülasyonu bulunuyor.\n\n" +
                            "Harita penceresini kapatırsanız aktif simülasyonlar sonlandırılacaktır. Kapatmak istiyor musunuz?",
                            "Aktif Simülasyon", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                            MessageBoxDefaultButton.Button2);
                        if (yanit != DialogResult.Yes)
                            e.Cancel = true;
                    }
                };
                FormClosed += (s, e) =>
                {
                    canliIptal.Cancel();
                    foreach (var cts in rotaIptalleri.Values)
                    {
                        try { cts.Cancel(); cts.Dispose(); } catch (ObjectDisposedException) { }
                    }
                    rotaIptalleri.Clear();
                };
            }

            Controls.Add(tarayici);
            Shown += async (s, e) => await HaritayiAc();
        }

        // Noktaları haritada gösterir; koordinatı olmayan nokta varsa haber verir
        public static void Goster(IWin32Window? sahip, string baslik, string bilgi, params HaritaNoktasi?[] noktalar)
        {
            var gecerli = noktalar.OfType<HaritaNoktasi>().ToList();
            if (gecerli.Count == 0)
            {
                Tema.Uyari("Bu kayıt için konum bilgisi bulunmuyor.");
                return;
            }
            using var pencere = new HaritaPenceresi(baslik, bilgi, gecerli);
            pencere.ShowDialog(sahip);
        }

        // GET /api/vehicles/stream akışındaki araçları haritada canlı olarak izler;
        // araç pinlerine tıklanarak istemci tarafı OSRM gerçek yol simülasyonu yönetilebilir.
        public static void CanliTakipAc(IWin32Window? sahip)
        {
            using var pencere = new HaritaPenceresi("Canlı Araç Takibi", "Harita yükleniyor...", null, canli: true);
            pencere.ShowDialog(sahip);
        }

        public static string KoordinatMetni(double enlem, double boylam) =>
            string.Create(CultureInfo.InvariantCulture, $"{enlem:0.0000}, {boylam:0.0000}");

        private void AltButonlariEkle(params Button[] sagdanSola)
        {
            Panel pnlAlt = new Panel { Dock = DockStyle.Bottom, Height = 64, BackColor = Tema.Panel, Padding = new Padding(16, 1, 16, 0) };
            pnlAlt.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Tema.Kenarlik });

            var altGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Tema.Panel,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            altGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            altGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            altGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var solAkis = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Tema.Panel,
                Margin = Padding.Empty
            };
            solAkis.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            solAkis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            solAkis.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            rozetDurum.Margin = new Padding(0, 18, 10, 0);
            lblSecim.Dock = DockStyle.Fill;
            lblSecim.TextAlign = ContentAlignment.MiddleLeft;
            lblSecim.Margin = new Padding(0, 0, 12, 0);
            solAkis.Controls.Add(rozetDurum, 0, 0);
            solAkis.Controls.Add(lblSecim, 1, 0);

            var sagAkis = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                AutoSize = true,
                WrapContents = false,
                BackColor = Tema.Panel,
                Padding = new Padding(0, 12, 0, 0),
                Margin = Padding.Empty
            };
            foreach (Button btn in sagdanSola)
            {
                btn.Margin = new Padding(8, 0, 0, 0);
                sagAkis.Controls.Add(btn);
            }

            altGrid.Controls.Add(solAkis, 0, 0);
            altGrid.Controls.Add(sagAkis, 1, 0);
            pnlAlt.Controls.Add(altGrid);
            Controls.Add(pnlAlt);
        }

        private async Task HaritayiAc()
        {
            try
            {
                string uygulamaKlasoru = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "IMASKOP");
                // WebView2 verisi exe'nin yanına (yazılamayabilir) değil kullanıcı klasörüne yazılır
                var ortam = await CoreWebView2Environment.CreateAsync(null, Path.Combine(uygulamaKlasoru, "WebView2"));
                await tarayici.EnsureCoreWebView2Async(ortam);

                string siteKlasoru = Path.Combine(uygulamaKlasoru, "harita");
                SayfaDosyalariniYaz(siteKlasoru);
                tarayici.CoreWebView2.SetVirtualHostNameToFolderMapping(
                    SanalAdres, siteKlasoru, CoreWebView2HostResourceAccessKind.Deny);

                if (canliMod)
                {
                    tarayici.CoreWebView2.WebMessageReceived += CanliMesajGeldi;
                    bool basladi = false;
                    tarayici.CoreWebView2.NavigationCompleted += async (s, e) =>
                    {
                        if (basladi) return;
                        basladi = true;
                        await SehirleriHaritayaYukle();
                        _ = KonumsuzAraclariSay();
                        await CanliDongu();
                    };
                    tarayici.Source = new Uri($"https://{SanalAdres}/harita.html?mod=canli");
                }
                else if (gosterilecek == null)
                {
                    tarayici.CoreWebView2.WebMessageReceived += KonumGeldi;
                    lblSecim.Text = "Haritaya tıklayarak konumu işaretleyin.";
                    tarayici.Source = new Uri(string.Create(CultureInfo.InvariantCulture,
                        $"https://{SanalAdres}/harita.html?lat={baslangicEnlem:0.000000}&lon={baslangicBoylam:0.000000}"));
                }
                else
                {
                    tarayici.CoreWebView2.NavigationCompleted += async (s, e) =>
                    {
                        string json = JsonSerializer.Serialize(gosterilecek.Select(n =>
                            new { lat = n.Enlem, lon = n.Boylam, etiket = n.Etiket, renk = n.Renk }));
                        await tarayici.CoreWebView2.ExecuteScriptAsync($"noktalariGoster({json});");
                    };
                    tarayici.Source = new Uri($"https://{SanalAdres}/harita.html?mod=goster");
                }
            }
            catch (WebView2RuntimeNotFoundException)
            {
                Tema.Uyari("Harita için Microsoft Edge WebView2 Runtime gerekiyor ancak bu bilgisayarda bulunamadı.\n\n" +
                           "https://go.microsoft.com/fwlink/p/?LinkId=2124703 adresinden kurabilirsiniz." +
                           (gosterilecek == null ? " Bu arada koordinatı elle girebilirsiniz." : ""));
                if (gosterilecek != null) GoogleHaritalardaAc(gosterilecek);
                DialogResult = DialogResult.Cancel;
            }
        }

        // 81 il listesini tek kaynak olan Sehirler.Liste üzerinden harita arayüzüne aktarır
        private async Task SehirleriHaritayaYukle()
        {
            if (IsDisposed || tarayici.CoreWebView2 == null) return;
            var tr = CultureInfo.GetCultureInfo("tr-TR");
            string json = JsonSerializer.Serialize(
                Sehirler.Liste
                    .OrderBy(s => s.Ad, StringComparer.Create(tr, false))
                    .Select(s => new { kod = s.Kod, ad = s.Ad, lat = s.Enlem, lon = s.Boylam }));
            try
            {
                await tarayici.CoreWebView2.ExecuteScriptAsync($"sehirleriYukle({json});");
            }
            catch (Exception ex) when (ex is ObjectDisposedException or InvalidOperationException
                                       or System.Runtime.InteropServices.COMException)
            {
            }
        }

        // Haritadan gelen OSRM rota istekleri ve simülasyon durum bildirimlerini işler
        private async void CanliMesajGeldi(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            if (IsDisposed) return;
            string tip;
            JsonElement kok;
            using JsonDocument belge = MesajiCoz(e.WebMessageAsJson, out bool gecerli);
            if (!gecerli) return;
            kok = belge.RootElement;
            if (!kok.TryGetProperty("tip", out var tipEl) || tipEl.GetString() is not string t) return;
            tip = t;

            if (tip == "sim_durum")
            {
                aktifSimSayisi = kok.TryGetProperty("aktif", out var a) ? a.GetInt32() : 0;
                duraklatilanSimSayisi = kok.TryGetProperty("duraklatilan", out var d) ? d.GetInt32() : 0;
                ulasanSimSayisi = kok.TryGetProperty("ulasan", out var u) ? u.GetInt32() : 0;
                CanliDurumMetniniGuncelle();
                return;
            }

            if (tip == "rota_iptal")
            {
                if (kok.TryGetProperty("aracId", out var idEl) && idEl.GetString() is string aracId)
                    RotaIsteginiIptalEt(aracId);
                return;
            }

            if (tip == "rota_iste")
            {
                int istekId = kok.TryGetProperty("istekId", out var iEl) ? iEl.GetInt32() : 0;
                string aracId = kok.TryGetProperty("aracId", out var aEl) ? (aEl.GetString() ?? "") : "";
                double basLat = kok.TryGetProperty("baslangicLat", out var bl) ? bl.GetDouble() : double.NaN;
                double basLon = kok.TryGetProperty("baslangicLon", out var blo) ? blo.GetDouble() : double.NaN;
                double hedLat = kok.TryGetProperty("hedefLat", out var hl) ? hl.GetDouble() : double.NaN;
                double hedLon = kok.TryGetProperty("hedefLon", out var hlo) ? hlo.GetDouble() : double.NaN;
                bool yonlendirme = kok.TryGetProperty("yonlendirme", out var yEl) && yEl.ValueKind == JsonValueKind.True;
                string hedefEtiket = kok.TryGetProperty("hedefEtiket", out var heEl) ? (heEl.GetString() ?? "") : "";

                if (string.IsNullOrEmpty(aracId)) return;

                await OsrmRotasiniGonder(istekId, aracId, basLat, basLon, hedLat, hedLon, yonlendirme, hedefEtiket);
            }
        }

        private static JsonDocument MesajiCoz(string rawJson, out bool gecerli)
        {
            try
            {
                gecerli = true;
                return JsonDocument.Parse(rawJson);
            }
            catch (JsonException)
            {
                gecerli = false;
                return JsonDocument.Parse("{}");
            }
        }

        private void RotaIsteginiIptalEt(string aracId)
        {
            if (rotaIptalleri.TryGetValue(aracId, out var eski))
            {
                rotaIptalleri.Remove(aracId);
                try { eski.Cancel(); eski.Dispose(); } catch (ObjectDisposedException) { }
            }
        }

        // Filoda konumu girilmemiş araç sayısını öğrenir ve kullanıcıya bildirir
        private async Task KonumsuzAraclariSay()
        {
            try
            {
                List<Arac> tumAraclar = await ApiIstemcisi.AraclariGetir();
                if (IsDisposed) return;
                konumsuzAracSayisi = tumAraclar.Count(a => a.Lat == null || a.Lon == null);
                CanliDurumMetniniGuncelle();
                if (tarayici.CoreWebView2 != null)
                {
                    await tarayici.CoreWebView2.ExecuteScriptAsync($"konumsuzSayisiGuncelle({konumsuzAracSayisi});");
                }
            }
            catch (Exception ex) when (ex is ApiHatasi or HttpRequestException or IOException
                                       or ObjectDisposedException or InvalidOperationException
                                       or System.Runtime.InteropServices.COMException)
            {
            }
        }

        private async Task OsrmRotasiniGonder(
            int istekId, string aracId,
            double basLat, double basLon, double hedLat, double hedLon,
            bool yonlendirme, string hedefEtiket)
        {
            RotaIsteginiIptalEt(aracId);
            var bagliIptal = CancellationTokenSource.CreateLinkedTokenSource(canliIptal.Token);
            rotaIptalleri[aracId] = bagliIptal;

            OsrmRotaSonucu sonuc;
            string? guncelStatus = null;
            string? guncelStatusText = null;
            string? guncelRenk = null;
            try
            {
                // 1. Backend'den aracın güncel müsaitlik/durum bilgisini doğrula
                if (!Guid.TryParse(aracId, out Guid aracGuid))
                {
                    sonuc = new OsrmRotaSonucu { Basarili = false, Hata = "Geçersiz araç kimliği." };
                }
                else
                {
                    Arac? arac = null;
                    string? durumHatasi = null;
                    try
                    {
                        arac = await ApiIstemcisi.AracGetir(aracGuid);
                    }
                    catch (ApiHatasi h)
                    {
                        durumHatasi = "Araç durumu sunucudan doğrulanamadı: " + h.Message;
                    }

                    if (bagliIptal.IsCancellationRequested) return;

                    if (durumHatasi != null || arac == null)
                    {
                        sonuc = new OsrmRotaSonucu { Basarili = false, Hata = durumHatasi ?? "Araç sunucuda bulunamadı." };
                    }
                    else
                    {
                        guncelStatus = arac.Status;
                        guncelStatusText = Etiketler.AracDurumu(arac.Status);
                        guncelRenk = Etiketler.AracDurumRengi(arac.Status);

                        if (arac.Status is "MAINTENANCE" or "IN_USE")
                        {
                            sonuc = new OsrmRotaSonucu
                            {
                                Basarili = false,
                                Hata = $"{arac.Plate} plakalı araç şu an “{guncelStatusText}” durumunda olduğu için yol simülasyonu başlatılamaz."
                            };
                        }
                        else
                        {
                            // 2. Hedefin Türkiye sınırları içinde olduğunu doğrula
                            string? hedefIl = await IlBulucu.IlBul(hedLat, hedLon);
                            if (bagliIptal.IsCancellationRequested) return;

                            if (hedefIl == null)
                            {
                                sonuc = new OsrmRotaSonucu
                                {
                                    Basarili = false,
                                    Hata = "Seçilen hedef Türkiye sınırları dışında. Lütfen Türkiye içinde bir hedef seçin."
                                };
                            }
                            else
                            {
                                sonuc = await OsrmRotaServisi.RotaHesapla(basLat, basLon, hedLat, hedLon, bagliIptal.Token);
                            }
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }
            finally
            {
                if (rotaIptalleri.TryGetValue(aracId, out var mevcut) && ReferenceEquals(mevcut, bagliIptal))
                    rotaIptalleri.Remove(aracId);
                try { bagliIptal.Dispose(); } catch (ObjectDisposedException) { }
            }

            if (IsDisposed || tarayici.CoreWebView2 == null) return;

            string json = JsonSerializer.Serialize(new
            {
                istekId,
                aracId,
                yonlendirme,
                hedefLat = hedLat,
                hedefLon = hedLon,
                hedefEtiket,
                basarili = sonuc.Basarili,
                hata = sonuc.Hata,
                guncelStatus,
                guncelStatusText,
                guncelRenk,
                noktalar = sonuc.Noktalar,
                kumulatifGercekSureS = sonuc.KumulatifGercekSureS,
                kumulatifMesafeM = sonuc.KumulatifMesafeM,
                mesafeMetre = sonuc.MesafeMetre,
                gercekSureSaniye = sonuc.GercekSureSaniye,
                simulasyonSureSaniye = sonuc.SimulasyonSureSaniye,
                baslangicYolSapmaM = sonuc.BaslangicYolSapmaM,
                hedefYolSapmaM = sonuc.HedefYolSapmaM
            });

            try
            {
                await tarayici.CoreWebView2.ExecuteScriptAsync($"osrmRotaYaniti({json});");
            }
            catch (Exception ex) when (ex is ObjectDisposedException or InvalidOperationException
                                       or System.Runtime.InteropServices.COMException)
            {
            }
        }

        // Akışa bağlanır, kopan bağlantıyı 5 saniye sonra yeniden kurar; pencere kapanınca durur
        private async Task CanliDongu()
        {
            CancellationToken iptal = canliIptal.Token;
            while (!iptal.IsCancellationRequested)
            {
                try
                {
                    canliAkisDurumu = "Canlı konum akışına bağlanılıyor...";
                    CanliDurumMetniniGuncelle();
                    await ApiIstemcisi.CanliKonumlariDinle(PaketiGoster, iptal);
                    if (iptal.IsCancellationRequested) return;
                    canliAkisDurumu = "Bağlantı kapandı, yeniden bağlanılıyor...";
                    CanliDurumMetniniGuncelle();
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (ApiHatasi h) when (ApiIstemcisi.CanliTakipYokMu(h))
                {
                    canliAkisDurumu = "Canlı takip bu sunucuda henüz yok (backend güncellemesi yayına alınmamış).";
                    CanliDurumMetniniGuncelle();
                    return;
                }
                catch (Exception ex) when (ex is ObjectDisposedException or InvalidOperationException
                                           or System.Runtime.InteropServices.COMException)
                {
                    // Pencere kapanırken WebView2'ye yazılmaya çalışıldı
                    return;
                }
                catch (Exception ex) when (ex is ApiHatasi or HttpRequestException or IOException)
                {
                    if (IsDisposed) return;
                    canliAkisDurumu = "Bağlantı koptu, 5 sn sonra yeniden denenecek...";
                    CanliDurumMetniniGuncelle();
                }

                try { await Task.Delay(5000, iptal); }
                catch (OperationCanceledException) { return; }
            }
        }

        private void CanliDurumMetniniGuncelle()
        {
            if (IsDisposed) return;
            var simParcalari = new List<string>();
            if (aktifSimSayisi > 0) simParcalari.Add($"{aktifSimSayisi} simülasyon aktif");
            if (duraklatilanSimSayisi > 0) simParcalari.Add($"{duraklatilanSimSayisi} duraklatıldı");
            if (ulasanSimSayisi > 0) simParcalari.Add($"{ulasanSimSayisi} hedefe ulaştı");
            string simEk = simParcalari.Count > 0 ? "  ·  " + string.Join(", ", simParcalari) : "";

            if (canliVeriGeldi && canliAkisDurumu == "canli")
            {
                rozetDurum.StilAyarla("Canlı", Tema.BasariYumusak, Color.FromArgb(21, 128, 61), Tema.BasariKenarlik, Tema.Basari);
                string konumsuzEk = konumsuzAracSayisi > 0 ? $"  ·  {konumsuzAracSayisi} araç konumsuz" : "";
                lblSecim.Text = $"{sonAracSayisi} araç{konumsuzEk}{simEk}  ·  son güncelleme {sonGuncelleme:HH:mm:ss}";
            }
            else
            {
                rozetDurum.StilAyarla("Bağlantı", Tema.AmberYumusak, Color.FromArgb(180, 83, 9), Tema.AmberKenarlik, Tema.Amber);
                lblSecim.Text = canliAkisDurumu + simEk;
            }
        }

        // Hız bilgisi varsa hız, yoksa konumun ne kadar önce güncellendiği gösterilir
        private static string CanliEk(CanliKonum k)
        {
            if (k.SpeedKmh > 0) return string.Create(CultureInfo.CurrentCulture, $"{k.SpeedKmh:0} km/s");
            TimeSpan gecen = DateTimeOffset.Now - k.Timestamp;
            if (gecen.TotalMinutes < 1) return "az önce";
            if (gecen.TotalHours < 1) return $"{(int)gecen.TotalMinutes} dk önce";
            if (gecen.TotalDays < 1) return $"{(int)gecen.TotalHours} sa önce";
            return k.Timestamp.ToLocalTime().ToString("dd.MM HH:mm");
        }

        private async Task PaketiGoster(List<CanliKonum> paket)
        {
            if (IsDisposed || tarayici.CoreWebView2 == null) return;
            string json = JsonSerializer.Serialize(paket.Select(k => new
            {
                id = k.VehicleId,
                plate = k.Plate,
                status = k.Status,
                statusText = Etiketler.AracDurumu(k.Status),
                lat = k.Lat,
                lon = k.Lon,
                speedKmh = k.SpeedKmh,
                timestampIso = k.Timestamp.ToString("O"),
                ekMetin = CanliEk(k),
                etiket = $"{k.Plate} · {Etiketler.AracDurumu(k.Status)} · {CanliEk(k)}",
                renk = Etiketler.AracDurumRengi(k.Status)
            }));
            await tarayici.CoreWebView2.ExecuteScriptAsync($"canliGuncelle({json});");
            canliVeriGeldi = true;
            canliAkisDurumu = "canli";
            sonAracSayisi = paket.Count;
            sonGuncelleme = DateTime.Now;
            CanliDurumMetniniGuncelle();
        }

        // Tek nokta: konumu açar; iki nokta: ilk noktadan ikinciye yol tarifi açar
        private static void GoogleHaritalardaAc(IReadOnlyList<HaritaNoktasi> noktalar)
        {
            string Nokta(HaritaNoktasi n) => string.Create(CultureInfo.InvariantCulture, $"{n.Enlem:0.000000},{n.Boylam:0.000000}");
            string adres = noktalar.Count >= 2
                ? $"https://www.google.com/maps/dir/?api=1&origin={Nokta(noktalar[0])}&destination={Nokta(noktalar[1])}"
                : $"https://www.google.com/maps/search/?api=1&query={Nokta(noktalar[0])}";
            Process.Start(new ProcessStartInfo(adres) { UseShellExecute = true });
        }

        // Gömülü harita.html, leaflet.js ve leaflet.css dosyalarını yerel klasöre çıkarır
        private static void SayfaDosyalariniYaz(string klasor)
        {
            Directory.CreateDirectory(klasor);
            Assembly derleme = typeof(HaritaPenceresi).Assembly;
            foreach (string dosya in new[] { "harita.html", "leaflet.js", "leaflet.css" })
            {
                using Stream kaynak = derleme.GetManifestResourceStream("afad.Harita." + dosya)
                                      ?? throw new FileNotFoundException(dosya);
                using FileStream hedef = File.Create(Path.Combine(klasor, dosya));
                kaynak.CopyTo(hedef);
            }
        }

        private async void KonumGeldi(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            double enlem, boylam;
            try
            {
                using var belge = JsonDocument.Parse(e.WebMessageAsJson);
                enlem = belge.RootElement.GetProperty("lat").GetDouble();
                boylam = belge.RootElement.GetProperty("lon").GetDouble();
            }
            catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
            {
                return;
            }

            SeciliEnlem = enlem;
            SeciliBoylam = boylam;
            SeciliIl = null;
            Tema.ButonDurumu(btnKullan, false);
            string koordinat = KoordinatMetni(enlem, boylam);
            lblSecim.Text = $"Seçilen konum: {koordinat}  ·  il bulunuyor...";

            // Üst üste hızlı tıklamalarda yalnızca son seçimin sonucu yazılır
            int buIstek = ++istekNo;
            string? il = await IlBulucu.IlBul(enlem, boylam);
            if (buIstek != istekNo || IsDisposed) return;

            SeciliIl = il;
            lblSecim.Text = il != null
                ? $"Seçilen konum: {koordinat}  ·  {il}"
                : $"Seçilen konum: {koordinat}  ·  Türkiye sınırları dışında";
            Tema.ButonDurumu(btnKullan, il != null);
        }
    }
}
