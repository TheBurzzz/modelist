using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Modelist
{
    /// <summary>
    /// Sağ altta beliren küçük haber. Yazılan yerden odağı almaz, ses çıkarmaz, kendisi gider; basınca Modelist açılır.
    /// Kalıcı olanı (mola) yalnız çarpıya basınca kapanır.
    /// </summary>
    internal sealed class Bildirim : Form
    {
        const float En = 292, Yazi_ = 40, YaziEn = 226;

        readonly Pencere p;
        readonly List<Alan> alanlar = new List<Alan>();
        string uzerinde;
        Mesaj mesaj;
        DateTime bitis;
        bool fareUstunde, kalici;

        public Bildirim(Pencere sahip)
        {
            p = sahip;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = Renk.Kart;
            Text = Program.Ad;
        }

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int b);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr sonra, int x, int y, int cx, int cy, uint f);

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams c = base.CreateParams;
                c.ExStyle |= 0x08000000 | 0x00000080 | 0x00000008;      // odak almaz, Alt+Tab'da görünmez, üstte
                c.ClassStyle |= 0x00020000;                             // gölge
                return c;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try { int v = 2; DwmSetWindowAttribute(Handle, 33, ref v, 4); } catch { }     // Windows 11: yuvarlak köşe
        }

        /// <summary>Farenin bulunduğu ekranın sağ alt köşesi. Orada Modelist'in penceresi ya da başka haber varsa onun üstü, sığmazsa solu.</summary>
        Rectangle Yeri(Mesaj m, Rectangle[] engel)
        {
            float boy;
            using (Graphics g = CreateGraphics()) boy = Boyu(new Tuval(g, p.K, alanlar, null, null), m);
            Rectangle a = Screen.FromPoint(Cursor.Position).WorkingArea;
            int w = (int)Math.Round(En * p.K), h = (int)Math.Round(boy * p.K), bosluk = (int)(12 * p.K);
            var r = new Rectangle(a.Right - w - bosluk, a.Bottom - h - bosluk, w, h);
            for (int tur = 0; tur < 2; tur++)
                foreach (Rectangle e in engel)
                    if (r.IntersectsWith(e))
                        r = e.Top - h - bosluk >= a.Top ? new Rectangle(r.X, e.Top - h - bosluk, w, h) : new Rectangle(Math.Max(a.Left, e.Left - w - bosluk), a.Bottom - h - bosluk, w, h);
            return r;
        }

        /// <param name="saniye">0: çarpıya basılana kadar durur</param>
        /// <param name="engel">Üstüne binilmeyecek yerler</param>
        public void Goster(Mesaj m, int saniye, params Rectangle[] engel)
        {
            mesaj = m;
            kalici = saniye == 0;
            bitis = Saat.Simdi.AddSeconds(saniye);
            fareUstunde = false;
            uzerinde = null;
            Bounds = Yeri(m, engel);
            if (!Visible) Show();
            try { SetWindowPos(Handle, (IntPtr)(-1), 0, 0, 0, 0, 0x0013); } catch { }
            Invalidate();
        }

        /// <summary>Açık duran haber yeni açılan pencerenin altında kalmasın.</summary>
        public void Cekil(params Rectangle[] engel) { if (Visible && mesaj != null) Bounds = Yeri(mesaj, engel); }

        /// <summary>Süresi dolunca gider; fare üstündeyken bekler. Kalıcı olan beklemeyle gitmez.</summary>
        public void Bak(DateTime simdi)
        {
            if (Visible && !kalici && !fareUstunde && simdi >= bitis) Hide();
        }

        static float Boyu(Tuval t, Mesaj m)
        {
            return 12 + 19 + (m.Metin.Length > 0 ? t.Boy(m.Metin, 12.5f, YaziEn) + 2 : 0) + 12;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            alanlar.Clear();
            e.Graphics.Clear(Renk.Kart);
            if (mesaj == null) return;
            var t = new Tuval(e.Graphics, p.K, alanlar, uzerinde, null);
            Ciz(t, mesaj, Boyu(t, mesaj), Hide);
        }

        /// <summary>Önizleme de bunu kullanır.</summary>
        public static float Ciz(Tuval t, Mesaj m, float boy, Action kapat)
        {
            if (boy <= 0) boy = Boyu(t, m);
            t.Cerceve(0, 0, En, boy, 0, Renk.Kenar);
            t.Kutu(0, 0, 3.5f, boy, 0, m.Renk);
            GozCizim.Kucuk(t, 22, 22, 18, m.Renk);
            t.Yaz(m.Baslik, 14f, Kalinlik.Yari, m.Renk, Yazi_, 12, YaziEn, 20);
            float y = 12 + 20;
            if (m.Metin.Length > 0)
            {
                float h = t.Boy(m.Metin, 12.5f, YaziEn);
                t.Paragraf(m.Metin, 12.5f, Kalinlik.Duz, Renk.Soluk, Yazi_, y, YaziEn, h + 3);
            }
            Color c = t.Uzerinde("kapat") ? Renk.Murekkep : Renk.Silik;
            t.Cizgi(c, 1.4f, En - 20, 15, En - 14, 21);
            t.Cizgi(c, 1.4f, En - 14, 15, En - 20, 21);
            t.Alan("kapat", En - 28, 7, 22, 22, kapat);
            return boy;
        }

        Alan Bul(Point n)
        {
            for (int i = alanlar.Count - 1; i >= 0; i--) if (alanlar[i].Yer.Contains(n)) return alanlar[i];
            return null;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            fareUstunde = true;
            Alan a = Bul(e.Location);
            string id = a == null ? null : a.Id;
            Cursor = kalici && a == null ? Cursors.Default : Cursors.Hand;
            if (id != uzerinde) { uzerinde = id; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            fareUstunde = false;
            if (uzerinde != null) { uzerinde = null; Invalidate(); }
            DateTime enAz = Saat.Simdi.AddSeconds(3);
            if (bitis < enAz) bitis = enAz;
            base.OnMouseLeave(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Alan a = Bul(e.Location);
                if (a != null && a.Tik != null) a.Tik();
                else if (!kalici) { Hide(); p.BugunAc(); p.Goster(); }
            }
            else if (e.Button == MouseButtons.Right && !kalici) Hide();
            base.OnMouseUp(e);
        }
    }
}
