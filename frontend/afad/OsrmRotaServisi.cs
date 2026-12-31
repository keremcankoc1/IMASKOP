using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace afad
{
    public sealed class OsrmRotaSonucu
    {
        public bool Basarili { get; init; }
        public string? Hata { get; init; }
        public List<double[]> Noktalar { get; init; } = new();              // [lat, lon]
        public List<double> KumulatifGercekSureS { get; init; } = new();    // 0 .. GercekSureSaniye
        public List<double> KumulatifMesafeM { get; init; } = new();        // 0 .. MesafeMetre
        public double MesafeMetre { get; init; }
        public double GercekSureSaniye { get; init; }
        public double SimulasyonSureSaniye { get; init; }
        public double BaslangicYolSapmaM { get; init; }
        public double HedefYolSapmaM { get; init; }
    }

    // OSRM genel karayolu yönlendirme servisi üzerinden gerçek yol geometrisi ve segment sürelerini alır.
    // Tamamen istemci tarafında çalışır; veritabanına yazmaz.
    public static class OsrmRotaServisi
    {
        private const double MinMesafeMetre = 50.0;
        private const double MaksYolSapmaMetre = 5000.0;

        private static readonly HttpClient http = YeniIstemci();

        private static HttpClient YeniIstemci()
        {
            var istemci = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            istemci.DefaultRequestHeaders.UserAgent.ParseAdd("IMASKOP-Masaustu/1.0 (AFAD arac sevk projesi)");
            istemci.DefaultRequestHeaders.Accept.ParseAdd("application/json");
            return istemci;
        }

        // Gerçek yol süresine göre ortalama 2-5 dakika (120-300 sn) arası uyarlamalı simülasyon süresi hesaplar.
        // 2 dakikadan kısa gerçek sürüşlerde zaman yapay olarak yavaşlatılmaz (1x gerçek zaman, min 15 sn).
        public static double SimulasyonSuresiHesapla(double gercekSureSaniye)
        {
            if (double.IsNaN(gercekSureSaniye) || double.IsInfinity(gercekSureSaniye) || gercekSureSaniye <= 0)
                return 120.0;
            if (gercekSureSaniye <= 120.0)
                return Math.Max(15.0, Math.Round(gercekSureSaniye));

            // 2 dk (120 sn) .. 14 saat (50400 sn) arası gerçek yol süresini logaritmik olarak 2-5 dk'ya eşler
            double t = (Math.Log(gercekSureSaniye) - Math.Log(120.0)) / (Math.Log(50400.0) - Math.Log(120.0));
            t = Math.Clamp(t, 0.0, 1.0);
            return Math.Round(120.0 + t * 180.0);
        }

        public static async Task<OsrmRotaSonucu> RotaHesapla(
            double baslangicEnlem, double baslangicBoylam,
            double hedefEnlem, double hedefBoylam,
            CancellationToken iptal)
        {
            if (!GecerliKoordinat(baslangicEnlem, baslangicBoylam) || !GecerliKoordinat(hedefEnlem, hedefBoylam))
                return HataSonucu("Geçersiz koordinat değeri.");

            double kusUcusuM = Sehirler.MesafeKm(baslangicEnlem, baslangicBoylam, hedefEnlem, hedefBoylam) * 1000.0;
            if (kusUcusuM < MinMesafeMetre)
                return HataSonucu("Hedef mevcut araç konumuna çok yakın (en az 50 m uzaklıkta bir nokta seçin).");

            string url = string.Create(CultureInfo.InvariantCulture,
                $"https://router.project-osrm.org/route/v1/driving/{baslangicBoylam:0.000000},{baslangicEnlem:0.000000};{hedefBoylam:0.000000},{hedefEnlem:0.000000}?overview=full&geometries=geojson&annotations=duration,distance");

            HttpResponseMessage yanit;
            try
            {
                yanit = await http.GetAsync(url, iptal);
            }
            catch (OperationCanceledException) when (iptal.IsCancellationRequested)
            {
                throw;
            }
            catch (TaskCanceledException)
            {
                return HataSonucu("OSRM rota sunucusu zamanında yanıt vermedi. Lütfen tekrar deneyin.");
            }
            catch (HttpRequestException)
            {
                return HataSonucu("OSRM rota sunucusuna ulaşılamadı. İnternet bağlantınızı kontrol edin.");
            }

            using (yanit)
            {
                if (yanit.StatusCode == HttpStatusCode.TooManyRequests)
                    return HataSonucu("OSRM rota sunucusu geçici olarak yoğun. Birkaç saniye sonra tekrar deneyin.");

                string icerik;
                try
                {
                    icerik = await yanit.Content.ReadAsStringAsync(iptal);
                }
                catch (OperationCanceledException) when (iptal.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception)
                {
                    return HataSonucu("OSRM yanıtı okunamadı. Lütfen tekrar deneyin.");
                }

                if (!yanit.IsSuccessStatusCode)
                {
                    // OSRM bazen 400 ile NoRoute / NoSegment JSON gövdesi döndürür
                    string? osrmKodu = OsrmKoduOku(icerik);
                    if (osrmKodu is "NoRoute" or "NoSegment")
                        return HataSonucu("Bu iki nokta arasında karayolu rotası bulunamadı. Karayoluna yakın başka bir hedef seçin.");
                    return HataSonucu($"OSRM rota sunucusu hata döndürdü ({(int)yanit.StatusCode}).");
                }

                return YanitiCozumle(icerik);
            }
        }

        private static OsrmRotaSonucu YanitiCozumle(string icerik)
        {
            try
            {
                using var belge = JsonDocument.Parse(icerik);
                var kok = belge.RootElement;

                string kod = kok.TryGetProperty("code", out var kodEl) ? (kodEl.GetString() ?? "") : "";
                if (kod != "Ok")
                {
                    if (kod is "NoRoute" or "NoSegment")
                        return HataSonucu("Bu iki nokta arasında karayolu rotası bulunamadı. Karayoluna yakın başka bir hedef seçin.");
                    return HataSonucu("Rota hesaplanamadı (" + (string.IsNullOrEmpty(kod) ? "bilinmeyen yanıt" : kod) + ").");
                }

                double baslangicSapma = 0, hedefSapma = 0;
                if (kok.TryGetProperty("waypoints", out var wpEl) && wpEl.ValueKind == JsonValueKind.Array)
                {
                    if (wpEl.GetArrayLength() >= 1 && wpEl[0].TryGetProperty("distance", out var d0))
                        baslangicSapma = d0.GetDouble();
                    if (wpEl.GetArrayLength() >= 2 && wpEl[1].TryGetProperty("distance", out var d1))
                        hedefSapma = d1.GetDouble();
                }

                if (hedefSapma > MaksYolSapmaMetre)
                {
                    double km = Math.Round(hedefSapma / 1000.0, 1);
                    return HataSonucu(string.Create(CultureInfo.CurrentCulture,
                        $"Seçilen hedefe yakın karayolu bulunamadı (en yakın yol {km:0.0} km uzakta). Kara üzerinde bir nokta seçin."));
                }
                if (baslangicSapma > MaksYolSapmaMetre)
                    return HataSonucu("Aracın bulunduğu konuma yakın karayolu bulunamadı.");

                if (!kok.TryGetProperty("routes", out var rotalar) || rotalar.ValueKind != JsonValueKind.Array || rotalar.GetArrayLength() == 0)
                    return HataSonucu("Bu iki nokta arasında karayolu rotası bulunamadı.");

                var rota = rotalar[0];
                double mesafeM = rota.TryGetProperty("distance", out var mesEl) ? mesEl.GetDouble() : 0;
                double gercekSureS = rota.TryGetProperty("duration", out var surEl) ? surEl.GetDouble() : 0;

                if (mesafeM < MinMesafeMetre)
                    return HataSonucu("Hedef yol üzerinde mevcut konuma çok yakın (en az 50 m uzaklıkta bir hedef seçin).");

                if (!rota.TryGetProperty("geometry", out var geom) ||
                    !geom.TryGetProperty("coordinates", out var koordEl) ||
                    koordEl.ValueKind != JsonValueKind.Array ||
                    koordEl.GetArrayLength() < 2)
                {
                    return HataSonucu("OSRM rota geometrisi eksik döndü.");
                }

                int n = koordEl.GetArrayLength();
                var noktalar = new List<double[]>(n);
                foreach (var p in koordEl.EnumerateArray())
                {
                    if (p.GetArrayLength() < 2) continue;
                    // GeoJSON sırası [boylam, enlem] -> Leaflet sırası [enlem, boylam]
                    double lon = p[0].GetDouble();
                    double lat = p[1].GetDouble();
                    noktalar.Add(new[] { lat, lon });
                }

                if (noktalar.Count < 2)
                    return HataSonucu("OSRM rota noktaları yetersiz.");

                // Segment bazlı gerçek yol sürelerini ve mesafelerini oku (otoyol/şehir içi hız farkları için)
                List<double>? adimSureleri = null;
                List<double>? adimMesafeleri = null;
                if (rota.TryGetProperty("legs", out var legs) && legs.ValueKind == JsonValueKind.Array && legs.GetArrayLength() > 0)
                {
                    var leg0 = legs[0];
                    if (leg0.TryGetProperty("annotation", out var ann) && ann.ValueKind == JsonValueKind.Object)
                    {
                        if (ann.TryGetProperty("duration", out var dArr) && dArr.ValueKind == JsonValueKind.Array && dArr.GetArrayLength() == noktalar.Count - 1)
                        {
                            adimSureleri = new List<double>(noktalar.Count - 1);
                            foreach (var v in dArr.EnumerateArray()) adimSureleri.Add(Math.Max(0.0, v.GetDouble()));
                        }
                        if (ann.TryGetProperty("distance", out var mArr) && mArr.ValueKind == JsonValueKind.Array && mArr.GetArrayLength() == noktalar.Count - 1)
                        {
                            adimMesafeleri = new List<double>(noktalar.Count - 1);
                            foreach (var v in mArr.EnumerateArray()) adimMesafeleri.Add(Math.Max(0.0, v.GetDouble()));
                        }
                    }
                }

                var kumMesafe = new List<double>(noktalar.Count) { 0.0 };
                double toplamMesafe = 0.0;
                for (int i = 0; i < noktalar.Count - 1; i++)
                {
                    double segM = adimMesafeleri != null
                        ? adimMesafeleri[i]
                        : Sehirler.MesafeKm(noktalar[i][0], noktalar[i][1], noktalar[i + 1][0], noktalar[i + 1][1]) * 1000.0;
                    toplamMesafe += Math.Max(0.0, segM);
                    kumMesafe.Add(toplamMesafe);
                }

                double finalMesafeM = mesafeM > 0 ? mesafeM : toplamMesafe;
                double finalSureS = gercekSureS > 0 ? gercekSureS : Math.Max(30.0, finalMesafeM / 16.67); // ~60 km/s yedek

                var kumSure = new List<double>(noktalar.Count) { 0.0 };
                double annToplamSure = 0.0;
                if (adimSureleri != null)
                {
                    foreach (double s in adimSureleri) annToplamSure += s;
                }

                if (adimSureleri != null && annToplamSure > 0.5)
                {
                    // Segment sürelerini rota toplam süresine ölçekle (tutarlılık garantisi)
                    double olcek = finalSureS / annToplamSure;
                    double biriken = 0.0;
                    for (int i = 0; i < adimSureleri.Count; i++)
                    {
                        biriken += adimSureleri[i] * olcek;
                        kumSure.Add(biriken);
                    }
                    kumSure[^1] = finalSureS;
                }
                else
                {
                    // Annotation yoksa mesafe oranlı dağıtım
                    double payda = toplamMesafe > 0 ? toplamMesafe : (noktalar.Count - 1);
                    for (int i = 1; i < noktalar.Count; i++)
                    {
                        double oran = toplamMesafe > 0 ? (kumMesafe[i] / payda) : ((double)i / payda);
                        kumSure.Add(oran * finalSureS);
                    }
                    kumSure[^1] = finalSureS;
                }

                // Mesafe dizisini de toplam rota mesafesine hizala
                if (toplamMesafe > 0 && Math.Abs(toplamMesafe - finalMesafeM) > 1.0)
                {
                    double mOlcek = finalMesafeM / toplamMesafe;
                    for (int i = 1; i < kumMesafe.Count; i++) kumMesafe[i] *= mOlcek;
                    kumMesafe[^1] = finalMesafeM;
                }

                double simSureS = SimulasyonSuresiHesapla(finalSureS);

                return new OsrmRotaSonucu
                {
                    Basarili = true,
                    Noktalar = noktalar,
                    KumulatifGercekSureS = kumSure,
                    KumulatifMesafeM = kumMesafe,
                    MesafeMetre = finalMesafeM,
                    GercekSureSaniye = finalSureS,
                    SimulasyonSureSaniye = simSureS,
                    BaslangicYolSapmaM = baslangicSapma,
                    HedefYolSapmaM = hedefSapma
                };
            }
            catch (JsonException)
            {
                return HataSonucu("OSRM rota yanıtı çözümlenemedi.");
            }
        }

        private static string? OsrmKoduOku(string icerik)
        {
            try
            {
                using var belge = JsonDocument.Parse(icerik);
                return belge.RootElement.TryGetProperty("code", out var c) ? c.GetString() : null;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static bool GecerliKoordinat(double enlem, double boylam) =>
            !double.IsNaN(enlem) && !double.IsInfinity(enlem) && enlem >= -90 && enlem <= 90 &&
            !double.IsNaN(boylam) && !double.IsInfinity(boylam) && boylam >= -180 && boylam <= 180;

        private static OsrmRotaSonucu HataSonucu(string mesaj) => new() { Basarili = false, Hata = mesaj };
    }
}
