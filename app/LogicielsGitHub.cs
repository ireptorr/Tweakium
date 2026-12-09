// Tweakium : logiciels de la page Installer qui ne sont pas dans winget mais publiés sur GitHub (ScreenApp).
// Leur identifiant dans le catalogue est « github:propriétaire/dépôt » (comme « msstore:… » pour le Microsoft Store).
// - Seuls les dépôts de la liste Paquets peuvent être installés ainsi : un profil importé ne fait jamais rien télécharger d'autre.
// - Installation : la dernière version publiée du dépôt (releases/latest). Le fichier d'installation doit venir des versions de
//   CE dépôt, avoir la taille et l'empreinte SHA-256 données par GitHub et porter le nom du produit, sinon il n'est pas lancé.
//   Il arrive dans C:\ProgramData\Tweakium (réservé aux administrateurs), reste verrouillé en écriture jusqu'à la fin, est
//   lancé sans fenêtre ni question, puis effacé.
// - Tout se fait ici, en C# : jamais un script PowerShell qui télécharge puis lance un .exe (schéma que les antivirus surveillent).
// - Désinstallation : le désinstalleur inscrit dans « Programmes et fonctionnalités », sans fenêtre lui aussi.
// Les phrases des erreurs sont en français : le journal les traduit en les affichant.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

namespace Tweakium
{
    public static class LogicielsGitHub
    {
        public const string Prefixe = "github:";
        public const string TitreInstallation = "Installation (GitHub)";
        public const string TitreDesinstallation = "Désinstallation (GitHub)";

        // Motif : nom du fichier d'installation dans la version publiée ; Produit : nom du produit écrit dans ce fichier ;
        // Cle : sa clé dans « Programmes et fonctionnalités » ; ArgsInstall / ArgsDesinstall : sans fenêtre ni question.
        public class Paquet { public string Nom, Depot, Motif, Produit, Cle, ArgsInstall, ArgsDesinstall; }
        static readonly Paquet[] Paquets =
        {
            // ScreenApp (capture d'écran) : installateur NSIS, pour l'utilisateur seulement (%LOCALAPPDATA%\Programs\ScreenApp).
            new Paquet { Nom = "ScreenApp", Depot = "ireptorr/ScreenApp", Motif = @"^ScreenApp-Setup-\d+(\.\d+)*\.exe$", Produit = "ScreenApp",
                         Cle = "ScreenApp", ArgsInstall = "/S", ArgsDesinstall = "/S" }
        };

        public class Publiee { public string Numero, Fichier, Url, Sha256; public long Taille; }

        static int enCours;

        public static bool Est(string id) { return id != null && id.StartsWith(Prefixe, StringComparison.OrdinalIgnoreCase); }

        static Paquet Trouver(string id)
        {
            if (!Est(id)) return null;
            string d = id.Substring(Prefixe.Length);
            return Paquets.FirstOrDefault(p => string.Equals(p.Depot, d, StringComparison.OrdinalIgnoreCase));
        }

        public static string Depot(string id) { var p = Trouver(id); return p == null ? null : p.Depot; }

        // Ligne de la question « Installer… ? » : le nom, et d'où il vient.
        public static string Libelle(string id) { var p = Trouver(id); return (p == null ? id : p.Nom) + " (GitHub)"; }

        // Déjà installé : sa clé est dans « Programmes et fonctionnalités » (compte de l'utilisateur ou tout le PC).
        public static bool Installe(string id)
        {
            var p = Trouver(id);
            return p != null && LireCle(p) != null;
        }

