using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace afad
{
    // Yumuşak köşeli, anti-aliased buton. Metin genişliğini kendi ölçer; yüksek DPI'da asla kesilmez.
    public sealed class YuvarlakButon : Button
    {
        public int KoseYaricapi { get; set; } = 8;
        public Color KenarlikRengi { get; set; } = Color.Transparent;

        private bool uzerinde;
        private bool basili;

        public YuvarlakButon()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { uzerinde = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { uzerinde = false; basili = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            if (mevent.Button == MouseButtons.Left) { basili = true; Invalidate(); }
            base.OnMouseDown(mevent);
        }
        protected override void OnMouseUp(MouseEventArgs mevent) { basili = false; Invalidate(); base.OnMouseUp(mevent); }
        protected override void OnEnabledChanged(EventArgs e) { uzerinde = false; basili = false; Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color ebeveynZemin = Tema.EbeveynZemini(this);
            using (var temizle = new SolidBrush(ebeveynZemin))
                g.FillRectangle(temizle, ClientRectangle);

            Color dolgu, yaziRengi, kenar;
            if (!Enabled)
            {
                dolgu = Tema.PasifButon;
                yaziRengi = Tema.PasifMetin;
                kenar = Tema.Kenarlik;
            }
            else
            {
                dolgu = BackColor;
                if (basili) dolgu = Tema.RenkTonla(dolgu, -14);
                else if (uzerinde) dolgu = Tema.RenkTonla(dolgu, -7);
                yaziRengi = ForeColor;
                kenar = KenarlikRengi;
            }

            RectangleF alan = new(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using GraphicsPath yol = Tema.YuvarlakYol(alan, KoseYaricapi);
            using (var firca = new SolidBrush(dolgu))
                g.FillPath(firca, yol);

            if (kenar != Color.Transparent && kenar.A > 0)
            {
                using var kalem = new Pen(kenar, 1f);
                g.DrawPath(kalem, yol);
            }

            if (Focused && ShowFocusCues && Enabled)
            {
                RectangleF odak = new(2.2f, 2.2f, Width - 5f, Height - 5f);
                using GraphicsPath oYol = Tema.YuvarlakYol(odak, Math.Max(2, KoseYaricapi - 2));
                using var oKalem = new Pen(Color.FromArgb(100, Tema.AnaVurgu), 1.5f);
                g.DrawPath(oKalem, oYol);
            }

            Rectangle metinAlani = new(8, basili ? 1 : 0, Math.Max(8, Width - 16), Height);
            TextFormatFlags bicim = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                                    TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
            TextRenderer.DrawText(g, Text, Font, metinAlani, yaziRengi, bicim);
        }
    }

    // Harita overlay (#sim-overlay) estetiğinde temiz, yuvarlak köşeli ve zarif gölgeli kart
    public sealed class YuvarlakPanel : Panel
    {
        public int KoseYaricapi { get; set; } = 12;
        public Color KartRengi { get; set; } = Tema.Panel;
        public Color KenarlikRengi { get; set; } = Tema.Kenarlik;
        public bool Golge { get; set; } = true;
        public int BaslikYuksekligi { get; set; }
        public Color BaslikZemini { get; set; } = Tema.YuzeyIkincil;

        public YuvarlakPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Tema.Panel;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color ebeveynZemin = Tema.EbeveynZemini(this);
            using (var temizle = new SolidBrush(ebeveynZemin))
                g.FillRectangle(temizle, ClientRectangle);

            float sag = Golge ? 3.5f : 1.5f;
            float alt = Golge ? 4.5f : 1.5f;
            RectangleF alan = new(0.5f, 0.5f, Math.Max(4f, Width - sag), Math.Max(4f, Height - alt));

            if (Golge)
            {
                for (int i = 2; i >= 1; i--)
                {
                    RectangleF gAlan = new(alan.X + i * 0.4f, alan.Y + i * 1.2f, alan.Width, alan.Height);
                    using GraphicsPath gYol = Tema.YuvarlakYol(gAlan, KoseYaricapi);
                    using var gFirca = new SolidBrush(Color.FromArgb(i == 1 ? 14 : 6, 15, 23, 42));
                    g.FillPath(gFirca, gYol);
                }
            }

            using GraphicsPath yol = Tema.YuvarlakYol(alan, KoseYaricapi);
            using (var dolgu = new SolidBrush(KartRengi))
                g.FillPath(dolgu, yol);

            if (BaslikYuksekligi > 0)
            {
                GraphicsState durum = g.Save();
                g.SetClip(yol);
                using (var bFirca = new SolidBrush(BaslikZemini))
                    g.FillRectangle(bFirca, alan.X, alan.Y, alan.Width, BaslikYuksekligi);
                using (var ayrac = new Pen(Tema.Kenarlik, 1f))
                    g.DrawLine(ayrac, alan.X, alan.Y + BaslikYuksekligi, alan.Right, alan.Y + BaslikYuksekligi);
                g.Restore(durum);
            }

            if (KenarlikRengi != Color.Transparent && KenarlikRengi.A > 0)
            {
                using var kalem = new Pen(KenarlikRengi, 1f);
                g.DrawPath(kalem, yol);
            }
        }
    }

    // DPI'dan bağımsız tam ortalanmış, odak halkalı yuvarlak girdi kapsayıcısı
    public sealed class GirdiKapsayici : Panel
    {
        public int KoseYaricapi { get; set; } = 8;
        private readonly Control icKontrol;
        private bool odakli;

        public GirdiKapsayici(Control ic, int x, int y, int genislik, int minYukseklik = 36)
        {
            icKontrol = ic;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            if (ic is TextBox tb) tb.BorderStyle = BorderStyle.None;
            else if (ic is NumericUpDown nud) nud.BorderStyle = BorderStyle.None;

            int gercekYukseklik = Math.Max(minYukseklik, ic.PreferredSize.Height + 16);
            Location = new Point(x, y);
            Size = new Size(genislik, gercekYukseklik);
            BackColor = Tema.Panel;
            Cursor = Cursors.IBeam;

            Controls.Add(ic);
            IcKonumuHizala();

            ic.Enter += (s, e) => { odakli = true; Invalidate(); };
            ic.Leave += (s, e) => { odakli = false; Invalidate(); };
            ic.BackColorChanged += (s, e) => Invalidate();
            ic.EnabledChanged += (s, e) =>
            {
                ic.BackColor = ic.Enabled ? Tema.GirdiKutusu : Tema.YuzeyIkincil;
                Invalidate();
            };
            Click += (s, e) => { if (ic.Enabled) ic.Focus(); };
        }

        private void IcKonumuHizala()
        {
            int icY = Math.Max(14, icKontrol.PreferredSize.Height);
            int top = icKontrol is TextBox
                ? Math.Max(4, (Height - icY) / 2 - 2)
                : Math.Max(4, (Height - icY) / 2);
            int sagBosluk = icKontrol is NumericUpDown ? 8 : 11;
            icKontrol.Bounds = new Rectangle(11, top, Math.Max(16, Width - 11 - sagBosluk), icY);
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            IcKonumuHizala();
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            IcKonumuHizala();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color ebeveynZemin = Tema.EbeveynZemini(this);
            using (var temizle = new SolidBrush(ebeveynZemin))
                g.FillRectangle(temizle, ClientRectangle);

            bool hatali = icKontrol.BackColor.R > 240 && icKontrol.BackColor.G < 235 && icKontrol.BackColor.B < 235;
            Color zemin = !icKontrol.Enabled
                ? Tema.YuzeyIkincil
                : (hatali ? Tema.TehlikeYumusak : Tema.GirdiKutusu);

            if (icKontrol.BackColor != zemin)
                icKontrol.BackColor = zemin;

            RectangleF alan = new(1.5f, 1.5f, Width - 3.5f, Height - 3.5f);

            if (odakli && icKontrol.Enabled)
            {
                RectangleF halka = new(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
                using GraphicsPath hYol = Tema.YuvarlakYol(halka, KoseYaricapi + 1);
                using var hKalem = new Pen(hatali ? Color.FromArgb(75, 220, 38, 38) : Color.FromArgb(60, 37, 99, 235), 2f);
                g.DrawPath(hKalem, hYol);
            }

            using GraphicsPath yol = Tema.YuvarlakYol(alan, KoseYaricapi);
            using (var dolgu = new SolidBrush(zemin))
                g.FillPath(dolgu, yol);

            Color kenar = hatali
                ? Color.FromArgb(239, 68, 68)
                : (odakli && icKontrol.Enabled ? Tema.AnaVurgu : Tema.KenarlikKoyu);
            using var kalem = new Pen(kenar, odakli ? 1.3f : 1f);
            g.DrawPath(kalem, yol);
        }
    }

    // Pastel hap durum rozeti (.ov-rozet)
    public sealed class DurumRozeti : Control
    {
        public Color ZeminRengi { get; set; } = Tema.AnaVurguYumusak;
        public Color KenarlikRengi { get; set; } = Tema.AnaVurguKenarlik;
        public Color NoktaRengi { get; set; } = Color.Transparent;

        public DurumRozeti()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Font = new Font("Segoe UI Semibold", 8.2F, FontStyle.Bold);
            ForeColor = Tema.AnaVurgu;
            Height = 24;
        }

        public void StilAyarla(string metin, Color zemin, Color yazi, Color kenar, Color? nokta = null)
        {
            Text = metin;
            ZeminRengi = zemin;
            ForeColor = yazi;
            KenarlikRengi = kenar;
            NoktaRengi = nokta ?? Color.Transparent;
            Size olcu = TextRenderer.MeasureText(metin, Font);
            Height = Math.Max(24, olcu.Height + 8);
            Width = olcu.Width + (NoktaRengi != Color.Transparent ? 26 : 18);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color ebeveynZemin = Tema.EbeveynZemini(this);
            using (var temizle = new SolidBrush(ebeveynZemin))
                g.FillRectangle(temizle, ClientRectangle);

            RectangleF alan = new(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using GraphicsPath yol = Tema.YuvarlakYol(alan, Height / 2);
            using (var firca = new SolidBrush(ZeminRengi))
                g.FillPath(firca, yol);
            using (var kalem = new Pen(KenarlikRengi, 1f))
                g.DrawPath(kalem, yol);

            int sol = 9;
            if (NoktaRengi != Color.Transparent)
            {
                using var nFirca = new SolidBrush(NoktaRengi);
                g.FillEllipse(nFirca, 9, (Height - 6.5f) / 2f, 6.5f, 6.5f);
                sol = 20;
            }

            Rectangle metinAlani = new(sol, 0, Math.Max(8, Width - sol - 6), Height);
            TextFormatFlags bicim = TextFormatFlags.VerticalCenter | TextFormatFlags.Left |
                                    TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
            TextRenderer.DrawText(g, Text, Font, metinAlani, ForeColor, bicim);
        }
    }

    // Harita overlay'indeki .tel-kart stilinde sade, renkli şeritsiz, DPI'da kesilmeyen metrik kartı
    public sealed class OzetKarti : Panel
    {
        private string etiket;
        private string deger;
        private string alt;
        private Color noktaRengi;
        private Color degerRengi = Tema.MetinAna;

        private static readonly Font FontEtiket = new("Segoe UI Semibold", 8F, FontStyle.Bold);
        private static readonly Font FontDeger = new("Segoe UI Semibold", 15F, FontStyle.Bold);
        private static readonly Font FontAlt = new("Segoe UI", 8.2F);

        public static int OnerilenYukseklik()
        {
            int hEtiket = TextRenderer.MeasureText("Ag", FontEtiket).Height;
            int hDeger = TextRenderer.MeasureText("09", FontDeger).Height;
            int hAlt = TextRenderer.MeasureText("Ag", FontAlt).Height;
            return Math.Max(98, 12 + hEtiket + 4 + hDeger + 3 + hAlt + 12 + 4);
        }

        public OzetKarti(string etiket, string deger = "-", string alt = "", Color? nokta = null)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            this.etiket = etiket;
            this.deger = deger;
            this.alt = alt;
            noktaRengi = nokta ?? Tema.AnaVurgu;
            BackColor = Tema.Panel;
            Height = OnerilenYukseklik();
        }

        public void Guncelle(string yeniDeger, string? yeniAlt = null, Color? yeniDegerRengi = null)
        {
            deger = yeniDeger;
            if (yeniAlt != null) alt = yeniAlt;
            if (yeniDegerRengi.HasValue) degerRengi = yeniDegerRengi.Value;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color ebeveynZemin = Tema.EbeveynZemini(this);
            using (var temizle = new SolidBrush(ebeveynZemin))
                g.FillRectangle(temizle, ClientRectangle);

            RectangleF alan = new(0.5f, 0.5f, Width - 3f, Height - 4f);
            RectangleF golge = new(1f, 2f, alan.Width, alan.Height);
            using (GraphicsPath gYol = Tema.YuvarlakYol(golge, 11))
            using (var gFirca = new SolidBrush(Color.FromArgb(12, 15, 23, 42)))
                g.FillPath(gFirca, gYol);

            using GraphicsPath yol = Tema.YuvarlakYol(alan, 11);
            using (var firca = new SolidBrush(Tema.Panel))
                g.FillPath(firca, yol);
            using (var kalem = new Pen(Tema.Kenarlik, 1f))
                g.DrawPath(kalem, yol);

            // Tüm satırları gerçek font yüksekliğiyle ölçerek çiz: yüksek DPI'da asla taşma/kesilme olmaz
            int icSol = 15;
            int icGen = Math.Max(20, (int)alan.Width - 26);
            int hEtiket = TextRenderer.MeasureText("Ag", FontEtiket).Height;
            int hDeger = TextRenderer.MeasureText("09", FontDeger).Height;
            int hAlt = string.IsNullOrEmpty(alt) ? 0 : TextRenderer.MeasureText("Ag", FontAlt).Height;
            int toplamH = hEtiket + 4 + hDeger + (hAlt > 0 ? 3 + hAlt : 0);
            int basY = Math.Max(10, ((int)alan.Height - toplamH) / 2);

            // Etiketin yanında zarif 7px durum noktası
            using (var nFirca = new SolidBrush(noktaRengi))
                g.FillEllipse(nFirca, icSol, basY + (hEtiket - 7) / 2f, 7, 7);

            TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                                    TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;

            TextRenderer.DrawText(g, etiket, FontEtiket,
                new Rectangle(icSol + 12, basY, icGen - 12, hEtiket), Tema.MetinSoluk, flags);

            int yDeger = basY + hEtiket + 4;
            TextRenderer.DrawText(g, deger, FontDeger,
                new Rectangle(icSol, yDeger, icGen, hDeger), degerRengi, flags);

            if (hAlt > 0)
            {
                int yAlt = yDeger + hDeger + 3;
                TextRenderer.DrawText(g, alt, FontAlt,
                    new Rectangle(icSol, yAlt, icGen, hAlt), Tema.MetinSoluk, flags);
            }
        }
    }

    // Bütün pencerelerin ortak açık tema ve harita-overlay tarzı modern tasarım sistemi
    public static class Tema
    {
        public static readonly Color ArkaPlan = Color.FromArgb(241, 245, 249);         // #F1F5F9
        public static readonly Color Panel = Color.FromArgb(255, 255, 255);            // #FFFFFF
        public static readonly Color YuzeyIkincil = Color.FromArgb(248, 250, 252);     // #F8FAFC
        public static readonly Color GirdiKutusu = Color.FromArgb(255, 255, 255);      // #FFFFFF
        public static readonly Color Kenarlik = Color.FromArgb(226, 232, 240);         // #E2E8F0
        public static readonly Color KenarlikKoyu = Color.FromArgb(203, 213, 225);     // #CBD5E1

        public static readonly Color AnaVurgu = Color.FromArgb(37, 99, 235);           // #2563EB
        public static readonly Color AnaVurguYumusak = Color.FromArgb(239, 246, 255);  // #EFF6FF
        public static readonly Color AnaVurguKenarlik = Color.FromArgb(147, 197, 253); // #93C5FD
        public static readonly Color Basari = Color.FromArgb(22, 163, 74);             // #16A34A
        public static readonly Color BasariYumusak = Color.FromArgb(240, 253, 244);    // #F0FDF4
        public static readonly Color BasariKenarlik = Color.FromArgb(134, 239, 172);   // #86EFAC
        public static readonly Color Tehlike = Color.FromArgb(220, 38, 38);            // #DC2626
        public static readonly Color TehlikeYumusak = Color.FromArgb(254, 242, 242);   // #FEF2F2
        public static readonly Color TehlikeKenarlik = Color.FromArgb(252, 165, 165);  // #FCA5A5
        public static readonly Color Amber = Color.FromArgb(217, 119, 6);              // #D97706
        public static readonly Color AmberYumusak = Color.FromArgb(255, 251, 235);     // #FFFBEB
        public static readonly Color AmberKenarlik = Color.FromArgb(252, 211, 77);     // #FCD34D

        public static readonly Color IkincilButon = Color.FromArgb(248, 250, 252);     // Temiz #F8FAFC
        public static readonly Color PasifButon = Color.FromArgb(241, 245, 249);       // Yumuşak pasif
        public static readonly Color PasifMetin = Color.FromArgb(148, 163, 184);       // #94A3B8

        public static readonly Color MetinAna = Color.FromArgb(15, 23, 42);            // #0F172A
        public static readonly Color MetinSoluk = Color.FromArgb(100, 116, 139);       // #64748B

        // Bir kontrolün gerçek arka plan rengini bulur (şeffaf panellerde bile köşe izi kalmaz)
        public static Color EbeveynZemini(Control c)
        {
            Control? p = c.Parent;
            while (p != null)
            {
                if (p is YuvarlakPanel yp)
                    return c.Top < yp.BaslikYuksekligi ? yp.BaslikZemini : yp.KartRengi;
                if (p.BackColor.A == 255) return p.BackColor;
                p = p.Parent;
            }
            return ArkaPlan;
        }

        public static GraphicsPath YuvarlakYol(RectangleF alan, int yaricap)
        {
            float r = Math.Max(1f, Math.Min(yaricap, Math.Min(alan.Width, alan.Height) / 2f));
            float d = r * 2f;
            var yol = new GraphicsPath();
            yol.AddArc(alan.X, alan.Y, d, d, 180, 90);
            yol.AddArc(alan.Right - d, alan.Y, d, d, 270, 90);
            yol.AddArc(alan.Right - d, alan.Bottom - d, d, d, 0, 90);
            yol.AddArc(alan.X, alan.Bottom - d, d, d, 90, 90);
            yol.CloseFigure();
            return yol;
        }

        public static Color RenkTonla(Color c, int fark) => Color.FromArgb(
            c.A,
            Math.Clamp(c.R + fark, 0, 255),
            Math.Clamp(c.G + fark, 0, 255),
            Math.Clamp(c.B + fark, 0, 255));

        private static bool AcikRenkMi(Color c) => (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) > 175;

        private static readonly Lazy<Icon?> uygulamaIkonu = new(IkonuYukle);
        private static readonly Lazy<Image?> uygulamaLogosu = new(LogoyuYukle);

        public static Icon? UygulamaIkonu => uygulamaIkonu.Value;
        public static Image? UygulamaLogosu => uygulamaLogosu.Value;

        private static Icon? IkonuYukle()
        {
            try
            {
                using Stream? s = typeof(Tema).Assembly.GetManifestResourceStream("afad.Assets.imaskop.ico");
                if (s != null) return new Icon(s);
            }
            catch { }
            return null;
        }

        private static Image? LogoyuYukle()
        {
            try
            {
                using Stream? s = typeof(Tema).Assembly.GetManifestResourceStream("afad.Assets.imaskop-logo.png");
                if (s != null) return Image.FromStream(s);
            }
            catch { }
            return null;
        }

        public static void IkonAyarla(Form form)
        {
            if (UygulamaIkonu != null) form.Icon = UygulamaIkonu;
        }

        public static void FormuHazirla(Form form, string baslik)
        {
            form.Controls.Clear();
            form.Text = baslik;
            IkonAyarla(form);
            form.Size = new Size(1340, 810);
            form.MinimumSize = new Size(1120, 680);
            form.StartPosition = FormStartPosition.CenterScreen;
            form.BackColor = ArkaPlan;
            form.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
        }

        // Akış tabanlı temiz beyaz üst bar: kesintisiz tam genişlik alt çizgi, yüksek DPI'da hiç çakışma olmaz
        public static Panel UstBarOlustur(string baslik)
        {
            Panel pnl = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Panel, Padding = new Padding(18, 0, 18, 2) };
            pnl.Paint += (s, e) =>
            {
                using var kalem = new Pen(Kenarlik, 1f);
                e.Graphics.DrawLine(kalem, 0, pnl.Height - 1, pnl.Width, pnl.Height - 1);
            };

            string rol = "";
            string ad = baslik;
            int ayrac = baslik.IndexOf('|');
            if (ayrac > 0)
            {
                rol = baslik[..ayrac].Trim();
                ad = baslik[(ayrac + 1)..].Trim();
            }

            var solAkis = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                WrapContents = false,
                BackColor = Panel,
                Padding = new Padding(0, 17, 16, 0),
                Margin = Padding.Empty
            };

            DurumRozeti marka = new DurumRozeti { Margin = new Padding(0, 1, 8, 0) };
            marka.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
            marka.StilAyarla("IMASKOP", AnaVurgu, Color.White, AnaVurgu);
            solAkis.Controls.Add(marka);

            if (!string.IsNullOrEmpty(rol))
            {
                bool afadMi = rol.Contains("AFAD", StringComparison.CurrentCultureIgnoreCase);
                DurumRozeti rolRozet = new DurumRozeti { Margin = new Padding(0, 2, 10, 0) };
                rolRozet.StilAyarla(
                    rol,
                    afadMi ? AnaVurguYumusak : BasariYumusak,
                    afadMi ? AnaVurgu : Basari,
                    afadMi ? AnaVurguKenarlik : BasariKenarlik,
                    afadMi ? AnaVurgu : Basari);
                solAkis.Controls.Add(rolRozet);
            }

            solAkis.Controls.Add(new Label
            {
                Text = ad,
                ForeColor = MetinAna,
                BackColor = Panel,
                Font = new Font("Segoe UI Semibold", 10.6F, FontStyle.Bold),
                AutoSize = true,
                Margin = new Padding(2, 4, 12, 0)
            });

            pnl.Controls.Add(solAkis);
            return pnl;
        }

        // Üst barın sağına FlowLayoutPanel ile butonları çakışmasız yerleştirir (sağdan sola dizili gelir)
        public static void UstBarButonlariEkle(Panel ustBar, params Button[] butonlar)
        {
            var sagAkis = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                FlowDirection = FlowDirection.RightToLeft,
                AutoSize = true,
                WrapContents = false,
                BackColor = ustBar.BackColor,
                Padding = new Padding(0, Math.Max(8, (ustBar.Height - 36) / 2), 0, 0),
                Margin = Padding.Empty
            };

            for (int i = 0; i < butonlar.Length; i++)
            {
                Button btn = butonlar[i];
                btn.Margin = new Padding(8, 0, 0, 0);
                sagAkis.Controls.Add(btn);

                if (i == 0 && butonlar.Length > 1 && btn.Text.Contains("Çıkış", StringComparison.CurrentCultureIgnoreCase))
                {
                    sagAkis.Controls.Add(new Panel
                    {
                        Size = new Size(1, 22),
                        BackColor = Kenarlik,
                        Margin = new Padding(10, 7, 2, 0)
                    });
                }
            }

            ustBar.Controls.Add(sagAkis);
        }

        // Overlay tarzı yüzen sol kart: üstte #F8FAFC başlık şeridi, altında kaydırılabilir beyaz gövde
        public static Panel SolKartOlustur(string baslik, string altBaslik, out Panel govde, int genislik = 376)
        {
            Panel dis = new Panel
            {
                Dock = DockStyle.Left,
                Width = genislik,
                Padding = new Padding(18, 16, 8, 14),
                BackColor = ArkaPlan
            };

            YuvarlakPanel kart = new YuvarlakPanel
            {
                Dock = DockStyle.Fill,
                KartRengi = Panel,
                BackColor = Panel,
                KenarlikRengi = Kenarlik,
                KoseYaricapi = 12,
                Golge = true,
                BaslikYuksekligi = 62,
                BaslikZemini = YuzeyIkincil,
                Padding = new Padding(2, 64, 5, 8)
            };

            kart.Controls.Add(new Label
            {
                Text = baslik,
                ForeColor = MetinAna,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
                Location = new Point(18, 12),
                AutoSize = true
            });
            kart.Controls.Add(new Label
            {
                Text = altBaslik,
                ForeColor = MetinSoluk,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 8.3F),
                Location = new Point(18, 36),
                Size = new Size(genislik - 72, 18),
                AutoEllipsis = true
            });

            govde = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Panel,
                AutoScroll = true
            };
            kart.Controls.Add(govde);
            dis.Controls.Add(kart);
            return dis;
        }

        // 4 eşit sütunlu mini özet kart şeridi (.tel-kart estetiği, yüksek DPI güvenli)
        public static TableLayoutPanel OzetSeridiOlustur(params OzetKarti[] kartlar)
        {
            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = OzetKarti.OnerilenYukseklik() + 12,
                ColumnCount = kartlar.Length,
                RowCount = 1,
                BackColor = ArkaPlan,
                Padding = new Padding(0, 0, 0, 12),
                Margin = Padding.Empty
            };
            float yuzde = 100f / Math.Max(1, kartlar.Length);
            for (int i = 0; i < kartlar.Length; i++)
            {
                grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, yuzde));
                kartlar[i].Dock = DockStyle.Fill;
                kartlar[i].Margin = new Padding(i == 0 ? 0 : 6, 0, i == kartlar.Length - 1 ? 0 : 6, 0);
                grid.Controls.Add(kartlar[i], i, 0);
            }
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            return grid;
        }

        public static Label BolumBasligi(string metin, int x, int y)
        {
            return new Label
            {
                Text = metin.ToUpperInvariant(),
                ForeColor = MetinSoluk,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI Semibold", 7.8F, FontStyle.Bold),
                Location = new Point(x, y),
                AutoSize = true
            };
        }

        public static Button Buton(string metin, Color arkaPlan, int genislik, int yukseklik)
        {
            bool acik = AcikRenkMi(arkaPlan);
            Color yazi = acik ? MetinAna : Color.White;
            Color kenar = acik ? KenarlikKoyu : Color.Transparent;
            return OzelButon(metin, arkaPlan, yazi, kenar, genislik, yukseklik);
        }

        public static Button YumusakButon(string metin, Color arkaPlan, Color yaziRengi, Color kenarlikRengi, int genislik, int yukseklik) =>
            OzelButon(metin, arkaPlan, yaziRengi, kenarlikRengi, genislik, yukseklik);

        private static YuvarlakButon OzelButon(string metin, Color arkaPlan, Color yaziRengi, Color kenarlikRengi, int genislik, int yukseklik)
        {
            var yaziTipi = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
            Size olcu = TextRenderer.MeasureText(metin, yaziTipi);
            int guvenliGenislik = Math.Max(genislik, olcu.Width + 26);
            int guvenliYukseklik = Math.Max(yukseklik, olcu.Height + 12);

            return new YuvarlakButon
            {
                Text = metin,
                Size = new Size(guvenliGenislik, guvenliYukseklik),
                BackColor = arkaPlan,
                ForeColor = yaziRengi,
                KenarlikRengi = kenarlikRengi,
                KoseYaricapi = guvenliYukseklik <= 28 ? 6 : 8,
                Font = yaziTipi,
                Tag = (arkaPlan, yaziRengi, kenarlikRengi)
            };
        }

        public static void ButonDurumu(Button btn, bool aktif)
        {
            btn.Enabled = aktif;
            if (btn is YuvarlakButon yb)
            {
                if (aktif && yb.Tag is ValueTuple<Color, Color, Color> stil)
                {
                    yb.BackColor = stil.Item1;
                    yb.ForeColor = stil.Item2;
                    yb.KenarlikRengi = stil.Item3;
                }
                yb.Cursor = aktif ? Cursors.Hand : Cursors.Default;
                yb.Invalidate();
                return;
            }

            btn.BackColor = aktif && btn.Tag is Color renk ? renk : PasifButon;
            btn.Cursor = aktif ? Cursors.Hand : Cursors.Default;
        }

        public static YuvarlakPanel Kart(int x, int y, int genislik, int yukseklik, Color? zemin = null, bool golge = false)
        {
            Color kartZemin = zemin ?? YuzeyIkincil;
            return new YuvarlakPanel
            {
                Location = new Point(x, y),
                Size = new Size(genislik, yukseklik),
                BackColor = kartZemin,
                KartRengi = kartZemin,
                KenarlikRengi = Kenarlik,
                KoseYaricapi = 10,
                Golge = golge
            };
        }

        public static Label AlanBasligi(string metin, int x, int y)
        {
            return new Label
            {
                Text = metin,
                ForeColor = MetinSoluk,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI Semibold", 8.4F, FontStyle.Bold),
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
                Font = new Font("Segoe UI Semibold", 7.8F, FontStyle.Bold),
                Location = new Point(14, y),
                AutoSize = true,
                BackColor = Color.Transparent
            };
        }

        public static Label DetayDegeri(string metin, int y, int genislik = 270)
        {
            return new Label
            {
                Text = metin,
                ForeColor = MetinAna,
                Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
                Location = new Point(14, y),
                Size = new Size(genislik, 22),
                AutoEllipsis = true,
                BackColor = Color.Transparent
            };
        }

        public static GirdiKapsayici YuvarlakMetinKutusuOlustur(int x, int y, int genislik, out TextBox tb, string ipucu = "", int yukseklik = 36)
        {
            tb = new TextBox
            {
                Font = new Font("Segoe UI", 9.5F),
                BackColor = GirdiKutusu,
                ForeColor = MetinAna,
                BorderStyle = BorderStyle.None,
                PlaceholderText = ipucu
            };
            return new GirdiKapsayici(tb, x, y, genislik, yukseklik);
        }

        public static TextBox YuvarlakMetinKutusuEkle(Control ebeveyn, int x, int y, int genislik, string ipucu = "", int yukseklik = 36)
        {
            var kapsayici = YuvarlakMetinKutusuOlustur(x, y, genislik, out TextBox tb, ipucu, yukseklik);
            ebeveyn.Controls.Add(kapsayici);
            return tb;
        }

        public static NumericUpDown YuvarlakSayiKutusuEkle(Control ebeveyn, int x, int y, int genislik, decimal min, decimal max, int ondalik = 0, int yukseklik = 36)
        {
            var nud = new NumericUpDown
            {
                Font = new Font("Segoe UI", 9.5F),
                BackColor = GirdiKutusu,
                ForeColor = MetinAna,
                BorderStyle = BorderStyle.None,
                Minimum = min,
                Maximum = max,
                DecimalPlaces = ondalik,
                Increment = ondalik > 0 ? 0.01M : 1
            };
            ebeveyn.Controls.Add(new GirdiKapsayici(nud, x, y, genislik, yukseklik));
            return nud;
        }

        public static ComboBox SecimKutusu(int x, int y, int genislik)
        {
            return new ComboBox
            {
                Location = new Point(x, y),
                Width = genislik,
                Font = new Font("Segoe UI", 9.5F),
                BackColor = GirdiKutusu,
                ForeColor = MetinAna,
                FlatStyle = FlatStyle.Standard,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
        }

        public static DateTimePicker TarihSecici(int x, int y, int genislik)
        {
            return new DateTimePicker
            {
                Location = new Point(x, y),
                Width = genislik,
                Font = new Font("Segoe UI", 9.5F),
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
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.None,
                GridColor = Color.FromArgb(241, 245, 249),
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

            typeof(DataGridView).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(dgv, true);

            Color baslikRengi = YuzeyIkincil;
            Color secimZemin = Color.FromArgb(239, 246, 255);
            Color secimMetin = Color.FromArgb(30, 58, 138);

            dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            dgv.ColumnHeadersDefaultCellStyle.BackColor = baslikRengi;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = MetinSoluk;
            dgv.ColumnHeadersDefaultCellStyle.SelectionBackColor = baslikRengi;
            dgv.ColumnHeadersDefaultCellStyle.SelectionForeColor = MetinSoluk;
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
            dgv.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            dgv.ColumnHeadersDefaultCellStyle.Padding = new Padding(10, 0, 4, 0);
            dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgv.ColumnHeadersHeight = 40;

            dgv.DefaultCellStyle.BackColor = Panel;
            dgv.DefaultCellStyle.ForeColor = MetinAna;
            dgv.DefaultCellStyle.Font = new Font("Segoe UI", 9.2F);
            dgv.DefaultCellStyle.Padding = new Padding(10, 0, 4, 0);
            dgv.DefaultCellStyle.SelectionBackColor = secimZemin;
            dgv.DefaultCellStyle.SelectionForeColor = secimMetin;

            dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 251, 253);
            dgv.AlternatingRowsDefaultCellStyle.ForeColor = MetinAna;
            dgv.AlternatingRowsDefaultCellStyle.SelectionBackColor = secimZemin;
            dgv.AlternatingRowsDefaultCellStyle.SelectionForeColor = secimMetin;

            dgv.RowTemplate.Height = 42;

            dgv.DataBindingComplete += (s, e) =>
            {
                if (dgv.Columns.Contains("Id")) dgv.Columns["Id"]!.Visible = false;
                SutunOranlariniAyarla(dgv);
            };

            dgv.CellPainting += (s, e) =>
            {
                if (e.RowIndex == -1 && e.ColumnIndex >= 0)
                {
                    e.PaintBackground(e.CellBounds, false);
                    e.PaintContent(e.CellBounds);
                    using var cizgi = new Pen(Kenarlik, 1f);
                    e.Graphics!.DrawLine(cizgi, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right, e.CellBounds.Bottom - 1);
                    e.Handled = true;
                    return;
                }
                DurumRozetiHucreCiz(s, e);
            };
            dgv.RowPostPaint += (s, e) =>
            {
                using var cizgi = new Pen(Color.FromArgb(238, 242, 247), 1f);
                int y = e.RowBounds.Bottom - 1;
                e.Graphics.DrawLine(cizgi, e.RowBounds.Left, y, e.RowBounds.Right, y);
            };
            return dgv;
        }

        private static void SutunOranlariniAyarla(DataGridView dgv)
        {
            bool rezervasyonTablosu = dgv.Columns.Contains("Rezervasyon No");
            bool firmaSutunuVar = dgv.Columns.Contains("Firma");
            foreach (DataGridViewColumn col in dgv.Columns)
            {
                switch (col.Name)
                {
                    case "Plaka": col.FillWeight = rezervasyonTablosu ? (firmaSutunuVar ? 98 : 96) : 114; break;
                    case "Firma": col.FillWeight = rezervasyonTablosu ? 96 : 132; break;
                    case "Araç Türü": col.FillWeight = rezervasyonTablosu ? 78 : 88; break;
                    case "Marka / Model": col.FillWeight = 128; break;
                    case "Yıl": col.FillWeight = 52; break;
                    case "Kapasite (kişi)": col.HeaderText = "Kişi"; col.FillWeight = 52; break;
                    case "Konum": col.FillWeight = 94; break;
                    case "Uzaklık (km)": col.HeaderText = "Mesafe"; col.FillWeight = 72; break;
                    case "Rezervasyon No": col.HeaderText = "No"; col.FillWeight = 66; break;
                    case "Sevk Konumu": col.FillWeight = firmaSutunuVar ? 80 : 88; break;
                    case "Başlangıç": col.FillWeight = firmaSutunuVar ? 98 : 104; break;
                    case "Bitiş": col.FillWeight = firmaSutunuVar ? 98 : 104; break;
                    case "Araç Durumu": col.HeaderText = "Araç"; col.FillWeight = 108; break;
                    case "Durum": col.FillWeight = rezervasyonTablosu ? (firmaSutunuVar ? 142 : 158) : 112; break;
                }
            }
        }

        private static void DurumRozetiHucreCiz(object? sender, DataGridViewCellPaintingEventArgs e)
        {
            if (sender is not DataGridView dgv || e.RowIndex < 0 || e.ColumnIndex < 0) return;
            string sutun = dgv.Columns[e.ColumnIndex].Name;
            if (sutun != "Durum" && sutun != "Araç Durumu") return;

            string metin = e.FormattedValue?.ToString() ?? "";
            if (string.IsNullOrEmpty(metin) || metin == "-") return;

            e.PaintBackground(e.CellBounds, true);

            var (zemin, yazi, kenar, nokta) = Etiketler.DurumRozetStili(metin);
            Graphics g = e.Graphics!;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            using var yaziTipi = new Font("Segoe UI Semibold", 8.2F, FontStyle.Bold);
            Size olcu = TextRenderer.MeasureText(metin, yaziTipi);
            int hapGenislik = Math.Min(e.CellBounds.Width - 16, olcu.Width + 24);
            int hapYukseklik = Math.Min(e.CellBounds.Height - 10, Math.Max(24, olcu.Height + 6));
            int x = e.CellBounds.X + 10;
            int y = e.CellBounds.Y + (e.CellBounds.Height - hapYukseklik) / 2;

            RectangleF alan = new(x, y, Math.Max(32, hapGenislik), hapYukseklik);
            using (GraphicsPath yol = YuvarlakYol(alan, hapYukseklik / 2))
            {
                using (var firca = new SolidBrush(zemin)) g.FillPath(firca, yol);
                using (var kalem = new Pen(kenar, 1f)) g.DrawPath(kalem, yol);
            }

            using (var nFirca = new SolidBrush(nokta))
                g.FillEllipse(nFirca, x + 8, y + (hapYukseklik - 6) / 2f, 6, 6);

            Rectangle metinAlani = new(x + 17, y, Math.Max(10, (int)alan.Width - 22), hapYukseklik);
            TextFormatFlags bicim = TextFormatFlags.VerticalCenter | TextFormatFlags.Left |
                                    TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
            TextRenderer.DrawText(g, metin, yaziTipi, metinAlani, yazi, bicim);

            using (var gridKalem = new Pen(dgv.GridColor, 1f))
                g.DrawLine(gridKalem, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right, e.CellBounds.Bottom - 1);

            e.Handled = true;
        }

        // Akış tabanlı başlık şeritli tablo kartı: sağdaki arama/filtre/yenile kontrolleri asla çakışmaz
        public static YuvarlakPanel TabloKartiOlustur(string baslik, out Label sayacEtiketi, out FlowLayoutPanel sagAraclar)
        {
            YuvarlakPanel kart = new YuvarlakPanel
            {
                Dock = DockStyle.Fill,
                KartRengi = Panel,
                BackColor = Panel,
                KenarlikRengi = Kenarlik,
                KoseYaricapi = 12,
                Golge = true,
                BaslikYuksekligi = 56,
                BaslikZemini = YuzeyIkincil,
                Padding = new Padding(10, 2, 12, 10)
            };

            Panel ustSerit = new Panel
            {
                Dock = DockStyle.Top,
                Height = 53,
                BackColor = YuzeyIkincil
            };

            var solBaslik = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                WrapContents = false,
                BackColor = YuzeyIkincil,
                Padding = new Padding(4, 15, 0, 0),
                Margin = Padding.Empty
            };
            solBaslik.Controls.Add(new Label
            {
                Text = baslik,
                ForeColor = MetinAna,
                BackColor = YuzeyIkincil,
                Font = new Font("Segoe UI Semibold", 10.6F, FontStyle.Bold),
                AutoSize = true,
                Margin = new Padding(0, 0, 8, 0)
            });
            sayacEtiketi = new Label
            {
                Text = "",
                ForeColor = MetinSoluk,
                BackColor = YuzeyIkincil,
                Font = new Font("Segoe UI", 8.8F),
                AutoSize = true,
                Margin = new Padding(0, 3, 0, 0)
            };
            solBaslik.Controls.Add(sayacEtiketi);

            sagAraclar = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                FlowDirection = FlowDirection.RightToLeft,
                AutoSize = true,
                WrapContents = false,
                BackColor = YuzeyIkincil,
                Padding = new Padding(0, 9, 2, 0),
                Margin = Padding.Empty
            };

            ustSerit.Controls.Add(solBaslik);
            ustSerit.Controls.Add(sagAraclar);
            kart.Controls.Add(ustSerit);
            return kart;
        }

        public static Label DurumCubugu()
        {
            return new Label
            {
                Dock = DockStyle.Bottom,
                Height = 26,
                ForeColor = MetinSoluk,
                BackColor = ArkaPlan,
                Font = new Font("Segoe UI", 8.4F),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(4, 4, 0, 0)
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

    public static class Etiketler
    {
        public static readonly (string Kod, string Ad)[] AracTurleri =
        {
            ("TRUCK", "Kamyon"),
            ("EXCAVATOR", "Ekskavatör"),
            ("BACKHOE", "Kazıcı Yükleyici (Beko Loder)"),
            ("CRANE", "Mobil Vinç"),
            ("DOZER", "Dozer"),
            ("LOADER", "Yükleyici (Loder)"),
            ("TANKER", "Su / Akaryakıt Tankeri"),
            ("GENERATOR", "Mobil Jeneratör")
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

        private static readonly Dictionary<string, string[]> durumGecisleri = new()
        {
            ["AVAILABLE"] = new[] { "RESERVED", "MAINTENANCE" },
            ["RESERVED"] = new[] { "EN_ROUTE", "AVAILABLE" },
            ["EN_ROUTE"] = new[] { "IN_USE", "AVAILABLE", "MAINTENANCE" },
            ["IN_USE"] = new[] { "AVAILABLE", "MAINTENANCE" },
            ["MAINTENANCE"] = new[] { "AVAILABLE" },
        };

        public static (string Kod, string Ad)[] GecilebilecekDurumlar(string mevcut) =>
            durumGecisleri.TryGetValue(mevcut, out var hedefler)
                ? hedefler.Select(k => (k, AracDurumu(k))).ToArray()
                : Array.Empty<(string, string)>();

        public static string AracDurumRengi(string kod) => kod switch
        {
            "AVAILABLE" => "#16a34a",
            "RESERVED" => "#2563eb",
            "EN_ROUTE" => "#d97706",
            "IN_USE" => "#dc2626",
            "MAINTENANCE" => "#64748b",
            _ => "#2563eb"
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
            "PENDING" => Color.FromArgb(180, 83, 9),
            "CONFIRMED" => Color.FromArgb(29, 78, 216),
            "COMPLETED" => Color.FromArgb(21, 128, 61),
            "CANCELLED" => Color.FromArgb(185, 28, 28),
            _ => Tema.MetinAna
        };

        public static (Color Zemin, Color Yazi, Color Kenar, Color Nokta) DurumRozetStili(string etiket) => etiket switch
        {
            "Müsait" or Tamamlandi => (Tema.BasariYumusak, Color.FromArgb(21, 128, 61), Tema.BasariKenarlik, Tema.Basari),
            "Rezerve" or Onaylandi => (Tema.AnaVurguYumusak, Color.FromArgb(29, 78, 216), Tema.AnaVurguKenarlik, Tema.AnaVurgu),
            "Yolda" or Beklemede => (Tema.AmberYumusak, Color.FromArgb(180, 83, 9), Tema.AmberKenarlik, Tema.Amber),
            "Kullanımda" or IptalEdildi => (Tema.TehlikeYumusak, Color.FromArgb(185, 28, 28), Tema.TehlikeKenarlik, Tema.Tehlike),
            _ => (Tema.IkincilButon, Color.FromArgb(71, 85, 105), Tema.KenarlikKoyu, Tema.MetinSoluk)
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
