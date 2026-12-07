// Tweakium : fenêtres de dialogue dans le style de l'appli (carte arrondie, voile sur la fenêtre, boutons de Tweakium).
// Plus aucune boîte de message de Windows : U.Question, U.Oui et U.NouvelleFenetre passent par ici.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

namespace Tweakium
{
    // ----- Fenêtre sans cadre Windows : carte arrondie aux couleurs du thème, petite barre du haut avec la croix -----
    // Le contenu posé dans Content est placé automatiquement sous la barre (les anciennes fenêtres en profitent sans changement).
    public class FenetreTweakium : Window
    {
        public const double Marge = 24;             // place autour de la carte pour l'ombre
        public static FenetreTweakium Ouverte;      // fenêtre affichée en ce moment (captures)
        readonly Grid racine;
        readonly Border carte, ombre;
        readonly ContentPresenter zone;
        readonly TextBlock titreBarre;
        bool pose;

        public FenetreTweakium()
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            SizeToContent = SizeToContent.Height;
            UseLayoutRounding = true;
            FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
            FontSize = Police.Corps;
            Foreground = Coul.P(Coul.Texte);
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            if (U.Fenetre != null)
            {
                try { Resources.MergedDictionaries.Add(U.Fenetre.Resources); } catch { }
                // Posée au centre de la fenêtre active (une autre fenêtre de Tweakium, par exemple), sinon de la fenêtre principale.
                Window proprio = null;
                try
                {
                    foreach (Window x in Application.Current.Windows)
                        if (x.IsActive && x.IsVisible && !ReferenceEquals(x, this)) { proprio = x; break; }
                }
                catch { }
                if (proprio == null && U.Fenetre.IsVisible) proprio = U.Fenetre;
                if (proprio != null) { Owner = proprio; WindowStartupLocation = WindowStartupLocation.CenterOwner; }
            }
            try { MaxHeight = SystemParameters.WorkArea.Height - 16; } catch { }

            racine = new Grid();
            // L'ombre est sur un calque à part : posée sur la carte, elle rendrait le texte flou.
            ombre = new Border();
            ombre.Margin = new Thickness(Marge);
            ombre.CornerRadius = new CornerRadius(12);
            ombre.Background = Coul.P(Coul.Surface);
            var fx = new DropShadowEffect();
            fx.BlurRadius = 28; fx.ShadowDepth = 6; fx.Direction = 270; fx.Color = Colors.Black;   // la seule ombre de Tweakium (boîtes, panneau du profil, toast)
            fx.Opacity = Apparence.Clair ? 0.18 : 0.55;
            ombre.Effect = fx;
            racine.Children.Add(ombre);

            carte = new Border();
            carte.Margin = new Thickness(Marge);
            carte.CornerRadius = new CornerRadius(12);
            carte.Background = Coul.P(Coul.Surface);
            carte.BorderBrush = Coul.P(Coul.Bord);
            carte.BorderThickness = new Thickness(1);
            var g = new Grid();
            U.Lignes(g, "Auto", "*");
            var barre = U.Grille("*", "Auto");
            barre.Background = Brushes.Transparent;
            barre.Margin = new Thickness(22, 8, 8, 0);
            titreBarre = U.Texte("Tweakium", Coul.Discret, Police.Petit);
            titreBarre.VerticalAlignment = VerticalAlignment.Center;
            titreBarre.TextWrapping = TextWrapping.NoWrap;
            titreBarre.TextTrimming = TextTrimming.CharacterEllipsis;
            // Même bouton Fermer que la barre de titre de la fenêtre principale (BarreTitre.cs) : rouge du bouton « danger » au survol.
            var fermer = new BoutonLegende("E8BB", "Fermer", true, new Thickness(0));
            fermer.Height = BoutonLegende.HauteurVisible;
            fermer.Click += delegate { Close(); };
            U.Cellule(barre, titreBarre, 0);
            U.Cellule(barre, fermer, 1);
            barre.MouseLeftButtonDown += delegate (object s, MouseButtonEventArgs e)
            {
                if (e.ButtonState != MouseButtonState.Pressed) return;
                try { DragMove(); } catch { }
            };
            U.Rang(g, barre, 0);
            zone = new ContentPresenter();
            U.Rang(g, zone, 1);
            carte.Child = g;
            racine.Children.Add(carte);
            pose = true;
            Content = racine;
            pose = false;

