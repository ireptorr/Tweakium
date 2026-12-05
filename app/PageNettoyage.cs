// Tweakium : page « Nettoyage » (catégorie Système). Les règles de Winapp2 et de FluentCleaner, seulement pour les
// applis de ce PC, rangées par catégorie dans des blocs repliables. Chaque ligne dit ce qui part, ce qui se passe après
// et son risque (Sans risque / Prudence / Risqué), avec sa taille. Détails : les dossiers et quelques fichiers.
// Cocher une ligne orange ou rouge demande d'abord ; rien de risqué n'est coché d'office. Le moteur est dans Nettoyage.cs.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Tweakium
{
    public class PageNettoyage : Page
    {
        class Ligne
        {
            public RegleNettoyage R;
            public Border Cadre;
            public CheckBox Case;
            public BlocsTypes.Element E;
            public string Texte;
        }

        readonly List<Ligne> lignes = new List<Ligne>();
        readonly HashSet<string> coches = new HashSet<string>();
        BlocsTypes blocs;
        Cartes.Bandeau bandeau;
        BarreProgression barre;
        Cartes.Chiffre cCoche, cTrouve, cApplis;
        Button boutonNettoyer, boutonAnalyser, boutonConseil;
        bool analysee, enAnalyse, maj;
        volatile bool arreter;
        int vides;

        // Blocs : même ordre que Nettoyage.Categories, icônes de la couleur de la page.
        static readonly string[][] TypesBlocs =
        {
            new[] { "Windows", "E770", "Fichiers temporaires, journaux et caches de Windows" },
            new[] { "Nettoyage de disque de Windows", "EDA2", "Les nettoyeurs de Windows, appelés directement" },
            new[] { "Navigateurs", "E774", "Caches seulement : mots de passe, cookies, historique et onglets ne sont jamais touchés" },
            new[] { "Jeux", "E7FC", "Lanceurs et jeux : caches, journaux, rapports de plantage" },
            new[] { "Internet et messagerie", "E8BD", "Messageries, partage et appels" },
            new[] { "Multimédia", "E8B2", "Musique, vidéo, photo et dessin" },
            new[] { "Applications", "E71D", "Les autres applis de ce PC" },
            new[] { "Utilitaires", "E90F", "Petits outils, pilotes et logiciels des fabricants" }
        };

        public PageNettoyage()
        {
            Cle = Nettoyage.Cle; Titre = "Nettoyage"; Glyphe = Nettoyage.Glyphe;
            SousTitre = "Caches, journaux et fichiers temporaires des applis de ce PC. Chaque ligne dit ce qui part, ce qui se passe après, et si c'est risqué.";
            AvecRecherche = true;
            AvecLegende = true;
        }

        protected override void Remplir()
        {
            bandeau = Cartes.NouveauBandeau(Couleur, "Je regarde ce qui peut partir…", "Seulement les applis installées sur ce PC. Rien n'est supprimé pendant ce temps.");
            Liste.Children.Add(bandeau.Cadre);
            barre = new BarreProgression(6, 3);
            barre.Margin = new Thickness(0, -4, 0, 14);
            barre.Poser(-1, Couleur, null);
            Liste.Children.Add(barre);
            cCoche = Cartes.NouveauChiffre("Coché, à libérer", "E73E");
            cTrouve = Cartes.NouveauChiffre("Trouvé en tout", "E721");
            cApplis = Cartes.NouveauChiffre("Applis reconnues", "E71D");
            Liste.Children.Add(Cartes.Rangee(cCoche, cTrouve, cApplis));
            var zone = Progression.Zone(Nettoyage.Cle, Nettoyage.CleTuile);
            zone.Margin = new Thickness(0, 2, 0, 10);
            Liste.Children.Add(zone);

            blocs = new BlocsTypes("Nettoyage");
            blocs.Couleur = Couleur;
            blocs.Fige = delegate { return TexteRecherche.Length > 0; };
            blocs.TexteCompte = delegate (BlocsTypes.Bloc b, bool fige)
            {
                var ls = b.Elements.Where(x => !fige || x.Visible).Select(x => (Ligne)x.Objet).ToList();
                long t = ls.Where(l => l.R.Analyse != null && l.R.Analyse.Octets > 0).Sum(l => l.R.Analyse.Octets);
                int k = ls.Count(l => coches.Contains(l.R.Id));
                return L.T(U.Pluriel(ls.Count, "ligne", "lignes")) + "  ·  " + U.Taille(t) + (k > 0 ? "  ·  " + L.T(U.Pluriel(k, "cochée", "cochées")) : "");
            };
            blocs.Construire(TypesBlocs.Select(t => new TypeLogiciel(t[0], t[1], Couleur, t[2])));
            Liste.Children.Add(blocs.Zone);
            Liste.Children.Add(CarteJamais());

            AjouterBouton(blocs.CreerBoutonTout());
            boutonConseil = U.Bouton("Sélection conseillée", Conseillee, "BoutonLien", "E73E");
            boutonConseil.ToolTip = L.T("Coche seulement les lignes sans risque, comme la tuile « Nettoyer le PC » de l'Accueil.");
            AjouterBouton(boutonConseil);
            boutonAnalyser = U.Bouton("Analyser à nouveau", Analyser, null, "E72C");
            AjouterBouton(boutonAnalyser);
            boutonNettoyer = Etapes.Principal("Nettoyer", Lancer, Nettoyage.Glyphe, Couleur);
            AjouterBouton(boutonNettoyer);
            MajCompteur();
        }

        public bool EnAnalyse { get { return enAnalyse; } }

        public override void Affichee()
        {
            if (!analysee && !enAnalyse) Analyser();
        }

        // ----- Analyse : applis présentes, puis la taille de chaque règle (rien n'est supprimé) -----
        void Analyser()
        {
            if (enAnalyse || Nettoyage.EnCours || bandeau == null) return;
            enAnalyse = true;
            arreter = false;
            bandeau.Poser("Je regarde ce qui peut partir…", "Seulement les applis installées sur ce PC. Rien n'est supprimé pendant ce temps.");
            barre.Visibility = Visibility.Visible;
            barre.Poser(-1, Couleur, null);
            MajCompteur();
            List<RegleNettoyage> liste = null;
            var chrono = Stopwatch.StartNew();
            long dernier = -1000;
            U.Fond(delegate
            {
                liste = Nettoyage.Detectees();
                // Les nettoyeurs de Windows (parfois lents) en dernier : les lignes de fichiers avancent vite.
                var ordre = liste.Where(r => r.Gestionnaire == null).Concat(liste.Where(r => r.Gestionnaire != null)).ToList();
                Nettoyage.Analyser(ordre, delegate (int i, int n, RegleNettoyage r)
                {
                    if (chrono.ElapsedMilliseconds - dernier < 120 && r != null) return;
                    dernier = chrono.ElapsedMilliseconds;
                    string nom = r != null ? Nettoyage.Libelle(r) : "";
                    U.SurUI(delegate
                    {
                        barre.Poser(n > 0 ? (double)i / n : -1, Couleur, null);
                        bandeau.Poser("Je regarde ce qui peut partir…", "Analyse : " + i + " sur " + n + (nom.Length > 0 ? "  ·  " + nom : ""));
                    });
                }, delegate { return arreter; });
            }, delegate
            {
                enAnalyse = false;
                analysee = true;
                Programme.Trace("Nettoyage : " + (liste == null ? 0 : liste.Count) + " règles pour ce PC, analysées en " + chrono.ElapsedMilliseconds + " ms");
                Montrer(liste ?? new List<RegleNettoyage>());
            });
        }

        void Montrer(List<RegleNettoyage> liste)
        {
            lignes.Clear();
            coches.Clear();
            var avec = liste.Where(r => r.Analyse != null && (r.Analyse.Octets > 0 || (r.Analyse.Octets < 0 && r.Gestionnaire != null))).ToList();
            vides = liste.Count - avec.Count;
            var elements = new List<BlocsTypes.Element>();
            foreach (var r in avec.OrderBy(x => Array.IndexOf(Nettoyage.Categories, x.Categorie)).ThenByDescending(x => x.Analyse.Octets))
            {
                if (r.ParDefaut && r.Niveau == "S" && r.Analyse.Octets > 0) coches.Add(r.Id);
                var l = CreerLigne(r);
                lignes.Add(l);
                elements.Add(l.E);
            }
            blocs.Placer(elements);
            barre.Visibility = Visibility.Collapsed;
            long sur = avec.Where(r => coches.Contains(r.Id)).Sum(r => r.Analyse.Octets);
            if (avec.Count == 0) bandeau.Poser("Ton PC est déjà propre.", "Aucune appli de ce PC n'a de cache, de journal ou de fichier temporaire à supprimer.");
            else bandeau.Poser(sur > 0 ? U.Taille(sur) + " peuvent partir sans risque." : "Rien de sans risque à supprimer.",
                               "Coche ou décoche, puis « Nettoyer ». Les lignes orange ou rouges te demandent avant.");
            QuandFiltre();
            MajCompteur();
        }

        // ----- Une ligne : case, nom et nature, ce qui part, risque et ce qui se passe après, taille, Détails -----
        Ligne CreerLigne(RegleNettoyage r)
        {
            var l = new Ligne { R = r };
            var cadre = Cartes.LigneBloc(null);
            cadre.Padding = new Thickness(16, 10, 12, 10);
            var g = U.Grille("Auto", "*", "Auto", "Auto");
            var cb = new CheckBox();
            var stc = U.Style("Case");
            if (stc != null) cb.Style = stc;
            cb.Margin = new Thickness(0, 2, 12, 0);
            cb.VerticalAlignment = VerticalAlignment.Top;
            System.Windows.Automation.AutomationProperties.SetName(cb, L.T(Nettoyage.Libelle(r)));
            cb.IsChecked = coches.Contains(r.Id);
            cb.Checked += delegate
            {
                if (maj) return;
                if (!Confirmer(r)) { maj = true; cb.IsChecked = false; maj = false; return; }
                coches.Add(r.Id);
                MajCompteur();
            };
            cb.Unchecked += delegate { if (maj) return; coches.Remove(r.Id); MajCompteur(); };

            var textes = new StackPanel();
            var haut = new WrapPanel();
            var nom = U.Gras("", Coul.Texte, Police.Nom);
            nom.Text = L.T(r.Titre);
            nom.TextWrapping = TextWrapping.Wrap;
            nom.Margin = new Thickness(0, 0, 10, 0);
            nom.VerticalAlignment = VerticalAlignment.Center;
            haut.Children.Add(nom);
            if (!string.IsNullOrEmpty(r.Nature) && r.Nature != "Windows" && r.Titre.IndexOf(r.Nature, StringComparison.OrdinalIgnoreCase) < 0)
            {
                var pn = U.Pastille(r.Nature, Coul.Sous);
                pn.Margin = new Thickness(0, 1, 6, 1);
                haut.Children.Add(pn);
            }
            textes.Children.Add(haut);
            var quoi = U.Texte(r.Explication, Coul.Sous, Police.Petit, new Thickness(0, 3, 0, 0));
            quoi.LineHeight = 17;
            textes.Children.Add(quoi);
            // Le risque en toutes lettres, puis ce qui se passe après : c'est ce qu'il faut lire avant de cocher.
            var ligneRisque = U.Grille("Auto", "*");
            ligneRisque.Margin = new Thickness(0, 5, 0, 0);
            var risque = U.Risque(r.Niveau);
            risque.VerticalAlignment = VerticalAlignment.Top;
            risque.Margin = new Thickness(0, 0, 8, 0);
            var apres = U.Texte(r.Consequence, r.Niveau == "S" ? Coul.Sous : Coul.Neutre, Police.Petit);
            apres.LineHeight = 17;
            U.Cellule(ligneRisque, risque, 0); U.Cellule(ligneRisque, apres, 1);
            textes.Children.Add(ligneRisque);

            var taille = U.Gras("", Coul.Texte, Police.Nom);
            taille.Text = TexteTaille(r);
            taille.TextWrapping = TextWrapping.NoWrap;
            taille.Margin = new Thickness(16, 0, 8, 0);
            taille.VerticalAlignment = VerticalAlignment.Top;
            var det = U.Bouton("Détails", delegate { Details(r); }, "BoutonLien", null);
            det.VerticalAlignment = VerticalAlignment.Top;
            det.Margin = new Thickness(0, -6, 0, 0);
            System.Windows.Automation.AutomationProperties.SetName(det, L.T("Détails") + " : " + L.T(Nettoyage.Libelle(r)));
            U.Cellule(g, cb, 0); U.Cellule(g, textes, 1); U.Cellule(g, taille, 2); U.Cellule(g, det, 3);
            cadre.Child = g;
            cadre.Cursor = Cursors.Hand;
            cadre.MouseLeftButtonUp += delegate (object s, MouseButtonEventArgs e)
            {
                var src = e.OriginalSource as DependencyObject;
                while (src != null && !ReferenceEquals(src, cadre))
                {
                    if (src is System.Windows.Controls.Primitives.ButtonBase) return;
                    src = src is Visual ? VisualTreeHelper.GetParent(src) : null;
                }
                cb.IsChecked = cb.IsChecked != true;
            };
            l.Cadre = cadre;
            l.Case = cb;
            l.E = new BlocsTypes.Element { Type = r.Categorie, Carte = cadre, Objet = l };
            l.Texte = (L.T(r.Titre) + " " + r.Titre + " " + r.Nom + " " + L.T(r.Nature ?? "") + " " + L.T(r.Explication ?? "") + " " + L.T(r.Categorie ?? "") + " " + L.T(Coul.NomNiveau(r.Niveau))).ToLowerInvariant();
            return l;
        }

        static string TexteTaille(RegleNettoyage r)
        {
            if (r.Analyse == null) return "…";
            if (r.Analyse.Octets < 0) return L.T("taille inconnue");
            return U.Taille(r.Analyse.Octets);
        }

        // Cocher une ligne orange ou rouge : ce qui se passe après, d'abord.
        static bool Confirmer(RegleNettoyage r)
        {
            if (r.Niveau == "S") return true;
            var c = new ContenuBoite();
            c.Titre = "Cocher « " + Nettoyage.Libelle(r) + " » ?";
            c.Niveau = r.Niveau;
            c.Intro = r.Explication;
            c.Blocs.Add(new[] { "Ce qui se passe après", r.Consequence });
            c.Choix.Add(new Choix("Annuler", MessageBoxResult.Cancel));
            c.Choix.Add(new Choix("Cocher", MessageBoxResult.Yes) { Principal = true, Glyphe = "E73E" });
            return Boite.Montrer(c) == MessageBoxResult.Yes;
        }

        // Détails d'une ligne : ce qui part, après, les dossiers (les plus gros d'abord), quelques fichiers, la règle d'origine.
        public static ContenuBoite ContenuDetails(RegleNettoyage r)
        {
            var c = new ContenuBoite();
            c.Titre = Nettoyage.Libelle(r);
            c.Niveau = r.Niveau;
            c.Glyphe = Nettoyage.Glyphe;
            c.Couleur = Coul.Rubrique(Nettoyage.Cle);
            c.Largeur = 760;
            c.Intro = r.Explication;
            c.Blocs.Add(new[] { "Ce qui se passe après", r.Consequence });
            var a = r.Analyse;
            if (r.Gestionnaire != null)
                c.Blocs.Add(new[] { "Comment", "Tweakium appelle le nettoyeur « " + r.Gestionnaire + " » de Windows, le même que le Nettoyage de disque. C'est lui qui trouve et supprime ses fichiers." });
            else if (a != null && a.Dossiers.Count > 0)
            {
                var ds = a.Dossiers.OrderByDescending(x => x.Value[0]).ToList();
                var lignesD = ds.Take(15).Select(x => "• " + x.Key + " · " + U.Taille(x.Value[0]) + " · " + U.Pluriel((int)x.Value[1], "fichier", "fichiers")).ToList();
                if (ds.Count > 15) lignesD.Add("• et " + (ds.Count - 15) + " autres dossiers");
                c.Blocs.Add(new[] { "Où (" + U.Pluriel(a.Fichiers, "fichier", "fichiers") + ")", string.Join("\n", lignesD.ToArray()) });
                if (a.Exemples.Count > 0) c.Blocs.Add(new[] { "Quelques fichiers", string.Join("\n", a.Exemples.Take(10).ToArray()) + (a.Fichiers > 10 ? "\n…" : "") });
            }
            if (a != null && a.Erreur != null) c.Blocs.Add(new[] { "Pas tout lu", a.Erreur });
            c.Blocs.Add(new[] { "D'où vient la règle", (r.Source == "Winapp2" ? "Winapp2.ini (projet Winapp2)" : r.Source + ".ini (FluentCleaner)") + " : « " + r.Nom + " ». Le registre n'est jamais nettoyé." });
            if (!string.IsNullOrEmpty(r.Avertissement)) c.Blocs.Add(new[] { "Note des auteurs de la règle (en anglais)", r.Avertissement });
            c.Choix.Add(new Choix("Fermer", MessageBoxResult.Cancel) { Principal = true });
            return c;
        }

        static void Details(RegleNettoyage r) { Boite.Montrer(ContenuDetails(r)); }

        // Captures : Détails de la plus grosse ligne affichée.
        public ContenuBoite DetailsPremier()
        {
            var l = lignes.Where(x => x.R.Gestionnaire == null && x.R.Analyse != null).OrderByDescending(x => x.R.Analyse.Octets).FirstOrDefault();
            return l == null ? null : ContenuDetails(l.R);
        }

        // Captures : la question posée quand on coche une ligne orange.
        public static ContenuBoite ExempleConfirmer()
        {
            var r = Nettoyage.Charger().FirstOrDefault(x => x.Id == "Winapp2:Microsoft DirectX Shader Cache") ?? Nettoyage.Charger().First(x => !x.Masquee && x.Niveau == "A");
            var c = new ContenuBoite();
            c.Titre = "Cocher « " + Nettoyage.Libelle(r) + " » ?";
            c.Niveau = r.Niveau;
            c.Intro = r.Explication;
            c.Blocs.Add(new[] { "Ce qui se passe après", r.Consequence });
            c.Choix.Add(new Choix("Annuler", MessageBoxResult.Cancel));
            c.Choix.Add(new Choix("Cocher", MessageBoxResult.Yes) { Principal = true, Glyphe = "E73E" });
            return c;
        }

        UIElement CarteJamais()
        {
            StackPanel corps;
            var carte = Cartes.Carte("E72E", Couleur, "Jamais touché", Nettoyage.TexteJamais,
                "Tweakium ne garde que les règles qui effacent des caches, des journaux et des fichiers temporaires. Celles qui touchent aux mots de passe, cookies, historique, sessions, formulaires, sauvegardes, licences ou à Defender ne sont jamais montrées, et ces fichiers restent protégés même si une autre règle les vise. Le registre n'est jamais nettoyé : on n'y gagne rien et le risque est réel. Les fichiers ouverts par une appli sont laissés.\n\nLes règles viennent de Winapp2 (licence CC BY-SA 4.0) et de FluentCleaner (licence MIT) : voir la page Crédits.",
                out corps);
            carte.Margin = new Thickness(0, 6, 0, 0);
            return carte;
        }

        // ----- Choix -----
        void Conseillee()
        {
            maj = true;
            try
            {
                coches.Clear();
                foreach (var l in lignes)
                {
                    bool c = l.R.ParDefaut && l.R.Niveau == "S" && l.R.Analyse != null && l.R.Analyse.Octets > 0;
                    if (c) coches.Add(l.R.Id);
                    if (l.Case != null) l.Case.IsChecked = c;
                }
            }
            finally { maj = false; }
            MajCompteur();
        }

        void Lancer()
        {
            if (enAnalyse || Nettoyage.EnCours) return;
            var sel = lignes.Where(l => coches.Contains(l.R.Id)).Select(l => l.R).ToList();
            if (sel.Count == 0) return;
            if (Boite.Montrer(Nettoyage.Confirmation(sel, false)) != MessageBoxResult.Yes) return;
            var o = Progression.Commencer(Nettoyage.Cle, "Nettoyage", Couleur, Nettoyage.Glyphe);
            o.Arreter = delegate { arreter = true; };
            o.QuestionArret = "Arrêter le nettoyage ? Ce qui est déjà supprimé le reste.";
            arreter = false;
            BilanNettoyage b = null;
            MajCompteur();
            U.Fond(delegate { b = Nettoyage.Nettoyer(sel, o, delegate { return arreter; }); }, delegate
            {
                if (b == null) { Progression.Finir(o, 2, "Le nettoyage n'a pas pu se faire : voir le journal."); MajCompteur(); return; }
                Progression.Finir(o, b.Arrete ? 3 : (b.Octets == 0 && b.Erreurs.Count > 0 ? 2 : 1), Nettoyage.Fin(b));
                analysee = false;
                Analyser();   // ce qui reste, à jour
            });
        }

        public override void QuandFiltre()
        {
            if (blocs == null) return;
            string q = TexteRecherche.ToLowerInvariant();
            foreach (var l in lignes)
            {
                bool ok = q.Length == 0 || l.Texte.Contains(q);
                l.E.Visible = ok;
                l.Cadre.Visibility = ok ? Visibility.Visible : Visibility.Collapsed;
            }
            blocs.Maj();
        }

        public override void MajCompteur()
        {
            if (Compteur == null || cCoche == null) return;
            if (blocs != null) blocs.Maj();
            var avec = lignes.Where(l => l.R.Analyse != null && l.R.Analyse.Octets > 0).ToList();
            var cochees = lignes.Where(l => coches.Contains(l.R.Id)).ToList();
            long tCoche = cochees.Where(l => l.R.Analyse != null && l.R.Analyse.Octets > 0).Sum(l => l.R.Analyse.Octets);
            long tTout = avec.Sum(l => l.R.Analyse.Octets);
            long tSur = avec.Where(l => l.R.Niveau == "S").Sum(l => l.R.Analyse.Octets);
            bool pret = analysee && !enAnalyse;
            if (pret)
            {
                Cartes.PoserBrut(cCoche, U.Taille(tCoche), L.T(U.Pluriel(cochees.Count, "ligne cochée", "lignes cochées")), Couleur);
                Cartes.PoserBrut(cTrouve, U.Taille(tTout), L.T("dont " + U.Taille(tSur) + " sans risque"), Coul.Discret);
                Cartes.PoserBrut(cApplis, lignes.Select(l => l.R.Titre).Distinct().Count().ToString(), vides > 0 ? L.T(U.Pluriel(vides, "règle sans rien à nettoyer", "règles sans rien à nettoyer")) : L.T("reconnues sur ce PC"), Coul.Discret);
            }
            else
            {
                cCoche.Poser("…", "", Coul.Discret); cTrouve.Poser("…", "", Coul.Discret); cApplis.Poser("…", "", Coul.Discret);
            }
            Compteur.Text = !pret ? L.T("Analyse en cours…") : (cochees.Count == 0 ? L.T("Coche ce que tu veux supprimer.") : L.T(U.Pluriel(cochees.Count, "ligne cochée", "lignes cochées")) + "  ·  " + U.Taille(tCoche));
            if (boutonNettoyer != null)
            {
                Libelle(boutonNettoyer, tCoche > 0 ? "Nettoyer (" + U.Taille(tCoche) + ")" : "Nettoyer");
                boutonNettoyer.IsEnabled = pret && cochees.Count > 0 && !Nettoyage.EnCours;
            }
            if (boutonAnalyser != null) boutonAnalyser.IsEnabled = !enAnalyse && !Nettoyage.EnCours;
            if (boutonConseil != null) boutonConseil.IsEnabled = pret;
        }

        static void Libelle(Button b, string texte)
        {
            var sp = b.Content as StackPanel;
            if (sp != null && sp.Children.Count > 1 && sp.Children[1] is TextBlock) ((TextBlock)sp.Children[1]).Text = L.T(texte);
            else b.Content = L.T(texte);
        }
    }
}
