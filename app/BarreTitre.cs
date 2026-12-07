// Tweakium : barre de titre maison, à la place de celle de Windows, dans le style de l'appli.
// Windows garde tout ce qu'il sait faire : la fenêtre a toujours son cadre (bords invisibles pour la redimensionner,
// ombre, coins arrondis de Windows 11), seul le haut du cadre (la barre de titre) est retiré (WM_NCCALCSIZE).
// La barre est dessinée par Tweakium et dit à Windows ce qu'il y a sous la souris (WM_NCHITTEST) :
//  - le vide de la barre = HTCAPTION : glisser pour déplacer, double-clic pour agrandir, Aero Snap (bords de l'écran),
//    Win+flèches, secouer, menu au clic droit (celui de Tweakium, plus bas) ;
//  - le bouton Agrandir = HTMAXBUTTON : Windows 11 y montre les dispositions d'ancrage (Snap Layouts) au survol ;
//  - quelques pixels en haut = HTTOP : redimensionner par le haut, comme une fenêtre normale.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Tweakium
{
    // ----- Un bouton de la barre de titre : réduire, agrandir, fermer -----
    // Carré arrondi de 40 × 32 (rayon 8, comme les boutons de Tweakium), voile de la couleur du texte au survol (8 %,
    // 120 ms), le bouton Fermer passe au rouge du bouton « danger ». La zone cliquable va jusqu'au bord de la barre :
    // fenêtre agrandie, la souris jetée dans le coin en haut à droite tombe sur Fermer.
    public class BoutonLegende : Button
    {
        public const double LargeurVisible = 40, HauteurVisible = 32;
        readonly Border survol, rouge;
        readonly TextBlock glyphe, glypheRouge;
        readonly bool fermer;
        bool dessus, appui, inactif;

        public BoutonLegende(string code, string nom, bool fermer, Thickness marges)
        {
            this.fermer = fermer;
            Template = Modele();
            Focusable = false;
            IsTabStop = false;
            FocusVisualStyle = null;
            VerticalAlignment = VerticalAlignment.Stretch;
            var visible = new Grid();
            visible.Width = LargeurVisible;
            visible.Height = HauteurVisible;
            visible.Margin = marges;
            visible.HorizontalAlignment = HorizontalAlignment.Left;
            visible.VerticalAlignment = VerticalAlignment.Center;
            survol = new Border();
            survol.CornerRadius = new CornerRadius(8);
            survol.Background = Coul.P(Coul.Texte);
            survol.Opacity = 0;
            visible.Children.Add(survol);
            if (fermer)
            {
                rouge = new Border();
                rouge.CornerRadius = new CornerRadius(8);
                rouge.Background = Coul.P(Coul.DangerFond);
                rouge.Opacity = 0;
                visible.Children.Insert(0, rouge);
            }
            glyphe = Glyphe(code, Coul.Menu);
            visible.Children.Add(glyphe);
            if (fermer)
            {
                glypheRouge = Glyphe(code, Coul.DangerTexte);
                glypheRouge.Opacity = 0;
                visible.Children.Add(glypheRouge);
            }
            var zone = new Grid();
            zone.Background = Brushes.Transparent;
            zone.Children.Add(visible);
            Content = zone;
            Width = marges.Left + LargeurVisible + marges.Right;
            Nom = nom;
        }

        static TextBlock Glyphe(string code, string couleur)
        {
            var t = U.Glyphe(code, 10, couleur);
            TextOptions.SetTextRenderingMode(t, TextRenderingMode.Grayscale);   // traits nets sans franges de couleur, comme ceux de Windows
            t.HorizontalAlignment = HorizontalAlignment.Center;
            t.VerticalAlignment = VerticalAlignment.Center;
            return t;
        }

        static ControlTemplate modele;
        static ControlTemplate Modele()
        {
            if (modele != null) return modele;
            var t = new ControlTemplate(typeof(Button));
            var racine = new FrameworkElementFactory(typeof(Border));
            racine.SetValue(Border.BackgroundProperty, Brushes.Transparent);
            racine.AppendChild(new FrameworkElementFactory(typeof(ContentPresenter)));
            t.VisualTree = racine;
            t.Seal();
            modele = t;
            return t;
        }

        public string Code
        {
            set
            {
                glyphe.Text = U.Chr(value);
                if (glypheRouge != null) glypheRouge.Text = U.Chr(value);
            }
        }

        // Infobulle et nom lu par le lecteur d'écran.
        public string Nom
        {
            set
            {
                ToolTip = L.T(value);
                AutomationProperties.SetName(this, L.T(value));
            }
        }

        // Fenêtre au second plan : les symboles pâlissent, comme ceux de Windows.
        public void Actif(bool oui)
        {
            inactif = !oui;
            glyphe.Foreground = Coul.P(inactif && !dessus ? Coul.Discret : Coul.Menu);
        }

        // Survol et appui : venus de WPF, ou de la barre pour le bouton Agrandir (Windows le gère alors comme le sien).
        public void Survol(bool oui) { if (dessus == oui) return; dessus = oui; Peindre(); }
        // Symbole toujours à 10 px, comme ceux de Windows, même quand Tweakium réduit tout son contenu (fenêtre étroite).
        public void TailleSymbole(double echelle)
        {
            double t = 10 / Math.Max(0.5, echelle);
            glyphe.FontSize = t;
            if (glypheRouge != null) glypheRouge.FontSize = t;
        }
        public void Appui(bool oui) { if (appui == oui) return; appui = oui; Peindre(); }

        protected override void OnMouseEnter(MouseEventArgs e) { base.OnMouseEnter(e); Survol(true); }
        protected override void OnMouseLeave(MouseEventArgs e) { base.OnMouseLeave(e); Survol(false); Appui(false); }
        protected override void OnIsPressedChanged(DependencyPropertyChangedEventArgs e) { base.OnIsPressedChanged(e); Appui(IsPressed); }

        void Peindre()
        {
            glyphe.Foreground = Coul.P(inactif && !dessus ? Coul.Discret : Coul.Menu);
            if (fermer)
            {
                double r = dessus || appui ? 1 : 0;
                Animer(rouge, r);
                Animer(glypheRouge, r);
                Animer(glyphe, 1 - r);
                Animer(survol, appui ? 0.08 : 0);
            }
            else Animer(survol, appui ? 0.16 : dessus ? 0.08 : 0);
        }

        static void Animer(UIElement e, double vers)
        {
            var a = new DoubleAnimation(vers, new Duration(TimeSpan.FromMilliseconds(120)));
            a.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut };
            e.BeginAnimation(UIElement.OpacityProperty, a);
        }
    }

    // ----- La barre : branchée sur une fenêtre, elle remplace la barre de titre de Windows -----
    public class BarreTitre
    {
        public readonly Window Fenetre;
        public BoutonLegende Reduire, Agrandir, Fermer;
        readonly List<FrameworkElement> zones = new List<FrameworkElement>();
        readonly bool redimensionnable;
        IntPtr h;
        int bordHaut;          // épaisseur du cadre de Windows (bande du haut pour redimensionner), en pixels
        bool survolMax, appuiMax;
        readonly double HauteurBarre;
        Border ligneHaut;      // Windows 10 : le filet du haut du cadre, que Windows ne dessine plus
        public static readonly bool Windows11 = Environment.OSVersion.Version.Build >= 22000;

        // boutons : où poser réduire / agrandir / fermer ; zones : la barre (le vide de ces zones déplace la fenêtre).
        // hauteur : hauteur de la barre (les boutons la prennent toute) ; bordDroit : place entre Fermer et le bord.
        public static BarreTitre Brancher(Window w, Panel boutons, double hauteur, double bordDroit, params FrameworkElement[] zones)
        {
            var b = new BarreTitre(w, boutons, hauteur, bordDroit, zones);
            return b;
        }

        BarreTitre(Window w, Panel boutons, double hauteur, double bordDroit, FrameworkElement[] lesZones)
        {
            Fenetre = w;
            HauteurBarre = hauteur;
            redimensionnable = w.ResizeMode == ResizeMode.CanResize || w.ResizeMode == ResizeMode.CanResizeWithGrip;
            zones.AddRange(lesZones);
            var entre = new Thickness(2, 0, 2, 0);
            Reduire = new BoutonLegende("E921", "Réduire", false, entre);
            Agrandir = new BoutonLegende("E922", "Agrandir", false, entre);
            Fermer = new BoutonLegende("E8BB", "Fermer", true, new Thickness(2, 0, bordDroit, 0));
            foreach (var x in new[] { Reduire, Agrandir, Fermer }) { x.Height = hauteur; boutons.Children.Add(x); }
            if (!redimensionnable) Agrandir.Visibility = Visibility.Collapsed;
            Reduire.Click += delegate { Commande(SC_MINIMIZE); };
            Agrandir.Click += delegate { Basculer(); };   // clavier ou lecteur d'écran (la souris passe par Windows)
            Fermer.Click += delegate { Commande(SC_CLOSE); };
            w.StateChanged += delegate { MajEtat(); };
            w.Activated += delegate { Actif(true); };
            w.Deactivated += delegate { Actif(false); };
            if (new WindowInteropHelper(w).Handle != IntPtr.Zero) Brancher();
            else w.SourceInitialized += delegate { Brancher(); };
            w.Loaded += delegate { MajEtat(); };
        }

        void Brancher()
        {
            h = new WindowInteropHelper(Fenetre).Handle;
            var source = HwndSource.FromHwnd(h);
            if (source == null) return;
            source.AddHook(Proc);
            try { bordHaut = GetSystemMetrics(SM_CYSIZEFRAME) + GetSystemMetrics(SM_CXPADDEDBORDER); } catch { bordHaut = 8; }
            // Le cadre est recalculé tout de suite, avant que la fenêtre s'affiche : plus de barre de Windows.
            SetWindowPos(h, IntPtr.Zero, 0, 0, 0, 0, SWP_FRAMECHANGED | SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_NOOWNERZORDER);
            if (Windows11)
            {
                int rond = 2;   // DWMWCP_ROUND : coins arrondis de Windows 11
                try { Dwm.DwmSetWindowAttribute(h, 33, ref rond, 4); } catch { }
            }
            Programme.Trace("barre de titre maison branchée (" + (Windows11 ? "Windows 11" : "Windows 10") + ", cadre " + bordHaut + " px)");
        }

        // Échelle du contenu de la fenêtre (Fenetre.Adapter) : les symboles des boutons n'en dépendent pas.
        public void Echelle(double e)
        {
            foreach (var b in new[] { Reduire, Agrandir, Fermer }) b.TailleSymbole(e);
        }

        void Actif(bool oui)
        {
            foreach (var b in new[] { Reduire, Agrandir, Fermer }) b.Actif(oui);
        }

        void MajEtat()
        {
            bool grande = Fenetre.WindowState == WindowState.Maximized;
            Agrandir.Code = grande ? "E923" : "E922";
            Agrandir.Nom = grande ? "Niveau inférieur" : "Agrandir";
            SurvolMax(false);
            AppuiMax(false);
            // Windows 10 dessine un filet autour des fenêtres ; sans le haut du cadre, Tweakium dessine celui du haut.
            if (!Windows11)
            {
                var racine = Fenetre.Content as Grid;
                if (ligneHaut == null && racine != null)
                {
                    ligneHaut = new Border();
                    ligneHaut.Height = 1;
                    ligneHaut.VerticalAlignment = VerticalAlignment.Top;
                    ligneHaut.Background = Coul.P(Coul.BordMoyen);
                    ligneHaut.IsHitTestVisible = false;
                    Grid.SetColumnSpan(ligneHaut, 20);
                    Grid.SetRowSpan(ligneHaut, 20);
                    Panel.SetZIndex(ligneHaut, 9000);
                    racine.Children.Add(ligneHaut);
                }
                if (ligneHaut != null) ligneHaut.Visibility = Fenetre.WindowState == WindowState.Normal ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        void Basculer() { Commande(Fenetre.WindowState == WindowState.Maximized ? SC_RESTORE : SC_MAXIMIZE); }

        void Commande(int sc)
        {
            if (h == IntPtr.Zero) return;
            PostMessage(h, WM_SYSCOMMAND, new IntPtr(sc), IntPtr.Zero);
        }

        void SurvolMax(bool oui)
        {
            if (survolMax == oui) return;
            survolMax = oui;
            if (Agrandir != null) Agrandir.Survol(oui);
        }

        void AppuiMax(bool oui)
        {
            if (appuiMax == oui) return;
            appuiMax = oui;
            if (Agrandir != null) Agrandir.Appui(oui);
        }

        // ----- Messages de Windows -----
        IntPtr Proc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool traite)
        {
            try
            {
                switch (msg)
                {
                    case WM_NCCALCSIZE:
                        if (wParam == IntPtr.Zero) break;
                        traite = true;
                        return CalculerCadre(hwnd, wParam, lParam);
                    case WM_NCHITTEST:
                        traite = true;
                        return new IntPtr(QuoiSous(hwnd, wParam, lParam));
                    case WM_NCMOUSEMOVE:
                        {
                            bool max = wParam.ToInt64() == HTMAXBUTTON;
                            SurvolMax(max);
                            if (!max) AppuiMax(false);
                            var t = new TRACKMOUSEEVENT();
                            t.cbSize = Marshal.SizeOf(typeof(TRACKMOUSEEVENT));
                            t.dwFlags = TME_LEAVE | TME_NONCLIENT;
                            t.hwndTrack = hwnd;
                            TrackMouseEvent(ref t);
                            break;
                        }
                    case WM_NCMOUSELEAVE:
                    case WM_MOUSEMOVE:
                        SurvolMax(false);
                        AppuiMax(false);
                        break;
                    case WM_NCLBUTTONDOWN:
                    case WM_NCLBUTTONDBLCLK:
                        // Le bouton Agrandir est le nôtre : Windows ne doit pas dessiner le sien.
                        if (wParam.ToInt64() != HTMAXBUTTON) break;
                        AppuiMax(true);
                        traite = true;
                        return IntPtr.Zero;
                    case WM_NCLBUTTONUP:
                        {
                            if (wParam.ToInt64() != HTMAXBUTTON) break;
                            bool etait = appuiMax;
                            AppuiMax(false);
                            if (etait) Basculer();
                            traite = true;
                            return IntPtr.Zero;
                        }
                    case WM_NCRBUTTONUP:
                        // Clic droit sur la barre : le menu de la fenêtre, aux couleurs de Tweakium.
                        if (wParam.ToInt64() != HTCAPTION && wParam.ToInt64() != HTMAXBUTTON) break;
                        if (MenuFenetre(PointEcran(lParam), false)) { traite = true; return IntPtr.Zero; }
                        break;
                    case WM_SYSMENU_BARRE:
                        // Maj + clic droit sur le bouton de la barre des tâches, ou clic droit sur sa miniature.
                        if (MenuFenetre(PointEcran(lParam), false)) { traite = true; return IntPtr.Zero; }
                        break;
                    case WM_SYSCOMMAND:
                        // Alt+Espace : le même menu, sous le coin en haut à gauche.
                        if ((wParam.ToInt64() & 0xFFF0) == SC_KEYMENU && lParam.ToInt64() == ' ')
                        {
                            Point coin;
                            try { coin = Fenetre.PointToScreen(new Point(8, HauteurBarre)); } catch { break; }
                            if (MenuFenetre(coin, true)) { traite = true; return IntPtr.Zero; }
                        }
                        break;
                }
            }
            catch (Exception e) { Programme.Trace("Barre de titre : " + e.Message); }
            return IntPtr.Zero;
        }

        static Point PointEcran(IntPtr lParam)
        {
            long v = lParam.ToInt64();
            return new Point(unchecked((short)(v & 0xFFFF)), unchecked((short)((v >> 16) & 0xFFFF)));
        }

        // Cadre de Windows à gauche, à droite et en bas (bords invisibles pour redimensionner, filet, ombre) ; plus rien en haut.
        IntPtr CalculerCadre(IntPtr hwnd, IntPtr wParam, IntPtr lParam)
        {
            var avant = (NCCALCSIZE_PARAMS)Marshal.PtrToStructure(lParam, typeof(NCCALCSIZE_PARAMS));
            int haut = avant.r0.Top, gauche = avant.r0.Left;
            DefWindowProc(hwnd, WM_NCCALCSIZE, wParam, lParam);
            var p = (NCCALCSIZE_PARAMS)Marshal.PtrToStructure(lParam, typeof(NCCALCSIZE_PARAMS));
            int bord = p.r0.Left - gauche;
            p.r0.Top = haut;
            if (IsZoomed(hwnd))
            {
                // Agrandie, la fenêtre déborde de l'écran de l'épaisseur du cadre de chaque côté : le haut aussi.
                p.r0.Top = haut + (bord > 0 ? bord : bordHaut);
                // Barre des tâches masquée automatiquement : 2 pixels libres de son côté, sinon elle ne revient plus.
                BarreMasquee(hwnd, ref p.r0);
            }
            else if (bord > 0) bordHaut = bord;
            Marshal.StructureToPtr(p, lParam, false);
            return IntPtr.Zero;
        }

        static void BarreMasquee(IntPtr hwnd, ref RECT r)
        {
            try
            {
                var abd = new APPBARDATA();
                abd.cbSize = Marshal.SizeOf(typeof(APPBARDATA));
                if ((SHAppBarMessage(ABM_GETSTATE, ref abd).ToInt64() & ABS_AUTOHIDE) == 0) return;
                IntPtr ecran = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
                var mi = new MONITORINFO();
                mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
                if (ecran == IntPtr.Zero || !GetMonitorInfo(ecran, ref mi)) return;
                if (Masquee(ABE_TOP, mi.rcMonitor)) r.Top += 2;
                else if (Masquee(ABE_BOTTOM, mi.rcMonitor)) r.Bottom -= 2;
                else if (Masquee(ABE_LEFT, mi.rcMonitor)) r.Left += 2;
                else if (Masquee(ABE_RIGHT, mi.rcMonitor)) r.Right -= 2;
            }
            catch { }
        }

        static bool Masquee(uint bord, RECT ecran)
        {
            var d = new APPBARDATA();
            d.cbSize = Marshal.SizeOf(typeof(APPBARDATA));
            d.uEdge = bord;
            d.rc = ecran;
            return SHAppBarMessage(ABM_GETAUTOHIDEBAREX, ref d) != IntPtr.Zero;
        }

        // Ce qu'il y a sous la souris, dit à Windows.
        int QuoiSous(IntPtr hwnd, IntPtr wParam, IntPtr lParam)
        {
            // Bords de gauche, de droite, du bas et leurs coins : le cadre de Windows, tel quel.
            int r = DefWindowProc(hwnd, WM_NCHITTEST, wParam, lParam).ToInt32();
            if (r != HTCLIENT) return r;
            Point ecran = PointEcran(lParam);
            bool grande = IsZoomed(hwnd);
            if (!grande && redimensionnable)
            {
                RECT f;
                if (GetWindowRect(hwnd, out f) && ecran.Y < f.Top + bordHaut) return HTTOP;
            }
            if (Agrandir != null && Agrandir.IsVisible && Agrandir.IsEnabled && redimensionnable && SousLaSouris(Agrandir, ecran)) return HTMAXBUTTON;
            foreach (var z in zones)
                if (z.IsVisible && Dedans(z, ecran)) return SurUnControle(ecran) ? HTCLIENT : HTCAPTION;
            return HTCLIENT;
        }

        static bool Dedans(FrameworkElement e, Point ecran)
        {
            try
            {
                if (PresentationSource.FromVisual(e) == null) return false;
                Point p = e.PointFromScreen(ecran);
                return p.X >= 0 && p.Y >= 0 && p.X < e.ActualWidth && p.Y < e.ActualHeight;
            }
            catch { return false; }
        }

        DependencyObject ElementSous(Point ecran)
        {
            try { return Fenetre.InputHitTest(Fenetre.PointFromScreen(ecran)) as DependencyObject; }
            catch { return null; }
        }

        // Le bouton est bien celui qu'on voit à cet endroit (pas sous le voile d'une fenêtre ouverte par-dessus).
        bool SousLaSouris(FrameworkElement b, Point ecran)
        {
            if (!Dedans(b, ecran)) return false;
            for (var d = ElementSous(ecran); d != null; d = Parent(d)) if (ReferenceEquals(d, b)) return true;
            return false;
        }

        // Un bouton, un champ, une liste… : le clic est pour lui, pas pour déplacer la fenêtre.
        bool SurUnControle(Point ecran)
        {
            for (var d = ElementSous(ecran); d != null; d = Parent(d))
            {
                if (d is ButtonBase || d is TextBoxBase || d is PasswordBox || d is Selector || d is Thumb || d is RangeBase) return true;
                if (d is Window) break;
            }
            return false;
        }

        static DependencyObject Parent(DependencyObject d)
        {
            if (d is Visual || d is System.Windows.Media.Media3D.Visual3D) return VisualTreeHelper.GetParent(d) ?? LogicalTreeHelper.GetParent(d);
            return LogicalTreeHelper.GetParent(d);
        }

        // ----- Menu de la fenêtre (clic droit sur la barre, Alt+Espace, barre des tâches) : celui de Tweakium -----
        bool MenuFenetre(Point ecran, bool clavier)
        {
            try
            {
                bool grande = IsZoomed(h), petite = IsIconic(h), normale = !grande && !petite;
                var choix = new List<ChoixMenu>();
                choix.Add(new ChoixMenu("E923", "Restaurer", grande || petite, delegate { Commande(SC_RESTORE); }));
                choix.Add(new ChoixMenu("E7C2", "Déplacer", normale, delegate { Commande(SC_MOVE); }));
                if (redimensionnable) choix.Add(new ChoixMenu("E740", "Taille", normale, delegate { Commande(SC_SIZE); }));
                choix.Add(new ChoixMenu("E921", "Réduire", !petite, delegate { Commande(SC_MINIMIZE); }));
                if (redimensionnable) choix.Add(new ChoixMenu("E922", "Agrandir", !grande, delegate { Commande(SC_MAXIMIZE); }));
                choix.Add(ChoixMenu.Separation());
                var f = new ChoixMenu("E8BB", "Fermer", true, delegate { Commande(SC_CLOSE); });
                f.Raccourci = "Alt+F4";
                choix.Add(f);
                return MenuTweakium.Ouvrir(choix, ecran, clavier, petite ? null : Fenetre, null) != null;
            }
            catch (Exception e) { Programme.Trace("Menu de la fenêtre : " + e.Message); return false; }
        }

        // ----- Windows -----
        const int WM_NCCALCSIZE = 0x0083, WM_NCHITTEST = 0x0084, WM_NCMOUSEMOVE = 0x00A0, WM_NCLBUTTONDOWN = 0x00A1, WM_NCLBUTTONUP = 0x00A2,
            WM_NCLBUTTONDBLCLK = 0x00A3, WM_NCRBUTTONUP = 0x00A5, WM_NCMOUSELEAVE = 0x02A2, WM_MOUSEMOVE = 0x0200, WM_SYSCOMMAND = 0x0112,
            WM_SYSMENU_BARRE = 0x0313;
        public const int HTCLIENT = 1, HTCAPTION = 2, HTMAXBUTTON = 9, HTTOP = 12;
        const int SC_SIZE = 0xF000, SC_MOVE = 0xF010, SC_MINIMIZE = 0xF020, SC_MAXIMIZE = 0xF030, SC_CLOSE = 0xF060, SC_KEYMENU = 0xF100, SC_RESTORE = 0xF120;
        const int SM_CYSIZEFRAME = 33, SM_CXPADDEDBORDER = 92;
        const uint SWP_NOSIZE = 0x1, SWP_NOMOVE = 0x2, SWP_NOZORDER = 0x4, SWP_NOACTIVATE = 0x10, SWP_FRAMECHANGED = 0x20, SWP_NOOWNERZORDER = 0x200;
        const uint TME_LEAVE = 0x2, TME_NONCLIENT = 0x10;
        const uint ABM_GETSTATE = 0x4, ABM_GETAUTOHIDEBAREX = 0xB, ABE_LEFT = 0, ABE_TOP = 1, ABE_RIGHT = 2, ABE_BOTTOM = 3;
        const long ABS_AUTOHIDE = 0x1;
        const uint MONITOR_DEFAULTTONEAREST = 2;

        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] struct NCCALCSIZE_PARAMS { public RECT r0, r1, r2; public IntPtr pos; }
        [StructLayout(LayoutKind.Sequential)] struct TRACKMOUSEEVENT { public int cbSize; public uint dwFlags; public IntPtr hwndTrack; public uint dwHoverTime; }
        [StructLayout(LayoutKind.Sequential)] struct APPBARDATA { public int cbSize; public IntPtr hWnd; public uint uCallbackMessage; public uint uEdge; public RECT rc; public IntPtr lParam; }
        [StructLayout(LayoutKind.Sequential)] struct MONITORINFO { public int cbSize; public RECT rcMonitor, rcWork; public uint dwFlags; }

        [DllImport("user32.dll")] static extern IntPtr DefWindowProc(IntPtr h, int msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr apres, int x, int y, int cx, int cy, uint options);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
        [DllImport("user32.dll")] static extern bool TrackMouseEvent(ref TRACKMOUSEEVENT t);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h, uint options);
        [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr ecran, ref MONITORINFO mi);
        [DllImport("shell32.dll")] static extern IntPtr SHAppBarMessage(uint msg, ref APPBARDATA d);
    }
}