        // Installe (ou désinstalle) l'un après l'autre, sur un fil de fond, avec sa barre sur la page Installer.
        public static void Lancer(IList<string> ids, bool installer)
        {
            string titre = installer ? TitreInstallation : TitreDesinstallation;
            var paquets = new List<Paquet>();
            foreach (string id in ids)
            {
                var p = Trouver(id);
                if (p == null) Journal.Ecrire("Pas dans le catalogue de Tweakium, ignoré : " + id, "Attention");
                else if (!paquets.Contains(p)) paquets.Add(p);
            }
            if (paquets.Count == 0) return;
            if (Programme.Simulation)
            {
                Journal.Ecrire("(simulation) « " + titre + " » non lancé : cette action modifie Windows. Relance sans simulation pour la faire vraiment.", "Attention");
                return;
            }
            if (Interlocked.CompareExchange(ref enCours, 1, 0) != 0) { Journal.Ecrire(titre + " : déjà en cours, attends la fin.", "Attention"); return; }
            var op = Progression.Commencer(titre, null, null, null);
            U.Fond(delegate
            {
                int ok = 0;
                try
                {
                    foreach (var p in paquets)
                    {
                        try
                        {
                            Journal.Ecrire(installer ? Installer(p, op) : Desinstaller(p, op), "OK");
                            ok++;
                        }
                        catch (Exception e)
                        {
                            Programme.Trace(titre + ", " + p.Nom + " : " + e);
                            Journal.Ecrire((installer ? "Pas installé : " : "Pas désinstallé : ") + p.Nom + " (" + e.Message + ")", "Erreur");
                        }
                    }
                }
                finally
                {
                    bool tout = ok == paquets.Count;
                    Progression.Finir(op, tout ? 1 : ok > 0 ? 3 : 2, tout ? "Terminé" : ok > 0 ? "Terminé, avec des erreurs" : "Pas terminé");
                    Interlocked.Exchange(ref enCours, 0);
                }
            }, null);
        }

        // Dernière version publiée (GitHub ne donne jamais ici les pré-publications ni les brouillons), avec les vérifications
        // qui ne demandent pas le fichier : il vient des versions de ce dépôt et GitHub donne son empreinte.
        public static Publiee Lire(Paquet p)
        {
            object r = J.Lire(Web.Texte("https://api.github.com/repos/" + p.Depot + "/releases/latest", 20000, "Tweakium"));
            var v = new Publiee { Numero = J.S(r, "tag_name").TrimStart('v', 'V') };
            foreach (object a in J.A(r, "assets"))
            {
                string nom = J.S(a, "name");
                if (!Regex.IsMatch(nom, p.Motif, RegexOptions.IgnoreCase)) continue;
                v.Fichier = nom;
                v.Url = J.S(a, "browser_download_url");
                string d = J.S(a, "digest");
                if (d.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)) v.Sha256 = d.Substring(7).ToLowerInvariant();
                v.Taille = (long)J.N(a, "size");
                break;
            }
            if (string.IsNullOrEmpty(v.Url)) throw new Exception("GitHub n'a pas donné le fichier d'installation de " + p.Nom + ".");
            if (!v.Url.StartsWith("https://github.com/" + p.Depot + "/releases/download/", StringComparison.OrdinalIgnoreCase))
                throw new Exception("Le fichier d'installation de " + p.Nom + " ne vient pas de son dépôt GitHub.");
            if (string.IsNullOrEmpty(v.Sha256) || !Regex.IsMatch(v.Sha256, "^[0-9a-f]{64}$"))
                throw new Exception("GitHub n'a pas donné l'empreinte de ce fichier : installation refusée par prudence.");
            return v;
        }

