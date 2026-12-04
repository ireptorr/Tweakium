// Tweakium : tout le PowerShell lancé par l'outil tourne caché, sans aucune fenêtre.
// Son texte arrive dans le journal du bas ; ses questions (Read-Host) s'affichent dans une petite fenêtre de Tweakium.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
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
        const string M = "§§";   // marque des lignes spéciales : §§H| (Write-Host), §§Q| (question), §§E| (erreur), §§N| (sortie d'erreur d'un programme)
        static int compteur, enCours;
        public static event Action<int> Occupation;                       // nombre de scripts en cours (sur le fil de la fenêtre)
        public static event Action<string, int> Fini;                     // titre et code de sortie d'un script terminé (fil de la fenêtre)
        public static Func<string, string, List<string>, string> RepondreAuto;  // mode test : réponse automatique aux questions

        public static string PowerShellExe { get { return Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"); } }
        public static string Dossier { get { return Path.Combine(Path.GetTempPath(), "Tweakium"); } }

        // Placé en tête de chaque script : Write-Host, Read-Host, Clear-Host et Pause passent par Tweakium.
        const string Entete =
@"$ErrorActionPreference = 'Continue'
$ProgressPreference = 'SilentlyContinue'
$ErrorView = 'CategoryView'
try { [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false) } catch { }
$OutputEncoding = New-Object System.Text.UTF8Encoding($false)
function global:Write-Host {
    param([Parameter(Position = 0, ValueFromRemainingArguments = $true)][object[]]$Object, [object]$ForegroundColor, [object]$BackgroundColor, [switch]$NoNewline, [object]$Separator = ' ')
    $t = (@($Object) | ForEach-Object { if ($_ -is [System.Collections.IEnumerable] -and -not ($_ -is [string])) { (@($_) | ForEach-Object { [string]$_ }) -join [string]$Separator } else { [string]$_ } }) -join [string]$Separator
    [Console]::Out.WriteLine('§§H|' + [string]$ForegroundColor + '|' + $t)
}
function global:Read-Host {
    param([Parameter(Position = 0, ValueFromRemainingArguments = $true)][object[]]$Prompt, [switch]$AsSecureString, [switch]$MaskInput)
    $id = [guid]::NewGuid().ToString('N')
    [Console]::Out.WriteLine('§§Q|' + $id + '|' + ((@($Prompt) | ForEach-Object { [string]$_ }) -join ' '))
    [Console]::Out.Flush()
    $f = Join-Path $env:TWEAKIUM_REPONSES ($id + '.txt')
    while (-not (Test-Path -LiteralPath $f)) { Start-Sleep -Milliseconds 150 }
    Start-Sleep -Milliseconds 50
    $r = [IO.File]::ReadAllText($f, [Text.Encoding]::UTF8)
    Remove-Item -LiteralPath $f -Force -ErrorAction SilentlyContinue
    if ($AsSecureString) { return (ConvertTo-SecureString -String $r -AsPlainText -Force) }
    return $r
}
function global:Clear-Host { }
function global:Pause { }
& {
";
        const string Pied =
@"
} 2>&1 | ForEach-Object {
    if ($_ -is [System.Management.Automation.ErrorRecord]) {
        if ([string]$_.FullyQualifiedErrorId -like 'NativeCommandError*') { [Console]::Out.WriteLine('§§N|' + $_.ToString()) }
        else { [Console]::Out.WriteLine('§§E|' + $_.ToString()) }
    } else { $_ }
} | Out-String -Stream -Width 220 | ForEach-Object { [Console]::Out.WriteLine($_) }
";

        class Tache
        {
            public string Titre, Reponses;
            public Process P;
            public readonly List<string> Contexte = new List<string>();
            public DateTime DerniereProgression = DateTime.MinValue;
            public Action<string> Sortie;
            public volatile bool Arrete;
        }

        public static void Lancer(string titre, string code) { Lancer(titre, code, null, null, null); }

        // titre : nom affiché dans le journal ; dossierTravail : dossier courant du script (null = dossier de Tweakium) ;
        // sortie : reçoit chaque ligne (fil de fond) ; fin : appelé sur le fil de la fenêtre avec le code de sortie.
        public static void Lancer(string titre, string code, string dossierTravail, Action<string> sortie, Action<int> fin)
        {
            var t = new Tache { Titre = titre, Sortie = sortie };
            string id = DateTime.Now.ToString("HHmmss") + "-" + Interlocked.Increment(ref compteur);
            string fichier;
            try
            {
                Directory.CreateDirectory(Dossier);
                fichier = Path.Combine(Dossier, "script-" + id + ".ps1");
                t.Reponses = Path.Combine(Dossier, "reponses-" + id);
                Directory.CreateDirectory(t.Reponses);
                File.WriteAllText(fichier, Entete + (code ?? "") + Pied, new UTF8Encoding(true));
            }
            catch (Exception e)
            {
                Journal.Ecrire("« " + titre + " » n'a pas pu démarrer : " + e.Message, "Erreur");
                if (fin != null) U.SurUI(delegate { fin(-1); });
                return;
            }
            Changer(1);
            Journal.Ecrire("▶ " + titre);
            var fil = new Thread(delegate ()
            {
                int codeSortie = -1;
                try
                {
                    var psi = new ProcessStartInfo(PowerShellExe, "-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"" + fichier + "\"");
                    psi.UseShellExecute = false;
                    psi.CreateNoWindow = true;
                    psi.WindowStyle = ProcessWindowStyle.Hidden;
                    psi.RedirectStandardOutput = true;
                    psi.RedirectStandardError = true;
                    psi.RedirectStandardInput = true;
                    psi.StandardOutputEncoding = Encoding.UTF8;
                    psi.StandardErrorEncoding = Encoding.UTF8;
                    psi.WorkingDirectory = !string.IsNullOrEmpty(dossierTravail) && Directory.Exists(dossierTravail) ? dossierTravail : Programme.Dossier;
                    psi.EnvironmentVariables["TWEAKIUM_REPONSES"] = t.Reponses;
                    t.P = new Process { StartInfo = psi };
                    t.P.OutputDataReceived += delegate (object s, DataReceivedEventArgs e) { Ligne(t, e.Data, false); };
                    t.P.ErrorDataReceived += delegate (object s, DataReceivedEventArgs e) { Ligne(t, e.Data, true); };
                    t.P.Start();
                    // Entrée fermée tout de suite : un programme qui attend une touche (pause…) continue au lieu de bloquer.
                    try { t.P.StandardInput.Close(); } catch { }
                    t.P.BeginOutputReadLine();
                    t.P.BeginErrorReadLine();
                    t.P.WaitForExit();
                    codeSortie = t.P.ExitCode;
                }
                catch (Exception e) { Journal.Ecrire("« " + titre + " » : " + e.Message, "Erreur"); }
                finally
                {
                    try { File.Delete(fichier); } catch { }
                    try { Directory.Delete(t.Reponses, true); } catch { }
                    if (t.Arrete) Journal.Ecrire("■ " + titre + " : arrêté.", "Attention");
                    else if (codeSortie == 0) Journal.Ecrire("✓ " + titre + " : terminé.", "OK");
                    else if (codeSortie > 0) Journal.Ecrire("✓ " + titre + " : terminé (code " + codeSortie + ").", "Attention");
                    Changer(-1);
                    int c = t.Arrete ? -2 : codeSortie;
                    U.SurUI(delegate { if (Fini != null) Fini(titre, c); if (fin != null) fin(c); });
                }
            });
            fil.IsBackground = true;
            fil.Name = "Script " + titre;
            fil.Start();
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

        static void Ligne(Tache t, string brut, bool erreur)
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
            string niveau = erreur ? "Erreur" : "Info";
            if (l.StartsWith(M + "Q|"))
            {
                string[] q = l.Substring(4).Split(new[] { '|' }, 2);
                Question(t, q[0], q.Length > 1 ? q[1] : "");
                return;
            }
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
            lock (t.Contexte)
            {
                t.Contexte.Add(l);
                if (t.Contexte.Count > 16) t.Contexte.RemoveAt(0);
            }
            if (t.Sortie != null) { try { t.Sortie(l); } catch { } }
            if (Avancement.IsMatch(l) && l.IndexOf("100", StringComparison.Ordinal) < 0)
            {
                if ((DateTime.Now - t.DerniereProgression).TotalSeconds < 5) return;
                t.DerniereProgression = DateTime.Now;
            }
            Journal.Ecrire("   " + l, niveau);
        }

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

        // Question posée par le script : fenêtre de Tweakium (le script attend la réponse dans un petit fichier).
        static void Question(Tache t, string id, string invite)
        {
            List<string> contexte;
            lock (t.Contexte) contexte = new List<string>(t.Contexte);
            string reponse = null;
            if (RepondreAuto != null) reponse = RepondreAuto(t.Titre, invite, contexte);
            else
            {
                try { Application.Current.Dispatcher.Invoke(new Action(delegate { reponse = Fenetre(t.Titre, invite, contexte); })); }
                catch (Exception e) { Programme.Trace("Question : " + e.Message); }
            }
            if (reponse == null)
            {
                t.Arrete = true;
                Arreter(t.P);
                reponse = "";
            }
            try { File.WriteAllText(Path.Combine(t.Reponses, id + ".txt"), reponse, new UTF8Encoding(false)); } catch { }
        }

        static void Arreter(Process p)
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
            sp.Children.Add(U.Texte("Le script attend une réponse.", Coul.Sous, 13, new Thickness(0, 0, 0, 10)));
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
                tb.FontSize = 12;
                tb.Foreground = Coul.P(Coul.Texte);
                tb.TextWrapping = TextWrapping.Wrap;
                tb.Text = string.Join("\n", contexte.Skip(Math.Max(0, contexte.Count - 12)).ToArray());
                cadre.Child = tb;
                sp.Children.Add(cadre);
            }
            if (!string.IsNullOrWhiteSpace(invite)) sp.Children.Add(U.Gras(invite.Trim(), Coul.Texte, 13.5));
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

        // Programme lancé caché dont on garde la sortie (nvidia-smi, mesures…). À appeler hors du fil de la fenêtre.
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
                if (!p.WaitForExit(delaiMs)) { Arreter(p); throw new TimeoutException("pas de réponse après " + (delaiMs / 1000) + " s"); }
                p.WaitForExit();
            }
            lock (lignes) return new List<string>(lignes);
        }
    }
}
