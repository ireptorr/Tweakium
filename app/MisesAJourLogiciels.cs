// Tweakium : « Mettre à jour mes logiciels » (tuile de l'Accueil, bouton de la page Logiciels).
// D'abord la liste de ce que winget peut mettre à jour sur ce PC (winget upgrade) : nom, version installée et nouvelle
// version, une case par logiciel. Seuls ceux cochés sont mis à jour, en silence, avec la barre de progression habituelle.
// Avant (jusqu'au 08/12/2026), une seule question puis « winget upgrade --all » : tout partait d'un coup, sans liste.
//
// winget ne donne sa liste qu'en tableau de texte (pas de JSON) : Tweakium le lit comme winget l'écrit
// (TableOutput.cpp de winget-cli) : en-tête, ligne de tirets, une ligne par logiciel, colonnes alignées en largeur
// d'affichage (un caractère chinois, japonais ou coréen prend deux colonnes). Les en-têtes sont traduits par winget
// (Nom/ID/Version/Disponible/Source…) : seules leurs positions comptent. Un nom ou un identifiant trop long peut être
// coupé par « … » : l'identifiant est alors retrouvé en entier par « winget export », le nom dans la liste des
// programmes de Windows. Un 2e tableau (« doivent être ciblés explicitement ») : décochés d'office, winget ne les met
// pas à jour avec les autres.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Tweakium
{
    public class PaquetMaj
    {
        public string Nom, Id, Version, Disponible, Source;
        public bool Explicite;     // 2e tableau de winget : pas mis à jour avec les autres, décoché d'office
        public bool IdCoupe;       // identifiant coupé par winget (« … ») et pas retrouvé en entier
        public string FichierIcone;
        public int IndexIcone;
        public ImageSource Image;  // icône du programme (liste des programmes de Windows), lue en arrière-plan
        public CheckBox Case;
    }

    public static class MisesAJourLogiciels
    {
        public const string Titre = "Mises à jour (winget)";   // titre du script et clé de sa barre (tuile de l'Accueil, page Logiciels)
        const string Couleur = Teinte.Ambre;                     // la couleur de la tuile
        const string GlypheDefaut = "E7B8";                       // un paquet, quand le logiciel n'a pas d'icône
        static volatile bool recherche;

        public static bool Occupe { get { return recherche || Silencieux.EnCours(Titre); } }

        // ----- Le parcours : chercher, montrer la liste, mettre à jour ce qui est coché -----
        // etat : texte sous la tuile (null = rien) ; lancer : lance le script (LancerScript de l'Accueil, ou U.FenetrePS).
        public static void Demarrer(Action<string> etat, Action<string> lancer)
        {
            if (Occupe) { Journal.Ecrire("Les mises à jour sont déjà en cours : suis-les sur la tuile ou dans le journal en bas.", "Attention"); return; }
            string w = PageLogiciels.TrouverWinget();
            if (w == null) { Journal.Ecrire("winget est introuvable. Page Outils : « Installer ou réparer winget », puis réessaie.", "Attention"); return; }
            recherche = true;
            Poser(etat, "Je cherche les mises à jour…");
            var o = Progression.Commencer(Titre, null, null, null);
            Progression.Indetermine(o);
            Progression.Etape(o, "Je cherche les mises à jour…");
            Resultat r = null;
            U.Fond(delegate { r = Chercher(w); }, delegate
            {
                recherche = false;
                if (r == null || r.Erreur != null)
                {
                    Journal.Ecrire(r != null ? r.Erreur : "winget n'a pas pu donner la liste des mises à jour.", "Erreur");
                    if (r != null && !string.IsNullOrEmpty(r.Dernier)) Journal.Ecrire("   " + r.Dernier, "Info");
                    Progression.Finir(o, 2, "winget n'a pas donné la liste");
                    Poser(etat, "Pas fait : voir le journal.");
                    return;
                }
                Action<string> partir = delegate (string code)
                {
                    Poser(etat, null);
                    lancer(code);
                    // Simulation (rien n'est lancé) ou refus : la barre de la recherche ne reste pas ouverte.
                    if (!Silencieux.EnCours(Titre)) Progression.Finir(o, 3, Programme.Simulation ? "Simulation : rien n'a été mis à jour." : "Pas lancé : voir le journal.");
                };
                if (r.Illisible)
                {
                    // Tableau de winget que Tweakium ne sait pas lire sur ce PC : comme avant, tout d'un coup si tu veux.
                    Programme.Trace("winget upgrade illisible :\n" + r.Brut);
                    Progression.Etape(o, "En attente de ta réponse…");
                    if (U.Oui("Tweakium n'a pas su lire la liste de winget sur ce PC.\n\nMettre à jour d'un coup tout ce que winget connaît ? Rien ne s'ouvre : l'avancement s'affiche dans le journal en bas."))
                        partir(CodeTout(w));
                    else { Progression.Finir(o, 3, "Annulé : rien n'a été mis à jour."); Poser(etat, null); }
                    return;
                }
                if (r.Paquets.Count == 0)
                {
                    Journal.Ecrire("Tous tes logiciels que winget connaît sont à jour.", "OK");
                    Progression.Finir(o, 1, "Tout est à jour");
                    Poser(etat, "Tout est à jour à " + DateTime.Now.ToString("HH:mm") + ".");
                    return;
                }
                Journal.Ecrire(r.Paquets.Count + (r.Paquets.Count > 1 ? " logiciels ont une mise à jour." : " logiciel a une mise à jour."));
                Progression.Etape(o, "En attente de ta réponse…");
                List<PaquetMaj> choix = null;
                var f = Fenetre(r.Paquets, delegate (List<PaquetMaj> c) { choix = c; });
                f.ShowDialog();
                if (choix == null || choix.Count == 0) { Progression.Finir(o, 3, "Annulé : rien n'a été mis à jour."); Poser(etat, null); return; }
                partir(Code(w, choix));
            });
        }

        static void Poser(Action<string> etat, string texte) { if (etat != null) etat(texte); }

        // ----- Lire la liste de winget -----
        public class Resultat
        {
            public List<PaquetMaj> Paquets = new List<PaquetMaj>();
            public string Erreur;      // winget n'a rien donné (pas d'Internet, source cassée…) : le message pour le journal
            public bool Illisible;     // un tableau, mais pas lisible : Tweakium propose « tout d'un coup »
            public string Brut;        // texte de winget (trace quand il est illisible)
            public string Dernier;     // sa dernière phrase quand il échoue (dans sa langue : le journal la montre telle quelle)
        }

        // Codes de winget qui veulent dire « rien à mettre à jour » (pas une erreur).
        static readonly int[] CodesRien = { unchecked((int)0x8A15002B), unchecked((int)0x8A150014) };

        public static Resultat Chercher(string winget)
        {
            var r = new Resultat();
            int code;
            bool fini;
            string sortie = Executer(winget, "upgrade --accept-source-agreements --disable-interactivity", 240000, out code, out fini);
            r.Brut = sortie;
            if (!fini) { r.Erreur = "winget n'a pas répondu en 4 minutes : réessaie plus tard."; return r; }
            var lu = Lire(sortie);
            Programme.Trace("winget upgrade : code " + code + ", tableau " + (lu.Tableau ? "oui" : "non") + ", " + lu.Paquets.Count + " logiciel(s)" + (lu.Illisible ? ", illisible" : ""));
            if (!lu.Tableau)
            {
                if (code != 0 && !CodesRien.Contains(code))
                {
                    r.Erreur = "winget n'a pas pu donner la liste des mises à jour (code 0x" + code.ToString("X8") + "). Vérifie ta connexion à Internet, puis réessaie.";
                    r.Dernier = (sortie ?? "").Split('\n').Select(x => x.Trim()).Where(x => x.Length > 3 && x.Any(char.IsLetter)).LastOrDefault();
                }
                return r;
            }
            r.Illisible = lu.Illisible;
            r.Paquets = lu.Paquets;
            if (r.Paquets.Count == 0) return r;
            Completer(winget, r.Paquets);
            return r;
        }

        // Identifiants coupés retrouvés en entier (winget export), noms coupés et icônes (liste des programmes de Windows).
        static void Completer(string winget, List<PaquetMaj> liste)
        {
            if (liste.Any(p => p.IdCoupe))
            {
                var ids = PageLogiciels.IdsInstalles(winget);
                foreach (var p in liste.Where(x => x.IdCoupe))
                {
                    string debut = p.Id.TrimEnd('…', ' ');
                    var trouves = ids == null ? new List<string>() : ids.Where(x => x.StartsWith(debut, StringComparison.OrdinalIgnoreCase)).ToList();
                    if (trouves.Count == 1) { p.Id = trouves[0]; p.IdCoupe = false; }
                    else p.Id = debut;
                }
            }
            try
            {
                var programmes = Programmes();
                foreach (var p in liste)
                {
                    string[] e = null;
                    if (p.Nom.EndsWith("…"))
                    {
                        string debut = p.Nom.TrimEnd('…', ' ');
                        var t = programmes.Where(x => x[0].StartsWith(debut, StringComparison.OrdinalIgnoreCase)).ToList();
                        if (t.Count == 1 || t.Select(x => x[0]).Distinct(StringComparer.OrdinalIgnoreCase).Count() == 1) e = t.FirstOrDefault();
                        if (e != null) p.Nom = e[0];
                    }
                    else e = programmes.FirstOrDefault(x => string.Equals(x[0], p.Nom, StringComparison.OrdinalIgnoreCase));
                    if (e == null || string.IsNullOrEmpty(e[1])) continue;
                    int idx;
                    p.FichierIcone = e[1];
                    p.IndexIcone = int.TryParse(e[2], out idx) ? idx : 0;
                    try { p.Image = IconeFichier.Lire(p.FichierIcone, p.IndexIcone); } catch { }
                }
            }
            catch (Exception x) { Programme.Trace("mises à jour, noms et icônes : " + x.Message); }
        }

        // Programmes de Windows : { nom affiché, fichier de l'icône, numéro de l'icône }.
        static List<string[]> Programmes()
        {
            var res = new List<string[]>();
            foreach (string racine in new[] { @"HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", @"HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall", @"HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall" })
            {
                try
                {
                    using (var k = Reg.Ouvrir(racine))
                    {
                        if (k == null) continue;
                        foreach (string sc in k.GetSubKeyNames())
                        {
                            try
                            {
                                using (var s = k.OpenSubKey(sc))
                                {
                                    if (s == null) continue;
                                    string nom = Texte.Lire(Convert.ToString(s.GetValue("DisplayName") ?? "")).Trim();
                                    if (nom.Length == 0) continue;
                                    string ic = Environment.ExpandEnvironmentVariables(Convert.ToString(s.GetValue("DisplayIcon") ?? "")).Trim();
                                    string idx = "0";
                                    var m = Regex.Match(ic, @"^(.*?),\s*(-?\d+)$");
                                    if (m.Success) { ic = m.Groups[1].Value; idx = m.Groups[2].Value; }
                                    res.Add(new[] { nom, ic.Trim().Trim('"'), idx });
                                }
                            }
                            catch { }
                        }
                    }
                }
                catch { }
            }
            return res;
        }

        // winget, sans fenêtre ni question (entrée vide), sortie en UTF-8 ; fini = false s'il a été arrêté au bout du délai.
        static string Executer(string winget, string arguments, int delai, out int code, out bool fini)
        {
            code = -1;
            fini = false;
            var lignes = new List<string>();
            try
            {
                var psi = new ProcessStartInfo(winget, arguments);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardInput = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.StandardOutputEncoding = new UTF8Encoding(false);
                psi.StandardErrorEncoding = new UTF8Encoding(false);
                using (var p = Process.Start(psi))
                {
                    p.StandardInput.Close();
                    p.OutputDataReceived += delegate (object s, DataReceivedEventArgs e) { if (e.Data != null) lock (lignes) lignes.Add(e.Data); };
                    p.ErrorDataReceived += delegate { };
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();
                    if (p.WaitForExit(delai))
                    {
                        p.WaitForExit();   // la fin de la sortie lue
                        fini = true;
                        code = p.ExitCode;
                    }
                    else { try { p.Kill(); } catch { } }
                }
            }
            catch (Exception e) { Programme.Trace("winget " + arguments + " : " + e.Message); fini = true; code = -1; }
            lock (lignes) return string.Join("\n", lignes.ToArray());
        }

        public class Lecture
        {
            public List<PaquetMaj> Paquets = new List<PaquetMaj>();
            public bool Tableau;     // au moins une ligne de tirets (un tableau) dans la sortie
            public bool Illisible;   // un tableau sans aucune ligne lisible
        }

        // Le texte de « winget upgrade » : chaque tableau (en-tête, tirets, lignes) ; le 2e = logiciels à cibler explicitement.
        public static Lecture Lire(string sortie)
        {
            var res = new Lecture();
            var lignes = Nettoyer(sortie);
            var vus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int tableaux = 0;
            for (int i = 1; i < lignes.Count; i++)
            {
                if (!Tirets(lignes[i])) continue;
                res.Tableau = true;
                string entete = lignes[i - 1];
                var rangs = new List<string>();
                int j = i + 1;
                while (j < lignes.Count && lignes[j].Trim().Length > 0 && !Tirets(lignes[j])) { rangs.Add(lignes[j]); j++; }
                var cols = Colonnes(entete, rangs.Count > 0 ? rangs[0] : null);
                int lues = 0;
                if (cols != null)
                {
                    foreach (string l in rangs)
                    {
                        var p = Ligne(l, cols);
                        if (p == null) break;   // fin du tableau : « 3 mises à jour disponibles. », etc.
                        lues++;
                        p.Explicite = tableaux > 0;
                        if (vus.Add(p.Id + "|" + p.Version)) res.Paquets.Add(p);
                    }
                }
                if (lues == 0) res.Illisible = true;
                tableaux++;
                i = j - 1;
            }
            if (res.Paquets.Count > 0) res.Illisible = false;
            return res;
        }

        // Lignes telles qu'à l'écran : barre réécrite avec « \r » (seul le dernier morceau compte), retour arrière, couleurs.
        static readonly Regex Ansi = new Regex(@"\x1B\[[0-9;?]*[ -/]*[@-~]", RegexOptions.Compiled);
        static List<string> Nettoyer(string sortie)
        {
            var res = new List<string>();
            foreach (string brut in (sortie ?? "").Replace("\r\n", "\n").Split('\n'))
            {
                string l = brut.Replace("\0", "");
                if (l.IndexOf('\r') >= 0)
                {
                    string[] m = l.Split('\r');
                    l = "";
                    for (int k = m.Length - 1; k >= 0; k--) if (m[k].Trim().Length > 0) { l = m[k]; break; }
                }
                l = Ansi.Replace(l, "");
                if (l.IndexOf('\b') >= 0)
                {
                    var sb = new StringBuilder();
                    foreach (char c in l) { if (c == '\b') { if (sb.Length > 0) sb.Length--; } else sb.Append(c); }
                    l = sb.ToString();
                }
                res.Add(l.TrimEnd());
            }
            return res;
        }

        static bool Tirets(string l) { return l.Length >= 8 && l[0] == '-' && l.All(c => c == '-'); }

        // Début de chaque colonne (en colonnes d'affichage) : là où commence un mot de l'en-tête, si la 1re ligne du tableau
        // a aussi un espace juste avant (un en-tête en deux mots, comme « 장치 ID » en coréen, ne fait qu'une colonne).
        // 4 colonnes (Nom, ID, Version, Disponible) ou 5 (+ Source, quand plusieurs sources sont actives).
        static int[] Colonnes(string entete, string premiere)
        {
            var debuts = new List<int>();
            int col = 0;
            bool avantEspace = true;
            for (int i = 0; i < entete.Length; )
            {
                int n;
                int w = Largeur(entete, i, out n);
                bool espace = char.IsWhiteSpace(entete[i]);
                if (!espace && avantEspace) debuts.Add(col);
                if (w > 0) avantEspace = espace;
                col += w;
                i += n;
            }
            if (debuts.Count < 4) return null;
            int decale = debuts[0];   // reste d'une toupie devant l'en-tête : les lignes, elles, commencent à 0
            var cols = new List<int> { 0 };
            foreach (int d in debuts.Skip(1))
            {
                int c = d - decale;
                if (premiere == null || Espace(premiere, c - 1)) cols.Add(c);
            }
            return cols.Count == 4 || cols.Count == 5 ? cols.ToArray() : null;
        }

        static readonly Regex NomSource = new Regex(@"^[A-Za-z][\w.\-]*$", RegexOptions.Compiled);

        // Une ligne du tableau, ou null si ce n'en est pas une (phrase de winget après le tableau).
        static PaquetMaj Ligne(string l, int[] cols)
        {
            for (int k = 1; k < cols.Length; k++) if (!Espace(l, cols[k] - 1)) return null;
            string nom = Morceau(l, 0, cols[1]).Trim();
            string id = Morceau(l, cols[1], cols[2]).Trim();
            string version = Morceau(l, cols[2], cols[3]).Trim();
            string dispo = Morceau(l, cols[3], cols.Length > 4 ? cols[4] : -1).Trim();
            string source = cols.Length > 4 ? Morceau(l, cols[4], -1).Trim() : "";
            if (nom.Length == 0 || id.Length == 0 || version.Length == 0 || dispo.Length == 0) return null;
            if (id.Any(char.IsWhiteSpace) || dispo.Any(char.IsWhiteSpace) || !dispo.Any(char.IsDigit)) return null;
            if (source.Length > 0 && !NomSource.IsMatch(source)) return null;
            return new PaquetMaj { Nom = nom, Id = id, Version = version, Disponible = dispo, Source = source, IdCoupe = id.EndsWith("…") };
        }

        // Largeur d'affichage d'un caractère (2 pour le chinois, le japonais, le coréen, les emojis ; 0 pour un accent
        // combiné), comme winget ; n = nombre de char lus (2 pour une paire de substitution).
        static int Largeur(string s, int i, out int n)
        {
            int cp = s[i];
            n = 1;
            if (char.IsHighSurrogate(s[i]) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1])) { cp = char.ConvertToUtf32(s[i], s[i + 1]); n = 2; }
            if ((cp >= 0x0300 && cp <= 0x036F) || cp == 0x200B || cp == 0x200D || (cp >= 0xFE00 && cp <= 0xFE0F)) return 0;
            if ((cp >= 0x1100 && cp <= 0x115F) || cp == 0x2329 || cp == 0x232A || (cp >= 0x2E80 && cp <= 0x303E) || (cp >= 0x3041 && cp <= 0x33FF)
                || (cp >= 0x3400 && cp <= 0x4DBF) || (cp >= 0x4E00 && cp <= 0x9FFF) || (cp >= 0xA000 && cp <= 0xA4CF) || (cp >= 0xA960 && cp <= 0xA97F)
                || (cp >= 0xAC00 && cp <= 0xD7A3) || (cp >= 0xF900 && cp <= 0xFAFF) || (cp >= 0xFE10 && cp <= 0xFE19) || (cp >= 0xFE30 && cp <= 0xFE6F)
                || (cp >= 0xFF00 && cp <= 0xFF60) || (cp >= 0xFFE0 && cp <= 0xFFE6) || (cp >= 0x1F300 && cp <= 0x1F64F) || (cp >= 0x1F900 && cp <= 0x1F9FF)
                || (cp >= 0x20000 && cp <= 0x3FFFD)) return 2;
            return 1;
        }
        static int Largeur(string s)
        {
            int t = 0;
            for (int i = 0; i < s.Length; ) { int n; t += Largeur(s, i, out n); i += n; }
            return t;
        }

        // La colonne d'affichage « colonne » est-elle un espace (ou après la fin de la ligne) ?
        static bool Espace(string l, int colonne)
        {
            if (colonne < 0) return true;
            int col = 0;
            for (int i = 0; i < l.Length; )
            {
                int n;
                int w = Largeur(l, i, out n);
                if (w > 0 && colonne < col + w) return char.IsWhiteSpace(l[i]);
                col += w;
                i += n;
            }
            return true;
        }

        // Les caractères qui commencent entre les colonnes d'affichage debut et fin (fin < 0 : jusqu'au bout).
        static string Morceau(string l, int debut, int fin)
        {
            var sb = new StringBuilder();
            int col = 0;
            for (int i = 0; i < l.Length; )
            {
                int n;
                int w = Largeur(l, i, out n);
                if (col >= debut && (fin < 0 || col < fin)) sb.Append(l, i, n);
                col += w;
                i += n;
            }
            return sb.ToString();
        }

        // ----- Le script : un logiciel après l'autre, son nom sur la barre, le téléchargement de winget lu par la barre -----
        public static string Code(string winget, List<PaquetMaj> choix)
        {
            var sb = new StringBuilder();
            sb.AppendLine("$w = " + U.PSChaine(winget));
            sb.AppendLine("$liste = @(");
            for (int i = 0; i < choix.Count; i++)
            {
                var p = choix[i];
                sb.AppendLine("    ,@(" + U.PSChaine(p.Nom) + ", " + U.PSChaine(p.Id) + ", " + U.PSChaine(p.Source ?? "") + ", " + (p.IdCoupe ? "$false" : "$true") + ")");
            }
            sb.AppendLine(")");
            sb.Append(@"$ok = 0; $k = 0; $rates = @()
foreach ($p in $liste) {
    $k++
    Write-Progress -Activity 'winget' -Status ('{0} ({1} sur {2})' -f $p[0], $k, $liste.Count)
    Write-Host ""`n=== $($p[0]) ==="" -ForegroundColor Cyan
    $a = @('upgrade', '--id', $p[1])
    if ($p[3]) { $a += '-e' }
    if ($p[2]) { $a += @('--source', $p[2]) }
    $a += @('--silent', '--accept-source-agreements', '--accept-package-agreements', '--disable-interactivity')
    & $w @a
    $c = $LASTEXITCODE
    if ($c -eq 0) { $ok++ } else { $rates += ('{0} (code 0x{1:X8})' -f $p[0], $c) }
}
Write-Host ''
if ($rates.Count) {
    Write-Host ('{0} sur {1} mis à jour.' -f $ok, $liste.Count) -ForegroundColor Yellow
    foreach ($x in $rates) { Write-Host ('Pas mis à jour : {0}' -f $x) -ForegroundColor Red }
} else {
    Write-Host ('{0} sur {1} mis à jour.' -f $ok, $liste.Count) -ForegroundColor Green
}
");
            return sb.ToString();
        }

        // Liste illisible : tout ce que winget connaît, d'un coup (comme avant).
        static string CodeTout(string winget)
        {
            return "& " + U.PSChaine(winget) + " upgrade --all --silent --accept-source-agreements --accept-package-agreements --disable-interactivity";
        }

        // ----- La fenêtre : une case par logiciel, version installée → nouvelle -----
        public static FenetreTweakium Fenetre(List<PaquetMaj> liste, Action<List<PaquetMaj>> quandChoisi)
        {
            var w = (FenetreTweakium)U.NouvelleFenetre("Mettre à jour mes logiciels", 680);
            var paquets = liste.OrderBy(p => p.Explicite).ThenBy(p => p.Nom, StringComparer.CurrentCultureIgnoreCase).ToList();
            var sp = new StackPanel();
            sp.Margin = new Thickness(24, 6, 24, 24);

            // En-tête : carré de la couleur de la tuile, titre, phrase.
            var haut = U.Grille("Auto", "*");
            var ic = U.PastilleRubrique("E895", Couleur, 48, 12, 22);
            ic.Margin = new Thickness(0, 0, 16, 0);
            ic.VerticalAlignment = VerticalAlignment.Top;
            U.Cellule(haut, ic, 0);
            var tx = new StackPanel();
            tx.VerticalAlignment = VerticalAlignment.Center;
            var titre = U.Titre("", Police.Section);
            titre.Text = L.F(paquets.Count > 1 ? "{0} logiciels ont une mise à jour" : "{0} logiciel a une mise à jour", paquets.Count);
            tx.Children.Add(titre);
            var phrase = U.Texte("Coche ceux à mettre à jour. Tout se fait en silence, l'avancement s'affiche dans Tweakium.", Coul.Sous, Police.Corps, new Thickness(0, 4, 0, 0));
            phrase.LineHeight = 19;
            tx.Children.Add(phrase);
            U.Cellule(haut, tx, 1);
            sp.Children.Add(haut);

            var lignes = new StackPanel();
            Button bouton = null;
            Action maj = delegate
            {
                if (bouton == null) return;
                int n = paquets.Count(p => p.Case != null && p.Case.IsChecked == true);
                var bsp = bouton.Content as StackPanel;
                string texte = n == 0 ? L.T("Rien de coché") : L.F(n > 1 ? "Mettre à jour {0} logiciels" : "Mettre à jour {0} logiciel", n);
                if (bsp != null && bsp.Children.Count > 1) ((TextBlock)bsp.Children[1]).Text = texte;
                System.Windows.Automation.AutomationProperties.SetName(bouton, texte);
                bouton.IsEnabled = n > 0;
            };
            for (int i = 0; i < paquets.Count; i++)
            {
                if (i > 0)
                {
                    var trait = new Border();
                    trait.Height = 1;
                    trait.Background = Coul.P(Coul.Bord);
                    trait.Margin = new Thickness(10, 0, 10, 0);
                    lignes.Children.Add(trait);
                }
                lignes.Children.Add(LignePaquet(paquets[i], maj));
            }
            var defile = new ScrollViewer();
            defile.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            defile.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            defile.MaxHeight = 420;
            defile.Content = lignes;
            var cadre = U.Carte(new Thickness(0, 18, 0, 0), new Thickness(4));
            cadre.Child = defile;
            sp.Children.Add(cadre);

            // Bas : tout cocher / décocher, annuler, mettre à jour.
            var bas = U.Grille("*", "Auto");
            bas.Margin = new Thickness(0, 18, 0, 0);
            var gauche = U.Pile(Orientation.Horizontal);
            gauche.VerticalAlignment = VerticalAlignment.Center;
            gauche.Children.Add(U.Bouton("Tout cocher", delegate { foreach (var p in paquets) p.Case.IsChecked = true; }, "BoutonLien", null));
            gauche.Children.Add(U.Bouton("Tout décocher", delegate { foreach (var p in paquets) p.Case.IsChecked = false; }, "BoutonLien", null));
            var droite = U.Pile(Orientation.Horizontal);
            var annuler = U.Bouton("Annuler", delegate { w.Close(); }, null, null);
            annuler.Margin = new Thickness(0, 0, 8, 0);
            bouton = U.Bouton("Mettre à jour", delegate
            {
                var choix = paquets.Where(p => p.Case != null && p.Case.IsChecked == true).ToList();
                if (choix.Count == 0) return;
                if (quandChoisi != null) quandChoisi(choix);
                w.Close();
            }, "BoutonAccent", "E895");
            bouton.IsDefault = true;
            droite.Children.Add(annuler);
            droite.Children.Add(bouton);
            U.Cellule(bas, gauche, 0); U.Cellule(bas, droite, 1);
            sp.Children.Add(bas);
            maj();
            w.Content = sp;
            w.Loaded += delegate { bouton.Focus(); };
            return w;
        }

        static UIElement LignePaquet(PaquetMaj p, Action maj)
        {
            var cadre = new Border();
            cadre.CornerRadius = new CornerRadius(8);
            cadre.Padding = new Thickness(10, 8, 12, 8);
            cadre.Background = Brushes.Transparent;
            cadre.Cursor = Cursors.Hand;
            var g = U.Grille("Auto", "Auto", "*", "Auto");
            var cb = new CheckBox();
            var stc = U.Style("Case");
            if (stc != null) cb.Style = stc;
            cb.IsChecked = !p.Explicite;
            cb.Margin = new Thickness(0, 0, 12, 0);
            cb.VerticalAlignment = VerticalAlignment.Center;
            System.Windows.Automation.AutomationProperties.SetName(cb, p.Nom);
            cb.Checked += delegate { maj(); };
            cb.Unchecked += delegate { maj(); };
            p.Case = cb;

            var icone = Icone(p, 26);
            icone.Margin = new Thickness(0, 0, 12, 0);
            icone.VerticalAlignment = VerticalAlignment.Center;

            var textes = new StackPanel();
            textes.VerticalAlignment = VerticalAlignment.Center;
            var nom = U.Gras("", Coul.Texte, Police.Nom);
            nom.Text = p.Nom;   // un nom de logiciel : rien à traduire
            nom.TextWrapping = TextWrapping.NoWrap;
            nom.TextTrimming = TextTrimming.CharacterEllipsis;
            textes.Children.Add(nom);
            var info = U.Texte("", Coul.Discret, Police.Petit, new Thickness(0, 1, 0, 0));
            info.Text = p.Id + (string.Equals(p.Source, "msstore", StringComparison.OrdinalIgnoreCase) ? "  ·  Microsoft Store" : "");
            info.TextWrapping = TextWrapping.NoWrap;
            info.TextTrimming = TextTrimming.CharacterEllipsis;
            textes.Children.Add(info);
            if (p.Explicite)
                textes.Children.Add(U.Texte("winget le laisse de côté quand il met tout à jour : coche-le si tu le veux.", Coul.Sous, Police.Petit, new Thickness(0, 2, 0, 0)));

            // Version installée (grise) → nouvelle version.
            var vs = U.Pile(Orientation.Horizontal);
            vs.VerticalAlignment = VerticalAlignment.Center;
            vs.Margin = new Thickness(16, 0, 0, 0);
            var avant = new TextBlock();
            avant.Text = p.Version;
            avant.FontSize = Police.Corps;
            avant.Foreground = Coul.P(Coul.Sous);
            avant.VerticalAlignment = VerticalAlignment.Center;
            var fl = U.Glyphe("E72A", Police.Petit, Coul.Discret);
            fl.Margin = new Thickness(8, 0, 8, 0);
            var apres = new TextBlock();
            apres.Text = p.Disponible;
            apres.FontSize = Police.Corps;
            apres.FontWeight = FontWeights.SemiBold;
            apres.Foreground = Coul.P(Coul.Texte);
            apres.VerticalAlignment = VerticalAlignment.Center;
            vs.Children.Add(avant); vs.Children.Add(fl); vs.Children.Add(apres);
            System.Windows.Automation.AutomationProperties.SetName(vs, p.Version + " → " + p.Disponible);

            U.Cellule(g, cb, 0); U.Cellule(g, icone, 1); U.Cellule(g, textes, 2); U.Cellule(g, vs, 3);
            cadre.Child = g;
            cadre.ToolTip = p.Nom + "\n" + p.Id + "\n" + p.Version + " → " + p.Disponible;
            cadre.MouseEnter += delegate { cadre.Background = Coul.P(Coul.Survol); };
            cadre.MouseLeave += delegate { cadre.Background = Brushes.Transparent; };
            cadre.MouseLeftButtonUp += delegate (object s, MouseButtonEventArgs e)
            {
                var src = e.OriginalSource as DependencyObject;
                while (src != null && !ReferenceEquals(src, cadre)) { if (src is CheckBox) return; src = src is Visual ? VisualTreeHelper.GetParent(src) : null; }
                cb.IsChecked = cb.IsChecked != true;
            };
            return cadre;
        }

        // Icône : le logo rangé dans Tweakium (catalogue des logiciels ou identifiant winget), sinon celle du programme
        // dans Windows, sinon un paquet gris.
        static FrameworkElement Icone(PaquetMaj p, double taille)
        {
            string id = p.Id ?? "";
            var a = Cat.Logiciels.FirstOrDefault(x => !string.IsNullOrEmpty(x.Winget) && (string.Equals(x.Winget, id, StringComparison.OrdinalIgnoreCase)
                                                    || string.Equals(x.Winget, "msstore:" + id, StringComparison.OrdinalIgnoreCase)));
            System.Windows.Media.Imaging.BitmapSource logo = a != null ? IconesSites.Logo(a.Lien, a.Winget) : IconesSites.Logo(null, id);
            ImageSource src = (ImageSource)logo ?? p.Image;
            if (src == null)
            {
                var g = new Grid();
                g.Width = taille; g.Height = taille;
                var gl = U.Glyphe(GlypheDefaut, taille * 0.7, Coul.Discret);
                gl.HorizontalAlignment = HorizontalAlignment.Center;
                g.Children.Add(gl);
                return g;
            }
            var img = new Image();
            img.Width = taille; img.Height = taille;
            img.Source = src;
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
            return img;
        }

        // ----- Captures : la fenêtre avec une liste d'exemple (rien n'est lu ni lancé) -----
        public static FenetreTweakium Exemple()
        {
            var l = new List<PaquetMaj>
            {
                new PaquetMaj { Nom = "7-Zip 24.09 (x64)", Id = "7zip.7zip", Version = "24.09", Disponible = "25.01", Source = "winget" },
                new PaquetMaj { Nom = "Discord", Id = "Discord.Discord", Version = "1.0.9170", Disponible = "1.0.9212", Source = "winget" },
                new PaquetMaj { Nom = "Notepad++ (64-bit x64)", Id = "Notepad++.Notepad++", Version = "8.7.1", Disponible = "8.8.8", Source = "winget" },
                new PaquetMaj { Nom = "Python 3.12.4 (64-bit)", Id = "Python.Python.3.12", Version = "3.12.4", Disponible = "3.12.10", Source = "winget" },
                new PaquetMaj { Nom = "Steam", Id = "Valve.Steam", Version = "2.10.91.91", Disponible = "3.0", Source = "winget" },
                new PaquetMaj { Nom = "VLC media player", Id = "VideoLAN.VLC", Version = "3.0.20", Disponible = "3.0.21", Source = "winget" },
                new PaquetMaj { Nom = "Microsoft Visual C++ 2015-2022 Redistributable (x64)", Id = "Microsoft.VCRedist.2015+.x64", Version = "14.40.33810.0", Disponible = "14.44.35211.0", Source = "winget", Explicite = true }
            };
            return Fenetre(l, null);
        }

        // Ce que montrait la tuile avant cette fenêtre (capture « avant »).
        public const string QuestionAvant = "Mettre à jour tous les logiciels que winget connaît (même ceux installés sans Tweakium) ?\n\nLes installations se font en silence : rien ne s'ouvre, l'avancement s'affiche dans le journal en bas.";

        // ----- Auto-test : des sorties de winget fabriquées comme winget les écrit (TableOutput.cpp) -----
        // Port de winget : largeur de chaque colonne = la plus large de ses valeurs (au moins son en-tête), une colonne vide
        // n'est pas écrite ; plus large que la console : la colonne la plus large perd un caractère à la fois, « … » au bout.
        public static string TableauWinget(string[] entetes, string[][] rangs, int console)
        {
            int nc = entetes.Length;
            var max = new int[nc];
            var espace = new bool[nc];
            for (int c = 0; c < nc; c++)
            {
                foreach (var r in rangs) max[c] = Math.Max(max[c], Largeur(r[c]));
                if (max[c] > 0) max[c] = Math.Max(max[c], Largeur(entetes[c]));
                espace[c] = c < nc - 1;
            }
            for (int c = nc - 1; c > 0; c--) { if (max[c] > 0) break; espace[c - 1] = false; }
            int total = 0;
            for (int c = 0; c < nc; c++) total += max[c] + (espace[c] ? 1 : 0);
            if (console > 0 && total >= console)
            {
                int extra = total - console + 1;
                while (extra > 0)
                {
                    int plus = 0;
                    for (int c = 1; c < nc; c++) if (max[c] > max[plus]) plus = c;
                    if (max[plus] == 0) break;
                    max[plus]--; total--; extra--;
                }
            }
            var sb = new StringBuilder();
            Action<string[]> ecrire = delegate (string[] ligne)
            {
                for (int c = 0; c < nc; c++)
                {
                    if (max[c] == 0) continue;
                    string v = ligne[c];
                    int lv = Largeur(v);
                    if (lv > max[c])
                    {
                        var t = new StringBuilder();
                        int lt = 0;
                        for (int i = 0; i < v.Length; )
                        {
                            int n;
                            int wch = Largeur(v, i, out n);
                            if (lt + wch > max[c] - 1) break;
                            t.Append(v, i, n); lt += wch; i += n;
                        }
                        sb.Append(t).Append('…');
                        if (lt != max[c] - 1) sb.Append(' ');
                        if (espace[c]) sb.Append(' ');
                    }
                    else
                    {
                        sb.Append(v);
                        if (espace[c]) sb.Append(' ', max[c] - lv + 1);
                    }
                }
                sb.Append('\n');
            };
            ecrire(entetes);
            sb.Append('-', total).Append('\n');
            foreach (var r in rangs) ecrire(r);
            return sb.ToString();
        }

        public static IEnumerable<KeyValuePair<bool, string>> Verifications()
        {
            var res = new List<KeyValuePair<bool, string>>();
            Action<bool, string> v = delegate (bool ok, string quoi) { res.Add(new KeyValuePair<bool, string>(ok, "Mises à jour (winget) : " + quoi)); };
            try
            {
                // 1. Anglais, 2 sources (colonne Source), toupie devant l'en-tête, phrase après le tableau, 2e tableau, versions « < ».
                var en = new[] { "Name", "Id", "Version", "Available", "Source" };
                string s1 = "   - \r   \\ \r" + TableauWinget(en, new[]
                {
                    new[] { "7-Zip 23.01 (x64)", "7zip.7zip", "23.01", "25.01", "winget" },
                    new[] { "Python Launcher", "Python.Launcher", "< 3.13.0", "3.13.1", "winget" },
                    new[] { "Spotify Music", "9NCBCSZSJRSB", "1.2.40.599.0", "1.2.52.442.0", "msstore" }
                }, 0) + "3 upgrades available.\n2 package(s) have version numbers that cannot be determined. Use --include-unknown to see all results.\n\n"
                + "The following packages have an upgrade available, but require explicit targeting for upgrade:\n"
                + TableauWinget(en, new[] { new[] { "Microsoft Teams", "Microsoft.Teams", "24.1.0", "25.2.1", "winget" } }, 0);
                var a = Lire(s1);
                var z = a.Paquets.FirstOrDefault(p => p.Id == "7zip.7zip");
                var py = a.Paquets.FirstOrDefault(p => p.Id == "Python.Launcher");
                var sp = a.Paquets.FirstOrDefault(p => p.Id == "9NCBCSZSJRSB");
                var te = a.Paquets.FirstOrDefault(p => p.Id == "Microsoft.Teams");
                v(a.Paquets.Count == 4 && z != null && z.Nom == "7-Zip 23.01 (x64)" && z.Version == "23.01" && z.Disponible == "25.01" && z.Source == "winget" && !z.Explicite
                  && py != null && py.Version == "< 3.13.0" && sp != null && sp.Source == "msstore" && te != null && te.Explicite,
                  "anglais, 2 sources, 2e tableau « à cibler », version « < » (" + Resume(a) + ")");

                // 2. Français, une seule source (pas de colonne Source), console de 120 : nom et identifiant coupés par « … ».
                var fr = new[] { "Nom", "ID", "Version", "Disponible", "Source" };
                string s2 = TableauWinget(fr, new[]
                {
                    new[] { "Microsoft Visual C++ 2015-2022 Redistributable (x64) - 14.40.33810", "Microsoft.VCRedist.2015+.x64", "14.40.33810.0", "14.44.35211.0", "" },
                    new[] { "Une application au nom vraiment très long pour remplir la colonne", "Editeur.Application.Avec.Un.Identifiant.Tres.Long", "1.0.0", "2.0.0", "" },
                    new[] { "Discord", "Discord.Discord", "1.0.9170", "1.0.9212", "" }
                }, 120) + "3 mises à niveau disponibles.\n";
                var b = Lire(s2);
                var vc = b.Paquets.FirstOrDefault(p => p.Id.StartsWith("Microsoft.VCRedist"));
                var di = b.Paquets.FirstOrDefault(p => p.Id == "Discord.Discord");
                var co = b.Paquets.FirstOrDefault(p => p.Id.StartsWith("Editeur."));
                v(b.Paquets.Count == 3 && vc != null && vc.Version == "14.40.33810.0" && vc.Disponible == "14.44.35211.0" && vc.Source == "" && di != null && di.Nom == "Discord"
                  && co != null && co.IdCoupe && co.Nom.EndsWith("…") && s2.Split('\n')[0].Length < 120,
                  "français, sans colonne Source, nom et identifiant coupés à 120 colonnes (" + Resume(b) + ")");

                // 3. Coréen : en-têtes en deux mots (« 장치 ID », « 사용 가능 ») et noms en caractères larges.
                var ko = new[] { "이름", "장치 ID", "버전", "사용 가능", "원본" };
                string s3 = TableauWinget(ko, new[]
                {
                    new[] { "카카오톡", "Kakao.KakaoTalk", "4.1.0.4000", "4.2.0.4101", "winget" },
                    new[] { "반디집", "Bandisoft.Bandizip", "7.36", "7.37", "winget" }
                }, 0) + "2개의 업그레이드를 사용할 수 있습니다.\n";
                var c3 = Lire(s3);
                var ka = c3.Paquets.FirstOrDefault(p => p.Id == "Kakao.KakaoTalk");
                v(c3.Paquets.Count == 2 && ka != null && ka.Nom == "카카오톡" && ka.Disponible == "4.2.0.4101" && ka.Source == "winget",
                  "coréen, en-têtes en deux mots et caractères larges (" + Resume(c3) + ")");

                // 4. Rien à mettre à jour, ou rien de lisible.
                var d = Lire("   - \r   \\ \rNo installed package found matching input criteria.\n");
                var e = Lire("Name  Id  Version\n------------------\nbla bla\n");
                v(!d.Tableau && d.Paquets.Count == 0 && e.Tableau && e.Illisible && e.Paquets.Count == 0, "« rien à mettre à jour » et tableau illisible reconnus");

                // 5. Le script : un logiciel à la fois, source et identifiant exact, se lit sans erreur.
                var choix = new List<PaquetMaj> { z, sp, new PaquetMaj { Nom = "L'appli d'O'Neil", Id = "Editeur.Appli", Source = "" } };
                string code = Code(@"C:\Users\x\AppData\Local\Microsoft\WindowsApps\winget.exe", choix);
                System.Management.Automation.Language.Token[] jetons;
                System.Management.Automation.Language.ParseError[] erreurs;
                System.Management.Automation.Language.Parser.ParseInput(code, out jetons, out erreurs);
                v(erreurs.Length == 0 && code.Contains("'9NCBCSZSJRSB', 'msstore', $true") && code.Contains("'L''appli d''O''Neil'") && !code.Contains("--all"),
                  "script des mises à jour choisies (" + (erreurs.Length == 0 ? "aucune erreur de syntaxe" : erreurs[0].Message) + ")");
            }
            catch (Exception x) { v(false, "lecture : " + x.Message); }
            return res;
        }

        static string Resume(Lecture l)
        {
            return l.Paquets.Count + " : " + string.Join(" ; ", l.Paquets.Select(p => p.Nom + " | " + p.Id + " | " + p.Version + " → " + p.Disponible + (p.Source.Length > 0 ? " | " + p.Source : "") + (p.Explicite ? " | à cibler" : "") + (p.IdCoupe ? " | coupé" : "")).ToArray());
        }

        // Auto-test sur la machine : la vraie liste de winget, et sur GitHub (TWEAKIUM_ESSAI_MAJ = « id à mettre à jour|id
        // à laisser »), de vieilles versions installées avant : la 1re est vraiment mise à jour par le script, pas la 2e.
        public static void Essai(Action<bool, string> verifier, Action<string> ecrire)
        {
            string w = PageLogiciels.TrouverWinget();
            if (w == null) { ecrire("INFO    mises à jour (winget) : winget absent de cette machine"); return; }
            var sw = Stopwatch.StartNew();
            var r = Chercher(w);
            ecrire("INFO    mises à jour (winget), vraie liste de cette machine en " + (int)sw.Elapsed.TotalSeconds + " s : " + (r.Erreur ?? (r.Illisible ? "illisible" : r.Paquets.Count + " logiciel(s)")));
            foreach (var p in r.Paquets) ecrire("          " + p.Nom + " | " + p.Id + " | " + p.Version + " → " + p.Disponible + (string.IsNullOrEmpty(p.Source) ? "" : " | " + p.Source) + (p.Explicite ? " | à cibler" : "") + (p.Image != null ? " | icône" : ""));
            if (r.Illisible || r.Paquets.Count == 0) ecrire(r.Brut ?? "");
            verifier(r.Erreur == null && !r.Illisible && r.Paquets.All(p => p.Id.Length > 0 && p.Version.Length > 0 && p.Disponible.Length > 0 && !p.IdCoupe),
                     "mises à jour (winget) : vraie liste lue (" + r.Paquets.Count + ")");

            string essai = Environment.GetEnvironmentVariable("TWEAKIUM_ESSAI_MAJ");
            if (string.IsNullOrEmpty(essai) || !string.Equals(Environment.GetEnvironmentVariable("GITHUB_ACTIONS"), "true", StringComparison.OrdinalIgnoreCase)) return;
            string[] ids = essai.Split('|');
            var aMettre = r.Paquets.FirstOrDefault(p => string.Equals(p.Id, ids[0], StringComparison.OrdinalIgnoreCase));
            var aLaisser = ids.Length > 1 ? r.Paquets.FirstOrDefault(p => string.Equals(p.Id, ids[1], StringComparison.OrdinalIgnoreCase)) : null;
            verifier(aMettre != null && (ids.Length < 2 || aLaisser != null), "mises à jour (winget) : les vieilles versions installées pour l'essai sont dans la liste (" + string.Join(", ", ids) + ")");
            if (aMettre == null) return;
            // Le vrai script, comme après un clic sur « Mettre à jour » avec une seule case cochée.
            var fin = new System.Threading.ManualResetEvent(false);
            int codeFin = -9;
            sw.Restart();
            U.SurUI(delegate { Silencieux.Lancer(Titre, Code(w, new List<PaquetMaj> { aMettre }), null, null, delegate (int c) { codeFin = c; fin.Set(); }); });
            bool fini = fin.WaitOne(600000);
            ecrire("INFO    mises à jour (winget) : « " + aMettre.Nom + " » mis à jour en " + (int)sw.Elapsed.TotalSeconds + " s, code " + codeFin);
            var apres = Chercher(w);
            bool parti = !apres.Paquets.Any(p => string.Equals(p.Id, aMettre.Id, StringComparison.OrdinalIgnoreCase));
            bool reste = aLaisser == null || apres.Paquets.Any(p => string.Equals(p.Id, aLaisser.Id, StringComparison.OrdinalIgnoreCase));
            verifier(fini && codeFin == 0 && parti && reste, "mises à jour (winget) : « " + aMettre.Nom + " » vraiment mis à jour (" + aMettre.Version + " → " + aMettre.Disponible + "), "
                     + (aLaisser != null ? "« " + aLaisser.Nom + " » (pas coché) laissé tel quel" : "rien d'autre"));
            var o = Progression.De(Titre);
            if (o != null) ecrire("INFO    mises à jour (winget) : barre « " + (o.Fin ?? o.Etape ?? "") + " », état " + o.Etat);
        }
    }
}
