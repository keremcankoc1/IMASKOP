using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

namespace afad
{
    // Bütün pencerelerin ortak koyu kurumsal teması ve kontrol üreticileri
    public static class Tema
    {
        public static readonly Color ArkaPlan = Color.FromArgb(28, 30, 36);
        public static readonly Color Panel = Color.FromArgb(36, 39, 46);
        public static readonly Color GirdiKutusu = Color.FromArgb(45, 49, 58);
        public static readonly Color Kenarlik = Color.FromArgb(58, 62, 72);
        public static readonly Color AnaVurgu = Color.FromArgb(45, 115, 210);     // Kurumsal Mavi
        public static readonly Color Basari = Color.FromArgb(40, 135, 85);         // Mat Yeşil
        public static readonly Color Tehlike = Color.FromArgb(145, 50, 50);        // Mat Kırmızı
        public static readonly Color Amber = Color.FromArgb(215, 160, 60);         // Amber
        public static readonly Color IkincilButon = Color.FromArgb(52, 57, 68);
        public static readonly Color PasifButon = Color.FromArgb(70, 74, 84);
        public static readonly Color MetinAna = Color.FromArgb(235, 238, 242);
        public static readonly Color MetinSoluk = Color.FromArgb(160, 166, 178);

        public static void FormuHazirla(Form form, string baslik)
        {
            form.Controls.Clear();
            form.Text = baslik;
            form.Size = new Size(1160, 680);
            form.MinimumSize = new Size(980, 580);
            form.StartPosition = FormStartPosition.CenterScreen;
            form.BackColor = ArkaPlan;
            form.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
        }

        public static Panel UstBarOlustur(string baslik)
        {
            Panel pnl = new Panel { Dock = DockStyle.Top, Height = 60, BackColor = Panel };
            pnl.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Kenarlik });
            pnl.Controls.Add(new Label
            {
                Text = baslik,
                ForeColor = MetinAna,
                Font = new Font("Segoe UI Semibold", 12.5F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(20, 18)
            });
            return pnl;
        }

        // Üst barın sağına butonları sağdan sola dizer
        public static void UstBarButonlariEkle(Panel ustBar, params Button[] butonlar)
        {
            int sag = ustBar.Width - 20;
            foreach (Button btn in butonlar)
            {
                sag -= btn.Width;
                btn.Location = new Point(sag, 12);
                btn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                ustBar.Controls.Add(btn);
                sag -= 10;
            }
        }

