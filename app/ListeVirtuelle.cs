// Tweakium : listes « virtualisées ». Seules les lignes visibles à l'écran existent vraiment : une page de
// 300 réglages s'ouvre aussi vite qu'une page de 10. Chaque ligne est construite la première fois qu'elle
// apparaît, puis gardée (le défilement ne la reconstruit pas).
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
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
                        visuel = U.Texte("(ligne illisible : " + e.Message + ")", Coul.Rouge, 12);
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
    }

    // ----- Éléments simples -----
    // Titre de section (texte en demi-gras, petite icône grise devant).
    public class ElemSection : Element
    {
        public string Texte, Glyphe;
        public ElemSection(string texte, string glyphe) { Texte = texte; Glyphe = glyphe; }
        protected override UIElement Construire()
        {
            var sp = U.Pile(Orientation.Horizontal);
            sp.Margin = new Thickness(2, 24, 0, 10);
            if (!string.IsNullOrEmpty(Glyphe)) { var g = U.Glyphe(Glyphe, 14, Coul.Discret); g.Margin = new Thickness(0, 0, 10, 0); sp.Children.Add(g); }
            var t = U.Titre(Texte, 18);   // échelle : page 30, section 18, corps 13,5-15
            t.VerticalAlignment = VerticalAlignment.Center;
            sp.Children.Add(t);
            return sp;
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
            var tb = U.Texte(texte, Coul.Sous, 12.5);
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
