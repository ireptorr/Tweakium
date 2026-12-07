// Tweakium : petit écran de démarrage, affiché tout de suite au clic et fermé quand la fenêtre est prête.
// Dessiné à la main (Windows Forms, sur son propre fil : il s'affiche avant que WPF soit chargé) dans le style de l'appli :
// carte du thème, logo, nom et version comme en haut du menu, une fine barre qui glisse (au lieu de la barre verte de Windows).
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Threading;
using WF = System.Windows.Forms;

namespace Tweakium
{
    public class EcranDemarrage
    {
        FormeDemarrage fenetre;
        volatile bool ferme;

        public void Lancer()
        {
            // Net à 125 %, 150 %… : le même réglage que WPF prend ensuite pour toute l'appli (sinon Windows étire l'image, floue).
            try { SetProcessDPIAware(); } catch { }
            var t = new Thread(delegate ()
            {
                if (ferme) return;
                var f = new FormeDemarrage();
                fenetre = f;
                f.Shown += delegate { if (ferme) f.Close(); };
                WF.Application.Run(f);
            });
            t.IsBackground = true;
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
        }

        public void Fermer()
        {
            ferme = true;
            try
            {
                var f = fenetre;
                if (f != null && f.IsHandleCreated) f.BeginInvoke(new Action(delegate { f.Close(); }));
            }
            catch { }
        }

        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    }

    class FormeDemarrage : WF.Form
    {
        const int Largeur = 320, Hauteur = 100, Bord = 20, Logo = 36;
        const int HautBarre = 76, EpaisseurBarre = 3, LongueurSegment = 72;
        const double Tour = 1.6;   // secondes pour un aller de la barre (sinus aller-retour, comme la progression sans pourcentage)
        readonly float s;
        readonly Color fond, bord, texte, sous, piste, encre;
        readonly Font titre, version, petit;
        readonly string chargement;
        readonly WF.Timer minuteur = new WF.Timer();
        readonly Stopwatch chrono = Stopwatch.StartNew();
        bool arrondie;

        public FormeDemarrage()
        {
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) s = g.DpiX / 96f;
            FormBorderStyle = WF.FormBorderStyle.None;
            StartPosition = WF.FormStartPosition.CenterScreen;
            ShowInTaskbar = true;
            Text = "Tweakium";
            try { Icon = Icon.ExtractAssociatedIcon(WF.Application.ExecutablePath); } catch { }
            SetStyle(WF.ControlStyles.AllPaintingInWmPaint | WF.ControlStyles.UserPaint | WF.ControlStyles.OptimizedDoubleBuffer, true);
            ClientSize = new Size(P(Largeur), P(Hauteur));
            fond = Apparence.Forms(Coul.Surface);
            bord = Apparence.Forms(Coul.BordMoyen);
            texte = Apparence.Forms(Coul.Texte);
            sous = Apparence.Forms(Coul.Sous);
            piste = Apparence.Forms(Coul.BordMoyen);
            encre = Apparence.Forms(Coul.Fond);
            BackColor = fond;
            titre = Police(20, true, "Segoe UI Variable Display Semib", "Segoe UI Variable Display Semibold", "Segoe UI Semibold");
            version = Police(12, false, "Segoe UI Variable Text", "Segoe UI");
            petit = Police(13, false, "Segoe UI Variable Text", "Segoe UI");
            chargement = L.Fr ? "Chargement…" : L.Code == "es" ? "Cargando…" : L.Code == "pt" ? "Carregando…" : L.Code == "de" ? "Wird geladen…" : "Loading…";
            minuteur.Interval = 15;
            minuteur.Tick += delegate { Invalidate(new Rectangle(P(Bord), P(HautBarre), P(Largeur - 2 * Bord), P(EpaisseurBarre) + 1)); };
        }

        int P(double v) { return (int)Math.Round(v * s); }

