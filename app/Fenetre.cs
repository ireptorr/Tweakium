// Tweakium : fenêtre principale (barre latérale en couleur, pages, journal, messages éphémères).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Tweakium
{
    public class FenetrePrincipale
    {
        public static FenetrePrincipale Instance;
        int occupeMoteur, occupeScripts;
        string texteTelechargement;
        // Badge du bas : demandes du moteur + scripts cachés en cours + téléchargement d'ISO.
        void MajOccupation()
        {
            int n = occupeMoteur + occupeScripts + (texteTelechargement != null ? 1 : 0);
            // Ce qui a une barre de progression (menu de gauche, Progression.cs) n'a plus besoin du badge.
            bool barres = listeProgression != null && listeProgression.Occupee;
            badgeOccupe.Visibility = n > 0 && !barres ? Visibility.Visible : Visibility.Collapsed;
            if (texteTelechargement != null) texteOccupe.Text = L.T(texteTelechargement);
            else texteOccupe.Text = L.T(n > 1 ? "Travail en cours (" + n + ")…" : "Travail en cours…");
            badgeOccupe.ToolTip = texteOccupe.Text;
        }
        // Le moteur, un script ou un téléchargement travaille encore (on ne redémarre pas Tweakium au milieu).
        public bool Occupe { get { return occupeMoteur + occupeScripts > 0 || texteTelechargement != null; } }
        public Window Fenetre;
        public BarreTitre Barre;
        public readonly List<Page> Pages = new List<Page>();
        public Page Courante;
        Grid zonePages;
        StackPanel navigation;
        TextBlock chargement;
        Border badgeOccupe;
        TextBlock texteOccupe;
        ListeMenu listeProgression;
        double echelle = 1.0;
        bool catalogueCharge;

        public FenetrePrincipale()
        {
            Instance = this;
            // Les couleurs écrites dans Fenetre.xaml (en version Noir) deviennent des ressources partagées :
            // elles suivent le thème choisi, à chaud.
            string xaml;
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Fenetre.xaml"))
            using (var lecteur = new StreamReader(s, Encoding.UTF8)) xaml = lecteur.ReadToEnd();
            var couleurs = new HashSet<string>();
            xaml = Regex.Replace(xaml, "\\b(Background|Foreground|BorderBrush|Fill|Stroke|Value|CaretBrush|SelectionBrush)=\"#([0-9A-Fa-f]{6})\"", delegate (Match m)
            {
                string h = m.Groups[2].Value.ToUpperInvariant();
                couleurs.Add(h);
                return m.Groups[1].Value + "=\"{DynamicResource C" + h + "}\"";
            });
            // Textes écrits dans les modèles du XAML (sans nom pour les retrouver après) : traduits avant la lecture.
            foreach (string t in new[] { "Effacer la recherche (Échap)", "Effacer la recherche" })
                xaml = xaml.Replace("\"" + t + "\"", "\"" + System.Security.SecurityElement.Escape(L.T(t)) + "\"");
            Fenetre = (Window)XamlReader.Parse(xaml);
            // Icône de la fenêtre et de la barre des tâches lue dans le .exe : Windows garde sinon en cache l'ancienne icône d'un fichier du même nom.
            try
            {
                var flux = Assembly.GetExecutingAssembly().GetManifestResourceStream("Tweakium.ico");
                if (flux != null) Fenetre.Icon = System.Windows.Media.Imaging.BitmapFrame.Create(flux, System.Windows.Media.Imaging.BitmapCreateOptions.None, System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
            }
            catch (Exception e) { Programme.Trace("Icône : " + e.Message); }
            couleursXaml.AddRange(couleurs);
            PoserCouleursXaml();
            U.Fenetre = Fenetre;
            ChoixTheme();
            ChoixLangue();
            Apparence.Surveiller();
            Apparence.Change += QuandTheme;
            QuandTheme();
            zonePages = (Grid)Fenetre.FindName("ZonePages");
            DefilementMarges.Brancher(zonePages, delegate { return Courante; });   // molette dans les marges autour de la page
            navigation = (StackPanel)Fenetre.FindName("Navigation");
            ((TextBlock)Fenetre.FindName("TexteVersion")).Text = Programme.Version;
            if (Programme.Simulation) ((Border)Fenetre.FindName("BadgeSimulation")).Visibility = Visibility.Visible;
            foreach (string n in new[] { "TexteSimulation", "TexteJournal" })
            {
                var e = Fenetre.FindName(n) as UIElement;
                if (e != null) libellesMenu.Add(e);
                // Les textes écrits dans le XAML passent eux aussi par la traduction.
                var tb = e as TextBlock;
                if (tb != null) tb.Text = L.T(tb.Text);
            }
            foreach (string n in new[] { "BadgeSimulation", "BoutonReduire" })
            {
                var e = Fenetre.FindName(n) as FrameworkElement;
                if (e != null && e.ToolTip is string) e.ToolTip = L.T((string)e.ToolTip);
            }
            ((Button)Fenetre.FindName("BoutonReduire")).Click += delegate { ReduireMenu(!menuReduit); };
            // Barre de titre maison à la place de celle de Windows (BarreTitre.cs) : boutons en haut à droite, la bande du haut déplace la fenêtre.
            Barre = BarreTitre.Brancher(Fenetre, (Panel)Fenetre.FindName("BoutonsFenetre"), 48, 8, (FrameworkElement)Fenetre.FindName("ZoneTitre"));
            PanneauProfil.Init(Fenetre);
            Toast.Init((Grid)zonePages.Parent);
            BandeauMaj.Init((Grid)zonePages.Parent);   // « Une nouvelle version est disponible » (NouvelleVersion.cs)
            Notifications.Init(this);   // notifications de Windows quand tu n'es pas devant, icône près de l'horloge (Notifications.cs)
            VeilleNvidia.Init();        // nouveau pilote Nvidia, vérifié une fois par jour (VeilleNvidia.cs)
            PastilleBarre.Init();       // petit chiffre sur l'icône de Tweakium : nouvelle version, nouveau pilote

            // Journal en bas : s'ouvre tout seul en cas d'erreur ou d'avertissement.
            Journal.Boite = (TextBox)Fenetre.FindName("Journal");
            var zoneJournal = (Border)Fenetre.FindName("ZoneJournal");
            var boutonJournal = (RadioButton)Fenetre.FindName("BoutonJournal");
            Journal.SurAlerte = delegate { zoneJournal.Visibility = Visibility.Visible; boutonJournal.IsChecked = true; };
            boutonJournal.Click += delegate
            {
                bool ouvert = zoneJournal.Visibility == Visibility.Visible;
                zoneJournal.Visibility = ouvert ? Visibility.Collapsed : Visibility.Visible;
                boutonJournal.IsChecked = !ouvert;
            };

            // Petit badge « travail en cours » (le moteur travaille, la fenêtre reste libre).
            var badgeSim = (Border)Fenetre.FindName("BadgeSimulation");
            var pied = badgeSim.Parent as StackPanel;
            badgeOccupe = new Border();
            badgeOccupe.Background = Coul.P(Coul.Survol);
            badgeOccupe.BorderBrush = Coul.P(Coul.BordMoyen);
            badgeOccupe.BorderThickness = new Thickness(1);
            badgeOccupe.CornerRadius = new CornerRadius(8);
            badgeOccupe.Padding = new Thickness(12, 8, 12, 8);
            badgeOccupe.Margin = new Thickness(0, 0, 0, 8);
            badgeOccupe.Visibility = Visibility.Collapsed;
            var spo = U.Pile(Orientation.Horizontal);
            var go = U.Glyphe("E895", 12, Coul.Menu);
            go.Margin = new Thickness(0, 0, 8, 0);
            var rot = new RotateTransform();
            go.RenderTransformOrigin = new Point(0.5, 0.5);
            go.RenderTransform = rot;
            var anim = new System.Windows.Media.Animation.DoubleAnimation(0, 360, new Duration(TimeSpan.FromSeconds(1.2)));
            anim.RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever;
            rot.BeginAnimation(RotateTransform.AngleProperty, anim);
            texteOccupe = U.Texte("Travail en cours…", Coul.Menu, Police.Petit);
            libellesMenu.Add(texteOccupe);
            spo.Children.Add(go); spo.Children.Add(texteOccupe);
            badgeOccupe.Child = spo;
            if (pied != null) pied.Children.Insert(0, badgeOccupe);
            // Barres de progression de tout ce qui est en cours (téléchargements, ISO, clé USB, sauvegarde, winget…).
            listeProgression = new ListeMenu();
            listeProgression.Changee += MajOccupation;
            if (pied != null) pied.Children.Insert(0, listeProgression);
            Moteur.Occupation += delegate (int n) { occupeMoteur = n; MajOccupation(); };
            Silencieux.Occupation += delegate (int n) { occupeScripts = n; MajOccupation(); };
            Telechargements.Avancement += delegate (string texte) { texteTelechargement = texte; MajOccupation(); };

            chargement = U.Texte("Chargement du catalogue…", Coul.Discret, Police.Nom);
            chargement.HorizontalAlignment = HorizontalAlignment.Center;
            chargement.VerticalAlignment = VerticalAlignment.Center;
            zonePages.Children.Add(chargement);

            RestaurerPlace();
            if (menuReduit) ReduireMenu(true);
            Fenetre.Closing += delegate { EnregistrerPlace(); };
            Fenetre.PreviewKeyDown += Clavier;
            Fenetre.SourceInitialized += delegate { U.BarreSombre(Fenetre); };
            Fenetre.SizeChanged += delegate { Adapter(); };
            // Retour dans Tweakium (après un tour dans Paramètres ou un autre outil) : les états sont relus sur le PC,
            // et les pages ne bougent que si quelque chose a changé.
            Fenetre.Activated += delegate
            {
                if (catalogueCharge && !Statuts.Calcul && Direct.EnCours.Count == 0 && (DateTime.Now - Statuts.DernierCalcul).TotalSeconds > 5)
                    Statuts.Rafraichir(true);
            };
            Fenetre.ContentRendered += delegate { Programme.Ecran.Fermer(); Programme.Trace("fenêtre affichée"); if (!demarre) Demarrer(); };
            Statuts.Changes += delegate
            {
                foreach (var p in Pages) if (p.Construite) { try { p.Actualiser(); } catch (Exception e) { Programme.Trace("Actualiser " + p.Cle + " : " + e); } }
                MajNombres();
            };
            Selection.Changee += delegate { foreach (var p in Pages) if (p.Construite) { try { p.MajCompteur(); } catch { } } };
        }

        // Même interface quelle que soit la taille de l'écran : l'ensemble n'est réduit que légèrement (jamais sous 90 %).
        void Adapter()
        {
            var racine = Fenetre.Content as FrameworkElement;
            double l = Fenetre.ActualWidth;
            if (racine == null || l <= 0) return;
            double e = Math.Max(0.9, Math.Min(1.0, l / 1500.0));
            if (Math.Abs(e - echelle) < 0.005 && racine.LayoutTransform is ScaleTransform) return;
            echelle = e;
            racine.LayoutTransform = new ScaleTransform(e, e);
            if (Barre != null) Barre.Echelle(e);
        }

        // Lancé avec Windows (-Fond) : tout se prépare sans fenêtre (catalogue, pages, recherche de mise à jour, réglages
        // défaits) et Tweakium attend près de l'horloge. La fenêtre s'affiche au clic sur l'icône, sans tout refaire.
        public void DemarrerEnFond()
        {
            Notifications.CommencerEnFond();
            Demarrer();
        }

        bool demarre;
        void Demarrer()
        {
            demarre = true;
            Etat.LireFichier();
            ContenuIso.NettoyerAuDemarrage();
            U.Fond(Materiel.Detecter, delegate
            {
                Programme.Trace("matériel détecté");
                foreach (var p in Pages) if (p.Construite) { try { p.QuandMateriel(); } catch (Exception e) { Programme.Trace("QuandMateriel : " + e); } }
                if (catalogueCharge) Statuts.Rafraichir();
            });
            string cache = Cat.FichierCache;
            // Anciennes versions du catalogue : supprimées.
            try
            {
                string dossier = System.IO.Path.GetDirectoryName(cache);
                if (Directory.Exists(dossier))
                    foreach (string f in Directory.GetFiles(dossier, "catalogue-*"))
                        if (!string.Equals(f, cache, StringComparison.OrdinalIgnoreCase)) { try { File.Delete(f); } catch { } }
            }
            catch { }
            bool enCache = File.Exists(cache);
            if (enCache) ChargerCatalogue(cache, false);
            else chargement.Text = L.T("Préparation du catalogue (premier lancement de cette version, quelques secondes)…");
            Moteur.Demarrer(delegate (bool pret)
            {
                if (!pret)
                {
                    Journal.Ecrire("Le moteur PowerShell n'a pas pu démarrer : " + Moteur.Erreur + ". Les pages s'affichent, mais rien ne peut être appliqué. Détail : " + Programme.FichierTrace, "Erreur");
                    if (!enCache) chargement.Text = L.T("Le catalogue n'a pas pu être préparé : " + Moteur.Erreur);
                    return;
                }
                if (!enCache)
                {
                    Moteur.ExporterCatalogue(cache, delegate (bool ok)
                    {
                        if (ok) ChargerCatalogue(cache, true);
                        else chargement.Text = L.T("Le catalogue n'a pas pu être préparé : " + Moteur.Erreur) + "\n" + L.T("Détail : " + Programme.FichierTrace);
                    });
                }
            });
        }

        void ChargerCatalogue(string fichier, bool supprimerSiErreur)
        {
            bool ok = false;
            string erreur = null;
            U.Fond(delegate
            {
                try { ok = Cat.Charger(J.LireFichier(fichier)); }
                catch (Exception e) { erreur = e.Message; Programme.Trace("Catalogue illisible : " + e); }
            }, delegate
            {
                if (!ok)
                {
                    try { File.Delete(fichier); } catch { }
                    chargement.Text = L.T("Catalogue illisible (" + erreur + "). Relance Tweakium : il sera refait.");
                    return;
                }
                Programme.Trace("catalogue chargé : " + Cat.Reglages.Count + " réglages");
                catalogueCharge = true;
                CreerPages();
                Statuts.Rafraichir();
                Statuts.LireAppx();
            });
        }

        void CreerPages()
        {
            zonePages.Children.Remove(chargement);
            // Menu rangé en catégories qui se déplient (voir OrdreMenu) ; l'Accueil reste seul en haut.
            Ajouter(new PageAccueil(), null);
            foreach (var c in Categories) GroupeMenuDe(c[0]);   // catégories dans cet ordre, sous l'Accueil
            foreach (var th in Cat.Themes) Ajouter(th.Nom == PageExplorateur.Nom ? new PageExplorateur(th) : th.Nom == PageInterface.Nom ? new PageInterface(th) : new PageTheme(th), "Réglages");
            Ajouter(new PageServices(), "Réglages");
            Ajouter(new PageNvidia(), "Réglages");
            Ajouter(new PageNvidiaAvance(), "Réglages");
            Ajouter(new PageReseau(), "Réglages");
            Ajouter(new PageLogiciels(), "Logiciels");
            Ajouter(new PageDesinstaller(), "Logiciels");
            Ajouter(new PagePilotes(), "Logiciels");
            Ajouter(new PageReinstallation(), "Windows");
            Ajouter(new PageApres(), "Windows");
            var demarrage = new PageDemarrage();
            demarrage.TitreNav = "Programmes au démarrage";   // rangée dans Logiciels : à ne pas confondre avec « Alimentation et démarrage »
            Ajouter(demarrage, "Windows");
            Ajouter(new PageDiagnostic(), "Windows");
            Ajouter(new PageMesures(), "Windows");
            Ajouter(new PageMenu(), "Windows");
            Ajouter(new PageOutils(), "Windows");
            Ajouter(new PageNettoyage(), "Windows");
            Ajouter(new PageEspaceDisque(), "Windows");
            Ajouter(new PageCredits(), "Tweakium");
            Ajouter(new PageAPropos(), "Tweakium");
            RangerMenu();
            foreach (var g in groupesMenu) if (g.Libre && !repliees.Contains(g.Nom)) OuvrirGroupe(g, true);
            ReduireMenu(menuReduit);
            MajNombres();
            // Rouvre la page où tu étais la dernière fois (sinon l'Accueil).
            Montrer(pageAuDemarrage != null && PageDe(pageAuDemarrage) != null ? pageAuDemarrage : "Accueil");
            if (pastilleEnAttente != null) { Pastille(pastilleEnAttente[0], pastilleEnAttente[1]); pastilleEnAttente = null; }
            Programme.Trace("pages prêtes");
            if (Captures.Dossier != null) Captures.Lancer(this);
            if (AutoTest.Fichier != null) AutoTest.Lancer(this);
            Ameliorations.PagesPretes(this);   // profil donné au lancement, images de pages (Ameliorations.cs)
            Nouveautes.PagesPretes(this);      // premier lancement après une mise à jour : ce qui a changé (Nouveautes.cs)
            // Une fois tout affiché : lectures longues faites en arrière-plan à l'avance (menu clic droit).
            var m = new DispatcherTimer(DispatcherPriority.ApplicationIdle);
            m.Interval = TimeSpan.FromSeconds(2);
            m.Tick += delegate { m.Stop(); foreach (var p in Pages) { try { p.PreparerEnAvance(); } catch { } } };
            m.Start();
        }

        // ----- Menu de gauche : quelques grandes catégories qui se déplient (une catégorie dépliée d'un clic reste ouverte jusqu'à ce
        // que tu la replies ; Logiciels, Réinstaller Windows et Tweakium dépliées d'office), et un bouton en haut qui réduit le menu à une barre d'icônes. -----
        class GroupeMenu
        {
            public string Nom;
            public Button Entete;
            public StackPanel Enfants;
            public Border Icone, Signal;
            public TextBlock Chevron;
            public bool Ouvert;
            public bool Libre;   // dépliée d'office
            public bool ParToi;  // dépliée d'un clic : reste ouverte jusqu'à ce que tu la replies
        }
        readonly List<GroupeMenu> groupesMenu = new List<GroupeMenu>();
        readonly List<UIElement> libellesMenu = new List<UIElement>();   // textes cachés quand le menu est réduit
        bool menuReduit;
        // Petites catégories dépliées au lancement (repliables ; celles que tu replies le restent au prochain lancement).
        static readonly string[] DeplieesDeBase = { "Logiciels", "Réinstaller Windows", "Tweakium" };
        readonly HashSet<string> repliees = new HashSet<string>();
        static readonly string[][] Categories =
        {
            new[] { "Performances", "E945" }, new[] { "Confidentialité", "E72E" }, new[] { "Apparence", "E771" },
            new[] { "Système", "E770" }, new[] { "Diagnostic", "E9D9" }, new[] { "Logiciels", "E7B8" }, new[] { "Réinstaller Windows", "E777" }, new[] { "Tweakium", "E946" }
        };
        // Rubrique -> catégorie, dans l'ordre du menu. Une rubrique qui n'est pas dans la liste va dans « Système ».
        static readonly string[][] OrdreMenu =
        {
            new[] { "Jeu et performances", "Performances" }, new[] { "Graphismes", "Performances" }, new[] { "Nvidia", "Performances" }, new[] { "Nvidia avancé", "Performances" }, new[] { "Alimentation et démarrage", "Performances" }, new[] { "Carte réseau", "Performances" },
            new[] { "Confidentialité et réseau", "Confidentialité" }, new[] { "Confidentialité", "Confidentialité" }, new[] { "Réseau", "Confidentialité" }, new[] { "Navigateurs", "Confidentialité" },
            new[] { "Interface", "Apparence" }, new[] { "Explorateur Windows", "Apparence" }, new[] { "Menu clic droit", "Apparence" },
            new[] { "Nettoyage", "Système" }, new[] { "Espace disque", "Système" }, new[] { "Applis Windows", "Système" }, new[] { "Services", "Système" }, new[] { "Mises à jour", "Système" }, new[] { "Sécurité", "Système" }, new[] { "Outils", "Système" },
            new[] { "Diagnostic", "Diagnostic" }, new[] { "Mesures", "Diagnostic" },
            new[] { "Logiciels", "Logiciels" }, new[] { "Désinstaller", "Logiciels" }, new[] { "Démarrage", "Logiciels" }, new[] { "Pilotes", "Logiciels" },
            new[] { "Réinstallation", "Réinstaller Windows" }, new[] { "Après réinstallation", "Réinstaller Windows" },
            new[] { "Crédits", "Tweakium" }, new[] { "À propos", "Tweakium" }
        };
        static string CategorieDe(string cle)
        {
            foreach (var o in OrdreMenu) if (string.Equals(o[0], cle, StringComparison.OrdinalIgnoreCase)) return o[1];
            return "Système";
        }
        static int RangMenu(string cle)
        {
            for (int i = 0; i < OrdreMenu.Length; i++) if (string.Equals(OrdreMenu[i][0], cle, StringComparison.OrdinalIgnoreCase)) return i;
            return OrdreMenu.Length;
        }
        // Catégories du menu (nom, glyphe), dans l'ordre : l'Accueil s'en sert pour « Où en est ton PC ».
        public static string[][] CategoriesMenu { get { return Categories; } }

        // groupe : null pour l'Accueil (seul en haut du menu) ; sinon la catégorie vient de OrdreMenu.
        void Ajouter(Page p, string groupe)
        {
            string categorie = groupe == null ? null : CategorieDe(p.Cle);
            p.Groupe = categorie;
            Pages.Add(p);
            p.Grille.Visibility = Visibility.Collapsed;
            zonePages.Children.Add(p.Grille);
            // Entrée de navigation : pastille carrée de la couleur de la rubrique (glyphe foncé), puis le libellé.
            var rb = new RadioButton();
            var st = U.Style("Nav");
            if (st != null) rb.Style = st;
            var g = U.Grille("Auto", "*", "Auto", "Auto");
            if (!string.IsNullOrEmpty(p.Glyphe))
            {
                var ic = U.PastilleRubrique(p.Glyphe, Coul.Rubrique(p.Cle), 24, 7, 13);
                ic.Margin = new Thickness(0, 0, 10, 0);
                U.Cellule(g, ic, 0);
                p.PastilleNav = ic;
                PoserPastilleNav(p, false);
            }
            var lib = new TextBlock();
            lib.Text = L.T(p.TitreNav ?? p.Titre);
            lib.VerticalAlignment = VerticalAlignment.Center;
            lib.TextTrimming = TextTrimming.CharacterEllipsis;
            U.Cellule(g, lib, 1);
            var nb = new TextBlock();
            nb.FontSize = Police.Petit;
            nb.Foreground = Coul.P(Coul.Sous);
            nb.VerticalAlignment = VerticalAlignment.Center;
            nb.Margin = new Thickness(8, 0, 0, 0);
            U.Cellule(g, nb, 2);
            libellesMenu.Add(lib); libellesMenu.Add(nb);
            p.NombreNav = nb;
            // Infobulle de toute la ligne (le nom, et ce que compte le nombre : MajNombres), à droite du menu
            // pour ne pas cacher les lignes du dessous.
            rb.ToolTip = L.T(p.Titre);
            ToolTipService.SetPlacement(rb, PlacementMode.Right);
            ToolTipService.SetHorizontalOffset(rb, 8);
            System.Windows.Automation.AutomationProperties.SetName(rb, L.T(p.Titre));
            rb.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            rb.Content = g;
            // Un seul groupe pour tout le menu : sans lui, chaque catégorie gardait sa propre page cochée, et cliquer
            // une page déjà vue n'affichait plus rien (la surbrillance restait sur l'ancienne catégorie).
            rb.GroupName = "PagesDuMenu";
            rb.Checked += delegate { Afficher(p); };
            if (p.HorsMenu) rb.Visibility = Visibility.Collapsed;
            if (categorie == null) navigation.Children.Add(rb);
            else GroupeMenuDe(categorie).Enfants.Children.Add(rb);
            p.Nav = rb;
        }

        GroupeMenu GroupeMenuDe(string nom)
        {
            foreach (var x in groupesMenu) if (x.Nom == nom) return x;
            var gm = new GroupeMenu { Nom = nom, Libre = Array.IndexOf(DeplieesDeBase, nom) >= 0 };
            string glyphe = "E713";
            foreach (var c in Categories) if (c[0] == nom) glyphe = c[1];
            var b = new Button();
            var st = U.Style("NavGroupe");
            if (st != null) b.Style = st;
            b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            b.Margin = new Thickness(0, groupesMenu.Count == 0 ? 10 : 2, 0, 1);
            var ligne = U.Grille("Auto", "*", "Auto");
            // Icône de catégorie : carré arrondi au contour fin (les rubriques, elles, sont pleines de couleur).
            var ic = new Border();
            ic.Width = 24; ic.Height = 24;
            ic.CornerRadius = new CornerRadius(7);
            ic.BorderThickness = new Thickness(1.5);
            ic.BorderBrush = Coul.P(Coul.BordMoyen);
            var gl = U.Glyphe(glyphe, 12, Coul.Sous);
            gl.HorizontalAlignment = HorizontalAlignment.Center;
            ic.Child = gl;
            // Petit carré blanc sur l'icône quand une rubrique repliée a du nouveau (« Nouveau » sur À propos).
            var signal = new Border();
            signal.Width = 8; signal.Height = 8;
            signal.CornerRadius = new CornerRadius(2);
            signal.Background = Coul.P(Coul.Texte);
            signal.HorizontalAlignment = HorizontalAlignment.Right;
            signal.VerticalAlignment = VerticalAlignment.Top;
            signal.Margin = new Thickness(0, -3, -3, 0);
            signal.Visibility = Visibility.Collapsed;
            var zoneIcone = new Grid();
            zoneIcone.Margin = new Thickness(0, 0, 10, 0);
            zoneIcone.VerticalAlignment = VerticalAlignment.Center;
            zoneIcone.Children.Add(ic);
            zoneIcone.Children.Add(signal);
            var lib = U.Texte(nom, Coul.Texte, Police.Corps);
            lib.FontWeight = FontWeights.SemiBold;
            lib.TextWrapping = TextWrapping.NoWrap;
            lib.TextTrimming = TextTrimming.CharacterEllipsis;
            lib.VerticalAlignment = VerticalAlignment.Center;
            var chev = U.Glyphe("E76C", 10, Coul.Discret);
            chev.Margin = new Thickness(8, 0, 4, 0);
            U.Cellule(ligne, zoneIcone, 0); U.Cellule(ligne, lib, 1); U.Cellule(ligne, chev, 2);
            b.Content = ligne;
            b.ToolTip = L.T(nom);
            System.Windows.Automation.AutomationProperties.SetName(b, L.T(nom));
            var enfants = new StackPanel();
            enfants.Visibility = Visibility.Collapsed;
            enfants.Margin = new Thickness(14, 0, 0, 2);
            gm.Entete = b; gm.Enfants = enfants; gm.Icone = ic; gm.Signal = signal; gm.Chevron = chev;
            b.Click += delegate { gm.ParToi = !gm.Ouvert; OuvrirGroupe(gm, !gm.Ouvert); };
            libellesMenu.Add(lib); libellesMenu.Add(chev);
            navigation.Children.Add(b);
            navigation.Children.Add(enfants);
            groupesMenu.Add(gm);
            return gm;
        }

        // Rubriques rangées dans l'ordre du menu ; une catégorie vide ne s'affiche pas.
        void RangerMenu()
        {
            foreach (var gm in groupesMenu)
            {
                var tries = gm.Enfants.Children.OfType<RadioButton>().Select(r => new { R = r, P = Pages.FirstOrDefault(x => ReferenceEquals(x.Nav, r)) })
                    .OrderBy(x => x.P != null ? RangMenu(x.P.Cle) : int.MaxValue).Select(x => x.R).ToList();
                gm.Enfants.Children.Clear();
                foreach (var r in tries) gm.Enfants.Children.Add(r);
                gm.Entete.Visibility = tries.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        // Ouvre ou replie une catégorie ; les autres ne bougent pas.
        void OuvrirGroupe(GroupeMenu gm, bool ouvrir)
        {
            gm.Ouvert = ouvrir;
            gm.Enfants.Visibility = ouvrir ? Visibility.Visible : Visibility.Collapsed;
            gm.Chevron.Text = U.Chr(ouvrir ? "E70D" : "E76C");
            MajGroupes();
        }

        // La catégorie de la page affichée garde un contour de la couleur de la rubrique, même repliée.
        void MajGroupes()
        {
            foreach (var x in groupesMenu)
            {
                bool ici = Courante != null && Courante.Groupe == x.Nom;
                x.Icone.BorderBrush = ici ? Coul.Fixe(Coul.Rubrique(Courante.Cle)) : Coul.P(Coul.BordMoyen);
                var gl = x.Icone.Child as TextBlock;
                if (gl != null) gl.Foreground = Coul.P(ici ? Coul.Texte : Coul.Sous);
            }
        }

        public bool MenuReduit { get { return menuReduit; } }
        // Menu réduit : une barre d'icônes (les noms restent en info-bulle). Retenu au prochain lancement.
        public void ReduireMenu(bool reduire)
        {
            menuReduit = reduire;
            var vis = reduire ? Visibility.Collapsed : Visibility.Visible;
            var col = Fenetre.FindName("ColonneMenu") as ColumnDefinition;
            if (col != null) col.Width = new GridLength(reduire ? 70 : 280);
            var cadre = Fenetre.FindName("CadreMenu") as DockPanel;
            // Réduit : icônes dans une barre de 70 px ; l'ascenseur fin passe dans la marge de droite, sans toucher aux icônes.
            if (cadre != null) cadre.Margin = reduire ? new Thickness(14, 7, 6, 14) : new Thickness(16, 7, 16, 14);   // en-tête centré dans la barre de titre (48)
            var marque = Fenetre.FindName("MarqueMenu") as FrameworkElement;
            if (marque != null) marque.Visibility = vis;
            var bouton = Fenetre.FindName("BoutonReduire") as Button;
            if (bouton != null)
            {
                Grid.SetColumn(bouton, reduire ? 0 : 1);
                Grid.SetColumnSpan(bouton, reduire ? 2 : 1);
                bouton.HorizontalAlignment = reduire ? HorizontalAlignment.Center : HorizontalAlignment.Right;
                bouton.Margin = reduire ? new Thickness(0, 0, 8, 0) : new Thickness(0);
                bouton.ToolTip = L.T(reduire ? "Agrandir le menu (Ctrl+B)" : "Réduire le menu (Ctrl+B)");
                System.Windows.Automation.AutomationProperties.SetName(bouton, L.T(reduire ? "Agrandir le menu" : "Réduire le menu"));
            }
            var gr = Fenetre.FindName("GlypheReduire") as TextBlock;
            if (gr != null) gr.Text = U.Chr(reduire ? "E76C" : "E76B");
            foreach (var e in libellesMenu) e.Visibility = vis;
            if (listeProgression != null) listeProgression.Reduire(reduire);
            foreach (var gm in groupesMenu) gm.Enfants.Margin = new Thickness(reduire ? 0 : 14, 0, 0, 2);
            foreach (var p in Pages)
            {
                var g = p.Nav == null ? null : p.Nav.Content as Grid;
                if (g == null) continue;
                foreach (var b in g.Children.OfType<Border>().Where(y => Equals(y.Tag, "pastille"))) b.Visibility = vis;
            }
            Adapter();
        }

        // Captures : l'ascenseur du menu montré comme quand la souris est dessus (il est caché sinon).
        public void MontrerAscenseurMenu(bool oui)
        {
            var sv = Fenetre.FindName("DefileMenu") as ScrollViewer;
            if (sv == null) return;
            sv.ApplyTemplate();
            var barre = sv.Template == null ? null : sv.Template.FindName("PART_VerticalScrollBar", sv) as ScrollBar;
            if (barre == null) return;
            if (oui) barre.Opacity = 1; else barre.ClearValue(UIElement.OpacityProperty);
        }

        // Nombres à droite du menu : réglages de la page faits par Tweakium (PageReglages.NombreActuel).
        // Ce qu'ils comptent est dit dans l'infobulle de toute la ligne : seul le petit chiffre en avait une,
        // et personne ne tombait dessus.
        public void MajNombres()
        {
            foreach (var p in Pages)
            {
                if (p.NombreNav == null) continue;
                string n = "";
                try { n = p.NombreActuel() ?? ""; } catch { }
                p.NombreNav.Text = L.T(n);
                string info = string.IsNullOrEmpty(n) ? null : p.InfoNombre(n);
                if (p.Nav == null) continue;
                p.Nav.ToolTip = BulleMenu(p.Titre, info);
                System.Windows.Automation.AutomationProperties.SetName(p.Nav, L.T(p.Titre) + (info == null ? "" : " : " + L.T(info)));
            }
        }

        // Infobulle d'une ligne du menu : le nom de la page, puis ce que compte son nombre quand il y en a un.
        static object BulleMenu(string titre, string info)
        {
            if (string.IsNullOrEmpty(info)) return L.T(titre);
            var sp = new StackPanel();
            sp.MaxWidth = 320;
            sp.Children.Add(U.Gras(titre, Coul.Texte, Police.Nom));
            sp.Children.Add(U.Texte(info, Coul.Sous, Police.Corps, new Thickness(0, 2, 0, 0)));
            return sp;
        }

        public Page PageDe(string cle) { return Pages.FirstOrDefault(x => x.Cle == cle); }

        // ----- Clavier : Ctrl+F pour chercher, Échap pour effacer la recherche -----
        void Clavier(object s, KeyEventArgs e)
        {
            if (e.Key == Key.B && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                ReduireMenu(!menuReduit);
                e.Handled = true;
                return;
            }
            var p = Courante;
            if (p == null || p.Recherche == null) return;
            if (e.Key == Key.F && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                p.Recherche.Focus();
                p.Recherche.SelectAll();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape && (p.Recherche.IsKeyboardFocusWithin || p.Recherche.Text.Length > 0))
            {
                if (p.Recherche.Text.Length > 0) p.Recherche.Text = "";
                else Keyboard.ClearFocus();
                e.Handled = true;
            }
        }

        // ----- Petite pastille à droite d'une entrée du menu (ex. : « Nouveau » sur À propos) -----
        string[] pastilleEnAttente;
        public void Pastille(string cle, string texte)
        {
            var p = PageDe(cle);
            if (p == null || p.Nav == null) { pastilleEnAttente = new[] { cle, texte }; return; }
            var g = p.Nav.Content as Grid;
            if (g == null) return;
            foreach (var vieille in g.Children.OfType<Border>().Where(y => Equals(y.Tag, "pastille")).ToList()) g.Children.Remove(vieille);
            var gm = groupesMenu.FirstOrDefault(x => x.Nom == p.Groupe);
            if (gm != null) gm.Signal.Visibility = string.IsNullOrEmpty(texte) ? Visibility.Collapsed : Visibility.Visible;
            if (string.IsNullOrEmpty(texte)) return;
            // Pilule à bord fin, de la couleur du texte du bouton (lisible sur la pilule blanche aussi).
            var b = new Border();
            b.Tag = "pastille";
            b.BorderThickness = new Thickness(1);
            b.CornerRadius = new CornerRadius(6);
            b.Padding = new Thickness(8, 0, 8, 0);
            b.Margin = new Thickness(8, 0, 0, 0);
            b.VerticalAlignment = VerticalAlignment.Center;
            b.SetBinding(Border.BorderBrushProperty, new System.Windows.Data.Binding("Foreground") { Source = p.Nav });
            var tp = new TextBlock();
            tp.Text = L.T(texte);
            tp.FontSize = Police.Petit;
            b.Child = tp;
            if (menuReduit) b.Visibility = Visibility.Collapsed;
            U.Cellule(g, b, 3);
        }

        // ----- Thème : Système, Noir, Blanc, Bleu nuit (barre du haut) -----
        readonly Dictionary<string, RadioButton> boutonsTheme = new Dictionary<string, RadioButton>();
        public void ChoisirTheme(string nom)
        {
            RadioButton rb;
            if (boutonsTheme.TryGetValue(nom, out rb)) rb.IsChecked = true;
            else Apparence.Choisir(nom);
        }

        // En bas du menu : « Thème : Noir ». Un clic déplie les quatre choix juste au-dessus.
        void ChoixTheme()
        {
            var zone = (StackPanel)Fenetre.FindName("ChoixTheme");
            if (zone == null) return;
            var choix = new StackPanel();
            choix.Visibility = Visibility.Collapsed;
            choix.Margin = new Thickness(0, 0, 0, 4);
            var bouton = new Button();
            var stb = U.Style("BoutonLien");
            if (stb != null) bouton.Style = stb;
            bouton.HorizontalAlignment = HorizontalAlignment.Stretch;
            bouton.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            bouton.Padding = new Thickness(8, 8, 8, 8);
            bouton.Margin = new Thickness(0, 0, 0, 2);
            var ligne = U.Grille("Auto", "*", "Auto");
            var ic = U.Glyphe("E790", 14, Coul.Sous);
            ic.Width = 26; ic.Margin = new Thickness(4, 0, 8, 0); ic.TextAlignment = TextAlignment.Center;
            var lib = U.Texte("", Coul.Sous, Police.Corps);
            lib.VerticalAlignment = VerticalAlignment.Center;
            var fleche = U.Glyphe("E70E", 10, Coul.Discret);
            U.Cellule(ligne, ic, 0); U.Cellule(ligne, lib, 1); U.Cellule(ligne, fleche, 2);
            libellesMenu.Add(lib); libellesMenu.Add(fleche);
            bouton.Content = ligne;
            Action majLibelle = delegate { lib.Text = L.T("Thème : " + Apparence.Choisi); };
            majLibelle();
            bouton.ToolTip = L.T("Changer les couleurs de Tweakium");
            bouton.Click += delegate
            {
                bool ouvrir = choix.Visibility != Visibility.Visible;
                choix.Visibility = ouvrir ? Visibility.Visible : Visibility.Collapsed;
                fleche.Text = U.Chr(ouvrir ? "E70D" : "E70E");
            };
            foreach (string nom in Apparence.Choix)
            {
                var rb = new RadioButton();
                var st = U.Style("Nav");
                if (st != null) rb.Style = st;
                rb.GroupName = "Theme";
                var c = U.Pile(Orientation.Horizontal);
                var n = Nuancier(nom);
                ((FrameworkElement)n).Margin = new Thickness(10, 0, 16, 0);
                c.Children.Add(n);
                var t = new TextBlock();
                t.Text = L.T(nom);
                t.VerticalAlignment = VerticalAlignment.Center;
                c.Children.Add(t);
                libellesMenu.Add(t);
                rb.Content = c;
                rb.ToolTip = L.T(nom == "Système" ? "Comme Windows : clair ou sombre selon Paramètres > Personnalisation > Couleurs" : "Thème " + nom.ToLowerInvariant());
                rb.IsChecked = nom == Apparence.Choisi;
                string pris = nom;
                rb.Checked += delegate
                {
                    U.Proteger(delegate { Apparence.Choisir(pris); });
                    majLibelle();
                    choix.Visibility = Visibility.Collapsed;
                    fleche.Text = U.Chr("E70E");
                };
                boutonsTheme[nom] = rb;
                choix.Children.Add(rb);
            }
            zone.Children.Add(choix);
            zone.Children.Add(bouton);
        }

        // ----- Langue : sous le thème, même présentation. Changer de langue relance Tweakium (tout est refait dans la nouvelle langue). -----
        void ChoixLangue()
        {
            var zone = (StackPanel)Fenetre.FindName("ChoixTheme");
            if (zone == null) return;
            var choix = new StackPanel();
            choix.Visibility = Visibility.Collapsed;
            choix.Margin = new Thickness(0, 0, 0, 4);
            var bouton = new Button();
            var stb = U.Style("BoutonLien");
            if (stb != null) bouton.Style = stb;
            bouton.HorizontalAlignment = HorizontalAlignment.Stretch;
            bouton.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            bouton.Padding = new Thickness(8, 8, 8, 8);
            bouton.Margin = new Thickness(0, 0, 0, 2);
            var ligne = U.Grille("Auto", "*", "Auto");
            var ic = U.Glyphe("E774", 14, Coul.Sous);
            ic.Width = 26; ic.Margin = new Thickness(4, 0, 8, 0); ic.TextAlignment = TextAlignment.Center;
            // « Langue : » est toujours suivi du nom de la langue dans sa propre langue (English, Español…).
            var lib = U.Texte(L.F("Langue : {0}", L.Nom(L.Code)), Coul.Sous, Police.Corps);
            lib.VerticalAlignment = VerticalAlignment.Center;
            var fleche = U.Glyphe("E70E", 10, Coul.Discret);
            U.Cellule(ligne, ic, 0); U.Cellule(ligne, lib, 1); U.Cellule(ligne, fleche, 2);
            libellesMenu.Add(lib); libellesMenu.Add(fleche);
            bouton.Content = ligne;
            bouton.ToolTip = L.T("Changer la langue de Tweakium (il se relance)");
            System.Windows.Automation.AutomationProperties.SetName(bouton, L.T("Langue"));
            bouton.Click += delegate
            {
                bool ouvrir = choix.Visibility != Visibility.Visible;
                choix.Visibility = ouvrir ? Visibility.Visible : Visibility.Collapsed;
                fleche.Text = U.Chr(ouvrir ? "E70D" : "E70E");
            };
            RadioButton actuel = null;
            foreach (var l in L.Langues)
            {
                var rb = new RadioButton();
                var st = U.Style("Nav");
                if (st != null) rb.Style = st;
                rb.GroupName = "Langue";
                var c = U.Pile(Orientation.Horizontal);
                // Code de la langue dans un petit carré (pas de drapeau : une langue n'est pas un pays).
                var code = new Border();
                code.Width = 22; code.Height = 16; code.CornerRadius = new CornerRadius(2);
                code.BorderThickness = new Thickness(1); code.BorderBrush = Coul.P(Coul.BordFort);
                code.Margin = new Thickness(8, 0, 12, 0); code.VerticalAlignment = VerticalAlignment.Center;
                var tc = new TextBlock();
                tc.Text = l[0].ToUpperInvariant(); tc.FontSize = 9.5; tc.FontWeight = FontWeights.SemiBold;
                tc.HorizontalAlignment = HorizontalAlignment.Center; tc.VerticalAlignment = VerticalAlignment.Center;
                code.Child = tc;
                c.Children.Add(code);
                var t = new TextBlock();
                t.Text = l[1];
                t.VerticalAlignment = VerticalAlignment.Center;
                c.Children.Add(t);
                libellesMenu.Add(t);
                rb.Content = c;
                rb.ToolTip = l[1];
                rb.IsChecked = l[0] == L.Code;
                if (l[0] == L.Code) actuel = rb;
                string pris = l[0];
                rb.Checked += delegate
                {
                    if (pris == L.Code) return;
                    if (occupeMoteur + occupeScripts > 0 || texteTelechargement != null)
                    {
                        Toast.Montrer("Attends la fin du travail en cours pour changer de langue.", null, null, false);
                        if (actuel != null) actuel.IsChecked = true;
                        return;
                    }
                    L.Enregistrer(pris);
                    L.Relancer = true;
                    Fenetre.Close();
                };
                choix.Children.Add(rb);
            }
            zone.Children.Add(choix);
            zone.Children.Add(bouton);
        }

        // Petit carré aux couleurs du thème (fixes : il montre le thème, il ne le suit pas).
        static UIElement Nuancier(string nom)
        {
            var b = new Border();
            b.Width = 14; b.Height = 14;
            b.CornerRadius = new CornerRadius(2);
            b.BorderThickness = new Thickness(1);
            b.VerticalAlignment = VerticalAlignment.Center;
            switch (nom)
            {
                case "Noir": b.Background = Coul.Fixe("#050505"); b.BorderBrush = Coul.Fixe(Coul.BordFort); break;
                case "Blanc": b.Background = Coul.Fixe("#FFFFFF"); b.BorderBrush = Coul.Fixe("#A3A3A3"); break;
                case "Bleu nuit": b.Background = Coul.Fixe("#131D34"); b.BorderBrush = Coul.Fixe("#5A6B91"); break;
                default:
                    var moitie = new LinearGradientBrush();
                    moitie.StartPoint = new Point(0, 0); moitie.EndPoint = new Point(1, 1);
                    moitie.GradientStops.Add(new GradientStop(Coul.C("#FFFFFF"), 0));
                    moitie.GradientStops.Add(new GradientStop(Coul.C("#FFFFFF"), 0.5));
                    moitie.GradientStops.Add(new GradientStop(Coul.C("#050505"), 0.5));
                    moitie.GradientStops.Add(new GradientStop(Coul.C("#050505"), 1));
                    moitie.Freeze();
                    b.Background = moitie; b.BorderBrush = Coul.Fixe("#8F8F8F");
                    break;
            }
            return b;
        }

        // Couleurs de Fenetre.xaml : des pinceaux à elles (WPF fige ceux qu'utilisent les styles et les modèles),
        // remplacés à chaque changement de thème ; les références « DynamicResource » suivent toutes seules.
        readonly List<string> couleursXaml = new List<string>();
        void PoserCouleursXaml()
        {
            foreach (string hx in couleursXaml)
            {
                var p = new SolidColorBrush(Coul.T("#" + hx));
                p.Freeze();
                Fenetre.Resources["C" + hx] = p;
            }
        }

        // Ce que les pinceaux partagés ne couvrent pas : couleurs de Fenetre.xaml, ombre du panneau des profils.
        void QuandTheme()
        {
            PoserCouleursXaml();
            var pp = Fenetre.FindName("PanneauProfil") as Border;
            var ombre = pp != null ? pp.Effect as DropShadowEffect : null;
            if (ombre != null) ombre.Opacity = Apparence.Clair ? 0.18 : 0.55;
        }

        // ----- Taille, place de la fenêtre et dernière page : retenues d'un lancement à l'autre -----
        static string FichierFenetre { get { return System.IO.Path.Combine(Programme.Dossier, "fenetre.txt"); } }
        string pageAuDemarrage;

        void RestaurerPlace()
        {
            try
            {
                if (!File.Exists(FichierFenetre)) return;
                var v = new Dictionary<string, string>();
                foreach (string l in File.ReadAllLines(FichierFenetre, System.Text.Encoding.UTF8))
                {
                    int i = l.IndexOf('=');
                    if (i > 0) v[l.Substring(0, i).Trim()] = l.Substring(i + 1).Trim();
                }
                string page;
                if (v.TryGetValue("Page", out page) && page.Length > 0) pageAuDemarrage = page;
                string reduit;
                menuReduit = v.TryGetValue("MenuReduit", out reduit) && reduit == "1";
                string replie;
                if (v.TryGetValue("MenuReplie", out replie))
                    foreach (string n in replie.Split(';')) if (n.Trim().Length > 0) repliees.Add(n.Trim());
                string sections;
                if (v.TryGetValue("SectionsRepliees", out sections)) Repli.Lire(sections);
                double x, y, w, h;
                if (!Nombre(v, "X", out x) || !Nombre(v, "Y", out y) || !Nombre(v, "Largeur", out w) || !Nombre(v, "Hauteur", out h)) return;
                // Seulement si la fenêtre retombe sur un écran branché (sinon : place par défaut, agrandie).
                double gauche = SystemParameters.VirtualScreenLeft, haut = SystemParameters.VirtualScreenTop;
                double droite = gauche + SystemParameters.VirtualScreenWidth, bas = haut + SystemParameters.VirtualScreenHeight;
                if (w < Fenetre.MinWidth || h < Fenetre.MinHeight || x + 120 > droite || x + w - 120 < gauche || y < haut - 8 || y + 40 > bas) return;
                string agrandie;
                v.TryGetValue("Agrandie", out agrandie);
                Fenetre.WindowStartupLocation = WindowStartupLocation.Manual;
                Fenetre.WindowState = WindowState.Normal;
                Fenetre.Left = x; Fenetre.Top = y; Fenetre.Width = w; Fenetre.Height = h;
                // Agrandie : sur l'écran où elle était (Left/Top placés avant).
                if (agrandie != "0") Fenetre.WindowState = WindowState.Maximized;
            }
            catch (Exception e) { Programme.Trace("Place de la fenêtre non reprise : " + e.Message); }
        }

        static bool Nombre(Dictionary<string, string> v, string cle, out double n)
        {
            n = 0;
            string t;
            return v.TryGetValue(cle, out t) && double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out n) && !double.IsNaN(n) && !double.IsInfinity(n);
        }

        void EnregistrerPlace()
        {
            try
            {
                Rect r = Fenetre.WindowState == WindowState.Normal ? new Rect(Fenetre.Left, Fenetre.Top, Fenetre.ActualWidth, Fenetre.ActualHeight) : Fenetre.RestoreBounds;
                if (r.IsEmpty || r.Width <= 0 || r.Height <= 0) return;
                var ci = CultureInfo.InvariantCulture;
                File.WriteAllLines(FichierFenetre, new[]
                {
                    "X=" + Math.Round(r.Left).ToString(ci), "Y=" + Math.Round(r.Top).ToString(ci),
                    "Largeur=" + Math.Round(r.Width).ToString(ci), "Hauteur=" + Math.Round(r.Height).ToString(ci),
                    "Agrandie=" + (Fenetre.WindowState == WindowState.Normal ? "0" : "1"),
                    "Page=" + (Courante != null ? Courante.Cle : ""),
                    "MenuReduit=" + (menuReduit ? "1" : "0"),
                    "MenuReplie=" + string.Join(";", groupesMenu.Count > 0 ? groupesMenu.Where(g => g.Libre && !g.Ouvert).Select(g => g.Nom).ToArray() : repliees.ToArray()),
                    "SectionsRepliees=" + Repli.Texte()
                }, System.Text.Encoding.UTF8);
            }
            catch (Exception e) { Programme.Trace("Place de la fenêtre non enregistrée : " + e.Message); }
        }

        public void Montrer(string cle)
        {
            var p = PageDe(cle);
            if (p == null) return;
            if (p.Nav.IsChecked == true) Afficher(p);
            else p.Nav.IsChecked = true;
        }

        // Menu calme : glyphe de la couleur de la rubrique sans fond pour les pages fermées, carré plein seulement
        // pour la page ouverte (avant : jusqu'à 12 carrés pleins de couleur visibles en même temps).
        static void PoserPastilleNav(Page p, bool ouverte)
        {
            var b = p.PastilleNav;
            if (b == null) return;
            string c = Coul.Rubrique(p.Cle);
            b.Background = ouverte ? (Brush)Coul.Fixe(c) : Brushes.Transparent;
            var gl = b.Child as TextBlock;
            if (gl != null) gl.Foreground = ouverte ? Coul.Fixe(Coul.Encre) : Coul.P(c);
        }

        void Afficher(Page p)
        {
            foreach (var x in Pages) if (!ReferenceEquals(x, p)) x.Grille.Visibility = Visibility.Collapsed;
            foreach (var x in Pages) PoserPastilleNav(x, ReferenceEquals(x, p));
            Courante = p;
            GroupeMenu gmp = groupesMenu.FirstOrDefault(x => x.Nom == p.Groupe);
            // Une catégorie ouverte toute seule (en arrivant sur une de ses pages) se replie quand tu vas ailleurs ;
            // celles que tu as dépliées toi-même restent ouvertes jusqu'à ce que tu les replies.
            foreach (var x in groupesMenu) if (!x.Libre && !x.ParToi && x.Ouvert && !ReferenceEquals(x, gmp)) OuvrirGroupe(x, false);
            if (gmp != null && !gmp.Ouvert) OuvrirGroupe(gmp, true); else MajGroupes();
            if (!p.Construite)
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                p.Construire();
                Programme.Trace("page « " + p.Cle + " » prête en " + sw.ElapsedMilliseconds + " ms");
            }
            p.Grille.Visibility = Visibility.Visible;
            Adapter();
            try { p.Affichee(); } catch (Exception e) { Programme.Trace("Affichee : " + e); }
        }

        public void ToutActualiser()
        {
            foreach (var p in Pages) if (p.Construite) { try { p.Actualiser(); p.MajCompteur(); } catch (Exception e) { Programme.Trace(e.ToString()); } }
        }
        public void FiltresChanges()
        {
            foreach (var p in Pages) if (p.Construite) { try { p.QuandMateriel(); } catch (Exception e) { Programme.Trace(e.ToString()); } }
        }
    }

    // ----- Une page : titre, recherche et filtres, contenu, barre de boutons en bas -----
    public abstract class Page
    {
        public string Cle, Titre, SousTitre, Glyphe, Nombre;
        public string Groupe, TitreNav;     // groupe du menu de gauche ; libellé du menu s'il diffère du titre
        public bool HorsMenu;               // page sans entrée dans le menu de gauche (ouverte par un bouton d'une autre page)
        public TextBlock NombreNav;
        public Border PastilleNav;          // carré de la rubrique dans le menu de gauche (plein seulement pour la page ouverte)
        public bool SansDetail = true;      // (ancien panneau de droite, retiré : gardé pour compatibilité)
        public bool SansEntete;             // true = la page fait son propre en-tête (Accueil)
        public bool AvecRecherche, AvecFiltres, Virtuelle;
        public bool AvecLegende;            // pages de réglages : légende du risque à la place des filtres
        public string Couleur { get { return Coul.Rubrique(Cle); } }
        public Grid Grille = new Grid();
        public RadioButton Nav;
        public bool Construite;
        public TextBox Recherche;
        public string Filtre = "Tous";
        public Border Barre;
        public WrapPanel Boutons;
        public TextBlock Compteur;
        public StackPanel Liste;            // pages simples : contenu dans un StackPanel qui défile
        public ScrollViewer Defile;
        public ListeObservable Elements;    // pages virtualisées
        public ItemsControl ListeV;

        public string TexteRecherche { get { return Recherche == null ? "" : Recherche.Text.Trim(); } }

        // Nombre affiché à droite dans le menu (vide = rien), et son infobulle.
        public virtual string NombreActuel() { return Nombre; }
        public virtual string InfoNombre(string n) { return n; }

        public void Construire()
        {
            Construite = true;
            U.Lignes(Grille, "Auto", "Auto", "*", "Auto");
            // En-tête : grand carré de la couleur de la rubrique, titre, et une phrase qui dit à quoi sert la page.
            var entete = new StackPanel();
            var titre = U.Titre(Titre, Police.Page);
            var ligneTitre = U.Grille("Auto", "*");
            if (!string.IsNullOrEmpty(Glyphe))
            {
                var ic = U.PastilleRubrique(Glyphe, Couleur, 54, 12, 26);
                ic.Margin = new Thickness(0, 0, 18, 0);
                ic.VerticalAlignment = VerticalAlignment.Center;
                U.Cellule(ligneTitre, ic, 0);
            }
            var pileTitre = new StackPanel();
            pileTitre.VerticalAlignment = VerticalAlignment.Center;
            pileTitre.Children.Add(titre);
            if (!string.IsNullOrEmpty(SousTitre))
            {
                var st = U.Texte(SousTitre, Coul.Sous, Police.Nom, new Thickness(0, 4, 0, 0));
                st.LineHeight = 21;
                st.MaxWidth = 900;
                st.HorizontalAlignment = HorizontalAlignment.Left;
                pileTitre.Children.Add(st);
            }
            U.Cellule(ligneTitre, pileTitre, 1);
            ligneTitre.Margin = new Thickness(0, 0, 0, 22);
            entete.Children.Add(ligneTitre);
            if (SansEntete) entete.Visibility = Visibility.Collapsed;
            U.Rang(Grille, entete, 0);

            var outils = new DockPanel();
            outils.Margin = new Thickness(0, 0, 0, 12);
            if (AvecRecherche)
            {
                Recherche = new TextBox();
                var st = U.Style("Recherche");
                if (st != null) Recherche.Style = st;
                Recherche.Tag = L.T("Rechercher…  (Ctrl+F)");
                Recherche.Width = 320; Recherche.Height = 38;
                var minuteur = new DispatcherTimer();
                minuteur.Interval = TimeSpan.FromMilliseconds(90);
                minuteur.Tick += delegate { minuteur.Stop(); U.Proteger(QuandFiltre); };
                Recherche.TextChanged += delegate { minuteur.Stop(); minuteur.Start(); };
                DockPanel.SetDock(Recherche, Dock.Left);
                outils.Children.Add(Recherche);
            }
            if (AvecLegende)
            {
                // Légende du risque (remplace les filtres) : le risque se lit en texte, avec un petit carré de couleur.
                var leg = new WrapPanel();
                leg.Margin = new Thickness(18, 0, 0, 0);
                leg.VerticalAlignment = VerticalAlignment.Center;
                // Trois mots courts ; ce qu'ils veulent dire est dans l'infobulle.
                foreach (var f in new[] { new[] { "S", "Sans risque", "Sans risque : c'est fait tout de suite." }, new[] { "A", "Prudence", "Prudence : je te demande avant" }, new[] { "C", "Risqué", "Risqué : je te demande avant, jamais activé d'office" } })
                {
                    var sp = U.Pile(Orientation.Horizontal);
                    sp.Margin = new Thickness(0, 4, 18, 4);
                    sp.Background = Brushes.Transparent;
                    sp.ToolTip = L.T(f[2]);
                    var carre = new Border();
                    carre.Width = 9; carre.Height = 9; carre.CornerRadius = new CornerRadius(2);
                    carre.Background = Coul.P(Coul.Niveau(f[0]));
                    carre.Margin = new Thickness(0, 1, 8, 0);
                    carre.VerticalAlignment = VerticalAlignment.Center;
                    sp.Children.Add(carre);
                    sp.Children.Add(U.Texte(f[1], Coul.Sous, Police.Corps));
                    leg.Children.Add(sp);
                }
                outils.Children.Add(leg);
            }
            else if (AvecFiltres)
            {
                var puces = U.Pile(Orientation.Horizontal);
                puces.Margin = new Thickness(12, 0, 0, 0);
                puces.VerticalAlignment = VerticalAlignment.Center;
                string groupe = "Filtre" + Guid.NewGuid().ToString("N");
                foreach (var f in new[] { new[] { "Tous", "Tous", Coul.Sous }, new[] { "S", "Sûr", Coul.Vert }, new[] { "A", "Attention", Coul.Orange }, new[] { "C", "Risqué", Coul.Rouge } })
                {
                    var rb = new RadioButton();
                    var st = U.Style("Puce");
                    if (st != null) rb.Style = st;
                    rb.GroupName = groupe;
                    var sp = U.Pile(Orientation.Horizontal);
                    if (f[0] != "Tous")
                    {
                        var pt = new Border();
                        pt.Width = 8; pt.Height = 8; pt.CornerRadius = new CornerRadius(2); pt.Background = Coul.P(f[2]); pt.Margin = new Thickness(0, 0, 8, 0); pt.VerticalAlignment = VerticalAlignment.Center;
                        sp.Children.Add(pt);
                    }
                    var lib = new TextBlock();
                    lib.Text = L.T(f[1]); lib.FontSize = Police.Petit;
                    sp.Children.Add(lib);
                    rb.Content = sp;
                    if (f[0] == "Tous") rb.IsChecked = true;
                    string niveau = f[0];
                    rb.Checked += delegate { Filtre = niveau; U.Proteger(QuandFiltre); };
                    puces.Children.Add(rb);
                }
                outils.Children.Add(puces);
            }
            else outils.Children.Add(new Border());
            if (!AvecRecherche && !AvecFiltres && !AvecLegende) outils.Visibility = Visibility.Collapsed;
            U.Rang(Grille, outils, 1);

            if (Virtuelle)
            {
                Elements = new ListeObservable();
                ListeV = ListeVirtuelle.Creer(Elements);
                U.Rang(Grille, ListeV, 2);
            }
            else
            {
                Defile = new ScrollViewer();
                Defile.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
                Defile.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
                Liste = new StackPanel();
                Liste.Margin = new Thickness(0, 0, 10, 0);
                Defile.Content = Liste;
                U.Rang(Grille, Defile, 2);
            }

            Barre = new Border();
            Barre.Margin = new Thickness(0, 14, 0, 0);
            Barre.Padding = new Thickness(18, 10, 12, 10);
            Barre.CornerRadius = new CornerRadius(12);
            Barre.Background = Coul.P(Coul.Carte);
            Barre.BorderBrush = Coul.P(Coul.Bord);
            Barre.BorderThickness = new Thickness(1);
            // Le compteur garde tout son texte (« 59 logiciels installés · 23,4 Go ») : c'est l'information de la barre.
            // Les boutons prennent la place qui reste et passent à la ligne quand elle manque (dans une colonne Auto,
            // un WrapPanel ne passe jamais à la ligne et rognait le compteur).
            var dock = new DockPanel();
            dock.LastChildFill = true;
            Compteur = U.Texte("", Coul.Sous, Police.Petit);
            Compteur.VerticalAlignment = VerticalAlignment.Center;
            Compteur.TextWrapping = TextWrapping.NoWrap;
            Compteur.TextTrimming = TextTrimming.CharacterEllipsis;
            Compteur.MaxWidth = 460;   // garde-fou pour une très longue traduction
            Compteur.Margin = new Thickness(0, 0, 12, 0);
            Boutons = new WrapPanel();
            Boutons.HorizontalAlignment = HorizontalAlignment.Right;
            Boutons.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(Compteur, Dock.Left);
            dock.Children.Add(Compteur); dock.Children.Add(Boutons);
            Barre.Child = dock;
            Barre.Visibility = Visibility.Collapsed;
            U.Rang(Grille, Barre, 3);

            try { Remplir(); }
            catch (Exception e)
            {
                Journal.Ecrire("Erreur à l'ouverture de la page " + Cle + " : " + e.Message, "Erreur");
                Programme.Trace(e.ToString());
            }
            try { MajCompteur(); } catch { }
        }

        protected abstract void Remplir();
        public virtual void QuandFiltre() { }
        public virtual void QuandMateriel() { }
        public virtual void MajCompteur() { }
        public virtual void Actualiser() { }
        public virtual void Affichee() { }
        public virtual void PreparerEnAvance() { }

        public void AjouterBouton(Button b)
        {
            b.Margin = new Thickness(8, 4, 0, 4);
            Boutons.Children.Add(b);
            Barre.Visibility = Visibility.Visible;
        }

        // Titre de section dans une page simple.
        public StackPanel Section(string texte, string glyphe)
        {
            var sp = (StackPanel)new ElemSection(texte, glyphe).Visuel;
            Liste.Children.Add(sp);
            return sp;
        }
    }

    // ----- Explication d'un élément : dans une infobulle sur sa ligne (le panneau de droite est retiré) -----
    public static class Detail
    {
        public static string[] P(string texte, string couleur) { return new[] { texte, couleur }; }

        // L'infobulle n'est construite qu'à son ouverture : une liste de 300 lignes reste rapide.
        public static void InfoBulle(FrameworkElement cible, string titre, Func<UIElement> fabrique)
        {
            cible.ToolTip = string.IsNullOrEmpty(titre) ? "…" : titre;
            ToolTipService.SetShowDuration(cible, 60000);
            ToolTipService.SetInitialShowDelay(cible, 500);
            cible.ToolTipOpening += delegate
            {
                try { var v = fabrique(); if (v != null) cible.ToolTip = v; }
                catch (Exception e) { Programme.Trace("Infobulle : " + e.Message); }
            };
        }

        // Contenu d'une infobulle : titre, étiquettes, texte, risque, détails techniques.
        public static UIElement Carte(string titre, IEnumerable<string[]> pastilles, string texte, string risque, string extra)
        {
            var sp = new StackPanel();
            sp.MaxWidth = 460;
            sp.Margin = new Thickness(2, 4, 2, 4);
            sp.Children.Add(U.Gras(titre ?? "", Coul.Texte, Police.Nom));
            if (pastilles != null)
            {
                var w = new WrapPanel();
                w.Margin = new Thickness(0, 6, 0, 0);
                foreach (var x in pastilles) if (x != null && x.Length >= 2) w.Children.Add(U.Pastille(x[0], x[1]));
                if (w.Children.Count > 0) sp.Children.Add(w);
            }
            if (!string.IsNullOrEmpty(texte)) { var t = U.Texte(texte, Coul.Sous, Police.Petit, new Thickness(0, 6, 0, 0)); t.LineHeight = 18; sp.Children.Add(t); }
            if (!string.IsNullOrEmpty(risque)) sp.Children.Add(U.Texte(risque, Coul.Orange, Police.Petit, new Thickness(0, 8, 0, 0)));
            if (!string.IsNullOrEmpty(extra)) { var e = U.Texte(extra, Coul.Discret, Police.Petit, new Thickness(0, 8, 0, 0)); e.LineHeight = 17; sp.Children.Add(e); }
            return sp;
        }
    }

    // ----- Message éphémère en bas de la page (« Mode Jeu : activé sur ton PC. » + Annuler) -----
    public static class Toast
    {
        static Border cadre, marque;
        static TextBlock texte, glyphe;
        static Button annuler;
        static DispatcherTimer minuteur;
        static Action surAnnuler;

        public static void Init(Grid zone)
        {
            if (zone == null) return;
            cadre = new Border();
            Grid.SetRow(cadre, 1);
            cadre.VerticalAlignment = VerticalAlignment.Bottom;
            cadre.HorizontalAlignment = HorizontalAlignment.Center;
            cadre.Margin = new Thickness(20, 0, 20, 24);
            cadre.Padding = new Thickness(14, 10, 10, 10);
            cadre.CornerRadius = new CornerRadius(12);
            cadre.Background = Coul.P(Coul.Texte);
            var ombre = new DropShadowEffect();
            ombre.BlurRadius = 28; ombre.ShadowDepth = 6; ombre.Direction = 270; ombre.Opacity = 0.55; ombre.Color = Colors.Black;
            cadre.Effect = ombre;
            cadre.Visibility = Visibility.Collapsed;
            var g = U.Grille("Auto", "*", "Auto");
            marque = new Border();
            marque.Width = 24; marque.Height = 24;
            marque.CornerRadius = new CornerRadius(6);
            marque.VerticalAlignment = VerticalAlignment.Center;
            glyphe = U.Glyphe("E73E", 12, null);
            glyphe.Foreground = Coul.Fixe(Coul.Encre);
            glyphe.HorizontalAlignment = HorizontalAlignment.Center;
            marque.Child = glyphe;
            texte = U.Texte("", Coul.Noir, Police.Nom);
            texte.FontWeight = FontWeights.SemiBold;
            texte.VerticalAlignment = VerticalAlignment.Center;
            texte.Margin = new Thickness(12, 0, 14, 0);
            texte.MaxWidth = 640;
            annuler = new Button();
            var st = U.Style("Bouton");
            if (st != null) annuler.Style = st;
            annuler.Content = L.T("Annuler");
            annuler.Background = Coul.P(Coul.Noir);
            annuler.BorderBrush = Coul.P(Coul.Noir);
            annuler.Foreground = Coul.P(Coul.Texte);
            annuler.FontWeight = FontWeights.SemiBold;
            annuler.Padding = new Thickness(14, 6, 14, 6);
            annuler.Margin = new Thickness(0);
            annuler.Click += delegate
            {
                var a = surAnnuler;
                Cacher();
                if (a != null) U.Proteger(a);
            };
            U.Cellule(g, marque, 0); U.Cellule(g, texte, 1); U.Cellule(g, annuler, 2);
            cadre.Child = g;
            minuteur = new DispatcherTimer();
            minuteur.Tick += delegate { Cacher(); };
            zone.Children.Add(cadre);
        }

        public static void Montrer(string message, Action annulation) { Montrer(message, annulation, null, true); }
        // couleur : celle de la rubrique (null = vert) ; ok = false pour un échec (marque orange, point d'exclamation).
        public static void Montrer(string message, Action annulation, string couleur, bool ok)
        {
            if (cadre == null) return;
            texte.Text = L.T(message ?? "");
            surAnnuler = annulation;
            annuler.Visibility = annulation != null ? Visibility.Visible : Visibility.Collapsed;
            marque.Background = Coul.Fixe(ok ? (couleur ?? Coul.Vert) : Coul.Orange);
            glyphe.Text = U.Chr(ok ? "E73E" : "E7BA");
            var ombre = cadre.Effect as DropShadowEffect;
            if (ombre != null) ombre.Opacity = Apparence.Clair ? 0.18 : 0.55;
            var pp = U.Fenetre != null ? U.Fenetre.FindName("PanneauProfil") as FrameworkElement : null;
            cadre.Margin = new Thickness(20, 0, 20, pp != null && pp.Visibility == Visibility.Visible ? 112 : 24);
            cadre.Visibility = Visibility.Visible;
            var a = new System.Windows.Media.Animation.DoubleAnimation(0, 1, new Duration(TimeSpan.FromMilliseconds(160)));
            a.EasingFunction = new System.Windows.Media.Animation.QuadraticEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut };
            cadre.BeginAnimation(UIElement.OpacityProperty, a);
            minuteur.Stop();
            minuteur.Interval = TimeSpan.FromSeconds(annulation != null ? 8 : 5);
            minuteur.Start();
            // Tu n'es pas devant Tweakium (fenêtre réduite, derrière une autre, en fond) : Windows te le dit aussi.
            Notifications.DepuisFenetre(message, ok);
        }

        public static void Cacher()
        {
            if (cadre == null) return;
            minuteur.Stop();
            cadre.Visibility = Visibility.Collapsed;
            surAnnuler = null;
        }
    }
}
