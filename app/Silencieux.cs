// Tweakium : tout le PowerShell lancé par l'outil tourne dans Tweakium lui-même, sans aucune fenêtre et sans
// powershell.exe caché (un programme inconnu qui lance PowerShell en cachette inquiète les antivirus).
// Son texte arrive dans le journal du bas ; ses questions (Read-Host) s'affichent dans une petite fenêtre de Tweakium.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management.Automation;
using System.Management.Automation.Runspaces;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Tweakium
{
    public static class Silencieux
    {
        const string M = "§§";   // marque des lignes spéciales : §§H| (Write-Host), §§E| (erreur), §§N| (sortie d'erreur d'un programme)
        static int enCours;
        static readonly List<string> titresEnCours = new List<string>();   // scripts en cours, par titre (EnCours)
        public static event Action<int> Occupation;                       // nombre de scripts en cours (sur le fil de la fenêtre)
        public static event Action<string, int> Fini;                     // titre et code de sortie d'un script terminé (fil de la fenêtre)
        public static Func<string, string, List<string>, string> RepondreAuto;  // mode test : réponse automatique aux questions

        // Placé en tête de chaque script : Write-Host, Read-Host, Clear-Host et Pause passent par Tweakium.
        const string Entete =
@"$ErrorActionPreference = 'Continue'
$ProgressPreference = 'SilentlyContinue'
$ErrorView = 'CategoryView'
$OutputEncoding = New-Object System.Text.UTF8Encoding($false)
function global:Write-Host {
    param([Parameter(Position = 0, ValueFromPipeline = $true, ValueFromRemainingArguments = $true)][object[]]$Object, [object]$ForegroundColor, [object]$BackgroundColor, [switch]$NoNewline, [object]$Separator = ' ')
    process {
        $t = (@($Object) | ForEach-Object { if ($_ -is [System.Collections.IEnumerable] -and -not ($_ -is [string])) { (@($_) | ForEach-Object { [string]$_ }) -join [string]$Separator } else { [string]$_ } }) -join [string]$Separator
        $Global:TweakiumLigne.Invoke('§§H|' + [string]$ForegroundColor + '|' + $t)
    }
}
function global:Read-Host {
    param([Parameter(Position = 0, ValueFromRemainingArguments = $true)][object[]]$Prompt, [switch]$AsSecureString, [switch]$MaskInput)
    $r = [string]$Global:TweakiumQuestion.Invoke(((@($Prompt) | ForEach-Object { [string]$_ }) -join ' '))
    if ($AsSecureString) { $s = New-Object System.Security.SecureString; foreach ($c in $r.ToCharArray()) { $s.AppendChar($c) }; return $s }
    return $r
}
function global:Clear-Host { }
function global:Pause { }
function global:Write-Progress {
    param([Parameter(Position = 0)][string]$Activity, [Parameter(Position = 1)][string]$Status, [Parameter(Position = 2)][int]$Id, [int]$PercentComplete = -1, [int]$SecondsRemaining = -1, [string]$CurrentOperation, [int]$ParentId = -1, [switch]$Completed, [int]$SourceId)
    $Global:TweakiumProgres.Invoke([string]$Activity, [string]$Status, [int]$PercentComplete, [string]$CurrentOperation, [bool]$Completed)
}
& {
";
        const string Pied =
@"
} 2>&1 | ForEach-Object {
    if ($_ -is [System.Management.Automation.ErrorRecord]) {
        if ([string]$_.FullyQualifiedErrorId -like 'NativeCommandError*') { $Global:TweakiumLigne.Invoke('§§N|' + $_.ToString()) }
        else { $Global:TweakiumLigne.Invoke('§§E|' + $_.ToString()) }
    } else { $_ }
} | Out-String -Stream -Width 220 | ForEach-Object { $Global:TweakiumLigne.Invoke([string]$_) }
";

        class Tache
        {
            public string Titre;
            public volatile PowerShell Ps;
            public readonly List<string> Contexte = new List<string>();
            public DateTime DerniereProgression = DateTime.MinValue;
            public Action<string> Sortie;
            public volatile bool Arrete;
            public volatile bool Erreur;     // une ligne d'erreur est passée : jamais « ✓ terminé » ensuite
            public Operation Op;              // sa barre de progression (Progression.cs)
            public volatile bool Explicite;   // le script donne son avancement (Write-Progress) : son texte ne le change pas
            public volatile bool EtapeScript; // le script nomme son étape (Write-Progress -Status) : le texte des programmes ne la remplace pas
        }

        // Un script de ce titre tourne-t-il encore ? (ex. la clé USB et l'ISO avec ton profil ne doivent pas se croiser)
        public static bool EnCours(string titre) { lock (titresEnCours) return titresEnCours.Contains(titre); }

        public static void Lancer(string titre, string code) { Lancer(titre, code, null, null, null); }

        // titre : nom affiché dans le journal ; dossierTravail : dossier courant du script (null = dossier de Tweakium) ;
        // sortie : reçoit chaque ligne (fil de fond) ; fin : appelé sur le fil de la fenêtre avec le code de sortie.
        public static void Lancer(string titre, string code, string dossierTravail, Action<string> sortie, Action<int> fin)
        {
            var t = new Tache { Titre = titre, Sortie = sortie };
            string script = Entete + (code ?? "") + Pied;
            lock (titresEnCours) titresEnCours.Add(titre);   // avant Changer : ceux qui écoutent Occupation le voient déjà
            // Sa barre : avancement donné par Write-Progress ou lu dans son texte ; sinon, l'étape en cours et un bloc qui défile.
            t.Op = Progression.Commencer(titre, null, null, null);
            Changer(1);
            Journal.Ecrire("▶ " + titre);
            var fil = new Thread(delegate ()
            {
                int codeSortie = -1;
                try { codeSortie = ExecuterScript(t, script, dossierTravail); }
                catch (Exception e) { Journal.Ecrire("« " + titre + " » : " + e.Message, "Erreur"); }
                finally
                {
                    // Le dernier mot ne dit « terminé » que si rien n'a échoué.
                    if (t.Arrete) Journal.Ecrire("■ " + titre + " : arrêté.", "Attention");
                    else if (codeSortie > 0) Journal.Ecrire("✗ " + titre + " : pas terminé (code " + codeSortie + ").", "Erreur");
                    else if (codeSortie == 0 && t.Erreur) Journal.Ecrire("⚠ " + titre + " : terminé, avec des erreurs (voir au-dessus).", "Attention");
                    else if (codeSortie == 0) Journal.Ecrire("✓ " + titre + " : terminé.", "OK");
                    if (t.Arrete) Progression.Finir(t.Op, 3, "Arrêté");
                    else if (codeSortie > 0) Progression.Finir(t.Op, 2, L.F("Pas terminé (code {0})", codeSortie));
                    else if (codeSortie == 0 && t.Erreur) Progression.Finir(t.Op, 3, "Terminé, avec des erreurs");
                    else if (codeSortie == 0) Progression.Finir(t.Op, 1, "Terminé");
                    else Progression.Finir(t.Op, 2, "Pas terminé");
                    lock (titresEnCours) titresEnCours.Remove(titre);
                    Changer(-1);
                    int c = t.Arrete ? -2 : codeSortie;
                    U.SurUI(delegate { if (Fini != null) Fini(titre, c); if (fin != null) fin(c); });
                }
            });
            fil.IsBackground = true;
            fil.SetApartmentState(ApartmentState.STA);   // boîtes Windows Forms et objets COM de certains scripts
            fil.Name = "Script " + titre;
            fil.Start();
        }

        // Le script tourne dans ce fil, dans un PowerShell à lui (variables et dossier courant séparés de ceux du moteur).
        static int ExecuterScript(Tache t, string script, string dossierTravail)
        {
            PreparerConsole();
            var hote = new HotePS(delegate (string l) { Recevoir(t, l); }, delegate (string invite) { return Question(t, invite); });
            InitialSessionState iss = InitialSessionState.CreateDefault2();
            iss.ExecutionPolicy = Microsoft.PowerShell.ExecutionPolicy.Bypass;
            iss.ApartmentState = ApartmentState.STA;
            iss.ThreadOptions = PSThreadOptions.UseCurrentThread;
            using (Runspace rs = RunspaceFactory.CreateRunspace(hote, iss))
            {
                rs.Open();
                rs.SessionStateProxy.SetVariable("TweakiumLigne", new Action<string>(delegate (string l) { Recevoir(t, l); }));
                rs.SessionStateProxy.SetVariable("TweakiumQuestion", new Func<string, string>(delegate (string invite) { return Question(t, invite); }));
                rs.SessionStateProxy.SetVariable("TweakiumProgres", new Action<string, string, int, string, bool>(delegate (string activite, string statut, int pourcent, string operation, bool fini) { Progres(t, activite, statut, pourcent, operation, fini); }));
                string dossier = !string.IsNullOrEmpty(dossierTravail) && Directory.Exists(dossierTravail) ? dossierTravail : Programme.Dossier;
                try { rs.SessionStateProxy.Path.SetLocation(WildcardPattern.Escape(dossier)); }
                catch (Exception e) { Programme.Trace("script, dossier courant : " + e.Message); }
                bool echec = false;
                using (PowerShell ps = PowerShell.Create())
                {
                    ps.Runspace = rs;
                    ps.AddScript(script, false);
                    t.Ps = ps;
                    try { ps.Invoke(); }
                    catch (PipelineStoppedException) { }
                    catch (RuntimeException e)
                    {
                        // Erreur qui arrête le script (throw…) : comme PowerShell, code 1.
                        echec = true;
                        Recevoir(t, M + "E|" + (e.ErrorRecord != null ? e.ErrorRecord.ToString() : e.Message));
                    }
                    finally { t.Ps = null; }
                    foreach (ErrorRecord r in ps.Streams.Error) Recevoir(t, M + "E|" + r);
                }
                if (t.Arrete) return -2;
                if (hote.Code.HasValue) return hote.Code.Value;
                return echec ? 1 : 0;
            }
        }

        // ----- Console cachée -----
        // Les programmes en ligne de commande lancés par un script (cmd, sfc, DISM…) ont besoin d'une console :
        // PowerShell en crée une cachée, la même que pour le moteur. Son entrée est remplacée par « NUL » : un
        // programme qui attend une touche (pause…) continue au lieu d'attendre pour toujours dans une console invisible.
        [DllImport("kernel32.dll")] static extern IntPtr GetConsoleWindow();
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool AllocConsole();
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool SetStdHandle(int nStdHandle, IntPtr hHandle);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern IntPtr CreateFile(string nom, uint acces, uint partage, IntPtr securite, uint creation, uint attributs, IntPtr modele);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        static readonly object verrouConsole = new object();
        static IntPtr nul = IntPtr.Zero;
        static bool encodage;

        static void PreparerConsole()
        {
            lock (verrouConsole)
            {
                try
                {
                    if (GetConsoleWindow() == IntPtr.Zero)
                    {
                        // Celle de PowerShell, s'il la donne (elle lui dit aussi de toujours lire la sortie des programmes).
                        Type cv = typeof(PSObject).Assembly.GetType("System.Management.Automation.ConsoleVisibility");
                        MethodInfo m = cv != null ? cv.GetMethod("AllocateHiddenConsole", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) : null;
                        if (m != null) m.Invoke(null, null);
                        if (GetConsoleWindow() == IntPtr.Zero && AllocConsole())
                        {
                            ShowWindow(GetConsoleWindow(), 0);
                            PropertyInfo p = cv != null ? cv.GetProperty("AlwaysCaptureApplicationIO", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) : null;
                            if (p != null) p.SetValue(null, true, null);
                        }
                    }
                    if (GetConsoleWindow() == IntPtr.Zero) return;
                    if (nul == IntPtr.Zero)
                    {
                        IntPtr h = CreateFile("NUL", 0x80000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);   // lecture, partage, fichier existant
                        if (h != new IntPtr(-1)) nul = h;
                    }
                    if (nul != IntPtr.Zero) SetStdHandle(-10, nul);   // STD_INPUT_HANDLE
                    if (!encodage)
                    {
                        // Sortie des programmes en UTF-8 : les accents arrivent intacts dans le journal.
                        Console.OutputEncoding = new UTF8Encoding(false);
                        encodage = true;
                    }
                }
                catch (Exception e) { Programme.Trace("console cachée : " + e.Message); }
            }
        }

        // Script .ps1 existant (Ultimate…), lancé depuis son dossier.
        public static void LancerFichier(string titre, string chemin)
        {
            Lancer(titre, "& " + U.PSChaine(chemin), Path.GetDirectoryName(chemin), null, null);
        }

        static void Changer(int delta)
        {
            int n = Interlocked.Add(ref enCours, delta);
            U.SurUI(delegate { if (Occupation != null) Occupation(n); });
        }

        static readonly Regex Ansi = new Regex(@"\x1B\[[0-9;?]*[A-Za-z]", RegexOptions.Compiled);
        static readonly Regex Toupie = new Regex(@"^[\s\-\\|/]+$", RegexOptions.Compiled);
        static readonly Regex Avancement = new Regex(@"\d+([.,]\d+)?\s?%|[█▒■▓░]", RegexOptions.Compiled);

        // Texte reçu du script : une ligne par entrée du journal (la marque de couleur vaut pour chaque ligne).
        static void Recevoir(Tache t, string s)
        {
            if (s == null) return;
            if (s.IndexOf('\n') < 0) { Ligne(t, s); return; }
            string marque = "";
            if (s.StartsWith(M + "H|")) { int i = s.IndexOf('|', 4); if (i > 0) marque = s.Substring(0, i + 1); }
            else if (s.StartsWith(M + "E|") || s.StartsWith(M + "N|")) marque = s.Substring(0, 4);
            string[] morceaux = s.Split('\n');
            for (int k = 0; k < morceaux.Length; k++) Ligne(t, k == 0 ? morceaux[k] : marque + morceaux[k]);
        }

        static void Ligne(Tache t, string brut)
        {
            if (brut == null) return;
            // sfc et quelques outils de Windows écrivent en UTF-16 : leurs caractères arrivent séparés par des zéros.
            string l = brut.IndexOf('\0') >= 0 ? brut.Replace("\0", "") : brut;
            // Barre de progression réécrite avec « \r » : seule la dernière version compte.
            if (l.IndexOf('\r') >= 0)
            {
                string[] morceaux = l.Split('\r');
                l = "";
                for (int i = morceaux.Length - 1; i >= 0; i--) if (morceaux[i].Trim().Length > 0) { l = morceaux[i]; break; }
            }
            l = Ansi.Replace(l, "");
            string niveau = "Info";
            if (l.StartsWith(M + "H|"))
            {
                string[] h = l.Substring(4).Split(new[] { '|' }, 2);
                niveau = NiveauCouleur(h[0]);
                l = h.Length > 1 ? h[1] : "";
            }
            else if (l.StartsWith(M + "E|")) { niveau = "Erreur"; l = l.Substring(4); }
            else if (l.StartsWith(M + "N|")) { niveau = "Info"; l = l.Substring(4); }
            l = l.TrimEnd();
            if (l.Trim().Length == 0 || Toupie.IsMatch(l)) return;
            if (niveau == "Erreur") t.Erreur = true;
            lock (t.Contexte)
            {
                t.Contexte.Add(l);
                if (t.Contexte.Count > 16) t.Contexte.RemoveAt(0);
            }
            if (t.Sortie != null) { try { t.Sortie(l); } catch { } }
            Lire(t, l);
            if (Avancement.IsMatch(l) && l.IndexOf("100", StringComparison.Ordinal) < 0)
            {
                if ((DateTime.Now - t.DerniereProgression).TotalSeconds < 5) return;
                t.DerniereProgression = DateTime.Now;
            }
            Journal.Ecrire("   " + l, niveau);
        }

        // Write-Progress d'un script : son étape (Status), son pourcentage, et ses octets s'il les donne dans
        // -CurrentOperation (« fait/total »). Sans pourcentage ni octets : l'avancement vient de ce que le script affiche.
        static void Progres(Tache t, string activite, string statut, int pourcent, string operation, bool fini)
        {
            var o = t.Op;
            if (o == null) return;
            if (fini) { t.Explicite = false; t.EtapeScript = false; Progression.Indetermine(o); return; }
            string etape = !string.IsNullOrWhiteSpace(statut) ? statut.Trim() : (activite ?? "").Trim();
            t.EtapeScript = etape.Length > 0;
            long fait, total;
            bool octets = Progression.LireFaitTotal(operation, out fait, out total);
            bool nouvelle = etape != o.Etape;
            if (!octets && pourcent < 0 && nouvelle) Progression.Indetermine(o);   // nouvelle étape sans chiffre : rien d'ancien
            Progression.Etape(o, etape);
            if (octets) Progression.Octets(o, fait, total, pourcent < 0);
            if (pourcent >= 0) Progression.Pourcent(o, pourcent);
            t.Explicite = pourcent >= 0 || octets;
        }

        // Avancement lu dans le texte d'un programme (winget : « 45 MB / 100 MB » ; DISM, sfc, robocopy : « 42 % »).
        // Une autre ligne après une barre finie : l'étape suivante a commencé, le bloc défile de nouveau.
        static void Lire(Tache t, string l)
        {
            var o = t.Op;
            if (o == null || t.Explicite) return;
            long fait, total; double p;
            if (Progression.LireOctets(l, out fait, out total)) { Progression.Octets(o, fait, total); return; }
            if (Progression.LirePourcent(l, out p)) { Progression.Pourcent(o, p); return; }
            if (Avancement.IsMatch(l)) return;
            string e = l.Trim();
            if (e.Length < 3 || !e.Any(char.IsLetter)) return;
            if (o.Pourcent >= 100 || (o.Pourcent >= 0 && o.Fait < 0)) Progression.Indetermine(o);
            // winget upgrade --all : « (2/5) Found Discord [Discord.Discord] Version 1.0 » (le verbe change avec la langue de Windows).
            var w = Paquet.Match(e);
            if (w.Success) { Progression.Etape(o, w.Groups[3].Value + " (" + w.Groups[1].Value + " sur " + w.Groups[2].Value + ")"); return; }
            if (t.EtapeScript) return;
            Progression.Etape(o, e.Length > 120 ? e.Substring(0, 117) + "…" : e);
        }
        static readonly Regex Paquet = new Regex(@"^\((\d{1,4})/(\d{1,4})\)\s+\S+\s+(.{1,80}?)\s+\[[^\]]+\]", RegexOptions.Compiled);

        static string NiveauCouleur(string c)
        {
            switch ((c ?? "").Trim().ToLowerInvariant())
            {
                case "red": case "darkred": case "magenta": return "Erreur";
                case "yellow": case "darkyellow": return "Attention";
                case "green": case "darkgreen": return "OK";
                default: return "Info";
            }
        }

        // Question posée par le script (dans son fil) : fenêtre de Tweakium. « Arrêter le script » l'arrête et renvoie "".
        static string Question(Tache t, string invite)
        {
            if (t.Arrete) return "";
            List<string> contexte;
            lock (t.Contexte) contexte = new List<string>(t.Contexte);
            string reponse = null;
            if (RepondreAuto != null) reponse = RepondreAuto(t.Titre, invite, contexte);
            else
            {
                try { Application.Current.Dispatcher.Invoke(new Action(delegate { reponse = Fenetre(t.Titre, invite, contexte); })); }
                catch (Exception e) { Programme.Trace("Question : " + e.Message); }
            }
            if (reponse != null) return reponse;
            t.Arrete = true;
            PowerShell ps = t.Ps;
            // Arrêt demandé sans attendre : le script s'arrête dès qu'il reprend la main.
            if (ps != null) { try { ps.BeginStop(null, null); } catch (Exception e) { Programme.Trace("Arrêt du script : " + e.Message); } }
            return "";
        }

        static void Tuer(Process p)
        {
            if (p == null) return;
            try
            {
                var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "taskkill.exe"), "/T /F /PID " + p.Id);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                Process.Start(psi);
            }
            catch { try { p.Kill(); } catch { } }
        }

        static readonly Regex Choix = new Regex(@"^\s*\[?(\d{1,2})[\]\.\):\-]\s+(\S.{0,70})$", RegexOptions.Compiled);

        // Renvoie la réponse, ou null pour arrêter le script.
        static string Fenetre(string titre, string invite, List<string> contexte)
        {
            var w = U.NouvelleFenetre(titre, 600);
            var sp = new StackPanel();
            sp.Margin = new Thickness(22, 18, 22, 18);
            sp.Children.Add(U.Texte("Le script attend une réponse.", Coul.Sous, Police.Corps, new Thickness(0, 0, 0, 10)));
            if (contexte.Count > 0)
            {
                var cadre = new Border();
                cadre.Background = Coul.P(Coul.Surface);
                cadre.BorderBrush = Coul.P(Coul.Bord);
                cadre.BorderThickness = new Thickness(1);
                cadre.CornerRadius = new CornerRadius(8);
                cadre.Padding = new Thickness(12, 10, 12, 10);
                cadre.Margin = new Thickness(0, 0, 0, 12);
                var tb = new TextBlock();
                tb.FontFamily = U.Mono;
                tb.FontSize = Police.Petit;
                tb.Foreground = Coul.P(Coul.Texte);
                tb.TextWrapping = TextWrapping.Wrap;
                tb.Text = string.Join("\n", contexte.Skip(Math.Max(0, contexte.Count - 12)).ToArray());
                cadre.Child = tb;
                sp.Children.Add(cadre);
            }
            if (!string.IsNullOrWhiteSpace(invite)) sp.Children.Add(U.Gras(invite.Trim(), Coul.Texte, Police.Nom));
            var saisie = new TextBox();
            saisie.Margin = new Thickness(0, 8, 0, 0);
            saisie.Padding = new Thickness(8, 6, 8, 6);
            saisie.Background = Coul.P(Coul.Surface);
            saisie.Foreground = Coul.P(Coul.Texte);
            saisie.BorderBrush = Coul.P(Coul.Bord);
            saisie.CaretBrush = Coul.P(Coul.Texte);
            string resultat = null;
            // Choix numérotés repérés dans le texte du script (« 1. Forcer », « 2. Par défaut »…) : un bouton chacun.
            var choix = new WrapPanel();
            choix.Margin = new Thickness(0, 10, 0, 0);
            var vus = new HashSet<string>();
            foreach (string l in contexte)
            {
                Match m = Choix.Match(l);
                if (!m.Success || !vus.Add(m.Groups[1].Value)) continue;
                string n = m.Groups[1].Value;
                var b = U.Bouton(n + " · " + m.Groups[2].Value.Trim(), delegate { resultat = n; w.DialogResult = true; }, null, null);
                b.Margin = new Thickness(0, 0, 8, 8);
                choix.Children.Add(b);
            }
            if (choix.Children.Count > 0) sp.Children.Add(choix);
            sp.Children.Add(saisie);
            var bas = U.Pile(Orientation.Horizontal);
            bas.HorizontalAlignment = HorizontalAlignment.Right;
            bas.Margin = new Thickness(0, 16, 0, 0);
            bas.Children.Add(U.Bouton("Arrêter le script", delegate { w.DialogResult = false; }, null, "E71A"));
            var ok = U.Bouton("Répondre", delegate { resultat = saisie.Text; w.DialogResult = true; }, "BoutonAccent", "E73E");
            ok.IsDefault = true;
            ok.Margin = new Thickness(0);
            bas.Children.Add(ok);
            sp.Children.Add(bas);
            w.Content = sp;
            w.Loaded += delegate { saisie.Focus(); };
            return w.ShowDialog() == true ? (resultat ?? saisie.Text) : null;
        }

        // Programme lancé caché dont on garde la sortie (nvidia-smi, PresentMon…). À appeler hors du fil de la fenêtre.
        public static List<string> Executer(string fichier, string arguments, int delaiMs)
        {
            var lignes = new List<string>();
            var psi = new ProcessStartInfo(fichier, arguments);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.WindowStyle = ProcessWindowStyle.Hidden;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.RedirectStandardInput = true;
            using (var p = new Process { StartInfo = psi })
            {
                p.OutputDataReceived += delegate (object s, DataReceivedEventArgs e) { if (e.Data != null) lock (lignes) lignes.Add(e.Data); };
                p.ErrorDataReceived += delegate (object s, DataReceivedEventArgs e) { };
                p.Start();
                try { p.StandardInput.Close(); } catch { }
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
                if (!p.WaitForExit(delaiMs)) { Tuer(p); throw new TimeoutException("pas de réponse après " + (delaiMs / 1000) + " s"); }
                p.WaitForExit();
            }
            lock (lignes) return new List<string>(lignes);
        }

        // Petite commande PowerShell dont on garde la sortie (une ligne par objet), lancée dans Tweakium. À appeler hors du fil de la fenêtre.
        public static List<string> PowerShellInterne(string code, int delaiMs)
        {
            var lignes = new List<string>();
            InitialSessionState iss = InitialSessionState.CreateDefault2();
            iss.ExecutionPolicy = Microsoft.PowerShell.ExecutionPolicy.Bypass;
            Runspace rs = RunspaceFactory.CreateRunspace(iss);
            rs.Open();
            PowerShell ps = PowerShell.Create();
            ps.Runspace = rs;
            ps.AddScript(code, false);
            IAsyncResult a = ps.BeginInvoke();
            if (!a.AsyncWaitHandle.WaitOne(delaiMs))
            {
                // Pas d'attente de l'arrêt : une commande bloquée (WMI…) ne doit pas bloquer Tweakium.
                try { ps.BeginStop(delegate { try { ps.Dispose(); rs.Dispose(); } catch { } }, null); } catch { }
                throw new TimeoutException("pas de réponse après " + (delaiMs / 1000) + " s");
            }
            try
            {
                foreach (PSObject o in ps.EndInvoke(a)) if (o != null && o.BaseObject != null) lignes.Add(o.BaseObject.ToString());
            }
            finally { ps.Dispose(); rs.Dispose(); }
            return lignes;
        }
    }
}
