using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace afad
{
    // Kullanıcının yazdığı metinlerin biçim kontrolü (regex) ve kutularda anlık hata gösterimi.
    // Kurallar hata yoksa null, varsa kullanıcıya gösterilecek Türkçe mesajı döndürür.
    public static class Dogrulama
    {

        // Türk plakası: il kodu (01-81) + harf grubu + rakam grubu.
        // Q, W, X ve Türkçe karakterler kullanılmaz; geçerli birleşimler:
        // 1 harf + 4-5 rakam, 2 harf + 3-4 rakam, 3 harf + 2-3 rakam (ör. 06 A 1234, 34 AB 123, 35 ABC 12)
        private static readonly Regex PlakaKalibi = new(
            @"^(?<il>0[1-9]|[1-7][0-9]|8[01])" +
            @"(?:(?<harf>[A-PR-VYZ])(?<sayi>\d{4,5})" +
            @"|(?<harf>[A-PR-VYZ]{2})(?<sayi>\d{3,4})" +
            @"|(?<harf>[A-PR-VYZ]{3})(?<sayi>\d{2,3}))$",
            RegexOptions.Compiled | RegexOptions.ExplicitCapture);

        private static readonly Regex EpostaKalibi = new(
            @"^[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}$", RegexOptions.Compiled);

        // En az iki kelime; harf, kesme ve tire
        private static readonly Regex AdSoyadKalibi = new(
            @"^\p{L}+(?:['\-]\p{L}+)*(?:\s+\p{L}+(?:['\-]\p{L}+)*)+$", RegexOptions.Compiled);

        private static readonly Regex FirmaAdiKalibi = new(
            @"^[\p{L}\p{N}][\p{L}\p{N}\s.,&'()/\-]{1,199}$", RegexOptions.Compiled);

        // Vergi kimlik numarası (10 hane) ya da şahıs firmaları için T.C. kimlik numarası (11 hane)
        private static readonly Regex VergiNoKalibi = new(@"^\d{10,11}$", RegexOptions.Compiled);

        // Türkiye telefonu: başında +90 / 0 olabilir, alan kodu 2-5 ile başlayan 10 hane
        private static readonly Regex TelefonKalibi = new(@"^(?:90|0)?(?<no>[2-5]\d{9})$",
            RegexOptions.Compiled | RegexOptions.ExplicitCapture);

        private static readonly Regex MarkaModelKalibi = new(
            @"^[\p{L}\p{N}][\p{L}\p{N}\s.\-/]{0,49}$", RegexOptions.Compiled);

        // ------------------------------------------------------------ normalleştirme
        // Türkçe klavyede küçük yazılan "ı" ve "i" plakadaki "I" harfidir; ToUpperInvariant "ı"yı çevirmez
        public static string PlakaNormal(string plaka) =>
            Regex.Replace(plaka ?? "", @"[\s\-]", "").Replace('ı', 'I').Replace('i', 'I').ToUpperInvariant();

        // "06abc123" -> "06 ABC 123"
        public static string PlakaBicimle(string plaka)
        {
            Match m = PlakaKalibi.Match(PlakaNormal(plaka));
            return m.Success ? $"{m.Groups["il"].Value} {m.Groups["harf"].Value} {m.Groups["sayi"].Value}" : (plaka ?? "").Trim();
        }

        // "+90 532 123 45 67" -> "05321234567"
        public static string TelefonBicimle(string telefon)
        {
            Match m = TelefonKalibi.Match(Regex.Replace(telefon ?? "", @"[\s()\-+]", ""));
            return m.Success ? "0" + m.Groups["no"].Value : (telefon ?? "").Trim();
        }

        // ------------------------------------------------------------ kurallar
        public static string? Plaka(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "Plaka zorunludur.";
            return PlakaKalibi.IsMatch(PlakaNormal(s)) ? null
                : "Plaka geçerli değil. Örnek: 06 A 1234, 34 AB 123, 35 ABC 12 (il kodu 01-81; Q, W, X ve Türkçe harf kullanılmaz).";
        }

        public static string? Eposta(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "E-posta zorunludur.";
            return EpostaKalibi.IsMatch(s.Trim()) && s.Length <= 255 ? null : "E-posta adresi geçerli değil (ör. ad@firma.com).";
        }

        public static string? AdSoyad(string s)
        {
            s = s.Trim();
            if (s.Length == 0) return "Ad soyad zorunludur.";
            return AdSoyadKalibi.IsMatch(s) && s.Length <= 150 ? null : "Ad ve soyadı harflerle, aralarında boşluk bırakarak yazınız.";
        }

        public static string? FirmaAdi(string s)
        {
            s = s.Trim();
            if (s.Length == 0) return "Firma adı zorunludur.";
            return FirmaAdiKalibi.IsMatch(s) ? null : "Firma adı 2-200 karakter olmalı; harf, rakam ve . , & ' ( ) / - içerebilir.";
        }

        public static string? VergiNo(string s)
        {
            s = s.Trim();
            if (s.Length == 0) return "Vergi numarası zorunludur.";
            return VergiNoKalibi.IsMatch(s) ? null : "Vergi numarası 10 haneli (şahıs firmalarında 11 haneli T.C. kimlik no) olmalıdır.";
        }

        public static string? Telefon(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null; // isteğe bağlı
            return TelefonKalibi.IsMatch(Regex.Replace(s, @"[\s()\-+]", "")) ? null
                : "Telefon numarası geçerli değil (ör. 0532 123 45 67 veya 0312 123 45 67).";
        }

        public static string? MarkaModel(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null; // isteğe bağlı
            return MarkaModelKalibi.IsMatch(s.Trim()) ? null : "Marka/model en fazla 50 karakter olmalı; harf, rakam ve . - / içerebilir.";
        }

        public static string? Parola(string s)
        {
            int bayt = Encoding.UTF8.GetByteCount(s ?? "");
            if (bayt < 12) return "Parola en az 12 karakter olmalıdır.";
            if (bayt > 72) return "Parola en fazla 72 karakter olabilir.";
            return null;
        }

        public static string? Adres(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null; // isteğe bağlı
            return s.Trim().Length <= 300 ? null : "Adres en fazla 300 karakter olabilir.";
        }

        // ------------------------------------------------------------ arayüz desteği
        private static readonly Color HataliZemin = Color.FromArgb(254, 226, 226);
        private static ToolTip? ipucu;

        // Kutudan çıkılınca kuralı uygular: geçersizse zemin kırmızımsı olur ve üstüne gelince mesaj görünür.
        // Kutu bir kez hatalı bulunduktan sonra her tuşta yeniden denetlenir, düzeltilince hemen normale döner.
        public static void KutuyaBagla(TextBox kutu, Func<string, string?> kural)
        {
            ipucu ??= new ToolTip { InitialDelay = 200, AutoPopDelay = 8000 };
            ToolTip kutuIpucu = ipucu;
            Color normalZemin = kutu.BackColor;
            bool denetleniyor = false;

            void Uygula()
            {
                string? hata = kutu.Text.Length == 0 ? null : kural(kutu.Text);
                kutu.BackColor = hata == null ? normalZemin : HataliZemin;
                kutuIpucu.SetToolTip(kutu, hata ?? "");
            }
            kutu.Leave += (s, e) => { denetleniyor = true; Uygula(); };
            kutu.TextChanged += (s, e) => { if (denetleniyor) Uygula(); };
        }

        // Kaydetmeden önce tüm kuralları uygular; ilk hatalı kutuya odaklanıp mesajı gösterir
        public static bool HepsiGecerliMi(params (TextBox Kutu, Func<string, string?> Kural)[] kontroller)
        {
            var hatalar = new List<string>();
            TextBox? ilkHatali = null;
            foreach (var (kutu, kural) in kontroller)
            {
                string? hata = kural(kutu.Text);
                if (hata == null) continue;
                hatalar.Add("• " + hata);
                ilkHatali ??= kutu;
            }
            if (ilkHatali == null) return true;

            Tema.Uyari(string.Join(Environment.NewLine, hatalar));
            ilkHatali.Focus();
            ilkHatali.SelectAll();
            return false;
        }
    }
}
