// Tweakium : page Diagnostic. Pourquoi le PC gèle ou plante (journaux de Windows des 30 derniers jours, écrans bleus,
// erreurs matérielles, pilote graphique, disques), santé des disques, températures des cartes graphiques, test de la
// mémoire, et ce qui freine le matériel. Tout est lu, rien n'est modifié. Un rapport se copie en un clic (forum, aide).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace Tweakium
{
    public class PageDiagnostic : Page
    {
        // Un événement retenu : quand, de quel genre (pour le verdict), et l'explication en clair.
        class Fait { public DateTime Date; public string Genre, Texte; }
        class Disque { public string Nom = "", Type = "", Sante = ""; public double Go, Temp, TempMax, Usure, Heures, ErrLecture, ErrEcriture; }

        StackPanel zoneConseils, zoneVerdict, zoneFaits, zoneDisques, zoneTemp, zoneMemoire;
        // Résumé en haut de page : une grande tuile par sujet, un clic descend jusqu'à sa carte.
        Cartes.Chiffre tuileGels, tuileDisques, tuileTemp, tuileMemoire;
        // Sites officiels d'outils de test : ici plutôt que dans la page Outils (tout ce qui mesure et teste est dans « Diagnostic »).
        public static readonly string[] SitesDeTest = { "OCCT", "CPU-Z", "GPU-Z", "FurMark", "TestUFO", "Test de bufferbloat" };
        Button relire;
        readonly StringBuilder rapport = new StringBuilder();
        string rConseils = "", rGels = "", rDisques = "", rTemp = "", rMemoire = "";
        bool enCours;

        public PageDiagnostic()
        {
            Cle = "Diagnostic"; Titre = "Diagnostic"; Glyphe = "E95E";
            SousTitre = "Pourquoi ton PC gèle ou plante, la santé de tes disques, et ce qui freine ton matériel. Tweakium lit seulement : rien n'est modifié.";
        }

        // Même présentation que Réinstallation : un bandeau de la couleur de la page, un résumé en grandes tuiles,
        // puis une carte de couleur par sujet (une phrase, le détail derrière « Détails »), des tuiles d'état teintées.
        protected override void Remplir()
        {
            StackPanel corps;
            relire = Cartes.Lien("Relire", Lire, "E72C");
            var bandeau = Cartes.NouveauBandeau(Couleur, null, "Le rapport reprend toute la page, pour demander de l'aide.");
            bandeau.Boutons.Children.Add(relire);
            bandeau.Boutons.Children.Add(Cartes.Plein("Copier le rapport", Copier, "E8C8", Couleur));
            Liste.Children.Add(bandeau.Cadre);

            tuileGels = Cartes.NouveauChiffre("Gels et plantages", "E9D2");
            tuileDisques = Cartes.NouveauChiffre("Disques", "EDA2");
            tuileTemp = Cartes.NouveauChiffre("Carte graphique", "E9CA");
            tuileMemoire = Cartes.NouveauChiffre("Mémoire", "E964");
            Liste.Children.Add(Cartes.Rangee(tuileGels, tuileDisques, tuileTemp, tuileMemoire));

            var cGels = Cartes.Carte("E9D2", Couleur, "Gels, plantages et écrans bleus", "Ce que Windows a noté ces 30 derniers jours, et ce que ça veut dire.",
                "Sources : journal Système (Kernel-Power 41 = arrêt sans extinction propre, y compris quand tu dois appuyer sur le bouton ; BugCheck 1001 = écran bleu ; WHEA-Logger = erreur signalée par le processeur, la mémoire ou le PCI Express ; Display 4101 = pilote graphique relancé ; disk, Ntfs, stornvme, storahci = erreurs de disque), dossiers Minidump et LiveKernelReports, journal Application (programmes plantés ou figés).", out corps);
            Liste.Children.Add(cGels);
            zoneVerdict = new StackPanel(); corps.Children.Add(zoneVerdict);
            zoneFaits = new StackPanel(); corps.Children.Add(zoneFaits);
            Etapes.Boutons(corps,
                U.Bouton("Historique de fiabilité de Windows", delegate { U.Lancer("perfmon.exe", "/rel"); }, null, "E9D2"),
                U.Bouton("Dossier des écrans bleus", delegate { string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Minidump"); if (Directory.Exists(d)) U.Explorer(d); else Journal.Ecrire("Aucun fichier d'écran bleu sur ce PC.", "OK"); }, null, "E8B7"));

            Liste.Children.Add(Cartes.Carte("EC4A", Couleur, "Ce qui freine ton PC", "Ce que Tweakium voit sur ton matériel, du plus utile au moins utile.", null, out corps));
            zoneConseils = new StackPanel(); corps.Children.Add(zoneConseils);

            var cDisques = Cartes.Carte("EDA2", Couleur, "Santé des disques", "Ce que les disques disent d'eux-mêmes (SMART), lu par Windows sans rien installer.", null, out corps);
            Liste.Children.Add(cDisques);
            zoneDisques = new StackPanel(); corps.Children.Add(zoneDisques);

            var cTemp = Cartes.Carte("E9CA", Couleur, "Températures", "C'est en charge qu'elle compte : joue 10 minutes, puis « Relire ».",
                "Lance un jeu une dizaine de minutes, reviens ici et clique sur « Relire » : c'est en charge que la température compte.", out corps);
            Liste.Children.Add(cTemp);
            zoneTemp = new StackPanel(); corps.Children.Add(zoneTemp);

            var cMem = Cartes.Carte("E964", Couleur, "Tester la mémoire", "Première cause des gels sans écran bleu.",
                "Une barrette de mémoire défaillante ou un profil XMP / EXPO trop poussé est la cause la plus fréquente des gels sans écran bleu.", out corps);
            Liste.Children.Add(cMem);
            zoneMemoire = new StackPanel(); corps.Children.Add(zoneMemoire);
            Etapes.Boutons(corps,
                U.Bouton("Test de Windows au prochain redémarrage", delegate { U.Lancer(Path.Combine(Environment.SystemDirectory, "mdsched.exe"), null); }, null, "E777"),
                U.Bouton("OCCT (test plus poussé, site officiel)", delegate { U.Lien("https://www.ocbase.com/download"); }, null, "E774"));

            Cartes.VersCarte(tuileGels, cGels);
            Cartes.VersCarte(tuileDisques, cDisques);
            Cartes.VersCarte(tuileTemp, cTemp);
            Cartes.VersCarte(tuileMemoire, cMem);

            // Outils de test : liens vers les sites officiels (rien n'est téléchargé par Tweakium), en petites tuiles.
            var tests = Cat.Outils.Where(o => Array.IndexOf(SitesDeTest, o.Nom) >= 0).ToList();
            if (tests.Count > 0)
            {
                Liste.Children.Add(Cartes.Carte("E9D9", Couleur, "Outils de test", "Pour aller plus loin : chaque bouton ouvre le site officiel de l'outil.", null, out corps));
                var grille = new System.Windows.Controls.Primitives.UniformGrid();
                grille.Columns = 3;
                grille.Margin = new Thickness(0, 4, -8, 0);
                grille.SizeChanged += delegate { int n = Math.Max(1, Math.Min(3, (int)Math.Floor((grille.ActualWidth + 8) / 280))); if (grille.Columns != n) grille.Columns = n; };
                foreach (var o in tests)
                {
                    string url = o.Url;
                    grille.Children.Add(TuileOutil(string.IsNullOrEmpty(o.Glyphe) ? "E774" : o.Glyphe, o.Nom, o.Info, delegate { U.Lien(url); }));
                }
                corps.Children.Add(grille);
            }
            Lire();
        }

        // Petite tuile d'un outil de test : icône, nom, une ligne, et toute la tuile ouvre le site.
        static Border TuileOutil(string glyphe, string nom, string info, Action clic)
        {
            var b = new Border();
            b.CornerRadius = new CornerRadius(12);
            b.BorderThickness = new Thickness(1);
            b.BorderBrush = Coul.P(Coul.Bord);
            b.Background = Coul.P(Coul.Surface);
            b.Padding = new Thickness(12, 10, 12, 10);
            b.Margin = new Thickness(0, 0, 8, 8);
            b.Cursor = System.Windows.Input.Cursors.Hand;
            var g = U.Grille("Auto", "*", "Auto");
            var ic = U.Icone(glyphe, Coul.Sous, 30, 8, 15);
            ic.Margin = new Thickness(0, 0, 12, 0);
            var sp = new StackPanel();
            sp.VerticalAlignment = VerticalAlignment.Center;
            var t = U.Gras(nom, Coul.Texte, Police.Nom);
            t.TextWrapping = TextWrapping.NoWrap;
            sp.Children.Add(t);
            if (!string.IsNullOrEmpty(info))
            {
                var d = U.Texte(info, Coul.Sous, Police.Petit);
                d.TextWrapping = TextWrapping.NoWrap;
                d.TextTrimming = TextTrimming.CharacterEllipsis;
                d.ToolTip = L.T(info);
                sp.Children.Add(d);
            }
            var fl = U.Glyphe("E8A7", 13, Coul.Discret);
            fl.Margin = new Thickness(10, 0, 0, 0);
            U.Cellule(g, ic, 0); U.Cellule(g, sp, 1); U.Cellule(g, fl, 2);
            b.Child = g;
            b.MouseEnter += delegate { b.Background = Coul.P(Coul.Survol); };
            b.MouseLeave += delegate { b.Background = Coul.P(Coul.Surface); };
            b.MouseLeftButtonUp += delegate { U.Proteger(clic); };
            System.Windows.Automation.AutomationProperties.SetName(b, L.T("Ouvrir le site") + " : " + nom);
            return b;
        }

        static TextBlock Attente() { return U.Texte("Lecture en cours…", Coul.Discret, Police.Corps); }

        void Lire()
        {
            if (enCours) return;
            enCours = true;
            relire.IsEnabled = false;
            foreach (var z in new[] { zoneConseils, zoneVerdict, zoneDisques, zoneTemp, zoneMemoire }) { z.Children.Clear(); z.Children.Add(Attente()); }
            foreach (var t in new[] { tuileGels, tuileDisques, tuileTemp, tuileMemoire }) t.Poser("…", "Lecture en cours…", Coul.Discret);
            zoneFaits.Children.Clear();
            int restants = 4;
            Action fini = delegate { if (--restants == 0) { enCours = false; relire.IsEnabled = true; } };

            List<Conseil> conseils = null; List<EcranPC> ecrans = null; List<Barrette> barrettes = null; string memInfo = "";
            U.Fond(delegate
            {
                try { ecrans = PC.Ecrans(); } catch (Exception e) { ecrans = new List<EcranPC>(); Programme.Trace("Écrans : " + e.Message); }
                try { barrettes = PC.Barrettes(); } catch (Exception e) { barrettes = new List<Barrette>(); Programme.Trace("Barrettes : " + e.Message); }
                try { conseils = Conseils.Calculer(ecrans, barrettes); } catch (Exception e) { conseils = new List<Conseil>(); Programme.Trace("Conseils : " + e); }
                memInfo = DerniersTestsMemoire();
            }, delegate
            {
                MontrerConseils(conseils, ecrans, barrettes);
                MontrerMemoire(barrettes, memInfo);
                fini();
            });

            List<Fait> faits = null;
            U.Fond(delegate { faits = LireJournaux(); }, delegate { MontrerFaits(faits); fini(); });

            List<Disque> disques = null; string erreurDisques = null;
            U.Fond(delegate { try { disques = LireDisques(); } catch (Exception e) { erreurDisques = e.Message; } }, delegate { MontrerDisques(disques, erreurDisques); fini(); });

            List<TemperatureGpu> temps = null;
            U.Fond(delegate { try { temps = PC.TemperaturesGpu(); } catch { temps = new List<TemperatureGpu>(); } }, delegate { MontrerTemp(temps); fini(); });
        }

        // ----- Ce qui freine le PC -----
        void MontrerConseils(List<Conseil> conseils, List<EcranPC> ecrans, List<Barrette> barrettes)
        {
            zoneConseils.Children.Clear();
            var r = new StringBuilder();
            string mat = Materiel.Processeur + (Materiel.Memoire.Length > 0 ? " · " + Materiel.Memoire : "") + (Materiel.CartesGraphiques.Count > 0 ? " · " + string.Join(", ", Materiel.CartesGraphiques.ToArray()) : "");
            if (barrettes.Count > 0)
            {
                var b0 = barrettes[0];
                int v = barrettes.Max(b => b.VitesseReglee > 0 ? b.VitesseReglee : b.Vitesse);
                mat += " · " + L.T(U.Pluriel(barrettes.Count, "barrette", "barrettes")) + (PC.NomType(b0.Type).Length > 0 ? " " + PC.NomType(b0.Type) : "") + (v > 0 ? ", " + v + " MHz" : "");
            }
            foreach (var e in ecrans) mat += " · " + e.Nom + " " + e.Largeur + "×" + e.Hauteur + ", " + e.Hz + " Hz";
            var note = Etapes.Note(mat.Trim(' ', '·'));
            note.Margin = new Thickness(0, 0, 0, 10);
            zoneConseils.Children.Add(note);
            r.AppendLine(L.T("Matériel : " + mat.Trim(' ', '·')));
            if (conseils.Count == 0)
            {
                zoneConseils.Children.Add(Ligne(Coul.Vert, "E73E", "Rien de particulier", "Tweakium ne voit rien sur ton matériel qui le freine.", null, null));
                r.AppendLine(L.T("Conseils : rien de particulier."));
            }
            foreach (var c in conseils)
            {
                if (c.Corriger != null) zoneConseils.Children.Add(LigneACorriger(c));
                else zoneConseils.Children.Add(Ligne(c.Couleur, c.Glyphe, c.Titre, c.Texte, c.TexteBouton, c.Clic));
                r.AppendLine(L.T("- " + c.Titre + " : " + c.Texte));
            }
            rConseils = r.ToString();
        }

        // Une ligne de résultat : tuile teintée de la couleur de l'état (vert, orange, rouge, ou grise pour une info).
        static Border Ligne(string couleur, string glyphe, string titre, string texte, string bouton, Action clic)
        {
            return Cartes.NouvelEtat(couleur, glyphe ?? "E946", titre, texte, null, bouton, clic).Cadre;
        }

        // Un conseil que le bouton règle lui-même : le travail se fait en fond, puis la ligne passe au vert (ou le bouton revient).
        static Border LigneACorriger(Conseil c)
        {
            Cartes.Etat e = null;
            e = Cartes.NouvelEtat(c.Couleur, c.Glyphe ?? "E946", c.Titre, c.Texte, null, c.TexteBouton, delegate
            {
                e.Action.IsEnabled = false;
                bool ok = false;
                U.Fond(delegate { try { ok = c.Corriger(); } catch (Exception x) { Journal.Ecrire(c.Titre + " : " + x.Message, "Erreur"); } }, delegate
                {
                    if (!ok) { e.Action.IsEnabled = true; return; }
                    e.Poser(Coul.Vert, "E73E", c.TitreFait, c.TexteFait);
                    e.Action.Visibility = Visibility.Collapsed;
                });
            });
            return e.Cadre;
        }

        // ----- Journaux de Windows -----
        const string Depuis30Jours = "TimeCreated[timediff(@SystemTime) <= 2592000000]";

        static IEnumerable<EventRecord> Evenements(string journal, string filtre, int max)
        {
            var l = new List<EventRecord>();
            try
            {
                var q = new EventLogQuery(journal, PathType.LogName, "*[System[(" + filtre + ") and " + Depuis30Jours + "]]");
                q.ReverseDirection = true;
                using (var r = new EventLogReader(q))
                {
                    EventRecord ev;
                    while (l.Count < max && (ev = r.ReadEvent()) != null) l.Add(ev);
                }
            }
            catch (Exception e) { Programme.Trace("Journal " + journal + " : " + e.Message); }
            return l;
        }

        static string Prop(EventRecord ev, int i)
        {
            try { return ev.Properties.Count > i && ev.Properties[i].Value != null ? Convert.ToString(ev.Properties[i].Value, CultureInfo.InvariantCulture) : ""; } catch { return ""; }
        }

        // Codes d'écran bleu les plus courants : nom et piste en clair.
        static readonly Dictionary<int, string[]> CodesEcranBleu = new Dictionary<int, string[]>
        {
            { 0x124, new[] { "WHEA_UNCORRECTABLE_ERROR", "matériel : processeur, mémoire, overclock ou undervolt instable" } },
            { 0x9C, new[] { "MACHINE_CHECK_EXCEPTION", "matériel : processeur ou carte mère" } },
            { 0x101, new[] { "CLOCK_WATCHDOG_TIMEOUT", "processeur instable (overclock, undervolt, tension)" } },
            { 0x1A, new[] { "MEMORY_MANAGEMENT", "mémoire vive (barrette ou XMP / EXPO)" } },
            { 0x50, new[] { "PAGE_FAULT_IN_NONPAGED_AREA", "mémoire vive ou pilote" } },
            { 0x19, new[] { "BAD_POOL_HEADER", "pilote ou mémoire vive" } },
            { 0x139, new[] { "KERNEL_SECURITY_CHECK_FAILURE", "pilote ou mémoire vive" } },
            { 0xA, new[] { "IRQL_NOT_LESS_OR_EQUAL", "pilote ou mémoire vive" } },
            { 0xD1, new[] { "DRIVER_IRQL_NOT_LESS_OR_EQUAL", "un pilote (réseau, son, carte graphique…)" } },
            { 0x3B, new[] { "SYSTEM_SERVICE_EXCEPTION", "un pilote ou un antivirus" } },
            { 0x7E, new[] { "SYSTEM_THREAD_EXCEPTION_NOT_HANDLED", "un pilote" } },
            { 0x1E, new[] { "KMODE_EXCEPTION_NOT_HANDLED", "un pilote" } },
            { 0xC2, new[] { "BAD_POOL_CALLER", "un pilote" } },
            { 0x9F, new[] { "DRIVER_POWER_STATE_FAILURE", "un pilote, souvent à la sortie de veille" } },
            { 0x133, new[] { "DPC_WATCHDOG_VIOLATION", "un pilote ou le micrologiciel d'un SSD" } },
            { 0x116, new[] { "VIDEO_TDR_FAILURE", "carte graphique ou son pilote" } },
            { 0x117, new[] { "VIDEO_TDR_TIMEOUT_DETECTED", "carte graphique ou son pilote" } },
            { 0xEA, new[] { "THREAD_STUCK_IN_DEVICE_DRIVER", "carte graphique ou son pilote" } },
            { 0x7A, new[] { "KERNEL_DATA_INPAGE_ERROR", "disque ou câble de disque" } },
            { 0xF4, new[] { "CRITICAL_OBJECT_TERMINATION", "disque ou câble de disque" } },
            { 0x24, new[] { "NTFS_FILE_SYSTEM", "disque ou système de fichiers" } },
            { 0xEF, new[] { "CRITICAL_PROCESS_DIED", "fichiers de Windows abîmés, disque ou pilote" } },
        };

        static List<Fait> LireJournaux()
        {
            var faits = new List<Fait>();
            // Arrêts brutaux sans écran bleu (gel complet, bouton d'alimentation, coupure de courant).
            foreach (var ev in Evenements("System", "Provider[@Name='Microsoft-Windows-Kernel-Power'] and EventID=41", 200))
            {
                int code; int.TryParse(Prop(ev, 0), out code);
                if (code != 0) continue;   // écran bleu : compté plus bas avec son code
                faits.Add(new Fait { Date = ev.TimeCreated ?? DateTime.MinValue, Genre = "Arret", Texte = "Arrêt brutal sans écran bleu (gel complet, bouton d'alimentation maintenu ou coupure de courant)." });
            }
            // Écrans bleus.
            foreach (var ev in Evenements("System", "Provider[@Name='Microsoft-Windows-WER-SystemErrorReporting'] and EventID=1001", 100))
            {
                string brut = Prop(ev, 0);
                var m = Regex.Match(brut, "0x([0-9a-fA-F]{8})");
                int code = 0;
                if (m.Success) int.TryParse(m.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code);
                string[] info;
                string texte = CodesEcranBleu.TryGetValue(code, out info)
                    ? "Écran bleu " + info[0] + " (0x" + code.ToString("X") + ") : piste " + info[1] + "."
                    : "Écran bleu" + (code != 0 ? " (code 0x" + code.ToString("X") + ")" : "") + ".";
                faits.Add(new Fait { Date = ev.TimeCreated ?? DateTime.MinValue, Genre = info != null && Regex.IsMatch(info[1], "^matériel|processeur|mémoire") ? "Materiel" : (info != null && info[1].Contains("graphique") ? "Gpu" : (info != null && info[1].Contains("disque") ? "Disque" : "Pilote")), Texte = texte });
            }
            // Erreurs matérielles signalées par le processeur, la mémoire ou le PCI Express.
            foreach (var ev in Evenements("System", "Provider[@Name='Microsoft-Windows-WHEA-Logger']", 200))
            {
                int id = ev.Id;
                string texte; string genre = "Materiel";
                if (id == 17) { texte = "Erreur PCI Express corrigée (souvent sans gravité ; nombreuses, elles peuvent venir d'une carte ou d'un SSD mal reconnu)."; genre = "Pcie"; }
                else if (id == 19 || id == 47) texte = "Erreur corrigée du processeur ou de la mémoire : signe d'instabilité (overclock, undervolt, XMP / EXPO trop poussé).";
                else if (id == 18 || id == 1 || id == 20 || id == 46) texte = "Erreur matérielle grave (processeur, mémoire ou carte mère) : elle a provoqué l'arrêt.";
                else texte = "Erreur matérielle signalée (WHEA " + id + ").";
                faits.Add(new Fait { Date = ev.TimeCreated ?? DateTime.MinValue, Genre = genre, Texte = texte });
            }
            // Pilote graphique relancé ou en erreur.
            foreach (var ev in Evenements("System", "(Provider[@Name='Display'] and EventID=4101) or (Provider[@Name='nvlddmkm'] and (Level=1 or Level=2)) or (Provider[@Name='amdkmdag'] and (Level=1 or Level=2))", 200))
                faits.Add(new Fait { Date = ev.TimeCreated ?? DateTime.MinValue, Genre = "Gpu", Texte = ev.Id == 4101 ? "Le pilote graphique a cessé de répondre, puis Windows l'a relancé (écran noir quelques secondes)." : "Erreur du pilote de la carte graphique (" + ev.ProviderName + " " + ev.Id + ")." });
            // Disques.
            foreach (var ev in Evenements("System", "(Provider[@Name='disk'] or Provider[@Name='Ntfs'] or Provider[@Name='stornvme'] or Provider[@Name='storahci'] or Provider[@Name='iaStorAC'] or Provider[@Name='iaStorA'] or Provider[@Name='iaStorAVC']) and (Level=1 or Level=2 or Level=3)", 200))
            {
                string t = ev.Id == 7 ? "Secteur défectueux sur un disque." : ev.Id == 153 ? "Un disque a mis trop de temps à répondre (lecture ou écriture répétée)." : ev.Id == 129 ? "Un disque ne répondait plus : Windows a dû le réinitialiser (gel de quelques secondes)." : ev.Id == 51 ? "Erreur de lecture sur un disque pendant l'utilisation de la mémoire virtuelle." : ev.Id == 157 ? "Un disque a été débranché ou a disparu brusquement." : (ev.ProviderName == "Ntfs" ? "Erreur du système de fichiers (NTFS)." : "Erreur de disque (" + ev.ProviderName + " " + ev.Id + ").");
                faits.Add(new Fait { Date = ev.TimeCreated ?? DateTime.MinValue, Genre = "Disque", Texte = t });
            }
            // Fichiers laissés par Windows : écrans bleus (Minidump) et pilotes relancés (LiveKernelReports).
            string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            try
            {
                string lk = Path.Combine(win, "LiveKernelReports");
                if (Directory.Exists(lk))
                    foreach (string f in Directory.GetFiles(lk, "*.dmp", SearchOption.AllDirectories))
                    {
                        var d = File.GetLastWriteTime(f);
                        if (d < DateTime.Now.AddDays(-30)) continue;
                        string dossier = Path.GetFileName(Path.GetDirectoryName(f)) ?? "";
                        bool gpu = dossier.Equals("WATCHDOG", StringComparison.OrdinalIgnoreCase) || Path.GetFileName(f).StartsWith("WATCHDOG", StringComparison.OrdinalIgnoreCase);
                        faits.Add(new Fait { Date = d, Genre = gpu ? "Gpu" : "Pilote", Texte = gpu ? "Windows a relancé le pilote graphique bloqué (rapport « LiveKernelEvent »)." : "Un pilote s'est bloqué et Windows l'a relancé (" + dossier + ")." });
                    }
            }
            catch { }
            // Programmes plantés ou figés (pour info : souvent le jeu lui-même).
            var plantes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var ev in Evenements("Application", "(Provider[@Name='Application Error'] and EventID=1000) or (Provider[@Name='Application Hang'] and EventID=1002)", 300))
            {
                string app = Prop(ev, 0);
                if (app.Length == 0) continue;
                int n; plantes.TryGetValue(app, out n); plantes[app] = n + 1;
            }
            foreach (var kv in plantes.OrderByDescending(x => x.Value).Take(5))
                faits.Add(new Fait { Date = DateTime.MinValue, Genre = "Appli", Texte = kv.Key + " a planté ou ne répondait plus " + U.Pluriel(kv.Value, "fois", "fois") + "." });
            return faits;
        }

        void MontrerFaits(List<Fait> faits)
        {
            zoneVerdict.Children.Clear();
            zoneFaits.Children.Clear();
            var r = new StringBuilder();
            Func<string, int> n = g => faits.Count(f => f.Genre == g);
            int arrets = n("Arret"), materiel = n("Materiel"), gpu = n("Gpu"), disque = n("Disque"), pilote = n("Pilote"), pcie = n("Pcie");
            var pistes = new List<string[]>();   // { couleur, titre, phrase courte, que faire }
            if (materiel > 0) pistes.Add(new[] { Coul.Rouge, "Ton matériel signale des erreurs (" + materiel + ")", "Le processeur ou la mémoire n'est pas stable.", "Le processeur ou la mémoire n'est pas stable. Dans l'ordre : retire un overclock ou un undervolt, désactive l'XMP / EXPO dans le BIOS une semaine, puis teste la mémoire (plus bas). Si les erreurs continuent tout d'origine, le matériel est en cause." });
            if (arrets > 0) pistes.Add(new[] { arrets >= 3 ? Coul.Rouge : Coul.Orange, U.Pluriel(arrets, "arrêt brutal", "arrêts brutaux") + " sans écran bleu", materiel == 0 ? "Le PC s'est figé ou éteint d'un coup. Si c'était toi (bouton, courant), ignore-le." : "Le PC s'est figé ou éteint d'un coup.", "Le PC s'est figé ou éteint sans laisser d'écran bleu. Causes les plus fréquentes : mémoire instable (XMP / EXPO), alimentation faible ou défaillante, surchauffe, puis pilote. Commence par le test de la mémoire et les températures." + (materiel == 0 ? " Si tu as simplement coupé le courant ou maintenu le bouton toi-même, ignore ces lignes." : "") });
            if (gpu > 0) pistes.Add(new[] { Coul.Orange, "Le pilote graphique a planté (" + gpu + ")", "Écran noir quelques secondes, ou jeu fermé d'un coup.", "Réinstalle le pilote proprement (DDU en mode sans échec, puis le dernier pilote du fabricant), retire un overclock de la carte, vérifie sa température et ses câbles d'alimentation. Le réglage « Désactiver le MPO » corrige aussi des écrans noirs avec plusieurs écrans." });
            if (disque > 0) pistes.Add(new[] { Coul.Orange, "Erreurs de disque (" + disque + ")", "Un disque a mal répondu : souvent la cause de petits gels.", "Sauvegarde tes données, vérifie la santé des disques plus bas, puis le câble (SATA) ou le micrologiciel du SSD. Des petits gels de quelques secondes viennent souvent de là." });
            if (pilote > 0) pistes.Add(new[] { Coul.Orange, "Un pilote a planté (" + pilote + ")", "Souvent un pilote de carte mère ou un logiciel de surveillance.", "Mets à jour les pilotes de la carte mère (chipset, réseau, son) depuis le site du fabricant, et retire les logiciels de surveillance ou d'éclairage RGB en trop." });
            if (pcie > 20 && materiel == 0) pistes.Add(new[] { Coul.Sous, "Beaucoup d'erreurs PCI Express corrigées (" + pcie + ")", "Sans gravité en général.", "Sans gravité en général. Si tu as aussi des gels : mets à jour le BIOS, ou règle le PCI Express sur « Gen 3 » dans le BIOS pour la carte graphique ou le SSD concerné." });
            if (pistes.Count == 0) pistes.Add(new[] { Coul.Vert, "Rien d'anormal ces 30 derniers jours", "Ni arrêt brutal, ni écran bleu, ni erreur matérielle.", null });
            foreach (var p in pistes)
            {
                zoneVerdict.Children.Add(Cartes.NouvelEtat(p[0], p[0] == Coul.Vert ? "E73E" : "E7BA", p[1], p[2], p[3], null, null).Cadre);
                r.AppendLine("- " + L.T(p[1]) + " : " + L.T(p[3] ?? "Windows n'a noté ni arrêt brutal, ni écran bleu, ni erreur matérielle. Si ton PC a gelé plus anciennement, ce n'est plus visible ici."));
            }
            // Tuile du haut : le nombre d'incidents sérieux.
            int graves = arrets + materiel + gpu + disque + pilote;
            tuileGels.Poser(graves == 0 ? "Rien" : graves.ToString(), graves == 0 ? "ces 30 derniers jours" : (graves > 1 ? "incidents en 30 jours" : "incident en 30 jours"),
                materiel > 0 || arrets >= 3 ? Coul.Rouge : graves > 0 ? Coul.Orange : Coul.Vert);
            var datees = faits.Where(f => f.Date != DateTime.MinValue).OrderByDescending(f => f.Date).ToList();
            var applis = faits.Where(f => f.Genre == "Appli").ToList();
            if (datees.Count + applis.Count > 0)
            {
                var plus = new StackPanel();
                plus.Visibility = Visibility.Collapsed;
                plus.Margin = new Thickness(0, 2, 0, 4);
                var rangs = datees.Take(60).Select(f => new[] { f.Date.ToString("dd/MM HH:mm"), L.T(f.Texte) }).ToList();
                if (rangs.Count > 0) plus.Children.Add(Cartes.Tableau(new[] { "Date", "Ce qui s'est passé" }, rangs, null));
                if (datees.Count > 60) plus.Children.Add(Etapes.Note("… et " + (datees.Count - 60) + " de plus."));
                if (applis.Count > 0)
                {
                    plus.Children.Add(Etapes.Section("Programmes plantés ou figés"));
                    foreach (var a in applis) plus.Children.Add(Etapes.Note(a.Texte));
                }
                int nb = datees.Count + applis.Count;
                Button b = null;
                b = U.Bouton("Voir les événements (" + nb + ")", delegate
                {
                    bool voir = plus.Visibility != Visibility.Visible;
                    plus.Visibility = voir ? Visibility.Visible : Visibility.Collapsed;
                    Repli.Libelle(b, voir ? "Cacher les événements" : "Voir les événements (" + nb + ")", voir ? "E70E" : "E70D");
                }, "BoutonLien", "E70D");
                b.HorizontalAlignment = HorizontalAlignment.Left;
                b.Margin = new Thickness(0, 0, 0, 4);
                zoneFaits.Children.Add(b);
                zoneFaits.Children.Add(plus);
                r.AppendLine(L.T("Détail :"));
                foreach (var f in datees.Take(60)) r.AppendLine(L.T("  " + f.Date.ToString("dd/MM/yyyy HH:mm") + "  " + f.Texte));
                foreach (var a in applis) r.AppendLine(L.T("  " + a.Texte));
            }
            rGels = r.ToString();
        }

        // ----- Disques (Get-PhysicalDisk et Get-StorageReliabilityCounter, sans pilote en plus) -----
        static List<Disque> LireDisques()
        {
            const string code = "$ErrorActionPreference='SilentlyContinue'; @(Get-PhysicalDisk | ForEach-Object { $r = $_ | Get-StorageReliabilityCounter; [pscustomobject]@{ Nom = [string]$_.FriendlyName; Type = [string]$_.MediaType; Bus = [string]$_.BusType; Sante = [string]$_.HealthStatus; Go = [math]::Round($_.Size / 1GB); Temp = $r.Temperature; TempMax = $r.TemperatureMax; Usure = $r.Wear; Heures = $r.PowerOnHours; ErrLecture = $r.ReadErrorsUncorrected; ErrEcriture = $r.WriteErrorsUncorrected } }) | ConvertTo-Json -Compress";
            string json = string.Join("", Silencieux.PowerShellInterne(code, 45000).ToArray()).Trim();
            var l = new List<Disque>();
            if (json.Length == 0) return l;
            object racine = J.Lire(json);
            var liste = racine as System.Collections.IList;
            if (liste == null) liste = new List<object> { racine };
            foreach (object o in liste)
            {
                var d = new Disque { Nom = J.S(o, "Nom"), Type = J.S(o, "Type"), Sante = J.S(o, "Sante") };
                if (J.S(o, "Bus") == "NVMe") d.Type = "SSD NVMe";
                Func<string, double> nb = k => { double v; return double.TryParse(J.S(o, k), NumberStyles.Any, CultureInfo.InvariantCulture, out v) ? v : -1; };
                d.Go = nb("Go"); d.Temp = nb("Temp"); d.TempMax = nb("TempMax"); d.Usure = nb("Usure"); d.Heures = nb("Heures"); d.ErrLecture = nb("ErrLecture"); d.ErrEcriture = nb("ErrEcriture");
                l.Add(d);
            }
            return l;
        }

        void MontrerDisques(List<Disque> disques, string erreur)
        {
            zoneDisques.Children.Clear();
            var r = new StringBuilder();
            if (disques == null || disques.Count == 0)
            {
                string t = "Windows n'a pas donné l'état des disques" + (erreur != null ? " (" + erreur + ")" : "") + ". CrystalDiskInfo (gratuit) affiche la même chose en détail.";
                zoneDisques.Children.Add(Ligne(Coul.Discret, "EDA2", "État des disques indisponible", t, "CrystalDiskInfo (site officiel)", delegate { U.Lien("https://crystalmark.info/en/software/crystaldiskinfo/"); }));
                tuileDisques.Poser("—", "état indisponible", Coul.Discret);
                rDisques = t;
                return;
            }
            int nMauvais = 0, nMoyens = 0;
            foreach (var d in disques)
            {
                bool mauvais = d.Sante == "Unhealthy" || d.ErrLecture > 0 || d.ErrEcriture > 0;
                bool moyen = !mauvais && (d.Sante == "Warning" || d.Usure >= 80);
                var details = new List<string>();
                details.Add(d.Sante == "Healthy" ? "Windows le juge en bonne santé" : d.Sante == "Warning" ? "Windows signale un avertissement" : d.Sante == "Unhealthy" ? "Windows le juge défaillant" : "état non communiqué");
                if (d.Usure >= 0 && (d.Type.Contains("SSD"))) details.Add("usure " + d.Usure + " %");
                if (d.Temp > 0) details.Add("température " + d.Temp + " °C" + (d.TempMax > 0 ? " (max. enregistré " + d.TempMax + " °C)" : ""));
                if (d.Heures > 0) details.Add(Math.Round(d.Heures).ToString(CultureInfo.InvariantCulture) + " h d'utilisation");
                if (d.ErrLecture > 0 || d.ErrEcriture > 0) details.Add("erreurs non corrigées : " + Math.Max(0, d.ErrLecture) + " en lecture, " + Math.Max(0, d.ErrEcriture) + " en écriture");
                string conseil = mauvais ? " Sauvegarde tes données sur un autre support dès maintenant et prévois de remplacer ce disque." : moyen ? " Surveille-le et garde une sauvegarde à jour." : "";
                string titre = d.Nom + " (" + (d.Type == "Unspecified" || d.Type.Length == 0 ? L.T("disque") : d.Type) + (d.Go > 0 ? ", " + d.Go + " " + L.Go : "") + ")";
                for (int i = 0; i < details.Count; i++) details[i] = L.T(details[i]);
                string texte = char.ToUpper(details[0][0]) + string.Join(", ", details.ToArray()).Substring(1) + "." + L.T(conseil);
                zoneDisques.Children.Add(Ligne(mauvais ? Coul.Rouge : moyen ? Coul.Orange : Coul.Vert, "EDA2", titre, texte, null, null));
                r.AppendLine(L.T("- " + titre + " : " + texte));
                if (mauvais) nMauvais++; else if (moyen) nMoyens++;
            }
            tuileDisques.Poser(nMauvais > 0 ? "Défaillant" : nMoyens > 0 ? "À surveiller" : "Bon état", U.Pluriel(disques.Count, "disque lu", "disques lus"),
                nMauvais > 0 ? Coul.Rouge : nMoyens > 0 ? Coul.Orange : Coul.Vert);
            rDisques = r.ToString();
        }

        // ----- Températures -----
        void MontrerTemp(List<TemperatureGpu> temps)
        {
            zoneTemp.Children.Clear();
            var r = new StringBuilder();
            foreach (var t in temps)
            {
                string coul = t.Degres >= 87 ? Coul.Rouge : t.Degres >= 80 ? Coul.Orange : Coul.Vert;
                string texte = t.Degres >= 87 ? "Trop chaud : nettoie la poussière, vérifie que les ventilateurs tournent et que le boîtier aère bien." : t.Degres >= 80 ? "Chaud, mais encore dans les limites d'une carte en pleine charge." : "Normal.";
                zoneTemp.Children.Add(Ligne(coul, "E7F4", t.Nom + " : " + Math.Round(t.Degres) + " °C", texte, null, null));
                r.AppendLine(L.T("- " + t.Nom + " : " + Math.Round(t.Degres) + " °C"));
            }
            string cpu = "Tweakium ne lit pas la température du processeur : il faudrait un pilote spécial que Windows Defender bloque désormais. HWiNFO (gratuit) l'affiche. Au-delà de 90 °C en jeu, le processeur ralentit pour se protéger.";
            if (temps.Count == 0) zoneTemp.Children.Add(Ligne(Coul.Discret, "E7F4", "Température de la carte graphique indisponible", "Le Gestionnaire des tâches (onglet Performances > GPU) l'affiche pour la plupart des cartes graphiques dédiées.", null, null));
            zoneTemp.Children.Add(Cartes.NouvelEtat(Coul.Discret, "E950", "Processeur", "Tweakium ne la lit pas : HWiNFO (gratuit) l'affiche.", cpu, "HWiNFO (site officiel)", delegate { U.Lien("https://www.hwinfo.com/download/"); }).Cadre);
            if (temps.Count == 0) tuileTemp.Poser("—", "température indisponible", Coul.Discret);
            else
            {
                var chaud = temps.OrderByDescending(x => x.Degres).First();
                tuileTemp.Poser(Math.Round(chaud.Degres) + " °C", chaud.Degres >= 87 ? "Trop chaud" : chaud.Degres >= 80 ? "Chaud" : "Normal", chaud.Degres >= 87 ? Coul.Rouge : chaud.Degres >= 80 ? Coul.Orange : Coul.Vert);
            }
            if (temps.Count == 0) r.AppendLine(L.T("- Carte graphique : température indisponible."));
            rTemp = r.ToString();
        }

        // ----- Mémoire : barrettes et résultat du dernier test de Windows -----
        static string DerniersTestsMemoire()
        {
            try
            {
                var q = new EventLogQuery("System", PathType.LogName, "*[System[Provider[@Name='Microsoft-Windows-MemoryDiagnostics-Results']]]");
                q.ReverseDirection = true;
                using (var rd = new EventLogReader(q))
                using (var ev = rd.ReadEvent())
                {
                    if (ev == null) return "";
                    bool erreurs = ev.Id == 1102 || ev.Id == 1202;
                    return (erreurs ? "ERREURS" : "OK") + "|" + (ev.TimeCreated.HasValue ? ev.TimeCreated.Value.ToString("dd/MM/yyyy") : "");
                }
            }
            catch { return ""; }
        }

        void MontrerMemoire(List<Barrette> barrettes, string dernier)
        {
            zoneMemoire.Children.Clear();
            var r = new StringBuilder();
            if (barrettes.Count > 0)
            {
                string t = string.Join(" · ", barrettes.Select(b => (b.Emplacement.Length > 0 ? b.Emplacement + " : " : "") + Math.Round(b.Go) + " " + L.Go + (PC.NomType(b.Type).Length > 0 ? " " + PC.NomType(b.Type) : "") + ((b.VitesseReglee > 0 ? b.VitesseReglee : b.Vitesse) > 0 ? ", " + (b.VitesseReglee > 0 ? b.VitesseReglee : b.Vitesse) + " MHz" : "")).ToArray());
                var note = Etapes.Note(t);
                note.Margin = new Thickness(0, 0, 0, 8);
                zoneMemoire.Children.Add(note);
                r.AppendLine(L.T("Barrettes : " + t));
            }
            if (dernier.Length > 0)
            {
                var p = dernier.Split('|');
                bool ok = p[0] == "OK";
                zoneMemoire.Children.Add(Ligne(ok ? Coul.Vert : Coul.Rouge, ok ? "E73E" : "E7BA", "Dernier test de Windows" + (p.Length > 1 && p[1].Length > 0 ? " (" + p[1] + ")" : "") + " : " + (ok ? "aucune erreur" : "erreurs trouvées"),
                    ok ? "Le test de Windows est rapide mais ne voit pas tout : OCCT, pendant 30 à 60 minutes, est plus sévère." : "Une barrette est défaillante, ou le profil XMP / EXPO est trop poussé. Désactive l'XMP / EXPO et refais le test ; si les erreurs restent, teste les barrettes une par une.", null, null));
                r.AppendLine(L.T("Dernier test de la mémoire : " + (ok ? "aucune erreur" : "ERREURS") + (p.Length > 1 ? " (" + p[1] + ")" : "")));
                tuileMemoire.Poser(ok ? "Aucune erreur" : "Erreurs", p.Length > 1 && p[1].Length > 0 ? "Test du " + p[1] : "Dernier test de Windows", ok ? Coul.Vert : Coul.Rouge);
            }
            else
            {
                zoneMemoire.Children.Add(Ligne(Coul.Discret, "E946", "Aucun test de la mémoire récent", "Le test de Windows redémarre le PC et dure 10 à 20 minutes ; le résultat s'affiche ici ensuite.", null, null));
                r.AppendLine(L.T("Dernier test de la mémoire : aucun."));
                tuileMemoire.Poser("Pas testée", "Lance le test plus bas", Coul.Discret);
            }
            rMemoire = r.ToString();
        }

        void Copier()
        {
            rapport.Clear();
            rapport.AppendLine(L.T("Rapport Tweakium " + Programme.Version + " du " + DateTime.Now.ToString("dd/MM/yyyy HH:mm")));
            rapport.AppendLine(L.T(Materiel.Edition));
            rapport.AppendLine();
            rapport.AppendLine(L.T("== Ce qui freine le PC ==")).Append(rConseils).AppendLine();
            rapport.AppendLine(L.T("== Gels et plantages (30 jours) ==")).Append(rGels).AppendLine();
            rapport.AppendLine(L.T("== Disques ==")).Append(rDisques).AppendLine();
            rapport.AppendLine(L.T("== Températures ==")).Append(rTemp).AppendLine();
            rapport.AppendLine(L.T("== Mémoire ==")).Append(rMemoire);
            try
            {
                Clipboard.SetText(rapport.ToString());
                Journal.Ecrire("Rapport copié : colle-le où tu veux (Ctrl+V).", "OK");
            }
            catch (Exception e) { Journal.Ecrire("Rapport non copié : " + e.Message, "Erreur"); }
        }
    }
}
