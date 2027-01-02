// Tweakium : fenêtre « Nouveautés » au premier lancement après une mise à jour.
// Tweakium note dans C:\ProgramData\Tweakium\derniere-version.txt la version qui a tourné. Au lancement suivant, si la
// version a monté (mise à jour dans l'appli, ou nouveau .exe posé à la main), une fenêtre montre ce qui a changé :
// - en haut, la version d'avant et la nouvelle ;
// - une grande carte pour la nouveauté phare, puis une carte par nouveauté, avec l'icône et la couleur de sa page
//   (un clic ferme la fenêtre et ouvre la page, à la bonne catégorie) ;
// - les corrections, une ligne chacune ;
// - les notes complètes de la version sur GitHub.
// Rien au tout premier lancement sur un PC : un nouvel utilisateur n'a rien à comparer. La fenêtre se rouvre depuis
// À propos > Mises à jour.
// Les nouveautés sont écrites ici, en français, et traduites par languages\xx.txt comme le reste de l'interface : la
// fenêtre marche sans Internet et dans les 5 langues. Rien n'est envoyé nulle part.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Tweakium
{
    public static class Nouveautes
    {
        public const string Nouveau = "Nouveau", Ameliore = "Amélioré", Corrige = "Corrigé";
        const string Couleur = Teinte.Azur;   // couleur des mises à jour : bandeau, « Tweakium est à jour », À propos
        const double Largeur = 840;

        public class Nouveaute
        {
            public string Genre, Page, Section, Glyphe, Titre, Texte;
            public bool Une;   // la nouveauté phare : grande carte en haut
            public Nouveaute(string genre, string page, string glyphe, string titre, string texte)
            {
                Genre = genre; Page = page; Glyphe = glyphe; Titre = titre; Texte = texte;
            }
        }
        public class Bloc { public string Version; public Nouveaute[] Liste; }

        // Les nouveautés de chaque version, la plus récente en haut.
        // Le premier bloc porte Programme.Version : il dit ce que ce Tweakium apporte par rapport à la version publiée
        // d'avant. Quand une version est publiée, écrire son numéro à la place de Programme.Version, puis ouvrir un nouveau
        // bloc au-dessus pour la suivante. Une ligne par nouveauté : genre, page du menu (null : aucune), glyphe (celui de
        // la page s'il y en a une), un titre court, une phrase (moins de 120 caractères : la carte reste sur 2 lignes).
        // Corrections : le titre puis la suite de la phrase, en minuscule.
        static readonly Bloc[] Blocs =
        {
            new Bloc { Version = Programme.Version, Liste = new[]
            {
                new Nouveaute(Nouveau, "Confidentialité et réseau", "E72E", "Copilot, partout où il se cache",
                    "Sa nouvelle version de bureau est désinstallée, et il est coupé dans Word, Excel, PowerPoint et OneNote.") { Une = true, Section = "Copilot et IA" },
                new Nouveaute(Nouveau, "Confidentialité et réseau", "E72E", "Une recherche sans tes fichiers en ligne",
                    "La recherche du menu Démarrer peut ne plus fouiller tes fichiers OneDrive ni tes mails en ligne.") { Section = "Pubs et suggestions" },
                new Nouveaute(Ameliore, "Navigateurs", "E774", "Edge plus calme",
                    "Plus de recherches tendance dans la barre d'adresse, ni de Web Remix, ni de résumés faits par l'IA."),
                new Nouveaute(Nouveau, "Nettoyage", "EA99", "Les caches des applis d'IA",
                    "ChatGPT, Codex et Ollama : montrés si l'appli est là, jamais cochés d'office."),
                new Nouveaute(Corrige, null, null, "Les touches rémanentes restent allumées",
                    "chez qui s'en sert : seul le raccourci des 5 fois Maj est coupé."),
                new Nouveaute(Corrige, null, null, "Plus d'applis du Store dans la recherche",
                    "aussi sur les Windows 11 récents, par leur interrupteur officiel.")
            } },
            new Bloc { Version = "1.2", Liste = new[]
            {
                new Nouveaute(Nouveau, "Espace disque", "EDA2", "Une page Espace disque",
                    "Tout ce qui prend de la place, en blocs de couleur : plus un bloc est grand, plus il en prend. Un disque entier se lit en quelques secondes.") { Une = true },
                new Nouveaute(Nouveau, "Espace disque", "E721", "Tes plus gros fichiers, tout de suite",
                    "Les 500 plus gros du disque, par type (jeux, vidéos, photos…), et une recherche par nom."),
                new Nouveaute(Nouveau, "Espace disque", "E74D", "De la place, sans casser Windows",
                    "Ce que tu choisis part à la Corbeille. Windows, tes logiciels et tes jeux sont protégés.")
            } },
            new Bloc { Version = "1.1", Liste = new[]
            {
                new Nouveaute(Nouveau, "Pilotes", "E964", "Prévenu des nouveaux pilotes Nvidia",
                    "Vérifié une fois par jour : une notification de Windows et un petit chiffre sur l'icône de Tweakium.") { Une = true },
                new Nouveaute(Ameliore, "Logiciels", "E896", "Mettre à jour mes logiciels : tu choisis",
                    "La liste des mises à jour s'affiche d'abord, de ta version à la nouvelle. Seules celles que tu coches sont faites."),
                new Nouveaute(Nouveau, "Logiciels", "E896", "ScreenApp dans Installer",
                    "L'outil de captures d'écran, installé depuis sa page GitHub et vérifié avant l'installation."),
                new Nouveaute(Ameliore, null, "E7C4", "Une fenêtre plus soignée",
                    "Nouvelle barre de titre, écran de chargement et menus du clic droit, avec Snap et Win+flèches gardés."),
                new Nouveaute(Ameliore, "Nettoyage", "EA99", "Nettoyage appli par appli",
                    "Une ligne par appli avec ses fichiers, et rien n'est touché dans une appli encore ouverte."),
                new Nouveaute(Corrige, null, null, "Les dates de la page Pilotes sont justes",
                    "et les pilotes plus anciens que les tiens ne sont plus proposés."),
                new Nouveaute(Corrige, null, null, "Tweakium ne disparaît plus en fond",
                    "quand Windows cache son icône près de l'horloge."),
                new Nouveaute(Corrige, null, null, "Les interrupteurs suivent ton clic tout de suite",
                    "sans revenir sur « Déjà fait ».")
            } },
            new Bloc { Version = "1.0", Liste = new[]
            {
                new Nouveaute(Nouveau, "Nettoyage", "EA99", "Une page Nettoyage",
                    "Les règles de Winapp2 et de FluentCleaner, seulement pour les applis de ton PC, avec la taille avant de supprimer. Rien de risqué n'est coché d'office.") { Une = true },
                new Nouveaute(Nouveau, "Interface", "E771", "Effets visuels, un interrupteur par case",
                    "Les 17 cases des Options de performances de Windows, appliquées tout de suite.") { Section = "Effets visuels" },
                new Nouveaute(Ameliore, "Désinstaller", "E74D", "Désinstallation suivie jusqu'au bout",
                    "Tweakium attend la vraie fin du désinstalleur, puis cherche les restes tout seul."),
                new Nouveaute(Nouveau, "À propos", "E7E8", "Lancer Tweakium avec Windows",
                    "Caché près de l'horloge, prêt à te prévenir. Éteint d'office.") { Section = "Notifications" },
                new Nouveaute(Ameliore, null, "E700", "Menu et recherche plus clairs",
                    "Chaque nombre dit ce qu'il compte, les navigateurs ont leurs logos, une croix efface la recherche."),
                new Nouveaute(Corrige, null, null, "Plus de carrés noirs sur les icônes du Bureau",
                    "quand les flèches des raccourcis sont retirées."),
                new Nouveaute(Corrige, null, null, "La tuile « Nettoyer le PC » ne reste plus bloquée",
                    "et montre la taille avant de nettoyer.")
            } }
        };

        static string FichierVersion { get { return Path.Combine(Programme.Dossier, "derniere-version.txt"); } }
        static string avant;                 // version d'avant ("" : inconnue) ; null : rien à montrer
        static List<Nouveaute> enAttente;    // nouveautés à montrer quand la fenêtre principale est prête
        static DispatcherTimer attente;

        // ----- Quand montrer la fenêtre -----

        // Au démarrage (fenêtre principale), avant tout le reste. majFaite : version d'avant, donnée par la mise à jour
        // dans l'appli (mise-a-jour-faite.txt), sinon null. fenetre.txt n'existe que si Tweakium a déjà été fermé une fois
        // sur ce PC : sans lui ni derniere-version.txt, c'est un tout premier lancement et rien n'est montré.
        public static void Preparer(string majFaite)
        {
            if (Captures.Dossier != null || AutoTest.Fichier != null) return;   // captures et auto-test : rien n'est lu ni écrit
            string precedente = null;
            bool ancien = false;
            try { if (File.Exists(FichierVersion)) precedente = File.ReadAllText(FichierVersion, Encoding.UTF8).Trim(); } catch { }
            try { ancien = File.Exists(Path.Combine(Programme.Dossier, "fenetre.txt")); } catch { }
            avant = Avant(Programme.Version, precedente, majFaite, ancien);
            enAttente = avant == null ? null : Depuis(avant, Programme.Version);
            prevue = AMontrer;
            Programme.Trace("Nouveautés : version notée " + (precedente ?? "aucune") + ", mise à jour " + (majFaite ?? "non") + ", déjà utilisé " + (ancien ? "oui" : "non") + " : " + (prevue ? enAttente.Count + " à montrer" : "rien à montrer"));
            if (!prevue) Noter();
        }

        static bool AMontrer { get { return enAttente != null && enAttente.Count > 0; } }
        // La fenêtre est prévue à ce lancement (le petit message « Tweakium est à jour » n'est alors pas montré).
        static bool prevue;
        public static bool Prevue { get { return prevue; } }

        // Version d'avant à comparer, ou null s'il n'y a rien à montrer. "" = Tweakium a déjà servi ici, mais avec une
        // version qui ne notait pas son numéro : seules les nouveautés de cette version sont montrées.
        public static string Avant(string version, string precedente, string majFaite, bool ancien)
        {
            if (!string.IsNullOrEmpty(majFaite) && MiseAJour.PlusRecente(version, majFaite)) return majFaite;
            if (!string.IsNullOrEmpty(precedente)) return MiseAJour.PlusRecente(version, precedente) ? precedente : null;
            return ancien ? "" : null;
        }

        // Nouveautés des versions plus récentes que « avant » (jusqu'à cette version comprise), la plus récente d'abord.
        public static List<Nouveaute> Depuis(string avant, string version) { return Depuis(avant, version, Blocs); }
        public static List<Nouveaute> Depuis(string avant, string version, IEnumerable<Bloc> blocs)
        {
            var l = new List<Nouveaute>();
            foreach (var b in blocs)
            {
                if (MiseAJour.PlusRecente(b.Version, version)) continue;                                  // pas encore publiée
                if (!string.IsNullOrEmpty(avant) && !MiseAJour.PlusRecente(b.Version, avant)) break;     // déjà vue
                l.AddRange(b.Liste);
                if (string.IsNullOrEmpty(avant)) break;   // version d'avant inconnue : seulement celle-ci
            }
            return l;
        }

        static void Noter()
        {
            try
            {
                string actuelle = File.Exists(FichierVersion) ? File.ReadAllText(FichierVersion, Encoding.UTF8).Trim() : null;
                if (actuelle == Programme.Version) return;
                Directory.CreateDirectory(Programme.Dossier);
                File.WriteAllText(FichierVersion, Programme.Version, new UTF8Encoding(false));
            }
            catch (Exception e) { Programme.Trace("Nouveautés : version non notée : " + e.Message); }
        }

        // Pages prêtes : la fenêtre vient peu après, quand Tweakium est à l'écran et qu'aucune autre fenêtre n'est ouverte
        // (lancé avec Windows, caché près de l'horloge : à la première ouverture de la fenêtre). Elle n'est notée comme vue
        // qu'une fois montrée : Tweakium fermé avant, elle revient au lancement suivant.
        public static void PagesPretes(FenetrePrincipale f)
        {
            if (!AMontrer || f == null || Captures.Dossier != null || AutoTest.Fichier != null || CapturesPages.Dossier != null || ProfilAuto.Fichier != null) return;
            attente = new DispatcherTimer();
            attente.Interval = TimeSpan.FromMilliseconds(700);
            attente.Tick += delegate
            {
                var w = f.Fenetre;
                if (w == null || !w.IsVisible || !w.IsActive || w.WindowState == WindowState.Minimized || FenetreTweakium.Ouverte != null) return;
                attente.Stop();
                var liste = enAttente;
                enAttente = null;
                Noter();
                try { Construire(liste, Programme.Version, avant, true).Show(); }
                catch (Exception e) { Programme.Trace("Nouveautés : " + e); }
            };
            attente.Start();
        }

        // À propos > Mises à jour : les nouveautés de cette version, quand tu veux.
        public static bool CetteVersion { get { return Depuis("", Programme.Version).Count > 0; } }
        public static void MontrerCetteVersion()
        {
            var l = Depuis("", Programme.Version);
            if (l.Count > 0) Construire(l, Programme.Version, null, false).Show();
        }

        // Captures (README, avant / après) : la fenêtre telle qu'elle s'ouvrira à la prochaine mise à jour.
        public static void Exemple()
        {
            Construire(Depuis("", Programme.Version), BandeauMaj.Suivante(Programme.Version), Programme.Version, true).Show();
        }

        // ----- La fenêtre -----

        // apresMaj : premier lancement après une mise à jour (sinon : ouverte depuis À propos). avant : version d'avant
        // (null ou "" : inconnue).
        public static FenetreTweakium Construire(List<Nouveaute> liste, string version, string avant, bool apresMaj)
        {
            var w = new FenetreTweakium();
            w.Title = "Tweakium : nouveautés";
            w.Width = Largeur + 2 * FenetreTweakium.Marge;
            bool anime = Captures.Dossier == null && SystemParameters.ClientAreaAnimation;
            var aAnimer = new List<FrameworkElement>();

            var sp = new StackPanel();
            sp.Margin = new Thickness(28, 6, 28, 4);
            sp.Children.Add(Entete(version, avant, apresMaj));

            var une = liste.FirstOrDefault(x => x.Une && x.Genre != Corrige);
            var cartes = liste.Where(x => x.Genre != Corrige && !ReferenceEquals(x, une)).ToList();
            var corrections = liste.Where(x => x.Genre == Corrige).ToList();

            if (une != null)
            {
                var c = Carte(une, true, w);
                c.Margin = new Thickness(0, 18, 0, 0);
                sp.Children.Add(c);
                aAnimer.Add(c);
            }
            if (cartes.Count > 0)
            {
                // Deux colonnes, chaque rangée à la hauteur de sa plus grande carte ; une carte seule sur sa rangée prend la largeur.
                var g = U.Grille("*", "12", "*");
                g.Margin = new Thickness(0, une != null ? 12 : 18, 0, 0);
                int rangees = (cartes.Count + 1) / 2;
                for (int r = 0; r < rangees; r++) U.Lignes(g, "Auto", r < rangees - 1 ? "12" : "0");
                for (int i = 0; i < cartes.Count; i++)
                {
                    var c = Carte(cartes[i], false, w);
                    Grid.SetRow(c, (i / 2) * 2);
                    Grid.SetColumn(c, (i % 2) * 2);
                    if (i == cartes.Count - 1 && i % 2 == 0) Grid.SetColumnSpan(c, 3);
                    g.Children.Add(c);
                    aAnimer.Add(c);
                }
                sp.Children.Add(g);
            }
            if (corrections.Count > 0)
            {
                var bloc = Corrections(corrections);
                sp.Children.Add(bloc);
                aAnimer.Add(bloc);
            }

            // Le contenu défile si la fenêtre dépasse l'écran ; les boutons restent toujours visibles en bas.
            var defile = new ScrollViewer();
            defile.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            defile.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            defile.Content = sp;

            var bas = new DockPanel();
            bas.LastChildFill = false;
            bas.Margin = new Thickness(28, 18, 28, 24);
            string depot = MiseAJour.Depot();
            if (depot != null)
            {
                var notes = U.Bouton("Notes complètes sur GitHub", delegate { U.Lien("https://github.com/" + depot + "/releases"); }, "BoutonLien", "E8A7");
                notes.Padding = new Thickness(0, 8, 14, 8);
                notes.VerticalAlignment = VerticalAlignment.Center;
                DockPanel.SetDock(notes, Dock.Left);
                bas.Children.Add(notes);
            }
            var continuer = U.Bouton("Continuer", delegate { w.Close(); }, "BoutonAccent", null);
            continuer.Padding = new Thickness(22, 8, 22, 8);
            continuer.FontWeight = FontWeights.SemiBold;
            continuer.IsDefault = true;
            DockPanel.SetDock(continuer, Dock.Right);
            bas.Children.Add(continuer);

            var contenu = new Grid();
            U.Lignes(contenu, "*", "Auto");
            U.Rang(contenu, defile, 0);
            U.Rang(contenu, bas, 1);
            w.Content = contenu;
            w.Loaded += delegate
            {
                continuer.Focus();
                if (anime) Entrees(aAnimer);
            };
            if (anime) foreach (var e in aAnimer) e.Opacity = 0;
            return w;
        }

        // En-tête : carré de la couleur des mises à jour, titre, phrase ; à droite, la version d'avant et la nouvelle.
        static FrameworkElement Entete(string version, string avant, bool apresMaj)
        {
            bool connue = !string.IsNullOrEmpty(avant);
            var g = U.Grille("Auto", "*", "Auto");
            var ic = U.PastilleRubrique("E735", Couleur, 48, 12, 22);
            ic.Margin = new Thickness(0, 0, 16, 0);
            ic.VerticalAlignment = VerticalAlignment.Top;
            U.Cellule(g, ic, 0);

            var tx = new StackPanel();
            tx.VerticalAlignment = VerticalAlignment.Center;
            var titre = U.Titre(apresMaj && connue ? "Tweakium " + version + " est installé" : "Les nouveautés de Tweakium " + version, Police.Section);
            titre.TextWrapping = TextWrapping.Wrap;
            tx.Children.Add(titre);
            string phrase = apresMaj && connue ? "Voici ce qui change depuis la " + avant + ". Tes réglages et tout ce que tu as fait sont gardés."
                          : apresMaj ? "Voici ce que cette version apporte. Tes réglages et tout ce que tu as fait sont gardés."
                          : "Voici ce que cette version apporte.";
            var st = U.Texte(phrase, Coul.Sous, Police.Corps, new Thickness(0, 4, 0, 0));
            st.LineHeight = 19;
            tx.Children.Add(st);
            U.Cellule(g, tx, 1);

            // 1.0 → 1.1 : l'ancienne version en gris bordé, la nouvelle pleine. Seulement la nouvelle si l'ancienne est inconnue.
            var vs = U.Pile(Orientation.Horizontal);
            vs.VerticalAlignment = VerticalAlignment.Center;
            vs.Margin = new Thickness(16, 0, 0, 0);
            if (connue)
            {
                vs.Children.Add(Version(avant, false));
                var fl = U.Glyphe("E72A", Police.Petit, Coul.Discret);
                fl.Margin = new Thickness(8, 0, 8, 0);
                vs.Children.Add(fl);
            }
            vs.Children.Add(Version(version, true));
            System.Windows.Automation.AutomationProperties.SetName(vs, connue ? avant + " → " + version : version);
            U.Cellule(g, vs, 2);
            return g;
        }

        // Numéro de version dans un carré arrondi (6 px) : plein de la couleur des mises à jour, ou bordé de gris.
        static Border Version(string v, bool nouvelle)
        {
            var b = new Border();
            b.CornerRadius = new CornerRadius(6);
            b.Padding = new Thickness(10, 4, 10, 4);
            b.BorderThickness = new Thickness(1);
            var t = new TextBlock();
            t.Text = v;   // un numéro : rien à traduire
            t.FontFamily = U.Titres;
            t.FontSize = Police.Nom;
            t.FontWeight = FontWeights.SemiBold;
            if (nouvelle)
            {
                b.Background = Coul.Fixe(Couleur);
                b.BorderBrush = Coul.Fixe(Couleur);
                t.Foreground = Coul.Fixe(Coul.Encre);
            }
            else
            {
                b.Background = Brushes.Transparent;
                b.BorderBrush = Coul.P(Coul.BordMoyen);
                t.Foreground = Coul.P(Coul.Sous);
            }
            b.Child = t;
            return b;
        }

        // Une carte par nouveauté : carré plein de la couleur de sa page (son glyphe, sinon celui de la page dans le menu),
        // le genre, le titre, la phrase. Avec une page : toute la carte est un bouton. La phare est plus grande et teintée
        // de la couleur de sa page.
        static FrameworkElement Carte(Nouveaute n, bool une, FenetreTweakium w)
        {
            var f = FenetrePrincipale.Instance;
            var page = f != null && n.Page != null ? f.PageDe(n.Page) : null;
            string c = Coul.Rubrique(n.Page);
            string glyphe = n.Glyphe ?? (page != null && !string.IsNullOrEmpty(page.Glyphe) ? page.Glyphe : "E735");

            var g = U.Grille("Auto", "*");
            var ic = U.PastilleRubrique(glyphe, c, une ? 48 : 36, une ? 12 : 9, une ? 22 : 17);
            ic.Margin = new Thickness(0, 0, une ? 16 : 14, 0);
            ic.VerticalAlignment = VerticalAlignment.Top;
            U.Cellule(g, ic, 0);

            // Le genre, et la flèche à droite quand la carte ouvre une page (comme les tuiles de l'Accueil).
            var tx = new StackPanel();
            var haut = U.Grille("*", "Auto");
            U.Cellule(haut, U.Gras(n.Genre, c, Police.Petit), 0);
            if (page != null)
            {
                var fl = U.Glyphe("E72A", Police.Nom, Coul.Sous);
                fl.Margin = new Thickness(12, 0, 0, 0);
                U.Cellule(haut, fl, 1);
            }
            tx.Children.Add(haut);
            var titre = une ? U.Titre(n.Titre, Police.Carte) : U.Gras(n.Titre, Coul.Texte, Police.Nom);
            titre.Margin = new Thickness(0, 2, 0, 0);
            tx.Children.Add(titre);
            var texte = U.Texte(n.Texte, une ? Coul.Neutre : Coul.Sous, Police.Corps, new Thickness(0, 4, 0, 0));
            texte.LineHeight = 19;
            tx.Children.Add(texte);
            U.Cellule(g, tx, 1);

            if (page == null)
            {
                var b0 = U.Carte(new Thickness(0), new Thickness(16, 14, 16, 14));
                b0.Child = g;
                return b0;
            }

            string nomPage = page.TitreNav ?? page.Titre ?? n.Page;

            var b = new Button();
            var style = U.Style("Tuile");
            if (style != null) b.Style = style;
            b.Padding = une ? new Thickness(18, 16, 18, 16) : new Thickness(16, 14, 16, 14);
            b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            b.VerticalContentAlignment = VerticalAlignment.Top;
            if (une)
            {
                b.Background = Coul.PA(c, 0x14);
                b.BorderBrush = Coul.PA(c, 0x59);
            }
            b.Content = g;
            string ouvrir = L.F("Ouvrir la page {0}", L.T(nomPage));
            b.ToolTip = ouvrir;
            System.Windows.Automation.AutomationProperties.SetName(b, L.T(n.Titre) + " : " + ouvrir);
            b.Click += delegate
            {
                w.Close();
                U.Proteger(delegate { Aller(n); });
            };
            return b;
        }

        // Corrections : une ligne chacune, coche verte (c'est fait), le titre puis la suite en gris.
        static FrameworkElement Corrections(List<Nouveaute> liste)
        {
            var sp = new StackPanel();
            sp.Margin = new Thickness(2, 18, 0, 0);
            var t = U.Gras("Corrections", Coul.Sous, Police.Petit);
            t.Margin = new Thickness(0, 0, 0, 6);
            sp.Children.Add(t);
            foreach (var n in liste)
            {
                var g = U.Grille("Auto", "*");
                g.Margin = new Thickness(0, 2, 0, 2);
                var ok = U.Glyphe("E73E", Police.Petit, Coul.Vert);
                ok.VerticalAlignment = VerticalAlignment.Top;
                ok.Margin = new Thickness(0, 3, 10, 0);
                U.Cellule(g, ok, 0);
                var tb = new TextBlock();
                tb.TextWrapping = TextWrapping.Wrap;
                tb.FontSize = Police.Corps;
                tb.LineHeight = 19;
                var r1 = new Run(L.T(n.Titre));
                r1.FontWeight = FontWeights.SemiBold;
                r1.Foreground = Coul.P(Coul.Texte);
                var r2 = new Run(" ");
                var r3 = new Run(L.T(n.Texte ?? ""));
                r3.Foreground = Coul.P(Coul.Sous);
                tb.Inlines.Add(r1); tb.Inlines.Add(r2); tb.Inlines.Add(r3);
                U.Cellule(g, tb, 1);
                sp.Children.Add(g);
            }
            return sp;
        }

        // Entrée des cartes l'une après l'autre (glissement de 8 px et fondu, 160 ms, 40 ms d'écart), après celle de la fenêtre.
        static void Entrees(List<FrameworkElement> liste)
        {
            var d = new Duration(TimeSpan.FromMilliseconds(160));
            for (int i = 0; i < liste.Count; i++)
            {
                var e = liste[i];
                var debut = TimeSpan.FromMilliseconds(120 + 40 * i);
                var tt = new TranslateTransform(0, 8);
                e.RenderTransform = tt;
                var glisse = new DoubleAnimation(8, 0, d);
                glisse.BeginTime = debut;
                glisse.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut };
                tt.BeginAnimation(TranslateTransform.YProperty, glisse);
                var fondu = new DoubleAnimation(0, 1, d);
                fondu.BeginTime = debut;
                fondu.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut };
                e.BeginAnimation(UIElement.OpacityProperty, fondu);
            }
        }

        // Clic sur une carte : sa page, et la catégorie dont parle la nouveauté.
        static void Aller(Nouveaute n)
        {
            var f = FenetrePrincipale.Instance;
            var p = f != null && n.Page != null ? f.PageDe(n.Page) : null;
            if (p == null) return;
            f.Montrer(n.Page);
            if (n.Section == null) return;
            U.Plus_tard(delegate
            {
                var pr = p as PageReglages;
                if (pr != null) { pr.OuvrirSection(n.Section); return; }
                var pa = p as PageAPropos;
                if (pa != null && n.Section == "Notifications" && p.Defile != null)
                {
                    p.Defile.UpdateLayout();
                    double y = pa.PositionNotifications();
                    if (y >= 0) p.Defile.ScrollToVerticalOffset(y);
                }
            });
        }

        // ----- Auto-test : le choix de montrer ou non, et le tri des versions -----
        public static IEnumerable<KeyValuePair<bool, string>> Verifications()
        {
            var res = new List<KeyValuePair<bool, string>>();
            Action<bool, string> V = delegate (bool ok, string quoi) { res.Add(new KeyValuePair<bool, string>(ok, "Nouveautés : " + quoi)); };
            V(Avant("1.1", null, null, false) == null, "rien au tout premier lancement sur un PC");
            V(Avant("1.1", "1.1", null, true) == null, "rien quand la version n'a pas changé");
            V(Avant("1.1", "1.2", null, true) == null, "rien quand on revient à une version plus ancienne");
            V(Avant("1.1", "1.0", null, true) == "1.0", "version d'avant lue dans derniere-version.txt");
            V(Avant("1.1", null, "1.0", true) == "1.0", "version d'avant donnée par la mise à jour dans l'appli");
            V(Avant("1.1", null, null, true) == "", "version d'avant inconnue (déjà utilisé, sans derniere-version.txt)");
            V(Avant("1.1.0", "1.1", null, true) == null, "1.1 et 1.1.0 sont la même version");
            var blocs = new[]
            {
                new Bloc { Version = "1.3", Liste = new[] { new Nouveaute(Nouveau, null, null, "c", "c") } },
                new Bloc { Version = "1.2", Liste = new[] { new Nouveaute(Nouveau, null, null, "b", "b") } },
                new Bloc { Version = "1.1", Liste = new[] { new Nouveaute(Nouveau, null, null, "a", "a") } }
            };
            V(string.Join("", Depuis("1.0", "1.2", blocs).Select(x => x.Titre).ToArray()) == "ba", "de la 1.0 à la 1.2 : nouveautés de la 1.2 puis de la 1.1, pas celles de la 1.3");
            V(string.Join("", Depuis("", "1.2", blocs).Select(x => x.Titre).ToArray()) == "b", "version d'avant inconnue : seulement celles de cette version");
            V(Depuis("1.2", "1.2", blocs).Count == 0, "même version : aucune");
            V(Blocs.Length > 0 && Blocs[0].Version == Programme.Version && Blocs[0].Liste.Length > 0, "le premier bloc décrit cette version");
            V(Blocs.SelectMany(b => b.Liste).All(x => !string.IsNullOrEmpty(x.Titre) && !string.IsNullOrEmpty(x.Texte) && (x.Genre == Nouveau || x.Genre == Ameliore || x.Genre == Corrige)), "chaque nouveauté a un genre, un titre et une phrase");
            return res;
        }
    }
}
