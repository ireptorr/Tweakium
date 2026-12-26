// Tweakium : page « Espace disque » (catégorie Système) : ce qui prend de la place, à la façon de WizTree.
// En haut les disques du PC ; à gauche l'arbre des dossiers, du plus gros au plus petit (ou les plus gros fichiers, les extensions,
// une recherche) ; à droite la carte en blocs (CarteBlocs.cs), colorée par type de fichier ; en dessous, ce qu'est l'élément choisi.
// Lecture seule : rien n'est supprimé sans un choix et une question, et ce dont Windows a besoin est refusé (EspaceRegles.cs).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Tweakium
{
    public class PageEspaceDisque : Page
    {
        const int MaxLignes = 500;
        enum Vue { Dossier, Fichiers, Extensions, Recherche }

        List<DisquePC> disques = new List<DisquePC>();
        DisquePC disque;                    // celui qui est montré
        ArbreDisque arbre;
        SuiviAnalyse suivi;
        int dossier = -1, choisi = -1, typeVoulu = -1, versionListe;
        int extChoisie = -1, extOuverte = -1;       // vue Extensions : celle qui est choisie, celle dont on voit les fichiers
        bool enAnalyse, supprime, disquesLus, sansBarres;
        string echec;
        Vue vue = Vue.Dossier;

        // L'arbre : les dossiers dépliés, ceux que la carte a dépliés pour montrer un bloc (refermés au bloc suivant), et les lignes
        // déjà faites (gardées quand un dossier se déplie : la liste ne bouge pas).
        readonly HashSet<int> deplies = new HashSet<int>(), deroules = new HashSet<int>();
        readonly Dictionary<int, Element> rangees = new Dictionary<int, Element>();

        readonly ListeObservable lignes = new ListeObservable();
        Grid corps, contenu, colonneListe, colonneCarte;
        WrapPanel rangDisques, legende;
        StackPanel chemin;
        TextBlock titreListe, tEtat, tSousEtat, fNom, fChemin, fTexte, fTaille, fDate;
        Border carteEtat, fiche, fIcone, fCadenas;
        Button boutonArreter, boutonRelire, boutonOuvrir, boutonSupprimer, fLien;
        BarreProgression barre;
        CarteBlocs carte;
        RadioButton puceDossiers, puceFichiers, puceExtensions;
        DispatcherTimer minuteur;
        Action actionLien;

        public PageEspaceDisque()
        {
            Cle = EspaceDisque.Cle; Titre = "Espace disque"; Glyphe = EspaceDisque.Glyphe;
            SousTitre = "Ce qui prend de la place sur tes disques. Plus un bloc est grand, plus il en prend.";
            AvecRecherche = true;
        }

        public bool EnAnalyse { get { return enAnalyse; } }

        // ===================== Construction =====================
        protected override void Remplir()
        {
            Grille.Children.Remove(Defile);
            Defile = null;
            corps = new Grid();
            U.Lignes(corps, "Auto", "Auto", "Auto", "*", "Auto");

            rangDisques = new WrapPanel();
            rangDisques.Margin = new Thickness(0, 0, 0, 4);
            U.Rang(corps, rangDisques, 0);
            U.Rang(corps, CarteEtat(), 1);

            // « Dossiers », « Plus gros fichiers » ou « Extensions » à gauche, la recherche à droite (elle cherche dans tout le disque).
            var outils = Grille.Children.OfType<DockPanel>().FirstOrDefault(x => x.Children.Contains(Recherche));
            if (outils != null)
            {
                Grille.Children.Remove(outils);
                outils.Children.Clear();
                Recherche.Tag = L.T("Chercher dans ce disque…  (Ctrl+F)");
                DockPanel.SetDock(Recherche, Dock.Right);
                outils.Children.Add(Recherche);
                boutonRelire = U.BoutonIcone("E72C", "Analyser à nouveau", delegate { Analyser(disque); });
                boutonRelire.VerticalAlignment = VerticalAlignment.Center;
                boutonRelire.Margin = new Thickness(0, 0, 6, 0);
                DockPanel.SetDock(boutonRelire, Dock.Right);
                outils.Children.Add(boutonRelire);
                var puces = U.Pile(Orientation.Horizontal);
                puces.VerticalAlignment = VerticalAlignment.Center;
                puceDossiers = Puce("Dossiers", "VueEspace", delegate { typeVoulu = -1; ChoisirVue(Vue.Dossier); });
                puceFichiers = Puce("Plus gros fichiers", "VueEspace", delegate { ChoisirVue(Vue.Fichiers); });
                puceDossiers.IsChecked = true;
                puces.Children.Add(puceDossiers);
                puces.Children.Add(puceFichiers);
                puceExtensions = Puce("Extensions", "VueEspace", delegate { ChoisirVue(Vue.Extensions); });
                puces.Children.Add(puceExtensions);
                outils.Children.Add(puces);
                U.Rang(corps, outils, 2);
            }

            contenu = new Grid();
            U.Rang(contenu, ColonneListe(), 0);
            U.Rang(contenu, ColonneCarte(), 0);
            contenu.SizeChanged += delegate { Disposer(); };
            U.Rang(corps, contenu, 3);
            U.Rang(corps, Fiche(), 4);
            U.Rang(Grille, corps, 2);

            boutonOuvrir = U.Bouton("Ouvrir l'emplacement", delegate { OuvrirEmplacement(choisi); }, null, "E838");
            AjouterBouton(boutonOuvrir);
            boutonSupprimer = U.Bouton("Envoyer à la Corbeille", delegate { Supprimer(choisi); }, "BoutonDanger", "E74D");
            ToolTipService.SetShowOnDisabled(boutonSupprimer, true);
            AjouterBouton(boutonSupprimer);

            corps.PreviewKeyDown += Touche;
            minuteur = new DispatcherTimer(DispatcherPriority.Background);
            minuteur.Interval = TimeSpan.FromMilliseconds(100);
            minuteur.Tick += delegate { U.Proteger(Avancer); };
            // Tweakium caché près de l'horloge : la mémoire de l'analyse est rendue ; elle est refaite si on revient sur la page.
            if (U.Fenetre != null) U.Fenetre.IsVisibleChanged += delegate
            {
                if (!U.Fenetre.IsVisible) Oublier();
                else if (Grille.Visibility == Visibility.Visible) Affichee();
            };
            Disposer();
            MajTout();
        }

        static RadioButton Puce(string texte, string groupe, Action clic)
        {
            var r = new RadioButton();
            var st = U.Style("Puce");
            if (st != null) r.Style = st;
            r.GroupName = groupe;
            r.Content = L.T(texte);
            AutomationProperties.SetName(r, L.T(texte));
            r.Click += delegate { U.Proteger(clic); };
            return r;
        }

        // Pendant l'analyse : quel disque, combien d'éléments lus, l'avancée, et « Arrêter ». Après un échec : pourquoi.
        UIElement CarteEtat()
        {
            carteEtat = new Border();
            carteEtat.CornerRadius = new CornerRadius(12);
            carteEtat.Padding = new Thickness(18, 12, 12, 12);
            carteEtat.Margin = new Thickness(0, 0, 0, 12);
            carteEtat.Background = Coul.PA(Couleur, 0x14);
            carteEtat.BorderBrush = Coul.PA(Couleur, 0x59);
            carteEtat.BorderThickness = new Thickness(1);
            var g = U.Grille("*", "Auto");
            U.Lignes(g, "Auto", "Auto");
            var txt = new StackPanel();
            txt.VerticalAlignment = VerticalAlignment.Center;
            tEtat = U.Gras("", Coul.Texte, Police.Nom);
            tSousEtat = U.Texte("", Coul.Neutre, Police.Petit, new Thickness(0, 2, 0, 0));
            txt.Children.Add(tEtat);
            txt.Children.Add(tSousEtat);
            boutonArreter = U.Bouton("Arrêter", delegate { if (suivi != null) suivi.Arreter = true; }, null, "E711");
            boutonArreter.VerticalAlignment = VerticalAlignment.Center;
            U.Cellule(g, txt, 0);
            U.Cellule(g, boutonArreter, 1);
            barre = new BarreProgression(4, 2);
            barre.Margin = new Thickness(0, 10, 6, 0);
            barre.Poser(-1, Couleur, null);
            Grid.SetRow(barre, 1); Grid.SetColumnSpan(barre, 2);
            g.Children.Add(barre);
            carteEtat.Child = g;
            carteEtat.Visibility = Visibility.Collapsed;
            return carteEtat;
        }

        UIElement ColonneListe()
        {
            colonneListe = new Grid();
            U.Lignes(colonneListe, "Auto", "*");
            // Au-dessus de la liste : le chemin du dossier ouvert (chaque morceau se clique), ou ce que montre la liste.
            var haut = new Grid();
            haut.Height = 34;
            haut.ClipToBounds = true;
            chemin = U.Pile(Orientation.Horizontal);
            chemin.VerticalAlignment = VerticalAlignment.Center;
            titreListe = U.Gras("", Coul.Texte, Police.Nom);
            titreListe.VerticalAlignment = VerticalAlignment.Center;
            titreListe.TextWrapping = TextWrapping.NoWrap;
            titreListe.TextTrimming = TextTrimming.CharacterEllipsis;
            titreListe.Margin = new Thickness(10, 0, 0, 0);
            haut.Children.Add(chemin);
            haut.Children.Add(titreListe);
            U.Rang(colonneListe, haut, 0);
            var cadre = U.Carte(new Thickness(0), new Thickness(6, 6, 0, 6));
            ListeV = ListeVirtuelle.Creer(lignes);
            AutomationProperties.SetName(ListeV, L.T("Contenu, du plus gros au plus petit"));
            cadre.Child = ListeV;
            U.Rang(colonneListe, cadre, 1);
            return colonneListe;
        }

        UIElement ColonneCarte()
        {
            colonneCarte = new Grid();
            U.Lignes(colonneCarte, "*", "Auto");
            var cadre = U.Carte(new Thickness(0), new Thickness(8, 8, 5, 5));
            carte = new CarteBlocs();
            carte.SurChoix = delegate (int i) { Choisir(i, true); };
            carte.SurOuvrir = delegate (int i) { OuvrirDossier(arbre.EstDossier(i) ? i : arbre.Parent(i)); if (!arbre.EstDossier(i)) Choisir(i, true); };
            carte.SurMenu = Menu;
            carte.Bulle = Bulle;
            AutomationProperties.SetName(carte, L.T("Carte du disque : un bloc par fichier. La liste à côté montre la même chose."));
            cadre.Child = carte;
            U.Rang(colonneCarte, cadre, 0);
            legende = new WrapPanel();
            legende.Margin = new Thickness(0, 8, 0, 0);
            U.Rang(colonneCarte, legende, 1);
            return colonneCarte;
        }

        // Sous la liste et la carte : l'élément choisi, ce que c'est, et où aller s'il ne se supprime pas d'ici.
        UIElement Fiche()
        {
            fiche = U.Carte(new Thickness(0, 12, 0, 0), new Thickness(14, 10, 14, 10));
            fiche.MinHeight = 68;       // avec la date sous la taille : la hauteur ne change pas d'un choix à l'autre
            var g = U.Grille("Auto", "*", "Auto", "Auto");
            fIcone = new Border();
            fIcone.VerticalAlignment = VerticalAlignment.Center;
            fIcone.Margin = new Thickness(0, 0, 12, 0);
            var p = new StackPanel();
            p.VerticalAlignment = VerticalAlignment.Center;
            var haut = U.Grille("Auto", "Auto", "*");
            fNom = U.NomBrut("", Coul.Texte, Police.Nom);
            fNom.FontWeight = FontWeights.SemiBold;
            fNom.MaxWidth = 420;
            fCadenas = new Border();
            var cad = U.Glyphe("E72E", 12, Coul.Sous);
            fCadenas.Child = cad;
            fCadenas.Margin = new Thickness(8, 0, 0, 0);
            fCadenas.ToolTip = L.T("Ne se supprime pas d'ici");
            fChemin = U.NomBrut("", Coul.Discret, Police.Petit);
            fChemin.VerticalAlignment = VerticalAlignment.Center;
            fChemin.Margin = new Thickness(12, 1, 0, 0);
            U.Cellule(haut, fNom, 0); U.Cellule(haut, fCadenas, 1); U.Cellule(haut, fChemin, 2);
            fTexte = U.Texte("", Coul.Sous, Police.Corps, new Thickness(0, 2, 0, 0));
            p.Children.Add(haut);
            p.Children.Add(fTexte);
            fLien = U.Bouton("", delegate { if (actionLien != null) actionLien(); }, null, null);
            fLien.VerticalAlignment = VerticalAlignment.Center;
            fLien.Padding = new Thickness(12, 6, 12, 6);
            fLien.Margin = new Thickness(12, 0, 0, 0);
            fTaille = U.Gras("", Coul.Texte, Police.Section);
            fTaille.TextWrapping = TextWrapping.NoWrap;
            fTaille.HorizontalAlignment = HorizontalAlignment.Right;
            fDate = U.Texte("", Coul.Sous, Police.Petit);
            fDate.TextWrapping = TextWrapping.NoWrap;
            fDate.HorizontalAlignment = HorizontalAlignment.Right;
            var droite = new StackPanel();
            droite.VerticalAlignment = VerticalAlignment.Center;
            droite.Margin = new Thickness(18, 0, 4, 0);
            droite.Children.Add(fTaille);
            droite.Children.Add(fDate);
            U.Cellule(g, fIcone, 0); U.Cellule(g, p, 1); U.Cellule(g, fLien, 2); U.Cellule(g, droite, 3);
            fiche.Child = g;
            return fiche;
        }

        // Large : liste à gauche, carte un peu plus grande à droite. Moins large : moitié-moitié. Très étroit : la carte au-dessus de la liste.
        void Disposer()
        {
            if (contenu == null) return;
            double l = contenu.ActualWidth;
            int forme = l <= 0 || l >= 900 ? 2 : l >= 560 ? 1 : 0;
            if (contenu.Tag is int && (int)contenu.Tag == forme) return;
            contenu.Tag = forme;
            contenu.ColumnDefinitions.Clear();
            contenu.RowDefinitions.Clear();
            var conv = new GridLengthConverter();
            if (forme == 0) U.Lignes(contenu, "5*", "4*");
            else foreach (string x in forme == 2 ? new[] { "4*", "5*" } : new[] { "*", "*" })
            {
                var c = new ColumnDefinition();
                c.Width = (GridLength)conv.ConvertFromInvariantString(x);
                contenu.ColumnDefinitions.Add(c);
            }
            Grid.SetColumn(colonneListe, 0); Grid.SetRow(colonneListe, forme == 0 ? 1 : 0);
            Grid.SetColumn(colonneCarte, forme == 0 ? 0 : 1); Grid.SetRow(colonneCarte, 0);
            // La carte commence à la hauteur de la liste, sous le chemin.
            colonneCarte.Margin = forme == 0 ? new Thickness(0) : new Thickness(12, 34, 0, 0);
            // Moins de place : pas de part ni de barre dans les lignes, le nom d'abord.
            sansBarres = forme == 1;
            if (arbre != null) { MajLegende(); AfficherListe(); }
        }

        // ===================== Disques et analyse =====================
        public override void Affichee()
        {
            if (enAnalyse) return;
            LireDisques(delegate
            {
                // La lecture rapide du disque de Windows (ou du dernier montré) se lance seule ; un parcours normal, bien plus long,
                // attend un clic.
                if (arbre != null || enAnalyse || echec != null) return;
                var d = disque ?? disques.FirstOrDefault(x => x.Systeme);
                if (d != null && d.Rapide) Analyser(d);
            });
        }

        void LireDisques(Action suite)
        {
            List<DisquePC> l = null;
            U.Fond(delegate { l = EspaceDisque.Disques(); }, delegate
            {
                if (l == null) return;
                disquesLus = true;
                disques = l;
                if (disque != null) disque = l.FirstOrDefault(x => x.Lettre == disque.Lettre) ?? disque;
                MajDisques();
                if (suite != null) suite();
            });
        }

        void MajDisques()
        {
            rangDisques.Children.Clear();
            foreach (var d in disques) rangDisques.Children.Add(TuileDisque(d));
            rangDisques.IsEnabled = !supprime;
        }

        // Un disque : son nom, sa barre (ce qui est pris), ce qui reste. Orange quand il est presque plein.
        Button TuileDisque(DisquePC d)
        {
            bool ouvert = disque != null && disque.Lettre == d.Lettre;
            bool plein = d.Libre < d.Total / 10;
            var b = new Button();
            var st = U.Style("Tuile");
            if (st != null) b.Style = st;
            b.Width = 252;
            b.Padding = new Thickness(14, 10, 14, 12);
            b.Margin = new Thickness(0, 0, 8, 8);
            if (ouvert) { b.Background = Coul.PA(Couleur, 0x14); b.BorderBrush = Coul.PA(Couleur, 0x99); }
            var g = U.Grille("Auto", "*", "Auto");
            U.Lignes(g, "Auto", "Auto", "Auto");
            var ic = U.Glyphe(d.Amovible ? "E88E" : EspaceDisque.Glyphe, 16, ouvert ? Couleur : Coul.Menu);
            ic.Margin = new Thickness(0, 0, 10, 0);
            var nom = U.NomBrut(d.Lettre + "  " + (string.IsNullOrEmpty(d.Nom) ? L.T(d.Systeme ? "Disque de Windows" : d.Amovible ? "Clé USB" : "Disque") : d.Nom), Coul.Texte, Police.Nom);
            nom.FontWeight = FontWeights.SemiBold;
            var pc = U.Texte(Math.Round(100.0 * d.Pris / d.Total) + " %", plein ? Coul.Orange : Coul.Sous, Police.Petit);
            pc.VerticalAlignment = VerticalAlignment.Center;
            U.Cellule(g, ic, 0); U.Cellule(g, nom, 1); U.Cellule(g, pc, 2);
            var bp = BarrePart(d.Pris / (double)d.Total, Coul.P(plein ? Coul.Orange : Couleur));
            bp.Margin = new Thickness(0, 8, 0, 6);
            Grid.SetRow(bp, 1); Grid.SetColumnSpan(bp, 3);
            g.Children.Add(bp);
            string reste = L.F("{0} libres sur {1}", U.Taille(d.Libre), U.Taille(d.Total));
            var t = U.Texte("", plein ? Coul.Orange : Coul.Sous, Police.Petit);
            t.Text = plein ? reste + " · " + L.T("presque plein") : reste;
            t.TextWrapping = TextWrapping.NoWrap;
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            Grid.SetRow(t, 2); Grid.SetColumnSpan(t, 3);
            g.Children.Add(t);
            b.Content = g;
            AutomationProperties.SetName(b, d.Titre + ", " + reste);
            b.ToolTip = ouvert && arbre != null ? null : L.T(d.Rapide ? "Analyser ce disque" : "Analyser ce disque (plus long : ce n'est pas un disque NTFS)");
            b.Click += delegate { U.Proteger(delegate { if (!ouvert || arbre == null) Analyser(d); }); };
            return b;
        }

        // Une part d'un tout : piste neutre, remplie jusqu'à « part ».
        static Border BarrePart(double part, Brush couleur)
        {
            part = Math.Max(0, Math.Min(1, part));
            var piste = new Border();
            piste.Height = 6;
            piste.CornerRadius = new CornerRadius(2);
            piste.Background = Coul.P(Coul.BordMoyen);
            piste.VerticalAlignment = VerticalAlignment.Center;
            var g = new Grid();
            foreach (double l in new[] { part, 1 - part })
            {
                var c = new ColumnDefinition();
                c.Width = new GridLength(l, GridUnitType.Star);
                g.ColumnDefinitions.Add(c);
            }
            var plein = new Border();
            plein.CornerRadius = new CornerRadius(2);
            plein.Background = couleur;
            if (part > 0) plein.MinWidth = 2;
            g.Children.Add(plein);
            piste.Child = g;
            return piste;
        }

        // « 1 170 056 fichiers », dans la langue affichée.
        static string Nombre(int n, string un, string plusieurs)
        {
            string t = L.T(U.Pluriel(n, un, plusieurs)), brut = n.ToString();
            return t.StartsWith(brut) ? n.ToString("N0", L.Culture) + t.Substring(brut.Length) : t;
        }
        static string Fichiers(int n) { return Nombre(n, "fichier", "fichiers"); }
        // Ce que contient un dossier : « 192 508 fichiers · 12 031 dossiers ».
        string Contenu(int d)
        {
            int n = arbre.Dossiers(d);
            return Fichiers(arbre.Fichiers(d)) + (n > 0 ? " · " + Nombre(n, "dossier", "dossiers") : "");
        }
        static string Jour(DateTime? d) { return d == null ? "" : d.Value.ToString("d", L.Culture); }
        static string JourHeure(DateTime? d) { return d == null ? "" : L.F("Modifié le {0} à {1}", d.Value.ToString("d", L.Culture), d.Value.ToString("t", L.Culture)); }
        static string Part(long octets, long tout)
        {
            double p = tout <= 0 ? 0 : 100.0 * octets / tout;
            return p.ToString(p < 9.95 ? "0.0" : "0", L.Culture);
        }

        void Analyser(DisquePC d)
        {
            if (d == null || supprime) return;
            // Un autre disque pendant une analyse : la première est arrêtée, celle-ci la remplace.
            if (suivi != null) suivi.Arreter = true;
            var s = new SuiviAnalyse();
            suivi = s;
            disque = d;
            arbre = null;
            echec = null;
            enAnalyse = true;
            dossier = choisi = typeVoulu = extChoisie = extOuverte = -1;
            vue = Vue.Dossier;
            puceDossiers.IsChecked = true;
            Replier();
            carte.Allumer(-1, -1);
            carte.Montrer(null, -1);
            MajDisques();
            MajTout();
            Avancer();
            minuteur.Start();
            ArbreDisque a = null;
            string err = null;
            U.Fond(delegate
            {
                try { a = EspaceDisque.Analyser(d, s); }
                catch (Exception e) { err = e is OutOfMemoryException ? "Pas assez de mémoire libre pour un disque avec autant de fichiers." : e.Message; Programme.Trace("Espace disque : " + e); }
            }, delegate
            {
                if (!ReferenceEquals(suivi, s)) return;       // remplacée entre-temps
                suivi = null;
                enAnalyse = false;
                minuteur.Stop();
                arbre = a;
                if (a == null) echec = err ?? "Analyse arrêtée. Clique sur un disque pour recommencer.";
                else
                {
                    dossier = a.R;
                    if (d.Lettre != null && U.Fenetre != null && !U.Fenetre.IsVisible) { Oublier(); return; }
                }
                MajDisques();
                MajTout();
                if (a != null) AfficherDossier();
            });
        }

        // La page est refermée dans la zone de l'horloge : rien ne reste en mémoire.
        void Oublier()
        {
            if (suivi != null) suivi.Arreter = true;
            if (arbre == null) return;
            arbre = null;
            dossier = choisi = extChoisie = extOuverte = -1;
            Replier();
            lignes.Clear();
            carte.Montrer(null, -1);
            MajTout();
            GC.Collect();
        }
        // Les numéros des dossiers dépliés ne valent que pour l'analyse où ils ont été lus.
        void Replier() { deplies.Clear(); deroules.Clear(); rangees.Clear(); }

        void Avancer()
        {
            if (suivi == null || disque == null) return;
            tEtat.Text = L.F("Lecture de {0}", disque.Lettre) + "…";
            int n = suivi.Elements;
            string lus = Nombre(n, "fichier lu", "fichiers lus");
            tSousEtat.Text = disque.Rapide ? lus : lus + " · " + L.T("ce disque n'est pas en NTFS : la lecture est plus longue");
            barre.Poser(suivi.Part, Couleur, null);
        }

        // ===================== Ce qui est affiché =====================
        void MajTout()
        {
            bool pret = arbre != null;
            contenu.Visibility = pret ? Visibility.Visible : Visibility.Collapsed;
            fiche.Visibility = contenu.Visibility;
            if (puceDossiers != null) { puceDossiers.IsEnabled = puceFichiers.IsEnabled = puceExtensions.IsEnabled = pret; Recherche.IsEnabled = pret; }
            carteEtat.Visibility = pret || (!enAnalyse && echec == null && !disquesLus) ? Visibility.Collapsed : Visibility.Visible;
            boutonArreter.Visibility = barre.Visibility = enAnalyse ? Visibility.Visible : Visibility.Collapsed;
            if (!enAnalyse)
            {
                tEtat.Text = L.T(echec != null ? "Pas d'analyse à montrer" : "Choisis un disque");
                tSousEtat.Text = L.T(echec ?? "Clique sur un disque pour voir ce qui y prend de la place.");
            }
            if (pret) MajLegende();
            MajFiche();
            MajCompteur();
        }

        public override void MajCompteur()
        {
            if (boutonRelire == null) return;
            boutonRelire.IsEnabled = disque != null && !enAnalyse && !supprime;
            if (arbre == null) { Compteur.Text = ""; return; }
            Compteur.Text = Contenu(arbre.R) + " · " + L.F("{0} pris", U.Taille(arbre.Pris)) + " · " + L.F("lu en {0} s", arbre.Secondes.ToString("0.0", L.Culture));
            Compteur.ToolTip = arbre.Refuses > 0 ? L.F("{0} dossiers protégés n'ont pas pu être lus.", arbre.Refuses) : null;
        }

        void MajLegende()
        {
            legende.Children.Clear();
            var tout = Puce("Tout", "TypeEspace", delegate { ChoisirType(-1); });
            tout.IsChecked = typeVoulu < 0;
            tout.Margin = new Thickness(0, 0, 6, 6);
            legende.Children.Add(tout);
            for (int t = 0; t < TypesFichiers.Nombre; t++)
            {
                if (arbre.PlaceType[t] <= 0) continue;
                int type = t;
                var r = Puce(TypesFichiers.Noms[t], "TypeEspace", delegate { ChoisirType(type); });
                var sp = U.Pile(Orientation.Horizontal);
                var carre = new Border();
                carre.Width = carre.Height = 10;
                carre.CornerRadius = new CornerRadius(2);
                carre.Background = Coul.Fixe(TypesFichiers.Couleurs[t]);
                carre.Margin = new Thickness(0, 1, 8, 0);
                carre.VerticalAlignment = VerticalAlignment.Center;
                var nom = new TextBlock();
                nom.Text = L.T(TypesFichiers.Noms[t]);
                nom.FontSize = Police.Petit;
                var taille = new TextBlock();
                taille.Text = U.Taille(arbre.PlaceType[t]);
                taille.FontSize = Police.Petit;
                taille.FontWeight = FontWeights.SemiBold;
                taille.Margin = new Thickness(8, 0, 0, 0);
                sp.Children.Add(carre); sp.Children.Add(nom);
                if (!sansBarres) sp.Children.Add(taille); else r.ToolTip = taille.Text;
                r.Content = sp;
                r.Margin = new Thickness(0, 0, 6, 6);
                r.IsChecked = typeVoulu == t;
                AutomationProperties.SetName(r, L.T(TypesFichiers.Noms[t]) + ", " + taille.Text);
                legende.Children.Add(r);
            }
        }

        // Un type de la légende : la carte éteint les autres, la liste montre ses plus gros fichiers (ou ses extensions). « Tout » :
        // retour aux dossiers.
        void ChoisirType(int t)
        {
            if (arbre == null) return;
            typeVoulu = t;
            if (Recherche.Text.Length > 0) Recherche.Text = "";
            if (vue == Vue.Extensions) { ChoisirVue(Vue.Extensions); return; }
            if (t < 0) { puceDossiers.IsChecked = true; ChoisirVue(Vue.Dossier); }
            else { puceFichiers.IsChecked = true; ChoisirVue(Vue.Fichiers); }
        }

        void ChoisirVue(Vue v)
        {
            if (arbre == null) return;
            vue = v;
            if (v != Vue.Recherche && Recherche.Text.Length > 0) Recherche.Text = "";
            if (v == Vue.Dossier) typeVoulu = -1;
            else if (v == Vue.Extensions) choisi = -1;
            extChoisie = extOuverte = -1;
            carte.Allumer(typeVoulu, -1);
            MajLegende();
            AfficherDossier();
        }

        // Une extension de la liste : la carte n'allume qu'elle.
        void ChoisirExtension(int x)
        {
            if (arbre == null || x < 0 || x >= arbre.Extensions.Count) return;
            extChoisie = x;
            choisi = carte.Choisi = -1;
            carte.Allumer(typeVoulu, x);
            foreach (var l in lignes) l.ActualiserSiConstruit();
            MajFiche();
        }
        // Ses plus gros fichiers. -1 : retour à la liste des extensions, celle qu'on quitte reste choisie.
        void OuvrirExtension(int x)
        {
            if (arbre == null) return;
            if (x >= 0) ChoisirExtension(x);
            else choisi = carte.Choisi = -1;
            extOuverte = x;
            AfficherListe();
            MajFiche();
        }

        public override void QuandFiltre()
        {
            if (arbre == null) return;
            if (TexteRecherche.Length >= 2) vue = Vue.Recherche;
            else if (vue == Vue.Recherche) vue = puceFichiers.IsChecked == true ? Vue.Fichiers : puceExtensions.IsChecked == true ? Vue.Extensions : Vue.Dossier;
            else return;
            if (extChoisie >= 0) { extChoisie = extOuverte = -1; carte.Allumer(typeVoulu, -1); MajFiche(); }
            AfficherListe();
        }

        void OuvrirDossier(int d)
        {
            if (arbre == null || !arbre.Vivant(d) || !arbre.EstDossier(d) || arbre.EstLien(d)) return;
            int avant = dossier;
            dossier = d;
            vue = Vue.Dossier;
            typeVoulu = extChoisie = extOuverte = -1;
            puceDossiers.IsChecked = true;
            carte.Allumer(-1, -1);
            if (Recherche.Text.Length > 0) Recherche.Text = "";
            // En remontant, le dossier d'où on vient reste choisi.
            choisi = avant >= 0 && avant != d && arbre.Dans(avant, d) ? avant : -1;
            MajLegende();
            AfficherDossier();
        }

        void AfficherDossier()
        {
            carte.Montrer(arbre, dossier);
            carte.Choisi = choisi;
            AfficherListe();
            MajFiche();
        }

        // La liste de gauche. Les gros parcours (tout le disque) se font hors de l'interface.
        void AfficherListe()
        {
            if (arbre == null) return;
            int version = ++versionListe;
            rangees.Clear();
            bool parChemin = vue == Vue.Dossier || vue == Vue.Extensions && extOuverte >= 0;
            chemin.Visibility = parChemin ? Visibility.Visible : Visibility.Collapsed;
            titreListe.Visibility = parChemin ? Visibility.Collapsed : Visibility.Visible;
            if (parChemin) MajChemin();
            if (vue == Vue.Dossier) { PoserArbre(true); return; }
            if (vue == Vue.Extensions && extOuverte < 0) { PoserExtensions(); return; }
            string q = vue == Vue.Recherche ? TexteRecherche : null;
            int type = vue == Vue.Fichiers ? typeVoulu : -1, ext = vue == Vue.Extensions ? extOuverte : -1;
            titreListe.Text = q != null ? L.F("Recherche de « {0} »", q) + "…" : L.T(type >= 0 ? TypesFichiers.Noms[type] : "Plus gros fichiers");
            var a = arbre;
            List<int> l = null;
            int n = 0;
            U.Fond(delegate { l = a.PlusGros(type, q, MaxLignes, out n, ext); }, delegate
            {
                if (version != versionListe || l == null || !ReferenceEquals(a, arbre)) return;
                if (q != null) titreListe.Text = n == 0 ? L.F("Rien ne s'appelle « {0} » sur ce disque", q) : Nombre(n, "résultat", "résultats") + " · " + q;
                var e = new List<Element>();
                foreach (int i in l) e.Add(new LigneEspace(this, i, 0, 0));
                if (n > l.Count) e.Add(new ElemVisuel(delegate { return Note(Nombre(n - l.Count, "autre élément, plus petit", "autres éléments, plus petits")); }));
                Poser(e, "Aucun fichier.");
            });
        }

        void Poser(List<Element> e, string siVide)
        {
            if (e.Count == 0) e.Add(new ElemVisuel(delegate { return Note(L.T(siVide)); }));
            lignes.Remplacer(e);
            var sv = ListeVirtuelle.Defilement(ListeV);
            if (sv != null) sv.ScrollToHome();
            MontrerLigne();
        }

        // Toutes les extensions du disque (ou d'un type), de celle qui prend le plus de place à celle qui en prend le moins.
        void PoserExtensions()
        {
            var l = Enumerable.Range(0, arbre.Extensions.Count).Where(x => arbre.Extensions[x].Nombre > 0 && (typeVoulu < 0 || arbre.Extensions[x].Type == typeVoulu))
                              .OrderByDescending(x => arbre.Extensions[x].Place).ThenByDescending(x => arbre.Extensions[x].Nombre).ToList();
            titreListe.Text = (typeVoulu >= 0 ? L.T(TypesFichiers.Noms[typeVoulu]) + " · " : "") + Nombre(l.Count, "extension", "extensions");
            var e = l.Take(MaxLignes).Select(x => (Element)new LigneExtension(this, x)).ToList();
            if (l.Count > MaxLignes)
            {
                string t = Nombre(l.Count - MaxLignes, "autre extension, plus petite", "autres extensions, plus petites") + " · " + U.Taille(l.Skip(MaxLignes).Sum(x => arbre.Extensions[x].Place));
                e.Add(new ElemVisuel(delegate { return Note(t); }));
            }
            Poser(e, "Aucun fichier.");
        }

        // L'arbre du dossier ouvert. neuf : un autre dossier (la liste repart du haut) ; sinon un dossier vient de se déplier ou de se
        // replier : les lignes déjà là restent, à leur place.
        void PoserArbre(bool neuf)
        {
            var e = new List<Element>();
            Aplatir(dossier, 0, e);
            // Pris selon Windows mais pas trouvé : dossiers refusés, copies de restauration.
            long cache = arbre.Pris - arbre.Octets(arbre.R);
            if (dossier == arbre.R && cache > Math.Max(300L << 20, arbre.Pris / 100))
                e.Add(Rangee(int.MinValue, delegate { return new ElemVisuel(delegate { return Note(L.F("{0} de plus, dans des dossiers que Windows ne laisse pas lire.", U.Taille(cache))); }); }));
            if (neuf) { Poser(e, "Ce dossier est vide."); return; }
            var sv = ListeVirtuelle.Defilement(ListeV);
            double y = sv == null ? 0 : sv.VerticalOffset;
            lignes.Remplacer(e);
            if (sv == null) return;
            ListeV.UpdateLayout();
            if (Math.Abs(sv.VerticalOffset - y) > 1) { sv.ScrollToVerticalOffset(y); ListeV.UpdateLayout(); }
        }
        void Aplatir(int d, int niveau, List<Element> e)
        {
            var l = arbre.Enfants(d);
            long tout = arbre.Octets(d);
            for (int k = 0; k < l.Count && k < MaxLignes; k++)
            {
                int i = l[k];
                e.Add(Rangee(i, delegate { return new LigneEspace(this, i, tout, niveau); }));
                if (deplies.Contains(i)) Aplatir(i, niveau + 1, e);
            }
            if (l.Count <= MaxLignes) return;
            e.Add(Rangee(-1 - d, delegate
            {
                string t = Nombre(l.Count - MaxLignes, "autre élément, plus petit", "autres éléments, plus petits");
                long octets = l.Skip(MaxLignes).Sum(x => arbre.Octets(x));
                if (octets > 0) t += " · " + U.Taille(octets);
                return new ElemVisuel(delegate { return Note(t, niveau); });
            }));
        }
        Element Rangee(int cle, Func<Element> faire)
        {
            Element e;
            if (!rangees.TryGetValue(cle, out e)) rangees[cle] = e = faire();
            return e;
        }

        bool SeDeplie(int i) { return arbre.EstDossier(i) && !arbre.EstLien(i) && !arbre.Vide(i); }
        // Déplie ou replie un dossier de l'arbre, sur un clic : lui et ceux du dessus restent alors comme ça.
        void Basculer(int i)
        {
            if (arbre == null || vue != Vue.Dossier || !arbre.Vivant(i) || !SeDeplie(i)) return;
            for (int d = i; d >= 0; d = arbre.Parent(d)) deroules.Remove(d);
            if (!deplies.Remove(i)) deplies.Add(i);
            PoserArbre(false);
            Element l;
            if (rangees.TryGetValue(i, out l)) l.ActualiserSiConstruit();
        }
        // Un bloc choisi sur la carte : l'arbre se déplie jusqu'à lui. Ce que le bloc d'avant avait déplié se referme.
        void Derouler(int i)
        {
            foreach (int d in deroules) deplies.Remove(d);
            deroules.Clear();
            for (int d = arbre.Parent(i); d >= 0 && d != dossier; d = arbre.Parent(d)) if (deplies.Add(d)) deroules.Add(d);
            PoserArbre(false);
        }

        static UIElement Note(string texte, int niveau = 0)
        {
            var t = U.Texte("", Coul.Sous, Police.Petit, new Thickness(32 + Retrait(niveau), 10, 12, 10));
            t.Text = texte;
            return t;
        }

        // « C: › Users › Abel » : un clic ouvre ce dossier. Trop long : les premiers morceaux sont remplacés par « … ».
        void MajChemin()
        {
            chemin.Children.Clear();
            if (vue == Vue.Extensions)
            {
                chemin.Children.Add(LienChemin(L.T("Extensions"), "Revenir à la liste des extensions", delegate { OuvrirExtension(-1); }));
                Fleche();
                chemin.Children.Add(DernierMorceau(NomExtension(extOuverte)));
                return;
            }
            var l = new List<int>();
            for (int i = dossier; i >= 0; i = arbre.Parent(i)) l.Insert(0, i);
            int saute = Math.Max(0, l.Count - 4);
            for (int k = 0; k < l.Count; k++)
            {
                if (k > 0 && k <= saute) { if (k == saute) { Fleche(); chemin.Children.Add(PointsChemin(l[k])); } continue; }
                if (k > 0) Fleche();
                int i = l[k];
                if (k == l.Count - 1) { chemin.Children.Add(DernierMorceau(i == arbre.R ? disque.Titre : arbre.Nom(i))); continue; }
                chemin.Children.Add(LienChemin(i == arbre.R ? disque.Lettre : arbre.Nom(i), i));
            }
        }
        static TextBlock DernierMorceau(string nom)
        {
            var t = U.NomBrut(nom, Coul.Texte, Police.Nom);
            t.FontWeight = FontWeights.SemiBold;
            t.MaxWidth = 220;
            t.VerticalAlignment = VerticalAlignment.Center;
            t.Margin = new Thickness(10, 0, 0, 0);
            return t;
        }
        void Fleche()
        {
            var g = U.Glyphe("E76C", 9, Coul.Discret);
            g.Margin = new Thickness(2, 1, 0, 0);
            chemin.Children.Add(g);
        }
        Button LienChemin(string nom, int i) { return LienChemin(nom, "Remonter à ce dossier", delegate { OuvrirDossier(i); }); }
        static Button LienChemin(string nom, string infobulle, Action clic)
        {
            var b = new Button();
            var st = U.Style("BoutonLien");
            if (st != null) b.Style = st;
            var t = U.NomBrut(nom, Coul.Menu, Police.Nom);
            t.MaxWidth = 130;
            b.Content = t;
            b.MouseEnter += delegate { t.TextDecorations = TextDecorations.Underline; };
            b.MouseLeave += delegate { t.TextDecorations = null; };
            b.ToolTip = L.T(infobulle);
            AutomationProperties.SetName(b, nom);
            b.Click += delegate { U.Proteger(clic); };
            return b;
        }
        Button PointsChemin(int i) { return LienChemin("…", i); }

        // ===================== Une ligne =====================
        // Ce qui est sous un dossier déplié est décalé, jusqu'au 8e étage (au-delà il ne resterait plus de place pour les noms).
        static double Retrait(int niveau) { return 16 * Math.Min(niveau, 8); }

        // Le cadre d'une ligne : survol, choix, clavier. Deux étages de texte, 48 px.
        abstract class LigneChoix : Element
        {
            protected readonly PageEspaceDisque page;
            protected Border cadre;
            protected LigneChoix(PageEspaceDisque p) { page = p; }
            protected abstract bool Choisie { get; }
            protected abstract void Choisir();
            protected abstract void Ouvrir();
            protected virtual void Menu() { }

            protected Border Cadre(UIElement dedans, string nom)
            {
                cadre = new Border();
                cadre.CornerRadius = new CornerRadius(8);
                cadre.Padding = new Thickness(4, 6, 4, 6);
                cadre.Margin = new Thickness(0, 1, 0, 1);
                cadre.MinHeight = 46;
                cadre.Child = dedans;
                cadre.Cursor = Cursors.Hand;
                cadre.Focusable = true;
                cadre.FocusVisualStyle = U.Style("Focus");
                KeyboardNavigation.SetIsTabStop(cadre, true);
                AutomationProperties.SetName(cadre, nom);
                cadre.MouseEnter += delegate { Actualiser(); };
                cadre.MouseLeave += delegate { Actualiser(); };
                cadre.GotKeyboardFocus += delegate { if (!Choisie) Choisir(); };
                cadre.MouseLeftButtonDown += delegate (object s, MouseButtonEventArgs e)
                {
                    e.Handled = true;
                    if (e.ClickCount == 2) { U.Proteger(Ouvrir); return; }
                    cadre.Focus();
                    U.Proteger(Choisir);
                };
                cadre.MouseRightButtonUp += delegate (object s, MouseButtonEventArgs e)
                {
                    e.Handled = true;
                    U.Proteger(delegate { Choisir(); Menu(); });
                };
                return cadre;
            }
            public override void Actualiser()
            {
                if (cadre != null) cadre.Background = Choisie ? (Brush)Coul.PA(page.Couleur, 0x24) : cadre.IsMouseOver ? Coul.P(Coul.Survol) : Brushes.Transparent;
            }
            public void Prendre() { if (cadre != null) cadre.Focus(); }

            // La couleur du type, comme sur la carte.
            protected static Border Carre(int type)
            {
                var c = new Border();
                c.Width = c.Height = 12;
                c.CornerRadius = new CornerRadius(2);
                c.Background = Coul.Fixe(TypesFichiers.Couleurs[type]);
                c.HorizontalAlignment = HorizontalAlignment.Left;
                c.VerticalAlignment = VerticalAlignment.Center;
                c.Margin = new Thickness(2, 0, 0, 0);
                c.ToolTip = L.T(TypesFichiers.Noms[type]);
                return c;
            }
            // Deux textes l'un sous l'autre. haut : ce qu'on lit d'abord.
            protected static StackPanel Deux(FrameworkElement haut, FrameworkElement bas, double droite)
            {
                var p = new StackPanel();
                p.VerticalAlignment = VerticalAlignment.Center;
                p.Margin = new Thickness(0, 0, droite, 0);
                bas.Margin = new Thickness(0, 1, 0, 0);
                p.Children.Add(haut);
                p.Children.Add(bas);
                return p;
            }
            protected static TextBlock ADroite(string texte, string couleur, double taille, bool gras)
            {
                var t = U.NomBrut(texte, couleur, taille);
                if (gras) t.FontWeight = FontWeights.SemiBold;
                t.HorizontalAlignment = HorizontalAlignment.Right;
                return t;
            }
            // « 43 % » et sa barre, neutre : la couleur est gardée pour les types.
            protected static StackPanel PartEtBarre(long octets, long tout, string quoi)
            {
                var piste = BarrePart(tout <= 0 ? 0 : octets / (double)tout, Coul.P(Coul.Sous));
                var p = Deux(ADroite(Part(octets, tout) + " %", Coul.Sous, Police.Petit, false), piste, 12);
                piste.Margin = new Thickness(0, 6, 0, 5);
                p.ToolTip = quoi;
                return p;
            }
        }

        // Un dossier ou un fichier. tout : la taille du dossier où il est (0 : pas de part à montrer).
        class LigneEspace : LigneChoix
        {
            public readonly int I;
            readonly long tout;
            readonly int niveau;
            TextBlock pointe;
            Border caseOuvrir;
            public LigneEspace(PageEspaceDisque p, int i, long t, int n) : base(p) { I = i; tout = t; niveau = n; }
            protected override bool Choisie { get { return page.choisi == I; } }
            protected override void Choisir() { page.Choisir(I, false); }
            protected override void Ouvrir() { page.OuvrirDossier(I); }
            protected override void Menu() { page.Menu(I); }

            protected override UIElement Construire()
            {
                var a = page.arbre;
                if (a == null || !a.Vivant(I)) return new Border();
                bool dossier = a.EstDossier(I), arbre = page.vue == Vue.Dossier, part = tout > 0 && !page.sansBarres;
                var info = ReglesEspace.De(a, I);
                var g = U.Grille(arbre ? "24" : "8", "26", "*", part ? "66" : "0", "76", arbre ? "32" : "8");
                g.Margin = new Thickness(Retrait(niveau), 0, 0, 0);

                if (arbre && page.SeDeplie(I))
                {
                    pointe = U.Glyphe("E76C", 10, Coul.Discret);
                    pointe.HorizontalAlignment = HorizontalAlignment.Center;
                    var b = new Border();
                    b.Background = Brushes.Transparent;      // toute la case se clique, pas seulement le dessin
                    b.Margin = new Thickness(0, -6, 0, -6);
                    b.Child = pointe;
                    b.MouseEnter += delegate { pointe.Foreground = Coul.P(Coul.Texte); };
                    b.MouseLeave += delegate { pointe.Foreground = Coul.P(Coul.Discret); };
                    b.MouseLeftButtonDown += delegate (object s, MouseButtonEventArgs e) { e.Handled = true; U.Proteger(delegate { page.Basculer(I); }); };
                    U.Cellule(g, b, 0);
                }
                if (dossier) { var gl = U.Glyphe("E8B7", 16, Coul.Menu); gl.HorizontalAlignment = HorizontalAlignment.Left; U.Cellule(g, gl, 1); }
                else U.Cellule(g, Carre(a.Type(I)), 1);

                var nom = U.NomBrut(a.Nom(I), Coul.Texte, Police.Corps);
                nom.FontWeight = FontWeights.SemiBold;
                var haut = U.Grille("*", "Auto");
                U.Cellule(haut, nom, 0);
                if (info.Protege)
                {
                    var c = U.Glyphe("E72E", 12, Coul.Discret);
                    c.Margin = new Thickness(8, 0, 0, 0);
                    c.ToolTip = L.T(info.Texte ?? "Ne se supprime pas d'ici");
                    U.Cellule(haut, c, 1);
                }
                string bas;
                if (!arbre) { int p = a.Parent(I); bas = p >= 0 ? a.Chemin(p) : ""; }
                else if (dossier) bas = page.Contenu(I);
                else
                {
                    // Ce que c'est, sauf si le dossier où il est le dit déjà pour tout ce qu'il contient.
                    int p = a.Parent(I);
                    bool dit = info.Texte != null && p >= 0 && p != a.R && ReglesEspace.De(a, p).Texte == info.Texte;
                    bas = L.T(!dit && info.Texte != null ? info.Texte : TypesFichiers.Noms[a.Type(I)]);
                }
                U.Cellule(g, Deux(haut, U.NomBrut(bas, Coul.Sous, Police.Petit), 12), 2);

                if (part) { int p = a.Parent(I); U.Cellule(g, PartEtBarre(a.Octets(I), tout, L.F("Part de « {0} »", p == a.R ? page.disque.Lettre : a.Nom(p))), 3); }

                string taille = U.Taille(a.Octets(I));
                var date = a.Modifie(I);
                var d = Deux(ADroite(taille, Coul.Texte, Police.Corps, true), ADroite(Jour(date), Coul.Sous, Police.Petit, false), 0);
                if (date != null) d.ToolTip = JourHeure(date) + (dossier && a.Fichiers(I) > 0 ? "\n" + L.T("C'est la date du dernier fichier modifié dans ce dossier.") : "");
                U.Cellule(g, d, 4);

                if (arbre && page.SeDeplie(I)) { caseOuvrir = new Border(); U.Cellule(g, caseOuvrir, 5); }
                return Cadre(g, a.Nom(I) + ", " + taille + (date != null ? ", " + JourHeure(date) : ""));
            }
            public override void Actualiser()
            {
                base.Actualiser();
                if (cadre == null) return;
                if (pointe != null)
                {
                    bool deplie = page.deplies.Contains(I);
                    pointe.Text = U.Chr(deplie ? "E70D" : "E76C");
                    AutomationProperties.SetItemStatus(cadre, L.T(deplie ? "Déplié" : "Replié"));
                }
                // « Ouvrir ce dossier » : sur la ligne choisie ou survolée. Fait la première fois seulement.
                if (caseOuvrir == null) return;
                bool montre = Choisie || cadre.IsMouseOver;
                if (montre && caseOuvrir.Child == null)
                {
                    var b = U.BoutonIcone("E8A3", "Ouvrir ce dossier", Ouvrir);
                    b.HorizontalAlignment = HorizontalAlignment.Right;
                    b.VerticalAlignment = VerticalAlignment.Center;
                    b.Focusable = false;       // au clavier : Entrée sur la ligne
                    b.Margin = new Thickness(0, -6, 0, -6);
                    caseOuvrir.Child = b;
                }
                caseOuvrir.Visibility = montre ? Visibility.Visible : Visibility.Hidden;
            }
        }

        // Une extension : la couleur de son type, comment Windows l'appelle, sa part de ce qui est pris, sa place et ses fichiers.
        class LigneExtension : LigneChoix
        {
            public readonly int X;
            public LigneExtension(PageEspaceDisque p, int x) : base(p) { X = x; }
            protected override bool Choisie { get { return page.extChoisie == X; } }
            protected override void Choisir() { page.ChoisirExtension(X); }
            protected override void Ouvrir() { page.OuvrirExtension(X); }

            protected override UIElement Construire()
            {
                var a = page.arbre;
                if (a == null || X >= a.Extensions.Count) return new Border();
                var x = a.Extensions[X];
                bool part = !page.sansBarres;
                var g = U.Grille("8", "26", "*", part ? "78" : "0", "Auto", "32");
                U.Cellule(g, Carre(x.Type), 1);
                var nom = U.NomBrut(page.NomExtension(X), Coul.Texte, Police.Corps);
                nom.FontWeight = FontWeights.SemiBold;
                U.Cellule(g, Deux(nom, U.NomBrut(x.Description.Length > 0 ? x.Description : L.T(TypesFichiers.Noms[x.Type]), Coul.Sous, Police.Petit), 12), 2);
                if (part) U.Cellule(g, PartEtBarre(x.Place, a.Octets(a.R), L.T("Part de tout ce qui est pris sur ce disque")), 3);
                string taille = U.Taille(x.Place), n = Fichiers(x.Nombre);
                var d = Deux(ADroite(taille, Coul.Texte, Police.Corps, true), ADroite(n, Coul.Sous, Police.Petit, false), 0);
                d.MinWidth = 92;
                U.Cellule(g, d, 4);
                var b = U.BoutonIcone("E76C", "Voir ces fichiers", Ouvrir);
                b.FontSize = 11;
                b.HorizontalAlignment = HorizontalAlignment.Right;
                b.VerticalAlignment = VerticalAlignment.Center;
                b.Focusable = false;
                b.Margin = new Thickness(0, -6, 0, -6);
                U.Cellule(g, b, 5);
                return Cadre(g, page.NomExtension(X) + ", " + taille + ", " + n);
            }
        }
        string NomExtension(int x) { string n = arbre.Extensions[x].Nom; return n.Length > 0 ? n : L.T("Sans extension"); }

        // ===================== Choix =====================
        // montrer : la liste descend jusqu'à sa ligne (choix fait sur la carte).
        void Choisir(int i, bool montrer)
        {
            if (arbre == null || !arbre.Vivant(i)) return;
            choisi = i == arbre.R ? -1 : i;
            carte.Choisi = choisi;
            if (montrer && vue == Vue.Dossier && choisi >= 0) Derouler(choisi);
            foreach (var l in lignes) l.ActualiserSiConstruit();
            if (montrer) MontrerLigne();
            MajFiche();
        }

        // La ligne de l'élément choisi, ou du dossier de la liste qui le contient (il est parmi les plus petits, sans ligne à lui).
        void MontrerLigne()
        {
            if (arbre == null) return;
            if (vue == Vue.Extensions && extOuverte < 0) { Amener(lignes.ToList().FindIndex(l => l is LigneExtension && ((LigneExtension)l).X == extChoisie)); return; }
            for (int k = choisi; k >= 0; k = arbre.Parent(k))
            {
                int n = lignes.ToList().FindIndex(l => l is LigneEspace && ((LigneEspace)l).I == k);
                if (n >= 0) { Amener(n); return; }
                if (vue != Vue.Dossier) return;
            }
        }
        // Déjà visible en entier : la liste ne bouge pas.
        void Amener(int n)
        {
            if (n < 0) return;
            var sv = ListeVirtuelle.Defilement(ListeV);
            if (sv == null) return;
            ListeV.UpdateLayout();
            var c = ListeV.ItemContainerGenerator.ContainerFromIndex(n) as FrameworkElement;
            if (c != null && c.IsDescendantOf(sv))
            {
                double y = c.TransformToAncestor(sv).Transform(new Point(0, 0)).Y;
                if (y >= 0 && y + c.ActualHeight <= sv.ViewportHeight) return;
            }
            ListeVirtuelle.AllerA(ListeV, Math.Max(0, n - 2));
        }

        bool EstCorbeille(int i) { return arbre != null && i >= 0 && arbre.Parent(i) == arbre.R && string.Equals(arbre.Nom(i), "$Recycle.Bin", StringComparison.OrdinalIgnoreCase); }

        void MajFiche()
        {
            if (fNom == null || boutonSupprimer == null) return;
            bool ok = arbre != null && arbre.Vivant(choisi);
            actionLien = null;
            fLien.Visibility = Visibility.Collapsed;
            fDate.Visibility = Visibility.Collapsed;
            fCadenas.Visibility = Visibility.Collapsed;
            boutonOuvrir.IsEnabled = ok && !supprime;
            boutonSupprimer.IsEnabled = false;
            boutonSupprimer.ToolTip = null;
            Repli.Libelle(boutonSupprimer, "Envoyer à la Corbeille", "E74D");
            if (!ok && arbre != null && extChoisie >= 0)
            {
                var x = arbre.Extensions[extChoisie];
                fIcone.Child = U.PastilleRubrique(TypesFichiers.Glyphes[x.Type], TypesFichiers.Couleurs[x.Type], 40, 10, 18);
                fNom.Visibility = fChemin.Visibility = Visibility.Visible;
                fNom.Text = NomExtension(extChoisie);
                fNom.ToolTip = null;
                fChemin.Text = x.Description;
                fTaille.Text = U.Taille(x.Place);
                fTexte.Text = L.T(TypesFichiers.Noms[x.Type]) + " · " + Fichiers(x.Nombre) + " · " + L.F("{0} % de ce qui est pris sur ce disque", Part(x.Place, arbre.Pris));
                if (extOuverte >= 0) return;
                int n = extChoisie;
                Lien("Voir ces fichiers", delegate { OuvrirExtension(n); });
                return;
            }
            if (!ok)
            {
                fIcone.Child = U.Glyphe("E946", 16, Coul.Discret);
                fNom.Text = fChemin.Text = fTaille.Text = "";
                fNom.Visibility = fChemin.Visibility = Visibility.Collapsed;
                fTexte.Text = L.T(vue == Vue.Extensions ? "Clique sur une extension : la carte n'allume que ses fichiers. Un double-clic en montre la liste."
                                                        : "Clique sur une ligne ou sur un bloc pour savoir ce que c'est. Un double-clic ouvre le dossier.");
                return;
            }
            var info = ReglesEspace.De(arbre, choisi);
            bool d = arbre.EstDossier(choisi);
            int type = arbre.TypeDominant(choisi);
            if (d) fIcone.Child = U.Icone("E8B7", Coul.Menu, 40, 10, 18);
            else
            {
                var p = U.PastilleRubrique(TypesFichiers.Glyphes[type], TypesFichiers.Couleurs[type], 40, 10, 18);
                fIcone.Child = p;
            }
            fNom.Visibility = fChemin.Visibility = Visibility.Visible;
            fNom.Text = arbre.Nom(choisi);
            fNom.ToolTip = arbre.Chemin(choisi);
            int parent = arbre.Parent(choisi);
            fChemin.Text = parent >= 0 ? arbre.Chemin(parent) : "";
            fTaille.Text = U.Taille(arbre.Octets(choisi));
            string quoi = d ? Contenu(choisi) : L.T(TypesFichiers.Noms[type]);
            fTexte.Text = info.Texte != null ? L.T(info.Texte) : quoi + " · " + L.F("{0} % de ce qui est pris sur ce disque", Part(arbre.Octets(choisi), arbre.Pris));
            var date = arbre.Modifie(choisi);
            if (date != null)
            {
                fDate.Text = JourHeure(date);
                fDate.ToolTip = d && arbre.Fichiers(choisi) > 0 ? L.T("C'est la date du dernier fichier modifié dans ce dossier.") : null;
                fDate.Visibility = Visibility.Visible;
            }
            if (info.Page != null) Lien(info.Bouton, delegate { FenetrePrincipale.Instance.Montrer(info.Page); });
            if (EstCorbeille(choisi))
            {
                Repli.Libelle(boutonSupprimer, "Vider la Corbeille", "E74D");
                boutonSupprimer.IsEnabled = !supprime && arbre.Octets(choisi) > 0;
                return;
            }
            fCadenas.Visibility = info.Protege ? Visibility.Visible : Visibility.Collapsed;
            boutonSupprimer.IsEnabled = !info.Protege && !supprime;
            if (info.Protege) boutonSupprimer.ToolTip = L.T(info.Texte ?? "Ne se supprime pas d'ici");
        }
        void Lien(string texte, Action clic)
        {
            actionLien = clic;
            fLien.Content = L.T(texte);
            fLien.Visibility = Visibility.Visible;
        }

        UIElement Bulle(int i)
        {
            if (arbre == null || !arbre.Vivant(i)) return null;
            var sp = new StackPanel();
            sp.MaxWidth = 420;
            var n = U.NomBrut(i == arbre.R ? disque.Lettre : arbre.Nom(i), Coul.Texte, Police.Corps);
            n.FontWeight = FontWeights.SemiBold;
            sp.Children.Add(n);
            var t = U.Texte("", Coul.Neutre, Police.Petit, new Thickness(0, 2, 0, 0));
            t.Text = U.Taille(arbre.Octets(i)) + " · " + (arbre.EstDossier(i) ? Contenu(i) : L.T(TypesFichiers.Noms[arbre.Type(i)]));
            sp.Children.Add(t);
            var date = arbre.Modifie(i);
            if (date != null) t.Text += "\n" + JourHeure(date);
            int p = arbre.Parent(i);
            if (p >= 0) { var c = U.NomBrut(arbre.Chemin(p), Coul.Discret, Police.Petit); c.Margin = new Thickness(0, 2, 0, 0); c.TextWrapping = TextWrapping.Wrap; sp.Children.Add(c); }
            return sp;
        }

        // ===================== Actions =====================
        void Touche(object s, KeyEventArgs e)
        {
            if (arbre == null || e.OriginalSource is TextBox) return;
            bool ligne = e.OriginalSource is Border, extensions = vue == Vue.Extensions;
            if (e.Key == Key.Enter && ligne && extensions && extOuverte < 0 && extChoisie >= 0) { e.Handled = true; OuvrirExtension(extChoisie); }
            else if (e.Key == Key.Back && extensions && extOuverte >= 0) { e.Handled = true; OuvrirExtension(-1); PrendreChoisi(); }
            else if (e.Key == Key.Enter && arbre.Vivant(choisi) && ligne) { e.Handled = true; OuvrirDossier(choisi); Premiere(); }
            // Dans l'arbre : flèche droite pour déplier puis entrer, flèche gauche pour replier puis remonter.
            else if ((e.Key == Key.Right || e.Key == Key.Left) && ligne && vue == Vue.Dossier && arbre.Vivant(choisi))
            {
                e.Handled = true;
                bool deplie = deplies.Contains(choisi);
                if (e.Key == Key.Right ? !deplie : deplie) Basculer(choisi);
                else if (e.Key == Key.Right) { if (!arbre.Vide(choisi)) Choisir(arbre.Enfants(choisi)[0], false); }
                else if (arbre.Parent(choisi) != dossier) Choisir(arbre.Parent(choisi), false);
                MontrerLigne();
                PrendreChoisi();
            }
            else if (e.Key == Key.Back && vue == Vue.Dossier && dossier != arbre.R) { e.Handled = true; OuvrirDossier(arbre.Parent(dossier)); PrendreChoisi(); }
            else if (e.Key == Key.Delete && boutonSupprimer.IsEnabled) { e.Handled = true; Supprimer(choisi); }
            else if ((e.Key == Key.Down || e.Key == Key.Up) && ligne)
            {
                e.Handled = true;
                ((UIElement)e.OriginalSource).MoveFocus(new TraversalRequest(e.Key == Key.Down ? FocusNavigationDirection.Down : FocusNavigationDirection.Up));
            }
        }
        void Premiere()
        {
            U.Plus_tard(delegate { var l = lignes.OfType<LigneEspace>().FirstOrDefault(); if (l != null) l.Prendre(); });
        }
        void PrendreChoisi()
        {
            U.Plus_tard(delegate
            {
                var l = lignes.OfType<LigneChoix>().FirstOrDefault(x => x is LigneEspace ? ((LigneEspace)x).I == choisi : ((LigneExtension)x).X == extChoisie);
                if (l != null) l.Prendre();
            });
        }

        void Menu(int i)
        {
            if (arbre == null || !arbre.Vivant(i) || i == arbre.R) return;
            var info = ReglesEspace.De(arbre, i);
            bool d = arbre.EstDossier(i) && !arbre.EstLien(i);
            var l = new List<ChoixMenu>();
            if (d) l.Add(new ChoixMenu("E8B7", "Ouvrir ce dossier", true, delegate { OuvrirDossier(i); }) { Gras = true });
            l.Add(new ChoixMenu("E838", "Ouvrir l'emplacement", true, delegate { OuvrirEmplacement(i); }));
            l.Add(new ChoixMenu("E8C8", "Copier le chemin", true, delegate { Clipboard.SetText(arbre.Chemin(i)); Toast.Montrer("Chemin copié.", null, Couleur, true); }));
            l.Add(ChoixMenu.Separation());
            if (EstCorbeille(i)) l.Add(new ChoixMenu("E74D", "Vider la Corbeille", !supprime, delegate { Supprimer(i); }));
            else l.Add(new ChoixMenu("E74D", "Envoyer à la Corbeille", !info.Protege && !supprime, delegate { Supprimer(i); }));
            System.Drawing.Point p = System.Windows.Forms.Cursor.Position;
            MenuTweakium.Ouvrir(l, new Point(p.X, p.Y), false, U.Fenetre, null);
        }

        // L'Explorateur, avec l'élément choisi en surbrillance.
        void OuvrirEmplacement(int i)
        {
            if (arbre == null || !arbre.Vivant(i)) return;
            string c = arbre.Chemin(i);
            try { Process.Start("explorer.exe", "/select,\"" + c + "\""); }
            catch (Exception e) { Journal.Ecrire("Impossible d'ouvrir " + c + " : " + e.Message, "Erreur"); }
        }

        ContenuBoite Question(int i)
        {
            var info = ReglesEspace.De(arbre, i);
            bool corbeille = EstCorbeille(i), cle = disque.Amovible;
            var c = new ContenuBoite();
            string nom = U.Resume(arbre.Nom(i), 60);
            string combien = U.Taille(arbre.Octets(i)) + (arbre.EstDossier(i) ? " · " + Contenu(i) : "");
            if (corbeille)
            {
                c.Titre = "Vider la Corbeille ?";
                c.Niveau = "A";
                c.Blocs.Add(new[] { "Ce qui part", combien });
                c.Blocs.Add(new[] { "Ce qui se passe après", L.F("Tout ce que tu as supprimé sur {0} part pour de bon : on ne peut pas revenir en arrière. La place est libérée tout de suite.", disque.Lettre) });
            }
            else
            {
                c.Titre = L.F(cle ? "Supprimer « {0} » ?" : "Envoyer « {0} » à la Corbeille ?", nom);
                c.Niveau = cle ? "C" : info.Niveau == "A" ? "A" : null;
                if (info.Niveau == "A") c.Intro = info.Texte;
                c.Blocs.Add(new[] { "Ce qui part", arbre.Chemin(i) + "\n" + combien });
                c.Blocs.Add(new[] { "Ce qui se passe après", cle ? "Une clé USB n'a pas de Corbeille : c'est supprimé pour de bon, on ne peut pas revenir en arrière."
                                                                : "Tu peux le remettre depuis la Corbeille. La place n'est libérée que quand tu la vides." });
            }
            c.Danger = true;
            c.Choix.Add(new Choix("Annuler", MessageBoxResult.Cancel));
            c.Choix.Add(new Choix(corbeille ? "Vider la Corbeille" : cle ? "Supprimer" : "Envoyer à la Corbeille", MessageBoxResult.Yes) { Principal = true, Glyphe = "E74D" });
            return c;
        }

        void Supprimer(int i)
        {
            if (arbre == null || !arbre.Vivant(i) || supprime || enAnalyse) return;
            bool corbeille = EstCorbeille(i);
            if (!corbeille && ReglesEspace.De(arbre, i).Protege) return;
            if (Boite.Montrer(Question(i)) != MessageBoxResult.Yes) return;
            var a = arbre;
            string c = a.Chemin(i), nom = a.Nom(i), taille = U.Taille(a.Octets(i));
            bool d = a.EstDossier(i), cle = disque.Amovible;
            if (Programme.Simulation) { Toast.Montrer(L.F("Simulation : « {0} » serait parti, rien n'a été supprimé.", nom), null, Couleur, true); return; }
            supprime = true;
            MajFiche(); MajCompteur(); MajDisques();
            string err = null;
            long octets = a.Octets(i), gagne = 0;
            U.FondSta(delegate
            {
                long avant = LibreSur(disque.Racine);
                try { err = corbeille ? (ReglesEspace.ViderCorbeille(disque.Racine) ? null : "Windows a refusé") : ReglesEspace.Supprimer(c, d); }
                catch (Exception e) { err = e.Message; }
                gagne = Math.Max(0, LibreSur(disque.Racine) - avant);
            }, delegate
            {
                supprime = false;
                if (err == null)
                {
                    // Trop gros pour la Corbeille, ou Corbeille coupée sur ce disque : Windows l'a dit et l'a supprimé pour de bon. La place
                    // vraiment gagnée le montre.
                    bool definitif = cle || octets > 1 << 20 && gagne > octets / 2;
                    if (corbeille) taille = U.Taille(gagne);      // celle des autres comptes de ce PC reste
                    Journal.Ecrire(corbeille ? "Corbeille de " + disque.Lettre + " vidée (" + taille + ")." : (definitif ? "Supprimé : " : "Envoyé à la Corbeille : ") + c + " (" + taille + ").", "OK");
                    if (ReferenceEquals(a, arbre))
                    {
                        int parent = a.Parent(i);
                        if (corbeille) a.ViderCorbeille(); else a.Retirer(i, !definitif);
                        if (!a.Vivant(dossier)) dossier = parent;
                        choisi = -1;
                        MajLegende();
                        // La liste reste où elle était.
                        var sv = ListeVirtuelle.Defilement(ListeV);
                        double y = sv == null ? 0 : sv.VerticalOffset;
                        AfficherDossier();
                        if (sv != null && vue == Vue.Dossier) { ListeV.UpdateLayout(); sv.ScrollToVerticalOffset(y); }
                    }
                    Toast.Montrer(corbeille ? L.F("Corbeille vidée : {0} libérés.", taille) : definitif ? L.F("Supprimé : {0} libérés.", taille) : L.F("« {0} » est dans la Corbeille. Vide-la pour libérer {1}.", U.Resume(nom, 50), taille), null, Couleur, true);
                    LireDisques(null);
                }
                else if (err != "annulé")
                {
                    Journal.Ecrire("Pas supprimé : " + c + " : " + err, "Attention");
                    Toast.Montrer(L.F("« {0} » n'a pas pu être supprimé : {1}.", U.Resume(nom, 50), L.T(err.StartsWith("encore là") ? "un programme l'utilise peut-être encore" : err)), null, Couleur, false);
                }
                MajFiche(); MajCompteur(); MajDisques();
            });
        }
        static long LibreSur(string racine) { try { return new System.IO.DriveInfo(racine).TotalFreeSpace; } catch { return 0; } }

        // ===================== Captures et auto-test =====================
        // null : la racine, rien de choisi ; « choisi » : le plus gros dossier choisi ; « arbre » : lui et ses plus gros dossiers dépliés ;
        // « bloc » : un bloc de la carte choisi, l'arbre déplié jusqu'à lui ; « dossier » : le plus gros dossier ouvert ; « fichiers » :
        // les plus gros fichiers ; « extensions » : la 2e extension choisie ; « extension » : ses fichiers ; « type » : un type de la
        // légende ; « confirmer » : la question avant la Corbeille.
        public void PourCapture(string quoi)
        {
            if (arbre == null) return;
            if (quoi == null) { if (Recherche.Text.Length > 0) Recherche.Text = ""; Replier(); OuvrirDossier(arbre.R); choisi = -1; carte.Choisi = -1; AfficherDossier(); return; }
            var gros = arbre.Enfants(arbre.R).Where(x => arbre.EstDossier(x)).ToList();
            if (quoi == "choisi") Choisir(gros.First(), true);
            else if (quoi == "arbre")
            {
                int d = gros.First();
                for (int k = 0; k < 3; k++) { Basculer(d); d = arbre.Enfants(d).First(x => arbre.EstDossier(x)); }
                Choisir(d, true);
            }
            else if (quoi == "bloc") { int n; Choisir(arbre.PlusGros(-1, null, 60, out n).First(x => arbre.Parent(x) != arbre.R && arbre.Parent(arbre.Parent(x)) != arbre.R), true); }
            else if (quoi == "extensions" || quoi == "extension")
            {
                puceExtensions.IsChecked = true;
                ChoisirVue(Vue.Extensions);
                int x = ((LigneExtension)lignes[1]).X;
                if (quoi == "extension") OuvrirExtension(x); else ChoisirExtension(x);
            }
            else if (quoi == "dossier") { OuvrirDossier(gros.First()); Choisir(arbre.Enfants(dossier).Skip(1).First(), true); }
            else if (quoi == "fichiers") { puceFichiers.IsChecked = true; ChoisirVue(Vue.Fichiers); }
            else if (quoi == "type") { int t = Enumerable.Range(0, TypesFichiers.Autres).OrderByDescending(x => arbre.PlaceType[x]).Skip(1).First(); ChoisirType(t); }
            else if (quoi == "confirmer")
            {
                int n;
                int i = arbre.PlusGros(-1, null, 400, out n).FirstOrDefault(x => !ReglesEspace.De(arbre, x).Protege);
                if (i > 0) { Choisir(i, true); Boite.Construire(Question(i), null).Show(); }
            }
        }

        // Auto-test, sur un disque déjà lu : l'arbre se déplie et se replie, montre un bloc de la carte, et les extensions se rangent.
        public void Essai(ArbreDisque a, DisquePC d, Action<bool, string> verifier)
        {
            disque = d;
            disquesLus = true;
            arbre = a;
            FenetrePrincipale.Instance.Montrer(Cle);
            MajTout();
            OuvrirDossier(a.R);
            int avant = lignes.Count, gros = a.Enfants(a.R).First(x => SeDeplie(x)), dedans = Math.Min(MaxLignes, a.Enfants(gros).Count) + (a.Enfants(gros).Count > MaxLignes ? 1 : 0);
            var premiere = lignes[0];
            var t = Stopwatch.StartNew();
            Basculer(gros);
            long duree = t.ElapsedMilliseconds;
            int deplie = lignes.Count;
            Basculer(gros);
            verifier(deplie == avant + dedans && lignes.Count == avant && ReferenceEquals(premiere, lignes[0]) && duree < 500,
                     "espace disque : « " + a.Nom(gros) + " » déplié en " + duree + " ms (" + avant + " lignes, puis " + deplie + "), puis replié (" + lignes.Count + ")");

            // Deux blocs choisis sur la carte, l'un après l'autre : chaque fois, l'arbre s'ouvre jusqu'au bloc, et seulement jusqu'à lui.
            int n, rates = 0;
            var blocs = a.PlusGros(-1, null, 40, out n).Where(x => a.Parent(x) != a.R).ToList();
            foreach (int i in new[] { blocs.First(), blocs.Last() })
            {
                Choisir(i, true);
                int etages = 0;
                for (int k = a.Parent(i); k != a.R; k = a.Parent(k)) { etages++; if (!deplies.Contains(k)) rates++; }
                if (deplies.Count != etages || !lignes.OfType<LigneEspace>().Any(x => x.I == i)) rates++;
            }
            verifier(rates == 0, "espace disque : l'arbre se déplie jusqu'au bloc choisi (" + a.Chemin(blocs.Last()) + ")");

            ChoisirVue(Vue.Extensions);
            var ext = lignes.OfType<LigneExtension>().Select(x => a.Extensions[x.X]).ToList();
            bool ordre = ext.Count > 10 && Enumerable.Range(1, ext.Count - 1).All(k => ext[k].Place <= ext[k - 1].Place);
            ChoisirExtension(((LigneExtension)lignes[0]).X);
            verifier(ordre && fNom.Text.Length > 0 && carte.DureeDessin < 400, "espace disque : " + ext.Count + " lignes d'extensions, la première : " + fNom.Text + " (" + ext[0].Description + "), carte redessinée en " + carte.DureeDessin + " ms");
            Oublier();
            FenetrePrincipale.Instance.Montrer("Accueil");
        }
    }
}
