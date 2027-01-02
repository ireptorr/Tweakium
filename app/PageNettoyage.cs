// Tweakium : page « Nettoyage » (catégorie Système), en une seule liste comme FluentCleaner. Les règles de Winapp2 et de
// FluentCleaner, seulement pour les applis de ce PC : une ligne par appli, qui se déroule en ses choix (un par règle, chacun
// avec sa case) quand elle en a plusieurs ; triable par nom ou par taille. Un clic sur un choix ouvre à droite ce qui part,
// ce qui se passe après, son risque et la liste des fichiers. Coché d'office comme FluentCleaner au premier lancement ;
// seules les lignes rouges demandent avant d'être cochées. Les lignes arrivent pendant l'analyse. Moteur : Nettoyage.cs.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Tweakium
{
    public class PageNettoyage : Page
    {
        class Ligne
        {
            public RegleNettoyage R;
            public Border Cadre;
            public CheckBox Case;
            public string Nom;        // nom affiché (traduit), pour le tri
            public string Texte;      // pour la recherche
            public bool Visible = true;
            public Groupe G;          // son appli
            public TextBlock TNom, TSous;
            public long Octets { get { return R.Analyse == null ? 0 : Math.Max(0, R.Analyse.Octets); } }
        }

        // Une appli et ses choix (ses règles), comme dans la colonne de FluentCleaner. Seule, une règle reste une ligne simple.
        class Groupe
        {
            public string Cle;        // nom de l'appli (« Windows » pour tout Windows)
            public readonly List<Ligne> Lignes = new List<Ligne>();
            public Border Cadre, Risque;
            public CheckBox Case;
            public TextBlock Fleche, TNom, TSous, TTaille;
            public long Octets { get { return Lignes.Sum(l => l.Octets); } }
        }

        readonly List<Ligne> lignes = new List<Ligne>();
        readonly List<Groupe> groupes = new List<Groupe>();
        readonly HashSet<string> ouverts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);   // applis déroulées (gardé d'une analyse à l'autre)
        readonly HashSet<string> coches = new HashSet<string>();
        readonly Dictionary<string, bool> choix = new Dictionary<string, bool>();   // ce que la personne a coché ou décoché elle-même
        readonly ConcurrentQueue<RegleNettoyage> arrivees = new ConcurrentQueue<RegleNettoyage>();
        DispatcherTimer minuteur;
        Grid corps, gauche;
        StackPanel pileLignes, piedListe, pilePanneau;
        ScrollViewer defileLignes, defilePanneau;
        Border carteListe, panneau, enteteListe;
        CheckBox caseTout;
        Button enteteNom, enteteTaille;
        TextBlock tEtat, tSousEtat, tTotal, tTotalSous;
        BarreProgression barre;
        Button boutonNettoyer, boutonAnalyser, boutonConseil;
        Ligne choisie;
        Groupe choisieG;          // l'appli montrée dans le panneau de droite (ou une ligne : choisie)
        bool triNom, decroissant = true, analysee, enAnalyse, maj;
        volatile bool arreter, arreterAnalyse;
        // Les lignes cochées d'office sont mesurées d'abord : dès qu'elles sont là, l'analyse est « terminée » pour toi
        // (on peut nettoyer) ; les lignes non cochées les plus lentes (anciennes mises à jour, pilotes) finissent après.
        volatile List<RegleNettoyage> listeAnalyse;
        Dictionary<string, string> clesGroupes;     // règle -> son appli, pour l'analyse en cours
        readonly HashSet<string> arrivesIds = new HashSet<string>();
        bool pretCoches;
        volatile int faites, totalRegles;
        int vides;
        long tempsAnalyse;
        Stopwatch chrono = new Stopwatch();

        // Une icône par catégorie de règle (même ordre que Nettoyage.Categories), de la couleur de la page.
        static readonly Dictionary<string, string> glyphes = new Dictionary<string, string>
        {
            { "Windows", "E770" }, { "Nettoyage de disque de Windows", "EDA2" }, { "Navigateurs", "E774" }, { "Jeux", "E7FC" },
            { "Internet et messagerie", "E8BD" }, { "Multimédia", "E8B2" }, { "Applications", "E71D" }, { "Utilitaires", "E90F" }
        };
        static string GlypheDe(RegleNettoyage r)
        {
            if (r.Id == Nettoyage.IdCorbeille) return "E74D";
            string g;
            return glyphes.TryGetValue(r.Categorie ?? "", out g) ? g : "E71D";
        }

        public PageNettoyage()
        {
            Cle = Nettoyage.Cle; Titre = "Nettoyage"; Glyphe = Nettoyage.Glyphe;
            SousTitre = "Caches, journaux et fichiers temporaires des applis de ce PC. Clique sur une ligne pour voir ses fichiers. Une ligne sans étiquette est sans risque.";
            AvecRecherche = true;
        }

        // ===================== Construction =====================
        protected override void Remplir()
        {
            // La liste défile seule (l'en-tête des colonnes et le panneau de droite restent en place) : la zone qui défile
            // de la page est remplacée par une grille liste + panneau.
            Grille.Children.Remove(Defile);
            corps = U.Grille("*", "Auto");
            gauche = new Grid();
            U.Lignes(gauche, "Auto", "Auto", "*");
            U.Rang(gauche, CarteEtat(), 0);
            var zone = Progression.Zone(Nettoyage.Cle, Nettoyage.CleTuile);
            zone.Margin = new Thickness(0, 0, 0, 12);
            U.Rang(gauche, zone, 1);
            U.Rang(gauche, CarteListe(), 2);
            U.Cellule(corps, gauche, 0);
            U.Cellule(corps, Panneau(), 1);
            corps.SizeChanged += delegate { Disposer(); };
            U.Rang(Grille, corps, 2);
            Defile = defileLignes;     // captures, molette dans les marges
            Liste = pileLignes;

            boutonConseil = U.Bouton("Sélection conseillée", Conseillee, "BoutonLien", "E73E");
            boutonConseil.ToolTip = L.T("Remet les cases comme Tweakium les coche d'office, comme la tuile « Nettoyer le PC » de l'Accueil.");
            AjouterBouton(boutonConseil);
            boutonAnalyser = U.Bouton("Analyser à nouveau", Analyser, null, "E72C");
            AjouterBouton(boutonAnalyser);
            boutonNettoyer = Etapes.Principal("Nettoyer", delegate { Lancer(lignes.Where(l => coches.Contains(l.R.Id)).Select(l => l.R).ToList()); }, Nettoyage.Glyphe, Couleur);
            AjouterBouton(boutonNettoyer);

            minuteur = new DispatcherTimer(DispatcherPriority.Background);
            minuteur.Interval = TimeSpan.FromMilliseconds(150);
            minuteur.Tick += delegate { U.Proteger(Arrivees); };
            MajEtat();
            MajCompteur();
        }

        // Carte du haut : où en est l'analyse à gauche, ce qui est coché (grand, de la couleur de la page) à droite.
        UIElement CarteEtat()
        {
            var cadre = new Border();
            cadre.CornerRadius = new CornerRadius(12);
            cadre.Padding = new Thickness(18, 12, 18, 12);
            cadre.Margin = new Thickness(0, 0, 0, 12);
            cadre.Background = Coul.PA(Couleur, 0x14);
            cadre.BorderBrush = Coul.PA(Couleur, 0x59);
            cadre.BorderThickness = new Thickness(1);
            var g = U.Grille("*", "Auto");
            U.Lignes(g, "Auto", "Auto");
            var txt = new StackPanel();
            txt.VerticalAlignment = VerticalAlignment.Center;
            tEtat = U.Gras("", Coul.Texte, Police.Nom);
            tSousEtat = U.Texte("", Coul.Neutre, Police.Petit, new Thickness(0, 3, 0, 0));
            txt.Children.Add(tEtat);
            txt.Children.Add(tSousEtat);
            var droite = new StackPanel();
            droite.VerticalAlignment = VerticalAlignment.Center;
            droite.Margin = new Thickness(18, 0, 0, 0);
            tTotal = U.Gras("", Couleur, Police.Section);
            tTotal.HorizontalAlignment = HorizontalAlignment.Right;
            tTotal.TextWrapping = TextWrapping.NoWrap;
            tTotalSous = U.Texte("", Coul.Sous, Police.Petit);
            tTotalSous.HorizontalAlignment = HorizontalAlignment.Right;
            tTotalSous.TextWrapping = TextWrapping.NoWrap;
            droite.Children.Add(tTotal);
            droite.Children.Add(tTotalSous);
            U.Cellule(g, txt, 0); U.Cellule(g, droite, 1);
            barre = new BarreProgression(4, 2);
            barre.Margin = new Thickness(0, 10, 0, 0);
            barre.Poser(-1, Couleur, null);
            Grid.SetRow(barre, 1); Grid.SetColumnSpan(barre, 2);
            g.Children.Add(barre);
            cadre.Child = g;
            return cadre;
        }

        // Colonnes d'une ligne et de l'en-tête : case, icône, nom, risque, taille.
        static Grid Colonnes() { return U.Grille("34", "42", "*", "104", "96"); }

        UIElement CarteListe()
        {
            carteListe = new Border();
            carteListe.Background = Coul.P(Coul.Carte);
            carteListe.BorderBrush = Coul.P(Coul.Bord);
            carteListe.BorderThickness = new Thickness(1);
            carteListe.CornerRadius = new CornerRadius(12);
            carteListe.Padding = new Thickness(0, 4, 0, 6);
            var g = new Grid();
            U.Lignes(g, "Auto", "*");

            // En-tête : tout cocher, « Nom » et « Taille » pour trier (flèche sur la colonne du tri).
            enteteListe = new Border();
            enteteListe.Padding = new Thickness(16, 4, 18, 6);
            enteteListe.BorderBrush = Coul.P(Coul.Bord);
            enteteListe.BorderThickness = new Thickness(0, 0, 0, 1);
            var e = Colonnes();
            caseTout = new CheckBox();
            var stc = U.Style("Case");
            if (stc != null) caseTout.Style = stc;
            caseTout.IsThreeState = false;
            caseTout.VerticalAlignment = VerticalAlignment.Center;
            caseTout.ToolTip = L.T("Tout cocher, sauf les lignes rouges (elles demandent avant).");
            System.Windows.Automation.AutomationProperties.SetName(caseTout, L.T("Tout cocher"));
            caseTout.Click += delegate { U.Proteger(delegate { ToutCocher(caseTout.IsChecked == true); }); };
            enteteNom = BoutonEntete("Nom", delegate { Trier(true); });
            enteteTaille = BoutonEntete("Taille", delegate { Trier(false); });
            enteteTaille.HorizontalAlignment = HorizontalAlignment.Right;
            U.Cellule(e, caseTout, 0);
            Grid.SetColumnSpan(enteteNom, 2); Grid.SetColumn(enteteNom, 1); e.Children.Add(enteteNom);
            var risque = U.Texte("Risque", Coul.Sous, Police.Petit);
            risque.FontWeight = FontWeights.SemiBold;
            risque.VerticalAlignment = VerticalAlignment.Center;
            U.Cellule(e, risque, 3);
            U.Cellule(e, enteteTaille, 4);
            enteteListe.Child = e;
            U.Rang(g, enteteListe, 0);

            defileLignes = new ScrollViewer();
            defileLignes.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            defileLignes.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            // L'en-tête garde la place de la barre de défilement : ses colonnes restent au-dessus de celles des lignes.
            defileLignes.ScrollChanged += delegate { AlignerEntete(); };
            defileLignes.SizeChanged += delegate { AlignerEntete(); };
            pileLignes = new StackPanel();
            pileLignes.Margin = new Thickness(0, 4, 0, 0);
            defileLignes.Content = pileLignes;
            piedListe = PiedListe();
            U.Rang(g, defileLignes, 1);
            carteListe.Child = g;
            return carteListe;
        }

        void AlignerEntete()
        {
            if (enteteListe == null || defileLignes == null) return;
            double barreV = Math.Max(0, defileLignes.ActualWidth - defileLignes.ViewportWidth);
            enteteListe.Padding = new Thickness(16, 4, 18 + barreV, 6);
        }

        Button BoutonEntete(string texte, Action clic)
        {
            // Bouton à plat (pas U.Bouton « BoutonLien » : il soulignerait la flèche au survol).
            var b = new Button();
            var st = U.Style("BoutonLien");
            if (st != null) b.Style = st;
            b.Click += delegate { U.Proteger(clic); };
            System.Windows.Automation.AutomationProperties.SetName(b, L.T("Trier par " + texte.ToLowerInvariant()));
            var sp = U.Pile(Orientation.Horizontal);
            var t = U.Texte(texte, Coul.Sous, Police.Petit);
            t.FontWeight = FontWeights.SemiBold;
            t.VerticalAlignment = VerticalAlignment.Center;
            var fl = U.Glyphe("E70D", 10, Coul.Sous);
            fl.Margin = new Thickness(6, 1, 0, 0);
            sp.Children.Add(t);
            sp.Children.Add(fl);
            b.Content = sp;
            b.HorizontalAlignment = HorizontalAlignment.Left;
            b.Padding = new Thickness(0, 2, 0, 2);
            b.ToolTip = L.T("Trier par " + texte.ToLowerInvariant());
            return b;
        }

        // Bas de la liste : ce qui n'est jamais touché, en une ligne ; le reste derrière « Pourquoi ? ».
        StackPanel PiedListe()
        {
            var p = new StackPanel();
            p.Margin = new Thickness(18, 14, 18, 8);
            var g = U.Grille("Auto", "*");
            var ic = U.Glyphe("E72E", 14, Coul.Sous);
            ic.VerticalAlignment = VerticalAlignment.Top;
            ic.Margin = new Thickness(0, 2, 10, 0);
            var t = new TextBlock();
            t.TextWrapping = TextWrapping.Wrap;
            t.FontSize = Police.Petit;
            t.Foreground = Coul.P(Coul.Sous);
            var gras = new System.Windows.Documents.Run(L.T("Jamais touché") + " · ");
            gras.FontWeight = FontWeights.SemiBold;
            gras.Foreground = Coul.P(Coul.Texte);
            t.Inlines.Add(gras);
            t.Inlines.Add(new System.Windows.Documents.Run(L.T(Nettoyage.TexteJamais)));
            U.Cellule(g, ic, 0); U.Cellule(g, t, 1);
            p.Children.Add(g);
            var plus = U.Texte("Tweakium ne garde que les règles qui effacent des caches, des journaux et des fichiers temporaires. Celles qui touchent aux mots de passe, cookies, historique, sessions, formulaires, sauvegardes, licences ou à Defender ne sont jamais montrées, et ces fichiers restent protégés même si une autre règle les vise. Le registre n'est jamais nettoyé : on n'y gagne rien et le risque est réel. Les fichiers ouverts par une appli sont laissés.\n\nLes règles viennent de Winapp2 (licence CC BY-SA 4.0) et de FluentCleaner (licence MIT) : voir la page Crédits.", Coul.Sous, Police.Petit, new Thickness(24, 8, 0, 0));
            plus.LineHeight = 17;
            plus.Visibility = Visibility.Collapsed;
            var pourquoi = U.Bouton("Pourquoi ?", null, "BoutonLien", null);
            pourquoi.HorizontalAlignment = HorizontalAlignment.Left;
            pourquoi.Margin = new Thickness(20, 4, 0, 0);
            pourquoi.Click += delegate { plus.Visibility = plus.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible; };
            p.Children.Add(pourquoi);
            p.Children.Add(plus);
            return p;
        }

        UIElement Panneau()
        {
            panneau = new Border();
            panneau.Width = 400;
            panneau.Margin = new Thickness(14, 0, 0, 0);
            panneau.Background = Coul.P(Coul.Carte);
            panneau.BorderBrush = Coul.P(Coul.Bord);
            panneau.BorderThickness = new Thickness(1);
            panneau.CornerRadius = new CornerRadius(12);
            panneau.Visibility = Visibility.Collapsed;
            defilePanneau = new ScrollViewer();
            defilePanneau.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            defilePanneau.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            pilePanneau = new StackPanel();
            pilePanneau.Margin = new Thickness(18, 16, 14, 16);
            defilePanneau.Content = pilePanneau;
            panneau.Child = defilePanneau;
            return panneau;
        }

        // Fenêtre étroite : le panneau prend la place de la liste tant qu'il est ouvert.
        void Disposer()
        {
            if (corps == null || panneau == null) return;
            bool etroit = corps.ActualWidth > 0 && corps.ActualWidth < 900;
            bool ouvert = choisie != null || choisieG != null;
            panneau.Visibility = ouvert ? Visibility.Visible : Visibility.Collapsed;
            gauche.Visibility = etroit && ouvert ? Visibility.Collapsed : Visibility.Visible;
            Grid.SetColumn(panneau, etroit ? 0 : 1);
            Grid.SetColumnSpan(panneau, etroit ? 2 : 1);
            panneau.Width = etroit ? double.NaN : 400;
            panneau.Margin = etroit ? new Thickness(0) : new Thickness(14, 0, 0, 0);
        }

        public bool EnAnalyse { get { return enAnalyse; } }

        public override void Affichee()
        {
            if (!analysee && !enAnalyse) Analyser();
        }

        // ===================== Analyse : les lignes arrivent au fil de l'eau =====================
        void Analyser()
        {
            if (enAnalyse || Nettoyage.EnCours || pileLignes == null) return;
            enAnalyse = true;
            arreterAnalyse = false;
            pretCoches = false;
            listeAnalyse = null;
            clesGroupes = null;
            arrivesIds.Clear();
            tempsAnalyse = 0;
            faites = 0; totalRegles = 0; vides = 0;
            RegleNettoyage x;
            while (arrivees.TryDequeue(out x)) { }
            lignes.Clear();
            groupes.Clear();
            coches.Clear();
            FermerPanneau();
            Placer();
            chrono.Restart();
            MajEtat();
            MajCompteur();
            minuteur.Start();
            U.Fond(delegate
            {
                var liste = Nettoyage.Detectees();
                totalRegles = liste.Count;
                listeAnalyse = liste;
                Nettoyage.Analyser(liste, delegate (int i, int n, RegleNettoyage r)
                {
                    faites = i;
                    if (r != null) arrivees.Enqueue(r);
                }, delegate { return arreterAnalyse; });
            }, delegate
            {
                minuteur.Stop();
                Arrivees();
                enAnalyse = false;
                analysee = true;
                if (tempsAnalyse == 0) tempsAnalyse = chrono.ElapsedMilliseconds;
                Programme.Trace("Nettoyage : page prête en " + chrono.ElapsedMilliseconds + " ms, lignes cochées prêtes en " + tempsAnalyse + " ms (" + lignes.Count + " lignes, " + vides + " règles sans rien)");
                MajEtat();
                MajCompteur();
            });
        }

        // Les règles qui viennent de finir : une ligne pour celles qui ont quelque chose, puis la liste remise dans l'ordre.
        void Arrivees()
        {
            RegleNettoyage r;
            bool nouvelles = false;
            while (arrivees.TryDequeue(out r))
            {
                arrivesIds.Add(r.Id);
                var a = r.Analyse;
                if (a == null || !(a.Octets > 0 || (a.Octets < 0 && r.Gestionnaire != null))) { vides++; continue; }
                bool c;
                if (!choix.TryGetValue(r.Id, out c)) c = r.ParDefaut;
                if (c) coches.Add(r.Id);
                var l = CreerLigne(r);
                l.Visible = Correspond(l, TexteRecherche.ToLowerInvariant());
                l.G = GroupeDe(r);
                l.G.Lignes.Add(l);
                lignes.Add(l);
                nouvelles = true;
            }
            if (!pretCoches && listeAnalyse != null && listeAnalyse.All(x => arrivesIds.Contains(x.Id) || !CocheDOffice(x)))
            {
                pretCoches = true;
                tempsAnalyse = chrono.ElapsedMilliseconds;
                MajCompteur();
            }
            if (nouvelles) { Placer(); MajCompteur(); }
            MajEtat();
        }

        bool CocheDOffice(RegleNettoyage r)
        {
            bool c;
            return choix.TryGetValue(r.Id, out c) ? c : r.ParDefaut;
        }

        // Prêt à nettoyer : analyse finie, ou du moins tout ce qui est coché est mesuré.
        bool Pret { get { return analysee && !enAnalyse || enAnalyse && pretCoches; } }

        IEnumerable<T> Trie<T>(IEnumerable<T> l, Func<T, string> nom, Func<T, long> octets)
        {
            var cmp = StringComparer.Create(L.Culture, true);
            if (triNom) return decroissant ? l.OrderByDescending(nom, cmp) : l.OrderBy(nom, cmp);
            return decroissant ? l.OrderByDescending(octets).ThenBy(nom, cmp) : l.OrderBy(octets).ThenBy(nom, cmp);
        }

        static string NomGroupe(Groupe g) { return g.Lignes.Count == 1 ? L.T(g.Lignes[0].R.Titre) : L.T(g.Cle); }

        // Les applis dans l'ordre du tri ; sous une appli déroulée (ou pendant une recherche), ses choix dans le même ordre.
        void Placer()
        {
            if (pileLignes == null) return;
            pileLignes.Children.Clear();
            bool cherche = TexteRecherche.Length > 0;
            foreach (var l in lignes) Habiller(l, l.G != null && l.G.Lignes.Count > 1);
            foreach (var g in Trie(groupes, NomGroupe, x => x.Octets))
            {
                var vis = Trie(g.Lignes.Where(l => l.Visible), l => l.Nom, l => l.Octets).ToList();
                if (vis.Count == 0) continue;
                if (g.Lignes.Count == 1) { pileLignes.Children.Add(vis[0].Cadre); continue; }
                MajGroupe(g);
                pileLignes.Children.Add(g.Cadre);
                if (cherche || ouverts.Contains(g.Cle)) foreach (var l in vis) pileLignes.Children.Add(l.Cadre);
            }
            pileLignes.Children.Add(piedListe);
            MajEntetes();
        }

        // Comme FluentCleaner : les choix d'une même appli sous une ligne d'appli qui se déroule. Tout Windows ensemble (ses
        // règles et ses nettoyeurs) ; sinon le nom de l'appli (« Spotify » et « Spotify - Downloaded Songs »). Un nom qui en
        // prolonge un autre (« Steam » et « Steam Installers ») ne rejoint son appli que s'ils sont détectés par le même
        // dossier ou la même clé : « Opera GX » n'est pas « Opera », ni « Dark Manor » le jeu « DARK ».
        static string CleGroupe(RegleNettoyage r)
        {
            if (r.Gestionnaire != null || r.Categorie == "Windows") return "Windows";
            string a = (r.Titre ?? r.Nom).Trim();
            int t = a.IndexOf(" - ", StringComparison.Ordinal);
            return t > 0 ? a.Substring(0, t).Trim() : a;
        }

        // L'appli de chaque règle détectée, calculée une fois pour toute la liste (les lignes arrivent dans le désordre) : les
        // noms les plus courts d'abord, pour que « Steam » existe avant « Steam Games » et « Steam Installers ».
        static Dictionary<string, string> ClesGroupes(List<RegleNettoyage> liste)
        {
            var cles = new List<string>();
            var detections = new List<HashSet<string>>();
            var res = new Dictionary<string, string>();
            foreach (var r in liste.OrderBy(x => CleGroupe(x).Length))
            {
                string k = CleGroupe(r);
                var d = r.Detect.Concat(r.DetectFile).ToList();
                int n = -1;
                for (int i = 0; i < cles.Count && n < 0; i++)
                {
                    if (string.Equals(cles[i], k, StringComparison.OrdinalIgnoreCase)) n = i;
                    else if (k != "Windows" && cles[i] != "Windows" && k.StartsWith(cles[i] + " ", StringComparison.Ordinal) && d.Any(x => detections[i].Contains(x))) n = i;
                }
                if (n < 0)
                {
                    n = cles.Count;
                    cles.Add(k);
                    detections.Add(new HashSet<string>(StringComparer.OrdinalIgnoreCase));
                }
                foreach (var x in d) detections[n].Add(x);
                res[r.Id] = cles[n];
            }
            return res;
        }

        Groupe GroupeDe(RegleNettoyage r)
        {
            if (clesGroupes == null && listeAnalyse != null) clesGroupes = ClesGroupes(listeAnalyse);
            string k;
            if (clesGroupes == null || !clesGroupes.TryGetValue(r.Id, out k)) k = CleGroupe(r);
            var g = groupes.FirstOrDefault(x => string.Equals(x.Cle, k, StringComparison.OrdinalIgnoreCase));
            if (g != null) return g;
            g = new Groupe { Cle = k };
            CreerGroupe(g, r);
            groupes.Add(g);
            return g;
        }

        void Deplier(Groupe g)
        {
            if (!ouverts.Remove(g.Cle)) ouverts.Add(g.Cle);
            Placer();
        }

        // Un clic sur une appli : elle se déroule et le panneau de droite la montre en entier. Déjà montrée : le clic la
        // replie ou la redéroule.
        void ClicGroupe(Groupe g)
        {
            if (ReferenceEquals(choisieG, g)) { Deplier(g); return; }
            if (ouverts.Add(g.Cle)) Placer();
            OuvrirGroupe(g);
        }

        // Ligne d'une appli : case (tout ou rien ; à moitié si une partie est cochée), flèche, nom, combien de choix, taille.
        void CreerGroupe(Groupe gr, RegleNettoyage r)
        {
            var g = Colonnes();
            var cb = new CheckBox();
            var stc = U.Style("Case");
            if (stc != null) cb.Style = stc;
            cb.VerticalAlignment = VerticalAlignment.Center;
            cb.Click += delegate { U.Proteger(delegate { CocherGroupe(gr); }); };
            cb.KeyDown += delegate (object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter) { e.Handled = true; ClicGroupe(gr); }
                else if ((e.Key == Key.Right && !ouverts.Contains(gr.Cle)) || (e.Key == Key.Left && ouverts.Contains(gr.Cle))) { e.Handled = true; Deplier(gr); }
            };
            var ic = U.Icone(gr.Cle == "Windows" ? "E770" : GlypheDe(r), Couleur, 30, 8, 14);
            ic.HorizontalAlignment = HorizontalAlignment.Left;

            var textes = new StackPanel();
            textes.VerticalAlignment = VerticalAlignment.Center;
            textes.Margin = new Thickness(0, 0, 12, 0);
            var haut = U.Pile(Orientation.Horizontal);
            gr.TNom = U.Gras("", Coul.Texte, Police.Corps);
            gr.TNom.TextWrapping = TextWrapping.NoWrap;
            gr.TNom.TextTrimming = TextTrimming.CharacterEllipsis;
            gr.Fleche = U.Glyphe("E76C", 10, Coul.Sous);
            gr.Fleche.VerticalAlignment = VerticalAlignment.Center;
            gr.Fleche.Margin = new Thickness(8, 1, 0, 0);
            haut.Children.Add(gr.TNom);
            haut.Children.Add(gr.Fleche);
            gr.TSous = U.Texte("", Coul.Sous, Police.Petit, new Thickness(0, 1, 0, 0));
            gr.TSous.TextWrapping = TextWrapping.NoWrap;
            gr.TSous.TextTrimming = TextTrimming.CharacterEllipsis;
            textes.Children.Add(haut);
            textes.Children.Add(gr.TSous);

            gr.Risque = new Border();
            gr.Risque.VerticalAlignment = VerticalAlignment.Center;
            gr.TTaille = U.Gras("", Coul.Texte, Police.Corps);
            gr.TTaille.TextWrapping = TextWrapping.NoWrap;
            gr.TTaille.HorizontalAlignment = HorizontalAlignment.Right;
            gr.TTaille.VerticalAlignment = VerticalAlignment.Center;
            U.Cellule(g, cb, 0); U.Cellule(g, ic, 1); U.Cellule(g, textes, 2); U.Cellule(g, gr.Risque, 3); U.Cellule(g, gr.TTaille, 4);

            var cadre = new Border();
            cadre.CornerRadius = new CornerRadius(8);
            cadre.Padding = new Thickness(10, 7, 12, 7);
            cadre.Margin = new Thickness(6, 1, 6, 1);
            cadre.Background = Brushes.Transparent;
            cadre.Child = g;
            cadre.Cursor = Cursors.Hand;
            cadre.ToolTip = L.T("Voir cette appli et ses choix");
            ToolTipService.SetInitialShowDelay(cadre, 900);
            cadre.MouseEnter += delegate { if (!ReferenceEquals(choisieG, gr)) cadre.Background = Coul.P(Coul.Survol); };
            cadre.MouseLeave += delegate { FondG(gr); };
            cadre.MouseLeftButtonUp += delegate (object s, MouseButtonEventArgs e)
            {
                var src = e.OriginalSource as DependencyObject;
                while (src != null && !ReferenceEquals(src, cadre))
                {
                    if (src is System.Windows.Controls.Primitives.ToggleButton || src is System.Windows.Controls.Primitives.ButtonBase) return;
                    src = src is Visual ? VisualTreeHelper.GetParent(src) : null;
                }
                U.Proteger(delegate { ClicGroupe(gr); });
            };
            gr.Cadre = cadre;
            gr.Case = cb;
        }

        void MajGroupe(Groupe gr)
        {
            if (gr == null || gr.Cadre == null || gr.Lignes.Count < 2) return;
            var ls = gr.Lignes;
            int n = ls.Count, c = ls.Count(l => coches.Contains(l.R.Id));
            gr.TNom.Text = L.T(gr.Cle);
            gr.TSous.Text = L.T(U.Pluriel(n, "choix", "choix")) + " · " + (c == n ? L.T("tout coché") : c == 0 ? L.T("rien de coché") : L.T(U.Pluriel(c, "coché", "cochés")));
            bool inconnue = gr.Octets == 0 && ls.Any(l => l.R.Analyse != null && l.R.Analyse.Octets < 0);
            gr.TTaille.Text = inconnue ? L.T("taille inconnue") : U.Taille(gr.Octets);
            bool ouvert = ouverts.Contains(gr.Cle) || TexteRecherche.Length > 0;
            gr.Fleche.Text = U.Chr(ouvert ? "E70D" : "E76C");
            System.Windows.Automation.AutomationProperties.SetName(gr.Case, L.T(gr.Cle));
            maj = true;
            gr.Case.IsChecked = c == 0 ? false : c == n ? (bool?)true : null;
            maj = false;
            // Le risque le plus haut parmi ce qui est coché : une ligne orange cochée se voit même appli repliée.
            string niv = ls.Where(l => coches.Contains(l.R.Id)).Select(l => l.R.Niveau).OrderByDescending(x => x == "C" ? 2 : x == "A" ? 1 : 0).FirstOrDefault();
            if (niv == "A" || niv == "C") { var rq = U.Risque(niv); rq.HorizontalAlignment = HorizontalAlignment.Left; gr.Risque.Child = rq; }
            else gr.Risque.Child = null;
        }

        // La case d'une appli : tout coché -> tout décoché ; sinon tout coché, sauf les lignes rouges (elles se cochent à part).
        void CocherGroupe(Groupe gr)
        {
            var possibles = gr.Lignes.Where(l => l.R.Niveau != "C").ToList();
            bool oui = !(possibles.Count > 0 && possibles.All(l => coches.Contains(l.R.Id)));
            maj = true;
            try
            {
                foreach (var l in gr.Lignes)
                {
                    if (oui && l.R.Niveau == "C") continue;
                    if (oui) coches.Add(l.R.Id); else coches.Remove(l.R.Id);
                    choix[l.R.Id] = oui;
                    l.Case.IsChecked = oui;
                }
            }
            finally { maj = false; }
            MajGroupe(gr);
            RafraichirPanneauGroupe(gr);
            MajCompteur();
            MajEtat();
        }

        // Nom et sous-titre d'une ligne : seule, le nom de l'appli ; sous son appli, le choix (« Cache », « Downloaded Songs »,
        // « Corbeille »…), en retrait.
        void Habiller(Ligne l, bool enfant)
        {
            var r = l.R;
            string nom, sous = SousTitreLigne(r);
            if (!enfant || l.G.Cle == "Windows") nom = L.T(r.Titre);
            else if (r.Categorie == "Navigateurs" && !string.IsNullOrEmpty(r.Nature)) { nom = L.T(r.Nature); sous = Fichiers(r); }
            else
            {
                string reste = r.Nom.StartsWith(l.G.Cle, StringComparison.OrdinalIgnoreCase) ? r.Nom.Substring(l.G.Cle.Length).Trim(' ', '-', ':').Trim() : "";
                if (reste.Length > 0) { nom = reste; sous = (string.IsNullOrEmpty(r.Nature) ? "" : L.T(r.Nature) + " · ") + Fichiers(r); }
                else { nom = L.T(string.IsNullOrEmpty(r.Nature) ? r.Titre : r.Nature); sous = Fichiers(r); }
            }
            l.Nom = nom;
            l.TNom.Text = nom;
            l.TSous.Text = sous;
            l.Cadre.Margin = new Thickness(enfant ? 44 : 6, 1, 6, 1);
            l.Cadre.Visibility = Visibility.Visible;
        }

        static string Fichiers(RegleNettoyage r)
        {
            if (r.Gestionnaire != null) return L.T("Nettoyeur de Windows");
            return r.Analyse == null ? "…" : L.T(U.Pluriel(r.Analyse.Fichiers, "fichier", "fichiers"));
        }

        // Comme FluentCleaner : un clic sur la colonne du tri inverse le sens ; l'autre colonne part du plus gros, ou de A.
        void Trier(bool parNom)
        {
            if (triNom == parNom) decroissant = !decroissant;
            else { triNom = parNom; decroissant = !parNom; }
            Placer();
        }

        void MajEntetes()
        {
            Action<Button, bool> P = delegate (Button b, bool actif)
            {
                var sp = b.Content as StackPanel;
                if (sp == null || sp.Children.Count < 2) return;
                var t = (TextBlock)sp.Children[0];
                var fl = (TextBlock)sp.Children[1];
                t.Foreground = Coul.P(actif ? Coul.Texte : Coul.Sous);
                fl.Visibility = actif ? Visibility.Visible : Visibility.Hidden;
                fl.Text = U.Chr(decroissant ? "E70D" : "E70E");
                fl.Foreground = Coul.P(actif ? Coul.Texte : Coul.Sous);
            };
            P(enteteNom, triNom);
            P(enteteTaille, !triNom);
        }

        // ===================== Une ligne =====================
        Ligne CreerLigne(RegleNettoyage r)
        {
            var l = new Ligne { R = r };
            l.Nom = L.T(r.Titre);
            var g = Colonnes();
            var cb = new CheckBox();
            var stc = U.Style("Case");
            if (stc != null) cb.Style = stc;
            cb.VerticalAlignment = VerticalAlignment.Center;
            System.Windows.Automation.AutomationProperties.SetName(cb, L.T(Nettoyage.Libelle(r)));
            cb.IsChecked = coches.Contains(r.Id);
            cb.Checked += delegate
            {
                if (maj) return;
                if (!Confirmer(r)) { maj = true; cb.IsChecked = false; maj = false; return; }
                coches.Add(r.Id);
                choix[r.Id] = true;
                MajGroupe(l.G);
                RafraichirPanneauGroupe(l.G);
                MajCompteur();
                MajEtat();
            };
            cb.Unchecked += delegate { if (maj) return; coches.Remove(r.Id); choix[r.Id] = false; MajGroupe(l.G); RafraichirPanneauGroupe(l.G); MajCompteur(); MajEtat(); };
            cb.KeyDown += delegate (object s, KeyEventArgs e) { if (e.Key == Key.Enter) { e.Handled = true; Ouvrir(l); } };

            var ic = U.Icone(GlypheDe(r), Couleur, 30, 8, 14);
            ic.HorizontalAlignment = HorizontalAlignment.Left;

            var textes = new StackPanel();
            textes.VerticalAlignment = VerticalAlignment.Center;
            textes.Margin = new Thickness(0, 0, 12, 0);
            var nom = U.Gras("", Coul.Texte, Police.Corps);
            nom.Text = l.Nom;
            nom.TextWrapping = TextWrapping.NoWrap;
            nom.TextTrimming = TextTrimming.CharacterEllipsis;
            var sous = U.Texte("", Coul.Sous, Police.Petit, new Thickness(0, 1, 0, 0));
            sous.Text = SousTitreLigne(r);
            sous.TextWrapping = TextWrapping.NoWrap;
            sous.TextTrimming = TextTrimming.CharacterEllipsis;
            textes.Children.Add(nom);
            textes.Children.Add(sous);

            var taille = U.Gras("", Coul.Texte, Police.Corps);
            taille.Text = TexteTaille(r);
            taille.TextWrapping = TextWrapping.NoWrap;
            taille.HorizontalAlignment = HorizontalAlignment.Right;
            taille.VerticalAlignment = VerticalAlignment.Center;

            U.Cellule(g, cb, 0); U.Cellule(g, ic, 1); U.Cellule(g, textes, 2);
            if (r.Niveau != "S") { var rq = U.Risque(r.Niveau); rq.HorizontalAlignment = HorizontalAlignment.Left; U.Cellule(g, rq, 3); }
            U.Cellule(g, taille, 4);

            var cadre = new Border();
            cadre.CornerRadius = new CornerRadius(8);
            cadre.Padding = new Thickness(10, 7, 12, 7);
            cadre.Margin = new Thickness(6, 1, 6, 1);
            cadre.Background = Brushes.Transparent;
            cadre.Child = g;
            cadre.Cursor = Cursors.Hand;
            cadre.ToolTip = L.T("Voir ce qui part et la liste des fichiers");
            ToolTipService.SetInitialShowDelay(cadre, 900);
            cadre.MouseEnter += delegate { if (!ReferenceEquals(choisie, l)) cadre.Background = Coul.P(Coul.Survol); };
            cadre.MouseLeave += delegate { Fond(l); };
            cadre.MouseLeftButtonUp += delegate (object s, MouseButtonEventArgs e)
            {
                var src = e.OriginalSource as DependencyObject;
                while (src != null && !ReferenceEquals(src, cadre))
                {
                    if (src is System.Windows.Controls.Primitives.ToggleButton || src is System.Windows.Controls.Primitives.ButtonBase) return;
                    src = src is Visual ? VisualTreeHelper.GetParent(src) : null;
                }
                U.Proteger(delegate { Ouvrir(l); });
            };
            l.Cadre = cadre;
            l.Case = cb;
            l.TNom = nom;
            l.TSous = sous;
            l.Texte = (l.Nom + " " + CleGroupe(r) + " " + r.Titre + " " + r.Nom + " " + L.T(r.Nature ?? "") + " " + L.T(r.Explication ?? "") + " " + L.T(r.Categorie ?? "") + " " + L.T(Coul.NomNiveau(r.Niveau))).ToLowerInvariant();
            return l;
        }

        void Fond(Ligne l)
        {
            if (l == null || l.Cadre == null) return;
            l.Cadre.Background = ReferenceEquals(choisie, l) ? (Brush)Coul.PA(Couleur, 0x24) : Brushes.Transparent;
        }

        // « Cache · 1 234 fichiers », « Nettoyeur de Windows » (déjà traduit : chaque morceau à part, sinon « Fichiers de
        // l'appli · 33 fichiers » serait pris pour « Fichiers {*} »).
        static string SousTitreLigne(RegleNettoyage r)
        {
            var a = r.Analyse;
            if (r.Gestionnaire != null) return L.T("Nettoyeur de Windows");
            string nature = string.IsNullOrEmpty(r.Nature) || r.Titre.IndexOf(r.Nature, StringComparison.OrdinalIgnoreCase) >= 0 ? "" : L.T(r.Nature) + " · ";
            return nature + (a == null ? "…" : L.T(U.Pluriel(a.Fichiers, "fichier", "fichiers")));
        }

        static string TexteTaille(RegleNettoyage r)
        {
            if (r.Analyse == null) return "…";
            if (r.Analyse.Octets < 0) return L.T("taille inconnue");
            return U.Taille(r.Analyse.Octets);
        }

        // Seules les lignes rouges demandent avant d'être cochées (Windows.old, la copie pour réinitialiser le PC).
        static bool Confirmer(RegleNettoyage r)
        {
            if (r.Niveau != "C") return true;
            return Boite.Montrer(ContenuConfirmer(r)) == MessageBoxResult.Yes;
        }

        static ContenuBoite ContenuConfirmer(RegleNettoyage r)
        {
            var c = new ContenuBoite();
            c.Titre = "Cocher « " + Nettoyage.Libelle(r) + " » ?";
            c.Niveau = r.Niveau;
            c.Intro = r.Explication;
            c.Blocs.Add(new[] { "Ce qui se passe après", r.Consequence });
            c.Choix.Add(new Choix("Annuler", MessageBoxResult.Cancel));
            c.Choix.Add(new Choix("Cocher", MessageBoxResult.Yes) { Principal = true, Glyphe = "E73E" });
            return c;
        }

        // Captures : la question posée quand on coche une ligne rouge.
        public static ContenuBoite ExempleConfirmer()
        {
            var r = Nettoyage.Charger().FirstOrDefault(x => x.Id == "Winsys:Previous Windows Installation" && !x.Masquee) ?? Nettoyage.Charger().First(x => !x.Masquee && x.Niveau == "C");
            return ContenuConfirmer(r);
        }

        void ToutCocher(bool oui)
        {
            maj = true;
            try
            {
                foreach (var l in lignes.Where(x => x.Visible))
                {
                    bool c = oui && l.R.Niveau != "C";
                    if (c) coches.Add(l.R.Id); else coches.Remove(l.R.Id);
                    choix[l.R.Id] = c;
                    l.Case.IsChecked = c;
                }
            }
            finally { maj = false; }
            foreach (var g in groupes) MajGroupe(g);
            RafraichirPanneauGroupe(choisieG);
            MajCompteur();
            MajEtat();
        }

        void Conseillee()
        {
            maj = true;
            try
            {
                choix.Clear();
                coches.Clear();
                foreach (var l in lignes)
                {
                    if (l.R.ParDefaut) coches.Add(l.R.Id);
                    l.Case.IsChecked = l.R.ParDefaut;
                }
            }
            finally { maj = false; }
            foreach (var g in groupes) MajGroupe(g);
            RafraichirPanneauGroupe(choisieG);
            MajCompteur();
            MajEtat();
        }

        // ===================== Panneau de droite : ce qui part, après, risque, fichiers =====================
        void Ouvrir(Ligne l)
        {
            if (l == null) return;
            var avant = choisie;
            var avantG = choisieG;
            choisie = l;
            choisieG = null;
            Fond(avant);
            FondG(avantG);
            Fond(l);
            RemplirPanneau(l.R);
            if (l.G != null && l.G.Lignes.Count > 1)
            {
                // Retour à l'appli entière.
                var g = l.G;
                var retour = U.Bouton(g.Cle, delegate { OuvrirGroupe(g); }, "BoutonLien", "E72B");
                retour.HorizontalAlignment = HorizontalAlignment.Left;
                retour.Margin = new Thickness(-6, 0, 0, 10);
                pilePanneau.Children.Insert(0, retour);
            }
            Disposer();
            defilePanneau.ScrollToHome();
        }

        void FermerPanneau()
        {
            var avant = choisie;
            var avantG = choisieG;
            choisie = null;
            choisieG = null;
            Fond(avant);
            FondG(avantG);
            Disposer();
            if (avant != null && avant.Case != null && avant.Cadre.IsVisible) avant.Case.Focus();
            else if (avantG != null && avantG.Case != null && avantG.Cadre.IsVisible) avantG.Case.Focus();
        }

        void FondG(Groupe g)
        {
            if (g == null || g.Cadre == null) return;
            g.Cadre.Background = ReferenceEquals(choisieG, g) ? (Brush)Coul.PA(Couleur, 0x24) : Brushes.Transparent;
        }

        void OuvrirGroupe(Groupe g)
        {
            if (g == null) return;
            var avant = choisie;
            var avantG = choisieG;
            choisie = null;
            choisieG = g;
            Fond(avant);
            FondG(avantG);
            FondG(g);
            RemplirPanneauGroupe(g);
            Disposer();
            defilePanneau.ScrollToHome();
        }

        // Une case cochée ou décochée dans l'appli montrée : le panneau se met à jour sans perdre sa place.
        void RafraichirPanneauGroupe(Groupe g)
        {
            if (g == null || !ReferenceEquals(choisieG, g) || defilePanneau == null) return;
            double y = defilePanneau.VerticalOffset;
            RemplirPanneauGroupe(g);
            defilePanneau.UpdateLayout();
            defilePanneau.ScrollToVerticalOffset(y);
        }

        // Le panneau d'une appli : sa taille, ses choix (un clic ouvre le choix), puis ses dossiers et ses fichiers, tous
        // choix ensemble.
        void RemplirPanneauGroupe(Groupe g)
        {
            var p = pilePanneau;
            p.Children.Clear();
            var ls = Trie(g.Lignes, l => l.Nom, l => l.Octets).ToList();
            var tete = U.Grille("Auto", "*", "Auto");
            var ic = U.Icone(g.Cle == "Windows" ? "E770" : GlypheDe(ls[0].R), Couleur, 40, 10, 18);
            ic.VerticalAlignment = VerticalAlignment.Top;
            ic.Margin = new Thickness(0, 2, 12, 0);
            var titres = new StackPanel();
            var titre = U.Gras("", Coul.Texte, Police.Carte);
            titre.Text = L.T(g.Cle);
            titre.TextWrapping = TextWrapping.Wrap;
            titres.Children.Add(titre);
            var sous = U.Texte("", Coul.Sous, Police.Petit, new Thickness(0, 2, 0, 0));
            sous.Text = g.TSous != null ? g.TSous.Text : "";
            titres.Children.Add(sous);
            var fermer = U.BoutonIcone("E711", "Fermer", FermerPanneau);
            fermer.VerticalAlignment = VerticalAlignment.Top;
            U.Cellule(tete, ic, 0); U.Cellule(tete, titres, 1); U.Cellule(tete, fermer, 2);
            p.Children.Add(tete);

            var chiffres = new WrapPanel();
            chiffres.Margin = new Thickness(0, 14, 0, 0);
            var t = U.Gras("", Couleur, Police.Section);
            bool inconnue = g.Octets == 0 && ls.Any(l => l.R.Analyse != null && l.R.Analyse.Octets < 0);
            t.Text = inconnue ? L.T("taille inconnue") : U.Taille(g.Octets);
            t.Margin = new Thickness(0, 0, 10, 0);
            chiffres.Children.Add(t);
            int nf = ls.Where(l => l.R.Gestionnaire == null && l.R.Analyse != null).Sum(l => l.R.Analyse.Fichiers);
            if (nf > 0)
            {
                var n = U.Texte(U.Pluriel(nf, "fichier", "fichiers"), Coul.Sous, Police.Corps);
                n.VerticalAlignment = VerticalAlignment.Bottom;
                n.Margin = new Thickness(0, 0, 0, 3);
                chiffres.Children.Add(n);
            }
            p.Children.Add(chiffres);
            string niv = ls.Select(l => l.R.Niveau).OrderByDescending(x => x == "C" ? 2 : x == "A" ? 1 : 0).First();
            var rq = U.Risque(niv);
            rq.HorizontalAlignment = HorizontalAlignment.Left;
            rq.Margin = new Thickness(0, 8, 0, 0);
            p.Children.Add(rq);
            var cochees = ls.Where(l => coches.Contains(l.R.Id)).Select(l => l.R).ToList();
            var bouton = U.Bouton("Nettoyer ce qui est coché ici", delegate { Lancer(cochees); }, null, Nettoyage.Glyphe);
            bouton.HorizontalAlignment = HorizontalAlignment.Left;
            bouton.Margin = new Thickness(0, 14, 0, 4);
            bouton.IsEnabled = Pret && !Nettoyage.EnCours && cochees.Any(r => r.Analyse != null && r.Analyse.Octets != 0);
            p.Children.Add(bouton);

            // Ses choix : nom, ce que c'est, coché ou non, taille ; un clic montre ce qui part, l'après et le risque.
            p.Children.Add(TitreBloc("Ses choix"));
            foreach (var l in ls) p.Children.Add(ElementChoix(l));
            p.Children.Add(U.Texte("Clique sur un choix pour voir ce qui part, ce qui se passe après et son risque.", Coul.Sous, Police.Petit, new Thickness(0, 6, 0, 0)));

            // Où est la place, tous choix ensemble, puis les plus gros fichiers.
            var dossiers = new Dictionary<string, long[]>(StringComparer.OrdinalIgnoreCase);
            var fichiers = new List<KeyValuePair<string, long>>();
            foreach (var l in ls)
            {
                var a = l.R.Analyse;
                if (a == null || l.R.Gestionnaire != null) continue;
                foreach (var d in a.Dossiers)
                {
                    long[] v;
                    if (!dossiers.TryGetValue(d.Key, out v)) dossiers[d.Key] = v = new long[2];
                    v[0] += d.Value[0]; v[1] += d.Value[1];
                }
                for (int i = 0; i < a.Exemples.Count; i++)
                    fichiers.Add(new KeyValuePair<string, long>(a.Exemples[i], i < a.TaillesExemples.Count ? a.TaillesExemples[i] : -1));
            }
            if (dossiers.Count > 0)
            {
                var ds = dossiers.OrderByDescending(x => x.Value[0]).ToList();
                p.Children.Add(TitreBloc(ds.Count > 1 ? "Dossiers" : "Dossier"));
                foreach (var d in ds.Take(6)) p.Children.Add(ElementFichier(d.Key, null, d.Value[0], U.Pluriel((int)d.Value[1], "fichier", "fichiers")));
                if (ds.Count > 6) p.Children.Add(U.Texte("et " + (ds.Count - 6) + " autres dossiers", Coul.Sous, Police.Petit, new Thickness(0, 4, 0, 0)));
            }
            if (fichiers.Count > 0)
            {
                p.Children.Add(TitreBloc("Les fichiers qui partent"));
                var fs = fichiers.OrderByDescending(x => x.Value).Take(200).ToList();
                foreach (var f in fs)
                {
                    int s = f.Key.LastIndexOf('\\');
                    p.Children.Add(ElementFichier(s < 0 ? f.Key : f.Key.Substring(s + 1), s < 0 ? null : f.Key.Substring(0, s), f.Value, null));
                }
                int reste = Math.Max(nf, fichiers.Count) - fs.Count;
                if (reste > 0) p.Children.Add(U.Texte("et " + reste + " autres fichiers", Coul.Sous, Police.Petit, new Thickness(0, 6, 0, 0)));
            }
        }

        // Un choix dans le panneau d'une appli : son nom, ce que c'est (« pas coché » s'il ne l'est pas), son risque, sa
        // taille ; un clic l'ouvre.
        UIElement ElementChoix(Ligne l)
        {
            var g = U.Grille("*", "Auto");
            var pile = new StackPanel();
            var n = U.Texte("", Coul.Texte, Police.Corps);
            n.Text = l.Nom ?? "";
            n.TextWrapping = TextWrapping.Wrap;
            pile.Children.Add(n);
            var d = U.Texte("", Coul.Discret, Police.Petit);
            d.Text = (l.TSous != null ? l.TSous.Text : "") + (coches.Contains(l.R.Id) ? "" : " · " + L.T("pas coché"));
            d.TextWrapping = TextWrapping.NoWrap;
            d.TextTrimming = TextTrimming.CharacterEllipsis;
            pile.Children.Add(d);
            if (l.R.Niveau != "S")
            {
                var rq = U.Risque(l.R.Niveau);
                rq.HorizontalAlignment = HorizontalAlignment.Left;
                rq.Margin = new Thickness(0, 3, 0, 0);
                pile.Children.Add(rq);
            }
            U.Cellule(g, pile, 0);
            var t = U.Texte("", Coul.Sous, Police.Petit);
            t.Text = TexteTaille(l.R);
            t.Margin = new Thickness(12, 2, 0, 0);
            t.VerticalAlignment = VerticalAlignment.Top;
            U.Cellule(g, t, 1);
            var b = new Border();
            b.CornerRadius = new CornerRadius(8);
            b.Padding = new Thickness(8, 6, 8, 6);
            b.Margin = new Thickness(-8, 1, -8, 1);
            b.Background = Brushes.Transparent;
            b.Cursor = Cursors.Hand;
            b.Child = g;
            b.MouseEnter += delegate { b.Background = Coul.P(Coul.Survol); };
            b.MouseLeave += delegate { b.Background = Brushes.Transparent; };
            b.MouseLeftButtonUp += delegate { U.Proteger(delegate { Ouvrir(l); }); };
            return b;
        }

        void RemplirPanneau(RegleNettoyage r)
        {
            var p = pilePanneau;
            p.Children.Clear();
            var a = r.Analyse;
            var tete = U.Grille("Auto", "*", "Auto");
            var ic = U.Icone(GlypheDe(r), Couleur, 40, 10, 18);
            ic.VerticalAlignment = VerticalAlignment.Top;
            ic.Margin = new Thickness(0, 2, 12, 0);
            var titres = new StackPanel();
            var titre = U.Gras("", Coul.Texte, Police.Carte);
            titre.Text = L.T(r.Titre);
            titre.TextWrapping = TextWrapping.Wrap;
            titres.Children.Add(titre);
            titres.Children.Add(U.Texte(r.Gestionnaire != null ? "Nettoyeur de Windows" : (r.Nature ?? ""), Coul.Sous, Police.Petit, new Thickness(0, 2, 0, 0)));
            var fermer = U.BoutonIcone("E711", "Fermer", FermerPanneau);
            fermer.VerticalAlignment = VerticalAlignment.Top;
            U.Cellule(tete, ic, 0); U.Cellule(tete, titres, 1); U.Cellule(tete, fermer, 2);
            p.Children.Add(tete);

            // Taille et nombre de fichiers, risque, puis le bouton pour ne nettoyer que ça.
            var chiffres = new WrapPanel();
            chiffres.Margin = new Thickness(0, 14, 0, 0);
            var t = U.Gras("", Couleur, Police.Section);
            t.Text = TexteTaille(r);
            t.Margin = new Thickness(0, 0, 10, 0);
            chiffres.Children.Add(t);
            if (a != null && r.Gestionnaire == null)
            {
                var n = U.Texte(U.Pluriel(a.Fichiers, "fichier", "fichiers"), Coul.Sous, Police.Corps);
                n.VerticalAlignment = VerticalAlignment.Bottom;
                n.Margin = new Thickness(0, 0, 0, 3);
                chiffres.Children.Add(n);
            }
            p.Children.Add(chiffres);
            var rq = U.Risque(r.Niveau);
            rq.HorizontalAlignment = HorizontalAlignment.Left;
            rq.Margin = new Thickness(0, 8, 0, 0);
            p.Children.Add(rq);
            var seul = U.Bouton("Nettoyer seulement ça", delegate { Lancer(new List<RegleNettoyage> { r }); }, null, Nettoyage.Glyphe);
            seul.HorizontalAlignment = HorizontalAlignment.Left;
            seul.Margin = new Thickness(0, 14, 0, 4);
            seul.IsEnabled = Pret && !Nettoyage.EnCours && a != null && a.Octets != 0;
            p.Children.Add(seul);

            Bloc(p, "Ce qui part", r.Explication, Coul.Texte);
            Bloc(p, "Ce qui se passe après", r.Consequence, r.Niveau == "S" ? Coul.Texte : Coul.Niveau(r.Niveau));
            if (r.Gestionnaire != null)
                Bloc(p, "Comment", "Tweakium appelle le nettoyeur « " + r.Gestionnaire + " » de Windows, le même que le Nettoyage de disque. C'est lui qui trouve et supprime ses fichiers.", Coul.Texte);
            else if (a != null && a.Dossiers.Count > 0)
            {
                // Où est la place (les plus gros dossiers d'abord), puis les fichiers un par un.
                var ds = a.Dossiers.OrderByDescending(x => x.Value[0]).ToList();
                p.Children.Add(TitreBloc(ds.Count > 1 ? "Dossiers" : "Dossier"));
                foreach (var d in ds.Take(6)) p.Children.Add(ElementFichier(d.Key, null, d.Value[0], U.Pluriel((int)d.Value[1], "fichier", "fichiers")));
                if (ds.Count > 6) p.Children.Add(U.Texte("et " + (ds.Count - 6) + " autres dossiers", Coul.Sous, Police.Petit, new Thickness(0, 4, 0, 0)));
                bool corbeille = r.Id == Nettoyage.IdCorbeille;
                p.Children.Add(TitreBloc(corbeille ? "Ce qui est dans la corbeille" : "Les fichiers qui partent"));
                int montres = Math.Min(a.Exemples.Count, 200);
                for (int i = 0; i < montres; i++)
                {
                    string f = a.Exemples[i];
                    int s = f.LastIndexOf('\\');
                    p.Children.Add(ElementFichier(s < 0 ? f : f.Substring(s + 1), s < 0 ? null : f.Substring(0, s), i < a.TaillesExemples.Count ? a.TaillesExemples[i] : -1, null));
                }
                int reste = corbeille ? a.Exemples.Count - montres : a.Fichiers - montres;
                if (reste > 0) p.Children.Add(U.Texte("et " + reste + " autres fichiers", Coul.Sous, Police.Petit, new Thickness(0, 6, 0, 0)));
            }
            if (a != null && a.Erreur != null) Bloc(p, "Pas tout lu", a.Erreur, Coul.Sous);
            Bloc(p, "D'où vient la règle", (r.Source == "Winapp2" ? "Winapp2.ini (projet Winapp2)" : r.Source == "AITools" ? "ai-tools.ini (pack AI Tools de FluentCleaner)" : r.Source + ".ini (FluentCleaner)") + " : « " + r.Nom + " ». Le registre n'est jamais nettoyé.", Coul.Sous);
            if (!string.IsNullOrEmpty(r.Avertissement)) Bloc(p, "Note des auteurs de la règle (en anglais)", r.Avertissement, Coul.Sous);
        }

        static TextBlock TitreBloc(string texte)
        {
            var t = U.Gras(texte, Coul.Sous, Police.Petit);
            t.Margin = new Thickness(0, 18, 0, 6);
            return t;
        }

        static void Bloc(StackPanel p, string titre, string texte, string couleur)
        {
            if (string.IsNullOrEmpty(texte)) return;
            p.Children.Add(TitreBloc(titre));
            var t = U.Texte(texte, couleur, Police.Corps);
            t.LineHeight = 19;
            p.Children.Add(t);
        }

        // Un fichier (ou un dossier) : son nom, sa taille à droite, son dossier en dessous ; le chemin entier en infobulle.
        static UIElement ElementFichier(string nom, string dossier, long octets, string plus)
        {
            var g = U.Grille("*", "Auto");
            g.Margin = new Thickness(0, 3, 0, 3);
            var pile = new StackPanel();
            var n = U.Texte("", Coul.Texte, Police.Corps);
            n.Text = nom ?? "";
            // Un dossier se lit en entier (la fin du chemin est ce qui compte) ; un fichier tient sur une ligne.
            n.TextWrapping = dossier == null ? TextWrapping.Wrap : TextWrapping.NoWrap;
            n.TextTrimming = TextTrimming.CharacterEllipsis;
            pile.Children.Add(n);
            string bas = dossier ?? plus;
            if (!string.IsNullOrEmpty(bas))
            {
                var d = U.Texte("", Coul.Discret, Police.Petit);
                d.Text = dossier != null ? dossier : L.T(plus);
                d.TextWrapping = TextWrapping.NoWrap;
                d.TextTrimming = TextTrimming.CharacterEllipsis;
                pile.Children.Add(d);
            }
            g.ToolTip = dossier != null ? dossier + "\\" + nom : nom;
            U.Cellule(g, pile, 0);
            if (octets >= 0)
            {
                var t = U.Texte("", Coul.Sous, Police.Petit);
                t.Text = U.Taille(octets);
                t.Margin = new Thickness(12, 2, 0, 0);
                t.VerticalAlignment = VerticalAlignment.Top;
                U.Cellule(g, t, 1);
            }
            return g;
        }

        // ===================== Nettoyer =====================
        void Lancer(List<RegleNettoyage> sel)
        {
            if (!Pret || Nettoyage.EnCours) return;
            sel = sel.Where(r => r.Analyse != null && r.Analyse.Octets != 0).ToList();
            if (sel.Count == 0) return;
            if (Boite.Montrer(Nettoyage.Confirmation(sel, false)) != MessageBoxResult.Yes) return;
            arreterAnalyse = true;   // les dernières lignes non cochées : pas la peine de finir de les mesurer
            var o = Progression.Commencer(Nettoyage.Cle, "Nettoyage", Couleur, Nettoyage.Glyphe);
            o.Arreter = delegate { arreter = true; };
            o.QuestionArret = "Arrêter le nettoyage ? Ce qui est déjà supprimé le reste.";
            arreter = false;
            BilanNettoyage b = null;
            MajCompteur();
            MajEtat();
            U.Fond(delegate { b = Nettoyage.Nettoyer(sel, o, delegate { return arreter; }); }, delegate
            {
                if (b == null) { Progression.Finir(o, 2, "Le nettoyage n'a pas pu se faire : voir le journal."); MajCompteur(); MajEtat(); return; }
                Progression.Finir(o, b.Arrete ? 3 : (b.Octets == 0 && b.Erreurs.Count > 0 ? 2 : 1), Nettoyage.Fin(b));
                analysee = false;
                if (enAnalyse) { U.Plus_tard(Reanalyser); return; }
                Analyser();   // ce qui reste, à jour
            });
        }

        // Après un nettoyage lancé pendant la fin d'une analyse : la nouvelle analyse attend que l'ancienne s'arrête.
        void Reanalyser()
        {
            if (enAnalyse) { var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) }; t.Tick += delegate { t.Stop(); Reanalyser(); }; t.Start(); return; }
            Analyser();
        }

        // ===================== Recherche, compteur, état =====================
        static bool Correspond(Ligne l, string q) { return q.Length == 0 || l.Texte.Contains(q); }

        public override void QuandFiltre()
        {
            string q = TexteRecherche.ToLowerInvariant();
            foreach (var l in lignes) l.Visible = Correspond(l, q);
            Placer();
            MajCompteur();
        }

        long TotalCoche() { return lignes.Where(l => coches.Contains(l.R.Id)).Sum(l => l.Octets); }

        void MajEtat()
        {
            if (tEtat == null) return;
            long tCoche = TotalCoche();
            long tTout = lignes.Sum(l => l.Octets);
            if (enAnalyse && !pretCoches)
            {
                int n = totalRegles, i = faites;
                tEtat.Text = L.T("Je regarde ce qui peut partir…");
                tSousEtat.Text = L.T(n > 0 ? "Analyse : " + i + " sur " + n : "Seulement les applis installées sur ce PC. Rien n'est supprimé pendant ce temps.");
                barre.Visibility = Visibility.Visible;
                barre.Poser(n > 0 ? (double)i / n : -1, Couleur, null);
                tTotal.Text = U.Taille(tCoche);
                tTotalSous.Text = L.T("coché pour l'instant");
                return;
            }
            barre.Visibility = enAnalyse ? Visibility.Visible : Visibility.Collapsed;
            if (enAnalyse) barre.Poser(totalRegles > 0 ? (double)faites / totalRegles : -1, Couleur, null);
            if (Nettoyage.EnCours) { tEtat.Text = L.T("Nettoyage en cours…"); tSousEtat.Text = L.T("Suis-le juste en dessous. Ce qui est déjà supprimé le reste si tu arrêtes."); }
            else if (!analysee && !enAnalyse) { tEtat.Text = L.T("Je regarde ce qui peut partir…"); tSousEtat.Text = ""; }
            else if (lignes.Count == 0 && !enAnalyse) { tEtat.Text = L.T("Ton PC est déjà propre."); tSousEtat.Text = L.T("Aucune appli de ce PC n'a de cache, de journal ou de fichier temporaire à supprimer."); }
            else
            {
                tEtat.Text = L.T("Analyse terminée en " + (tempsAnalyse / 1000.0).ToString("0.0", L.Culture) + " s");
                tSousEtat.Text = L.T(enAnalyse ? "Je mesure encore les lignes non cochées (anciennes mises à jour, pilotes…). Tu peux déjà nettoyer."
                                               : "Coche ou décoche, puis « Nettoyer ». Clique sur une ligne pour voir ses fichiers.");
            }
            tTotal.Text = U.Taille(tCoche);
            tTotalSous.Text = L.T("coché sur " + U.Taille(tTout));
        }

        public override void MajCompteur()
        {
            if (Compteur == null || boutonNettoyer == null) return;
            var cochees = lignes.Where(l => coches.Contains(l.R.Id)).ToList();
            long tCoche = cochees.Sum(l => l.Octets);
            bool pret = Pret;
            Compteur.Text = !pret && enAnalyse ? L.T("Analyse en cours…")
                          : cochees.Count == 0 ? L.T("Coche ce que tu veux supprimer.")
                          : L.T(U.Pluriel(cochees.Count, "ligne cochée", "lignes cochées")) + "  ·  " + U.Taille(tCoche);
            Libelle(boutonNettoyer, tCoche > 0 ? "Nettoyer (" + U.Taille(tCoche) + ")" : "Nettoyer");
            boutonNettoyer.IsEnabled = pret && cochees.Count > 0 && !Nettoyage.EnCours;
            if (boutonAnalyser != null) boutonAnalyser.IsEnabled = !enAnalyse && !Nettoyage.EnCours;
            if (boutonConseil != null) boutonConseil.IsEnabled = lignes.Count > 0;
            if (caseTout != null)
            {
                var vis = lignes.Where(l => l.Visible && l.R.Niveau != "C").ToList();
                maj = true;
                caseTout.IsChecked = vis.Count > 0 && vis.All(l => coches.Contains(l.R.Id));
                maj = false;
                caseTout.IsEnabled = vis.Count > 0;
            }
        }

        static void Libelle(Button b, string texte)
        {
            var sp = b.Content as StackPanel;
            if (sp != null && sp.Children.Count > 1 && sp.Children[1] is TextBlock) ((TextBlock)sp.Children[1]).Text = L.T(texte);
            else b.Content = L.T(texte);
        }

        // ===================== Captures =====================
        // null : panneau fermé, applis repliées, tri par taille ; « panneau » : la plus grosse ligne de fichiers ouverte ;
        // « groupe » : une appli déroulée et montrée dans le panneau ; « tri-nom » : tri par nom.
        public void PourCapture(string quoi)
        {
            if (pileLignes == null) return;
            if (quoi == null)
            {
                if (choisie != null || choisieG != null) FermerPanneau();
                ouverts.Clear();
                triNom = false; decroissant = true; Placer();
                if (defileLignes != null) defileLignes.ScrollToHome();
                return;
            }
            if (quoi == "panneau")
            {
                var l = lignes.Where(x => x.R.Gestionnaire == null && x.R.Analyse != null && x.R.Analyse.Exemples.Count > 0).OrderByDescending(x => x.Octets).FirstOrDefault()
                        ?? lignes.OrderByDescending(x => x.Octets).FirstOrDefault();
                if (l != null && l.G != null && l.G.Lignes.Count > 1) { ouverts.Add(l.G.Cle); Placer(); }
                if (l != null) Ouvrir(l);
            }
            else if (quoi == "groupe")
            {
                // La plus grosse appli qui a plusieurs choix, déroulée (Windows en dernier recours : elle en a beaucoup).
                var g = groupes.Where(x => x.Lignes.Count > 1).OrderBy(x => x.Cle == "Windows" ? 1 : 0).ThenByDescending(x => x.Octets).FirstOrDefault();
                if (g != null) { ouverts.Add(g.Cle); Placer(); OuvrirGroupe(g); }
            }
            else if (quoi == "tri-nom") { triNom = true; decroissant = false; Placer(); }
            else if (quoi.StartsWith("regle:", StringComparison.Ordinal))
            {
                // Une règle précise, panneau ouvert (« regle:<id> », ex. les caches de ChatGPT) ; rien si elle n'est pas montrée.
                var l = lignes.FirstOrDefault(x => x.Visible && x.R.Id == quoi.Substring(6));
                if (l != null && l.G != null && l.G.Lignes.Count > 1) { ouverts.Add(l.G.Cle); Placer(); }
                if (l != null) Ouvrir(l);
            }
        }
    }
}