        // Renvoie la phrase du journal ; une exception dit ce qui n'a pas marché.
        static string Installer(Paquet p, Operation op)
        {
            Progression.Indetermine(op);
            Progression.Etape(op, p.Nom + " : recherche de la dernière version sur GitHub…");
            var v = Lire(p);
            string dossier = Path.Combine(Programme.Dossier, "github");
            Directory.CreateDirectory(dossier);
            string fichier = Path.Combine(dossier, v.Fichier);   // nom déjà vérifié par le motif : aucun « \ » ni « .. »
            try
            {
                Progression.Etape(op, "Téléchargement de " + p.Nom + " " + v.Numero + "…");
                Progression.Telecharger(v.Url, fichier, op);
                // Ouvert en lecture seule et partagé en lecture seulement : plus personne ne peut le modifier ni le remplacer
                // entre la vérification et la fin de l'installation.
                using (var verrou = new FileStream(fichier, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    if (v.Taille > 0 && verrou.Length != v.Taille) throw new Exception("Le fichier reçu est incomplet.");
                    string h;
                    using (var sha = SHA256.Create()) h = Hex(sha.ComputeHash(verrou));
                    if (!string.Equals(h, v.Sha256, StringComparison.OrdinalIgnoreCase))
                        throw new Exception("Le fichier reçu ne correspond pas à celui publié sur GitHub (empreinte SHA-256 différente).");
                    string produit = (FileVersionInfo.GetVersionInfo(fichier).ProductName ?? "").Trim();
                    if (!string.Equals(produit, p.Produit, StringComparison.Ordinal)) throw new Exception("Le fichier reçu n'est pas l'installation de " + p.Nom + ".");
                    Progression.Indetermine(op);
                    Progression.Etape(op, "Installation de " + p.Nom + " " + v.Numero + "…");
                    int code = Executer(fichier, p.ArgsInstall, 300000);
                    if (code == -1) throw new Exception("L'installation n'a pas fini au bout de 5 minutes.");
                    if (code != 0) throw new Exception("L'installation s'est arrêtée avec le code " + code + ".");
                }
                string[] cle = LireCle(p);
                if (cle == null) throw new Exception("Introuvable dans « Programmes et fonctionnalités » après l'installation.");
                Programme.Trace("GitHub : " + p.Nom + " " + v.Numero + " installé (" + v.Url + ", SHA-256 " + v.Sha256 + ")");
                return "Installé : " + p.Nom + " " + (cle[1].Length > 0 ? cle[1] : v.Numero);
            }
            finally
            {
                foreach (string f in new[] { fichier, fichier + ".part" })
                    try { if (File.Exists(f)) File.Delete(f); } catch { }
            }
        }

        static string Desinstaller(Paquet p, Operation op)
        {
            Progression.Indetermine(op);
            Progression.Etape(op, "Désinstallation de " + p.Nom + "…");
            string[] cle = LireCle(p);
            if (cle == null || cle[0].Length == 0) throw new Exception(p.Nom + " n'est pas installé sur ce PC.");
            string exe, args;
            Separer(cle[0], out exe, out args);
            if (!File.Exists(exe)) throw new Exception("Désinstalleur introuvable : " + exe);
            int code = Executer(exe, (args + " " + p.ArgsDesinstall).Trim(), 120000);
            // Un désinstalleur NSIS se recopie dans le dossier temporaire et rend la main tout de suite : on attend que sa clé
            // quitte « Programmes et fonctionnalités » (2 minutes au plus).
            var sw = Stopwatch.StartNew();
            while (LireCle(p) != null && sw.ElapsedMilliseconds < 120000) Thread.Sleep(500);
            if (LireCle(p) != null)
                throw new Exception(code == 0 || code == -1 ? "Le désinstalleur n'a pas fini au bout de 2 minutes." : "Le désinstalleur s'est arrêté avec le code " + code + ".");
            return "Désinstallé : " + p.Nom;
        }

        // { commande de désinstallation, version } lues dans sa clé (compte de l'utilisateur, puis tout le PC), null si absente.
        static string[] LireCle(Paquet p)
        {
            foreach (var ruche in new[] { RegistryHive.CurrentUser, RegistryHive.LocalMachine })
                foreach (var vue in new[] { RegistryView.Registry64, RegistryView.Registry32 })
                {
                    try
                    {
                        using (var b = RegistryKey.OpenBaseKey(ruche, vue))
                        using (var k = b.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + p.Cle))
                        {
                            if (k == null) continue;
                            return new[] { Convert.ToString(k.GetValue("UninstallString"), CultureInfo.InvariantCulture) ?? "",
                                           (Convert.ToString(k.GetValue("DisplayVersion"), CultureInfo.InvariantCulture) ?? "").Trim() };
                        }
                    }
                    catch { }
                }
            return null;
        }

        // « "C:\…\Desinstaller.exe" /x » → le programme et ses arguments.
        static void Separer(string ligne, out string exe, out string args)
        {
            ligne = Environment.ExpandEnvironmentVariables(ligne.Trim());
            if (ligne.StartsWith("\""))
            {
                int f = ligne.IndexOf('"', 1);
                exe = f > 0 ? ligne.Substring(1, f - 1) : ligne.Trim('"');
                args = f > 0 ? ligne.Substring(f + 1).Trim() : "";
                return;
            }
            int i = ligne.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
            exe = i > 0 ? ligne.Substring(0, i + 4) : ligne;
            args = i > 0 ? ligne.Substring(i + 4).Trim() : "";
        }

