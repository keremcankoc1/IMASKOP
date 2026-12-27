using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace afad
{
    // API konumları enlem/boylam olarak tutar; kullanıcıya il adıyla seçtirip il adıyla gösteriyoruz.
    // Koordinatlar il merkezlerinin yaklaşık değerleridir (plaka kodu sırasıyla).
    public static class Sehirler
    {
        public static readonly (int Kod, string Ad, double Enlem, double Boylam)[] Liste = new (int, string, double, double)[]
        {
            (1, "Adana", 37.00, 35.32), (2, "Adıyaman", 37.76, 38.28), (3, "Afyonkarahisar", 38.76, 30.54),
            (4, "Ağrı", 39.72, 43.05), (5, "Amasya", 40.65, 35.83), (6, "Ankara", 39.93, 32.86),
            (7, "Antalya", 36.90, 30.70), (8, "Artvin", 41.18, 41.82), (9, "Aydın", 37.85, 27.85),
            (10, "Balıkesir", 39.65, 27.88), (11, "Bilecik", 40.14, 29.98), (12, "Bingöl", 38.88, 40.50),
            (13, "Bitlis", 38.40, 42.11), (14, "Bolu", 40.74, 31.61), (15, "Burdur", 37.72, 30.29),
            (16, "Bursa", 40.19, 29.06), (17, "Çanakkale", 40.15, 26.41), (18, "Çankırı", 40.60, 33.61),
            (19, "Çorum", 40.55, 34.95), (20, "Denizli", 37.78, 29.09), (21, "Diyarbakır", 37.91, 40.24),
            (22, "Edirne", 41.68, 26.56), (23, "Elazığ", 38.67, 39.22), (24, "Erzincan", 39.75, 39.49),
            (25, "Erzurum", 39.90, 41.27), (26, "Eskişehir", 39.78, 30.52), (27, "Gaziantep", 37.07, 37.38),
            (28, "Giresun", 40.91, 38.39), (29, "Gümüşhane", 40.46, 39.48), (30, "Hakkari", 37.58, 43.74),
            (31, "Hatay", 36.20, 36.16), (32, "Isparta", 37.76, 30.55), (33, "Mersin", 36.81, 34.64),
            (34, "İstanbul", 41.01, 28.98), (35, "İzmir", 38.42, 27.14), (36, "Kars", 40.60, 43.10),
            (37, "Kastamonu", 41.38, 33.78), (38, "Kayseri", 38.73, 35.48), (39, "Kırklareli", 41.73, 27.22),
            (40, "Kırşehir", 39.15, 34.16), (41, "Kocaeli", 40.77, 29.92), (42, "Konya", 37.87, 32.48),
            (43, "Kütahya", 39.42, 29.98), (44, "Malatya", 38.35, 38.31), (45, "Manisa", 38.61, 27.43),
            (46, "Kahramanmaraş", 37.58, 36.94), (47, "Mardin", 37.31, 40.74), (48, "Muğla", 37.22, 28.36),
            (49, "Muş", 38.75, 41.50), (50, "Nevşehir", 38.62, 34.71), (51, "Niğde", 37.97, 34.68),
            (52, "Ordu", 40.98, 37.88), (53, "Rize", 41.02, 40.52), (54, "Sakarya", 40.78, 30.40),
            (55, "Samsun", 41.29, 36.33), (56, "Siirt", 37.93, 41.94), (57, "Sinop", 42.03, 35.15),
            (58, "Sivas", 39.75, 37.02), (59, "Tekirdağ", 40.98, 27.51), (60, "Tokat", 40.31, 36.55),
            (61, "Trabzon", 41.00, 39.72), (62, "Tunceli", 39.11, 39.55), (63, "Şanlıurfa", 37.16, 38.79),
            (64, "Uşak", 38.68, 29.41), (65, "Van", 38.50, 43.38), (66, "Yozgat", 39.82, 34.81),
            (67, "Zonguldak", 41.45, 31.79), (68, "Aksaray", 38.37, 34.03), (69, "Bayburt", 40.26, 40.23),
            (70, "Karaman", 37.18, 33.22), (71, "Kırıkkale", 39.85, 33.51), (72, "Batman", 37.88, 41.13),
            (73, "Şırnak", 37.52, 42.46), (74, "Bartın", 41.63, 32.34), (75, "Ardahan", 41.11, 42.70),
            (76, "Iğdır", 39.92, 44.05), (77, "Yalova", 40.65, 29.27), (78, "Karabük", 41.20, 32.62),
            (79, "Kilis", 36.72, 37.12), (80, "Osmaniye", 37.07, 36.25), (81, "Düzce", 40.84, 31.16),
        };

        public const string ElleGir = "Koordinatı elle gir";

        private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

        public static string? KoddanAd(int kod) => Liste.FirstOrDefault(s => s.Kod == kod).Ad;

        // Koordinatın ilini verir. Haritadan seçilip il servisiyle doğrulanmış koordinatlar önbellekten gelir;
        // diğerleri en yakın il merkezine göre "≈ İl" olarak gösterilir (Türkiye dışı ise koordinat yazılır).
        public static string Adi(double? enlem, double? boylam)
        {
            if (enlem == null || boylam == null) return "-";

            string? kayitli = IlBulucu.OnbellektenBul(enlem.Value, boylam.Value);
            if (kayitli != null) return kayitli;

            var (ad, mesafe) = EnYakinIl(enlem.Value, boylam.Value);
            if (mesafe > 150) return $"{enlem.Value:0.00}, {boylam.Value:0.00}";
            return mesafe < 5 ? ad : "≈ " + ad;
        }

        public static (string Ad, double MesafeKm) EnYakinIl(double enlem, double boylam)
        {
            var enYakin = Liste.MinBy(s => MesafeKm(enlem, boylam, s.Enlem, s.Boylam));
            return (enYakin.Ad, MesafeKm(enlem, boylam, enYakin.Enlem, enYakin.Boylam));
        }

        public static double MesafeKm(double enlem1, double boylam1, double enlem2, double boylam2)
        {
            double r = 6371;
            double dEnlem = (enlem2 - enlem1) * Math.PI / 180;
            double dBoylam = (boylam2 - boylam1) * Math.PI / 180;
            double a = Math.Sin(dEnlem / 2) * Math.Sin(dEnlem / 2) +
                       Math.Cos(enlem1 * Math.PI / 180) * Math.Cos(enlem2 * Math.PI / 180) *
                       Math.Sin(dBoylam / 2) * Math.Sin(dBoylam / 2);
            return r * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        }

        // İl listesi (alfabetik) + "elle gir" seçeneği. İl seçilince merkez koordinatı kutulara yazılır.
        // Harita butonu verilirse haritadan işaretlenen nokta kutulara yazılır ve il adı listede seçilir.
        public static void SecimKutusunuBagla(ComboBox cmb, NumericUpDown nudEnlem, NumericUpDown nudBoylam,
                                              Button? haritaButonu = null, string varsayilan = "Ankara")
        {
            bool haritadanYaziliyor = false;

            cmb.Items.Clear();
            foreach (var s in Liste.OrderBy(s => s.Ad, StringComparer.Create(Tr, false))) cmb.Items.Add(s.Ad);
            cmb.Items.Add(ElleGir);
            cmb.MaxDropDownItems = 15;

            cmb.SelectedIndexChanged += (s, e) =>
            {
                bool elle = cmb.SelectedItem?.ToString() == ElleGir;
                nudEnlem.Enabled = elle;
                nudBoylam.Enabled = elle;
                if (elle || haritadanYaziliyor) return;

                var sehir = Liste.FirstOrDefault(x => x.Ad == cmb.SelectedItem?.ToString());
                if (sehir.Ad == null) return;
                nudEnlem.Value = (decimal)sehir.Enlem;
                nudBoylam.Value = (decimal)sehir.Boylam;
            };

            if (haritaButonu != null)
            {
                haritaButonu.Click += (s, e) =>
                {
                    using var harita = new HaritaPenceresi((double)nudEnlem.Value, (double)nudBoylam.Value);
                    if (harita.ShowDialog(cmb.FindForm()) != DialogResult.OK || harita.SeciliEnlem == null) return;

                    haritadanYaziliyor = true;
                    try
                    {
                        nudEnlem.Value = Math.Round((decimal)harita.SeciliEnlem.Value, 4);
                        nudBoylam.Value = Math.Round((decimal)harita.SeciliBoylam!.Value, 4);
                        // Haritadan seçilen noktanın ili listede gösterilir; koordinat ise işaretlenen nokta olarak kalır
                        cmb.SelectedItem = harita.SeciliIl != null && cmb.Items.Contains(harita.SeciliIl)
                            ? harita.SeciliIl
                            : ElleGir;
                    }
                    finally
                    {
                        haritadanYaziliyor = false;
                    }
                };
            }

            cmb.SelectedItem = varsayilan;
        }
    }

    // Koordinattan ili bulur (ters coğrafi kodlama). OpenStreetMap Nominatim servisini kullanır;
    // servise ulaşılamazsa en yakın il merkezine göre tahmin eder. Bulunan iller bu bilgisayarda saklanır.
    public static class IlBulucu
    {
        private static readonly HttpClient http = YeniIstemci();
        private static readonly Dictionary<string, string> onbellek = new();
        private static readonly string onbellekDosyasi = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "IMASKOP", "il-onbellegi.txt");
        private static bool yuklendi;

        private static HttpClient YeniIstemci()
        {
            var istemci = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            // Nominatim kullanım koşulları uygulamayı tanıtan bir User-Agent ister
            istemci.DefaultRequestHeaders.UserAgent.ParseAdd("IMASKOP-Masaustu/1.0 (AFAD arac sevk ogrenci projesi)");
            istemci.DefaultRequestHeaders.AcceptLanguage.ParseAdd("tr");
            return istemci;
        }

        private static string Anahtar(double enlem, double boylam) =>
            string.Create(CultureInfo.InvariantCulture, $"{enlem:0.0000};{boylam:0.0000}");

        public static string? OnbellektenBul(double enlem, double boylam)
        {
            OnbellegiYukle();
            return onbellek.TryGetValue(Anahtar(enlem, boylam), out var il) ? il : null;
        }

        // Türkiye içinde ise il adını, dışında ise null döndürür
        public static async Task<string?> IlBul(double enlem, double boylam)
        {
            string? kayitli = OnbellektenBul(enlem, boylam);
            if (kayitli != null) return kayitli;

            string? il = null;
            bool servisYanitVerdi = false;
            try
            {
                string url = string.Create(CultureInfo.InvariantCulture,
                    $"https://nominatim.openstreetmap.org/reverse?format=jsonv2&zoom=8&addressdetails=1&accept-language=tr&lat={enlem:0.000000}&lon={boylam:0.000000}");
                using var yanit = await http.GetAsync(url);
                if (yanit.IsSuccessStatusCode)
                {
                    servisYanitVerdi = true;
                    using var belge = JsonDocument.Parse(await yanit.Content.ReadAsStringAsync());
                    il = AdrestenIl(belge.RootElement);
                }
            }
            catch (HttpRequestException) { }
            catch (TaskCanceledException) { }
            catch (JsonException) { }

            if (il != null)
            {
                Kaydet(enlem, boylam, il);
                return il;
            }

            // Servis "Türkiye dışı" dediyse il yok; servise ulaşılamadıysa en yakın il merkezini tahmin et
            if (servisYanitVerdi) return null;
            var (ad, mesafe) = Sehirler.EnYakinIl(enlem, boylam);
            return mesafe <= 150 ? ad : null;
        }

        private static string? AdrestenIl(JsonElement kok)
        {
            if (!kok.TryGetProperty("address", out var adres)) return null;
            if (adres.TryGetProperty("country_code", out var ulke) && ulke.GetString() != "tr") return null;

            // En güvenilir alan: "TR-46" biçimindeki il (plaka) kodu
            if (adres.TryGetProperty("ISO3166-2-lvl4", out var iso) &&
                iso.GetString() is string kod && kod.StartsWith("TR-") &&
                int.TryParse(kod[3..], out int plaka) && Sehirler.KoddanAd(plaka) is string koddanAd)
                return koddanAd;

            foreach (string alan in new[] { "province", "state" })
            {
                if (adres.TryGetProperty(alan, out var deger) && deger.GetString() is string ad)
                {
                    ad = ad.Replace(" İli", "").Trim();
                    var eslesen = Sehirler.Liste.FirstOrDefault(s => string.Equals(s.Ad, ad, StringComparison.CurrentCultureIgnoreCase));
                    if (eslesen.Ad != null) return eslesen.Ad;
                }
            }
            return null;
        }

        private static void OnbellegiYukle()
        {
            if (yuklendi) return;
            yuklendi = true;
            try
            {
                if (!File.Exists(onbellekDosyasi)) return;
                foreach (string satir in File.ReadAllLines(onbellekDosyasi))
                {
                    string[] p = satir.Split(';');
                    if (p.Length == 3) onbellek[p[0] + ";" + p[1]] = p[2];
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static void Kaydet(double enlem, double boylam, string il)
        {
            OnbellegiYukle();
            string anahtar = Anahtar(enlem, boylam);
            if (onbellek.ContainsKey(anahtar)) return;
            onbellek[anahtar] = il;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(onbellekDosyasi)!);
                File.AppendAllLines(onbellekDosyasi, new[] { anahtar + ";" + il });
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
