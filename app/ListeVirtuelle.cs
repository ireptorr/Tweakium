// Tweakium : listes « virtualisées ». Seules les lignes visibles à l'écran existent vraiment : une page de
// 300 réglages s'ouvre aussi vite qu'une page de 10. Chaque ligne est construite la première fois qu'elle
// apparaît, puis gardée (le défilement ne la reconstruit pas).
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Tweakium
{
    // Une ligne de liste : sait construire son visuel et le mettre à jour.
    public abstract class Element
    {
        UIElement visuel;
        public bool Construit { get { return visuel != null; } }
        public UIElement Visuel
        {
            get
            {
                if (visuel == null)
                {
                    try { visuel = Construire(); }
                    catch (Exception e)
                    {
                        Programme.Trace("Ligne non construite : " + e);
                        visuel = U.Texte("(ligne illisible : " + e.Message + ")", Coul.Rouge, Police.Petit);
                    }
                    try { Actualiser(); } catch { }
                }
                return visuel;
            }
        }
        protected abstract UIElement Construire();
        // Met le visuel à jour (état, case cochée…). Ne fait rien tant que la ligne n'a jamais été affichée.
        public virtual void Actualiser() { }
        public void ActualiserSiConstruit() { if (visuel != null) { try { Actualiser(); } catch (Exception e) { Programme.Trace("Actualiser : " + e.Message); } } }
    }

    // Conteneur d'une ligne dans la liste : affiche le visuel (gardé) de l'élément qu'on lui donne.
    public class HoteElement : Decorator
    {
        public HoteElement()
        {
            DataContextChanged += delegate { Changer(); };
        }
        void Changer()
        {
            var e = DataContext as Element;
            UIElement v = e == null ? null : e.Visuel;
            if (ReferenceEquals(Child, v)) return;
            if (v != null)
            {
                // Le visuel était peut-être encore dans un autre conteneur recyclé : on l'en retire.
                var parent = VisualTreeHelper.GetParent(v) as Decorator;
                if (parent != null && !ReferenceEquals(parent, this)) parent.Child = null;
            }
            Child = v;
        }
    }

    // Collection qui peut être remplacée d'un coup (un seul signal) ou modifiée finement (pack déplié).
    public class ListeObservable : ObservableCollection<Element>
    {
        public void Remplacer(IList<Element> nouvelle)
        {
            // Petit changement (pack qui s'ouvre ou se ferme) : on insère / retire seulement ce qui change,
            // la liste ne bouge pas. Gros changement (recherche, filtre) : tout est remplacé d'un coup.
            int n = Items.Count, m = nouvelle.Count;
            int debut = 0;
            while (debut < n && debut < m && ReferenceEquals(Items[debut], nouvelle[debut])) debut++;
            int fin = 0;
            while (fin < n - debut && fin < m - debut && ReferenceEquals(Items[n - 1 - fin], nouvelle[m - 1 - fin])) fin++;
            int retires = n - debut - fin, ajoutes = m - debut - fin;
            if (retires == 0 && ajoutes == 0) return;
            if (retires + ajoutes <= 60)
            {
                for (int i = 0; i < retires; i++) RemoveAt(debut);
                for (int i = 0; i < ajoutes; i++) Insert(debut + i, nouvelle[debut + i]);
                return;
            }
            Items.Clear();
            foreach (var e in nouvelle) Items.Add(e);
            OnPropertyChanged(new PropertyChangedEventArgs("Count"));
            OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        }
    }

    public static class ListeVirtuelle
    {
        // ItemsControl virtualisé, défilement au pixel, avec sa propre barre de défilement.
        public static ItemsControl Creer(ListeObservable source)
        {
            var ic = new ItemsControl();
            var fabrique = new FrameworkElementFactory(typeof(HoteElement));
            var modele = new DataTemplate();
            modele.VisualTree = fabrique;
            ic.ItemTemplate = modele;
            var panneau = new FrameworkElementFactory(typeof(VirtualizingStackPanel));
            ic.ItemsPanel = new ItemsPanelTemplate(panneau);
            var defile = new FrameworkElementFactory(typeof(ScrollViewer));
            defile.SetValue(ScrollViewer.CanContentScrollProperty, true);
            defile.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled);
            defile.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto);
            defile.SetValue(UIElement.FocusableProperty, false);
            var presentateur = new FrameworkElementFactory(typeof(ItemsPresenter));
            presentateur.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 10, 0));
            defile.AppendChild(presentateur);
            var gabarit = new ControlTemplate(typeof(ItemsControl));
            gabarit.VisualTree = defile;
            ic.Template = gabarit;
            VirtualizingPanel.SetIsVirtualizing(ic, true);
            VirtualizingPanel.SetVirtualizationMode(ic, VirtualizationMode.Recycling);
            VirtualizingPanel.SetScrollUnit(ic, ScrollUnit.Pixel);
            VirtualizingPanel.SetCacheLengthUnit(ic, VirtualizationCacheLengthUnit.Page);
            VirtualizingPanel.SetCacheLength(ic, new VirtualizationCacheLength(1, 1));
            ScrollViewer.SetCanContentScroll(ic, true);
            ic.Focusable = false;
            ic.ItemsSource = source;
            return ic;
        }

        public static ScrollViewer Defilement(ItemsControl ic)
        {
            if (ic == null || VisualTreeHelper.GetChildrenCount(ic) == 0) return null;
            return VisualTreeHelper.GetChild(ic, 0) as ScrollViewer;
        }

        // Fait venir la ligne n° index en haut de la liste (elle n'existe pas encore si elle est loin : la liste est virtualisée).
        public static void AllerA(ItemsControl ic, int index)
        {
            if (ic == null || index < 0 || index >= ic.Items.Count) return;
            ic.UpdateLayout();
            var sv = Defilement(ic);
            var panneau = Trouver<VirtualizingStackPanel>(ic);
            if (sv == null || panneau == null) return;
            panneau.BringIndexIntoViewPublic(index);
            ic.UpdateLayout();
            var c = ic.ItemContainerGenerator.ContainerFromIndex(index) as FrameworkElement;
            if (c == null) return;
            double y = c.TransformToAncestor(sv).Transform(new Point(0, 0)).Y;
            sv.ScrollToVerticalOffset(Math.Max(0, sv.VerticalOffset + y - 4));
        }

        static T Trouver<T>(DependencyObject d) where T : DependencyObject
        {
            if (d == null) return null;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++)
            {
                var e = VisualTreeHelper.GetChild(d, i);
                var t = e as T ?? Trouver<T>(e);
                if (t != null) return t;
            }
            return null;
        }
    }

    // ----- Sections repliables -----
    // Sections repliées ou ouvertes exprès, par page : « Page|Section ». Retenues d'un lancement à l'autre (fenetre.txt).
    // Les grandes pages de réglages ont leurs catégories fermées d'office : celles qu'on ouvre sont retenues (« +Page|Section »).
    public static class Repli
    {
        static readonly HashSet<string> repliees = new HashSet<string>(StringComparer.Ordinal);
        static readonly HashSet<string> ouvertes = new HashSet<string>(StringComparer.Ordinal);
        public static string Cle(string page, string section) { return ((page ?? "") + "|" + (section ?? "")).Replace(";", ",").Trim(); }
        public static bool Est(string cle) { return Est(cle, false); }
        // fermeeDOffice : section fermée tant qu'on ne l'a pas ouverte.
        public static bool Est(string cle, bool fermeeDOffice)
        {
            if (cle == null) return false;
            if (repliees.Contains(cle)) return true;
            if (ouvertes.Contains(cle)) return false;
            return fermeeDOffice;
        }
        public static void Mettre(string cle, bool replie)
        {
            if (cle == null) return;
            repliees.Remove(cle); ouvertes.Remove(cle);
            if (replie) repliees.Add(cle); else ouvertes.Add(cle);
        }
        // Revient à l'état d'office (fermée sur les grandes pages, ouverte ailleurs).
        public static void Oublier(string cle) { if (cle == null) return; repliees.Remove(cle); ouvertes.Remove(cle); }
        public static string Texte() { return string.Join(";", Copie().OrderBy(x => x, StringComparer.Ordinal).ToArray()); }
        public static void Lire(string texte) { Remettre(string.IsNullOrEmpty(texte) ? new string[0] : texte.Split(';')); }
        // Captures d'écran : chaque page dans son état d'office pendant les captures, puis l'état d'avant.
        public static List<string> Copie() { return repliees.Concat(ouvertes.Select(x => "+" + x)).ToList(); }
        public static void Remettre(IEnumerable<string> l)
        {
            repliees.Clear(); ouvertes.Clear();
            foreach (string brut in l)
            {
                string n = (brut ?? "").Trim();
                if (n.StartsWith("+")) { n = n.Substring(1).Trim(); if (n.Length > 0) ouvertes.Add(n); }
                else if (n.Length > 0) repliees.Add(n);
            }
        }
        public static void ParDefaut() { repliees.Clear(); ouvertes.Clear(); }

        // Un bouton « texte + icône » (U.Bouton) dont on change le texte et l'icône.
        public static void Libelle(Button b, string texte, string glyphe)
        {
            var sp = b.Content as StackPanel;
            if (sp == null || sp.Children.Count < 2) { b.Content = L.T(texte); return; }
            var g = sp.Children[0] as TextBlock;
            var t = sp.Children[1] as TextBlock;
            if (g != null) g.Text = U.Chr(glyphe);
            if (t != null) t.Text = L.T(texte);
            AutomationProperties.SetName(b, L.T(texte));
        }

        public static bool Dans(DependencyObject d, DependencyObject parent)
        {
            if (parent == null) return false;
            while (d != null)
            {
                if (ReferenceEquals(d, parent)) return true;
                d = d is Visual || d is System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d);
            }
            return false;
        }
    }

    // Titre de section qu'on replie d'un clic : chevron devant, toute la ligne est cliquable.
    // Figé (pendant une recherche) : tout reste déplié et le chevron est caché.
    public class TitreRepliable : Border
    {
        readonly string cle, nom;
        readonly Action apres;
        readonly Button chevron;
        bool fige;

        public TitreRepliable(string cle, string nom, UIElement contenu, Action apres)
        {
            this.cle = cle; this.nom = nom; this.apres = apres;
            Background = Brushes.Transparent;
            CornerRadius = new CornerRadius(8);
            Padding = new Thickness(0, 4, 10, 4);
            var g = U.Grille("Auto", "*");
            chevron = U.BoutonIcone("E70D", nom, Basculer);
            chevron.Margin = new Thickness(0, 0, 6, 0);
            chevron.VerticalAlignment = VerticalAlignment.Center;
            var fe = contenu as FrameworkElement;
            if (fe != null) fe.VerticalAlignment = VerticalAlignment.Center;
            U.Cellule(g, chevron, 0); U.Cellule(g, contenu, 1);
            Child = g;
            MouseEnter += delegate { if (!fige) Background = Coul.PA(Coul.Texte, 0x0D); };
            MouseLeave += delegate { Background = Brushes.Transparent; };
            MouseLeftButtonUp += delegate (object s, MouseButtonEventArgs e)
            {
                if (fige || Repli.Dans(e.OriginalSource as DependencyObject, chevron)) return;
                Basculer();
            };
            Maj();
        }

        public bool Replie { get { return !fige && Repli.Est(cle); } }
        public bool Fige
        {
            get { return fige; }
            set { if (fige == value) return; fige = value; if (fige) Background = Brushes.Transparent; Maj(); }
        }

        public void Basculer()
        {
            if (fige) return;
            Repli.Mettre(cle, !Repli.Est(cle));
            Maj();
            if (apres != null) apres();
        }

        public void Maj()
        {
            bool r = Replie;
            chevron.Content = U.Chr(r ? "E76C" : "E70D");
            string info = L.T((r ? "Déplier : " : "Replier : ") + nom);
            chevron.ToolTip = info;
            AutomationProperties.SetName(chevron, info);
            chevron.Visibility = fige ? Visibility.Hidden : Visibility.Visible;
            Cursor = fige ? null : Cursors.Hand;
        }
    }

    // ----- Blocs : les lignes d'une catégorie collées sous son titre (une seule carte) -----
    // Le titre s'arrondit en haut seulement quand il est ouvert ; la dernière ligne ferme le bloc.
    public interface ITeteBloc
    {
        bool Joignable { get; }
        Brush Bord { get; }               // couleur du contour, reprise par les lignes du bloc
        void Joindre(bool joint);
    }
    public interface ILigneBloc
    {
        void Placer(bool joint, bool derniere, Brush bord);
    }

    // ----- Éléments simples -----
    // Titre de section (texte en demi-gras, petite icône grise devant). Avec une Cle : la section se replie.
    public class ElemSection : Element
    {
        public string Texte, Glyphe;
        public string Cle, Nom;            // Cle (Repli.Cle) : section repliable ; Nom : son nom sans le compte
        public Action QuandBascule;        // la page refait sa liste
        public bool Fige;                  // recherche en cours : tout est déplié
        TextBlock titre;
        TitreRepliable repliable;
        public ElemSection(string texte, string glyphe) { Texte = texte; Glyphe = glyphe; }
        public bool Replie { get { return Cle != null && !Fige && Repli.Est(Cle); } }
        protected override UIElement Construire()
        {
            var sp = U.Pile(Orientation.Horizontal);
            sp.Margin = new Thickness(2, 24, 0, 10);
            if (!string.IsNullOrEmpty(Glyphe)) { var g = U.Glyphe(Glyphe, 14, Coul.Discret); g.Margin = new Thickness(0, 0, 10, 0); sp.Children.Add(g); }
            titre = U.Titre(Texte, Police.Section);   // échelle : page 30, section 18, corps 13,5-15
            titre.VerticalAlignment = VerticalAlignment.Center;
            sp.Children.Add(titre);
            if (Cle == null) return sp;
            sp.Margin = new Thickness(0);
            repliable = new TitreRepliable(Cle, Nom ?? Texte, sp, QuandBascule);
            repliable.Margin = new Thickness(0, 14, 0, 4);
            return repliable;
        }
        public override void Actualiser()
        {
            if (titre != null) { string tx = L.T(Texte); if (titre.Text != tx) titre.Text = tx; }
            if (repliable != null) { repliable.Fige = Fige; repliable.Maj(); }
        }
    }

    // Bandeau d'aide en haut des pages.
    public class ElemAide : Element
    {
        public string Texte;
        public ElemAide(string texte) { Texte = texte; }
        protected override UIElement Construire() { return Aide(Texte); }
        public static Border Aide(string texte)
        {
            var c = U.Carte(new Thickness(0, 0, 0, 12), new Thickness(16, 12, 16, 12));
            c.BorderThickness = new Thickness(0);
            var g = U.Grille("Auto", "*");
            var gl = U.Glyphe("E946", 15, Coul.Discret);
            gl.Margin = new Thickness(0, 1, 12, 0);
            gl.VerticalAlignment = VerticalAlignment.Top;
            var tb = U.Texte(texte, Coul.Sous, Police.Petit);
            tb.LineHeight = 19;
            U.Cellule(g, gl, 0); U.Cellule(g, tb, 1);
            c.Child = g;
            return c;
        }
    }

    // N'importe quel visuel déjà fait.
    public class ElemVisuel : Element
    {
        readonly Func<UIElement> fabrique;
        public ElemVisuel(Func<UIElement> f) { fabrique = f; }
        protected override UIElement Construire() { return fabrique(); }
    }
}