        public static Panel SolPanelOlustur(string baslik)
        {
            Panel pnl = new Panel { Dock = DockStyle.Left, Width = 320, BackColor = Panel, AutoScroll = true };
            pnl.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 1, BackColor = Kenarlik });
            pnl.Controls.Add(new Label
            {
                Text = baslik,
                ForeColor = MetinAna,
                Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
                Location = new Point(20, 20),
                AutoSize = true
            });
            return pnl;
        }

        public static Button Buton(string metin, Color arkaPlan, int genislik, int yukseklik)
        {
            Button btn = new Button
            {
                Text = metin,
                Size = new Size(genislik, yukseklik),
                BackColor = arkaPlan,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold),
                Tag = arkaPlan
            };
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = Color.FromArgb(70, 75, 88);
            return btn;
        }

        // Flat butonlarda Enabled=false arka planı değiştirmez; gri rengi elle veriyoruz
        public static void ButonDurumu(Button btn, bool aktif)
        {
            btn.Enabled = aktif;
            btn.BackColor = aktif && btn.Tag is Color renk ? renk : PasifButon;
            btn.Cursor = aktif ? Cursors.Hand : Cursors.Default;
        }

        public static Label AlanBasligi(string metin, int x, int y)
        {
            return new Label
            {
                Text = metin,
                ForeColor = MetinSoluk,
                Font = new Font("Segoe UI", 9F),
                Location = new Point(x, y),
                AutoSize = true
            };
        }

        public static Label DetayBasligi(string metin, int y)
        {
            return new Label
            {
                Text = metin,
                ForeColor = MetinSoluk,
                Font = new Font("Segoe UI", 8.5F),
                Location = new Point(12, y),
                AutoSize = true
            };
        }

        public static Label DetayDegeri(string metin, int y)
        {
            return new Label
            {
                Text = metin,
                ForeColor = MetinAna,
                Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
                Location = new Point(12, y),
                Size = new Size(254, 20),
                AutoEllipsis = true
            };
        }

        public static TextBox MetinKutusu(int x, int y, int genislik, string ipucu = "")
        {
            return new TextBox
            {
                Location = new Point(x, y),
                Width = genislik,
                Font = new Font("Segoe UI", 10F),
                BackColor = GirdiKutusu,
                ForeColor = MetinAna,
                BorderStyle = BorderStyle.FixedSingle,
                PlaceholderText = ipucu
            };
        }

        public static ComboBox SecimKutusu(int x, int y, int genislik)
        {
            return new ComboBox
            {
                Location = new Point(x, y),
                Width = genislik,
                Font = new Font("Segoe UI", 10F),
                BackColor = GirdiKutusu,
                ForeColor = MetinAna,
                FlatStyle = FlatStyle.Flat,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
        }

        public static NumericUpDown SayiKutusu(int x, int y, int genislik, decimal min, decimal max, int ondalik = 0)
        {
            return new NumericUpDown
            {
                Location = new Point(x, y),
                Width = genislik,
                Font = new Font("Segoe UI", 10F),
                BackColor = GirdiKutusu,
                ForeColor = MetinAna,
                BorderStyle = BorderStyle.FixedSingle,
                Minimum = min,
                Maximum = max,
                DecimalPlaces = ondalik,
                Increment = ondalik > 0 ? 0.01M : 1
            };
        }

        public static DateTimePicker TarihSecici(int x, int y, int genislik)
        {
            return new DateTimePicker
            {
                Location = new Point(x, y),
                Width = genislik,
                Font = new Font("Segoe UI", 10F),
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "dd.MM.yyyy HH:mm",
                CalendarMonthBackground = GirdiKutusu,
                CalendarForeColor = MetinAna
            };
        }

        public static DataGridView Tablo()
        {
            DataGridView dgv = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Panel,
                BorderStyle = BorderStyle.FixedSingle,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                GridColor = Kenarlik,
                EnableHeadersVisualStyles = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false
            };

            Color baslikRengi = Color.FromArgb(42, 46, 54);
            dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            dgv.ColumnHeadersDefaultCellStyle.BackColor = baslikRengi;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = MetinSoluk;
            dgv.ColumnHeadersDefaultCellStyle.SelectionBackColor = baslikRengi;
            dgv.ColumnHeadersDefaultCellStyle.SelectionForeColor = MetinSoluk;
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            // Başlık yüksekliği sabit olduğundan "Marka / Model" gibi başlıklar iki satıra bölünüp kesilmesin
            dgv.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgv.ColumnHeadersHeight = 38;

            dgv.DefaultCellStyle.BackColor = Panel;
            dgv.DefaultCellStyle.ForeColor = MetinAna;
            dgv.DefaultCellStyle.Font = new Font("Segoe UI", 9.5F);
            dgv.DefaultCellStyle.Padding = new Padding(6, 0, 0, 0);
            dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(55, 68, 92);
            dgv.DefaultCellStyle.SelectionForeColor = Color.White;
            dgv.RowTemplate.Height = 36;

            // Veri bağlanınca ilk satır kendiliğinden seçilmesin; "Id" sütunu gizli kalsın
            dgv.DataBindingComplete += (s, e) =>
            {
                if (dgv.Columns.Contains("Id")) dgv.Columns["Id"]!.Visible = false;
            };
            return dgv;
        }

        // Tablonun üstündeki başlık şeridi; kayıt sayısı etiketini döndürür
        public static Panel TabloUstBar(string baslik, out Label sayacEtiketi)
        {
            Panel pnl = new Panel { Dock = DockStyle.Top, Height = 45 };
            Label lblBaslik = new Label
            {
                Text = baslik,
                ForeColor = MetinAna,
                Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(0, 10)
            };
            pnl.Controls.Add(lblBaslik);

            sayacEtiketi = new Label
            {
                Text = "",
                ForeColor = MetinSoluk,
                Font = new Font("Segoe UI", 9F),
                AutoSize = true,
                Location = new Point(lblBaslik.PreferredWidth + 8, 13)
            };
            pnl.Controls.Add(sayacEtiketi);
            return pnl;
        }

        public static Label DurumCubugu()
        {
            return new Label
            {
                Dock = DockStyle.Bottom,
                Height = 24,
                ForeColor = MetinSoluk,
                Font = new Font("Segoe UI", 8.5F),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(2, 0, 0, 0)
            };
        }

        public static void Hata(Exception ex)
        {
            string mesaj = ex is ApiHatasi ? ex.Message : "Beklenmeyen bir hata oluştu: " + ex.Message;
            MessageBox.Show(mesaj, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        public static void Uyari(string mesaj) =>
            MessageBox.Show(mesaj, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);

        public static void Bilgi(string mesaj) =>
            MessageBox.Show(mesaj, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    // Listeler sunucudan yenilenirken seçili satırın kaybolmaması için gizli "Id" sütunu üzerinden çalışır
    public static class TabloSecimi
    {
        public static Guid? SeciliId(DataGridView dgv)
        {
            if (dgv.SelectedRows.Count == 0 || !dgv.Columns.Contains("Id")) return null;
            return dgv.SelectedRows[0].Cells["Id"].Value is Guid id ? id : null;
        }

        public static void Sec(DataGridView dgv, Guid? id)
        {
            dgv.ClearSelection();
            if (id == null || !dgv.Columns.Contains("Id")) return;

            foreach (DataGridViewRow satir in dgv.Rows)
            {
                if (satir.Cells["Id"].Value is Guid satirId && satirId == id)
                {
                    satir.Selected = true;
                    dgv.CurrentCell = satir.Cells[dgv.Columns.GetFirstColumn(DataGridViewElementStates.Visible)!.Index];
                    return;
                }
            }
        }
    }

    // API'deki İngilizce kodların ekranda görünen Türkçe karşılıkları
    public static class Etiketler
    {
        public static readonly (string Kod, string Ad)[] AracTurleri =
        {
            ("TRUCK", "Kamyon"),
            ("EXCAVATOR", "Ekskavatör"),
            ("BACKHOE", "Kazıcı Yükleyici (Beko Loder)")
        };

        public static readonly (string Kod, string Ad)[] AracDurumlariSecilebilir =
        {
            ("AVAILABLE", "Müsait"),
            ("MAINTENANCE", "Bakımda"),
            ("IN_USE", "Kullanımda")
        };

        public static string AracTuru(string kod)
        {
            foreach (var t in AracTurleri)
                if (t.Kod == kod) return t.Ad;
            return kod;
        }

        public static string AracDurumu(string kod) => kod switch
        {
            "AVAILABLE" => "Müsait",
            "RESERVED" => "Rezerve",
            "EN_ROUTE" => "Yolda",
            "IN_USE" => "Kullanımda",
            "MAINTENANCE" => "Bakımda",
            _ => kod
        };

        // Sunucudaki araç durum makinesinin izin verdiği geçişler (backend: model/vehicle_status.go)
        private static readonly Dictionary<string, string[]> durumGecisleri = new()
        {
            ["AVAILABLE"] = new[] { "RESERVED", "MAINTENANCE" },
            ["RESERVED"] = new[] { "EN_ROUTE", "AVAILABLE" },
            ["EN_ROUTE"] = new[] { "IN_USE", "AVAILABLE", "MAINTENANCE" },
            ["IN_USE"] = new[] { "AVAILABLE", "MAINTENANCE" },
            ["MAINTENANCE"] = new[] { "AVAILABLE" },
        };

        // Aracın mevcut durumundan geçebileceği durumlar (kod, Türkçe ad)
        public static (string Kod, string Ad)[] GecilebilecekDurumlar(string mevcut) =>
            durumGecisleri.TryGetValue(mevcut, out var hedefler)
                ? hedefler.Select(k => (k, AracDurumu(k))).ToArray()
                : Array.Empty<(string, string)>();

        // Canlı takip haritasında durum renkleri
        public static string AracDurumRengi(string kod) => kod switch
        {
            "AVAILABLE" => "#2e9e5b",
            "RESERVED" => "#2d73d2",
            "EN_ROUTE" => "#e08a1e",
            "IN_USE" => "#c62f2f",
            "MAINTENANCE" => "#7a7f8c",
            _ => "#2d73d2"
        };

        public const string Beklemede = "Firma Onayı Bekliyor";
        public const string Onaylandi = "Onaylandı";
        public const string Tamamlandi = "Tamamlandı";
        public const string IptalEdildi = "İptal Edildi";

        public static string RezervasyonDurumu(string kod) => kod switch
        {
            "PENDING" => Beklemede,
            "CONFIRMED" => Onaylandi,
            "COMPLETED" => Tamamlandi,
            "CANCELLED" => IptalEdildi,
            _ => kod
        };

        public static Color RezervasyonRengi(string kod) => kod switch
        {
            "PENDING" => Tema.Amber,
            "CONFIRMED" => Tema.AnaVurgu,
            "COMPLETED" => Tema.Basari,
            "CANCELLED" => Color.FromArgb(200, 90, 90),
            _ => Tema.MetinAna
        };

        public static string Zaman(DateTimeOffset zaman) => zaman.ToLocalTime().ToString("dd.MM.yyyy HH:mm");

        public static string KisaNo(Guid id) => id.ToString("N")[..8].ToUpperInvariant();

        public static string AracAdi(Arac a)
        {
            string marka = string.Join(" ", new[] { a.Brand, a.Model }).Trim();
            return string.IsNullOrEmpty(marka) ? a.Plate : $"{a.Plate} ({marka})";
        }
    }
}
