// Tweakium : clé USB « déjà réglée ».
// Tweakium, ton profil et un petit script sont copiés à la racine de la clé (dossier \Tweakium).
// Pendant l'installation, autounattend.xml les recopie sur le nouveau Windows (C:\ProgramData\Tweakium\Cle),
// retire les applis que tu avais enlevées avant la création des comptes, puis ouvre Tweakium à la première session :
// il montre ce que le profil va remettre (ApercuProfil) avant d'appliquer. Les pilotes réseau du PC peuvent aussi
// être mis dans le dossier $WinPEDriver$ de la clé, que l'installation de Windows lit toute seule.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace Tweakium
{
    public static class CleReglee
    {
        // Dossier préparé sur ce PC avant d'être copié sur la clé.
        public static string Preparation { get { return Path.Combine(Programme.Dossier, "cle"); } }
        // Dossier sur le nouveau Windows (le même chemin est écrit dans autounattend.xml par le moteur).
        public const string SurLeNouveauPc = @"C:\ProgramData\Tweakium\Cle";
        // Profil à mettre sur la clé à la place du profil actuel (chemin d'un fichier .json), rempli par un autre écran.
        public static string ProfilChoisi;
        // Vrai : à la première session, ce qui est sans risque est appliqué sans attendre de clic (Tweakium -Profil … -Auto).
        public static bool SansApercu;

        // Options de l'étape « Créer la clé » (page Réinstallation).
        public static void Options(StackPanel p)
        {
            p.Children.Add(Etapes.Sous("Après l'installation", new Thickness(0, 4, 0, 2)));
            p.Children.Add(Etapes.Option("TweakiumSurCle", "Mettre Tweakium et mes réglages sur la clé", true,
                "À ta première session sur le nouveau Windows, Tweakium s'ouvre tout seul et te montre ce que ton profil va remettre (ce qui est coché et ce qui est déjà fait sur ce PC) avant de l'appliquer. Les applis que tu as retirées de ce PC ne sont même pas installées. Tweakium est aussi posé sur ton Bureau."));
            p.Children.Add(Etapes.Option("PiloteReseau", "Ajouter les pilotes réseau de ce PC (Ethernet et Wi-Fi)", true,
                "Windows les installe pendant l'installation : tu as Internet tout de suite, même si ta carte réseau est trop récente pour Windows. Utile seulement pour réinstaller ce PC (ou un PC avec la même carte réseau)."));
        }

        // Ajouté au résumé montré avant d'effacer la clé.
        public static string Resume(bool wtg)
        {
            if (wtg) return "";
            string r = "";
            if (Etapes.O("TweakiumSurCle")) r += ", Tweakium et tes réglages sur la clé";
            if (Etapes.O("PiloteReseau")) r += ", pilotes réseau de ce PC";
            return r;
        }

        // Prépare le dossier à copier sur la clé. Renvoie son chemin, ou "" (option éteinte, Windows To Go, ou échec).
        public static string Preparer(bool wtg)
        {
            if (wtg || !Etapes.O("TweakiumSurCle")) return "";
            try
            {
                string d = Preparation;
                if (Directory.Exists(d)) Directory.Delete(d, true);
                Directory.CreateDirectory(d);
                File.Copy(Programme.Exe, Path.Combine(d, "Tweakium.exe"), true);

                // Profil : ce qui est coché + ce que Tweakium a déjà fait sur ce PC (comme « Enregistrer mon profil »).
                int reglages;
                string profil = Path.Combine(d, "profil-tweakium.json");
                if (!string.IsNullOrEmpty(ProfilChoisi) && File.Exists(ProfilChoisi))
                {
                    File.Copy(ProfilChoisi, profil, true);
                    reglages = J.L(J.Lire(J.LireFichier(profil)), "Reglages").Count;
                }
                else
                {
                    reglages = Selection.Cochees("*").Select(t => t.Id).Concat(Etat.Ids).Distinct(StringComparer.OrdinalIgnoreCase).Count();
                    if (reglages > 0 || Selection.Logiciels.Count > 0) Profils.Enregistrer(profil);
                }

                // Applis déjà retirées de ce PC par Tweakium : retirées aussi de l'image, avant la création des comptes.
                var motifs = new List<string>();
                foreach (string id in Etat.Ids)
                {
                    Reglage t;
                    if (!Cat.ParId.TryGetValue(id, out t) || string.IsNullOrEmpty(t.Appx)) continue;
                    foreach (string m in t.Appx.Split(','))
                    {
                        string x = m.Trim();
                        if (x.Length > 0 && !motifs.Contains(x, StringComparer.OrdinalIgnoreCase)) motifs.Add(x);
                    }
                }
                if (SansApercu) File.WriteAllText(Path.Combine(d, "sans-apercu.txt"), "Tweakium applique ce profil sans attendre de clic. Les réglages orange et rouges restent à confirmer.", new UTF8Encoding(true));
                if (motifs.Count > 0) File.WriteAllText(Path.Combine(d, "avant-session.ps1"), ScriptApplis(motifs), new UTF8Encoding(true));

                Journal.Ecrire("Clé « déjà réglée » : Tweakium, " + U.Pluriel(reglages, "réglage", "réglages") + (motifs.Count > 0 ? " et " + U.Pluriel(motifs.Count, "appli à ne pas installer", "applis à ne pas installer") : "") + " prêts à copier.", "OK");
                return d;
            }
            catch (Exception e)
            {
                Journal.Ecrire("Tweakium n'a pas pu être préparé pour la clé (la clé sera créée sans) : " + e.Message, "Attention");
                return "";
            }
        }

        // Script lancé par Windows pendant l'installation (passe « specialize », compte SYSTEM), avant tout compte utilisateur.
        static string ScriptApplis(List<string> motifs)
        {
            var s = new StringBuilder();
            s.AppendLine("# Tweakium : retire de Windows les applis que tu avais enlevées, avant la création des comptes.");
            s.AppendLine("$motifs = @(" + string.Join(", ", motifs.Select(m => "'" + m.Replace("'", "''") + "'").ToArray()) + ")");
            s.AppendLine("$journal = Join-Path $PSScriptRoot 'avant-session.log'");
            s.AppendLine("foreach ($p in @(Get-AppxProvisionedPackage -Online -ErrorAction SilentlyContinue)) {");
            s.AppendLine("    foreach ($m in $motifs) {");
            s.AppendLine("        if ($p.DisplayName -notlike $m) { continue }");
            s.AppendLine("        try { Remove-AppxProvisionedPackage -Online -PackageName $p.PackageName -ErrorAction Stop | Out-Null; Add-Content -LiteralPath $journal -Value ('Retirée : ' + $p.DisplayName) }");
            s.AppendLine("        catch { Add-Content -LiteralPath $journal -Value ('Pas retirée : ' + $p.DisplayName + ' : ' + $_.Exception.Message) }");
            s.AppendLine("        break");
            s.AppendLine("    }");
            s.AppendLine("}");
            return s.ToString().Replace("\r\n", "\n").Replace("\n", "\r\n");
        }

        // Tweakium lancé depuis la clé à la première session : une copie sur le Bureau, pour la suite.
        public static void CopierSurBureau()
        {
            try
            {
                string ici = Path.GetDirectoryName(Programme.Exe ?? "");
                if (!string.Equals(ici, SurLeNouveauPc, StringComparison.OrdinalIgnoreCase)) return;
                string bureau = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Tweakium.exe");
                if (!File.Exists(bureau)) File.Copy(Programme.Exe, bureau);
            }
            catch { }
        }
    }
}