        // Petite ombre de Windows autour de la carte.
        protected override WF.CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ClassStyle |= 0x00020000;   // CS_DROPSHADOW
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            // Windows 11 : coins arrondis et filet dessinés par Windows (lissés), dans la couleur du bord de Tweakium.
            if (Environment.OSVersion.Version.Build < 22000) return;
            try
            {
                int rond = 2;   // DWMWCP_ROUND
                arrondie = Dwm.DwmSetWindowAttribute(Handle, 33, ref rond, 4) == 0;
                int c = bord.R | (bord.G << 8) | (bord.B << 16);
                if (arrondie) Dwm.DwmSetWindowAttribute(Handle, 34, ref c, 4);   // DWMWA_BORDER_COLOR
            }
            catch { arrondie = false; }
        }

        protected override void OnShown(EventArgs e) { base.OnShown(e); minuteur.Start(); }
        protected override void OnFormClosed(WF.FormClosedEventArgs e) { minuteur.Stop(); base.OnFormClosed(e); }

        protected override void OnPaint(WF.PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(fond);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            // Windows 10 : coins droits, filet dessiné ici.
            if (!arrondie) using (var p = new Pen(bord)) g.DrawRectangle(p, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);

            DessinerLogo(g, P(Bord), P(Bord), P(Logo));
            var f = WF.TextFormatFlags.NoPadding | WF.TextFormatFlags.NoPrefix | WF.TextFormatFlags.SingleLine;
            int x = P(Bord + Logo + 14);
            WF.TextRenderer.DrawText(g, "Tweakium", titre, new Point(x, P(16)), texte, f);
            Size t = WF.TextRenderer.MeasureText(g, "Tweakium", titre, Size.Empty, f);
            WF.TextRenderer.DrawText(g, Programme.Version, version, new Point(x + t.Width + P(8), P(25)), sous, f);
            WF.TextRenderer.DrawText(g, chargement, petit, new Point(x, P(40)), sous, f);

            // Barre sans pourcentage : un segment de la couleur du texte qui glisse dans une piste fine.
            var piste_ = new Rectangle(P(Bord), P(HautBarre), P(Largeur - 2 * Bord), P(EpaisseurBarre));
            g.SmoothingMode = SmoothingMode.None;
            using (var b = new SolidBrush(piste)) g.FillRectangle(b, piste_);
            double u = (chrono.Elapsed.TotalSeconds % (2 * Tour)) / Tour;          // 0 → 2 : aller puis retour
            double avance = u <= 1 ? u : 2 - u;
            double lisse = 0.5 - 0.5 * Math.Cos(Math.PI * avance);                // sinus : doux au départ et à l'arrivée
            int seg = P(LongueurSegment);
            int xs = piste_.Left + (int)Math.Round((piste_.Width - seg) * lisse);
            using (var b = new SolidBrush(texte)) g.FillRectangle(b, new Rectangle(xs, piste_.Top, seg, piste_.Height));
        }

        // Le logo de Tweakium : un T dont la barre est un interrupteur allumé, dans un carré arrondi (comme en haut du menu).
        void DessinerLogo(Graphics g, float x, float y, float t)
        {
            float k = t / 64f;
            using (var b = new SolidBrush(texte))
            using (var p = Arrondi(x, y, t, t, t * 6 / 26)) g.FillPath(b, p);
            using (var b = new SolidBrush(encre))
            {
                using (var p = Arrondi(x + 12 * k, y + 13 * k, 40 * k, 14 * k, 3 * k)) g.FillPath(b, p);
                using (var p = Arrondi(x + 26.5f * k, y + 26 * k, 11 * k, 26 * k, 2.5f * k)) g.FillPath(b, p);
            }
            using (var b = new SolidBrush(texte))
            using (var p = Arrondi(x + 40 * k, y + 16 * k, 9 * k, 8 * k, 1.6f * k)) g.FillPath(b, p);
        }

        static GraphicsPath Arrondi(float x, float y, float l, float h, float r)
        {
            var p = new GraphicsPath();
            float d = Math.Max(0.1f, r * 2);
            p.AddArc(x, y, d, d, 180, 90);
            p.AddArc(x + l - d, y, d, d, 270, 90);
            p.AddArc(x + l - d, y + h - d, d, d, 0, 90);
            p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        // Police de Windows 11 si elle est là, sinon celle de Windows 10.
        Font Police(float px, bool gras, params string[] noms)
        {
            foreach (string n in noms)
            {
                try
                {
                    var f = new Font(n, px * s, gras && n == "Segoe UI" ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
                    if (string.Equals(f.Name, n, StringComparison.OrdinalIgnoreCase)) return f;
                    f.Dispose();
                }
                catch { }
            }
            return new Font("Segoe UI", px * s, gras ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
        }
    }
}
