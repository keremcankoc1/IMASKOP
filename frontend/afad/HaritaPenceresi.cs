using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Net.Http;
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

    // OpenStreetMap haritası (Leaflet) WebView2 içinde açılır. İki kullanım şekli vardır:
    //  - Seçim: kullanıcı tıklayarak iğne bırakır; seçilen koordinat ve il pencere kapanınca okunur.
    //  - Gösterim: verilen noktalar etiketleriyle gösterilir (ör. araç ve sevk konumu, aralarındaki mesafe).
    public sealed class HaritaPenceresi : Form
    {
        // Sayfa sanal bir https adresinden sunulur; harita karoları bu adresi "Referer" olarak görür
        private const string SanalAdres = "imaskop.harita";

        private readonly WebView2 tarayici;
        private readonly Label lblSecim;
        private readonly Button btnKullan = null!;
        private readonly double baslangicEnlem, baslangicBoylam;
        private readonly IReadOnlyList<HaritaNoktasi>? gosterilecek;
        private readonly bool canliMod;
        private readonly bool simulasyonMod;
        private readonly CancellationTokenSource canliIptal = new();
        private int istekNo;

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
                                bool canli = false, bool simulasyon = false)
        {
            gosterilecek = noktalar;
            canliMod = canli;
            simulasyonMod = simulasyon;

            Text = baslik;
            ClientSize = new Size(960, 640);
            MinimumSize = new Size(900, 520);
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            BackColor = Tema.ArkaPlan;
            Font = new Font("Segoe UI", 9.5F);

            tarayici = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = Tema.ArkaPlan };
            lblSecim = new Label
            {
                Text = bilgi,
                ForeColor = Tema.MetinAna,
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                Location = new Point(16, 19),
                Size = new Size(560, 22),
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
                btnKapat.DialogResult = DialogResult.Cancel;
                AltButonlariEkle(btnKapat);
                CancelButton = btnKapat;
                FormClosed += (s, e) => canliIptal.Cancel();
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

        // GET /api/vehicles/stream akışındaki araçları haritada canlı olarak izler.
        // simulasyon = true: aynı pencere ?mode=sim akışına bağlanır (sunucunun 3 hareketli sanal aracı)
        public static void CanliTakipAc(IWin32Window? sahip, bool simulasyon = false)
        {
            using var pencere = new HaritaPenceresi(simulasyon ? "Canlı Simülasyon" : "Canlı Araç Takibi",
                                                    "Harita yükleniyor...", null, canli: true, simulasyon: simulasyon);
            pencere.ShowDialog(sahip);
        }

        public static string KoordinatMetni(double enlem, double boylam) =>
            string.Create(CultureInfo.InvariantCulture, $"{enlem:0.0000}, {boylam:0.0000}");

        private void AltButonlariEkle(params Button[] sagdanSola)
        {
            Panel pnlAlt = new Panel { Dock = DockStyle.Bottom, Height = 58, BackColor = Tema.Panel };
            pnlAlt.Controls.Add(lblSecim);
            Tema.UstBarButonlariEkle(pnlAlt, sagdanSola);
            foreach (Button btn in sagdanSola) btn.Top = 10;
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
                    bool basladi = false;
                    tarayici.CoreWebView2.NavigationCompleted += async (s, e) =>
                    {
                        if (basladi) return;
                        basladi = true;
                        await CanliDongu();
                    };
                    tarayici.Source = new Uri($"https://{SanalAdres}/harita.html?mod=canli{(simulasyonMod ? "&sim=1" : "")}");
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

        // Akışa bağlanır, kopan bağlantıyı 5 saniye sonra yeniden kurar; pencere kapanınca durur
        private async Task CanliDongu()
        {
            CancellationToken iptal = canliIptal.Token;
            while (!iptal.IsCancellationRequested)
            {
                try
                {
                    lblSecim.Text = "Canlı konum akışına bağlanılıyor...";
                    await ApiIstemcisi.CanliKonumlariDinle(PaketiGoster, iptal, simulasyonMod);
                    if (iptal.IsCancellationRequested) return;
                    lblSecim.Text = "Bağlantı kapandı, yeniden bağlanılıyor...";
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (ApiHatasi h) when (ApiIstemcisi.CanliTakipYokMu(h))
                {
                    lblSecim.Text = "Canlı takip bu sunucuda henüz yok (backend güncellemesi yayına alınmamış).";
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
                    lblSecim.Text = "Bağlantı koptu, 5 saniye sonra yeniden denenecek...";
                }

                try { await Task.Delay(5000, iptal); }
                catch (OperationCanceledException) { return; }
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
                lat = k.Lat,
                lon = k.Lon,
                etiket = $"{k.Plate} · {Etiketler.AracDurumu(k.Status)} · {CanliEk(k)}",
                renk = Etiketler.AracDurumRengi(k.Status)
            }));
            await tarayici.CoreWebView2.ExecuteScriptAsync($"canliGuncelle({json});");
            lblSecim.Text = $"● {(simulasyonMod ? "Simülasyon (sanal araçlar)" : "Canlı")}  ·  {paket.Count} araç  ·  " +
                            $"son güncelleme {DateTime.Now:HH:mm:ss}";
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
