using System;
using System.Drawing;
using System.Windows.Forms;

namespace afad
{
    // Firmaya AFAD'dan gelen sevk talepleri:
    //   1) PENDING: Araç AVAILABLE ise Firma onaylar (CONFIRMED + araç RESERVED) veya reddeder (CANCELLED).
    //   2) CONFIRMED + RESERVED: Firma "Sevk Et (Yola Çıkar)" ile aracı EN_ROUTE (Yolda) durumuna geçirir.
    //   3) CONFIRMED + EN_ROUTE: Firma "Sahaya Ulaştı (Görevde)" ile IN_USE durumuna geçirebilir veya görevi tamamlar.
    //   4) CONFIRMED: Görev bitince "Görevi Tamamla" -> COMPLETED ve araç tekrar AVAILABLE olur.
    public partial class FirmaRezervasyonPenceresi : RezervasyonEkrani
    {
        private readonly Button btnSevkDurumu;
        private readonly Button btnGorevTamamla;
        private readonly Button btnIptal;

        public FirmaRezervasyonPenceresi()
        {
            InitializeComponent();

            btnFirmaGeriDon = Tema.Buton("← Araç Paneline Dön", Tema.IkincilButon, 175, 36);
            btnFirmaGeriDon.Click += btnFirmaGeriDon_Click;

            // 1) POST /api/reservations/{id}/confirm (PENDING -> CONFIRMED, araç -> RESERVED)
            btnRezervasyonOnayla = Tema.Buton("Talebi Onayla", Tema.Basari, 298, 36);
            btnRezervasyonOnayla.Click += btnRezervasyonOnayla_Click;

            // 2) PATCH /api/vehicles/{id}/status (RESERVED -> EN_ROUTE -> IN_USE)
            btnSevkDurumu = Tema.Buton("Sevk Et (Yola Çıkar)", Tema.Amber, 298, 36);
            btnSevkDurumu.Click += BtnSevkDurumu_Click;

            // 3) POST /api/reservations/{id}/complete (CONFIRMED -> COMPLETED, araç -> AVAILABLE)
            btnGorevTamamla = Tema.Buton("Görevi Tamamla", Tema.AnaVurgu, 298, 36);
            btnGorevTamamla.Click += BtnGorevTamamla_Click;

            // 4) POST /api/reservations/{id}/cancel (PENDING -> Reddet / CONFIRMED -> İptal Et)
            btnIptal = Tema.YumusakButon("Talebi Reddet", Tema.TehlikeYumusak, Tema.Tehlike, Tema.TehlikeKenarlik, 298, 36);
            btnIptal.Click += BtnIptal_Click;

            string ad = ApiIstemcisi.AktifKullanici?.Name ?? "Firma";
            EkraniKur(
                "Firma - AFAD Sevk Talepleri",
                $"FİRMA | {ad}",
                new[] { btnFirmaGeriDon },
                "AFAD'dan Gelen Sevk Talepleri",
                new[] { btnRezervasyonOnayla, btnSevkDurumu, btnGorevTamamla, btnIptal },
                "Akış: Talep Onayla (Rezerve) → Sevk Et (Yolda) → Görevi Tamamla (Müsait).",
                sevkKonumuGoster: false);
        }

        protected override void ButonlariGuncelle(Rezervasyon? secili)
        {
            string durum = secili?.Status ?? "";
            Arac? arac = SeciliArac(secili);
            string aracDurumu = arac?.Status ?? "";

            bool onaylanabilir = durum == "PENDING" && arac != null && aracDurumu == "AVAILABLE";
            bool yolaCikarilabilir = durum == "CONFIRMED" && arac != null && aracDurumu == "RESERVED";
            bool sahayaGecilebilir = durum == "CONFIRMED" && arac != null && aracDurumu == "EN_ROUTE";
            bool tamamlanabilir = durum == "CONFIRMED";
            bool redIptalEdilebilir = durum == "PENDING" || durum == "CONFIRMED";

            Tema.ButonDurumu(btnRezervasyonOnayla, onaylanabilir);

            if (sahayaGecilebilir)
            {
                btnSevkDurumu.Text = "Sahaya Ulaştı (Görevde)";
                Tema.ButonDurumu(btnSevkDurumu, true);
            }
            else if (durum == "CONFIRMED" && aracDurumu == "IN_USE")
            {
                btnSevkDurumu.Text = "Araç Sahada (Kullanımda)";
                Tema.ButonDurumu(btnSevkDurumu, false);
            }
            else
            {
                btnSevkDurumu.Text = "Sevk Et (Yola Çıkar)";
                Tema.ButonDurumu(btnSevkDurumu, yolaCikarilabilir);
            }

            Tema.ButonDurumu(btnGorevTamamla, tamamlanabilir);

            btnIptal.Text = durum == "CONFIRMED" ? "Sevki İptal Et" : "Talebi Reddet";
            Tema.ButonDurumu(btnIptal, redIptalEdilebilir);

            // Seçili kayda göre durum / uygunluk rehberi
            if (secili == null)
            {
                LblDurumNotu.Text = "";
                LblDurumNotu.ForeColor = Tema.MetinSoluk;
            }
            else if (durum == "PENDING")
            {
                if (arac == null)
                {
                    LblDurumNotu.Text = "Araç bilgisi bulunamadı; talep reddedilebilir.";
                    LblDurumNotu.ForeColor = Tema.Tehlike;
                }
                else if (aracDurumu != "AVAILABLE")
                {
                    LblDurumNotu.Text = $"Araç şu an {Etiketler.AracDurumu(aracDurumu)} — onaylanamaz, reddedilebilir.";
                    LblDurumNotu.ForeColor = Tema.Tehlike;
                }
                else
                {
                    LblDurumNotu.Text = "Araç müsait. Onaylayabilir veya reddedebilirsiniz.";
                    LblDurumNotu.ForeColor = Tema.Basari;
                }
            }
            else if (durum == "CONFIRMED")
            {
                LblDurumNotu.ForeColor = Tema.AnaVurgu;
                LblDurumNotu.Text = aracDurumu switch
                {
                    "RESERVED" => "Onaylandı — yola çıkarmak için “Sevk Et (Yola Çıkar)” butonuna basın.",
                    "EN_ROUTE" => "Araç yolda. Sahaya ulaşınca işaretleyebilir veya görevi tamamlayabilirsiniz.",
                    "IN_USE" => "Araç görevde. Sevk bitince “Görevi Tamamla” ile aracı müsait yapın.",
                    _ => "Rezervasyon onaylı durumda."
                };
            }
            else
            {
                LblDurumNotu.Text = "";
                LblDurumNotu.ForeColor = Tema.MetinSoluk;
            }
        }