        // Lance un programme sans fenêtre et attend sa fin : son code de sortie, ou -1 s'il n'a pas fini à temps.
        static int Executer(string exe, string args, int delai)
        {
            var psi = new ProcessStartInfo(exe, args ?? "");
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.WorkingDirectory = Path.GetDirectoryName(exe);
            using (var pr = Process.Start(psi))
            {
                if (!pr.WaitForExit(delai)) return -1;
                return pr.ExitCode;
            }
        }

        static string Hex(byte[] b)
        {
            var sb = new StringBuilder(b.Length * 2);
            foreach (byte x in b) sb.Append(x.ToString("x2", CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        // ----- Auto-test -----
        // Chaque logiciel est dans le catalogue et sa dernière version se lit (fichier, taille, empreinte), SANS la télécharger :
        // un téléchargement compterait dans le badge « downloads » du dépôt. Sur GitHub Actions avec TWEAKIUM_ESSAI_GITHUB=yes
        // (workflow « Test Tweakium », entrée github) : vraie installation puis vraie désinstallation sur la machine de test.
        public static void Essai(Action<bool, string> verifier, Action<string> ecrire)
        {
            foreach (var p in Paquets)
            {
                string id = Prefixe + p.Depot;
                var a = Cat.Logiciels.FirstOrDefault(x => string.Equals(x.Winget, id, StringComparison.OrdinalIgnoreCase));
                verifier(a != null && !string.IsNullOrEmpty(a.Description) && IconesSites.Logo(a.Lien, a.Winget) != null,
                         "GitHub : " + p.Nom + " est sur la page Installer, avec sa phrase et son logo");
                try
                {
                    var v = Lire(p);
                    verifier(v.Numero.Length > 0 && v.Taille > 0, "GitHub : dernière version de " + p.Nom + " lue : " + v.Numero + ", " + v.Fichier + " (" + v.Taille + " octets, SHA-256 " + v.Sha256.Substring(0, 12) + "…)");
                }
                catch (WebException e) { ecrire("INFO    GitHub : dernière version de " + p.Nom + " pas lue (réseau ou limite de GitHub) : " + e.Message); }
                catch (Exception e) { verifier(false, "GitHub : dernière version de " + p.Nom + " : " + e.Message); }
            }
            if (!string.Equals(Environment.GetEnvironmentVariable("TWEAKIUM_ESSAI_GITHUB"), "yes", StringComparison.OrdinalIgnoreCase)
                || !string.Equals(Environment.GetEnvironmentVariable("GITHUB_ACTIONS"), "true", StringComparison.OrdinalIgnoreCase)) return;
            foreach (var p in Paquets)
            {
                string id = Prefixe + p.Depot;
                var sw = Stopwatch.StartNew();
                var op = Progression.Commencer(TitreInstallation, null, null, null);
                string r;
                try { r = Installer(p, op); Progression.Finir(op, 1, "Terminé"); }
                catch (Exception e) { r = "erreur : " + e.Message; Progression.Finir(op, 2, "Pas terminé"); }
                string[] cle = LireCle(p);
                ecrire("INFO    GitHub : vraie installation de " + p.Nom + " en " + (int)sw.Elapsed.TotalSeconds + " s : " + r + (cle != null ? " | désinstalleur : " + cle[0] : ""));
                verifier(Installe(id) && r.StartsWith("Installé"), "GitHub : " + p.Nom + " vraiment installé (sa clé est dans « Programmes et fonctionnalités »)");
                if (!Installe(id)) continue;
                sw.Restart();
                op = Progression.Commencer(TitreDesinstallation, null, null, null);
                try { r = Desinstaller(p, op); Progression.Finir(op, 1, "Terminé"); }
                catch (Exception e) { r = "erreur : " + e.Message; Progression.Finir(op, 2, "Pas terminé"); }
                ecrire("INFO    GitHub : vraie désinstallation de " + p.Nom + " en " + (int)sw.Elapsed.TotalSeconds + " s : " + r);
                verifier(!Installe(id) && r.StartsWith("Désinstallé"), "GitHub : " + p.Nom + " vraiment désinstallé");
            }
        }
    }
}
