// Tweakium : page « Espace disque », ce que sont les dossiers connus de Windows et ce qui ne se supprime pas à la main.
// Rien n'est jamais supprimé d'office : la personne choisit un élément, lit la question, et il part dans la Corbeille.
// Sont refusés : Windows, les logiciels installés (ils ont leur désinstalleur), les dossiers personnels eux-mêmes, les liens,
// et tout dossier qui contient l'un d'eux.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace Tweakium
{
    // Ce que Tweakium sait d'un fichier ou d'un dossier.
    public class InfoEspace
    {
        public string Texte;            // une phrase : ce que c'est (null : rien de particulier)
        public bool Protege;            // ne se supprime pas d'ici
        public string Niveau = "S";     // risque si on le supprime : « S » ou « A »
        public string Page, Bouton;     // la page de Tweakium qui s'en occupe, et le texte du bouton
    }

    public static class ReglesEspace
    {
        const string VersNettoyage = "Ouvrir Nettoyage", VersDesinstaller = "Ouvrir Désinstaller", VersAlimentation = "Ouvrir Alimentation et démarrage";

        static InfoEspace P(string texte) { return new InfoEspace { Texte = texte, Protege = true }; }
        static InfoEspace P(string texte, string page, string bouton) { return new InfoEspace { Texte = texte, Protege = true, Page = page, Bouton = bouton }; }
        static InfoEspace A(string texte) { return new InfoEspace { Texte = texte, Niveau = "A" }; }

        const string TexteWindows = "Windows en a besoin : ne le supprime pas à la main.";
        const string TexteLogiciels = "Des logiciels installés : enlève-les avec leur désinstalleur, pas à la main.";
        const string TexteSteam = "Des jeux Steam : désinstalle-les depuis Steam, il garde le compte de ce qui est installé.";

        // À la racine de n'importe quel disque.
        static readonly Dictionary<string, InfoEspace> racines = new Dictionary<string, InfoEspace>(StringComparer.OrdinalIgnoreCase)
        {
            { "$Recycle.Bin", P("La Corbeille : ce que tu as supprimé prend encore de la place tant qu'elle n'est pas vidée.") },
            { "System Volume Information", P("Les points de restauration et les copies que Windows garde pour revenir en arrière.") },
            { "pagefile.sys", P("La mémoire virtuelle : de la place que Windows utilise quand la mémoire est pleine. Il la recrée toujours.") },
            { "swapfile.sys", P("La mémoire virtuelle des applis du Microsoft Store. Windows la recrée toujours.") },
            { "hiberfil.sys", P("La copie de la mémoire pour la veille prolongée et le démarrage rapide. Elle part quand tu coupes la veille prolongée.", "Alimentation et démarrage", VersAlimentation) },
            { "Recovery", P("L'outil de réparation de Windows, celui qui démarre quand Windows ne démarre plus.") },
            { "Boot", P(TexteWindows) }, { "EFI", P(TexteWindows) }, { "bootmgr", P(TexteWindows) }, { "BOOTNXT", P(TexteWindows) }, { "BOOTSECT.BAK", P(TexteWindows) },
            { "DumpStack.log", P(TexteWindows) }, { "DumpStack.log.tmp", P(TexteWindows) }, { "Config.Msi", P(TexteWindows) }, { "OneDriveTemp", P(TexteWindows) },
            { "Documents and Settings", P(TexteWindows) }, { "$WinREAgent", P(TexteWindows) }, { "$GetCurrent", P(TexteWindows) }, { "$SysReset", P(TexteWindows) },
            { "$Windows.~BT", P("Les fichiers d'une mise à jour de Windows. La page Nettoyage les enlève proprement.", "Nettoyage", VersNettoyage) },
            { "$Windows.~WS", P("Les fichiers d'une mise à jour de Windows. La page Nettoyage les enlève proprement.", "Nettoyage", VersNettoyage) },
            { "Windows.old", P("Ton ancien Windows, gardé pour revenir en arrière. La page Nettoyage l'enlève proprement.", "Nettoyage", VersNettoyage) },
            { "WindowsApps", P("Des applis du Microsoft Store : enlève-les avec leur désinstalleur.", "Désinstaller", VersDesinstaller) },
            { "XboxGames", P("Des jeux de l'appli Xbox : désinstalle-les depuis l'appli Xbox.") }
        };
        // Dans le dossier de Windows.
        static readonly Dictionary<string, InfoEspace> windows = new Dictionary<string, InfoEspace>(StringComparer.OrdinalIgnoreCase)
        {
            { "", P("Windows lui-même. La page Nettoyage sait ce qu'on peut y enlever sans risque.", "Nettoyage", VersNettoyage) },
            { "WinSxS", P("Les composants de Windows, gardés pour les mises à jour. La page Nettoyage enlève les vieilles versions.", "Nettoyage", VersNettoyage) },
            { "Installer", P("Ce qui sert à réparer, mettre à jour et désinstaller tes logiciels.") },
            { "SoftwareDistribution", P("Les mises à jour de Windows téléchargées. La page Nettoyage les enlève proprement.", "Nettoyage", VersNettoyage) },
            { "Temp", P("Des fichiers temporaires. La page Nettoyage enlève ceux qui ne servent plus.", "Nettoyage", VersNettoyage) },
            { "System32\\DriverStore", P("Les pilotes de tes appareils, anciens et actuels. La page Nettoyage enlève les anciens.", "Nettoyage", VersNettoyage) }
        };
        static readonly InfoEspace dansWindows = P(TexteWindows);
        static readonly InfoEspace interne = P("Les fichiers internes du disque (table des fichiers, journal), tenus par Windows.");
        static readonly InfoEspace lien = P("Un raccourci vers un autre dossier : il ne prend pas de place.");
        static readonly InfoEspace logiciels = P(TexteLogiciels, "Désinstaller", VersDesinstaller);
        static readonly InfoEspace steam = P(TexteSteam);
        static readonly InfoEspace contient = P("Un dossier dont Windows ou tes logiciels ont besoin se trouve dedans : ouvre-le et choisis à l'intérieur.");
        static readonly InfoEspace commun = P("Les données communes de tes logiciels.");
        static readonly InfoEspace corbeilleDedans = P("Déjà dans la Corbeille : vide-la pour récupérer la place.");

        static readonly string[] personnels = { "Desktop", "Documents", "Downloads", "Pictures", "Music", "Videos", "Favorites", "Contacts", "Links", "Searches", "Saved Games", "3D Objects" };

        public static InfoEspace De(ArbreDisque a, int i)
        {
            if (i == a.R) return new InfoEspace { Protege = true };
            if (a.EstInterne(i)) return interne;
            string chemin = a.Chemin(i);
            // Dans un dossier interne ($Extend) : pareil.
            for (int p = a.Parent(i); p >= 0; p = a.Parent(p)) if (a.EstInterne(p)) return interne;
            if (a.EstLien(i)) return lien;
            return De(chemin, a.EstDossier(i));
        }

        // Dans quel dossier est ce chemin : null s'il n'y est pas, sinon ce qui reste (vide : c'est ce dossier).
        static string Reste(string chemin, string dossier)
        {
            if (string.IsNullOrEmpty(dossier) || !chemin.StartsWith(dossier, StringComparison.OrdinalIgnoreCase)) return null;
            if (chemin.Length == dossier.Length) return "";
            return chemin[dossier.Length] == '\\' ? chemin.Substring(dossier.Length + 1) : null;
        }
        static string Special(Environment.SpecialFolder f) { try { return Environment.GetFolderPath(f).TrimEnd('\\'); } catch { return ""; } }

        public static InfoEspace De(string chemin, bool dossier)
        {
            chemin = chemin.TrimEnd('\\');
            if (chemin.Length < 4 || chemin[1] != ':') return new InfoEspace { Protege = true };   // « C: », ou un chemin inattendu
            string[] m = chemin.Substring(3).Split('\\');
            string dernier = m[m.Length - 1];
            InfoEspace r;
            if (racines.TryGetValue(m[0], out r))
            {
                if (m.Length == 1) return r;
                return string.Equals(m[0], "$Recycle.Bin", StringComparison.OrdinalIgnoreCase) ? corbeilleDedans : r;
            }
            string reste = Reste(chemin, Special(Environment.SpecialFolder.Windows));
            if (reste != null) return windows.TryGetValue(reste, out r) ? r : dansWindows;
            // Jeux Steam, sur n'importe quel disque (avant « Program Files » : Steam s'y installe).
            if (m.Any(x => string.Equals(x, "steamapps", StringComparison.OrdinalIgnoreCase))) return steam;
            foreach (var pf in new[] { Special(Environment.SpecialFolder.ProgramFiles), Special(Environment.SpecialFolder.ProgramFilesX86), Environment.GetEnvironmentVariable("ProgramW6432") })
                if (Reste(chemin, (pf ?? "").TrimEnd('\\')) != null) return logiciels;

            reste = Reste(chemin, Special(Environment.SpecialFolder.CommonApplicationData));
            if (reste != null)
            {
                string un = reste.Split('\\')[0];
                if (reste.Length == 0) return commun;
                if (new[] { "Microsoft", "Packages", "Package Cache", "Tweakium", "ssh" }.Contains(un, StringComparer.OrdinalIgnoreCase)) return dansWindows;
                return A("Les données d'un logiciel : il peut perdre ses réglages ou ne plus marcher.");
            }

            string profil = Special(Environment.SpecialFolder.UserProfile);
            string tous = profil.Length > 0 ? Path.GetDirectoryName(profil) : null;     // « C:\Users »
            reste = Reste(chemin, tous);
            if (reste != null)
            {
                if (reste.Length == 0) return P("Les dossiers de chaque personne qui utilise ce PC : ouvre-les pour voir ce qui prend de la place.");
                string[] u = reste.Split('\\');
                if (u.Length > 1 && new[] { "Default", "Default User", "All Users" }.Contains(u[0], StringComparer.OrdinalIgnoreCase)) return dansWindows;
                if (u.Length == 1) return P("Un dossier personnel : ouvre-le pour voir ce qui prend de la place.");
                if (u.Length == 2 && u[1].StartsWith("NTUSER", StringComparison.OrdinalIgnoreCase)) return dansWindows;
                if (u.Length == 2 && personnels.Contains(u[1], StringComparer.OrdinalIgnoreCase)) return P("Un dossier personnel : ouvre-le pour voir ce qui prend de la place.");
                if (string.Equals(u[1], "AppData", StringComparison.OrdinalIgnoreCase))
                {
                    if (u.Length <= 3) return P("Les réglages, caches et données de tes logiciels. La page Nettoyage enlève les caches.", "Nettoyage", VersNettoyage);
                    if (string.Equals(u[3], "Temp", StringComparison.OrdinalIgnoreCase)) return P("Des fichiers temporaires. La page Nettoyage enlève ceux qui ne servent plus.", "Nettoyage", VersNettoyage);
                    if (u.Length == 4 && string.Equals(u[3], "Packages", StringComparison.OrdinalIgnoreCase)) return P("Les données des applis du Microsoft Store.");
                    if (string.Equals(u[3], "Microsoft", StringComparison.OrdinalIgnoreCase) && (u.Length == 4 || u.Length <= 5 && string.Equals(u[4], "Windows", StringComparison.OrdinalIgnoreCase))) return dansWindows;
                    if (Contient(chemin)) return contient;
                    return A("Les données d'un logiciel : il peut perdre ses réglages ou ne plus marcher.");
                }
            }
            // Windows, un dossier personnel déplacé sur un autre disque ou Tweakium lui-même, dedans.
            if (Contient(chemin)) return contient;
            // Synchronisé : supprimé ici, c'est supprimé partout.
            if (m.Any(x => x.StartsWith("OneDrive", StringComparison.OrdinalIgnoreCase))) return A("Dans OneDrive : supprimé ici, c'est aussi supprimé en ligne et sur tes autres appareils.");
            return new InfoEspace();
        }

        [DllImport("shell32.dll")]
        static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid dossier, uint options, IntPtr jeton, out IntPtr chemin);
        static List<string> essentiels;
        // Dossiers dont Windows se sert, là où ils sont vraiment (Documents ou Téléchargements peuvent être sur un autre disque).
        static List<string> Essentiels()
        {
            if (essentiels != null) return essentiels;
            var l = new List<string>();
            foreach (var f in new[] { Environment.SpecialFolder.Windows, Environment.SpecialFolder.System, Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86,
                                      Environment.SpecialFolder.CommonApplicationData, Environment.SpecialFolder.UserProfile, Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.MyDocuments,
                                      Environment.SpecialFolder.MyPictures, Environment.SpecialFolder.MyMusic, Environment.SpecialFolder.MyVideos, Environment.SpecialFolder.ApplicationData,
                                      Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolder.CommonDesktopDirectory, Environment.SpecialFolder.CommonDocuments })
                l.Add(Special(f));
            IntPtr p = IntPtr.Zero;
            try
            {
                if (SHGetKnownFolderPath(new Guid("374DE290-123F-4565-9164-39C4925E467B"), 0, IntPtr.Zero, out p) == 0) l.Add(Marshal.PtrToStringUni(p));   // Téléchargements
            }
            catch { }
            finally { if (p != IntPtr.Zero) Marshal.FreeCoTaskMem(p); }
            l.Add(Programme.Exe);
            essentiels = l.Where(x => !string.IsNullOrEmpty(x)).Select(x => x.TrimEnd('\\')).ToList();
            return essentiels;
        }
        static bool Contient(string chemin) { return Essentiels().Any(e => Reste(e, chemin) != null); }

        // ===================== Suppression =====================
        // Vers la Corbeille (pour de bon sur une clé USB, qui n'en a pas : la question le dit). null : c'est fait ; sinon pourquoi
        // non. À lancer hors du fil de l'interface.
        public static string Supprimer(string chemin, bool dossier)
        {
            // Relu juste avant : la liste peut dater, et la règle ne dépend pas de ce que la page affiche.
            if (De(chemin, dossier).Protege) return "protégé par Tweakium";
            if (dossier ? !Directory.Exists(chemin) : !File.Exists(chemin)) return "déjà parti : analyse à nouveau";
            if ((File.GetAttributes(chemin) & FileAttributes.ReparsePoint) != 0 && dossier && EstJonction(chemin)) return "c'est un raccourci vers un autre dossier";
            if (chemin.Length > 258) return "chemin trop long pour la Corbeille de Windows";
            return Restes.VersCorbeille(chemin);
        }
        static bool EstJonction(string chemin)
        {
            try { return new DirectoryInfo(chemin).Attributes.HasFlag(FileAttributes.ReparsePoint) && !new DirectoryInfo(chemin).Attributes.HasFlag((FileAttributes)0x400000); }
            catch { return true; }
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SHEmptyRecycleBin(IntPtr fenetre, string racine, uint options);
        // La Corbeille d'un seul disque, sans question ni son (la question est posée par la page).
        public static bool ViderCorbeille(string racine)
        {
            int r = SHEmptyRecycleBin(IntPtr.Zero, racine, 7);
            return r == 0 || r == unchecked((int)0x8000FFFF);      // déjà vide
        }
    }
}
