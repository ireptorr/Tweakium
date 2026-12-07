// Tweakium : petits menus au clic droit (icône près de l'horloge, barre de titre, bouton de la barre des tâches),
// dessinés par Tweakium au lieu des menus de Windows : carte arrondie, symboles, survol et ombre de l'appli.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Tweakium
{
    // Une ligne du menu (ou une séparation).
    public class ChoixMenu
    {
        public string Glyphe, Texte, Raccourci;
        public bool Actif = true, Gras, Separateur;
        public Action Clic;

        public ChoixMenu(string glyphe, string texte, bool actif, Action clic)
        {
            Glyphe = glyphe; Texte = texte; Actif = actif; Clic = clic;
        }
        ChoixMenu() { }
        public static ChoixMenu Separation() { var c = new ChoixMenu(); c.Separateur = true; return c; }
    }

    public class MenuTweakium : Window
    {
        public static MenuTweakium Ouvert;          // menu affiché en ce moment (captures, essais)
        const double Marge = 24;                    // place autour de la carte pour l'ombre (comme les fenêtres de Tweakium)
        readonly Border carte, ombre;
        readonly StackPanel lignes;
        readonly List<Button> boutons = new List<Button>();
        readonly TranslateTransform glisse = new TranslateTransform();
        readonly DispatcherTimer garde;
        bool fermeture;
        DateTime ouverture;

        // Ouvre le menu au point donné (pixels de l'écran) : il part vers le bas et la droite, ou vers le haut et la gauche
        // quand il n'y a pas la place (près de la barre des tâches). clavier : la 1re ligne est déjà choisie.
        public static MenuTweakium Ouvrir(List<ChoixMenu> choix, Point ecran, bool clavier, Window proprio, FrameworkElement entete)
        {
            if (Ouvert != null) { try { Ouvert.Fermer(); } catch { } }
            var m = new MenuTweakium(choix, entete);
            if (proprio != null && proprio.IsVisible && proprio.WindowState != WindowState.Minimized) { try { m.Owner = proprio; } catch { } }
            m.Placer(ecran);
            Ouvert = m;
            m.Show();
            m.Prendre(clavier);
            return m;
        }

        MenuTweakium(List<ChoixMenu> choix, FrameworkElement entete)
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Topmost = true;
            ShowActivated = true;
            SizeToContent = SizeToContent.WidthAndHeight;
            WindowStartupLocation = WindowStartupLocation.Manual;
            UseLayoutRounding = true;
            FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
            FontSize = Police.Corps;
            Foreground = Coul.P(Coul.Texte);
            Title = "Tweakium";
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

            var racine = new Grid();
            ombre = new Border();
            ombre.Margin = new Thickness(Marge);
            ombre.CornerRadius = new CornerRadius(12);
            ombre.Background = Coul.P(Coul.Carte);
            var fx = new DropShadowEffect();
            fx.BlurRadius = 28; fx.ShadowDepth = 6; fx.Direction = 270; fx.Color = Colors.Black;   // la seule ombre de Tweakium
            fx.Opacity = Apparence.Clair ? 0.18 : 0.55;
            ombre.Effect = fx;
            racine.Children.Add(ombre);

            carte = new Border();
            carte.Margin = new Thickness(Marge);
            carte.CornerRadius = new CornerRadius(12);
            carte.Background = Coul.P(Coul.Carte);
            carte.BorderBrush = Coul.P(Coul.BordMoyen);
            carte.BorderThickness = new Thickness(1);
            carte.Padding = new Thickness(4);
            carte.MinWidth = 232;
            lignes = new StackPanel();
            if (entete != null)
            {
                lignes.Children.Add(entete);
                lignes.Children.Add(Trait());
            }
            foreach (var c in choix)
            {
                if (c.Separateur) { lignes.Children.Add(Trait()); continue; }
                var b = Ligne(c);
                boutons.Add(b);
                lignes.Children.Add(b);
            }
            carte.Child = lignes;
            racine.Children.Add(carte);
            ombre.RenderTransform = glisse;
            carte.RenderTransform = glisse;
            Content = racine;
            AutomationProperties.SetName(this, "Tweakium");

            Deactivated += delegate { Fermer(); };
            Closed += delegate { if (ReferenceEquals(Ouvert, this)) Ouvert = null; garde.Stop(); };
            PreviewKeyDown += Touche;
            // Clic ailleurs (même si Windows n'a pas laissé le menu passer devant) : il se ferme.
            garde = new DispatcherTimer(DispatcherPriority.Input);
            garde.Interval = TimeSpan.FromMilliseconds(60);
            garde.Tick += delegate { Garder(); };
        }

        static Border Trait()
        {
            var t = new Border();
            t.Height = 1;
            t.Background = Coul.P(Coul.Bord);
            t.Margin = new Thickness(8, 4, 8, 4);
            t.IsHitTestVisible = false;
            return t;
        }

        // Une ligne : symbole, texte, raccourci à droite. Survol et choix au clavier = même fond (--bg-hover).
        Button Ligne(ChoixMenu c)
        {
            var b = new Button();
            b.Template = Modele();
            b.FocusVisualStyle = null;
            b.IsEnabled = c.Actif;
            b.Background = Brushes.Transparent;
            b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            b.MinHeight = 34;
            b.Padding = new Thickness(10, 0, 14, 0);
            var g = U.Grille("Auto", "*", "Auto");
            var ic = U.Glyphe(c.Glyphe ?? "", 14, Coul.Menu);
            ic.Width = 18;
            ic.TextAlignment = TextAlignment.Center;
            ic.Margin = new Thickness(0, 0, 12, 0);
            U.Cellule(g, ic, 0);
            var tx = c.Gras ? U.Gras(c.Texte, Coul.Texte, Police.Corps) : U.Texte(c.Texte, Coul.Texte, Police.Corps);
            tx.TextWrapping = TextWrapping.NoWrap;
            tx.VerticalAlignment = VerticalAlignment.Center;
            U.Cellule(g, tx, 1);
            if (!string.IsNullOrEmpty(c.Raccourci))
            {
                var r = new TextBlock();   // une touche ne se traduit pas
                r.Text = c.Raccourci;
                r.Foreground = Coul.P(Coul.Discret);
                r.FontSize = Police.Petit;
                r.VerticalAlignment = VerticalAlignment.Center;
                r.Margin = new Thickness(24, 0, 0, 0);
                U.Cellule(g, r, 2);
            }
            b.Content = g;
            AutomationProperties.SetName(b, L.T(c.Texte));
            b.MouseEnter += delegate { if (b.IsEnabled) b.Focus(); };
            b.GotKeyboardFocus += delegate { b.Background = Coul.P(Coul.Survol); };
            b.LostKeyboardFocus += delegate { b.Background = Brushes.Transparent; };
            b.Click += delegate { Choisir(c); };
            return b;
        }

        static ControlTemplate modele;
        static ControlTemplate Modele()
        {
            if (modele != null) return modele;
            var t = new ControlTemplate(typeof(Button));
            var fond = new FrameworkElementFactory(typeof(Border));
            fond.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            fond.SetBinding(Border.BackgroundProperty, new Binding("Background") { RelativeSource = RelativeSource.TemplatedParent });
            fond.SetBinding(Border.PaddingProperty, new Binding("Padding") { RelativeSource = RelativeSource.TemplatedParent });
            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            fond.AppendChild(cp);
            t.VisualTree = fond;
            var gris = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
            gris.Setters.Add(new Setter(UIElement.OpacityProperty, 0.4));
            t.Triggers.Add(gris);
            t.Seal();
            modele = t;
            return t;
        }

        void Choisir(ChoixMenu c)
        {
            if (c == null || !c.Actif) return;
            Fermer();
            if (c.Clic != null) U.Plus_tard(c.Clic);
        }

        public void Fermer()
        {
            if (fermeture) return;
            fermeture = true;
            try { Close(); } catch { }
        }

        // ----- Place : au point demandé, dans la zone de travail de l'écran -----
        void Placer(Point ecran)
        {
            double echelle = Echelle();
            carte.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            double l = (carte.DesiredSize.Width - 2 * Marge) * echelle, hh = (carte.DesiredSize.Height - 2 * Marge) * echelle;
            var zone = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point((int)ecran.X, (int)ecran.Y)).WorkingArea;
            double x = ecran.X, y = ecran.Y;
            bool versLeHaut = false;
            if (x + l > zone.Right) x = Math.Max(zone.Left, ecran.X - l);
            if (y + hh > zone.Bottom) { y = Math.Max(zone.Top, Math.Min(ecran.Y, zone.Bottom) - hh); versLeHaut = true; }
            if (x < zone.Left) x = zone.Left;
            if (y < zone.Top) y = zone.Top;
            Left = x / echelle - Marge;
            Top = y / echelle - Marge;
            // Entrée : 4 px de glissement depuis le point d'ouverture et fondu, 160 ms (coupés si Windows coupe les animations).
            if (SystemParameters.ClientAreaAnimation && Captures.Dossier == null)
            {
                var e = new QuadraticEase { EasingMode = EasingMode.EaseOut };
                var g = new DoubleAnimation(versLeHaut ? 4 : -4, 0, new Duration(TimeSpan.FromMilliseconds(160)));
                g.EasingFunction = e;
                glisse.BeginAnimation(TranslateTransform.YProperty, g);
                var f = new DoubleAnimation(0, 1, new Duration(TimeSpan.FromMilliseconds(160)));
                f.EasingFunction = e;
                ((UIElement)Content).BeginAnimation(UIElement.OpacityProperty, f);
            }
        }

        // Pixels de l'écran par pixel WPF (Tweakium suit la mise à l'échelle de Windows).
        static double Echelle()
        {
            try
            {
                var s = U.Fenetre != null ? PresentationSource.FromVisual(U.Fenetre) : null;
                if (s != null && s.CompositionTarget != null) return s.CompositionTarget.TransformToDevice.M11;
                using (var g = System.Drawing.Graphics.FromHwnd(IntPtr.Zero)) return g.DpiX / 96.0;
            }
            catch { return 1; }
        }

        // Le menu passe devant pour recevoir le clavier, et se ferme dès qu'on clique ailleurs.
        void Prendre(bool clavier)
        {
            ouverture = DateTime.Now;
            try
            {
                IntPtr h = new WindowInteropHelper(this).Handle;
                Activate();
                SetForegroundWindow(h);
            }
            catch { }
            Focus();
            if (clavier) Suivant(1);
            garde.Start();
        }

        void Garder()
        {
            if (fermeture || (DateTime.Now - ouverture).TotalMilliseconds < 200) return;
            bool clic = (GetAsyncKeyState(0x01) & 0x8000) != 0 || (GetAsyncKeyState(0x02) & 0x8000) != 0;
            if (!clic) return;
            POINT p;
            if (!GetCursorPos(out p)) return;
            try
            {
                Point dans = carte.PointFromScreen(new Point(p.X, p.Y));
                if (dans.X >= 0 && dans.Y >= 0 && dans.X < carte.ActualWidth && dans.Y < carte.ActualHeight) return;
            }
            catch { }
            Fermer();
        }

        void Touche(object s, KeyEventArgs e)
        {
            Key k = e.Key == Key.System ? e.SystemKey : e.Key;
            switch (k)
            {
                case Key.Escape: case Key.LeftAlt: case Key.RightAlt: case Key.F10:
                    e.Handled = true; Fermer(); break;
                case Key.Down: e.Handled = true; Suivant(1); break;
                case Key.Up: e.Handled = true; Suivant(-1); break;
                case Key.Home: e.Handled = true; Aller(boutons.FirstOrDefault(b => b.IsEnabled)); break;
                case Key.End: e.Handled = true; Aller(boutons.LastOrDefault(b => b.IsEnabled)); break;
                case Key.Enter: case Key.Space:
                    {
                        // Pas la touche gardée enfoncée ni Alt+Espace qui vient d'ouvrir le menu : seulement un vrai appui.
                        if (e.IsRepeat || e.Key == Key.System) break;
                        var b = Keyboard.FocusedElement as Button;
                        if (b != null && boutons.Contains(b)) { e.Handled = true; b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, b)); }
                        break;
                    }
            }
        }

        void Suivant(int sens)
        {
            var actifs = boutons.Where(b => b.IsEnabled).ToList();
            if (actifs.Count == 0) return;
            int i = actifs.IndexOf(Keyboard.FocusedElement as Button);
            i = i < 0 ? (sens > 0 ? 0 : actifs.Count - 1) : (i + sens + actifs.Count) % actifs.Count;
            Aller(actifs[i]);
        }

        static void Aller(Button b) { if (b != null) b.Focus(); }

        // ----- En-tête du menu de l'icône près de l'horloge : le logo de Tweakium et sa version -----
        public static FrameworkElement Entete()
        {
            var sp = U.Pile(Orientation.Horizontal);
            sp.Margin = new Thickness(10, 8, 14, 6);
            var logo = Logo(20);
            logo.Margin = new Thickness(0, 0, 10, 0);
            sp.Children.Add(logo);
            var nom = new TextBlock();   // un nom ne se traduit pas
            nom.Text = "Tweakium";
            nom.FontWeight = FontWeights.SemiBold;
            nom.FontSize = Police.Nom;
            nom.Foreground = Coul.P(Coul.Texte);
            nom.VerticalAlignment = VerticalAlignment.Center;
            sp.Children.Add(nom);
            var v = new TextBlock();
            v.Text = Programme.Version;
            v.FontSize = Police.Petit;
            v.Foreground = Coul.P(Coul.Discret);
            v.VerticalAlignment = VerticalAlignment.Center;
            v.Margin = new Thickness(8, 1, 0, 0);
            sp.Children.Add(v);
            sp.IsHitTestVisible = false;
            return sp;
        }

        // Le logo : un T dont la barre est un interrupteur allumé (carrés arrondis, jamais de rond), comme en haut du menu.
        public static Border Logo(double taille)
        {
            var b = new Border();
            b.Width = taille; b.Height = taille;
            b.CornerRadius = new CornerRadius(taille * 6 / 26);
            b.Background = Coul.P(Coul.Texte);
            var cv = new Canvas();
            cv.Width = 64; cv.Height = 64;
            cv.Children.Add(Rect(12, 13, 40, 14, 3, Coul.Fond));
            cv.Children.Add(Rect(26.5, 26, 11, 26, 2.5, Coul.Fond));
            cv.Children.Add(Rect(40, 16, 9, 8, 1.6, Coul.Texte));
            var vb = new Viewbox();
            vb.Width = taille; vb.Height = taille;
            vb.Child = cv;
            b.Child = vb;
            return b;
        }

        static Rectangle Rect(double x, double y, double l, double h, double r, string couleur)
        {
            var e = new Rectangle();
            e.Width = l; e.Height = h; e.RadiusX = r; e.RadiusY = r;
            e.Fill = Coul.P(couleur);
            Canvas.SetLeft(e, x); Canvas.SetTop(e, y);
            return e;
        }

        [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int touche);
        [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
    }
}