        private async void btnRezervasyonOnayla_Click(object? sender, EventArgs e)
        {
            Rezervasyon? r = SeciliRezervasyon();
            if (r == null) return;

            if (MessageBox.Show(
                "Seçili AFAD talebini onaylamak istiyor musunuz?\n(Araç “Rezerve” durumuna alınacaktır.)",
                "Talep Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            bool basarili = await IslemYap(btnRezervasyonOnayla, async () =>
            {
                // Onaylamadan önce aracın güncel durumunu sunucudan canlı doğrula
                Arac guncel = await ApiIstemcisi.AracGetir(r.VehicleId);
                if (guncel.Status != "AVAILABLE")
                    throw new InvalidOperationException(
                        $"{guncel.Plate} plakalı araç şu an “{Etiketler.AracDurumu(guncel.Status)}” durumunda olduğu için talep onaylanamaz.");

                await ApiIstemcisi.RezervasyonuOnayla(r.Id);
            });

            if (basarili)
                Tema.Bilgi("Talep onaylandı ve araç “Rezerve” durumuna alındı.\nAracı yola çıkarmak için “Sevk Et (Yola Çıkar)” butonuna basabilirsiniz.");

            await VerileriYenile();
        }

        private async void BtnSevkDurumu_Click(object? sender, EventArgs e)
        {
            Rezervasyon? r = SeciliRezervasyon();
            Arac? arac = SeciliArac(r);
            if (r == null || arac == null || r.Status != "CONFIRMED") return;

            bool yolaCikar = arac.Status == "RESERVED";
            string hedefKod = yolaCikar ? "EN_ROUTE" : "IN_USE";
            string hedefAd = Etiketler.AracDurumu(hedefKod);
            string soru = yolaCikar
                ? $"{arac.Plate} plakalı araç AFAD sevk noktasına doğru yola çıkarılsın mı?\n(Araç durumu “Yolda” olarak güncellenecektir.)"
                : $"{arac.Plate} plakalı araç sevk noktasına ulaştı olarak işaretlensin mi?\n(Araç durumu “Kullanımda” olarak güncellenecektir.)";

            if (MessageBox.Show(soru, "Sevk Durumu", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            bool basarili = await IslemYap(btnSevkDurumu, async () =>
            {
                Arac guncel = await ApiIstemcisi.AracGetir(arac.Id);
                string beklenen = yolaCikar ? "RESERVED" : "EN_ROUTE";
                if (guncel.Status != beklenen)
                    throw new InvalidOperationException(
                        $"{guncel.Plate} plakalı araç artık “{Etiketler.AracDurumu(guncel.Status)}” durumunda; bu adım uygulanamaz.");

                string neden = yolaCikar
                    ? $"AFAD sevk talebi {Etiketler.KisaNo(r.Id)} için yola çıktı"
                    : $"AFAD sevk talebi {Etiketler.KisaNo(r.Id)} kapsamında sahada görevde";
                await ApiIstemcisi.AracDurumunuDegistir(guncel, hedefKod, neden);
            });

            if (basarili)
                Tema.Bilgi($"{arac.Plate} plakalı aracın durumu “{hedefAd}” olarak güncellendi.");

            await VerileriYenile();
        }

        private async void BtnGorevTamamla_Click(object? sender, EventArgs e)
        {
            await RezervasyonIslemiYap(
                btnGorevTamamla,
                "Sevk görevi tamamlandı olarak işaretlensin mi?\n(Araç yeniden “Müsait” durumuna dönecektir.)",
                ApiIstemcisi.RezervasyonuTamamla,
                "Görev tamamlandı ve araç tekrar “Müsait” durumuna alındı.");
        }

        private async void BtnIptal_Click(object? sender, EventArgs e)
        {
            Rezervasyon? r = SeciliRezervasyon();
            bool bekleyenMi = r?.Status == "PENDING";
            string soru = bekleyenMi
                ? "Seçili AFAD talebini reddetmek istediğinize emin misiniz?"
                : "Seçili sevki iptal etmek istediğinize emin misiniz?\n(AFAD talebi iptal edilecek ve araç yeniden müsait olacaktır.)";
            string basari = bekleyenMi ? "AFAD talebi reddedildi." : "Sevk iptal edildi ve araç tekrar müsait duruma alındı.";

            await RezervasyonIslemiYap(btnIptal, soru, ApiIstemcisi.RezervasyonuIptalEt, basari);
        }

        private void FirmaRezervasyonPenceresi_Load(object? sender, EventArgs e) { }

        private void btnFirmaGeriDon_Click(object? sender, EventArgs e)
        {
            Gec(new FirmaUygulamaPenceresi());
        }
    }
}
