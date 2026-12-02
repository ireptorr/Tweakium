// Tweakium 4 : page Accueil, profils (avec leurs questions), profil complet (enregistrer / charger).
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
            var tt = U.Gras(titre, Coul.Texte, 14);
            tt.VerticalAlignment = VerticalAlignment.Center;
            U.Cellule(haut, ic, 0); U.Cellule(haut, tt, 1);
            var corps = new StackPanel();
            corps.Margin = new Thickness(0, 10, 0, 12);
            if (pastille != null) corps.Children.Add(U.Pastille(pastille[0], pastille[1]));
            corps.Children.Add(U.Texte(texte, Coul.Sous, 12.5));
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

        static void EnregistrerReponses()
        {
            try { File.WriteAllText(FichierReponses, J.Ecrire(Reponses), new UTF8Encoding(true)); } catch { }
        }

        // Petite fenêtre de questions. Renvoie false si on ferme sans valider.
        static bool Questions(string nom)
        {
            if (Reponses == null) Reponses = ParDefaut();
            var w = U.NouvelleFenetre("Profil « " + nom + " » : ce que tu utilises", 640);
            w.MaxHeight = Math.Max(500, U.Fenetre.ActualHeight - 40);
            var racine = new Grid();
            U.Lignes(racine, "Auto", "*", "Auto");
            var haut = new StackPanel();
            haut.Margin = new Thickness(24, 20, 24, 10);
            haut.Children.Add(U.Gras("Avant de cocher le profil « " + nom + " »", Coul.Texte, 19));
            haut.Children.Add(U.Texte("Allume ce que tu utilises : l'outil n'y touchera pas. Éteins ce dont tu ne te sers jamais : ce qui va avec pourra être coupé (les éléments orange restent à confirmer un par un au moment d'appliquer). Tes réponses sont gardées pour la prochaine fois.", Coul.Sous, 12.5, new Thickness(0, 6, 0, 0)));
            U.Rang(racine, haut, 0);
            var defile = new ScrollViewer();
            defile.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            defile.Padding = new Thickness(24, 0, 18, 0);
            var liste = new StackPanel();
            var cases = new Dictionary<string, CheckBox>();
            foreach (var q in Cat.Questions)
            {
                var c = U.Carte(new Thickness(0, 0, 0, 6), new Thickness(14, 9, 14, 9));
                var g = U.Grille("Auto", "*");
                var cb = Interrupteur.Creer("Non", "Oui");
                cb.Margin = new Thickness(0, 0, 12, 0);
                bool v;
                cb.IsChecked = Reponses.TryGetValue(q.Cle, out v) && v;
                var tx = new StackPanel();
                tx.VerticalAlignment = VerticalAlignment.Center;
                tx.Children.Add(U.Gras(q.Texte, Coul.Texte, 13.5));
                tx.Children.Add(U.Texte("Si oui : " + q.Aide, Coul.Discret, 12, new Thickness(0, 2, 0, 0)));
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
            var ok = U.Bouton("Cocher le profil", delegate { w.DialogResult = true; }, "BoutonAccent", "E73E");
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

        static bool DansProfil(Reglage t, Profil p, Regles r)
        {
            if (t.EstService)
            {
                var us = t.Usages;
                if (us.Any(u => r.Utilises.Contains(u))) return false;
                if (t.Niveau == "S") return us.All(u => r.Couper.Contains(u));
                // Orange : seulement si tu as répondu que tu n'utilises rien de ce qu'il fait (confirmé un par un ensuite).
                if (t.Niveau == "A" && us.Count > 0) return us.All(u => r.Inutiles.Contains(u));
                return false;
            }
            if (!Materiel.Visible(t)) return false;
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
            Journal.Ecrire("Profil " + nom + " : " + n + " élément(s) cochés. Pas utilisé : " + (non.Length > 0 ? string.Join(", ", non) : "rien") + ".", "OK");
            PanneauProfil.Montrer();
        }

        public static void ToutDecocher()
        {
            Selection.Definir("*", t => false);
            Selection.ViderScripts("*");
            Choisi = null;
            if (ChoixChange != null) ChoixChange();
            PanneauProfil.Cacher();
        }

        // Revenir à Windows d'origine : annule tout ce que l'outil a fait, ou ouvre la restauration du système.
        public static void Origine()
        {
            var faits = Etat.Ids.Where(i => Cat.ParId.ContainsKey(i)).ToArray();
            string msg = "Revenir aux réglages d'origine :\n\n";
            if (faits.Length > 0) msg += "OUI = annuler les " + faits.Length + " réglage(s) faits par l'outil. Chaque valeur d'origine (registre, services, tâches…) est remise exactement comme avant. Les applis supprimées ne reviennent pas (réinstalle-les depuis le Store).\n\n";
            else msg += "L'outil n'a encore rien changé sur ce PC : OUI décoche simplement tout.\n\n";
            msg += "NON = ouvrir la Restauration du système, pour revenir à un point de restauration (créé par l'outil avant chaque série). C'est ce qu'il faut pour défaire aussi les scripts Ultimate et ce qui a été fait hors de l'outil.\n\nANNULER = ne rien faire.";
            var r = U.Question(msg, "Tweakium : revenir à l'origine", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            if (r == MessageBoxResult.No) { U.Lancer("rstrui.exe", null); return; }
            if (r != MessageBoxResult.Yes) return;
            ToutDecocher();
            if (faits.Length == 0) return;
            Moteur.Appeler("Undo-MoteurIds", Moteur.P("Ids", faits), delegate { Journal.Ecrire("Retour à l'origine terminé : tout ce que l'outil avait fait est annulé.", "OK"); }, true);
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
        public static void Importer(string fichier)
        {
            if (string.IsNullOrEmpty(fichier))
            {
                var d = new Microsoft.Win32.OpenFileDialog();
                d.Filter = "Profil Tweakium (*.json)|*.json";
                d.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (d.ShowDialog(U.Fenetre) != true) return;
                fichier = d.FileName;
            }
            object p;
            try { p = J.Lire(J.LireFichier(fichier)); }
            catch (Exception e) { U.Question("Fichier illisible : " + e.Message, "Tweakium", MessageBoxButton.OK, MessageBoxImage.Error); return; }
            if (J.S(p, "Outil") != "Tweakium") { U.Question("Ce fichier n'est pas un profil de Tweakium.", "Tweakium", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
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
            if (menu.Count > 0 && U.Oui("Le profil masque aussi " + menu.Count + " entrée(s) du clic droit. Les masquer maintenant ?"))
                MenuCD.MasquerDepuisProfil(menu);
            Journal.Ecrire("Profil chargé (" + J.S(p, "Date") + ") : " + Selection.Cochees("*").Count + " réglage(s) cochés. Clique « Appliquer » pour les faire.", "OK");
            PanneauProfil.Montrer();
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
            titre.Text = (Profils.Choisi != null ? "Profil « " + Profils.Choisi + " » : " : "Profil : ") + liste.Count + " élément(s) cochés";
            string d = string.Join(" · ", liste.GroupBy(t => string.IsNullOrEmpty(t.Theme) ? "Services" : t.Theme).Select(g => g.Key + " " + g.Count()).ToArray());
            if (risques > 0) d += "\n" + risques + " orange ou rouge : je te demanderai pour chacun.";
            if (scripts.Count > 0) d += "\n+ " + scripts.Count + " script(s) Ultimate cochés.";
            detail.Text = d;
            panneau.Visibility = Visibility.Visible;
        }
    }

    // ----- Accueil : ce qui est fait sur le PC, les 3 étapes, les profils, le filet de sécurité -----
    public class PageAccueil : Page
    {
        TextBlock grandNombre, texteNombre, sousNombre, specs, texteMasques;
        Grid ligneMasques;
        StackPanel barres, listeFaits, resultats;
        Border cadreResultats;
        Button toutAnnuler, appliquer, toutDecocher, voirResume;
        TextBlock etape1Choix, etape2Texte, etape2Scripts;
        readonly TextBlock[] points = new TextBlock[3];
        readonly Dictionary<string, Button> tuiles = new Dictionary<string, Button>();
        readonly Dictionary<string, TextBlock> descTuiles = new Dictionary<string, TextBlock>();
        readonly Dictionary<string, TextBlock> cocheTuiles = new Dictionary<string, TextBlock>();
        readonly Dictionary<string, Border> iconeTuiles = new Dictionary<string, Border>();

        class LigneBarre { public string Nom, Glyphe; public int Faits, Total, Rang; }

        public PageAccueil() { Cle = "Accueil"; Titre = "Accueil"; Glyphe = "E80F"; SansDetail = true; SansEntete = true; }

        protected override void Remplir()
        {
            Liste.Margin = new Thickness(0, 0, 16, 28);
            Liste.Children.Add(Haut());
            Liste.Children.Add(Heros());
            Liste.Children.Add(Etapes3());
            Liste.Children.Add(Legende());
            Liste.Children.Add(BlocProfils());
            Liste.Children.Add(Bas());
            Profils.ChoixChange += MajTuiles;
            MajTuiles();
            MajPC();
            Actualiser();
        }

        // ----- Ligne du haut : le PC en une ligne, et la recherche dans tous les réglages -----
        UIElement Haut()
        {
            var sp = new StackPanel();
            sp.Margin = new Thickness(0, 0, 0, 34);
            var g = U.Grille("*", "Auto");
            var gauche = new StackPanel();
            gauche.VerticalAlignment = VerticalAlignment.Center;
            specs = U.Texte("Lecture du matériel…", Coul.Discret, 13);
            gauche.Children.Add(specs);
            ligneMasques = U.Grille("Auto", "Auto");
            ligneMasques.Margin = new Thickness(0, 8, 0, 0);
            texteMasques = U.Texte("", Coul.Discret, 12.5);
            texteMasques.VerticalAlignment = VerticalAlignment.Center;
            var bascule = Interrupteur.Creer("Masqués", "Affichés");
            bascule.Margin = new Thickness(12, 0, 0, 0);
            bascule.ToolTip = "Allumé = les réglages pour du matériel ou des logiciels absents de ce PC sont aussi affichés (marqués « Pas pour ce PC »).";
            bascule.IsChecked = Materiel.ToutAfficher;
            bascule.Checked += delegate { Materiel.ToutAfficher = true; FenetrePrincipale.Instance.FiltresChanges(); };
            bascule.Unchecked += delegate { Materiel.ToutAfficher = false; FenetrePrincipale.Instance.FiltresChanges(); };
            U.Cellule(ligneMasques, texteMasques, 0);
            U.Cellule(ligneMasques, bascule, 1);
            ligneMasques.Visibility = Visibility.Collapsed;
            gauche.Children.Add(ligneMasques);
            U.Cellule(g, gauche, 0);

            // La recherche de l'Accueil fouille toutes les pages (Ctrl+F marche ici aussi).
            Recherche = new TextBox();
            var st = U.Style("Recherche");
            if (st != null) Recherche.Style = st;
            Recherche.Tag = "Chercher un réglage…  (Ctrl+F)";
            Recherche.Width = 320; Recherche.Height = 38;
            Recherche.Margin = new Thickness(16, 0, 0, 0);
            Recherche.VerticalAlignment = VerticalAlignment.Top;
            var minuteur = new System.Windows.Threading.DispatcherTimer();
            minuteur.Interval = TimeSpan.FromMilliseconds(120);
            minuteur.Tick += delegate { minuteur.Stop(); U.Proteger(Chercher); };
            Recherche.TextChanged += delegate { minuteur.Stop(); minuteur.Start(); };
            U.Cellule(g, Recherche, 1);
            sp.Children.Add(g);

            cadreResultats = U.Carte(new Thickness(0, 14, 0, 0), new Thickness(8, 8, 8, 8));
            resultats = new StackPanel();
            cadreResultats.Child = resultats;
            cadreResultats.Visibility = Visibility.Collapsed;
            sp.Children.Add(cadreResultats);
            return sp;
        }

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
            if (trouves.Count == 0) resultats.Children.Add(U.Texte("Aucun réglage ne correspond à « " + q + " ».", Coul.Discret, 13, new Thickness(10, 8, 10, 4)));
            var bas = new WrapPanel();
            bas.Margin = new Thickness(0, 4, 0, 0);
            if (trouves.Count > 8)
            {
                var plus = U.Texte("… et " + (trouves.Count - 8) + " autre(s) : précise ta recherche.", Coul.Discret, 12.5, new Thickness(10, 6, 16, 6));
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
            var point = new System.Windows.Shapes.Ellipse();
            point.Width = 7; point.Height = 7;
            point.Fill = Coul.P(Coul.Niveau(t.Niveau));
            point.Margin = new Thickness(0, 0, 12, 0);
            point.VerticalAlignment = VerticalAlignment.Center;
            point.ToolTip = Coul.NomNiveau(t.Niveau);
            var nom = U.Texte(t.Nom, Coul.Texte, 13.5);
            nom.TextWrapping = TextWrapping.NoWrap;
            nom.TextTrimming = TextTrimming.CharacterEllipsis;
            string ou = PageDuReglage(t);
            var info = U.Texte((ou ?? "") + (string.IsNullOrEmpty(t.Section) || ou == null ? "" : " › " + t.Section), Coul.Discret, 12.5, new Thickness(16, 0, 0, 0));
            info.TextWrapping = TextWrapping.NoWrap;
            info.VerticalAlignment = VerticalAlignment.Center;
            U.Cellule(g, point, 0); U.Cellule(g, nom, 1); U.Cellule(g, info, 2);
            b.Content = g;
            b.ToolTip = "Ouvrir la page où se trouve ce réglage";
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

        // ----- Grand chiffre : réglages appliqués, et barres par thème -----
        UIElement Heros()
        {
            var g = U.Grille("*", "56", "*");
            g.Margin = new Thickness(0, 0, 0, 40);
            var gauche = new StackPanel();
            gauche.VerticalAlignment = VerticalAlignment.Center;
            grandNombre = new TextBlock();
            grandNombre.FontFamily = U.Titres;
            grandNombre.FontWeight = FontWeights.Light;
            grandNombre.FontSize = 84;
            grandNombre.Foreground = Coul.P(Coul.Texte);
            grandNombre.Margin = new Thickness(-4, -12, 0, 0);
            texteNombre = U.Titre("réglages appliqués", 30);
            sousNombre = U.Texte("", Coul.Sous, 15.5, new Thickness(0, 14, 0, 0));
            sousNombre.LineHeight = 23;
            sousNombre.MaxWidth = 470;
            sousNombre.HorizontalAlignment = HorizontalAlignment.Left;
            gauche.Children.Add(grandNombre);
            gauche.Children.Add(texteNombre);
            gauche.Children.Add(sousNombre);
            U.Cellule(g, gauche, 0);
            barres = new StackPanel();
            barres.VerticalAlignment = VerticalAlignment.Center;
            U.Cellule(g, barres, 2);
            return g;
        }

        void MajBarres()
        {
            barres.Children.Clear();
            var lignes = new List<LigneBarre>();
            int rang = 0;
            foreach (var th in Cat.Themes)
            {
                var l = Cat.DePage(th.Nom).Where(t => !t.Masque).ToList();
                if (l.Count == 0) continue;
                lignes.Add(new LigneBarre { Nom = th.Nom, Glyphe = th.Glyphe, Faits = l.Count(t => Etat.Contient(t.Id)), Total = l.Count, Rang = rang++ });
            }
            if (Cat.Services.Count > 0)
                lignes.Add(new LigneBarre { Nom = "Services", Glyphe = "E770", Faits = Cat.Services.Count(t => Etat.Contient(t.Id)), Total = Cat.Services.Count, Rang = rang++ });
            foreach (var b in lignes.OrderByDescending(x => x.Faits).ThenBy(x => x.Rang).Take(6))
            {
                var g = U.Grille("26", "150", "*", "64");
                g.Margin = new Thickness(0, 0, 0, 14);
                g.Background = Brushes.Transparent;
                g.Cursor = System.Windows.Input.Cursors.Hand;
                g.ToolTip = "Ouvrir « " + b.Nom + " »";
                var nom = U.Texte(b.Nom, Coul.Menu, 13.5);
                nom.TextWrapping = TextWrapping.NoWrap;
                nom.TextTrimming = TextTrimming.CharacterEllipsis;
                nom.VerticalAlignment = VerticalAlignment.Center;
                var piste = new Grid();
                piste.Height = 4;
                piste.VerticalAlignment = VerticalAlignment.Center;
                piste.Margin = new Thickness(14, 0, 14, 0);
                var fond = new Border();
                fond.Background = Coul.P(Coul.Bord);
                fond.CornerRadius = new CornerRadius(2);
                piste.Children.Add(fond);
                if (b.Faits > 0)
                {
                    var plein = new Grid();
                    var c1 = new ColumnDefinition(); c1.Width = new GridLength(b.Faits, GridUnitType.Star);
                    var c2 = new ColumnDefinition(); c2.Width = new GridLength(Math.Max(0, b.Total - b.Faits), GridUnitType.Star);
                    plein.ColumnDefinitions.Add(c1); plein.ColumnDefinitions.Add(c2);
                    var r = new Border();
                    r.Background = Coul.P(Coul.Texte);
                    r.CornerRadius = new CornerRadius(2);
                    U.Cellule(plein, r, 0);
                    piste.Children.Add(plein);
                }
                var nb = U.Texte(b.Faits + " / " + b.Total, b.Faits > 0 ? Coul.Texte : Coul.Discret, 12.5);
                nb.TextWrapping = TextWrapping.NoWrap;
                nb.TextAlignment = TextAlignment.Right;
                nb.VerticalAlignment = VerticalAlignment.Center;
                if (!string.IsNullOrEmpty(b.Glyphe))
                {
                    var ic = U.Glyphe(b.Glyphe, 13, b.Faits > 0 ? Coul.Texte : Coul.Discret);
                    U.Cellule(g, ic, 0);
                }
                U.Cellule(g, nom, 1); U.Cellule(g, piste, 2); U.Cellule(g, nb, 3);
                string cle = b.Nom;
                g.MouseLeftButtonUp += delegate { U.Proteger(delegate { FenetrePrincipale.Instance.Montrer(cle); }); };
                barres.Children.Add(g);
            }
        }

        // ----- Les 3 étapes -----
        Border CarteEtape(string n, string glyphe, string titre, string texte, bool blanche, out StackPanel corps, out TextBlock desc)
        {
            var c = new Border();
            c.CornerRadius = new CornerRadius(12);
            c.Padding = new Thickness(22);
            c.Background = Coul.P(blanche ? Coul.Texte : Coul.Carte);
            var sp = new StackPanel();
            var ligne = U.Pile(Orientation.Horizontal);
            var ic = U.Icone(glyphe, blanche ? Coul.Noir : Coul.Texte, 30, 8, 14);
            ic.Margin = new Thickness(0, 0, 10, 0);
            var en = U.Texte("Étape " + n, blanche ? "#525252" : Coul.Discret, 13);
            en.VerticalAlignment = VerticalAlignment.Center;
            ligne.Children.Add(ic);
            ligne.Children.Add(en);
            sp.Children.Add(ligne);
            var t = U.Titre(titre, 19);
            t.Margin = new Thickness(0, 14, 0, 0);
            if (blanche) t.Foreground = Coul.P(Coul.Noir);
            sp.Children.Add(t);
            desc = U.Texte(texte, blanche ? "#404040" : Coul.Sous, 13.5, new Thickness(0, 8, 0, 0));
            desc.LineHeight = 20;
            sp.Children.Add(desc);
            c.Child = sp;
            corps = sp;
            return c;
        }

        UIElement Etapes3()
        {
            var g = U.Grille("*", "12", "*", "12", "*");
            g.Margin = new Thickness(0, 0, 0, 14);
            StackPanel c1, c2, c3;
            TextBlock d1, d3;
            var e1 = CarteEtape("1", "E77B", "Choisis un profil", "Il coche ce qui va avec ton usage, dans toutes les pages. Tu peux ensuite ajuster à la main.", false, out c1, out d1);
            etape1Choix = U.Texte("", Coul.Texte, 13.5, new Thickness(0, 12, 0, 0));
            c1.Children.Add(etape1Choix);

            var e2 = CarteEtape("2", "E762", "Vérifie ce qui est coché", "", false, out c2, out etape2Texte);
            var wp = new WrapPanel();
            wp.Margin = new Thickness(0, 12, 0, 0);
            string[] couleurs = { Coul.Vert, Coul.Orange, Coul.Rouge };
            for (int i = 0; i < 3; i++)
            {
                var sp = U.Pile(Orientation.Horizontal);
                sp.Margin = new Thickness(0, 0, 16, 4);
                var e = new System.Windows.Shapes.Ellipse();
                e.Width = 7; e.Height = 7;
                e.Fill = Coul.P(couleurs[i]);
                e.Margin = new Thickness(0, 0, 7, 0);
                e.VerticalAlignment = VerticalAlignment.Center;
                points[i] = U.Texte("", Coul.Menu, 13);
                points[i].VerticalAlignment = VerticalAlignment.Center;
                sp.Children.Add(e);
                sp.Children.Add(points[i]);
                wp.Children.Add(sp);
            }
            c2.Children.Add(wp);
            etape2Scripts = U.Texte("", Coul.Sous, 12.5, new Thickness(0, 2, 0, 0));
            c2.Children.Add(etape2Scripts);
            var liens = U.Pile(Orientation.Horizontal);
            liens.Margin = new Thickness(-10, 8, 0, 0);
            voirResume = U.Bouton("Voir le résumé", PanneauProfil.Montrer, "BoutonLien", null);
            toutDecocher = U.Bouton("Tout décocher", Profils.ToutDecocher, "BoutonLien", null);
            liens.Children.Add(voirResume);
            liens.Children.Add(toutDecocher);
            c2.Children.Add(liens);

            var e3 = CarteEtape("3", "E8FB", "Applique", "Un point de restauration Windows est créé juste avant. Les orange et rouges te sont demandés un par un.", true, out c3, out d3);
            appliquer = U.Bouton("Appliquer", delegate { Operations.Appliquer("*"); }, "BoutonNoir", null);
            appliquer.HorizontalAlignment = HorizontalAlignment.Left;
            appliquer.Margin = new Thickness(0, 16, 0, 0);
            c3.Children.Add(appliquer);

            U.Cellule(g, e1, 0); U.Cellule(g, e2, 2); U.Cellule(g, e3, 4);
            return g;
        }

        // Ce que veulent dire les trois couleurs, en une ligne.
        UIElement Legende()
        {
            var wp = new WrapPanel();
            wp.Margin = new Thickness(4, 0, 0, 44);
            foreach (var l in new[] {
                new[] { "Sûr", Coul.Vert, "sans risque pour ton usage" },
                new[] { "Attention", Coul.Orange, "coupe quelque chose que tu pourrais utiliser" },
                new[] { "Risqué", Coul.Rouge, "peut casser une fonction importante" } })
            {
                var sp = U.Pile(Orientation.Horizontal);
                sp.Margin = new Thickness(0, 0, 24, 4);
                var e = new System.Windows.Shapes.Ellipse();
                e.Width = 7; e.Height = 7;
                e.Fill = Coul.P(l[1]);
                e.Margin = new Thickness(0, 0, 8, 0);
                e.VerticalAlignment = VerticalAlignment.Center;
                var t = new TextBlock();
                t.FontSize = 12.5;
                t.Foreground = Coul.P(Coul.Discret);
                t.VerticalAlignment = VerticalAlignment.Center;
                var gras = new System.Windows.Documents.Run(l[0]);
                gras.Foreground = Coul.P(Coul.Menu);
                gras.FontWeight = FontWeights.SemiBold;
                t.Inlines.Add(gras);
                t.Inlines.Add(new System.Windows.Documents.Run(" : " + l[2]));
                sp.Children.Add(e);
                sp.Children.Add(t);
                wp.Children.Add(sp);
            }
            return wp;
        }

        // ----- Profils : grandes tuiles, celle choisie en blanc -----
        UIElement BlocProfils()
        {
            var sp = new StackPanel();
            sp.Margin = new Thickness(0, 0, 0, 44);
            var h = U.Grille("Auto", "*");
            h.Margin = new Thickness(0, 0, 0, 16);
            U.Cellule(h, U.Titre("Profils", 24), 0);
            var info = U.Texte("Un clic coche tout ce qui va avec. Rien de risqué n'est coché d'avance.", Coul.Discret, 13.5, new Thickness(16, 0, 0, 3));
            info.HorizontalAlignment = HorizontalAlignment.Right;
            info.VerticalAlignment = VerticalAlignment.Bottom;
            info.TextAlignment = TextAlignment.Right;
            U.Cellule(h, info, 1);
            sp.Children.Add(h);
            var grille = new UniformGrid();
            grille.Rows = 1;
            grille.Columns = Math.Max(1, Cat.Profils.Count);
            int i = 0;
            foreach (var pr in Cat.Profils)
            {
                string nom = pr.Nom;
                var b = new Button();
                var st = U.Style("Tuile");
                if (st != null) b.Style = st;
                b.MinHeight = 150;
                b.Margin = new Thickness(0, 0, i < Cat.Profils.Count - 1 ? 12 : 0, 0);
                var c = new StackPanel();
                var haut = U.Grille("*", "Auto");
                var ligneIcone = U.Grille("Auto", "*");
                ligneIcone.Margin = new Thickness(0, 0, 0, 14);
                var ic = new Border();
                ic.Width = 36; ic.Height = 36;
                ic.CornerRadius = new CornerRadius(10);
                var glp = U.Glyphe(string.IsNullOrEmpty(pr.Glyphe) ? "E734" : pr.Glyphe, 16, null);
                glp.HorizontalAlignment = HorizontalAlignment.Center;
                ic.Child = glp;
                ic.HorizontalAlignment = HorizontalAlignment.Left;
                U.Cellule(ligneIcone, ic, 0);
                c.Children.Add(ligneIcone);
                var tn = new TextBlock();
                tn.Text = pr.Nom;
                tn.FontFamily = U.Titres;
                tn.FontWeight = FontWeights.SemiBold;
                tn.FontSize = 18;
                tn.TextWrapping = TextWrapping.Wrap;
                var coche = U.Glyphe("E73E", 14, null);
                coche.Margin = new Thickness(8, 4, 0, 0);
                coche.VerticalAlignment = VerticalAlignment.Top;
                coche.Visibility = Visibility.Collapsed;
                U.Cellule(haut, tn, 0); U.Cellule(haut, coche, 1);
                c.Children.Add(haut);
                var d = U.Texte(pr.Description, Coul.Sous, 13, new Thickness(0, 8, 0, 0));
                d.LineHeight = 19;
                c.Children.Add(d);
                b.Content = c;
                b.ToolTip = "Cocher le profil « " + pr.Nom + " » : quelques questions d'abord, rien n'est appliqué tout de suite.";
                b.Click += delegate { U.Proteger(delegate { Profils.Selectionner(nom); }); };
                tuiles[nom] = b; descTuiles[nom] = d; cocheTuiles[nom] = coche; iconeTuiles[nom] = ic;
                grille.Children.Add(b);
                i++;
            }
            sp.Children.Add(grille);
            return sp;
        }

        void MajTuiles()
        {
            foreach (var kv in tuiles)
            {
                bool actif = kv.Key == Profils.Choisi;
                var b = kv.Value;
                b.Background = Coul.P(actif ? Coul.Texte : Coul.Carte);
                b.BorderBrush = Coul.P(actif ? Coul.Texte : Coul.Bord);
                b.Foreground = Coul.P(actif ? Coul.Noir : Coul.Texte);
                descTuiles[kv.Key].Foreground = Coul.P(actif ? "#404040" : Coul.Sous);
                Border ic;
                if (iconeTuiles.TryGetValue(kv.Key, out ic)) ic.Background = actif ? Coul.PA(Coul.Noir, 0x14) : Coul.PA(Coul.Texte, 0x14);
                cocheTuiles[kv.Key].Visibility = actif ? Visibility.Visible : Visibility.Collapsed;
            }
            if (etape1Choix != null)
            {
                bool choisi = Profils.Choisi != null;
                etape1Choix.Text = choisi ? "Choisi : " + Profils.Choisi : "Aucun pour l'instant : choisis-en un plus bas.";
                etape1Choix.Foreground = Coul.P(choisi ? Coul.Texte : Coul.Discret);
                etape1Choix.FontWeight = choisi ? FontWeights.SemiBold : FontWeights.Normal;
            }
        }

        // ----- Bas : ce qui a été changé (avec Annuler) et le filet de sécurité -----
        UIElement Bas()
        {
            var g = U.Grille("*", "40", "*");
            var gauche = new StackPanel();
            var h = U.Grille("*", "Auto");
            h.Margin = new Thickness(0, 0, 0, 10);
            var tt = U.Titre("Ce que Tweakium a changé", 18);
            tt.VerticalAlignment = VerticalAlignment.Center;
            U.Cellule(h, tt, 0);
            toutAnnuler = U.Bouton("Tout annuler", Operations.ToutAnnuler, "BoutonLien", null);
            toutAnnuler.Foreground = Coul.P("#FF8A8A");
            toutAnnuler.ToolTip = "Remet exactement les valeurs d'avant pour tout ce que l'outil a fait (confirmation demandée).";
            U.Cellule(h, toutAnnuler, 1);
            gauche.Children.Add(h);
            listeFaits = new StackPanel();
            gauche.Children.Add(listeFaits);
            U.Cellule(g, gauche, 0);

            var droite = new StackPanel();
            var t2 = U.Titre("Filet de sécurité", 18);
            t2.Margin = new Thickness(0, 4, 0, 14);
            droite.Children.Add(t2);
            var ug = new UniformGrid();
            ug.Columns = 2;
            ug.Children.Add(TuileSecurite("EA18", "Point de restauration", "En créer un maintenant", Operations.PointRestauration, 0));
            ug.Children.Add(TuileSecurite("E7A7", "Windows d'origine", "Tout remettre comme avant", Profils.Origine, 1));
            ug.Children.Add(TuileSecurite("E74E", "Enregistrer mon profil", "Pour le réappliquer après un formatage", Profils.Exporter, 0));
            ug.Children.Add(TuileSecurite("E8E5", "Charger un profil", "Depuis un fichier enregistré", delegate { Profils.Importer(null); }, 1));
            droite.Children.Add(ug);
            droite.Children.Add(U.Texte("Un point de restauration est aussi créé tout seul avant chaque série. Le journal (en bas à gauche) montre tout ce que fait l'outil.", Coul.Discret, 12, new Thickness(2, 4, 0, 0)));
            U.Cellule(g, droite, 2);
            return g;
        }

        static Button TuileSecurite(string glyphe, string titre, string texte, Action clic, int colonne)
        {
            var b = new Button();
            var st = U.Style("Tuile");
            if (st != null) b.Style = st;
            b.BorderThickness = new Thickness(0);
            b.Padding = new Thickness(16, 14, 16, 14);
            b.Margin = new Thickness(0, 0, colonne == 0 ? 10 : 0, 10);
            b.MinHeight = 68;
            var g = U.Grille("Auto", "*");
            var ic = U.Icone(glyphe, Coul.Texte, 32, 8, 14);
            ic.Margin = new Thickness(0, 0, 12, 0);
            ic.VerticalAlignment = VerticalAlignment.Center;
            var sp = new StackPanel();
            sp.VerticalAlignment = VerticalAlignment.Center;
            sp.Children.Add(U.Gras(titre, Coul.Texte, 13.5));
            sp.Children.Add(U.Texte(texte, Coul.Discret, 12.5, new Thickness(0, 3, 0, 0)));
            U.Cellule(g, ic, 0); U.Cellule(g, sp, 1);
            b.Content = g;
            b.Click += delegate { U.Proteger(clic); };
            return b;
        }

        UIElement LigneFait(Reglage t, bool derniere)
        {
            var b = new Border();
            b.BorderBrush = Coul.P(Coul.Bord);
            b.BorderThickness = new Thickness(0, 1, 0, derniere ? 1 : 0);
            b.Padding = new Thickness(0, 9, 0, 9);
            var g = U.Grille("*", "Auto", "Auto");
            var nom = U.Texte(t.Nom, Coul.Texte, 13.5);
            nom.TextWrapping = TextWrapping.NoWrap;
            nom.TextTrimming = TextTrimming.CharacterEllipsis;
            nom.VerticalAlignment = VerticalAlignment.Center;
            nom.ToolTip = t.Nom;
            var ou = U.Texte(PageDuReglage(t) ?? "", Coul.Discret, 12.5, new Thickness(14, 0, 14, 0));
            ou.TextWrapping = TextWrapping.NoWrap;
            ou.VerticalAlignment = VerticalAlignment.Center;
            U.Cellule(g, nom, 0); U.Cellule(g, ou, 1);
            if (!t.Irreversible)
            {
                var bt = U.Bouton("Annuler", delegate { Operations.AnnulerUn(t); }, null, null);
                bt.Padding = new Thickness(12, 4, 12, 4);
                bt.Margin = new Thickness(0);
                bt.FontSize = 12;
                bt.ToolTip = "Remettre exactement la valeur d'avant";
                U.Cellule(g, bt, 2);
            }
            else
            {
                var d = U.Texte("définitif", Coul.Discret, 12);
                d.VerticalAlignment = VerticalAlignment.Center;
                d.ToolTip = "Ce réglage ne s'annule pas avec l'outil (le point de restauration reste possible).";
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
            if (!Materiel.Pret) { specs.Text = "Lecture du matériel…"; return; }
            if (Materiel.Inconnu) { specs.Text = "Le matériel n'a pas pu être lu : tous les réglages sont affichés."; ligneMasques.Visibility = Visibility.Collapsed; return; }
            var l = new List<string>();
            string cpu = NomCourt(Materiel.Processeur);
            if (cpu.Length > 0) l.Add(cpu);
            if (!string.IsNullOrEmpty(Materiel.Memoire)) l.Add(Materiel.Memoire);
            foreach (string gpu in Materiel.CartesGraphiques.Where(x => !Regex.IsMatch(x, "Basic Display|Basic Render|Virtual|Parsec|Remote", RegexOptions.IgnoreCase)).Take(2)) l.Add(NomCourt(gpu));
            string ed = (Materiel.Edition ?? "").Trim();
            if (ed.StartsWith("Microsoft ", StringComparison.OrdinalIgnoreCase)) ed = ed.Substring(10);
            if (ed.Length > 0) l.Add(ed);
            l.Add(Materiel.Portable ? "PC portable" : "PC fixe");
            specs.Text = string.Join("  ·  ", l.ToArray());
            Func<bool, string> oui = b => b ? "oui" : "non";
            var detail = new List<string>();
            if (Materiel.Disques.Count > 0) detail.Add("Disques : " + string.Join(", ", Materiel.Disques.ToArray()));
            detail.Add("Bluetooth : " + oui(Materiel.Bluetooth) + "  ·  Wi-Fi : " + oui(Materiel.Wifi) + "  ·  Imprimante : " + oui(Materiel.Imprimante));
            specs.ToolTip = string.Join("\n", detail.ToArray());
            int n = Cat.Reglages.Count(t => !t.Masque && !t.EstService && Materiel.Incompatibilite(t) != null);
            texteMasques.Text = n + " réglage(s) ne concernent pas ce PC (matériel ou logiciel absent).";
            ligneMasques.Visibility = n > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        public override void QuandMateriel() { MajPC(); }

        // Ce que l'outil a fait (change quand on applique ou annule).
        public override void Actualiser()
        {
            if (grandNombre == null) return;
            int n = Etat.Ids.Count;
            grandNombre.Text = n.ToString();
            texteNombre.Text = n == 1 ? "réglage appliqué" : "réglages appliqués";
            sousNombre.Text = n == 0
                ? "Rien n'est encore changé sur ce PC. Suis les trois étapes ci-dessous pour commencer."
                : "Tout ce que Tweakium a changé est noté. « Annuler » remet exactement l'état d'avant.";
            MajBarres();
            listeFaits.Children.Clear();
            var faits = Cat.Reglages.Where(t => Etat.Contient(t.Id)).ToList();
            if (faits.Count == 0)
                listeFaits.Children.Add(U.Texte("Rien pour l'instant. Ce que Tweakium change apparaîtra ici, avec un bouton pour l'annuler.", Coul.Discret, 13, new Thickness(0, 6, 0, 0)));
            else
            {
                var montres = faits.Take(6).ToList();
                for (int i = 0; i < montres.Count; i++) listeFaits.Children.Add(LigneFait(montres[i], i == montres.Count - 1));
                if (faits.Count > montres.Count)
                    listeFaits.Children.Add(U.Texte("… et " + (faits.Count - montres.Count) + " autre(s), marqués « Fait par l'outil » dans leurs pages.", Coul.Discret, 12.5, new Thickness(0, 10, 0, 0)));
            }
            toutAnnuler.IsEnabled = n > 0;
            MajCompteur();
        }

        // Ce qui est coché (change à chaque case).
        public override void MajCompteur()
        {
            if (appliquer == null) return;
            var liste = Selection.Cochees("*");
            var scripts = Selection.ScriptsCoches("*");
            int s = liste.Count(t => t.Niveau == "S"), a = liste.Count(t => t.Niveau == "A"), c = liste.Count(t => t.Niveau == "C");
            int aFaire = liste.Count(t => !Etat.Contient(t.Id) || t.Irreversible);
            etape2Texte.Text = liste.Count == 0 && scripts.Count == 0
                ? "Rien de coché pour l'instant. Choisis un profil, ou coche à la main dans les pages."
                : liste.Count + " coché(s) dans toutes les pages.";
            points[0].Text = s + (s > 1 ? " sûrs" : " sûr");
            points[1].Text = a + " attention";
            points[2].Text = c + (c > 1 ? " risqués" : " risqué");
            etape2Scripts.Text = scripts.Count > 0 ? "+ " + scripts.Count + " script(s) Ultimate" : "";
            etape2Scripts.Visibility = scripts.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            toutDecocher.IsEnabled = liste.Count > 0 || scripts.Count > 0;
            voirResume.IsEnabled = liste.Count > 0 || scripts.Count > 0;
            int total = aFaire + scripts.Count;
            if (total == 0)
            {
                appliquer.Content = liste.Count > 0 ? "Déjà tout appliqué" : "Rien à appliquer";
                appliquer.IsEnabled = false;
            }
            else
            {
                string texte = "Appliquer ";
                if (aFaire > 0) texte += aFaire + (aFaire > 1 ? " réglages" : " réglage");
                if (aFaire > 0 && scripts.Count > 0) texte += " + ";
                if (scripts.Count > 0) texte += scripts.Count + (scripts.Count > 1 ? " scripts" : " script");
                appliquer.Content = texte;
                appliquer.IsEnabled = true;
            }
        }
    }
}
