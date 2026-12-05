// Tweakium : les étapes d'une page s'enchaînent (Réinstallation, Après réinstallation).
// Quand une étape réussit (téléchargement lancé, sauvegarde finie, ISO prêt, clé créée…), la page descend en douceur
// jusqu'à l'étape suivante pas encore faite, et sa carte s'allume un instant de la couleur de l'étape.
// Rien ne bouge quand l'étape a échoué ou fini avec des erreurs (tu dois voir ce qui n'a pas marché), quand tu es déjà
// plus bas, ou quand tu lis plus haut. Page cachée ou fenêtre réduite : ça se fait quand tu y reviens.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Tweakium
{
    public class Enchainement
    {
        // Captures : tout est ralenti d'autant (les images sont prises pendant le mouvement).
        public static double Ralenti = 1;

        readonly Page page;
        readonly SortedDictionary<int, Border> cartes = new SortedDictionary<int, Border>();
        readonly Dictionary<int, string> couleurs = new Dictionary<int, string>();
        readonly Dictionary<string, int> apresFin = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, int> apresDebut = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, Operation> debutsVus = new Dictionary<string, Operation>(StringComparer.OrdinalIgnoreCase);
        readonly HashSet<int> faites = new HashSet<int>();
        int attente, attenteDepuis;     // étape à montrer quand la page reviendra à l'écran (0 = rien)
        Action arreterDefilement, eteindre;

        public Enchainement(Page p)
        {
            page = p;
            Progression.Terminee += QuandTerminee;
            Progression.Change += QuandChange;
            if (U.Fenetre != null) U.Fenetre.StateChanged += delegate { if (U.Fenetre.WindowState != WindowState.Minimized) Reprendre(); };
        }

        public void Etape(int numero, Border carte, string couleur)
        {
            if (carte == null) return;
            cartes[numero] = carte;
            couleurs[numero] = couleur;
        }

        // L'étape est faite quand l'opération de cette clé (titre du script, « iso »…) se termine sans erreur.
        public void ApresFin(string cle, int numero) { if (!string.IsNullOrEmpty(cle)) apresFin[cle] = numero; }

        // L'étape est faite dès que son opération avance pour de bon (des octets arrivent) : le téléchargement de l'ISO
        // continue pendant que tu fais l'étape suivante. Sa fin ne fait plus bouger la page.
        public void ApresDebut(string cle, int numero) { if (!string.IsNullOrEmpty(cle)) apresDebut[cle] = numero; }

        bool Exemples { get { return Progression.Exemple || Captures.Dossier != null; } }

        void QuandTerminee(Operation o)
        {
            if (o == null || o.Cle == null || Exemples) return;
            int n;
            if (apresDebut.TryGetValue(o.Cle, out n)) { if (o.Etat == 1) faites.Add(n); return; }
            if (o.Etat == 1 && apresFin.TryGetValue(o.Cle, out n)) Faite(n);
        }

        void QuandChange()
        {
            if (apresDebut.Count == 0 || Exemples) return;
            foreach (var kv in apresDebut)
            {
                var o = Progression.De(kv.Key);
                if (o == null || o.Finie || !(o.Fait > 0 || o.Pourcent > 0)) continue;
                Operation vue;
                if (debutsVus.TryGetValue(kv.Key, out vue) && ReferenceEquals(vue, o)) continue;
                debutsVus[kv.Key] = o;
                Faite(kv.Value);
            }
        }

        // L'étape « numero » vient de réussir : la page descend jusqu'à la suivante qui n'est pas encore faite.
        public void Faite(int numero)
        {
            faites.Add(numero);
            int suivante = cartes.Keys.FirstOrDefault(k => k > numero && !faites.Contains(k));
            if (suivante == 0) return;
            if (!Visible) { attente = suivante; attenteDepuis = numero; return; }
            attente = 0;
            U.Plus_tard(delegate { Aller(suivante, numero); });
        }

        // En revenant sur la page (ou en rouvrant la fenêtre) : l'étape suivante notée pendant ton absence.
        public void Reprendre()
        {
            if (attente == 0 || !Visible) return;
            int n = attente, depuis = attenteDepuis;
            attente = 0;
            U.Plus_tard(delegate { Aller(n, depuis); });
        }

        bool Visible
        {
            get
            {
                if (page.Grille == null || page.Grille.Visibility != Visibility.Visible || !page.Grille.IsVisible) return false;
                return U.Fenetre == null || U.Fenetre.WindowState != WindowState.Minimized;
            }
        }

        double Haut(int numero)
        {
            Border c;
            if (page.Liste == null || !cartes.TryGetValue(numero, out c) || !c.IsVisible) return -1;
            try { return c.TranslatePoint(new Point(0, 0), page.Liste).Y; } catch { return -1; }
        }

        void Aller(int numero, int depuis)
        {
            var sv = page.Defile;
            if (sv == null || !Visible) return;
            double haut = Haut(numero);
            if (haut < 0) return;
            double cible = Math.Max(0, Math.Min(haut - 10, sv.ScrollableHeight));
            // Déjà plus bas que l'étape suivante : tu es passé à autre chose.
            if (sv.VerticalOffset > cible + 40) return;
            // Tu lis plus haut que l'étape qui vient de finir : on ne t'emmène pas ailleurs.
            double hautDepuis = Haut(depuis);
            if (hautDepuis >= 0 && sv.VerticalOffset + sv.ViewportHeight < hautDepuis + 40) return;
            string couleur;
            couleurs.TryGetValue(numero, out couleur);
            Allumer(cartes[numero], couleur);
            Defiler(sv, cible);
        }

        // Défilement doux (lent au départ et à l'arrivée) ; la molette, un clic ou le clavier reprennent la main tout de suite.
        void Defiler(ScrollViewer sv, double cible)
        {
            if (arreterDefilement != null) arreterDefilement();
            double depart = sv.VerticalOffset, distance = cible - depart;
            if (Math.Abs(distance) < 1) return;
            if (!SystemParameters.ClientAreaAnimation) { sv.ScrollToVerticalOffset(cible); return; }
            double duree = Math.Min(900, Math.Max(420, 300 + Math.Abs(distance) * 0.3)) * Ralenti;
            double bas = Math.Min(depart, cible) - 4, haut = Math.Max(depart, cible) + 4;
            var horloge = Stopwatch.StartNew();
            EventHandler image = null;
            MouseWheelEventHandler molette = null;
            MouseButtonEventHandler clic = null;
            KeyEventHandler touche = null;
            Action arreter = null;
            arreter = delegate
            {
                CompositionTarget.Rendering -= image;
                sv.RemoveHandler(UIElement.MouseWheelEvent, molette);
                sv.PreviewMouseLeftButtonDown -= clic;
                sv.PreviewKeyDown -= touche;
                if (ReferenceEquals(arreterDefilement, arreter)) arreterDefilement = null;
            };
            image = delegate
            {
                // Le défilement a été emmené ailleurs (ascenseur, liste qui a grandi) : on s'arrête là.
                if (sv.VerticalOffset < bas || sv.VerticalOffset > haut) { arreter(); return; }
                double t = Math.Min(1, horloge.Elapsed.TotalMilliseconds / duree);
                double e = t < 0.5 ? 4 * t * t * t : 1 - Math.Pow(-2 * t + 2, 3) / 2;
                sv.ScrollToVerticalOffset(Math.Max(0, Math.Min(depart + distance * e, sv.ScrollableHeight)));
                if (t >= 1) arreter();
            };
            // Même la molette donnée par les marges (DefilementMarges), déjà prise par la page.
            molette = delegate { arreter(); };
            clic = delegate { arreter(); };
            touche = delegate { arreter(); };
            arreterDefilement = arreter;
            sv.AddHandler(UIElement.MouseWheelEvent, molette, true);
            sv.PreviewMouseLeftButtonDown += clic;
            sv.PreviewKeyDown += touche;
            CompositionTarget.Rendering += image;
        }

        // La carte s'allume : bord de la couleur de l'étape et fond légèrement teinté, puis tout revient doucement.
        // Le bord passe à 2 px et le rembourrage perd 1 px : rien ne bouge dans la carte.
        void Allumer(Border carte, string couleur)
        {
            if (eteindre != null) eteindre();
            if (carte == null || string.IsNullOrEmpty(couleur)) return;
            Color teinte = Coul.C(couleur), fond = Coul.T(Coul.Carte), bord = Coul.T(Coul.Bord);
            Color fondTeinte = Melange(fond, teinte, Apparence.Clair ? 0.16 : 0.10);
            var epaisseur = carte.BorderThickness;
            var rembourrage = carte.Padding;
            var pBord = new SolidColorBrush(bord);
            var pFond = new SolidColorBrush(fond);
            carte.BorderBrush = pBord;
            carte.Background = pFond;
            carte.BorderThickness = new Thickness(2);
            carte.Padding = new Thickness(Math.Max(0, rembourrage.Left + epaisseur.Left - 2), Math.Max(0, rembourrage.Top + epaisseur.Top - 2),
                                          Math.Max(0, rembourrage.Right + epaisseur.Right - 2), Math.Max(0, rembourrage.Bottom + epaisseur.Bottom - 2));
            bool fini = false;
            Action remettre = null;
            remettre = delegate
            {
                if (fini) return;
                fini = true;
                pBord.BeginAnimation(SolidColorBrush.ColorProperty, null);
                pFond.BeginAnimation(SolidColorBrush.ColorProperty, null);
                carte.BorderBrush = Coul.P(Coul.Bord);
                carte.Background = Coul.P(Coul.Carte);
                carte.BorderThickness = epaisseur;
                carte.Padding = rembourrage;
                if (ReferenceEquals(eteindre, remettre)) eteindre = null;
            };
            eteindre = remettre;
            double r = Ralenti;
            if (!SystemParameters.ClientAreaAnimation)
            {
                pBord.Color = teinte;
                pFond.Color = fondTeinte;
                var m = new System.Windows.Threading.DispatcherTimer();
                m.Interval = TimeSpan.FromMilliseconds(1600 * r);
                m.Tick += delegate { m.Stop(); remettre(); };
                m.Start();
                return;
            }
            // Monte vite (0,3 s), reste allumée pendant l'arrivée, puis s'éteint lentement (fin à 2,6 s).
            var aBord = Couleurs(bord, teinte, r);
            aBord.Completed += delegate { remettre(); };
            pBord.BeginAnimation(SolidColorBrush.ColorProperty, aBord);
            pFond.BeginAnimation(SolidColorBrush.ColorProperty, Couleurs(fond, fondTeinte, r));
        }

        static ColorAnimationUsingKeyFrames Couleurs(Color repos, Color allume, double r)
        {
            var a = new ColorAnimationUsingKeyFrames();
            a.KeyFrames.Add(new LinearColorKeyFrame(repos, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            a.KeyFrames.Add(new EasingColorKeyFrame(allume, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(300 * r)), new CubicEase { EasingMode = EasingMode.EaseOut }));
            a.KeyFrames.Add(new LinearColorKeyFrame(allume, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1400 * r))));
            a.KeyFrames.Add(new EasingColorKeyFrame(repos, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(2600 * r)), new CubicEase { EasingMode = EasingMode.EaseInOut }));
            return a;
        }

        static Color Melange(Color a, Color b, double t)
        {
            return Color.FromRgb((byte)Math.Round(a.R + (b.R - a.R) * t), (byte)Math.Round(a.G + (b.G - a.G) * t), (byte)Math.Round(a.B + (b.B - a.B) * t));
        }
    }
}
