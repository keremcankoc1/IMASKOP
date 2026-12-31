using System;
using System.Windows.Forms;

namespace afad
{
    // AFAD'ın açtığı rezervasyonlar. AFAD (CUSTOMER) hesabı yalnızca iptal edebilir;
    // onaylama ve görevi tamamlama araç sahibi firmanın yetkisindedir (docs/API.md).
    public partial class AfadRezervasyonPenceresi : RezervasyonEkrani
    {
        private readonly string aktifKullaniciAdi;

        public AfadRezervasyonPenceresi() : this("")
        {
        }

        public AfadRezervasyonPenceresi(string kullaniciAdi)
        {
            InitializeComponent();

            aktifKullaniciAdi = string.IsNullOrWhiteSpace(kullaniciAdi)
                ? ApiIstemcisi.AktifKullanici?.Name ?? "Yetkili Personel"
                : kullaniciAdi.Trim();

            btnAfadGeriDon = Tema.Buton("← Sevk Paneline Dön", Tema.IkincilButon, 175, 36);
            btnAfadGeriDon.Click += btnAfadGeriDon_Click;

            // POST /api/reservations/{id}/cancel
            btnRezervasyonIptal = Tema.YumusakButon("Rezervasyonu İptal Et", Tema.TehlikeYumusak, Tema.Tehlike, Tema.TehlikeKenarlik, 298, 40);
            btnRezervasyonIptal.Click += btnRezervasyonIptal_Click;

            EkraniKur(
                "AFAD - Rezervasyon ve Sevk Kayıtları",
                $"AFAD | {aktifKullaniciAdi}",
                new[] { btnAfadGeriDon },
                "Aktif Rezervasyon ve Sevk Listesi",
                new[] { btnRezervasyonIptal },
                "Rezervasyonu firma onaylar ve görev bitince firma tamamlandı olarak işaretler. Liste otomatik güncellenir.",
                sevkKonumuGoster: true);
        }

        protected override void ButonlariGuncelle(Rezervasyon? secili)
        {
            bool iptalEdilebilir = secili != null && (secili.Status == "PENDING" || secili.Status == "CONFIRMED");
            Tema.ButonDurumu(btnRezervasyonIptal, iptalEdilebilir);

            if (secili == null)
            {
                LblDurumNotu.Text = "";
                LblDurumNotu.ForeColor = Tema.MetinSoluk;
                return;
            }

            Arac? arac = SeciliArac(secili);
            if (secili.Status == "PENDING")
            {
                LblDurumNotu.Text = "Talep firmaya iletildi; firma onayı bekleniyor.";
                LblDurumNotu.ForeColor = Tema.Amber;
            }
            else if (secili.Status == "CONFIRMED")
            {
                string ad = arac != null ? Etiketler.AracDurumu(arac.Status) : "-";
                LblDurumNotu.Text = arac?.Status switch
                {
                    "RESERVED" => "Firma onayladı (Rezerve); aracın yola çıkması bekleniyor.",
                    "EN_ROUTE" => "Araç sevk konumuna doğru yolda (Canlı Takip'ten izlenebilir).",
                    "IN_USE" => "Araç sevk noktasında görevde (Kullanımda).",
                    _ => $"Onaylı sevk · Araç durumu: {ad}"
                };
                LblDurumNotu.ForeColor = Tema.AnaVurgu;
            }
            else
            {
                LblDurumNotu.Text = "";
                LblDurumNotu.ForeColor = Tema.MetinSoluk;
            }
        }

        private async void btnRezervasyonIptal_Click(object? sender, EventArgs e)
        {
            await RezervasyonIslemiYap(
                btnRezervasyonIptal,
                "Seçili rezervasyonu iptal etmek istediğinize emin misiniz?\n(Araç bu tarihler için yeniden müsait olacaktır.)",
                ApiIstemcisi.RezervasyonuIptalEt,
                "Rezervasyon iptal edildi.");
        }

        private void AfadRezervasyonPenceresi_Load(object? sender, EventArgs e) { }

        private void btnAfadGeriDon_Click(object? sender, EventArgs e)
        {
            Gec(new AfadUygulamaPenceresi(aktifKullaniciAdi));
        }
    }
}
