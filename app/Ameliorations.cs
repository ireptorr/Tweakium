// Tweakium : ligne de commande et profil appliqué au lancement.
//   Tweakium.exe -Profil "profil.json"         ouvre Tweakium, montre ce que le profil va changer, puis l'applique (clé USB « déjà réglée »)
//   Tweakium.exe -Profil "profil.json" -Auto   applique tout de suite ce qui est sans risque, puis montre un compte rendu
//                                              (aussi quand un fichier sans-apercu.txt est à côté du profil)
//   Tweakium.exe -Verifier                     vérification des réglages défaits, sans fenêtre (tâche planifiée, voir Surveillance.cs)
//   Tweakium.exe -Simulation -CapturesPages "dossier" "Diagnostic;Mesures:bas"   images de quelques pages, puis fermeture
// Avant de cocher un profil, Tweakium dit combien de choses il va vraiment changer sur ce PC (ApercuProfil).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Tweakium
{
    public static class Ameliorations
    {
        // Tout au début, avant toute fenêtre : modes sans interface. true = Tweakium doit s'arrêter là.
        public static bool AvantTout(string[] args)
        {
            foreach (string a in args)
                if (string.Equals(a, "-Verifier", StringComparison.OrdinalIgnoreCase))
                {
                    Programme.Exe = System.Reflection.Assembly.GetExecutingAssembly().Location;
                    // Notification dans la langue choisie (les traductions sont dans l'archive du .exe).
                    try { L.Choisir(); if (!L.Fr) { Programme.ChargerFichiers(); L.Charger(); } } catch { }
                    Surveillance.Verifier();
                    return true;
                }
            return false;
        }

        // Options de la ligne de commande propres à ces ajouts (true = l'option est prise ; i avance sur sa valeur).
        public static bool Argument(string[] args, ref int i)
        {
            string a = args[i];
            if (string.Equals(a, "-Profil", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) { ProfilAuto.Fichier = args[++i]; return true; }
            if (string.Equals(a, "-Auto", StringComparison.OrdinalIgnoreCase)) { ProfilAuto.SansApercu = true; return true; }
            if (string.Equals(a, "-CapturesPages", StringComparison.OrdinalIgnoreCase) && i + 2 < args.Length) { CapturesPages.Dossier = args[++i]; CapturesPages.Liste = args[++i]; return true; }
            return false;
        }

        // Une fois les pages prêtes.
        public static void PagesPretes(FenetrePrincipale f)
        {
            if (CapturesPages.Dossier != null) { CapturesPages.Lancer(f); return; }
            if (ProfilAuto.Fichier != null) ProfilAuto.Lancer(f);
        }
    }

    // ----- Aperçu d'un profil : ce qu'il changera vraiment sur CE PC -----
    public static class ApercuProfil
    {
        public static bool Auto;          // profil appliqué au lancement (-Profil) : le bouton dit « Appliquer »
        public static bool Accepte;       // réponse à la dernière question

        public static bool Confirmer(object profil)
        {
            Accepte = false;
            var ids = J.L(profil, "Reglages").Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var connus = ids.Where(id => Cat.ParId.ContainsKey(id)).Select(id => Cat.ParId[id]).ToList();
            int inconnus = ids.Count - connus.Count;
            var horsPC = connus.Where(t => !Materiel.Visible(t)).ToList();
            var utiles = connus.Where(t => Materiel.Visible(t)).ToList();
            var dejaFaits = utiles.Where(t => Etat.Contient(t.Id) && !t.Irreversible).ToList();
            var dejaEnPlace = utiles.Where(t => !Etat.Contient(t.Id) && (Statuts.De(t.Id) == "Déjà en place" || Statuts.De(t.Id) == "Absente" || Statuts.De(t.Id) == "Absent")).ToList();
            var aFaire = utiles.Except(dejaFaits).Except(dejaEnPlace).ToList();
            int risques = aFaire.Count(t => t.Niveau != "S");
            int logiciels = J.L(profil, "Logiciels").Count;
            int menu = J.A(profil, "MenuClicDroit").Count;

            // Profil donné avec -Auto : pas de question, le compte rendu vient après (ProfilAuto).
            if (Auto && ProfilAuto.SansApercu)
            {
                ProfilAuto.DejaEnPlace = dejaFaits.Count + dejaEnPlace.Count; ProfilAuto.HorsPC = horsPC.Count + inconnus;
                Accepte = aFaire.Count > 0;
                return Accepte || logiciels > 0 || menu > 0;
            }

            var c = new ContenuBoite();
            c.Glyphe = "E8E5"; c.Couleur = Coul.Texte;
            string date = J.S(profil, "Date"), nom = J.S(profil, "Profil");
            c.Titre = aFaire.Count == 0 ? "Ce profil ne change rien sur ce PC" : "Ce profil va changer " + U.Pluriel(aFaire.Count, "chose", "choses") + " sur ce PC";
            c.Intro = "Profil" + (nom.Length > 0 ? " « " + nom + " »" : "") + (date.Length > 0 ? " enregistré le " + date : "") + "." +
                      (aFaire.Count > 0 ? " Un point de restauration est créé avant." : "");
            if (aFaire.Count > 0)
                c.Blocs.Add(new[] { "À faire", string.Join(" · ", aFaire.GroupBy(t => string.IsNullOrEmpty(t.Theme) ? "Services" : t.Theme).OrderByDescending(g => g.Count()).Select(g => g.Key + " " + g.Count()).ToArray()) });
            if (dejaFaits.Count + dejaEnPlace.Count > 0)
                c.Blocs.Add(new[] { "Déjà en place", U.Pluriel(dejaFaits.Count + dejaEnPlace.Count, "réglage est", "réglages sont") + " déjà comme le profil le veut : rien à refaire." });
            if (horsPC.Count > 0)
                c.Blocs.Add(new[] { "Pas pour ce PC", U.Pluriel(horsPC.Count, "réglage ne concerne", "réglages ne concernent") + " pas ce PC (matériel ou logiciel absent, ou déconseillé sur ce matériel) : " + (horsPC.Count > 1 ? "ignorés." : "ignoré.") });
            if (inconnus > 0)
                c.Blocs.Add(new[] { "Inconnus", U.Pluriel(inconnus, "réglage n'existe", "réglages n'existent") + " pas dans cette version de Tweakium : " + (inconnus > 1 ? "ignorés." : "ignoré.") });
            if (risques > 0)
                c.Blocs.Add(new[] { "À confirmer", U.Pluriel(risques, "est orange ou rouge", "sont orange ou rouges") + " : je te demanderai pour " + (risques > 1 ? "chacun." : "lui.") });
            if (logiciels > 0 || menu > 0)
                c.Blocs.Add(new[] { "Ensuite", (logiciels > 0 ? U.Pluriel(logiciels, "logiciel à installer", "logiciels à installer") : "") + (logiciels > 0 && menu > 0 ? " et " : "") + (menu > 0 ? U.Pluriel(menu, "entrée du clic droit à masquer", "entrées du clic droit à masquer") : "") + " : je te le proposerai." });
            if (aFaire.Count > 0)
            {
                var sp = new StackPanel();
                foreach (var g in aFaire.GroupBy(t => string.IsNullOrEmpty(t.Theme) ? "Services" : t.Theme).OrderBy(g => g.Key))
                {
                    sp.Children.Add(U.Gras(g.Key, Coul.Texte, Police.Petit));
                    foreach (var t in g.OrderBy(x => x.Nom))
                        sp.Children.Add(U.Texte("•  " + t.Nom + (t.Protection != null ? "  (affaiblit la sécurité)" : t.Niveau == "A" ? "  (prudence)" : t.Niveau == "C" ? "  (risqué)" : ""), t.Niveau == "S" ? Coul.Sous : Coul.Niveau(t.Niveau), Police.Petit, new Thickness(0, 1, 0, 1)));
                    sp.Children.Add(new Border { Height = 6 });
                }
                var sv = new ScrollViewer();
                sv.MaxHeight = 220;
                sv.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
                sv.Content = sp;
                sv.Visibility = Visibility.Collapsed;
                var conteneur = new StackPanel();
                Button voir = null;
                voir = U.Bouton("Voir la liste", delegate { bool v = sv.Visibility != Visibility.Visible; sv.Visibility = v ? Visibility.Visible : Visibility.Collapsed; voir.Content = L.T(v ? "Cacher la liste" : "Voir la liste"); }, "BoutonLien", null);
                voir.HorizontalAlignment = HorizontalAlignment.Left;
                conteneur.Children.Add(voir);
                conteneur.Children.Add(sv);
                c.Extra = conteneur;
                c.Choix.Add(new Choix("Annuler", MessageBoxResult.Cancel));
                c.Choix.Add(new Choix((Auto ? "Appliquer " : "Cocher ") + (aFaire.Count > 1 ? "ces " + aFaire.Count + " réglages" : "ce réglage"), MessageBoxResult.OK) { Principal = true, Glyphe = "E73E" });
            }
            else c.Choix.Add(new Choix("OK", MessageBoxResult.OK) { Principal = true });
            c.SiFerme = MessageBoxResult.Cancel;
            c.Largeur = 620;
            if (CapturesPages.Dossier != null) { CapturesPages.BoiteOuverte = Boite.Construire(c, null); CapturesPages.BoiteOuverte.Show(); return false; }
            Accepte = Boite.Montrer(c) == MessageBoxResult.OK && aFaire.Count > 0;
            // Profil qui ne change aucun réglage : on continue quand même (logiciels, clic droit).
            return Accepte || (aFaire.Count == 0 && (logiciels > 0 || menu > 0));
        }
    }

    // ----- Profil appliqué au lancement (-Profil) : par exemple à la première ouverture de session d'un Windows tout neuf -----
    public static class ProfilAuto
    {
        public static string Fichier;
        public static bool SansApercu;               // -Auto : ce qui est sans risque est appliqué sans attendre de clic
        public static int DejaEnPlace, HorsPC;       // pour le compte rendu

        public static void Lancer(FenetrePrincipale f)
        {
            CleReglee.CopierSurBureau();   // lancé depuis la clé « déjà réglée » : une copie sur le Bureau
            CleReglee.RemettreSauvegarde();   // et la sauvegarde venue dans l'ISO, remise une fois
            if (!File.Exists(Fichier))
            {
                // Clé « déjà réglée » sans profil (rien n'était coché) : Tweakium s'ouvre simplement.
                if (!Fichier.StartsWith(CleReglee.SurLeNouveauPc, StringComparison.OrdinalIgnoreCase)) Journal.Ecrire("Profil introuvable : " + Fichier, "Erreur");
                return;
            }
            try { if (File.Exists(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(Fichier)), "sans-apercu.txt"))) SansApercu = true; } catch { }
            // On attend la lecture du matériel et de l'état du PC (sinon des réglages « pas pour ce PC » seraient cochés).
            var debut = DateTime.Now;
            var m = new DispatcherTimer();
            m.Interval = TimeSpan.FromMilliseconds(500);
            m.Tick += delegate
            {
                bool pret = Materiel.Pret && Moteur.Pret && !Statuts.Calcul && Statuts.ParId.Count > 0;
                if (!pret && (DateTime.Now - debut).TotalSeconds < 45) return;
                m.Stop();
                Appliquer();
            };
            m.Start();
        }

        static void Appliquer()
        {
            Journal.Ecrire("Profil donné au lancement : " + Fichier, "Info");
            ApercuProfil.Auto = true;
            try { Profils.Importer(Fichier); } finally { ApercuProfil.Auto = false; }
            if (!ApercuProfil.Accepte || Selection.Cochees("*").Count == 0) return;
            // -Auto : les réglages orange et rouges ne sont jamais faits sans toi ; ils restent cochés pour plus tard.
            var enAttente = new List<Reglage>();
            if (SansApercu)
            {
                enAttente = Selection.Cochees("*").Where(t => t.Niveau != "S" && !Etat.Contient(t.Id)).ToList();
                foreach (var t in enAttente) Selection.Cocher(t.Id, false);
            }
            int lances = Selection.Cochees("*").Count(t => !Etat.Contient(t.Id) || t.Irreversible);
            Operations.SansQuestion = true;
            try { if (lances > 0) Operations.Appliquer("*"); } finally { Operations.SansQuestion = false; }
            if (SansApercu)
            {
                foreach (var t in enAttente) Selection.Cocher(t.Id, true);
                Selection.Signaler();
                if (FenetrePrincipale.Instance != null) FenetrePrincipale.Instance.ToutActualiser();
                CompteRendu(lances, enAttente.Count);
            }
            var logiciels = Selection.Logiciels.ToArray();
            if (logiciels.Length > 0 && U.Oui("Le profil contient aussi " + U.Pluriel(logiciels.Length, "logiciel", "logiciels") + ". Les installer maintenant (winget, sans fenêtre) ?"))
            {
                // Ceux publiés sur GitHub (hors winget) sont installés par Tweakium lui-même (LogicielsGitHub.cs).
                var winget = logiciels.Where(x => !LogicielsGitHub.Est(x)).ToArray();
                var github = logiciels.Where(LogicielsGitHub.Est).ToList();
                if (winget.Length > 0) Moteur.Appeler("Start-MoteurWinget", Moteur.P("Ids", winget, "Verbe", "install"));
                if (github.Count > 0) LogicielsGitHub.Lancer(github, true);
            }
        }

        static void CompteRendu(int lances, int enAttente)
        {
            var c = new ContenuBoite();
            c.Glyphe = "E73E"; c.Couleur = Coul.Vert;
            c.Titre = lances > 0 ? "Ton profil est en train d'être remis" : "Ton profil est déjà en place";
            c.Intro = lances > 0 ? U.Pluriel(lances, "réglage est appliqué", "réglages sont appliqués") + " maintenant, après un point de restauration. L'avancement s'affiche dans le journal en bas." : "Rien à refaire sur ce PC.";
            if (DejaEnPlace > 0) c.Blocs.Add(new[] { "Déjà en place", U.Pluriel(DejaEnPlace, "réglage était", "réglages étaient") + " déjà comme le profil le veut." });
            if (enAttente > 0) c.Blocs.Add(new[] { "À confirmer", U.Pluriel(enAttente, "réglage orange ou rouge reste coché", "réglages orange ou rouges restent cochés") + " : Tweakium ne les fait jamais sans toi. Lis-les, puis clique « Appliquer » si tu les veux." });
            if (HorsPC > 0) c.Blocs.Add(new[] { "Ignorés", U.Pluriel(HorsPC, "réglage ne concerne", "réglages ne concernent") + " pas ce PC ou cette version de Tweakium." });
            c.Choix.Add(new Choix("OK", MessageBoxResult.OK) { Principal = true });
            c.SiFerme = MessageBoxResult.OK;
            c.Largeur = 560;
            Boite.Montrer(c);
        }
    }

    // ----- Images de quelques pages (contrôle visuel des ajouts), sans toucher au plan des captures du README -----
    public static class CapturesPages
    {
        public static string Dossier, Liste;
        public static FenetreTweakium BoiteOuverte;

        public static void Lancer(FenetrePrincipale f)
        {
            try { Directory.CreateDirectory(Dossier); } catch { return; }
            var etapes = (Liste ?? "").Split(';').Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
            var w = f.Fenetre;
            w.WindowState = WindowState.Normal;
            w.Width = 1440; w.Height = 900;
            int i = -1;
            var minuteur = new DispatcherTimer(DispatcherPriority.ApplicationIdle);
            Action suivante = null;
            suivante = delegate
            {
                i++;
                if (i >= etapes.Count)
                {
                    try { File.WriteAllText(Path.Combine(Dossier, "fini.txt"), DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss")); } catch { }
                    U.Plus_tard(delegate { w.Close(); });
                    return;
                }
                // « Page », « Page:bas » (défilée en bas), « Page:boite-profil:fichier.json » (aperçu d'un profil), « Page:theme:Blanc ».
                var p = etapes[i].Split(new[] { ':' }, 3);
                if (p.Length >= 3 && p[1] == "theme") f.ChoisirTheme(p[2]);
                f.Montrer(p[0]);
                var page = f.PageDe(p[0]);
                if (page != null && page.Defile != null) { if (p.Length >= 2 && p[1] == "bas") page.Defile.ScrollToEnd(); else page.Defile.ScrollToHome(); }
                if (p.Length >= 3 && p[1] == "boite-profil")
                {
                    try { ApercuProfil.Confirmer(J.Lire(J.LireFichier(p[2]))); } catch (Exception e) { Programme.Trace("Capture aperçu : " + e.Message); }
                }
                minuteur.Interval = TimeSpan.FromMilliseconds(p[0] == "Diagnostic" ? 9000 : 2500);
                minuteur.Tag = etapes[i].Replace(':', '-').Replace('\\', '-').Replace('/', '-').Replace('.', '-');
                minuteur.Start();
            };
            minuteur.Tick += delegate
            {
                minuteur.Stop();
                try { Enregistrer(w, Path.Combine(Dossier, ((string)minuteur.Tag).ToLowerInvariant() + ".png")); }
                catch (Exception e) { Programme.Trace("Capture : " + e.Message); }
                if (BoiteOuverte != null) { try { BoiteOuverte.Close(); } catch { } BoiteOuverte = null; }
                suivante();
            };
            U.Plus_tard(delegate { suivante(); });
        }

        static void Enregistrer(Window w, string fichier)
        {
            var racine = w.Content as FrameworkElement;
            if (racine == null) return;
            double l = racine.ActualWidth, h = racine.ActualHeight;
            var rtb = new RenderTargetBitmap((int)Math.Ceiling(l), (int)Math.Ceiling(h), 96, 96, PixelFormats.Pbgra32);
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                dc.DrawRectangle(w.Background, null, new Rect(0, 0, l, h));
                var vb = new VisualBrush(racine) { Stretch = Stretch.Fill, ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, l, h) };
                dc.DrawRectangle(vb, null, new Rect(0, 0, l, h));
                var b = BoiteOuverte != null ? BoiteOuverte.Racine : null;
                if (b != null && b.ActualWidth > 0)
                {
                    var vd = new VisualBrush(b) { Stretch = Stretch.Fill };
                    dc.DrawRectangle(vd, null, new Rect(Math.Round((l - b.ActualWidth) / 2), Math.Round(Math.Max(0, (h - b.ActualHeight) / 2)), b.ActualWidth, b.ActualHeight));
                }
            }
            rtb.Render(dv);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            using (var s = File.Create(fichier)) enc.Save(s);
        }
    }
}