            SourceInitialized += delegate { if (!string.IsNullOrEmpty(Title)) titreBarre.Text = L.T(Title); };
            Loaded += delegate { Ouverte = this; Voile.Montrer(); Apparaitre(); };
            Closed += delegate { if (ReferenceEquals(Ouverte, this)) Ouverte = null; Voile.Cacher(); };
            PreviewKeyDown += delegate (object s, KeyEventArgs e)
            {
                if (e.Key != Key.Escape) return;
                e.Handled = true;
                Close();
            };
        }

        // Le contenu donné par l'appelant va sous la barre du haut.
        protected override void OnContentChanged(object ancien, object nouveau)
        {
            base.OnContentChanged(ancien, nouveau);
            if (pose || ReferenceEquals(nouveau, racine)) return;
            pose = true;
            try
            {
                Content = racine;
                zone.Content = nouveau;
            }
            finally { pose = false; }
        }

        // Le contenu réel (sous la barre), pour les captures.
        public FrameworkElement Racine { get { return racine; } }

        // Entrée douce : 10 px de glissement et fondu, 170 ms.
        void Apparaitre()
        {
            var d = new Duration(TimeSpan.FromMilliseconds(160));   // une seule durée d'entrée : 160 ms
            var tt = new TranslateTransform(0, 10);
            carte.RenderTransform = tt;
            ombre.RenderTransform = tt;
            var glisse = new DoubleAnimation(10, 0, d);
            glisse.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut };
            tt.BeginAnimation(TranslateTransform.YProperty, glisse);
            var fondu = new DoubleAnimation(0, 1, d);
            fondu.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut };
            racine.BeginAnimation(UIElement.OpacityProperty, fondu);
        }
    }

    // ----- Voile sombre sur la fenêtre principale tant qu'une fenêtre de dialogue est ouverte -----
    public static class Voile
    {
        static Border voile;
        static int ouvertes;

        public static void Montrer()
        {
            ouvertes++;
            var f = U.Fenetre;
            if (f == null || !f.IsVisible) return;
            var g = f.Content as Grid;
            if (g == null) return;
            if (voile == null)
            {
                voile = new Border();
                Grid.SetColumnSpan(voile, 20);
                Grid.SetRowSpan(voile, 20);
                Panel.SetZIndex(voile, 10000);
            }
            voile.Background = new SolidColorBrush(Color.FromArgb(Apparence.Clair ? (byte)0x59 : (byte)0xA0, 0, 0, 0));
            if (voile.Parent == null) g.Children.Add(voile);
            voile.Visibility = Visibility.Visible;
            voile.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, new Duration(TimeSpan.FromMilliseconds(160))));
        }

        public static void Cacher()
        {
            ouvertes = Math.Max(0, ouvertes - 1);
            if (ouvertes > 0 || voile == null) return;
            voile.BeginAnimation(UIElement.OpacityProperty, null);
            voile.Visibility = Visibility.Collapsed;
        }
    }

    // ----- Un bouton de la fenêtre -----
    public class Choix
    {
        public string Texte, Glyphe;
        public MessageBoxResult R;
        public bool Principal;      // le bouton plein, à droite (couleur du risque s'il y en a un)
        public bool Lien;           // bouton discret, à gauche (« Tout arrêter »)
        public Choix(string texte, MessageBoxResult r) { Texte = texte; R = r; }
    }

    // ----- Ce que montre une fenêtre : titre, risque, texte, blocs, alerte, contenu libre, boutons -----
    public class ContenuBoite
    {
        public string Barre = "Tweakium";               // petit texte de la barre du haut
        public string Titre, Niveau, Glyphe, Couleur;   // Niveau : « S », « A », « C » ou null
        public string Intro;
        public List<string[]> Blocs = new List<string[]>();   // { titre, texte }
        public string Alerte, CouleurAlerte;
        public UIElement Extra;                         // contenu libre sous le texte (questions…)
        public List<Choix> Choix = new List<Choix>();
        public MessageBoxResult SiFerme = MessageBoxResult.Cancel;   // Échap ou croix
        public string CouleurPrincipal;                 // fond du bouton principal (sinon : couleur du risque, ou blanc)
        public bool Danger;                             // pas de bouton par défaut (Entrée ne valide pas)
        public double Largeur = 580;
        public Action<Button> PrincipalCree;
    }

    public static class Boite
    {
        // Montre la fenêtre et attend la réponse (depuis n'importe quel fil).
        public static MessageBoxResult Montrer(ContenuBoite c)
        {
            var app = Application.Current;
            if (app != null && !app.Dispatcher.CheckAccess())
            {
                MessageBoxResult r0 = c.SiFerme;
                app.Dispatcher.Invoke(new Action(delegate { r0 = Montrer(c); }));
                return r0;
            }
            MessageBoxResult res = c.SiFerme;
            var w = Construire(c, delegate (MessageBoxResult r) { res = r; });
            try { w.ShowDialog(); }
            catch (Exception e) { Programme.Trace("Fenêtre de dialogue : " + e); }
            return res;
        }

        public static string GlypheNiveau(string n) { return n == "C" ? "E783" : (n == "A" ? "E7BA" : (n == "S" ? "E73E" : "E897")); }

        public static FenetreTweakium Construire(ContenuBoite c, Action<MessageBoxResult> fin)
        {
            var w = new FenetreTweakium();
            w.Title = c.Barre ?? "Tweakium";
            w.Width = c.Largeur + 2 * FenetreTweakium.Marge;
            string coul = c.Couleur ?? (c.Niveau != null ? Coul.Niveau(c.Niveau) : Coul.Texte);

            var sp = new StackPanel();
            sp.Margin = new Thickness(28, 6, 28, 4);
            var haut = U.Grille("Auto", "*");
            var ic = U.Icone(c.Glyphe ?? GlypheNiveau(c.Niveau), coul, 44, 10, 20);
            ic.Margin = new Thickness(0, 0, 16, 0);
            ic.VerticalAlignment = VerticalAlignment.Top;
            var tx = new StackPanel();
            tx.VerticalAlignment = VerticalAlignment.Center;
            var titre = U.Titre(c.Titre ?? "", Police.Section);
            titre.TextWrapping = TextWrapping.Wrap;
            titre.LineHeight = 25;
            tx.Children.Add(titre);
            if (c.Niveau != null)
            {
                var r = U.Risque(c.Niveau);
                r.Margin = new Thickness(0, 6, 0, 0);
                r.HorizontalAlignment = HorizontalAlignment.Left;
                tx.Children.Add(r);
            }
            U.Cellule(haut, ic, 0);
            U.Cellule(haut, tx, 1);
            sp.Children.Add(haut);

            if (!string.IsNullOrEmpty(c.Intro))
            {
                var intro = U.Texte(c.Intro.Trim(), Coul.Neutre, Police.Nom, new Thickness(0, 16, 0, 0));
                intro.LineHeight = 21;
                sp.Children.Add(intro);
            }
            var blocs = c.Blocs.Where(b => b != null && b.Length >= 2 && !string.IsNullOrEmpty(b[1])).ToList();
            if (blocs.Count > 0)
            {
                var cadre = new Border();
                cadre.Margin = new Thickness(0, 16, 0, 0);
                cadre.Padding = new Thickness(16, 2, 16, 14);
                cadre.CornerRadius = new CornerRadius(12);
                cadre.Background = Coul.P(Coul.Carte);
                cadre.BorderBrush = Coul.P(Coul.Bord);
                cadre.BorderThickness = new Thickness(1);
                var pile = new StackPanel();
                foreach (var b in blocs)
                {
                    var t = U.Gras(b[0], Coul.Sous, Police.Petit);
                    t.Margin = new Thickness(0, 12, 0, 4);
                    pile.Children.Add(t);
                    var x = U.Texte(b[1].Trim(), Coul.Neutre, Police.Corps);
                    x.LineHeight = 19.5;
                    pile.Children.Add(x);
                }
                cadre.Child = pile;
                sp.Children.Add(cadre);
            }
            if (!string.IsNullOrEmpty(c.Alerte))
            {
                string ca = c.CouleurAlerte ?? Coul.Orange;
                var al = new Border();
                al.Margin = new Thickness(0, 12, 0, 0);
                al.Padding = new Thickness(14, 12, 14, 12);
                al.CornerRadius = new CornerRadius(12);
                al.Background = Coul.PA(ca, 0x1A);
                al.BorderBrush = Coul.PA(ca, 0x55);
                al.BorderThickness = new Thickness(1);
                var ag = U.Grille("Auto", "*");
                var gl = U.Glyphe("E7BA", 14, ca);
                gl.VerticalAlignment = VerticalAlignment.Top;
                gl.Margin = new Thickness(0, 2, 10, 0);
                var at = U.Texte(c.Alerte.Trim(), Coul.Texte, Police.Corps);
                at.LineHeight = 19.5;
                U.Cellule(ag, gl, 0);
                U.Cellule(ag, at, 1);
                al.Child = ag;
                sp.Children.Add(al);
            }
            if (c.Extra != null) sp.Children.Add(c.Extra);

            // Le texte défile si la fenêtre dépasse l'écran ; les boutons restent toujours visibles en bas.
            var defile = new ScrollViewer();
            defile.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            defile.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            defile.Content = sp;

            // Boutons : liens à gauche, choix à droite, le principal en dernier.
            MessageBoxResult resultat = c.SiFerme;
            bool choisi = false;
            var bas = new DockPanel();
            bas.LastChildFill = false;
            bas.Margin = new Thickness(28, 18, 28, 24);
            foreach (var ch in c.Choix.Where(x => x.Lien))
            {
                var ch0 = ch;
                var b = U.Bouton(ch.Texte, delegate { resultat = ch0.R; choisi = true; w.Close(); }, "BoutonLien", ch.Glyphe);
                b.Padding = new Thickness(14, 8, 14, 8);
                DockPanel.SetDock(b, Dock.Left);
                bas.Children.Add(b);
            }
            var droite = U.Pile(Orientation.Horizontal);
            DockPanel.SetDock(droite, Dock.Right);
            Button premierSecondaire = null, principal = null;
            foreach (var ch in c.Choix.Where(x => !x.Lien))
            {
                var ch0 = ch;
                var b = U.Bouton(ch.Texte, delegate { resultat = ch0.R; choisi = true; w.Close(); }, ch.Principal ? "BoutonAccent" : null, ch.Glyphe);
                b.Padding = new Thickness(18, 8, 18, 8);
                if (ch.Principal)
                {
                    principal = b;
                    b.Margin = new Thickness(0);
                    b.FontWeight = FontWeights.SemiBold;
                    string cp = c.CouleurPrincipal ?? ((c.Niveau == "A" || c.Niveau == "C") ? Coul.Niveau(c.Niveau) : null);
                    if (cp != null)
                    {
                        b.Background = Coul.Fixe(cp);
                        b.BorderBrush = Coul.Fixe(cp);
                        b.Foreground = Coul.Fixe(Coul.Encre);
                    }
                    if (!c.Danger && c.Niveau != "C") b.IsDefault = true;
                    if (c.PrincipalCree != null) c.PrincipalCree(b);
                }
                else if (premierSecondaire == null) premierSecondaire = b;
                droite.Children.Add(b);
            }
            bas.Children.Add(droite);
            w.Loaded += delegate
            {
                // Entrée valide le bouton principal, sauf pour un risque fort : le focus va alors sur « Annuler ».
                var focus = (c.Danger || c.Niveau == "C") && premierSecondaire != null ? premierSecondaire : (principal ?? premierSecondaire);
                if (focus != null) focus.Focus();
            };

            var contenu = new Grid();
            U.Lignes(contenu, "*", "Auto");
            U.Rang(contenu, defile, 0);
            U.Rang(contenu, bas, 1);
            w.Content = contenu;
            w.Closed += delegate { if (fin != null) fin(choisi ? resultat : c.SiFerme); };
            return w;
        }

        // ----- Remplace MessageBox.Show : même appel, fenêtre de Tweakium -----
        public static MessageBoxResult Question(string texte, string titre, MessageBoxButton boutons, MessageBoxImage image)
        {
            return Montrer(ContenuQuestion(texte, titre, boutons, image));
        }

        public static ContenuBoite ContenuQuestion(string texte, string titre, MessageBoxButton boutons, MessageBoxImage image)
        {
            var c = new ContenuBoite();
            string t = (titre ?? "").Trim();
            if (t.StartsWith("Tweakium : ", StringComparison.Ordinal)) t = t.Substring(11).Trim();
            else if (t == "Tweakium") t = "";
            string corps = (texte ?? "").Replace("\r\n", "\n").Trim();
            if (t.Length == 0)
            {
                // Le titre est la première phrase du message (« Nettoyer le PC ? »), le reste va dessous.
                int i = corps.IndexOf("\n\n", StringComparison.Ordinal);
                if (i > 0 && i <= 220) { t = corps.Substring(0, i).Trim(); corps = corps.Substring(i + 2).Trim(); }
                else if (corps.Length <= 160 && corps.IndexOf('\n') < 0) { t = corps; corps = ""; }
                else t = "Tweakium";
            }
            if (t.Length > 0) t = char.ToUpper(t[0]) + t.Substring(1);
            c.Titre = t;
            c.Intro = corps;
            switch (image)
            {
                case MessageBoxImage.Warning: c.Glyphe = "E7BA"; c.Couleur = Coul.Orange; c.CouleurPrincipal = Coul.Orange; break;
                case MessageBoxImage.Error: c.Glyphe = "E783"; c.Couleur = Coul.Rouge; c.CouleurPrincipal = Coul.Rouge; c.Danger = true; break;
                case MessageBoxImage.Information: c.Glyphe = "E946"; c.Couleur = Coul.Texte; break;
                default: c.Glyphe = "E897"; c.Couleur = Coul.Texte; break;
            }
            switch (boutons)
            {
                case MessageBoxButton.OK:
                    c.Choix.Add(new Choix("OK", MessageBoxResult.OK) { Principal = true });
                    c.SiFerme = MessageBoxResult.OK;
                    c.CouleurPrincipal = null;
                    c.Danger = false;
                    break;
                case MessageBoxButton.OKCancel:
                    c.Choix.Add(new Choix("Annuler", MessageBoxResult.Cancel));
                    c.Choix.Add(new Choix("OK", MessageBoxResult.OK) { Principal = true });
                    c.SiFerme = MessageBoxResult.Cancel;
                    break;
                case MessageBoxButton.YesNoCancel:
                    c.Choix.Add(new Choix("Tout arrêter", MessageBoxResult.Cancel) { Lien = true });
                    c.Choix.Add(new Choix("Non", MessageBoxResult.No));
                    c.Choix.Add(new Choix("Oui", MessageBoxResult.Yes) { Principal = true });
                    c.SiFerme = MessageBoxResult.Cancel;
                    break;
                default:
                    c.Choix.Add(new Choix("Non", MessageBoxResult.No));
                    c.Choix.Add(new Choix("Oui", MessageBoxResult.Yes) { Principal = true });
                    c.SiFerme = MessageBoxResult.No;
                    break;
            }
            c.Largeur = corps.Length > 600 ? 680 : 560;
            return c;
        }

        // ----- Avant d'allumer un réglage orange, rouge, définitif ou qui ne sert pas sur ce PC -----
        public static ContenuBoite ContenuReglage(Reglage t, bool troisBoutons)
        {
            var c = new ContenuBoite();
            c.Barre = t.EstService ? "Couper un service" : (!string.IsNullOrEmpty(t.Appx) ? (t.LotApplis ? "Supprimer des applis" : "Supprimer une appli") : "Avant d'activer");
            c.Titre = TextesSimples.Nom(t);
            c.Niveau = t.Niveau;
            c.Intro = TextesSimples.Ligne(t);
            if (TextesSimples.Nouveaux(t) && !string.IsNullOrEmpty(t.Pour)) c.Blocs.Add(new[] { "Pour qui", t.Pour });
            string perds = TextesSimples.Nouveaux(t) && !string.IsNullOrEmpty(t.Perds) ? t.Perds : t.Risque;
            if (t.Usages != null && t.Usages.Count > 0) perds = (perds ?? "").Trim() + "\nÀ garder si tu utilises : " + string.Join(", ", t.Usages.ToArray()) + ".";
            c.Blocs.Add(new[] { t.EstService ? "Si tu le coupes" : "Ce que tu perds", string.IsNullOrEmpty(perds) ? "Rien de connu." : perds });
            c.Blocs.Add(new[] { "Revenir en arrière", Infos.Retour(t) });
            var alertes = new List<string>();
            if (t.Protection != null) alertes.Add("Affaiblit la sécurité de Windows : " + t.Protection);
            string inc = t.Incompatible;
            if (inc != null) alertes.Add("Pas pour ce PC : " + inc);
            if (t.Irreversible) alertes.Add("C'est définitif : l'interrupteur ne pourra pas revenir en arrière. Un point de restauration est créé juste avant.");
            if (alertes.Count > 0)
            {
                c.Alerte = string.Join("\n", alertes.ToArray());
                c.CouleurAlerte = t.Niveau == "C" ? Coul.Rouge : Coul.Orange;
            }
            string verbe = t.EstService ? "Couper le service" : (!string.IsNullOrEmpty(t.Appx) ? (t.LotApplis ? "Supprimer les applis" : "Supprimer l'appli") : Verbe(t.NomFr ?? c.Titre));
            if (troisBoutons)
            {
                c.Choix.Add(new Choix("Tout arrêter", MessageBoxResult.Cancel) { Lien = true });
                c.Choix.Add(new Choix("Passer celui-ci", MessageBoxResult.No));
                c.Choix.Add(new Choix(verbe, MessageBoxResult.Yes) { Principal = true });
                c.SiFerme = MessageBoxResult.Cancel;
            }
            else
            {
                c.Choix.Add(new Choix("Annuler", MessageBoxResult.No));
                c.Choix.Add(new Choix(verbe, MessageBoxResult.Yes) { Principal = true });
                c.SiFerme = MessageBoxResult.No;
            }
            c.Largeur = 620;
            return c;
        }
        public static MessageBoxResult Reglage(Reglage t, bool troisBoutons) { return Montrer(ContenuReglage(t, troisBoutons)); }

        // Le bouton reprend le verbe du titre (« Désinstaller OneDrive » -> « Désinstaller »), sinon « Activer ».
        static readonly string[] Verbes = { "Désinstaller", "Supprimer", "Désactiver", "Couper", "Bloquer", "Masquer", "Retirer", "Arrêter", "Vider", "Nettoyer", "Activer", "Installer" };
        static string Verbe(string titre)
        {
            string t = (titre ?? "").Trim();
            int i = t.IndexOf(' ');
            string premier = i > 0 ? t.Substring(0, i) : t;
            return Verbes.FirstOrDefault(v => string.Equals(v, premier, StringComparison.OrdinalIgnoreCase)) ?? "Activer";
        }

        // ----- Avant de lancer un script (Ultimate) -----
        public static ContenuBoite ContenuScript(ScriptU u)
        {
            var c = new ContenuBoite();
            c.Barre = "Lancer un script";
            c.Titre = u.Nom;
            c.Niveau = u.Niveau;
            bool simple = !TextesSimples.Anciens && !string.IsNullOrEmpty(u.Ligne);
            c.Intro = simple ? u.Ligne : u.Description;
            if (simple && !string.IsNullOrEmpty(u.Pour)) c.Blocs.Add(new[] { "Pour qui", u.Pour });
            if (!string.IsNullOrEmpty(u.Options)) c.Blocs.Add(new[] { "Son menu", u.Options });
            c.Blocs.Add(new[] { "Revenir en arrière", !string.IsNullOrEmpty(u.Annulation) ? u.Annulation : "Le script ne propose pas de retour : le point de restauration, créé juste avant, le permet." });
            c.Blocs.Add(new[] { "Comment ça se passe", "Un point de restauration est créé d'abord. Le script tourne sans fenêtre : son texte s'affiche dans le journal du bas, ses questions dans une fenêtre de Tweakium (certains textes restent en anglais)." });
            c.Choix.Add(new Choix("Annuler", MessageBoxResult.No));
            c.Choix.Add(new Choix("Lancer", MessageBoxResult.Yes) { Principal = true });
            c.SiFerme = MessageBoxResult.No;
            c.Largeur = 620;
            return c;
        }
    }
}
