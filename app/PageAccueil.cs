// Tweakium : page Accueil, profils (avec leurs questions), profil complet (enregistrer / charger).
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Tweakium
{
    // Carte avec icône, titre, texte et bouton (profils, outils, étapes).
    public class CarteO
    {
        public Border Carte, Icone;
        public StackPanel Corps;
        public static CarteO Creer(string glyphe, string couleur, string titre, string texte, Button bouton, string[] pastille)
        {
            var o = new CarteO();
            var c = U.Carte(new Thickness(0, 0, 12, 12), new Thickness(16, 14, 16, 14));
            c.Width = 300;
            var g = new Grid();
            U.Lignes(g, "Auto", "*", "Auto");
            var haut = U.Grille("Auto", "*");
            var ic = new Border();
            ic.Width = 34; ic.Height = 34; ic.CornerRadius = new CornerRadius(10); ic.Margin = new Thickness(0, 0, 12, 0);
            ic.Background = Coul.PA(couleur, 0x26);
            var gl = U.Glyphe(glyphe, 15, couleur);
            gl.HorizontalAlignment = HorizontalAlignment.Center;
            ic.Child = gl;
            var tt = U.Gras(titre, Coul.Texte, Police.Nom);
            tt.VerticalAlignment = VerticalAlignment.Center;
            U.Cellule(haut, ic, 0); U.Cellule(haut, tt, 1);
            var corps = new StackPanel();
            corps.Margin = new Thickness(0, 10, 0, 12);
            if (pastille != null) corps.Children.Add(U.Pastille(pastille[0], pastille[1]));
            corps.Children.Add(U.Texte(texte, Coul.Sous, Police.Petit));
            U.Rang(g, haut, 0);
            U.Rang(g, corps, 1);
            if (bouton != null)
            {
                bouton.HorizontalAlignment = HorizontalAlignment.Left;
                bouton.Margin = new Thickness(0);
                U.Rang(g, bouton, 2);
            }
            c.Child = g;
            o.Carte = c; o.Corps = corps; o.Icone = ic;
            return o;
        }
    }

    // ----- Profils : cochent tout ce qui va avec, sur toutes les pages -----
    public static class Profils
    {
        public static string Choisi;
        public static Dictionary<string, bool> Reponses;
        public static string FichierReponses { get { return Path.Combine(Programme.Dossier, "reponses-profil.json"); } }
        public static event Action ChoixChange;

        class Regles
        {
            public HashSet<string> Utilises = new HashSet<string>(), Inutiles = new HashSet<string>(), Couper = new HashSet<string>();
            public List<string> Exclus = new List<string>();
        }

        public static Dictionary<string, bool> ParDefaut()
        {
            var r = new Dictionary<string, bool>();
            foreach (var q in Cat.Questions) r[q.Cle] = true;
            r["Portable"] = false;
            // Réponses proposées d'après le matériel détecté (tu peux toujours les changer).
            if (Materiel.Pret && !Materiel.Inconnu)
            {
                r["Portable"] = Materiel.Portable; r["Bluetooth"] = Materiel.Bluetooth; r["Wifi"] = Materiel.Wifi; r["Imprimante"] = Materiel.Imprimante;
            }
            try
            {
                if (File.Exists(FichierReponses))
                {
                    var d = J.D(J.Lire(J.LireFichier(FichierReponses)));
                    if (d != null) foreach (var q in Cat.Questions) if (d.ContainsKey(q.Cle) && d[q.Cle] is bool) r[q.Cle] = (bool)d[q.Cle];
                }
            }
            catch { }
            return r;
        }

        public static void EnregistrerReponses()
        {
            try { File.WriteAllText(FichierReponses, J.Ecrire(Reponses), new UTF8Encoding(true)); } catch { }
        }

        // Petite fenêtre de questions. Renvoie false si on ferme sans valider. pourCle : profil préparé pour la clé d'installation.
        static bool Questions(string nom, bool pourCle = false)
        {
            if (Reponses == null) Reponses = ParDefaut();
            var w = U.NouvelleFenetre("Profil « " + nom + " » : ce que tu utilises", 640);
            w.MaxHeight = Math.Max(500, U.Fenetre.ActualHeight - 40);
            var racine = new Grid();
            U.Lignes(racine, "Auto", "*", "Auto");
            var haut = new StackPanel();
            haut.Margin = new Thickness(24, 20, 24, 10);
            haut.Children.Add(U.Gras((pourCle ? "Profil « " + nom + " » pour la clé" : "Avant de cocher le profil « " + nom + " »"), Coul.Texte, Police.Section));
            haut.Children.Add(U.Texte("Allume ce que tu utilises : l'outil n'y touchera pas. Éteins ce dont tu ne te sers jamais : ce qui va avec pourra être coupé (les éléments orange restent à confirmer un par un au moment d'appliquer). Tes réponses sont gardées pour la prochaine fois.", Coul.Sous, Police.Petit, new Thickness(0, 6, 0, 0)));
            U.Rang(racine, haut, 0);
            var defile = new ScrollViewer();
            defile.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            defile.Padding = new Thickness(24, 0, 18, 0);
            var liste = new StackPanel();
            var cases = new Dictionary<string, CheckBox>();
            foreach (var q in Cat.Questions)
            {
                var c = U.Carte();
                var g = U.Grille("Auto", "*");
                var cb = Interrupteur.Creer("Non", "Oui");
                cb.Margin = new Thickness(0, 0, 12, 0);
                bool v;
                cb.IsChecked = Reponses.TryGetValue(q.Cle, out v) && v;
                var tx = new StackPanel();
                tx.VerticalAlignment = VerticalAlignment.Center;
                tx.Children.Add(U.Gras(q.Texte, Coul.Texte, Police.Nom));
                tx.Children.Add(U.Texte("Si oui : " + q.Aide, Coul.Discret, Police.Petit, new Thickness(0, 2, 0, 0)));
                U.Cellule(g, cb, 0); U.Cellule(g, tx, 1);
                c.Child = g;
                c.MouseLeftButtonUp += delegate { cb.IsChecked = cb.IsChecked != true; };
                liste.Children.Add(c);
                cases[q.Cle] = cb;
            }
            defile.Content = liste;
            U.Rang(racine, defile, 1);
            var bas = U.Pile(Orientation.Horizontal);
            bas.HorizontalAlignment = HorizontalAlignment.Right;
            bas.Margin = new Thickness(24, 12, 24, 20);
            bas.Children.Add(U.Bouton("Annuler", delegate { w.DialogResult = false; }, null, "E711"));
            var ok = U.Bouton(pourCle ? "Préparer pour la clé" : "Cocher le profil", delegate { w.DialogResult = true; }, "BoutonAccent", "E73E");
            ok.Margin = new Thickness(0);
            bas.Children.Add(ok);
            U.Rang(racine, bas, 2);
            w.Content = racine;
            if (w.ShowDialog() != true) return false;
            var rep = new Dictionary<string, bool>();
            foreach (var q in Cat.Questions) rep[q.Cle] = cases[q.Cle].IsChecked == true;
            Reponses = rep;
            EnregistrerReponses();
            return true;
        }

        static Regles Calculer(Profil p, Dictionary<string, bool> rep)
        {
            var r = new Regles();
            foreach (var q in Cat.Questions)
            {
                bool v;
                bool oui = rep != null && rep.TryGetValue(q.Cle, out v) && v;
                if (oui) { foreach (var u in q.Usages) r.Utilises.Add(u); r.Exclus.AddRange(q.Exclure); }
                else foreach (var u in q.Usages) r.Inutiles.Add(u);
            }
            foreach (var u in p.CouperUsages) r.Couper.Add(u);
            foreach (var u in r.Inutiles) r.Couper.Add(u);
            foreach (var u in r.Utilises) r.Couper.Remove(u);
            return r;
        }

        static bool Comme(string texte, string motif)
        {
            return Regex.IsMatch(texte, "^" + Regex.Escape(motif).Replace("\\*", ".*").Replace("\\?", ".") + "$", RegexOptions.IgnoreCase);
        }

        // toutMateriel : garder aussi ce qui ne sert pas sur CE PC (profil pour la clé : il sera trié sur le PC installé).
        static bool DansProfil(Reglage t, Profil p, Regles r, bool toutMateriel = false)
        {
            if (t.AltTab) return false;   // peut casser l'Alt+Tab ou les overlays en jeu : jamais dans un profil de joueur
            if (t.EstService)
            {
                var us = t.Usages;
                if (us.Any(u => r.Utilises.Contains(u))) return false;
                if (t.Niveau == "S") return us.All(u => r.Couper.Contains(u));
                // Orange : seulement si tu as répondu que tu n'utilises rien de ce qu'il fait (confirmé un par un ensuite).
                if (t.Niveau == "A" && us.Count > 0) return us.All(u => r.Inutiles.Contains(u));
                return false;
            }
            if (!toutMateriel && !Materiel.Visible(t)) return false;
            if (r.Exclus.Any(m => Comme(t.Id, m))) return false;
            if (!string.IsNullOrEmpty(p.Preset) && t.Presets.Contains(p.Preset)) return true;
            return p.Reglages.Contains(t.Id);
        }

        public static void Selectionner(string nom)
        {
            var p = Cat.Profils.FirstOrDefault(x => x.Nom == nom);
            if (p == null || !Questions(nom)) return;
            Choisi = nom;
            var r = Calculer(p, Reponses);
            Selection.Definir("*", t => DansProfil(t, p, r));
            if (ChoixChange != null) ChoixChange();
            int n = Selection.Cochees("*").Count;
            var non = Cat.Questions.Where(q => q.Cle != "Portable" && !(Reponses.ContainsKey(q.Cle) && Reponses[q.Cle])).Select(q => q.Cle).ToArray();
            Journal.Ecrire("Profil " + nom + " : " + U.Pluriel(n, "élément coché", "éléments cochés") + ". Pas utilisé : " + (non.Length > 0 ? string.Join(", ", non) : "rien") + ".", "OK");
            PanneauProfil.Montrer();
        }

        // Profil selon l'usage écrit dans un fichier pour la clé d'installation, sans rien cocher dans Tweakium (CleProfil.cs).
        public static bool EnregistrerPourCle(string nom, string fichier)
        {
            var p = Cat.Profils.FirstOrDefault(x => x.Nom == nom);
            if (p == null || !Questions(nom, true)) return false;
            var r = Calculer(p, Reponses);
            var d = new Dictionary<string, object>();
            d["Outil"] = "Tweakium";
            d["Version"] = Programme.Version;
            d["Date"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            d["Profil"] = nom;
            d["Reponses"] = Reponses;
            d["Reglages"] = Cat.DePage("*").Where(t => DansProfil(t, p, r, true)).Select(t => t.Id).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.Ordinal).ToArray();
            d["Scripts"] = new string[0];
            d["Logiciels"] = new string[0];
            d["MenuClicDroit"] = new object[0];
            File.WriteAllText(fichier, J.Ecrire(d), new UTF8Encoding(true));
            return true;
        }

        public static void ToutDecocher()
        {
            Selection.Definir("*", t => false);
            Selection.ViderScripts("*");
            Choisi = null;
            if (ChoixChange != null) ChoixChange();
            PanneauProfil.Cacher();
        }

        // ----- Profil complet : tous tes choix dans un fichier, à recharger après un formatage -----
        public static void Enregistrer(string fichier)
        {
            var reglages = Selection.Cochees("*").Select(t => t.Id).Concat(Etat.Ids).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.Ordinal).ToArray();
            var d = new Dictionary<string, object>();
            d["Outil"] = "Tweakium";
            d["Version"] = Programme.Version;
            d["Date"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            d["Profil"] = Choisi;
            d["Reponses"] = Reponses;
            d["Reglages"] = reglages;
            d["Scripts"] = Selection.Scripts.ToArray();
            d["Logiciels"] = Selection.Logiciels.ToArray();
            var menu = MenuCD.LireJournal();
            d["MenuClicDroit"] = menu;
            File.WriteAllText(fichier, J.Ecrire(d), new UTF8Encoding(true));
            Journal.Ecrire("Profil enregistré : " + fichier + " (" + reglages.Length + " réglages, " + Selection.Logiciels.Count + " logiciels, " + menu.Count + " entrées du clic droit).", "OK");
        }

        public static void Exporter()
        {
            var d = new Microsoft.Win32.SaveFileDialog();
            d.Filter = "Profil Tweakium (*.json)|*.json";
            d.FileName = "profil-tweakium.json";
            d.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (d.ShowDialog(U.Fenetre) == true)
            {
                try { Enregistrer(d.FileName); } catch (Exception e) { Journal.Ecrire("Profil non enregistré : " + e.Message, "Erreur"); }
            }
        }

        // Coche tout ce que contient le profil. Rien n'est appliqué tant que tu ne cliques pas sur Appliquer.
        public static bool Importer(string fichier)
        {
            if (string.IsNullOrEmpty(fichier))
            {
                var d = new Microsoft.Win32.OpenFileDialog();
                d.Filter = "Profil Tweakium (*.json)|*.json";
                d.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (d.ShowDialog(U.Fenetre) != true) return false;
                fichier = d.FileName;
            }
            object p;
            try { p = J.Lire(J.LireFichier(fichier)); }
            catch (Exception e) { U.Question("Fichier illisible : " + e.Message, "Tweakium", MessageBoxButton.OK, MessageBoxImage.Error); return false; }
            if (J.S(p, "Outil") != "Tweakium") { U.Question("Ce fichier n'est pas un profil de Tweakium.", "Tweakium", MessageBoxButton.OK, MessageBoxImage.Warning); return false; }
            if (!ApercuProfil.Confirmer(p)) return false;   // ce que le profil changera vraiment sur ce PC (Ameliorations.cs)
            var ids = new HashSet<string>(J.L(p, "Reglages"), StringComparer.OrdinalIgnoreCase);
            foreach (var t in Cat.DePage("*")) Selection.Cocher(t.Id, ids.Contains(t.Id) && Materiel.Visible(t));
            Selection.Scripts.Clear();
            foreach (string f in J.L(p, "Scripts")) if (Cat.ParFichier.ContainsKey(f)) Selection.Scripts.Add(f);
            var logiciels = J.L(p, "Logiciels");
            if (logiciels.Count > 0) { Selection.Logiciels.Clear(); foreach (string l in logiciels) Selection.Logiciels.Add(l); }
            var rep = J.D(J.V(p, "Reponses"));
            if (rep != null)
            {
                Reponses = new Dictionary<string, bool>();
                foreach (var q in Cat.Questions) if (rep.ContainsKey(q.Cle) && rep[q.Cle] is bool) Reponses[q.Cle] = (bool)rep[q.Cle];
                EnregistrerReponses();
            }
            string profil = J.S(p, "Profil");
            Choisi = Cat.Profils.Any(x => x.Nom == profil) ? profil : null;
            if (ChoixChange != null) ChoixChange();
            Selection.Signaler();
            FenetrePrincipale.Instance.ToutActualiser();
            var menu = J.A(p, "MenuClicDroit");
            if (menu.Count > 0 && U.Oui("Le profil masque aussi " + U.Pluriel(menu.Count, "entrée", "entrées") + " du clic droit. Les masquer maintenant ?"))
                MenuCD.MasquerDepuisProfil(menu);
            Journal.Ecrire("Profil chargé (" + J.S(p, "Date") + ") : " + U.Pluriel(Selection.Cochees("*").Count, "réglage coché", "réglages cochés") + ". Clique « Appliquer » pour les faire.", "OK");
            PanneauProfil.Montrer();
            return true;
        }
    }

    // ----- Panneau du bas affiché après le choix d'un profil -----
    public static class PanneauProfil
    {
        static Border panneau;
        static TextBlock titre, detail;
        public static void Init(Window f)
        {
            panneau = (Border)f.FindName("PanneauProfil");
            titre = (TextBlock)f.FindName("ProfilTitre");
            detail = (TextBlock)f.FindName("ProfilDetail");
            var boutons = (WrapPanel)f.FindName("ProfilBoutons");
            var b1 = U.Bouton("Appliquer directement", delegate
            {
                Operations.Appliquer("*");
                if (Selection.Cochees("*").Count == 0) Cacher(); else Montrer();
            }, "BoutonAccent", "E73E");
            var b2 = U.Bouton("Changer mes réponses", delegate { if (Profils.Choisi != null) Profils.Selectionner(Profils.Choisi); }, null, "E70F");
            var b3 = U.Bouton("Ajuster dans les pages", Cacher, null, "E8FD");
            foreach (var b in new[] { b1, b2, b3 }) { b.Margin = new Thickness(0, 0, 8, 0); boutons.Children.Add(b); }
        }
        public static void Cacher() { panneau.Visibility = Visibility.Collapsed; }
        public static void Montrer()
        {
            var liste = Selection.Cochees("*");
            var scripts = Selection.ScriptsCoches("*");
            int risques = liste.Count(t => t.Niveau != "S");
            titre.Text = L.T((Profils.Choisi != null ? "Profil « " + Profils.Choisi + " » : " : "Profil : ") + U.Pluriel(liste.Count, "élément coché", "éléments cochés"));
            string d = string.Join(" · ", liste.GroupBy(t => string.IsNullOrEmpty(t.Theme) ? "Services" : t.Theme).Select(g => g.Key + " " + g.Count()).ToArray());
            if (risques > 0) d += "\n" + risques + " orange ou rouge : je te demanderai pour chacun.";
            if (scripts.Count > 0) d += "\n+ " + U.Pluriel(scripts.Count, "script coché", "scripts cochés") + ".";
            detail.Text = L.T(d);
            panneau.Visibility = Visibility.Visible;
        }
    }

    // ----- Accueil : la question, la recherche, ce que Tweakium a changé (avec Annuler), les tuiles « En un clic »
    // (une seule pleine : l'action principale), puis les profils. -----
    public class PageAccueil : Page
    {
        TextBlock specs, texteMasques, texteEtat, texteCoche;
        Button lienMasques;
        Grid ligneMasques;
        StackPanel listeFaits, resultats, lignesProfils;
        Border cadreResultats, barreCochee;
        Button toutAnnuler, voirFaits, appliquerCoches;
        UniformGrid grilleTuiles;
        readonly Dictionary<string, TextBlock> etatTuiles = new Dictionary<string, TextBlock>();
        readonly Dictionary<string, string> tuileDuScript = new Dictionary<string, string>();   // titre du script -> tuile
        readonly HashSet<string> tuilesOccupees = new HashSet<string>();

        internal const string ActionReparer = "Vérifier et réparer Windows (SFC + DISM)";

        public PageAccueil() { Cle = "Accueil"; Titre = "Accueil"; Glyphe = "E80F"; SansDetail = true; SansEntete = true; }

        protected override void Remplir()
        {
            Liste.Margin = new Thickness(0, 0, 16, 28);
            Liste.Children.Add(Haut());
            Liste.Children.Add(BandeauEtat());
            Liste.Children.Add(Surveillance.Bandeau());   // réglages défaits par Windows (Surveillance.cs)
            Liste.Children.Add(BarreCochee());
            Liste.Children.Add(Tuiles());
            Liste.Children.Add(ProfilsEtEtat());
            Profils.ChoixChange += MajProfils;
            Silencieux.Fini += ScriptFini;
            MajProfils();
            MajPC();
            Actualiser();
        }

        // ----- En-tête : la question, puis UNE ligne grise (le PC · les réglages masqués), puis la recherche.
        // Tout le haut de l'Accueil a la même largeur que les tuiles, pour un seul bord gauche et un seul bord droit. -----
        UIElement Haut()
        {
            var sp = new StackPanel();
            sp.Children.Add(U.Titre("Que veux-tu faire ?", Police.Accueil));
            // Deux lignes grises serrées : le PC, puis les réglages masqués (sur une seule ligne, le « · » passait à la ligne).
            specs = U.Texte("Lecture du matériel…", Coul.Sous, Police.Corps, new Thickness(0, 8, 0, 0));
            sp.Children.Add(specs);
            ligneMasques = U.Grille("Auto", "Auto");
            ligneMasques.Margin = new Thickness(0, 2, 0, 0);
            texteMasques = U.Texte("", Coul.Sous, Police.Corps);
            texteMasques.VerticalAlignment = VerticalAlignment.Center;
            lienMasques = U.Bouton("Les afficher", delegate
            {
                Materiel.ToutAfficher = !Materiel.ToutAfficher;
                FenetrePrincipale.Instance.FiltresChanges();
                MajPC();
            }, "BoutonLien", null);
            lienMasques.Margin = new Thickness(2, 0, 0, 0);
            lienMasques.FontWeight = FontWeights.SemiBold;   // un lien se voit : texte principal, demi-gras
            lienMasques.Foreground = Coul.P(Coul.Texte);
            lienMasques.ToolTip = L.T("Affiche aussi, dans leurs pages, les réglages pour du matériel ou des logiciels absents de ce PC (marqués « Pas pour ce PC »).");
            U.Cellule(ligneMasques, texteMasques, 0);
            U.Cellule(ligneMasques, lienMasques, 1);
            ligneMasques.Visibility = Visibility.Collapsed;
            sp.Children.Add(ligneMasques);

            // La recherche de l'Accueil fouille toutes les pages (Ctrl+F marche ici aussi). Pleine largeur.
            Recherche = new TextBox();
            var st = U.Style("Recherche");
            if (st != null) Recherche.Style = st;
            Recherche.Tag = L.T("Chercher un réglage dans toutes les pages…  (Ctrl+F)");
            Recherche.Height = 44;
            Recherche.HorizontalAlignment = HorizontalAlignment.Stretch;
            Recherche.Margin = new Thickness(0, 20, 0, 0);
            System.Windows.Automation.AutomationProperties.SetName(Recherche, "Chercher un réglage");
            var minuteur = new System.Windows.Threading.DispatcherTimer();
            minuteur.Interval = TimeSpan.FromMilliseconds(120);
            minuteur.Tick += delegate { minuteur.Stop(); U.Proteger(Chercher); };
            Recherche.TextChanged += delegate { minuteur.Stop(); minuteur.Start(); };
            sp.Children.Add(Recherche);

            cadreResultats = U.Carte(new Thickness(0, 8, 0, 0), new Thickness(8, 8, 8, 8));
            resultats = new StackPanel();
            cadreResultats.Child = resultats;
            cadreResultats.Visibility = Visibility.Collapsed;
            sp.Children.Add(cadreResultats);
            return sp;
        }

        // ----- Ce que Tweakium a changé : une seule ligne, pleine largeur. À droite, deux boutons au même style :
        // « Voir » (la liste se déplie dessous) et « Tout annuler » (confirmation demandée). Le point de restauration est
        // en bas de la liste dépliée, ou seul à droite tant que rien n'est fait. -----
        UIElement BandeauEtat()
        {
            var c = U.Carte(new Thickness(0, 12, 0, 0), new Thickness(16, 8, 8, 8));
            var sp = new StackPanel();
            var g = U.Grille("Auto", "*", "Auto");
            g.MinHeight = 38;
            var ic = U.Glyphe("E81C", 16, Coul.Discret);
            ic.Margin = new Thickness(0, 0, 12, 0);
            ic.VerticalAlignment = VerticalAlignment.Center;
            texteEtat = U.Gras("", Coul.Texte, Police.Nom);
            texteEtat.VerticalAlignment = VerticalAlignment.Center;
            texteEtat.TextTrimming = TextTrimming.CharacterEllipsis;
            var boutons = U.Pile(Orientation.Horizontal);
            boutons.VerticalAlignment = VerticalAlignment.Center;
            boutons.Margin = new Thickness(12, 0, 0, 0);
            voirFaits = U.Bouton("Voir", delegate
            {
                bool voir = listeFaits.Visibility != Visibility.Visible;
                listeFaits.Visibility = voir ? Visibility.Visible : Visibility.Collapsed;
                voirFaits.Content = L.T(voir ? "Masquer" : "Voir");
            }, "BoutonLien", null);   // même règle que « Voir lesquels » dessous : voir = lien, agir = bouton
            voirFaits.FontWeight = FontWeights.SemiBold;
            voirFaits.Foreground = Coul.P(Coul.Texte);
            toutAnnuler = U.Bouton("Tout annuler", Operations.ToutAnnuler, null, null);
            toutAnnuler.Margin = new Thickness(8, 0, 0, 0);
            toutAnnuler.ToolTip = L.T("Remet exactement les valeurs d'avant pour tout ce que Tweakium a fait (confirmation demandée).");
            pointSeul = BoutonPoint();
            boutons.Children.Add(voirFaits);
            boutons.Children.Add(toutAnnuler);
            boutons.Children.Add(pointSeul);
            U.Cellule(g, ic, 0); U.Cellule(g, texteEtat, 1); U.Cellule(g, boutons, 2);
            sp.Children.Add(g);
            listeFaits = new StackPanel();
            listeFaits.Margin = new Thickness(28, 10, 6, 6);
            listeFaits.Visibility = Visibility.Collapsed;
            sp.Children.Add(listeFaits);
            c.Child = sp;
            return c;
        }

        Button pointSeul;
        static Button BoutonPoint()
        {
            var point = U.Bouton("Revenir à un point de restauration", delegate { U.Lancer("rstrui.exe", null); }, "BoutonLien", null);
            point.ToolTip = L.T("Ouvre la Restauration du système de Windows : défait aussi les scripts et ce qui a été fait hors de Tweakium.");
            return point;
        }

        // ----- Bandeau affiché seulement quand des réglages sont cochés (profil choisi ou chargé) -----
        UIElement BarreCochee()
        {
            barreCochee = U.Carte(new Thickness(0, 8, 0, 0), new Thickness(16, 8, 8, 8));
            var g = U.Grille("Auto", "*", "Auto");
            var ic = U.Glyphe("E73E", 16, Coul.Texte);
            ic.Margin = new Thickness(0, 0, 12, 0);
            texteCoche = U.Texte("", Coul.Texte, Police.Nom);
            texteCoche.VerticalAlignment = VerticalAlignment.Center;
            var boutons = U.Pile(Orientation.Horizontal);
            boutons.VerticalAlignment = VerticalAlignment.Center;
            boutons.Margin = new Thickness(12, 0, 0, 0);
            var resume = U.Bouton("Voir le résumé", PanneauProfil.Montrer, "BoutonLien", null);
            var decocher = U.Bouton("Tout décocher", Profils.ToutDecocher, "BoutonLien", null);
            appliquerCoches = U.Bouton("Appliquer", delegate { Operations.Appliquer("*"); }, "BoutonAccent", "E73E");
            appliquerCoches.Margin = new Thickness(8, 0, 0, 0);
            boutons.Children.Add(resume);
            boutons.Children.Add(decocher);
            boutons.Children.Add(appliquerCoches);
            U.Cellule(g, ic, 0); U.Cellule(g, texteCoche, 1); U.Cellule(g, boutons, 2);
            barreCochee.Child = g;
            barreCochee.Visibility = Visibility.Collapsed;
            return barreCochee;
        }

        // ----- Les six tuiles « En un clic » : une seule pleine (l'action principale), les autres avec leur icône en couleur -----
        UIElement Tuiles()
        {
            var sp = new StackPanel();
            sp.Margin = new Thickness(0, 28, 0, 22);   // l'air au-dessus de « En un clic » sépare le haut (état du PC) des actions
            sp.Children.Add(U.Titre("En un clic", Police.Section));
            grilleTuiles = new UniformGrid();
            grilleTuiles.Columns = 3;
            grilleTuiles.Margin = new Thickness(0, 12, -12, 0);
            grilleTuiles.Children.Add(Tuile("Jeu", "E945", Teinte.Citron, true, false, "Optimiser mon PC", "Dis-moi à quoi il sert : je coche ce qui va avec, et tu vois la liste avant.", OptimiserPC));
            grilleTuiles.Children.Add(Tuile("Nettoyer", "EA99", Teinte.Azur, false, false, "Nettoyer le PC", "Fichiers temporaires et caches. Corbeille et Téléchargements intacts.", Nettoyer));
            grilleTuiles.Children.Add(Tuile("MAJ", "E895", Teinte.Ambre, false, false, "Mettre à jour mes logiciels", "Montre ceux qui ont une nouvelle version : tu choisis.", MettreAJour));
            grilleTuiles.Children.Add(Tuile("Reparer", "E90F", Teinte.Menthe, false, false, "Réparer Windows", "Vérifie et répare les fichiers système (SFC et DISM).", Reparer));
            grilleTuiles.Children.Add(Tuile("Point", "EA18", Teinte.Pervenche, false, false, "Créer un point de restauration", "Une sauvegarde de Windows, au cas où.", CreerPoint));
            grilleTuiles.Children.Add(Tuile("Desinstaller", "E74D", Teinte.Fuchsia, false, true, "Désinstaller un logiciel", "Ouvre la page : proprement, avec les restes.", delegate { FenetrePrincipale.Instance.Montrer("Désinstaller"); }));
            // Fenêtre étroite : deux colonnes au lieu de trois.
            grilleTuiles.SizeChanged += delegate { grilleTuiles.Columns = grilleTuiles.ActualWidth < 860 ? 2 : 3; };
            sp.Children.Add(grilleTuiles);
            return sp;
        }

        // pleine = fond de la couleur (texte foncé) ; sinon fond de carte et icône en couleur. page = la tuile ouvre une page (flèche).
        Button Tuile(string cle, string glyphe, string couleur, bool pleine, bool page, string titre, string texte, Action clic)
        {
            var b = new Button();
            var st = U.Style("Tuile");
            if (st != null) b.Style = st;
            if (pleine)
            {
                b.Background = Coul.Fixe(couleur);
                b.BorderBrush = b.Background;
                b.Foreground = Coul.Fixe(Coul.Encre);
            }
            b.Padding = new Thickness(20, 18, 20, 18);
            b.MinHeight = 112;
            b.Margin = new Thickness(0, 0, 12, 12);
            System.Windows.Automation.AutomationProperties.SetName(b, titre);
            var g = new Grid();
            U.Lignes(g, "Auto", "Auto");
            var haut = U.Grille("*", "Auto");
            var gl = U.Glyphe(glyphe, 24, null);
            gl.HorizontalAlignment = HorizontalAlignment.Left;
            gl.Foreground = pleine ? Coul.Fixe(Coul.Encre) : Coul.P(couleur);
            U.Cellule(haut, gl, 0);
            if (page)
            {
                var fl = U.Glyphe("E72A", 14, Coul.Sous);
                fl.ToolTip = L.T("Ouvre une page");
                U.Cellule(haut, fl, 1);
            }
            U.Rang(g, haut, 0);
            var bas = new StackPanel();
            bas.Margin = new Thickness(0, 12, 0, 0);
            var tt = new TextBlock();
            tt.Text = L.T(titre);
            tt.FontFamily = U.Titres;
            tt.FontSize = Police.Carte;
            tt.FontWeight = FontWeights.Bold;
            tt.TextWrapping = TextWrapping.Wrap;
            bas.Children.Add(tt);
            var tx = new TextBlock();
            tx.Text = L.T(texte);
            tx.FontSize = Police.Corps;
            tx.LineHeight = 19;
            tx.TextWrapping = TextWrapping.Wrap;
            tx.Margin = new Thickness(0, 4, 0, 0);
            if (pleine) tx.Opacity = 0.85; else tx.Foreground = Coul.P(Coul.Sous);
            bas.Children.Add(tx);
            var etat = new TextBlock();
            etat.FontSize = Police.Petit;
            etat.FontWeight = FontWeights.SemiBold;
            etat.Margin = new Thickness(0, 8, 0, 0);
            etat.TextWrapping = TextWrapping.Wrap;
            etat.Visibility = Visibility.Collapsed;
            bas.Children.Add(etat);
            // Le script lancé par cette tuile : sa barre (pourcentage, temps restant) à la place de « En cours… ».
            string script = cle == "Nettoyer" ? "Nettoyage du PC" : (cle == "MAJ" ? MisesAJourLogiciels.Titre : (cle == "Reparer" ? ActionReparer : null));
            if (script != null)
            {
                var barre = new ZoneProgression(VueOperation.Taille.Mini, script);
                barre.Visible += delegate { etat.Visibility = barre.Occupee || string.IsNullOrEmpty(etat.Text) ? Visibility.Collapsed : Visibility.Visible; };
                bas.Children.Add(barre);
            }
            U.Rang(g, bas, 1);
            b.Content = g;
            etatTuiles[cle] = etat;
            b.Click += delegate { U.Proteger(clic); };
            return b;
        }

        void EtatTuile(string cle, string texte)
        {
            TextBlock t;
            if (!etatTuiles.TryGetValue(cle, out t)) return;
            t.Text = L.T(texte ?? "");
            t.Visibility = string.IsNullOrEmpty(texte) ? Visibility.Collapsed : Visibility.Visible;
        }

        // Un script lancé par une tuile : aucune fenêtre, le texte va dans le journal du bas.
        void LancerScript(string cle, string titre, string code)
        {
            if (tuilesOccupees.Contains(cle)) { Journal.Ecrire("« " + titre + " » est déjà en cours : suis-le dans le journal en bas.", "Attention"); return; }
            if (Programme.Simulation) { U.FenetrePS(titre, code, false); return; }
            tuilesOccupees.Add(cle);
            tuileDuScript[titre] = cle;
            EtatTuile(cle, "En cours… (suivi dans le journal en bas)");
            Silencieux.Lancer(titre, code);
        }

        // Fin d'un script (lancé ici ou par le moteur) : la tuile qui l'a lancé l'affiche.
        void ScriptFini(string titre, int code)
        {
            string cle;
            if (!tuileDuScript.TryGetValue(titre, out cle)) return;
            tuileDuScript.Remove(titre);
            tuilesOccupees.Remove(cle);
            string heure = DateTime.Now.ToString("HH:mm");
            EtatTuile(cle, code == -2 ? "Arrêté à " + heure + "." : (code == 0 ? "Terminé à " + heure + "." : "Terminé à " + heure + " avec des avertissements (voir le journal)."));
        }

        // ----- « Optimiser mon PC » : d'abord à quoi sert le PC, puis le profil qui va avec (ses questions, puis la confirmation) -----
        static readonly string[][] UsagesProfils =
        {
            new[] { "Recommandé", "Un peu de tout", "Si tu hésites. " },
            new[] { "Gamer", "Surtout pour jouer", "" },
            new[] { "Stream / Gaming", "Pour jouer et streamer", "" },
            new[] { "Bureautique", "Pour le travail et Internet", "" },
            new[] { "Minimal", "Seulement pour jouer, au plus léger", "" }
        };

        public static void OptimiserPC()
        {
            string choix = null;
            var w = FenetreUsage(delegate(string nom) { choix = nom; });
            if (w == null) { Journal.Ecrire("Aucun profil dans le catalogue.", "Erreur"); return; }
            w.ShowDialog();
            if (choix != null) AppliquerProfil(choix);
        }

        // Fenêtre « À quoi sert ton PC ? » : une ligne par profil, dans l'ordre d'UsagesProfils. Les captures l'ouvrent sans attendre.
        public static FenetreTweakium FenetreUsage(Action<string> quandChoisi)
        {
            var profils = new List<Profil>();
            foreach (var u in UsagesProfils)
            {
                var p = Cat.Profils.FirstOrDefault(x => x.Nom == u[0]);
                if (p != null) profils.Add(p);
            }
            foreach (var p in Cat.Profils) if (!profils.Contains(p)) profils.Add(p);
            if (profils.Count == 0) return null;
            var w = (FenetreTweakium)U.NouvelleFenetre("Optimiser mon PC", 600);
            var sp = new StackPanel();
            sp.Margin = new Thickness(24, 20, 24, 20);
            sp.Children.Add(U.Gras("À quoi sert ton PC ?", Coul.Texte, Police.Section));
            sp.Children.Add(U.Texte("Je coche les réglages qui vont avec. Ensuite, quelques questions sur ce que tu utilises (imprimante, Bluetooth, Xbox…), puis tu vois la liste avant que quoi que ce soit change.", Coul.Sous, Police.Petit, new Thickness(0, 6, 0, 14)));
            foreach (var p in profils)
            {
                string nom = p.Nom, titre = p.Nom, avant = "";
                foreach (var u in UsagesProfils) if (u[0] == nom) { titre = u[1]; avant = u[2]; }
                var b = new Button();
                var st = U.Style("Tuile");
                if (st != null) b.Style = st;
                b.Padding = new Thickness(14, 12, 14, 12);
                b.Margin = new Thickness(0, 0, 0, 8);
                b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                var g = U.Grille("Auto", "*", "Auto");
                var ic = new Border();
                ic.Width = 34; ic.Height = 34;
                ic.CornerRadius = new CornerRadius(8);
                ic.BorderThickness = new Thickness(1.5);
                ic.BorderBrush = Coul.P(Coul.BordMoyen);
                ic.Margin = new Thickness(0, 0, 14, 0);
                ic.VerticalAlignment = VerticalAlignment.Center;
                var gl = U.Glyphe(string.IsNullOrEmpty(p.Glyphe) ? "E713" : p.Glyphe, 15, Coul.Texte);
                gl.HorizontalAlignment = HorizontalAlignment.Center;
                ic.Child = gl;
                var tx = new StackPanel();
                tx.VerticalAlignment = VerticalAlignment.Center;
                var t = U.Gras(titre, Coul.Texte, Police.Nom);
                var r = new System.Windows.Documents.Run("   " + L.F(nom == Profils.Choisi ? "Profil {0}, choisi" : "Profil {0}", L.T(nom)));
                r.FontWeight = FontWeights.Normal;
                r.FontSize = Police.Petit;
                r.Foreground = Coul.P(Coul.Discret);
                t.Inlines.Add(r);
                tx.Children.Add(t);
                tx.Children.Add(U.Texte((avant.Length > 0 ? L.T(avant.Trim()) + " " : "") + L.T(p.Description), Coul.Sous, Police.Petit, new Thickness(0, 2, 0, 0)));
                var fl = U.Glyphe("E76C", 11, Coul.Discret);
                fl.Margin = new Thickness(12, 0, 0, 0);
                fl.VerticalAlignment = VerticalAlignment.Center;
                U.Cellule(g, ic, 0); U.Cellule(g, tx, 1); U.Cellule(g, fl, 2);
                b.Content = g;
                System.Windows.Automation.AutomationProperties.SetName(b, titre + " : profil " + nom);
                b.Click += delegate { if (quandChoisi != null) quandChoisi(nom); w.Close(); };
                sp.Children.Add(b);
            }
            var annuler = U.Bouton("Annuler", delegate { w.Close(); }, null, "E711");
            annuler.Margin = new Thickness(0, 6, 0, 0);
            annuler.HorizontalAlignment = HorizontalAlignment.Right;
            sp.Children.Add(annuler);
            w.Content = sp;
            return w;
        }

        // « Nettoyer le PC » : ce que la page Nettoyage coche d'office, comme FluentCleaner (fichiers temporaires, journaux,
        // caches des applis et des navigateurs, corbeille, caches des shaders, restes de Windows Update, nettoyeurs de Windows
        // sans risque). D'abord la taille, puis la confirmation (ce qui change pour toi dans « À savoir »), puis le nettoyage,
        // sans cleanmgr.exe (il restait bloqué sur les rapports d'erreurs de Windows).
        void Nettoyer()
        {
            if (tuilesOccupees.Contains("Nettoyer") || Nettoyage.EnCours) { Journal.Ecrire("Un nettoyage est déjà en cours : suis-le sur la tuile ou dans le journal en bas.", "Attention"); return; }
            tuilesOccupees.Add("Nettoyer");
            EtatTuile("Nettoyer", "Je regarde ce qui peut partir…");
            var o = Progression.Commencer(Nettoyage.CleTuile, null, null, null);
            Progression.Etape(o, "Je regarde ce qui peut partir…");
            List<RegleNettoyage> sel = null;
            U.Fond(delegate
            {
                sel = Nettoyage.SelectionSure();
                Nettoyage.Analyser(sel, delegate (int i, int n, RegleNettoyage r) { if (n > 0) Progression.Pourcent(o, i * 100.0 / n); }, null);
            }, delegate
            {
                long total = sel == null ? 0 : sel.Where(r => r.Analyse != null && r.Analyse.Octets > 0).Sum(r => r.Analyse.Octets);
                if (total <= 0)
                {
                    Progression.Finir(o, 1, "Rien à nettoyer : ton PC est déjà propre.");
                    tuilesOccupees.Remove("Nettoyer");
                    EtatTuile("Nettoyer", "Rien à nettoyer à " + DateTime.Now.ToString("HH:mm") + ".");
                    return;
                }
                Progression.Indetermine(o);
                Progression.Etape(o, "En attente de ta réponse…");
                var rep = Boite.Montrer(Nettoyage.Confirmation(sel, true));
                if (rep != MessageBoxResult.Yes)
                {
                    Progression.Finir(o, 3, "Annulé : rien n'a été supprimé.");
                    tuilesOccupees.Remove("Nettoyer");
                    EtatTuile("Nettoyer", null);
                    if (rep == MessageBoxResult.No) FenetrePrincipale.Instance.Montrer(Nettoyage.Cle);
                    return;
                }
                EtatTuile("Nettoyer", null);
                bool stop = false;
                o.Arreter = delegate { stop = true; };
                o.QuestionArret = "Arrêter le nettoyage ? Ce qui est déjà supprimé le reste.";
                BilanNettoyage b = null;
                U.Fond(delegate { b = Nettoyage.Nettoyer(sel, o, delegate { return stop; }); }, delegate
                {
                    tuilesOccupees.Remove("Nettoyer");
                    if (b == null) { Progression.Finir(o, 2, "Le nettoyage n'a pas pu se faire : voir le journal."); EtatTuile("Nettoyer", "Pas fait : voir le journal."); return; }
                    string fin = Nettoyage.Fin(b);
                    Progression.Finir(o, b.Arrete ? 3 : 1, fin);
                    EtatTuile("Nettoyer", (b.Arrete ? "Arrêté à " : "Terminé à ") + DateTime.Now.ToString("HH:mm") + " : " + fin);
                });
            });
        }

        // « Mettre à jour mes logiciels » : d'abord la liste de ce qui a une nouvelle version, puis seulement ce qui est coché
        // (MisesAJourLogiciels.cs). Avant, une question puis tout d'un coup (winget upgrade --all).
        void MettreAJour()
        {
            if (tuilesOccupees.Contains("MAJ")) { Journal.Ecrire("Les mises à jour sont déjà en cours : suis-les sur la tuile ou dans le journal en bas.", "Attention"); return; }
            MisesAJourLogiciels.Demarrer(delegate (string texte) { EtatTuile("MAJ", texte); },
                                         delegate (string code) { LancerScript("MAJ", MisesAJourLogiciels.Titre, code); });
        }

        void Reparer()
        {
            if (tuilesOccupees.Contains("Reparer")) { Journal.Ecrire("La réparation de Windows est déjà en cours : suis-la dans le journal en bas.", "Attention"); return; }
            if (!Cat.Actions.Any(a => a.Nom == ActionReparer)) { Journal.Ecrire("Action « " + ActionReparer + " » introuvable.", "Erreur"); return; }
            if (!U.Oui("Vérifier et réparer Windows ?\n\nchkdsk (lecture seule), SFC puis DISM vérifient les fichiers système et réparent ceux qui sont abîmés. 10 à 30 minutes.\n\nRien ne s'ouvre : l'avancement s'affiche dans le journal en bas. Tu peux continuer à utiliser le PC.")) return;
            if (!Programme.Simulation)
            {
                tuilesOccupees.Add("Reparer");
                tuileDuScript[ActionReparer] = "Reparer";
                EtatTuile("Reparer", "En cours… (10 à 30 min, suivi dans le journal)");
            }
            Moteur.Appeler("Start-MoteurAction", Moteur.P("Nom", ActionReparer));
        }

        void CreerPoint()
        {
            if (tuilesOccupees.Contains("Point")) return;
            tuilesOccupees.Add("Point");
            EtatTuile("Point", "Création… (jusqu'à une minute)");
            Moteur.Appeler("New-PointRestauration", null, delegate (List<object> r)
            {
                tuilesOccupees.Remove("Point");
                bool ok = r.Count == 0 || !(r[r.Count - 1] is bool) || (bool)r[r.Count - 1];
                EtatTuile("Point", Programme.Simulation ? "Simulation : rien n'a été créé." : (ok ? "Créé à " + DateTime.Now.ToString("HH:mm") + "." : "Pas créé : voir le journal."));
            }, false);
        }

        // ----- Bas de l'Accueil : les profils sur deux colonnes de tuiles, « Où en est ton PC » sur la troisième
        // (mêmes bords que les tuiles du dessus). Fenêtre étroite : l'un sous l'autre. -----
        Grid grilleBas;
        UIElement[] blocsBas;   // titre des profils, carte des profils, liens, titre de l'état, carte de l'état
        UIElement ProfilsEtEtat()
        {
            grilleBas = new Grid();
            grilleBas.Margin = new Thickness(0, 0, -12, 0);
            var teteP = new StackPanel();
            teteP.Children.Add(U.Titre("Profils", Police.Section));
            teteP.Children.Add(U.Texte("Quelques questions sur ton usage, puis ce qui va avec est coché. Je te demande avant d'appliquer, et rien de risqué n'est coché d'avance.", Coul.Sous, Police.Corps, new Thickness(0, 4, 0, 10)));
            var carteP = U.Carte(new Thickness(0), new Thickness(20, 4, 16, 4));
            lignesProfils = new StackPanel();
            carteP.Child = lignesProfils;
            var liens = new WrapPanel();
            liens.Margin = new Thickness(-10, 8, 0, 0);
            liens.Children.Add(U.Bouton("Enregistrer mon profil", Profils.Exporter, "BoutonLien", "E74E"));
            liens.Children.Add(U.Bouton("Charger un profil", delegate { Profils.Importer(null); }, "BoutonLien", "E8E5"));
            var teteE = new StackPanel();
            teteE.Children.Add(U.Titre("Où en est ton PC ?", Police.Section));
            teteE.Children.Add(U.Texte("Les réglages sans risque déjà en place, par catégorie.", Coul.Sous, Police.Corps, new Thickness(0, 4, 0, 10)));
            blocsBas = new UIElement[] { teteP, carteP, liens, teteE, CarteEtat() };
            foreach (var b in blocsBas) { ((FrameworkElement)b).Margin = new Thickness(0, ((FrameworkElement)b).Margin.Top, 12, ((FrameworkElement)b).Margin.Bottom); grilleBas.Children.Add(b); }
            liens.Margin = new Thickness(-10, 8, 12, 0);
            DisposerBas(true);
            grilleBas.SizeChanged += delegate { bool large = grilleBas.ActualWidth >= 860; if (large != basLarge) DisposerBas(large); };
            return grilleBas;
        }

        bool basLarge;
        void DisposerBas(bool large)
        {
            basLarge = large;
            grilleBas.ColumnDefinitions.Clear();
            grilleBas.RowDefinitions.Clear();
            if (large)
            {
                grilleBas.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
                grilleBas.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                U.Lignes(grilleBas, "Auto", "Auto", "Auto");
                int[][] places = { new[] { 0, 0 }, new[] { 1, 0 }, new[] { 2, 0 }, new[] { 0, 1 }, new[] { 1, 1 } };
                for (int i = 0; i < blocsBas.Length; i++) { Grid.SetRow(blocsBas[i], places[i][0]); Grid.SetColumn(blocsBas[i], places[i][1]); }
            }
            else
            {
                U.Lignes(grilleBas, "Auto", "Auto", "Auto", "Auto", "Auto");
                for (int i = 0; i < blocsBas.Length; i++) { Grid.SetRow(blocsBas[i], i); Grid.SetColumn(blocsBas[i], 0); }
            }
            ((FrameworkElement)blocsBas[3]).Margin = new Thickness(0, large ? 0 : 22, 12, 0);   // titre de l'état : sous les liens quand tout est en une colonne
        }

        // ----- Où en est ton PC : pour chaque catégorie du menu, les réglages sans risque utiles à ce PC déjà en place
        // (faits par Tweakium ou déjà réglés ainsi). Mêmes réglages que « Activer les réglages sans risque » des pages ; un clic ouvre la page où il en reste le plus. -----
        TextBlock pourcentEtat, phraseEtat;
        StackPanel lignesEtat;
        UIElement CarteEtat()
        {
            var c = U.Carte(new Thickness(0), new Thickness(10, 14, 10, 8));
            var sp = new StackPanel();
            var haut = U.Grille("Auto", "*");
            haut.Margin = new Thickness(10, 0, 10, 8);
            pourcentEtat = U.Gras("…", Coul.Texte, Police.Page);
            pourcentEtat.FontFamily = U.Titres;
            pourcentEtat.VerticalAlignment = VerticalAlignment.Center;
            pourcentEtat.Margin = new Thickness(0, 0, 14, 0);
            phraseEtat = U.Texte("Lecture de l'état du PC…", Coul.Sous, Police.Corps);
            phraseEtat.VerticalAlignment = VerticalAlignment.Center;
            U.Cellule(haut, pourcentEtat, 0); U.Cellule(haut, phraseEtat, 1);
            sp.Children.Add(haut);
            lignesEtat = new StackPanel();
            sp.Children.Add(lignesEtat);
            c.Child = sp;
            return c;
        }

        static bool UtileEnVert(Reglage t)
        {
            return t.Niveau == "S" && !t.AuChoix && !t.Irreversible && !t.Console && (t.Usages == null || t.Usages.Count == 0)
                   && t.Incompatible == null && Materiel.Visible(t);
        }

        void MajEtatPC()
        {
            if (lignesEtat == null) return;
            var f = FenetrePrincipale.Instance;
            if (f == null) return;
            lignesEtat.Children.Clear();
            int faitTout = 0, toutTout = 0;
            foreach (var cat in FenetrePrincipale.CategoriesMenu)
            {
                string nom = cat[0];
                var pages = f.Pages.Where(x => x.Groupe == nom).ToList();
                int fait = 0, tout = 0, resteMax = -1;
                Page cible = null;
                foreach (var pg in pages)
                {
                    var l = Cat.DePage(pg.Cle).Where(UtileEnVert).ToList();
                    if (l.Count == 0) continue;
                    int ok = l.Count(Direct.Allume);
                    fait += ok; tout += l.Count;
                    if (l.Count - ok > resteMax) { resteMax = l.Count - ok; cible = pg; }
                }
                if (tout == 0 || cible == null) continue;
                faitTout += fait; toutTout += tout;
                lignesEtat.Children.Add(LigneEtat(nom, cat[1], Coul.Rubrique(pages[0].Cle), fait, tout, cible, resteMax));
            }
            if (toutTout == 0) { pourcentEtat.Text = "…"; phraseEtat.Text = L.T("Lecture de l'état du PC…"); return; }
            int pc = (int)Math.Floor(100.0 * faitTout / toutTout);
            pourcentEtat.Text = pc + "\u00A0%";
            phraseEtat.Text = L.T(faitTout + " sur " + toutTout + " déjà en place. Le reste se fait d'un clic, page par page.");
        }

        UIElement LigneEtat(string nom, string glyphe, string couleur, int fait, int tout, Page cible, int reste)
        {
            var b = new Button();
            var st = U.Style("Tuile");
            if (st != null) b.Style = st;
            b.Background = Brushes.Transparent;
            b.BorderThickness = new Thickness(0);
            b.Padding = new Thickness(10, 10, 10, 10);
            b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            b.ToolTip = reste > 0
                ? "Ouvre « " + (cible.TitreNav ?? cible.Titre) + " » : " + U.Pluriel(reste, "réglage sans risque reste", "réglages sans risque restent") + " à faire."
                : "Tout le sans-risque de " + nom + " est en place.";
            System.Windows.Automation.AutomationProperties.SetName(b, nom + " : " + fait + " sur " + tout);
            var g = U.Grille("Auto", "*", "Auto");
            U.Lignes(g, "Auto", "Auto");
            var ic = U.PastilleRubrique(glyphe, couleur, 26, 7, 13);
            ic.Margin = new Thickness(0, 0, 12, 0);
            Grid.SetRowSpan(ic, 2);
            U.Cellule(g, ic, 0);
            var t = U.Gras(nom, Coul.Texte, Police.Nom);
            U.Cellule(g, t, 1);
            var n = U.Texte(fait + "\u00A0/\u00A0" + tout, fait == tout ? Coul.Vert : Coul.Sous, Police.Corps);
            n.Margin = new Thickness(12, 0, 0, 0);
            n.VerticalAlignment = VerticalAlignment.Center;
            U.Cellule(g, n, 2);
            // Barre : fond discret, part faite de la couleur de la catégorie (coins de 2 px : ni pilule ni rond).
            var barre = U.Grille(fait.ToString(System.Globalization.CultureInfo.InvariantCulture) + "*", Math.Max(0, tout - fait).ToString(System.Globalization.CultureInfo.InvariantCulture) + "*");
            barre.Height = 6;
            barre.Margin = new Thickness(0, 8, 0, 0);
            var fond = new Border();
            fond.Background = Coul.P(Coul.BordMoyen);
            fond.CornerRadius = new CornerRadius(2);
            Grid.SetColumnSpan(fond, 2);
            barre.Children.Add(fond);
            if (fait > 0)
            {
                var plein = new Border();
                plein.Background = Coul.Fixe(couleur);
                plein.CornerRadius = new CornerRadius(2);
                barre.Children.Add(plein);
            }
            Grid.SetRow(barre, 1); Grid.SetColumn(barre, 1); Grid.SetColumnSpan(barre, 2);
            g.Children.Add(barre);
            b.Content = g;
            string cle = cible.Cle;
            b.Click += delegate { FenetrePrincipale.Instance.Montrer(cle); };
            return b;
        }

        void MajProfils()
        {
            if (lignesProfils == null) return;
            lignesProfils.Children.Clear();
            var liste = Cat.Profils.ToList();
            for (int i = 0; i < liste.Count; i++)
            {
                var pr = liste[i];
                string nom = pr.Nom;
                bool actif = nom == Profils.Choisi;
                var b = new Border();
                b.BorderBrush = Coul.P(Coul.Bord);
                b.BorderThickness = new Thickness(0, i == 0 ? 0 : 1, 0, 0);
                b.Padding = new Thickness(0, 12, 0, 12);
                var g = U.Grille("*", "Auto");
                var tx = new StackPanel();
                tx.VerticalAlignment = VerticalAlignment.Center;
                var t = U.Gras(nom + (actif ? "  ·  choisi" : ""), Coul.Texte, Police.Nom);
                tx.Children.Add(t);
                var d = U.Texte(pr.Description, Coul.Sous, Police.Corps, new Thickness(0, 2, 0, 0));
                tx.Children.Add(d);
                var bt = U.Bouton("Choisir…", delegate { AppliquerProfil(nom); }, null, null);
                bt.Padding = new Thickness(14, 6, 14, 6);
                bt.Margin = new Thickness(16, 0, 0, 0);
                bt.VerticalAlignment = VerticalAlignment.Center;
                bt.ToolTip = L.T("Quelques questions, puis la liste à confirmer. Les orange et rouges te sont demandés un par un.");
                System.Windows.Automation.AutomationProperties.SetName(bt, "Choisir le profil " + nom);
                U.Cellule(g, tx, 0); U.Cellule(g, bt, 1);
                b.Child = g;
                lignesProfils.Children.Add(b);
            }
        }

        // Les questions du profil d'abord ; s'il est bien choisi, la confirmation d'« Appliquer » suit tout de suite
        // (répondre Non laisse tout coché : le bandeau du haut et le panneau du profil permettent d'ajuster).
        static void AppliquerProfil(string nom)
        {
            bool choisi = false;
            Action note = delegate { choisi = true; };
            Profils.ChoixChange += note;
            try { Profils.Selectionner(nom); }
            finally { Profils.ChoixChange -= note; }
            if (!choisi || Profils.Choisi != nom) return;
            Operations.Appliquer("*");
            if (Selection.Cochees("*").Count == 0 && Selection.ScriptsCoches("*").Count == 0) PanneauProfil.Cacher();
        }

        // ----- Recherche dans tous les réglages -----
        void Chercher()
        {
            string q = TexteRecherche;
            resultats.Children.Clear();
            if (q.Length < 2) { cadreResultats.Visibility = Visibility.Collapsed; return; }
            var trouves = Cat.Reglages
                .Where(t => !t.Masque && Materiel.Visible(t) && t.TexteRecherche.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(t => t.Nom.StartsWith(q, StringComparison.OrdinalIgnoreCase) ? 0 : (t.Nom.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ? 1 : 2))
                .ToList();
            foreach (var t in trouves.Take(8)) resultats.Children.Add(Resultat(t));
            if (trouves.Count == 0) resultats.Children.Add(U.Texte("Aucun réglage ne correspond à « " + q + " ».", Coul.Discret, Police.Corps, new Thickness(10, 8, 10, 4)));
            var bas = new WrapPanel();
            bas.Margin = new Thickness(0, 4, 0, 0);
            if (trouves.Count > 8)
            {
                var plus = U.Texte("… et " + U.Pluriel(trouves.Count - 8, "autre", "autres") + " : précise ta recherche.", Coul.Sous, Police.Petit, new Thickness(10, 6, 16, 6));
                plus.VerticalAlignment = VerticalAlignment.Center;
                bas.Children.Add(plus);
            }
            string cherche = q;
            bas.Children.Add(U.Bouton("Chercher « " + q + " » dans les logiciels", delegate { Ouvrir("Logiciels", cherche); }, "BoutonLien", "E896"));
            resultats.Children.Add(bas);
            cadreResultats.Visibility = Visibility.Visible;
        }

        UIElement Resultat(Reglage t)
        {
            var b = new Button();
            var st = U.Style("Tuile");
            if (st != null) b.Style = st;
            b.Background = Brushes.Transparent;
            b.BorderThickness = new Thickness(0);
            b.Padding = new Thickness(10, 8, 10, 8);
            var g = U.Grille("Auto", "*", "Auto");
            var point = new Border();
            point.Width = 8; point.Height = 8;
            point.CornerRadius = new CornerRadius(2);
            point.Background = Coul.P(Coul.Niveau(t.Niveau));
            point.Margin = new Thickness(0, 0, 12, 0);
            point.VerticalAlignment = VerticalAlignment.Center;
            point.ToolTip = Coul.NomNiveau(t.Niveau);
            var nom = U.Texte(t.Nom, Coul.Texte, Police.Corps);
            nom.TextWrapping = TextWrapping.NoWrap;
            nom.TextTrimming = TextTrimming.CharacterEllipsis;
            string ou = PageDuReglage(t);
            var info = U.Texte((ou ?? "") + (string.IsNullOrEmpty(t.Section) || ou == null ? "" : " › " + t.Section), Coul.Sous, Police.Petit, new Thickness(16, 0, 0, 0));
            info.TextWrapping = TextWrapping.NoWrap;
            info.VerticalAlignment = VerticalAlignment.Center;
            U.Cellule(g, point, 0); U.Cellule(g, nom, 1); U.Cellule(g, info, 2);
            b.Content = g;
            b.ToolTip = L.T("Ouvrir la page où se trouve ce réglage");
            string nomR = t.Nom;
            b.Click += delegate { U.Proteger(delegate { Ouvrir(ou, nomR); }); };
            return b;
        }

        static string PageDuReglage(Reglage t)
        {
            if (!string.IsNullOrEmpty(t.Theme)) return t.Theme;
            return t.EstService ? "Services" : null;
        }

        // Ouvre une page et y tape la recherche.
        static void Ouvrir(string cle, string texte)
        {
            var f = FenetrePrincipale.Instance;
            if (cle == null || f == null || f.PageDe(cle) == null) return;
            f.Montrer(cle);
            var p = f.PageDe(cle);
            if (p.Recherche != null && texte != null)
            {
                p.Recherche.Text = texte;
                p.Recherche.Focus();
                p.Recherche.CaretIndex = p.Recherche.Text.Length;
            }
        }

        UIElement LigneFait(Reglage t, bool derniere)
        {
            var b = new Border();
            b.BorderBrush = Coul.P(Coul.Bord);
            b.BorderThickness = new Thickness(0, 1, 0, derniere ? 1 : 0);
            b.Padding = new Thickness(0, 10, 0, 10);
            var g = U.Grille("*", "Auto", "Auto");
            var nom = U.Texte(t.Nom, Coul.Texte, Police.Corps);
            nom.TextWrapping = TextWrapping.NoWrap;
            nom.TextTrimming = TextTrimming.CharacterEllipsis;
            nom.VerticalAlignment = VerticalAlignment.Center;
            nom.ToolTip = t.Nom;
            var ou = U.Texte(PageDuReglage(t) ?? "", Coul.Sous, Police.Petit, new Thickness(14, 0, 14, 0));
            ou.TextWrapping = TextWrapping.NoWrap;
            ou.VerticalAlignment = VerticalAlignment.Center;
            U.Cellule(g, nom, 0); U.Cellule(g, ou, 1);
            if (!t.Irreversible)
            {
                var bt = U.Bouton("Annuler", delegate { Operations.AnnulerUn(t); }, null, null);
                bt.Padding = new Thickness(12, 4, 12, 4);
                bt.Margin = new Thickness(0);
                bt.FontSize = Police.Petit;
                bt.ToolTip = L.T("Remettre exactement la valeur d'avant");
                U.Cellule(g, bt, 2);
            }
            else
            {
                var d = U.Texte("définitif", Coul.Sous, Police.Petit);
                d.VerticalAlignment = VerticalAlignment.Center;
                d.ToolTip = L.T("Ce réglage ne s'annule pas avec l'outil (le point de restauration reste possible).");
                U.Cellule(g, d, 2);
            }
            b.Child = g;
            return b;
        }

        // ----- Le PC en une ligne -----
        static string NomCourt(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = Regex.Replace(s, @"\((R|TM|C)\)", "", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"\s+CPU\s*@.*$|\s+@\s*[\d.]+\s*GHz.*$|\s+\d+-Core Processor.*$|\s+with Radeon.*$", "", RegexOptions.IgnoreCase);
            return Regex.Replace(s, @"\s{2,}", " ").Trim();
        }

        void MajPC()
        {
            if (specs == null) return;
            if (!Materiel.Pret) { specs.Text = L.T("Lecture du matériel…"); return; }
            if (Materiel.Inconnu) { specs.Text = L.T("Le matériel n'a pas pu être lu : tous les réglages sont affichés."); ligneMasques.Visibility = Visibility.Collapsed; return; }
            var l = new List<string>();
            string cpu = NomCourt(Materiel.Processeur);
            if (cpu.Length > 0) l.Add(cpu);
            if (!string.IsNullOrEmpty(Materiel.Memoire)) l.Add(Materiel.Memoire);
            foreach (string gpu in Materiel.CartesGraphiques.Where(x => !Regex.IsMatch(x, "Basic Display|Basic Render|Virtual|Parsec|Remote", RegexOptions.IgnoreCase)).Take(2)) l.Add(NomCourt(gpu));
            string ed = (Materiel.Edition ?? "").Trim();
            if (ed.StartsWith("Microsoft ", StringComparison.OrdinalIgnoreCase)) ed = ed.Substring(10);
            if (ed.Length > 0) l.Add(ed);
            l.Add(Materiel.Portable ? "PC portable" : "PC fixe");
            specs.Text = L.T(string.Join("  ·  ", l.ToArray()));
            Func<bool, string> oui = b => b ? "oui" : "non";
            var detail = new List<string>();
            if (Materiel.Disques.Count > 0) detail.Add("Disques : " + string.Join(", ", Materiel.Disques.ToArray()));
            detail.Add("Bluetooth : " + oui(Materiel.Bluetooth) + "  ·  Wi-Fi : " + oui(Materiel.Wifi) + "  ·  Imprimante : " + oui(Materiel.Imprimante));
            specs.ToolTip = string.Join("\n", detail.ToArray());
            int n = Cat.Reglages.Count(t => !t.Masque && !t.EstService && Materiel.Incompatibilite(t) != null);
            texteMasques.Text = L.T(Materiel.ToutAfficher
                ? (n > 1 ? n + " réglages qui ne servent pas sur ce PC sont affichés." : "1 réglage qui ne sert pas sur ce PC est affiché.")
                : (n > 1 ? n + " réglages ne servent pas sur ce PC." : "1 réglage ne sert pas sur ce PC."));
            lienMasques.Content = L.T(Materiel.ToutAfficher ? "Les masquer" : "Les afficher");
            ligneMasques.Visibility = n > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        public override void QuandMateriel() { MajPC(); MajEtatPC(); }

        // Ce que Tweakium a fait (change quand on applique ou annule).
        public override void Actualiser()
        {
            if (texteEtat == null) return;
            var faits = Cat.Reglages.Where(t => Etat.Contient(t.Id)).ToList();
            int n = faits.Count;
            texteEtat.Text = L.T(n == 0 ? "Rien n'est encore changé sur ce PC. Tout ce que Tweakium fera sera noté ici, avec Annuler."
                                    : U.Pluriel(n, "réglage fait", "réglages faits") + " par Tweakium");
            texteEtat.FontWeight = n == 0 ? FontWeights.Normal : FontWeights.SemiBold;
            texteEtat.Foreground = Coul.P(n == 0 ? Coul.Sous : Coul.Texte);
            listeFaits.Children.Clear();
            var montres = faits.Take(8).ToList();
            for (int i = 0; i < montres.Count; i++) listeFaits.Children.Add(LigneFait(montres[i], i == montres.Count - 1));
            if (faits.Count > montres.Count)
                listeFaits.Children.Add(U.Texte("… et " + U.Pluriel(faits.Count - montres.Count, "autre, marqué", "autres, marqués") + " « Activé » dans leur page.", Coul.Sous, Police.Petit, new Thickness(0, 10, 0, 0)));
            if (n > 0)
            {
                var point = BoutonPoint();
                point.HorizontalAlignment = HorizontalAlignment.Left;
                point.Margin = new Thickness(-8, 8, 0, 0);
                listeFaits.Children.Add(point);
            }
            pointSeul.Visibility = n == 0 ? Visibility.Visible : Visibility.Collapsed;
            voirFaits.Visibility = n > 0 ? Visibility.Visible : Visibility.Collapsed;
            if (n == 0) { listeFaits.Visibility = Visibility.Collapsed; voirFaits.Content = L.T("Voir"); }
            toutAnnuler.Visibility = n > 0 ? Visibility.Visible : Visibility.Collapsed;
            MajEtatPC();
            MajCompteur();
        }

        // Ce qui est coché (change à chaque case) : le bandeau du haut n'apparaît que s'il y a quelque chose à appliquer.
        public override void MajCompteur()
        {
            if (barreCochee == null) return;
            var liste = Selection.Cochees("*");
            var scripts = Selection.ScriptsCoches("*");
            int aFaire = liste.Count(t => !Etat.Contient(t.Id) || t.Irreversible);
            int total = aFaire + scripts.Count;
            if (total == 0) { barreCochee.Visibility = Visibility.Collapsed; return; }
            int a = liste.Count(t => t.Niveau == "A"), c = liste.Count(t => t.Niveau == "C");
            string texte = aFaire + (aFaire > 1 ? " réglages cochés" : " réglage coché") + " à appliquer";
            if (scripts.Count > 0) texte += " + " + scripts.Count + (scripts.Count > 1 ? " scripts" : " script") + " Ultimate";
            if (Profils.Choisi != null) texte += " (profil " + Profils.Choisi + ")";
            texteCoche.Text = L.T(texte + ".");
            if (a + c > 0) texteCoche.Text += "  " + (a + c) + " orange ou rouge : je te demanderai pour chacun.";
            barreCochee.Visibility = Visibility.Visible;
        }
    }
}
