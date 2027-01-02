// Tweakium : nettoyage des fichiers inutiles (page Nettoyage et tuile « Nettoyer le PC » de l'Accueil).
// Les règles viennent de Winapp2.ini (projet Winapp2, CC BY-SA 4.0) et de Winsys.ini / Winsys2.ini (FluentCleaner, MIT),
// intégrés tels quels dans l'exe (engine\nettoyage). Le moteur est écrit ici : rien de FluentCleaner n'est lancé.
// - Lire : le format Winapp2 (FileKey, ExcludeKey, Detect, DetectFile, Warning, Default, VolumeCache) ; RegKey est ignoré :
//   Tweakium ne nettoie jamais le registre ;
// - Politique : ce que Tweakium montre, le risque de chaque ligne (Sans risque / Prudence / Risqué), ce qui part et ce qui
//   se passe après, en clair. Les mots de passe, cookies, historique, sessions et formulaires des navigateurs ne sont
//   jamais montrés, et leurs fichiers ne sont jamais touchés, même par une autre règle. Coché d'office comme dans
//   FluentCleaner (Default de Winapp2, la corbeille comprise), sauf les lignes rouges, celles que Winapp2 avertit et les
//   rapports de plantage de Windows (la page Diagnostic s'en sert) ;
// - Analyser : plusieurs règles à la fois (le disque répond plus vite), les nettoyeurs de Windows un par un à côté ;
// - Protege / Sensible : dossiers jamais touchés (Documents, Images, Bureau, Téléchargements, OneDrive, Defender, journaux
//   d'événements, dossier de Tweakium…) ;
// - AppliOuverte / Effacer : rien n'est effacé dans le dossier d'une appli ouverte (Chrome, Edge, Firefox, Discord… : leur
//   fichier « lockfile » ou « parent.lock » est tenu), ni un fichier qu'une appli tient ouvert, même en le laissant effaçable.
//   Le 08/12/2026, vider le cache de Chrome pendant qu'il tournait l'a laissé écrire dans un dossier disparu : pages sans
//   CSS ni images jusqu'à sa relance ;
// - Gestionnaires : les nettoyeurs de Windows (ceux du « Nettoyage de disque ») appelés directement par COM, chacun avec
//   un temps maximum. Plus de cleanmgr.exe : il restait bloqué sur les rapports d'erreurs quand leur service est coupé.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Windows;
using Microsoft.Win32;

namespace Tweakium
{
    public class CleFichier
    {
        public string Chemin;           // dossier, variables encore là (%LocalAppData%…), jokers permis
        public string[] Motifs;         // noms de fichiers (jokers), « * » = tout
        public bool Recurse, RetirerDossiers;
        public string Brut;
    }

    public class ExclusionNettoyage
    {
        public bool Chemin;             // PATH : tout ce qui est sous ce dossier ; FILE : ce dossier seulement
        public string Dossier, Motif;
    }

    public class RegleNettoyage
    {
        public string Id, Nom, Source, Section, Avertissement, Gestionnaire;
        public int LangSecRef;
        public bool DefautIni = true;
        public readonly List<string> Detect = new List<string>(), DetectFile = new List<string>();
        public readonly List<CleFichier> Fichiers = new List<CleFichier>();
        public readonly List<ExclusionNettoyage> Exclusions = new List<ExclusionNettoyage>();
        // Fixé par la politique de Tweakium :
        public string Categorie, Appli, Nature, Explication, Consequence, Niveau = "S", Pourquoi;
        public bool Masquee, ParDefaut, Recents;
        public bool Detectee;
        public AnalyseNettoyage Analyse;
        public string Titre { get { return string.IsNullOrEmpty(Appli) ? Nom : Appli; } }
    }

    public class AnalyseNettoyage
    {
        public long Octets;             // -1 : taille inconnue (nettoyeur de Windows trop long)
        public int Fichiers, EnCours;
        public readonly Dictionary<string, long[]> Dossiers = new Dictionary<string, long[]>(StringComparer.OrdinalIgnoreCase);   // dossier -> { octets, fichiers }
        public readonly List<string> Exemples = new List<string>();          // les premiers fichiers trouvés (chemin complet)
        public readonly List<long> TaillesExemples = new List<long>();
        public long Millisecondes;      // temps de l'analyse de cette règle
        public string Erreur;
        public const int MaxExemples = 300;
    }

    public class BilanNettoyage
    {
        public long Octets;
        public int Fichiers, EnCours, Refuses, Regles;
        public readonly List<string> Erreurs = new List<string>();
        public readonly List<string> Ouvertes = new List<string>();   // applis ouvertes pendant le nettoyage : leurs fichiers n'ont pas été touchés
        public bool Arrete;
    }

    public static class Nettoyage
    {
        public const string Cle = "Nettoyage";                // page, et clé de son opération
        public const string CleTuile = "Nettoyage du PC";     // opération de la tuile de l'Accueil
        public const string Couleur = Teinte.Azur, Glyphe = "EA99";
        static readonly object verrou = new object();
        static List<RegleNettoyage> regles;
        static volatile bool enCours;
        public static bool EnCours { get { return enCours; } }

        // ===================== Lecture des règles =====================
        public static List<RegleNettoyage> Lire(string texte, string source)
        {
            var res = new List<RegleNettoyage>();
            if (string.IsNullOrEmpty(texte)) return res;
            RegleNettoyage r = null;
            foreach (string ligne0 in texte.Split('\n'))
            {
                string ligne = ligne0.Trim();
                if (ligne.Length == 0 || ligne[0] == ';') continue;
                if (ligne[0] == '[' && ligne.EndsWith("]"))
                {
                    string nom = ligne.Substring(1, ligne.Length - 2).Trim();
                    if (nom.EndsWith(" *")) nom = nom.Substring(0, nom.Length - 2).Trim();
                    r = new RegleNettoyage { Nom = nom, Source = source, Id = source + ":" + nom };
                    res.Add(r);
                    continue;
                }
                if (r == null) continue;
                int eg = ligne.IndexOf('=');
                if (eg <= 0) continue;
                string cle = ligne.Substring(0, eg).Trim(), val = ligne.Substring(eg + 1).Trim();
                string baseCle = cle.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9').ToLowerInvariant();
                switch (baseCle)
                {
                    case "langsecref": int n; if (int.TryParse(val, out n)) r.LangSecRef = n; break;
                    case "section": r.Section = val; break;
                    case "warning": r.Avertissement = val; break;
                    case "default": r.DefautIni = !val.Equals("False", StringComparison.OrdinalIgnoreCase); break;
                    case "detect": r.Detect.Add(val); break;
                    case "detectfile": r.DetectFile.Add(val); break;
                    case "volumecache": r.Gestionnaire = val; break;
                    case "filekey":
                        {
                            string[] p = val.Split('|');
                            var k = new CleFichier { Chemin = p[0].Trim().TrimEnd('\\'), Brut = val };
                            k.Motifs = (p.Length > 1 && p[1].Trim().Length > 0 ? p[1] : "*").Split(';').Select(x => x.Trim()).Where(x => x.Length > 0).ToArray();
                            for (int i = 2; i < p.Length; i++)
                            {
                                string f = p[i].Trim().ToUpperInvariant();
                                if (f == "RECURSE") k.Recurse = true;
                                else if (f == "REMOVESELF") { k.Recurse = true; k.RetirerDossiers = true; }
                            }
                            if (k.Chemin.Length > 0 && k.Motifs.Length > 0) r.Fichiers.Add(k);
                            break;
                        }
                    case "excludekey":
                        {
                            string[] p = val.Split('|');
                            if (p.Length < 2) break;
                            string t = p[0].Trim().ToUpperInvariant();
                            if (t != "FILE" && t != "PATH") break;   // REG : registre, ignoré
                            r.Exclusions.Add(new ExclusionNettoyage { Chemin = t == "PATH", Dossier = p[1].Trim().TrimEnd('\\'), Motif = p.Length > 2 && p[2].Trim().Length > 0 ? p[2].Trim() : null });
                            break;
                        }
                }
            }
            return res;
        }

        // Toutes les règles intégrées, avec la politique de Tweakium (une seule lecture).
        public static List<RegleNettoyage> Charger()
        {
            lock (verrou)
            {
                if (regles != null) return regles;
                var l = new List<RegleNettoyage>();
                // ai-tools.ini : pack de règles « AI Tools » de FluentCleaner (caches de ChatGPT et Codex, journaux d'Ollama), veille du 02/01/2027.
                foreach (var f in new[] { new[] { "Winsys.ini", "Winsys" }, new[] { "Winsys2.ini", "Winsys2" }, new[] { "Winapp2.ini", "Winapp2" }, new[] { "ai-tools.ini", "AITools" } })
                {
                    string t = Programme.TexteInterne("nettoyage\\" + f[0]);
                    if (t == null) { Programme.Trace("Nettoyage : " + f[0] + " absent de l'exe"); continue; }
                    l.AddRange(Lire(t, f[1]));
                }
                foreach (var r in l) { try { Politique(r); } catch (Exception e) { r.Masquee = true; r.Pourquoi = "erreur : " + e.Message; } }
                // Coché d'office exactement comme FluentCleaner au premier lancement (IsSelected = Default de l'ini), sans
                // exception (choix d'Abel, 06/12) : la couleur et le texte de chaque ligne disent son risque.
                foreach (var r in l) if (!r.Masquee) r.ParDefaut = r.DefautIni;
                Programme.Trace("Nettoyage : " + l.Count + " règles lues, " + l.Count(x => !x.Masquee) + " montrées si l'appli est là");
                regles = l;
                return regles;
            }
        }

        // ===================== Politique : ce qui est montré, et comment c'est expliqué =====================
        public static readonly string[] Categories = { "Windows", "Nettoyage de disque de Windows", "Navigateurs", "Jeux", "Internet et messagerie", "Multimédia", "Applications", "Utilitaires" };

        static readonly HashSet<int> refsNavigateurs = new HashSet<int> { 3006, 3026, 3027, 3029, 3030, 3032, 3033, 3034, 3035, 3037, 3038, 3039, 3043, 3044 };

        // Un de ces mots dans le nom : la règle n'est jamais montrée (données personnelles, sécurité, contenu à toi).
        static readonly string[] motsMasques =
        {
            "password", "credential", "cookie", "session", "autofill", "autocomplete", "form data", "login", "saved",
            "event log", "defender", "antivirus", "activation", "licen", "save game", "savegame", "saves", "screenshot",
            "recording", "replay", "offline", "bookmark", "extension", "wallet", "backup", "sync", "pinned tab",
            "web storage", "permission", "drm", "playready", "certificate", "token", "keys", "download history", "progressive web"
        };

        // Nettoyeurs de Windows : titre, ce qui part, ce qui se passe après, risque, coché d'office. null = jamais montré.
        static readonly Dictionary<string, string[]> gestionnaires = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            { "Previous Installations", new[] { "Ancienne version de Windows (Windows.old)", "La copie de ton ancien Windows, gardée après une mise à niveau.", "Impossible ensuite de revenir à l'ancienne version de Windows.", "C", "0" } },
            { "Temporary Setup Files", new[] { "Restes d'une mise à niveau de Windows", "Les dossiers $Windows.~BT et $Windows.~WS.", "À ne pas lancer pendant une mise à niveau de Windows.", "A", "0" } },
            { "Update Cleanup", new[] { "Anciennes mises à jour de Windows", "Les versions remplacées des mises à jour, que Windows garde après en avoir installé de plus récentes.", "Les mises à jour déjà installées ne pourront plus être désinstallées. Peut prendre plusieurs minutes.", "A", "0" } },
            { "Device Driver Packages", new[] { "Anciens pilotes", "Les anciennes versions de tes pilotes, gardées après chaque mise à jour.", "Tu ne pourras plus revenir à un ancien pilote si le nouveau pose problème.", "A", "0" } },
            { "Windows Upgrade Log Files", new[] { "Journaux des mises à niveau de Windows", "Le suivi des mises à niveau passées.", "Seulement utiles si une mise à niveau a échoué.", "S", "1" } },
            { "Upgrade Discarded Files", new[] { "Fichiers écartés par une mise à niveau", "Ce que Windows a mis de côté pendant une mise à niveau et n'utilise plus.", "Plus utilisés par Windows.", "S", "1" } },
            { "Language Pack", new[] { "Langues et claviers inutilisés", "Les fichiers des langues et des claviers que tu n'utilises pas.", "Si tu ajoutes une langue plus tard, Windows la retélécharge.", "A", "0" } },
            { "Windows ESD installation files", new[] { "Copie de Windows pour « Réinitialiser ce PC »", "La copie de Windows qui sert à réinitialiser le PC sans internet.", "Une réinitialisation devra retélécharger Windows.", "C", "0" } },
            { "Windows Defender", null },
            { "Feedback Hub Archive log files", new[] { "Journaux du Hub de commentaires", "Les journaux gardés pour des commentaires déjà envoyés à Microsoft.", "Plus utilisés.", "S", "1" } },
            { "Diagnostic Data Viewer database files", new[] { "Données de diagnostic gardées pour la visionneuse", "La copie locale des données de diagnostic que la visionneuse de Windows affiche.", "Plus utilisées.", "S", "1" } },
            { "Old ChkDsk Files", new[] { "Morceaux de fichiers trouvés par chkdsk", "Les fragments rangés dans FOUND.000, FOUND.001… par une vérification du disque.", "Ils contiennent parfois des morceaux de fichiers abîmés.", "A", "0" } },
            { "Windows Reset Log Files", new[] { "Journaux de réinitialisation du PC", "Le suivi des réinitialisations passées.", "Seulement utiles si une réinitialisation a échoué.", "S", "1" } },
            { "Temporary Sync Files", new[] { "Restes de la synchronisation hors connexion", "Les restes des fichiers hors connexion. Les fichiers synchronisés ne sont pas touchés.", "Plus utilisés.", "S", "1" } },
            { "BranchCache", new[] { "Cache réseau BranchCache", "Le cache des fichiers partagés sur les réseaux d'entreprise.", "Il se remplit à nouveau si besoin.", "S", "1" } },
            { "Thumbnail Cache", new[] { "Miniatures de l'Explorateur", "Les petites images des photos et vidéos montrées par l'Explorateur.", "Elles se refont quand tu rouvres un dossier.", "S", "1" } },
            { "Internet Cache Files", new[] { "Cache Internet de Windows", "Les pages gardées par les applis qui utilisent le moteur Internet de Windows.", "Ça se refait tout seul.", "S", "1" } },
            { "System error memory dump files", new[] { "Image mémoire du dernier écran bleu", "Le fichier MEMORY.DMP écrit lors d'un écran bleu.", "La page Diagnostic ne pourra plus dire pourquoi le PC a planté.", "A", "0" } },
            { "System error minidump files", new[] { "Rapports d'écrans bleus", "Les petits rapports du dossier Minidump.", "La page Diagnostic ne pourra plus dire pourquoi le PC a planté.", "A", "0" } },
            { "Setup Log Files", new[] { "Journaux d'installation de Windows", "Le suivi de l'installation de Windows.", "Seulement utiles si l'installation a échoué.", "S", "1" } },
            { "Downloaded Program Files", new[] { "Anciens modules ActiveX téléchargés", "Les modules que d'anciens sites faisaient télécharger.", "Plus utilisés.", "S", "1" } },
            // Déjà nettoyés par une règle de fichiers (la taille compterait deux fois), ou trop lents / bloquants :
            { "Recycle Bin", null }, { "Temporary Files", null }, { "D3D Shader Cache", null }, { "Delivery Optimization Files", null },
            { "Windows Error Reporting Files", null }   // restait bloqué quand le service des rapports d'erreurs est coupé
        };

        // Quelques règles de Windows, en clair (sinon le nom de Winapp2 et la nature devinée).
        static readonly Dictionary<string, string[]> reglesWindows = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            // nom Winapp2 -> { titre, nature, ce qui part, après, risque, coché d'office }
            { "Windows Temporary Files", new[] { "Fichiers temporaires de Windows", "Temporaires", "Les fichiers laissés par les programmes dans les dossiers Temp. Ceux des 2 dernières heures sont gardés.", "Plus utilisés par personne.", "S", "1" } },
            { "Windows Logs", new[] { "Journaux de Windows", "Journaux", "Le suivi que Windows écrit (installations, diagnostics, mises à jour).", "Seulement utiles pour chercher une panne. L'Observateur d'événements n'est pas touché.", "S", "1" } },
            { "Windows Update", new[] { "Restes de Windows Update", "Restes d'installation", "Les journaux de Windows Update et les morceaux de mises à jour déjà installées.", "Ce qui manque se retélécharge si besoin.", "S", "1" } },
            { "Windows Error Reporting", new[] { "Rapports d'erreurs de Windows", "Plantages", "Les rapports écrits quand Windows ou une appli plante.", "La page Diagnostic ne pourra plus dire pourquoi le PC ou une appli a planté.", "A", "0" } },
            { "Microsoft DirectX Shader Cache", new[] { "Cache des shaders DirectX", "Shaders", "Les shaders compilés par les jeux.", "Les jeux peuvent saccader quelques minutes, le temps de les refaire.", "A", "1" } },
            { "Windows Font Cache", new[] { "Cache des polices", "Cache", "La liste des polices que Windows garde pour aller plus vite.", "Ça se refait tout seul.", "S", "1" } },
            { "Windows Recycle Bin", new[] { "Corbeille", "Corbeille", "Les fichiers mis à la corbeille, sur tous les disques.", "Ce qui est dans la corbeille ne pourra plus être récupéré.", "A", "1" } },
            { "Windows Shell", new[] { "Caches des icônes et de l'Explorateur", "Cache", "Les caches des icônes, des miniatures et de la barre des tâches.", "Les icônes peuvent rester noires ou vides jusqu'au prochain redémarrage.", "A", "0" } },
            { "Windows Installer", new[] { "Restes de Windows Installer", "Restes d'installation", "Les fichiers temporaires laissés par les installations.", "Plus utilisés.", "S", "1" } },
            { "System Driver Installation Files", new[] { "Dossier C:\\Drivers", "Restes d'installation", "Les pilotes décompressés par le fabricant du PC dans C:\\Drivers.", "Pour réinstaller un pilote, il faudra le retélécharger.", "A", "0" } },
            { "Windows Notifications", new[] { "Notifications reçues", "Historique", "La liste des notifications reçues et leur cache.", "Les notifications passées disparaissent. Tes réglages de notifications restent.", "A", "1" } },
            { "Windows Cryptographic Services", new[] { "Cache des certificats", "Cache", "Les listes de certificats que Windows a téléchargées.", "Ça se retélécharge tout seul.", "S", "1" } }
        };

        // Natures devinées d'après le nom (expression régulière sur le nom en minuscules) :
        // { mots, nature, ce qui part, après, risque, coché d'office }.
        static readonly string[][] natures =
        {
            new[] { @"downloaded songs|downloaded music", "Musique téléchargée", "La musique que tu as téléchargée dans l'appli pour l'écouter hors ligne.", "Il faudra la retélécharger dans l'appli pour l'écouter sans Internet.", "A", "1" },
            new[] { @"recycle bin", "Corbeille", "Les fichiers mis à la corbeille.", "Ils ne pourront plus être récupérés.", "A", "1" },
            new[] { @"shader", "Shaders", "Les shaders compilés par les jeux et la carte graphique.", "Les jeux peuvent saccader quelques minutes, le temps de les refaire.", "A", "1" },
            new[] { @"thumbnail", "Miniatures", "Les petites images des photos et vidéos.", "Elles se refont toutes seules.", "S", "1" },
            new[] { @"crash|\bdumps?\b|error report", "Plantages", "Les rapports écrits quand l'appli plante.", "Seulement utiles pour comprendre un plantage.", "S", "1" },
            new[] { @"telemetry|usage data|\bmetrics\b", "Télémétrie", "Les données d'utilisation préparées pour l'éditeur.", "Aucun effet sur l'appli.", "S", "1" },
            new[] { @"history|\bmru\b|\brecent\b|jump ?lists?|\bactivity\b", "Historique", "La liste des fichiers ou éléments ouverts récemment.", "La liste de l'appli est vidée. Tes fichiers restent.", "A", "1" },
            new[] { @"\btemp(orary)?\b|\btmp\b", "Temporaires", "Les fichiers laissés par l'appli et plus utilisés. Ceux des 2 dernières heures sont gardés.", "Plus utilisés par personne.", "S", "1" },
            new[] { @"\blogs?\b|\blog ?files?\b", "Journaux", "Les fichiers où l'appli note ce qu'elle fait.", "Seulement utiles pour chercher une panne.", "S", "1" },
            new[] { @"cache", "Cache", "Des copies que l'appli garde pour aller plus vite.", "Ça se refait tout seul. L'appli peut être un peu plus lente au prochain lancement.", "S", "1" },
            new[] { @"\bupdates?\b|\bupdater\b|\binstaller\b|\bsetup\b", "Restes d'installation", "Les fichiers d'installation et de mise à jour déjà utilisés.", "Déjà installés : plus utiles.", "S", "1" }
        };

        // Mots d'un chemin ou d'un motif qui montrent un fichier inutile (cache, journal, temporaire…).
        // Les fichiers d'intendance de Chromium et d'Electron (statistiques vidéo, quotas, notifications des sites…) aussi :
        // ils se refont seuls. Le dossier AC d'une appli du Store ne garde que ses caches une fois cookies et jetons écartés (Sensible).
        static readonly Regex reJetable = new Regex(@"cache|\blogs?\b|\.log|_logs?\b|logfiles?|\blog_|\btemp|tmp|crash|dump|report|thumb|telemetry|metric|journal|\.old|\.bak|update|install|squirrel|nupkg|blob_storage|gpucache|shader|diagnos|trace|\.etl|\.dmp|\.wer|socache|htmlcache|webcache|httpcache"
            + @"|(^|\\)ac($|\\)|platform notifications|videodecodestats|webrtcvideostats|quotamanager|network persistent state|\.pma$|browsingtopics|^dips|shutdown_ms|breadcrumbs|last browser|last version|avatars|service worker|budgetdatabase"
            + @"|feature engagement tracker|optimization|origintrials|site characteristics database|crowd deny|first_party_sets|certificaterevocation|safe browsing|meipreload|pkimetadata|stability|jumplisticons|download service|(^|\\)unity($|\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        static readonly Regex reSuffixe = new Regex(@"\s+(Shader Caches?|Caches?|Logs?|Log Files|Temporary Files|Temp Files|Temp|Crash Reports|Crash Dumps|Dumps?|Thumbnails?|Telemetry|History|MRU|Recent Files|Recent Documents|Update Files|Installer Files|Installation Files|Updates?)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        static void Masquer(RegleNettoyage r, string pourquoi) { r.Masquee = true; r.Pourquoi = pourquoi; }

        // Applis qui gardent des mots de passe, des clés ou des sessions (gestionnaires de mots de passe, portefeuilles de
        // cryptomonnaie, FTP, SSH, VPN, messageries, e-mail) : jamais cherchées ni regardées, même pour leurs caches. Aller voir
        // leurs dossiers les uns après les autres, c'est ce que font les logiciels qui volent les mots de passe : Defender
        // prenait Tweakium pour l'un d'eux (Bearfoos) pendant l'analyse.
        static readonly Regex reAppliSensible = new Regex(@"\b(password\w*|passwort\w*|kennwort\w*|bitwarden|dashlane|lastpass|keepass\w*|1password|roboform|enpass|nordpass|keeper password|sticky password"
            + @"|bitcoin|electrum|exodus|ethereum|monero|litecoin|dogecoin|zcash|dash core|atomic wallet|coinomi|jaxx|guarda|ledger live|trezor|metamask|wasabi|wallets?"
            + @"|filezilla|winscp|putty|mobaxterm|securecrt|termius|cuteftp|leapftp|absoluteftp|smartftp|flashfxp|ftp|sftp|ssh"
            + @"|telegram|signal desktop|pidgin|whatsapp|element desktop|icq|jabber|skype|viber|authy|authenticator|outlook|thunderbird|foxmail|em client|mailbird)\b|vpn",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);
        static readonly Regex reCheminSensible = new Regex(@"\\(bitcoin|electrum|exodus|ethereum|armory|atomic|coinomi|jaxx|guarda|ledger live|wasabi\w*|monero|zcash|litecoin|dogecoin"
            + @"|telegram desktop|signal|whatsapp|filezilla|winscp|bitwarden|dashlane|lastpass|keepass\w*|1password|authy desktop|nordvpn|proton ?vpn|openvpn|mullvad vpn|foxmail|thunderbird"
            + @"|\.ssh|\.aws|\.azure|\.kube|\.docker|\.gnupg|martin prikryl|simontatham|jabber)(\\|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        static bool AppliSensible(RegleNettoyage r)
        {
            if (reAppliSensible.IsMatch(r.Nom)) return true;
            foreach (string c in r.Detect) if (reCheminSensible.IsMatch(c.Split('|')[0])) return true;
            foreach (string c in r.DetectFile) if (reCheminSensible.IsMatch(c)) return true;
            foreach (var k in r.Fichiers) if (reCheminSensible.IsMatch(k.Chemin)) return true;
            return false;
        }

        static string CategorieDe(RegleNettoyage r)
        {
            if (r.Gestionnaire != null) return "Nettoyage de disque de Windows";
            string s = r.Section ?? "";
            if (s.Equals("Games", StringComparison.OrdinalIgnoreCase)) return "Jeux";
            if (s.IndexOf("web browser", StringComparison.OrdinalIgnoreCase) >= 0 || refsNavigateurs.Contains(r.LangSecRef)) return "Navigateurs";
            switch (r.LangSecRef)
            {
                case 3025: return "Windows";
                case 3022: return "Internet et messagerie";
                case 3023: case 3036: return "Multimédia";
                case 3024: return "Utilitaires";
            }
            return "Applications";
        }

        static void Poser(RegleNettoyage r, string nature, string explication, string consequence, string niveau, bool parDefaut)
        {
            r.Nature = nature; r.Explication = explication; r.Consequence = consequence; r.Niveau = niveau; r.ParDefaut = parDefaut;
            r.Recents = nature == "Temporaires";
        }

        public static void Politique(RegleNettoyage r)
        {
            r.Categorie = CategorieDe(r);
            string nl = " " + r.Nom.ToLowerInvariant() + " ";
            if (r.Gestionnaire != null)
            {
                string[] g;
                if (!gestionnaires.TryGetValue(r.Gestionnaire, out g)) { Masquer(r, "nettoyeur de Windows inconnu de Tweakium"); return; }
                if (g == null) { Masquer(r, "jamais utilisé (déjà couvert, ou Defender, ou bloquant)"); return; }
                r.Appli = g[0];
                Poser(r, "Windows", g[1], g[2], g[3], g[4] == "1");
                return;
            }
            if (r.Fichiers.Count == 0) { Masquer(r, "registre seulement"); return; }
            if (AppliSensible(r)) { Masquer(r, "appli qui garde des mots de passe, des clés ou des sessions : jamais regardée"); return; }
            // Navigateurs (et Thunderbird) : seulement les caches et la télémétrie. Le reste, ce sont tes données.
            if (r.Categorie == "Navigateurs")
            {
                string appli = Regex.Replace(r.Nom, @"\s+(Caches|Telemetry|Shopping Insights|Privacy Sandbox|Storage Quota Manager|Autoplay Preferences)$", "", RegexOptions.IgnoreCase);
                r.Appli = appli;
                if (Regex.IsMatch(r.Nom, @"\sCaches$", RegexOptions.IgnoreCase))
                    Poser(r, "Cache", "Des copies des pages et des images des sites, pour les ouvrir plus vite. Mots de passe, cookies, historique et onglets ne sont jamais touchés.", "Ça se refait tout seul. Les sites s'ouvrent un peu moins vite la première fois.", "S", true);
                else if (Regex.IsMatch(r.Nom, @"\sTelemetry$", RegexOptions.IgnoreCase))
                    Poser(r, "Télémétrie", "Les rapports d'utilisation que le navigateur prépare pour son éditeur.", "Aucun effet sur le navigateur.", "S", true);
                else if (Regex.IsMatch(r.Nom, @"\sShopping Insights$", RegexOptions.IgnoreCase))
                    Poser(r, "Achats suggérés", "Les suggestions d'achat et de prix que le navigateur garde. Mots de passe, cookies, historique et onglets ne sont jamais touchés.", "Le navigateur les refait tout seul. Aucun effet visible.", "S", true);
                else if (Regex.IsMatch(r.Nom, @"\sPrivacy Sandbox$", RegexOptions.IgnoreCase))
                    Poser(r, "Privacy Sandbox", "Les centres d'intérêt que le navigateur a devinés pour la publicité. Mots de passe, cookies, historique et onglets ne sont jamais touchés.", "Le navigateur les refait tout seul. Aucun effet visible.", "S", true);
                else if (Regex.IsMatch(r.Nom, @"\sStorage Quota Manager$", RegexOptions.IgnoreCase))
                    Poser(r, "Quotas de stockage", "Le compte de la place prise par chaque site. Mots de passe, cookies, historique et onglets ne sont jamais touchés.", "Le navigateur le refait tout seul. Aucun effet visible.", "S", true);
                else if (Regex.IsMatch(r.Nom, @"\sAutoplay Preferences$", RegexOptions.IgnoreCase))
                    Poser(r, "Lecture automatique", "Les sites où le navigateur a appris à lancer les vidéos tout seul. Mots de passe, cookies, historique et onglets ne sont jamais touchés.", "Le navigateur le réapprend en quelques visites.", "S", true);
                else { Masquer(r, "données personnelles du navigateur"); return; }
                if (!r.DefautIni) r.ParDefaut = false;
                return;
            }
            foreach (string m in motsMasques) if (nl.Contains(m)) { Masquer(r, "« " + m + " » : à toi, jamais nettoyé"); return; }
            string[] w;
            if (r.Categorie == "Windows" && reglesWindows.TryGetValue(r.Nom, out w))
            {
                r.Appli = w[0];
                Poser(r, w[1], w[2], w[3], w[4], w[5] == "1");
                return;
            }
            string nature = null;
            foreach (var n in natures)
            {
                if (!Regex.IsMatch(nl, n[0])) continue;
                Poser(r, n[1], n[2], n[3], n[4], n[5] == "1");
                nature = n[1];
                break;
            }
            string sans = reSuffixe.Replace(r.Nom, "");
            r.Appli = sans.Trim().Length >= 2 ? sans.Trim() : r.Nom;
            if (nature == null)
            {
                // Nom de l'appli seulement : d'après ce que la règle efface.
                bool toutJetable = r.Fichiers.All(k => reJetable.IsMatch(reVariable.Replace(k.Chemin, "")) || k.Motifs.All(x => reJetable.IsMatch(x)));
                if (toutJetable) Poser(r, "Caches et journaux", "Les caches, journaux et fichiers temporaires de l'appli.", "L'appli les refait si besoin.", "S", true);
                else if (r.DefautIni && string.IsNullOrEmpty(r.Avertissement))
                    Poser(r, "Fichiers de l'appli", "Des caches, des journaux et d'autres fichiers que les auteurs de Winapp2 jugent inutiles.", "D'après Winapp2, l'appli n'en a pas besoin ou les refait. Mots de passe et cookies restent protégés.", "S", true);
                else Poser(r, "Fichiers de l'appli", "Des caches, des journaux et d'autres fichiers que les auteurs de Winapp2 jugent inutiles.", "D'autres fichiers de l'appli partent aussi : elle peut oublier un réglage ou te demander de te reconnecter. Mots de passe et cookies restent protégés.", "A", false);
            }
            // Avertissement ou « pas par défaut » dans Winapp2 : au moins Prudence, jamais coché d'office.
            if (!string.IsNullOrEmpty(r.Avertissement) || !r.DefautIni)
            {
                if (r.Niveau == "S") r.Niveau = "A";
                r.ParDefaut = false;
            }
            if (r.Categorie == "Windows" && r.Nature == "Plantages") { r.Niveau = "A"; r.ParDefaut = false; r.Consequence = "La page Diagnostic ne pourra plus dire pourquoi le PC ou une appli a planté."; }
            // Coché d'office comme dans FluentCleaner (Default de Winapp2), sauf une règle avec un avertissement ou rouge.
            if (!r.DefautIni || !string.IsNullOrEmpty(r.Avertissement) || r.Niveau == "C") r.ParDefaut = false;
        }

        // ===================== Chemins : variables, jokers, dossiers protégés =====================
        static string[] Valeurs(string variable)
        {
            string v = variable.ToLowerInvariant();
            string profil = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            switch (v)
            {
                case "localappdata": return new[] { Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) };
                case "appdata": return new[] { Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData) };
                case "locallowappdata": return new[] { Path.Combine(profil, @"AppData\LocalLow") };
                case "programdata": case "commonappdata": case "allusersprofile": return new[] { Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData) };
                case "programfiles": return Distincts(Environment.GetEnvironmentVariable("ProgramW6432"), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86));
                case "commonprogramfiles": return Distincts(Environment.GetEnvironmentVariable("CommonProgramW6432"), Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFiles), Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFilesX86));
                case "userprofile": return new[] { profil };
                case "windir": case "systemroot": return new[] { Environment.GetFolderPath(Environment.SpecialFolder.Windows) };
                case "systemdrive": case "homedrive": return new[] { LecteurSysteme };
                case "public": return new[] { Environment.GetEnvironmentVariable("PUBLIC") };
                case "temp": case "tmp": return new[] { Path.GetTempPath().TrimEnd('\\') };
                case "username": return new[] { Environment.UserName };
                case "documents": return new[] { Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) };
            }
            return new string[0];
        }

        static string[] Distincts(params string[] l)
        {
            return l.Where(x => !string.IsNullOrEmpty(x)).Select(x => x.TrimEnd('\\')).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }

        public static string LecteurSysteme
        {
            get
            {
                string w = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
                return string.IsNullOrEmpty(w) || w.Length < 2 ? "C:" : w.Substring(0, 2);
            }
        }

        static readonly Regex reVariable = new Regex(@"%([A-Za-z0-9()_ ]+)%", RegexOptions.Compiled);

        // %ProgramFiles% vaut les deux Program Files : un chemin peut donner plusieurs dossiers.
        // Gardé en mémoire (les exclusions le demandent pour chaque fichier) : ne pas modifier la liste rendue.
        static readonly ConcurrentDictionary<string, List<string>> developpes = new ConcurrentDictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        public static List<string> Developper(string chemin)
        {
            return developpes.GetOrAdd(chemin ?? "", DevelopperSansCache);
        }

        static List<string> DevelopperSansCache(string chemin)
        {
            var res = new List<string> { chemin };
            for (int garde = 0; garde < 4; garde++)
            {
                var suite = new List<string>();
                bool change = false;
                foreach (string c in res)
                {
                    var m = reVariable.Match(c);
                    if (!m.Success) { suite.Add(c); continue; }
                    change = true;
                    foreach (string v in Valeurs(m.Groups[1].Value))
                        if (!string.IsNullOrEmpty(v)) suite.Add(c.Substring(0, m.Index) + v.TrimEnd('\\') + c.Substring(m.Index + m.Length));
                }
                res = suite;
                if (!change) break;
            }
            return res.Where(x => x.IndexOf('%') < 0 && Regex.IsMatch(x, @"^[A-Za-z]:(\\|$)")).Select(x => Norm(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        // Disques où l'on peut chercher : fixes ou amovibles, et prêts. Jamais un lecteur réseau (il peut bloquer plusieurs
        // secondes s'il est débranché) ni un lecteur de CD. Relu à chaque détection (une clé USB a pu être branchée).
        static ConcurrentDictionary<char, bool> lecteurs = new ConcurrentDictionary<char, bool>();
        static bool LecteurPret(string chemin)
        {
            if (string.IsNullOrEmpty(chemin) || chemin.Length < 2 || chemin[1] != ':') return !string.IsNullOrEmpty(chemin) && !chemin.StartsWith(@"\\");
            char l = char.ToUpperInvariant(chemin[0]);
            return lecteurs.GetOrAdd(l, delegate (char x)
            {
                try
                {
                    var d = new DriveInfo(x.ToString());
                    return (d.DriveType == DriveType.Fixed || d.DriveType == DriveType.Removable) && d.IsReady;
                }
                catch { return false; }
            });
        }

        // Sans « \ » final, sauf pour la racine d'un disque (« C: » seul voudrait dire le dossier courant de C).
        public static string Norm(string chemin)
        {
            if (string.IsNullOrEmpty(chemin)) return chemin;
            string c = chemin.TrimEnd('\\');
            return c.Length == 2 && c[1] == ':' ? c + "\\" : c;
        }

        static readonly ConcurrentDictionary<string, Regex> jokers = new ConcurrentDictionary<string, Regex>(StringComparer.OrdinalIgnoreCase);
        // Les motifs simples (« *.log », « Cache* », « *cache* », nom exact) sans expression régulière : c'est l'essentiel du temps d'une analyse.
        public static bool Correspond(string nom, string motif)
        {
            if (motif == "*" || motif == "*.*") return true;
            int etoile = motif.IndexOf('*');
            if (motif.IndexOf('?') < 0)
            {
                if (etoile < 0) return nom.Equals(motif, StringComparison.OrdinalIgnoreCase);
                int autre = motif.IndexOf('*', etoile + 1);
                if (autre < 0)
                {
                    if (etoile == 0) return nom.EndsWith(motif.Substring(1), StringComparison.OrdinalIgnoreCase);
                    if (etoile == motif.Length - 1) return nom.StartsWith(motif.Substring(0, etoile), StringComparison.OrdinalIgnoreCase);
                }
                else if (etoile == 0 && autre == motif.Length - 1 && motif.Length > 2)
                    return nom.IndexOf(motif.Substring(1, motif.Length - 2), StringComparison.OrdinalIgnoreCase) >= 0;
            }
            Regex re = jokers.GetOrAdd(motif, delegate (string m)
            {
                return new Regex("^" + Regex.Escape(m).Replace(@"\*", ".*").Replace(@"\?", ".") + "$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            });
            return re.IsMatch(nom);
        }

        static bool Joker(string s) { return s.IndexOf('*') >= 0 || s.IndexOf('?') >= 0; }
        static bool Lien(FileSystemInfo i) { return (i.Attributes & FileAttributes.ReparsePoint) != 0; }

        // Dossiers existants qui correspondent à un chemin avec jokers (« …\Chrome*\User Data\*\*Cache* »).
        public static List<string> Dossiers(string chemin)
        {
            var res = new List<string>();
            chemin = Norm(chemin);
            if (!LecteurPret(chemin)) return res;
            if (!Joker(chemin)) { try { if (Directory.Exists(chemin)) res.Add(chemin); } catch { } return res; }
            string[] parts = chemin.Split('\\');
            var courants = new List<string> { parts[0] + "\\" };
            for (int i = 1; i < parts.Length && courants.Count > 0; i++)
            {
                string p = parts[i];
                if (p.Length == 0) continue;
                var suivants = new List<string>();
                foreach (string c in courants)
                {
                    try
                    {
                        if (!Joker(p)) { string d = Path.Combine(c, p); if (Directory.Exists(d)) suivants.Add(d); }
                        else foreach (var d in new DirectoryInfo(c).EnumerateDirectories()) if (!Lien(d) && Correspond(d.Name, p)) suivants.Add(d.FullName);
                    }
                    catch { }
                    if (suivants.Count > 4000) break;   // garde-fou
                }
                courants = suivants;
            }
            return courants.Select(x => Norm(x)).ToList();
        }

        static List<string> proteges, interieurs, racines;
        static readonly string[] segmentsSensibles =
        {
            "local storage", "session storage", "indexeddb", "network", "sessions", "sync data", "inetcookies", "inethistory", "tokenbroker",
            "screenclip", "wallet", "login data", "cookies", "databases", "storage\\default", "storage\\permanent", "storage\\ext", "credentials", "protect", "vault", "crypto",
            "extensions", "local extension settings", "sync extension settings", "managed extension settings", "extension state", "web applications", "clientcertificates", "mediafoundationcdmstore"
        };
        static readonly Regex reNomSensible = new Regex(@"^(cookies|login data|web data|history|local state|preferences|secure preferences|bookmarks|top sites|visited links|shortcuts|current session|current tabs|last session|last tabs|key[34]\.db|logins(-backup)?\.json|cookies\.sqlite|places\.sqlite|formhistory\.sqlite|signons\.sqlite|cert[89]\.db|sessionstore.*|session_.*|tabs_.*|wallet\.dat|.*\.kdbx|.*\.pfx|.*\.p12|.*\.ovpn)(-journal|-wal|-shm)?$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        static readonly Regex reNomSensible2 = new Regex(@"cookie|login data|web data|password|credential|device bound sessions|trust tokens", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        // Journal d'une base SQLite (« Favicons-journal », « x.db-wal »…) : il fait partie de la base tant qu'elle est là.
        // L'effacer quand il garde une écriture pas finie (appli plantée) abîme la base.
        static readonly Regex reJournalBase = new Regex(@"^(.+)-(journal|wal|shm)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        // Données des sites dans un navigateur (pas un cache) : les service workers et leurs abonnements aux notifications,
        // le stockage « File System » des sites. Chrome les range avec les cookies (« Cookies et autres données des sites »).
        static readonly string[] segmentsSites = { "service worker", "gcm store", "file system" };

        static volatile bool protegesPrets;   // lu sans verrou : Protege est appelé pour chaque dossier, par plusieurs fils
        static void PreparerProteges()
        {
            if (protegesPrets) return;
            lock (verrou)
            {
                if (proteges != null) return;
                var p = new List<string>(); var i = new List<string>(); var r = new List<string>();
                Action<List<string>, string> A = delegate (List<string> l, string s)
                {
                    if (string.IsNullOrEmpty(s)) return;
                    try { s = Path.GetFullPath(s).TrimEnd('\\'); } catch { return; }
                    if (s.Length >= 2 && !l.Contains(s, StringComparer.OrdinalIgnoreCase)) l.Add(s);
                };
                string profil = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
                string pd = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
                // Tes fichiers : jamais rien dedans.
                foreach (var f in new[] { Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.MyPictures, Environment.SpecialFolder.MyVideos, Environment.SpecialFolder.MyMusic,
                                          Environment.SpecialFolder.Desktop, Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.Favorites, Environment.SpecialFolder.CommonDocuments,
                                          Environment.SpecialFolder.CommonPictures, Environment.SpecialFolder.CommonVideos, Environment.SpecialFolder.CommonMusic, Environment.SpecialFolder.CommonDesktopDirectory })
                { try { A(p, Environment.GetFolderPath(f)); } catch { } }
                A(p, Telechargements.DossierTelechargements);
                foreach (string s in new[] { "Downloads", "Saved Games", "Searches", "Contacts", "Links", "OneDrive" }) A(p, Path.Combine(profil, s));
                foreach (string e in new[] { "OneDrive", "OneDriveConsumer", "OneDriveCommercial" }) A(p, Environment.GetEnvironmentVariable(e));
                // Sécurité et état de Windows : jamais rien dedans.
                A(p, Path.Combine(pd, @"Microsoft\Windows Defender"));
                A(p, Path.Combine(pd, @"Microsoft\Windows Defender Advanced Threat Protection"));
                A(p, Path.Combine(pd, @"Microsoft\Windows Security Health"));
                A(p, Path.Combine(Environment.GetEnvironmentVariable("ProgramW6432") ?? Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Windows Defender"));
                A(p, Path.Combine(Environment.GetEnvironmentVariable("ProgramW6432") ?? Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Windows Defender Advanced Threat Protection"));
                A(p, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Windows Defender"));
                A(p, Path.Combine(win, @"System32\winevt"));
                A(p, Path.Combine(win, "WinSxS"));
                A(p, Path.Combine(win, "Installer"));
                A(p, Path.Combine(win, "Fonts"));
                A(p, Path.Combine(win, @"System32\drivers"));
                A(p, Path.Combine(win, @"System32\DriverStore"));
                A(p, Path.Combine(win, @"System32\spool\PRINTERS"));
                A(p, Path.Combine(win, @"System32\Tasks"));
                A(p, Path.Combine(win, @"System32\catroot"));
                A(p, Path.Combine(win, @"System32\Microsoft\Protect"));
                A(p, Path.Combine(LecteurSysteme + "\\", "System Volume Information"));
                A(p, Path.Combine(LecteurSysteme + "\\", "Recovery"));
                // Tweakium lui-même.
                A(p, Programme.Dossier);
                A(p, Path.Combine(Path.GetTempPath(), "Tweakium"));
                try { if (!string.IsNullOrEmpty(Programme.Exe)) A(p, Path.GetDirectoryName(Programme.Exe)); } catch { }
                // System32\config : seulement le profil système (ses Temp, CrashDumps…).
                A(i, Path.Combine(win, @"System32\config"));
                A(i, Path.Combine(win, @"SysWOW64\config"));
                // Racines : on peut y prendre un fichier précis (DumpStack.log), jamais tout leur contenu.
                foreach (string s in new[] { LecteurSysteme + "\\", profil, Path.GetDirectoryName(profil), win, Path.Combine(win, "System32"), Path.Combine(win, "SysWOW64"), pd,
                                             Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                             Path.Combine(profil, @"AppData\LocalLow"), Path.Combine(profil, "AppData"), Environment.GetEnvironmentVariable("PUBLIC"),
                                             Environment.GetEnvironmentVariable("ProgramW6432"), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                                             Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFiles), Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFilesX86),
                                             Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Packages") })
                    A(r, s);
                interieurs = i; racines = r;
                proteges = p;
                protegesPrets = true;
            }
        }

        static bool Sous(string chemin, string dossier)
        {
            return chemin.Equals(dossier, StringComparison.OrdinalIgnoreCase) || chemin.StartsWith(dossier.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase);
        }

        // Vrai si rien ne doit jamais être effacé dans ce dossier (ni sous lui).
        public static bool Protege(string dossier)
        {
            PreparerProteges();
            if (string.IsNullOrEmpty(dossier) || dossier.StartsWith(@"\\")) return true;   // jamais un chemin réseau
            foreach (string p in proteges) if (Sous(dossier, p)) return true;
            foreach (string i in interieurs)
                if (Sous(dossier, i) && dossier.IndexOf(@"\config\systemprofile", StringComparison.OrdinalIgnoreCase) < 0) return true;
            return false;
        }

        public static bool Racine(string dossier)
        {
            PreparerProteges();
            return racines.Any(x => x.Equals(dossier.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase) || (dossier.Length <= 3 && x.Length <= 3 && x[0] == dossier[0]));
        }

        // Données de connexion (navigateurs, applis) : jamais touchées, quelle que soit la règle.
        public static bool Sensible(string chemin)
        {
            string nom = Path.GetFileName(chemin) ?? "";
            if (reNomSensible.IsMatch(nom) || reNomSensible2.IsMatch(nom)) return true;
            string bas = chemin.ToLowerInvariant();
            foreach (string s in segmentsSensibles) if (bas.Contains("\\" + s + "\\")) return true;
            var j = reJournalBase.Match(nom);
            if (j.Success)
            {
                try { if (File.Exists(Path.Combine(Path.GetDirectoryName(chemin) ?? "", j.Groups[1].Value))) return true; } catch { }
            }
            return false;
        }

        // Ce qu'une règle ne touche jamais : les données de connexion (Sensible) et, pour un navigateur, les données des sites.
        static bool Garde(RegleNettoyage r, string chemin)
        {
            if (Sensible(chemin)) return true;
            if (r.Categorie != "Navigateurs") return false;
            string bas = chemin.ToLowerInvariant();
            foreach (string s in segmentsSites) if (bas.Contains("\\" + s + "\\")) return true;
            return false;
        }

        // ===================== Appli ouverte : ses fichiers ne sont pas touchés =====================
        // Une appli Chromium (Chrome, Edge, Brave, Opera, Vivaldi…), Electron (Discord, Teams…) ou WebView2 tient le fichier
        // « lockfile » de son dossier de données tant qu'elle tourne ; Firefox et ses cousins tiennent « parent.lock » dans le
        // dossier du profil, sous Roaming, alors que leur cache est sous Local : le même dossier de l'autre côté est regardé aussi.
        static readonly string[] fichiersVerrou = { "lockfile", "parent.lock" };
        static readonly ConcurrentDictionary<string, KeyValuePair<DateTime, bool>> verrous = new ConcurrentDictionary<string, KeyValuePair<DateTime, bool>>(StringComparer.OrdinalIgnoreCase);

        // Le dossier de l'appli ouverte qui contient ce dossier (lui-même ou un dossier au-dessus), ou null.
        public static string AppliOuverte(string dossier)
        {
            if (string.IsNullOrEmpty(dossier) || dossier.StartsWith(@"\\")) return null;
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData).TrimEnd('\\');
            string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData).TrimEnd('\\');
            string d = dossier.TrimEnd('\\');
            for (int i = 0; i < 12 && d != null && d.Length > 3 && !Racine(d); i++)
            {
                if (Tenu(d)) return d;
                string autre = Sous(d, local) && local.Length > 0 ? roaming + d.Substring(local.Length)
                             : Sous(d, roaming) && roaming.Length > 0 ? local + d.Substring(roaming.Length) : null;
                if (autre != null && Tenu(autre)) return autre;
                d = Path.GetDirectoryName(d);
            }
            return null;
        }

        // Vrai si un fichier de verrou de ce dossier est tenu par une appli (ouvert sans partage : refusé). Gardé 5 secondes :
        // une règle regarde souvent les mêmes dossiers que la précédente.
        static bool Tenu(string d)
        {
            KeyValuePair<DateTime, bool> v;
            if (verrous.TryGetValue(d, out v) && (DateTime.UtcNow - v.Key).TotalSeconds < 5) return v.Value;
            bool tenu = false;
            foreach (string n in fichiersVerrou)
            {
                string f = Path.Combine(d, n);
                try
                {
                    if (!File.Exists(f)) continue;
                    using (new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.None)) { }
                }
                catch (IOException e)
                {
                    int code = e.HResult & 0xFFFF;
                    if (code == 32 || code == 33) { tenu = true; break; }   // partage refusé : l'appli le tient
                }
                catch { }
            }
            verrous[d] = new KeyValuePair<DateTime, bool>(DateTime.UtcNow, tenu);
            return tenu;
        }

        // Applis ouvertes en ce moment parmi celles de ces règles (d'après les dossiers trouvés par l'analyse).
        public static List<string> Ouvertes(IEnumerable<RegleNettoyage> liste)
        {
            var l = new List<string>();
            foreach (var r in liste)
            {
                if (r.Gestionnaire != null || r.Analyse == null || l.Contains(r.Titre)) continue;
                if (r.Analyse.Dossiers.Keys.ToList().Any(d => AppliOuverte(d) != null)) l.Add(r.Titre);
            }
            return l;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFileW(string nom, uint acces, uint partage, IntPtr securite, uint creation, uint options, IntPtr modele);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool SetFileInformationByHandle(Microsoft.Win32.SafeHandles.SafeFileHandle h, int classe, ref byte effacer, uint taille);

        public enum Effacement { Fait, EnCours, Refuse, Absent }

        // Efface un fichier seulement si aucune appli ne le tient ouvert. File.Delete efface aussi un fichier ouvert par une
        // appli qui le laisse effaçable (le cache de Chrome) : ici il est d'abord ouvert sans partage, ce qu'une appli qui le
        // tient fait échouer, puis marqué « à effacer » et fermé.
        public static Effacement Effacer(string chemin)
        {
            string p = chemin.Length >= 240 && !chemin.StartsWith(@"\\") ? @"\\?\" + chemin : chemin;
            using (var h = CreateFileW(p, 0x00010000 /* DELETE */, 0 /* aucun partage */, IntPtr.Zero, 3 /* OPEN_EXISTING */, 0x00200000 /* le lien lui-même */, IntPtr.Zero))
            {
                if (h.IsInvalid)
                {
                    int e = Marshal.GetLastWin32Error();
                    if (e == 32 || e == 33) return Effacement.EnCours;
                    if (e == 2 || e == 3) return Effacement.Absent;
                    return Effacement.Refuse;
                }
                byte oui = 1;
                // Refusé ici : un programme lancé depuis ce fichier (ou en lecture seule).
                if (!SetFileInformationByHandle(h, 4 /* FileDispositionInfo */, ref oui, 1)) return Marshal.GetLastWin32Error() == 5 ? Effacement.EnCours : Effacement.Refuse;
            }
            return Effacement.Fait;
        }

        // ===================== Détection : l'appli est-elle sur ce PC ? =====================
        static bool CleExiste(string detect)
        {
            string chemin = detect, valeur = null;
            int barre = detect.IndexOf('|');
            if (barre > 0) { chemin = detect.Substring(0, barre); valeur = detect.Substring(barre + 1); }
            int s = chemin.IndexOf('\\');
            string ruche = (s > 0 ? chemin.Substring(0, s) : chemin).ToUpperInvariant(), sous = s > 0 ? chemin.Substring(s + 1) : "";
            var essais = new List<KeyValuePair<string, RegistryKey>>();
            try
            {
                switch (ruche)
                {
                    case "HKCU": case "HKEY_CURRENT_USER": essais.Add(new KeyValuePair<string, RegistryKey>("HKCU", Registry.CurrentUser)); break;
                    case "HKLM": case "HKEY_LOCAL_MACHINE":
                        essais.Add(new KeyValuePair<string, RegistryKey>("HKLM64", RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)));
                        essais.Add(new KeyValuePair<string, RegistryKey>("HKLM32", RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32)));
                        break;
                    case "HKCR": case "HKEY_CLASSES_ROOT": essais.Add(new KeyValuePair<string, RegistryKey>(null, Registry.ClassesRoot)); break;
                    case "HKU": case "HKEY_USERS": essais.Add(new KeyValuePair<string, RegistryKey>("HKU", Registry.Users)); break;
                }
                foreach (var e in essais)
                {
                    var b = e.Value;
                    try
                    {
                        if (e.Key != null && !PeutExisterCle(e.Key, b, sous)) continue;
                        using (var k = b.OpenSubKey(sous, false))
                        {
                            if (k == null) continue;
                            if (valeur == null || k.GetValue(valeur) != null) return true;
                        }
                    }
                    catch { }
                }
            }
            catch { }
            return false;
        }

        // Une appli absente n'est pas cherchée chemin par chemin : ses premiers dossiers (sous AppData, Program Files…) ou ses
        // premières clés (sous Software) sont d'abord cherchés dans la liste de leur parent, lue une seule fois par détection.
        // Plus rapide, et plus de centaines d'essais d'ouvrir les dossiers d'applis précises (navigateurs, VPN…), ce que font
        // les logiciels qui volent des mots de passe (voir AppliSensible).
        static ConcurrentDictionary<string, HashSet<string>> listes = new ConcurrentDictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        static volatile string[] racinesDetection;

        static HashSet<string> Liste(string cle, Func<IEnumerable<string>> lire)
        {
            return listes.GetOrAdd(cle, delegate (string x)
            {
                try { return new HashSet<string>(lire(), StringComparer.OrdinalIgnoreCase); }
                catch { return null; }   // illisible : on essaie le chemin comme avant
            });
        }

        static string[] RacinesDetection()
        {
            var l = new List<string>();
            foreach (string v in new[] { "localappdata", "appdata", "locallowappdata", "programdata", "programfiles", "commonprogramfiles", "documents", "userprofile" })
                foreach (string x in Valeurs(v)) if (!string.IsNullOrEmpty(x) && x.Length > 3) l.Add(Norm(x));
            return l.Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(x => x.Length).ToArray();
        }

        static bool PeutExister(string chemin)
        {
            var racines = racinesDetection;
            if (racines == null) racinesDetection = racines = RacinesDetection();
            string racine = racines.FirstOrDefault(x => chemin.Length > x.Length + 1 && chemin[x.Length] == '\\' && chemin.StartsWith(x, StringComparison.OrdinalIgnoreCase));
            if (racine == null) return true;
            string[] seg = chemin.Substring(racine.Length + 1).Split('\\');
            string parent = racine;
            for (int i = 0; i < seg.Length && i < 2; i++)
            {
                string d = parent;
                var h = Liste("F|" + d, delegate { return Directory.EnumerateFileSystemEntries(d).Select(x => x.Substring(x.LastIndexOf('\\') + 1)); });
                if (h == null) return true;
                string s = seg[i];
                if (Joker(s)) return h.Any(x => Correspond(x, s));
                if (!h.Contains(s)) return false;
                parent = parent + "\\" + s;
            }
            return true;
        }

        static bool PeutExisterCle(string ruche, RegistryKey b, string sous)
        {
            string[] seg = sous.Split(new[] { '\\' }, StringSplitOptions.RemoveEmptyEntries);
            string parent = "";
            for (int i = 0; i < seg.Length && i < 4; i++)
            {
                string p = parent;
                var h = Liste("R|" + ruche + "|" + p, delegate
                {
                    if (p.Length == 0) return b.GetSubKeyNames();
                    using (var k = b.OpenSubKey(p, false)) return k == null ? new string[0] : k.GetSubKeyNames();
                });
                if (h == null) return true;
                if (!h.Contains(seg[i])) return false;
                parent = p.Length == 0 ? seg[i] : p + "\\" + seg[i];
            }
            return true;
        }

        static bool FichierExiste(string chemin)
        {
            foreach (string c in Developper(chemin))
            {
                try
                {
                    if (!LecteurPret(c) || !PeutExister(c)) continue;
                    if (!Joker(c)) { if (Directory.Exists(c) || File.Exists(c)) return true; continue; }
                    string parent = Path.GetDirectoryName(c), nom = Path.GetFileName(c);
                    if (string.IsNullOrEmpty(parent)) continue;
                    foreach (string d in Dossiers(parent))
                    {
                        if (!Joker(nom)) { if (Directory.Exists(Path.Combine(d, nom)) || File.Exists(Path.Combine(d, nom))) return true; continue; }
                        foreach (var i in new DirectoryInfo(d).EnumerateFileSystemInfos()) if (Correspond(i.Name, nom)) return true;
                    }
                }
                catch { }
            }
            return false;
        }

        public static bool Detecter(RegleNettoyage r)
        {
            if (r.Gestionnaire != null)
            {
                if (!CleExiste(@"HKLM\" + BaseGestionnaires + "\\" + r.Gestionnaire)) return false;
            }
            if (r.Detect.Count == 0 && r.DetectFile.Count == 0) return true;
            foreach (string d in r.Detect) if (CleExiste(d)) return true;
            foreach (string f in r.DetectFile) if (FichierExiste(f)) return true;
            return false;
        }

        // Les règles montrées pour ce PC (applis présentes), dans l'ordre des règles. Plusieurs à la fois : c'est surtout
        // de l'attente du registre et du disque.
        public static List<RegleNettoyage> Detectees()
        {
            var chrono = Stopwatch.StartNew();
            lecteurs = new ConcurrentDictionary<char, bool>();
            listes = new ConcurrentDictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
            racinesDetection = null;
            var tout = Charger().Where(r => !r.Masquee).ToList();
            var garder = new bool[tout.Count];
            Parallel.For(0, tout.Count, new ParallelOptions { MaxDegreeOfParallelism = Fils }, delegate (int i)
            {
                var r = tout[i];
                bool d = false;
                try { d = Detecter(r); } catch { }
                r.Detectee = d;
                if (d && r.Gestionnaire == null && !r.Fichiers.Any(k => Developper(k.Chemin).Any(c => !Protege(BaseSansJoker(c))))) d = false;   // tout est dans tes dossiers
                garder[i] = d;
            });
            var l = new List<RegleNettoyage>();
            for (int i = 0; i < tout.Count; i++) if (garder[i]) l.Add(tout[i]);
            Programme.Trace("Nettoyage : " + l.Count + " règles pour ce PC, trouvées en " + chrono.ElapsedMilliseconds + " ms");
            return l;
        }

        // Fils de l'analyse : le disque répond plus vite à plusieurs demandes à la fois (SSD surtout).
        static int Fils { get { return Math.Max(4, Math.Min(16, Environment.ProcessorCount * 2)); } }

        static string BaseSansJoker(string c)
        {
            int j = c.IndexOfAny(new[] { '*', '?' });
            if (j < 0) return c;
            int s = c.LastIndexOf('\\', j);
            return s > 2 ? c.Substring(0, s) : c.Substring(0, Math.Min(3, c.Length));
        }

        // ===================== Parcours des fichiers d'une règle =====================
        // surFichier(fichier, dossierDeBase) ; dossiers : les dossiers à retirer s'ils sont vides (REMOVESELF), du plus profond au moins profond.
        // sauter(dossierDeBase) : vrai pour ne pas y entrer (appli ouverte, au nettoyage).
        static void Parcourir(RegleNettoyage r, Action<FileInfo, string> surFichier, List<string> dossiers, Func<bool> arret, AnalyseNettoyage a, Func<string, bool> sauter = null)
        {
            DateTime limite = DateTime.Now.AddHours(-2);
            foreach (var k in r.Fichiers)
            {
                if (arret != null && arret()) return;
                if (k.Motifs.Length == 1 && k.Motifs[0].Equals("RemoveEmptyFoldersOnly", StringComparison.OrdinalIgnoreCase)) continue;
                foreach (string c in Developper(k.Chemin))
                {
                    foreach (string d in Dossiers(c))
                    {
                        if (arret != null && arret()) return;
                        if (Protege(d)) continue;
                        bool racine = Racine(d);
                        bool tout = k.Motifs.Any(x => x == "*" || x == "*.*");
                        if (racine && (k.Recurse || tout)) continue;   // jamais tout le contenu d'une racine
                        try { var di = new DirectoryInfo(d); if (Lien(di)) continue; } catch { continue; }
                        if (sauter != null && sauter(d)) continue;
                        Descendre(r, k, d, d, surFichier, dossiers, arret, limite, a, 0);
                        if (k.RetirerDossiers && dossiers != null && !racine) dossiers.Add(d);
                    }
                }
            }
        }

        static void Descendre(RegleNettoyage r, CleFichier k, string baseDossier, string d, Action<FileInfo, string> surFichier, List<string> dossiers, Func<bool> arret, DateTime limite, AnalyseNettoyage a, int profondeur)
        {
            if (profondeur > 40 || (arret != null && arret())) return;
            IEnumerable<FileSystemInfo> contenu;
            try { contenu = new DirectoryInfo(d).EnumerateFileSystemInfos().ToList(); }
            catch (Exception e) { if (a != null && a.Erreur == null && !(e is DirectoryNotFoundException)) a.Erreur = e.Message; return; }
            foreach (var i in contenu)
            {
                try
                {
                    var sd = i as DirectoryInfo;
                    if (sd != null)
                    {
                        if (!k.Recurse || Lien(sd) || Protege(sd.FullName) || Garde(r, sd.FullName + "\\x")) continue;
                        // Corbeille : seulement la tienne (celle que Windows vide), pas celle des autres comptes du PC.
                        if (profondeur == 0 && r.Id == IdCorbeille && sd.Name.StartsWith("S-", StringComparison.OrdinalIgnoreCase) && !sd.Name.Equals(MonSid, StringComparison.OrdinalIgnoreCase)) continue;
                        Descendre(r, k, baseDossier, sd.FullName, surFichier, dossiers, arret, limite, a, profondeur + 1);
                        if (k.RetirerDossiers && dossiers != null) dossiers.Add(sd.FullName);
                        continue;
                    }
                    var f = i as FileInfo;
                    if (f == null || Lien(f)) continue;
                    if (f.Name.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;   // apparence du dossier : jamais
                    if (!k.Motifs.Any(m => Correspond(f.Name, m))) continue;
                    if (Garde(r, f.FullName) || Exclu(r, f)) continue;
                    if (r.Recents && f.LastWriteTime > limite) continue;
                    surFichier(f, baseDossier);
                }
                catch { }
            }
        }

        static bool Exclu(RegleNettoyage r, FileInfo f)
        {
            if (r.Exclusions.Count == 0) return false;
            string dossier = f.DirectoryName ?? "";
            foreach (var e in r.Exclusions)
            {
                foreach (string c in Developper(e.Dossier))
                {
                    bool dedans;
                    if (Joker(c))
                    {
                        // Comparaison segment par segment (jokers permis) : même début, puis tout ce qui est dessous si PATH.
                        string[] a = c.TrimEnd('\\').Split('\\'), b = dossier.Split('\\');
                        if (b.Length < a.Length || (!e.Chemin && b.Length != a.Length)) continue;
                        dedans = true;
                        for (int i = 0; i < a.Length && dedans; i++) dedans = Correspond(b[i], a[i]);
                    }
                    else dedans = e.Chemin ? Sous(dossier, c) : dossier.Equals(c.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
                    if (!dedans) continue;
                    if (e.Motif == null || e.Motif.Split(';').Any(m => Correspond(f.Name, m.Trim()))) return true;
                }
            }
            return false;
        }

        // ===================== Analyse : ce qui partirait, sans rien effacer =====================
        // Les règles de fichiers sur plusieurs fils à la fois ; les nettoyeurs de Windows un par un sur un fil à part, en même
        // temps (cochés d'abord, les anciennes mises à jour en dernier : c'est le plus long). progres(faites, total, règle
        // qui vient de finir) après chaque règle, depuis un fil de fond ; une dernière fois avec null quand tout est fini.
        public static void Analyser(IList<RegleNettoyage> liste, Action<int, int, RegleNettoyage> progres, Func<bool> arret)
        {
            var chrono = Stopwatch.StartNew();
            int total = liste.Count, faites = 0;
            object vp = new object();
            Action<RegleNettoyage> fini = delegate (RegleNettoyage r)
            {
                int n = Interlocked.Increment(ref faites);
                if (progres == null) return;
                lock (vp) { try { progres(n, total, r); } catch { } }
            };
            var gest = liste.Where(r => r.Gestionnaire != null)
                            .OrderBy(r => r.Gestionnaire.Equals("Update Cleanup", StringComparison.OrdinalIgnoreCase) ? 2 : r.ParDefaut ? 0 : 1).ToList();
            var fich = liste.Where(r => r.Gestionnaire == null).OrderBy(r => r.ParDefaut ? 0 : 1).ToList();
            // Essais Defender sur GitHub seulement (test.yml, entrée cleanup) : seq = une règle à la fois ; sansnav = sans les navigateurs.
            string essai = Environment.GetEnvironmentVariable("TWEAKIUM_ESSAI_NETTOYAGE") ?? "";
            int fils = essai.Contains("seq") ? 1 : Fils;
            if (essai.Contains("sansnav")) fich = fich.Where(r => r.Categorie != "Navigateurs").ToList();
            var tg = Task.Factory.StartNew(delegate ()
            {
                foreach (var r in gest)
                {
                    if (arret != null && arret()) return;
                    r.Analyse = AnalyserUne(r, arret);
                    fini(r);
                }
            }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
            try
            {
                Parallel.ForEach(Partitioner.Create(fich, EnumerablePartitionerOptions.NoBuffering), new ParallelOptions { MaxDegreeOfParallelism = fils },
                    delegate (RegleNettoyage r, ParallelLoopState etat)
                    {
                        if (arret != null && arret()) { etat.Stop(); return; }
                        r.Analyse = AnalyserUne(r, arret);
                        fini(r);
                    });
            }
            catch (AggregateException x) { Programme.Trace("Nettoyage : analyse, " + x.InnerException.Message); }
            long tFichiers = chrono.ElapsedMilliseconds;
            try { tg.Wait(); } catch { }
            var lentes = liste.Where(r => r.Analyse != null && r.Analyse.Millisecondes >= 400).OrderByDescending(r => r.Analyse.Millisecondes).Take(8)
                              .Select(r => r.Nom + " " + r.Analyse.Millisecondes + " ms").ToArray();
            Programme.Trace("Nettoyage : " + total + " règles analysées en " + chrono.ElapsedMilliseconds + " ms (fichiers : " + tFichiers + " ms, " + fils + " fils" + (essai.Length > 0 ? ", essai " + essai : "") + ")"
                            + (lentes.Length > 0 ? " ; les plus lentes : " + string.Join(", ", lentes) : ""));
            if (progres != null) { lock (vp) { try { progres(total, total, null); } catch { } } }
        }

        public static AnalyseNettoyage AnalyserUne(RegleNettoyage r, Func<bool> arret)
        {
            var a = new AnalyseNettoyage();
            var chrono = Stopwatch.StartNew();
            try
            {
                if (r.Gestionnaire != null)
                {
                    string err;
                    a.Octets = Gestionnaires.Executer(r.Gestionnaire, false, 90000, null, arret, out err);
                    a.Erreur = err;
                    return a;
                }
                bool corbeille = r.Id == IdCorbeille;
                Parcourir(r, delegate (FileInfo f, string b)
                {
                    long t = 0;
                    try { t = f.Length; } catch { }
                    a.Octets += t;
                    a.Fichiers++;
                    long[] v;
                    if (!a.Dossiers.TryGetValue(b, out v)) { v = new long[2]; a.Dossiers[b] = v; }
                    v[0] += t; v[1]++;
                    if (a.Exemples.Count >= AnalyseNettoyage.MaxExemples) return;
                    if (!corbeille) { a.Exemples.Add(f.FullName); a.TaillesExemples.Add(t); return; }
                    // Corbeille : le vrai nom du fichier supprimé est écrit dans son fichier $I.
                    long taille = 0;
                    string vrai = f.Name.StartsWith("$I", StringComparison.OrdinalIgnoreCase) ? NomDansCorbeille(f.FullName, out taille) : null;
                    if (vrai != null) { a.Exemples.Add(vrai); a.TaillesExemples.Add(taille); }
                }, null, arret, a);
            }
            catch (Exception e) { a.Erreur = e.Message; }
            finally { a.Millisecondes = chrono.ElapsedMilliseconds; }
            return a;
        }

        public const string IdCorbeille = "Winapp2:Windows Recycle Bin";
        static string monSid;
        static string MonSid
        {
            get
            {
                if (monSid == null) { try { monSid = System.Security.Principal.WindowsIdentity.GetCurrent().User.Value; } catch { monSid = ""; } }
                return monSid;
            }
        }

        // Fichier $I de la corbeille : version (8 octets), taille (8), date (8), puis le chemin d'origine (version 1 :
        // 260 caractères fixes ; version 2 : longueur sur 4 octets puis le chemin). null si illisible.
        public static string NomDansCorbeille(string fichierI, out long taille)
        {
            taille = 0;
            try
            {
                byte[] o = File.ReadAllBytes(fichierI);
                if (o.Length < 28 || o.Length > 70000) return null;
                long version = BitConverter.ToInt64(o, 0);
                taille = BitConverter.ToInt64(o, 8);
                string nom;
                if (version == 2 && o.Length >= 28) { int n = BitConverter.ToInt32(o, 24); if (n <= 0 || 28 + n * 2 > o.Length) return null; nom = Encoding.Unicode.GetString(o, 28, n * 2); }
                else if (version == 1) nom = Encoding.Unicode.GetString(o, 24, Math.Min(520, o.Length - 24));
                else return null;
                nom = nom.TrimEnd('\0');
                return nom.Length >= 3 ? nom : null;
            }
            catch { return null; }
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SHEmptyRecycleBin(IntPtr hwnd, string pszRootPath, uint dwFlags);

        // ===================== Nettoyage =====================
        // o : l'opération à faire avancer (peut être null). Une seule à la fois (page ou tuile).
        public static BilanNettoyage Nettoyer(IList<RegleNettoyage> liste, Operation o, Func<bool> arret)
        {
            var b = new BilanNettoyage();
            lock (verrou)
            {
                if (enCours) { b.Erreurs.Add("Un nettoyage est déjà en cours."); return b; }
                enCours = true;
            }
            try
            {
                long prevu = Math.Max(1, liste.Where(r => r.Analyse != null && r.Analyse.Octets > 0).Sum(r => r.Analyse.Octets));
                long faitAvant = 0;
                foreach (var r in liste)
                {
                    if (arret != null && arret()) { b.Arrete = true; break; }
                    if (o != null) Progression.Etape(o, Libelle(r));
                    long avant = b.Octets;
                    try
                    {
                        if (Programme.Simulation) { b.Octets += r.Analyse != null ? Math.Max(0, r.Analyse.Octets) : 0; b.Regles++; continue; }
                        if (r.Gestionnaire != null)
                        {
                            string err;
                            long base0 = b.Octets;
                            int delai = r.Gestionnaire.Equals("Update Cleanup", StringComparison.OrdinalIgnoreCase) ? 45 * 60000 : 10 * 60000;
                            long libere = Gestionnaires.Executer(r.Gestionnaire, true, delai, delegate (long x)
                            {
                                if (o != null) Progression.Octets(o, Math.Min(prevu, faitAvant + x), prevu, true);
                            }, arret, out err);
                            if (err != null) b.Erreurs.Add(r.Titre + " · " + err);
                            if (libere > 0) b.Octets = base0 + libere;
                            else if (err == null && r.Analyse != null && r.Analyse.Octets > 0) b.Octets = base0 + r.Analyse.Octets;
                        }
                        else if (r.Id == IdCorbeille && SHEmptyRecycleBin(IntPtr.Zero, null, 0x7) == 0)
                        {
                            // Corbeille vidée par Windows lui-même (tous les disques, icône du Bureau mise à jour).
                            if (r.Analyse != null && r.Analyse.Octets > 0) { b.Octets += r.Analyse.Octets; b.Fichiers += r.Analyse.Fichiers; }
                        }
                        else
                        {
                            var dossiers = new List<string>();
                            bool ouverte = false;
                            Parcourir(r, delegate (FileInfo f, string bd)
                            {
                                long t = 0;
                                try { t = f.Length; } catch { }
                                try
                                {
                                    if ((f.Attributes & FileAttributes.ReadOnly) != 0) f.Attributes &= ~FileAttributes.ReadOnly;
                                    switch (Effacer(f.FullName))
                                    {
                                        case Effacement.Fait: b.Octets += t; b.Fichiers++; break;
                                        case Effacement.EnCours: b.EnCours++; break;
                                        case Effacement.Refuse: b.Refuses++; break;
                                    }
                                }
                                catch (UnauthorizedAccessException) { b.Refuses++; }
                                catch (IOException) { b.EnCours++; }
                                catch { b.Refuses++; }
                                if (o != null && (b.Fichiers & 63) == 0) Progression.Octets(o, Math.Min(prevu, faitAvant + (b.Octets - avant)), prevu, true);
                            }, dossiers, arret, null, delegate (string d)
                            {
                                // Appli ouverte (Chrome, Discord…) : rien dans son dossier. Vider son cache pendant qu'elle s'en sert
                                // la laisse écrire dans un dossier disparu (pages sans CSS ni images jusqu'à sa relance).
                                if (AppliOuverte(d) == null) return false;
                                ouverte = true;
                                return true;
                            });
                            if (ouverte && !b.Ouvertes.Contains(r.Titre)) b.Ouvertes.Add(r.Titre);
                            // Dossiers vidés (REMOVESELF) : retirés seulement s'ils sont vides, du plus profond au moins profond.
                            foreach (string d in dossiers.Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(x => x.Length))
                            {
                                try { if (!Protege(d) && !Racine(d) && Directory.Exists(d) && !Directory.EnumerateFileSystemEntries(d).Any()) Directory.Delete(d, false); }
                                catch { }
                            }
                        }
                        b.Regles++;
                    }
                    catch (Exception e) { b.Erreurs.Add(r.Titre + " · " + e.Message); }
                    faitAvant += Math.Max(b.Octets - avant, r.Analyse != null ? Math.Max(0, r.Analyse.Octets) : 0);
                    if (o != null) Progression.Octets(o, Math.Min(prevu, faitAvant), prevu, true);
                }
            }
            finally { enCours = false; }
            Journal.Ecrire("Nettoyage : " + U.Taille(b.Octets) + " libérés (" + b.Fichiers + " fichiers supprimés, " + b.EnCours + " en cours d'utilisation laissés).", "Info");
            if (b.Ouvertes.Count > 0) Journal.Ecrire("Nettoyage : ouvert, donc pas touché : " + string.Join(", ", b.Ouvertes.ToArray()) + ".", "Info");
            foreach (string e in b.Erreurs.Take(10)) Journal.Ecrire("Nettoyage : " + e, "Attention");
            return b;
        }

        // ===================== Sélection d'office (tuile de l'Accueil) et confirmation =====================
        // Ce qui est coché d'office sur la page, comme dans FluentCleaner : la corbeille et les caches des shaders compris.
        public static List<RegleNettoyage> SelectionSure()
        {
            return Detectees().Where(r => r.ParDefaut).ToList();
        }

        public const string TexteJamais = "Tes documents, images, vidéos, Bureau, téléchargements et OneDrive. Les mots de passe, cookies, historique et onglets des navigateurs. Les réglages, le registre, Defender et l'Observateur d'événements.";

        // Fenêtre « Nettoyer le PC ? » : la taille, ce qui part (les plus gros d'abord), ce qui n'est jamais touché.
        // Textes en français : la fenêtre les traduit (les tailles sont déjà dans la langue choisie).
        // ouvertes : les applis ouvertes à signaler (null : regardées sur le disque).
        public static ContenuBoite Confirmation(IList<RegleNettoyage> liste, bool depuisAccueil, List<string> ouvertes = null)
        {
            var avec = liste.Where(r => r.Analyse != null && r.Analyse.Octets != 0).OrderByDescending(r => r.Analyse.Octets).ToList();
            long total = avec.Where(r => r.Analyse.Octets > 0).Sum(r => r.Analyse.Octets);
            var c = new ContenuBoite();
            c.Titre = "Nettoyer le PC ?";
            c.Glyphe = Glyphe;
            c.Couleur = Couleur;
            c.CouleurPrincipal = Couleur;
            bool rouge = avec.Any(r => r.Niveau == "C");
            bool orange = avec.Any(r => r.Niveau == "A");
            c.Intro = rouge ? "Environ " + U.Taille(total) + " vont partir. Tu as coché au moins une ligne rouge : relis « À savoir » avant de valider."
                    : orange ? "Environ " + U.Taille(total) + " vont partir. Presque tout se refait tout seul ou ne sert plus ; ce qui change pour toi est dans « À savoir »."
                    : "Environ " + U.Taille(total) + " vont partir, sans risque : tout ce qui part se refait tout seul ou ne sert plus.";
            var lignes = new List<string>();
            foreach (var r in avec.Take(8))
                lignes.Add("• " + Libelle(r) + " : " + (r.Analyse.Octets < 0 ? "taille inconnue" : U.Taille(r.Analyse.Octets)));
            if (avec.Count > 8)
            {
                long reste = avec.Skip(8).Where(r => r.Analyse.Octets > 0).Sum(r => r.Analyse.Octets);
                lignes.Add("• et " + (avec.Count - 8) + " autres petites choses : " + U.Taille(reste));
            }
            c.Blocs.Add(new[] { "Ce qui part", string.Join("\n", lignes.ToArray()) });
            // Les lignes orange ou rouges : leur conséquence, une fois chacune.
            var savoir = avec.Where(r => r.Niveau != "S" && !string.IsNullOrEmpty(r.Consequence)).OrderByDescending(r => r.Niveau == "C")
                             .Select(r => "• " + Libelle(r) + " : " + r.Consequence).Distinct().Take(6).ToArray();
            if (savoir.Length > 0) c.Blocs.Add(new[] { "À savoir", string.Join("\n", savoir) });
            // Applis ouvertes : leurs fichiers seront laissés, autant le dire avant (le temps de les fermer).
            if (ouvertes == null) ouvertes = Ouvertes(avec);
            if (ouvertes.Count == 1) c.Blocs.Add(new[] { "Ouvert en ce moment", ouvertes[0] + " : Tweakium ne touche pas aux fichiers d'une appli ouverte. Ferme-la avant de valider pour la nettoyer aussi." });
            else if (ouvertes.Count > 1) c.Blocs.Add(new[] { "Ouvert en ce moment", string.Join(", ", ouvertes.ToArray()) + " : Tweakium ne touche pas aux fichiers d'une appli ouverte. Ferme-les avant de valider pour les nettoyer aussi." });
            c.Blocs.Add(new[] { "Jamais touché", TexteJamais });
            if (depuisAccueil) c.Blocs.Add(new[] { "Pas coché ici", "Windows.old, la copie pour « Réinitialiser ce PC », les anciens pilotes et mises à jour : tu peux les choisir sur la page Nettoyage." });
            if (depuisAccueil) c.Choix.Add(new Choix("Choisir sur la page", MessageBoxResult.No) { Lien = true, Glyphe = "E8FD" });
            c.Choix.Add(new Choix("Annuler", MessageBoxResult.Cancel));
            c.Choix.Add(new Choix("Nettoyer (" + U.Taille(total) + ")", MessageBoxResult.Yes) { Principal = true, Glyphe = Glyphe });
            return c;
        }

        // Captures : la confirmation de la tuile avec des tailles d'exemple (rien n'est lu sur le disque).
        public static ContenuBoite ConfirmationExemple(List<string> ouvertes = null)
        {
            var tailles = new Dictionary<string, long>
            {
                { "Winapp2:Windows Temporary Files", 1524629504L }, { "Winapp2:Google Chrome Caches", 851443712L }, { "Winapp2:Windows Update", 671088640L },
                { "Winapp2:Microsoft Edge Caches", 398458880L }, { "Winsys2:Thumbnails", 220200960L }, { "Winapp2:Windows Logs", 125829120L },
                { "Winapp2:Mozilla Firefox Caches", 157286400L }, { "Winsys:Windows Upgrade Log Files", 100663296L }, { "Winapp2:Windows Font Cache", 31457280L },
                { "Winapp2:Windows Installer", 20971520L }, { "Winapp2:Windows Cryptographic Services", 15728640L },
                { IdCorbeille, 2147483648L }, { "Winapp2:Microsoft DirectX Shader Cache", 314572800L }
            };
            var l = new List<RegleNettoyage>();
            foreach (var kv in tailles)
            {
                var r = Charger().FirstOrDefault(x => x.Id == kv.Key && !x.Masquee);
                if (r == null) continue;
                var copie = new RegleNettoyage { Id = r.Id, Nom = r.Nom, Source = r.Source, Appli = r.Appli, Nature = r.Nature, Niveau = r.Niveau, Consequence = r.Consequence, Analyse = new AnalyseNettoyage() };
                copie.Analyse.Octets = kv.Value;
                l.Add(copie);
            }
            return Confirmation(l, true, ouvertes ?? new List<string>());
        }

        // « Google Chrome · Cache », « Fichiers temporaires de Windows » (en français : traduit à l'affichage, morceau par morceau).
        public static string Libelle(RegleNettoyage r)
        {
            return r.Titre + (string.IsNullOrEmpty(r.Nature) || r.Nature == "Windows" || r.Titre.IndexOf(r.Nature, StringComparison.OrdinalIgnoreCase) >= 0 ? "" : " · " + r.Nature);
        }

        // Phrase de fin (tuile, page, notification), en français : traduite à l'affichage.
        public static string Fin(BilanNettoyage b)
        {
            if (Programme.Simulation) return "Simulation : " + U.Taille(b.Octets) + " seraient partis, rien n'a été supprimé.";
            string s = U.Taille(b.Octets) + " libérés.";
            if (b.EnCours > 0) s += "\n" + b.EnCours + " fichiers ouverts par une appli sont restés : ferme-la, puis relance le nettoyage.";
            if (b.Ouvertes.Count == 1) s += "\nAppli ouverte, donc pas touchée : " + b.Ouvertes[0] + ". Ferme-la, puis relance le nettoyage.";
            else if (b.Ouvertes.Count > 1) s += "\nApplis ouvertes, donc pas touchées : " + string.Join(", ", b.Ouvertes.ToArray()) + ". Ferme-les, puis relance le nettoyage.";
            return s;
        }

        // ===================== Vérifications de l'auto-test =====================
        public static IEnumerable<KeyValuePair<bool, string>> Verifications()
        {
            var res = new List<KeyValuePair<bool, string>>();
            Action<bool, string> V = delegate (bool ok, string quoi) { res.Add(new KeyValuePair<bool, string>(ok, "Nettoyage : " + quoi)); };
            try
            {
                var lu = Lire("[Essai Caches *]\nLangSecRef=3021\nDetectFile=%WinDir%\nDefault=False\nFileKey1=%Temp%\\a|*.log;*.tmp|RECURSE\nFileKey2=%Temp%\\b|*|REMOVESELF\nExcludeKey1=FILE|%Temp%\\a\\|garde.log\nRegKey1=HKCU\\Software\\X\n", "Essai");
                var e = lu.FirstOrDefault();
                V(lu.Count == 1 && e != null && e.Nom == "Essai Caches" && e.Fichiers.Count == 2 && e.Fichiers[0].Recurse && !e.Fichiers[0].RetirerDossiers && e.Fichiers[1].RetirerDossiers
                  && e.Fichiers[0].Motifs.Length == 2 && e.Exclusions.Count == 1 && !e.DefautIni && e.DetectFile.Count == 1, "lecture du format Winapp2 (FileKey, RECURSE, REMOVESELF, ExcludeKey, Default)");
                V(Correspond("a.log", "*.log") && !Correspond("a.logx", "*.log") && Correspond("Code Cache", "*Cache*") && Correspond("f_000001", "f_??????") && !Correspond("Cookies", "*.log"), "jokers des noms de fichiers");

                var tout = Charger();
                Func<string, RegleNettoyage> R = delegate (string id) { return tout.FirstOrDefault(x => x.Id == id); };
                var mdp = R("Winapp2:Google Chrome Saved Usernames & Passwords");
                var hist = R("Winapp2:Google Chrome Web Browsing History");
                var cook = R("Winapp2:Mozilla Firefox Web Browsing Cookies");
                var cache = R("Winapp2:Google Chrome Caches");
                var evt = R("Winapp2:Windows Event Logs");
                var def = R("Winsys:Windows Defender Files");
                var wer = R("Winsys2:Windows Error Reporting Files");
                var old = R("Winsys:Previous Windows Installation");
                var tmp = R("Winapp2:Windows Temporary Files");
                V(tout.Count > 4000, tout.Count + " règles lues dans l'exe (Winapp2, Winsys, Winsys2, AI Tools)");
                var gpt = R("AITools:ChatGPT Desktop Cache"); var ollama = R("AITools:Ollama Logs");
                V(gpt != null && !gpt.Masquee && !gpt.ParDefaut && gpt.Categorie == "Applications" && ollama != null && !ollama.Masquee && !ollama.ParDefaut,
                  "caches de ChatGPT et de Codex, journaux d'Ollama (pack AI Tools de FluentCleaner) : montrés si l'appli est là, jamais cochés d'office");
                V(mdp != null && mdp.Masquee && hist != null && hist.Masquee && cook != null && cook.Masquee, "mots de passe, historique et cookies des navigateurs jamais montrés");
                V(cache != null && !cache.Masquee && cache.Niveau == "S" && cache.ParDefaut && cache.Categorie == "Navigateurs", "cache de Chrome : montré, sans risque, coché d'office");
                V(evt != null && evt.Masquee && def != null && def.Masquee && wer != null && wer.Masquee, "journaux d'événements, Defender et rapports d'erreurs (ancien blocage) jamais utilisés");
                V(old != null && !old.Masquee && old.Niveau == "C" && !old.ParDefaut, "Windows.old : Risqué, jamais coché d'office");
                V(tmp != null && tmp.Recents && tmp.ParDefaut, "fichiers temporaires de Windows : ceux des 2 dernières heures gardés");
                var montrees = tout.Where(x => !x.Masquee).ToList();
                V(montrees.All(x => !string.IsNullOrEmpty(x.Explication) && !string.IsNullOrEmpty(x.Consequence) && !string.IsNullOrEmpty(x.Nature) && Categories.Contains(x.Categorie)),
                  montrees.Count + " règles montrables, chacune avec ce qui part, ce qui se passe après et sa catégorie");
                V(montrees.All(x => x.ParDefaut == x.DefautIni) && !montrees.Any(x => x.ParDefaut && x.Niveau == "C"), "coché d'office comme FluentCleaner (Default de l'ini), rien de rouge");
                var corb = R(IdCorbeille);
                var shad = R("Winapp2:Microsoft DirectX Shader Cache");
                V(corb != null && !corb.Masquee && corb.ParDefaut && corb.Niveau == "A" && shad != null && shad.ParDefaut, "corbeille et cache des shaders cochés d'office, comme dans FluentCleaner");
                var werF = R("Winapp2:Windows Error Reporting");
                V(werF == null || (werF.ParDefaut == werF.DefautIni && werF.Niveau == "A" && werF.Consequence.Contains("Diagnostic")), "rapports de plantage : comme FluentCleaner, en orange (la page Diagnostic s'en sert)");
                var songs = R("Winapp2:Spotify - Downloaded Songs");
                V(songs != null && !songs.Masquee && songs.Niveau == "A" && songs.Nature == "Musique téléchargée", "musique téléchargée de Spotify : montrée, en orange, comme dans FluentCleaner");

                string profil = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                V(Protege(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) + "\\My Games\\x") && Protege(Telechargements.DossierTelechargements) && Protege(Programme.Dossier)
                  && Protege(Path.Combine(Path.GetTempPath(), "Tweakium")) && !Protege(Path.Combine(Path.GetTempPath(), "autre")), "dossiers protégés (Documents, Téléchargements, Tweakium)");
                V(Sensible(profil + @"\AppData\Local\Google\Chrome\User Data\Default\Network\Cookies") && Sensible(profil + @"\x\Login Data-journal") && Sensible(profil + @"\x\Local Storage\leveldb\000003.log")
                  && !Sensible(profil + @"\AppData\Local\Google\Chrome\User Data\Default\Cache\Cache_Data\f_000001"), "fichiers de connexion jamais touchés, caches oui");
                var sens = new[] { "Winapp2:Bitwarden", "Winapp2:Telegram Desktop", "Winapp2:NordVPN", "Winapp2:FileZilla", "Winapp2:Bitcoin", "Winapp2:Thunderbird Caches" }.Select(R).ToList();
                var discord = R("Winapp2:Discord");
                V(sens.All(x => x != null && x.Masquee) && discord != null && !AppliSensible(discord), "applis à mots de passe, clés ou sessions (gestionnaires, portefeuilles, FTP, VPN, messageries, e-mail) jamais cherchées");
                var natNav = new[] { "Caches", "Shopping Insights", "Privacy Sandbox", "Storage Quota Manager", "Autoplay Preferences" }.Select(x => R("Winapp2:Brave " + x)).Where(x => x != null && !x.Masquee).Select(x => x.Nature).ToList();
                V(natNav.Count == 5 && natNav.Distinct().Count() == 5, "lignes d'un navigateur : une nature différente pour chacune (" + string.Join(", ", natNav.ToArray()) + ")");
                listes = new ConcurrentDictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
                racinesDetection = null;
                string absent = "Tweakium-absent-" + Guid.NewGuid().ToString("N").Substring(0, 8);
                V(!PeutExister(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + "\\" + absent + "\\x") && PeutExister(Programme.Dossier)
                  && !PeutExisterCle("HKCU", Registry.CurrentUser, @"Software\" + absent) && PeutExisterCle("HKCU", Registry.CurrentUser, @"Software\Microsoft"),
                  "détection : une appli absente est vue dans la liste de son dossier parent, sans essayer d'ouvrir son dossier");

                // Essai réel dans un dossier à part : analyse, puis nettoyage (hors simulation).
                string d = Path.Combine(Path.GetTempPath(), "tweakium-essai-nettoyage-" + Guid.NewGuid().ToString("N").Substring(0, 8));
                Directory.CreateDirectory(Path.Combine(d, @"a\sous"));
                Directory.CreateDirectory(Path.Combine(d, @"b\vide"));
                foreach (string f in new[] { @"a\x.log", @"a\y.tmp", @"a\garde.log", @"a\garde.txt", @"a\Cookies", @"a\sous\z.log", @"b\w.bin" }) File.WriteAllText(Path.Combine(d, f), "essai");
                var essai = Lire("[Essai *]\nLangSecRef=3021\nFileKey1=" + d + "\\a|*.log;*.tmp;Cookies|RECURSE\nFileKey2=" + d + "\\b|*|REMOVESELF\nExcludeKey1=FILE|" + d + "\\a\\|garde.log\n", "Essai")[0];
                Politique(essai);
                essai.Analyse = AnalyserUne(essai, null);
                V(essai.Analyse.Fichiers == 4, "analyse d'un dossier d'essai : " + essai.Analyse.Fichiers + " fichiers sur 4 attendus (exclusion et Cookies laissés)");
                if (!Programme.Simulation)
                {
                    var bilan = Nettoyer(new List<RegleNettoyage> { essai }, null, null);
                    bool ok = !File.Exists(Path.Combine(d, @"a\x.log")) && !File.Exists(Path.Combine(d, @"a\sous\z.log")) && File.Exists(Path.Combine(d, @"a\garde.log"))
                              && File.Exists(Path.Combine(d, @"a\garde.txt")) && File.Exists(Path.Combine(d, @"a\Cookies")) && !Directory.Exists(Path.Combine(d, "b")) && Directory.Exists(Path.Combine(d, "a"));
                    V(ok && bilan.Fichiers == 4, "nettoyage d'un dossier d'essai : " + bilan.Fichiers + " fichiers supprimés, le reste gardé, dossier vidé retiré");
                }
                try { Directory.Delete(d, true); } catch { }

                // Appli ouverte et fichier tenu ouvert, dans un dossier à part (seulement des fichiers créés ici, même en simulation).
                // Comme Chrome : « lockfile » ouvert en écriture, partagé en lecture ; fichiers du cache ouverts en les laissant effaçables.
                string o = Path.Combine(Path.GetTempPath(), "tweakium-essai-ouvert-" + Guid.NewGuid().ToString("N").Substring(0, 8));
                string ud = Path.Combine(o, "User Data"), cacheEssai = Path.Combine(ud, @"Default\Cache\Cache_Data");
                Directory.CreateDirectory(cacheEssai);
                Directory.CreateDirectory(Path.Combine(ud, @"Default\Service Worker\CacheStorage"));
                string fTenu = Path.Combine(cacheEssai, "f_000001"), fLibre = Path.Combine(cacheEssai, "f_000002");
                foreach (string f in new[] { fTenu, fLibre, Path.Combine(ud, @"Default\Favicons"), Path.Combine(ud, @"Default\Favicons-journal"), Path.Combine(ud, @"Default\Vieux-journal") })
                    File.WriteAllText(f, "essai");
                using (new FileStream(Path.Combine(ud, "lockfile"), FileMode.Create, FileAccess.Write, FileShare.Read))
                {
                    verrous.Clear();
                    V(AppliOuverte(Path.Combine(ud, @"Default\Cache")) != null && AppliOuverte(Path.Combine(o, "autre")) == null, "appli ouverte (son « lockfile » tenu) : vue depuis ses sous-dossiers, pas ailleurs");
                }
                verrous.Clear();
                V(AppliOuverte(Path.Combine(ud, @"Default\Cache")) == null, "appli fermée (« lockfile » resté, plus tenu) : plus vue comme ouverte");
                Effacement eTenu;
                using (new FileStream(fTenu, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) eTenu = Effacer(fTenu);
                var eLibre = Effacer(fLibre);
                V(eTenu == Effacement.EnCours && File.Exists(fTenu) && eLibre == Effacement.Fait && !File.Exists(fLibre) && Effacer(fLibre) == Effacement.Absent,
                  "fichier tenu ouvert par une appli (même effaçable, comme le cache de Chrome) : laissé ; fichier libre : effacé");
                var nav = new RegleNettoyage { Nom = "Essai", Categorie = "Navigateurs" };
                var autreAppli = new RegleNettoyage { Nom = "Essai", Categorie = "Applications" };
                string sw = Path.Combine(ud, @"Default\Service Worker\CacheStorage\x");
                V(Garde(nav, sw) && !Garde(autreAppli, sw) && Garde(nav, Path.Combine(ud, @"Default\GCM Store\x")) && !Garde(nav, fTenu),
                  "navigateur : service workers, notifications des sites et « File System » jamais touchés, son cache oui");
                V(Sensible(Path.Combine(ud, @"Default\Favicons-journal")) && !Sensible(Path.Combine(ud, @"Default\Vieux-journal")), "journal d'une base SQLite gardé tant que sa base est là");
                try { Directory.Delete(o, true); } catch { }

                // Détection et analyse de la sélection sûre (lecture seule), avec un temps maximum.
                var chrono = System.Diagnostics.Stopwatch.StartNew();
                var sel = SelectionSure();
                long tDetect = chrono.ElapsedMilliseconds;
                V(sel.Any(x => x.Id == "Winapp2:Windows Temporary Files") && tDetect < 30000, "détection : " + sel.Count + " règles sûres pour ce PC en " + tDetect + " ms");
                chrono.Restart();
                Analyser(sel, null, delegate { return chrono.ElapsedMilliseconds > 240000; });
                long total = sel.Where(x => x.Analyse != null && x.Analyse.Octets > 0).Sum(x => x.Analyse.Octets);
                var lents = sel.Where(x => x.Gestionnaire != null && x.Analyse != null && x.Analyse.Erreur != null).Select(x => x.Gestionnaire + " (" + x.Analyse.Erreur + ")").ToList();
                V(sel.All(x => x.Analyse != null) && chrono.ElapsedMilliseconds < 240000, "analyse de la sélection d'office : " + U.Taille(total) + " en " + chrono.ElapsedMilliseconds + " ms"
                  + (lents.Count > 0 ? " ; nettoyeurs de Windows en erreur : " + string.Join(", ", lents.ToArray()) : ""));
                // Toute la page (tout ce qui est détecté), comme quand on l'ouvre : le temps compte (FluentCleaner : quelques secondes).
                chrono.Restart();
                var toutes = Detectees();
                long tD = chrono.ElapsedMilliseconds;
                int vues = 0;
                Analyser(toutes, delegate (int i, int n, RegleNettoyage r) { if (r != null) Interlocked.Increment(ref vues); }, delegate { return chrono.ElapsedMilliseconds > 240000; });
                var lentes = toutes.Where(x => x.Analyse != null).OrderByDescending(x => x.Analyse.Millisecondes).Take(5).Select(x => x.Nom + " " + x.Analyse.Millisecondes + " ms").ToArray();
                V(toutes.All(x => x.Analyse != null) && vues == toutes.Count, "analyse de toute la page : " + toutes.Count + " lignes en " + chrono.ElapsedMilliseconds + " ms (détection " + tD + " ms) ; les plus lentes : " + string.Join(", ", lentes));
            }
            catch (Exception x) { V(false, "erreur : " + x.Message); }
            return res;
        }

        public const string BaseGestionnaires = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\VolumeCaches";
    }

    // ===================== Nettoyeurs de Windows (ceux du « Nettoyage de disque »), appelés par COM =====================
    public static class Gestionnaires
    {
        const int E_ABORT = unchecked((int)0x80004004);

        [ComImport, Guid("8FCE5227-04DA-11d1-A004-00805F8ABE06"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IEmptyVolumeCache
        {
            [PreserveSig] int Initialize(IntPtr hkRegKey, [MarshalAs(UnmanagedType.LPWStr)] string pcwszVolume, out IntPtr ppwszDisplayName, out IntPtr ppwszDescription, out uint pdwFlags);
            [PreserveSig] int GetSpaceUsed(out long pdwlSpaceUsed, IEmptyVolumeCacheCallBack picb);
            [PreserveSig] int Purge(long dwlSpaceToFree, IEmptyVolumeCacheCallBack picb);
            [PreserveSig] int ShowProperties(IntPtr hwnd);
            [PreserveSig] int Deactivate(out uint pdwFlags);
        }

        [ComImport, Guid("02b7e3ba-4db3-11d2-b2d9-00c04f8eec8c"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IEmptyVolumeCache2
        {
            [PreserveSig] int Initialize(IntPtr hkRegKey, [MarshalAs(UnmanagedType.LPWStr)] string pcwszVolume, out IntPtr ppwszDisplayName, out IntPtr ppwszDescription, out uint pdwFlags);
            [PreserveSig] int GetSpaceUsed(out long pdwlSpaceUsed, IEmptyVolumeCacheCallBack picb);
            [PreserveSig] int Purge(long dwlSpaceToFree, IEmptyVolumeCacheCallBack picb);
            [PreserveSig] int ShowProperties(IntPtr hwnd);
            [PreserveSig] int Deactivate(out uint pdwFlags);
            [PreserveSig] int InitializeEx(IntPtr hkRegKey, [MarshalAs(UnmanagedType.LPWStr)] string pcwszVolume, [MarshalAs(UnmanagedType.LPWStr)] string pcwszKeyName,
                                           out IntPtr ppwszDisplayName, out IntPtr ppwszDescription, out IntPtr ppwszBtnText, out uint pdwFlags);
        }

        [ComImport, Guid("6E793361-73C6-11D0-8469-00AA00442901"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        public interface IEmptyVolumeCacheCallBack
        {
            [PreserveSig] int ScanProgress(long dwlSpaceUsed, uint dwFlags, [MarshalAs(UnmanagedType.LPWStr)] string pcwszStatus);
            [PreserveSig] int PurgeProgress(long dwlSpaceFreed, long dwlSpaceToFree, uint dwFlags, [MarshalAs(UnmanagedType.LPWStr)] string pcwszStatus);
        }

        // Rappel donné au nettoyeur : avancement, et « arrête » (E_ABORT) quand c'est trop long ou demandé.
        [ComVisible(true), ClassInterface(ClassInterfaceType.None)]
        public class RappelVolume : IEmptyVolumeCacheCallBack
        {
            readonly Action<long> progres;
            readonly Func<bool> arret;
            public RappelVolume(Action<long> progres, Func<bool> arret) { this.progres = progres; this.arret = arret; }
            public int ScanProgress(long dwlSpaceUsed, uint dwFlags, string pcwszStatus) { return arret() ? E_ABORT : 0; }
            public int PurgeProgress(long dwlSpaceFreed, long dwlSpaceToFree, uint dwFlags, string pcwszStatus)
            {
                if (progres != null) { try { progres(dwlSpaceFreed); } catch { } }
                return arret() ? E_ABORT : 0;
            }
        }

        class Etat { public volatile bool Abandon; public long Resultat = -1; public string Erreur; }
        static readonly object verrouCom = new object();

        // Taille (vider = false) ou place libérée (vider = true) ; -1 si inconnue. Sur un fil STA à part, avec un temps
        // maximum : au-delà, le nettoyeur est prié de s'arrêter ; s'il ne répond plus, il est laissé de côté.
        public static long Executer(string nom, bool vider, int delaiMs, Action<long> progres, Func<bool> arret, out string erreur)
        {
            var e = new Etat();
            Func<bool> stop = delegate { return e.Abandon || (arret != null && arret()); };
            var t = new Thread(delegate ()
            {
                // Un seul nettoyeur à la fois dans Tweakium (page et tuile peuvent analyser en même temps).
                bool pris = false;
                try
                {
                    pris = Monitor.TryEnter(verrouCom, delaiMs);
                    if (!pris) { e.Erreur = L.T("trop long, laissé de côté"); return; }
                    if (stop()) { e.Erreur = L.T("arrêté"); return; }
                    e.Resultat = Appeler(nom, vider, progres, stop, out e.Erreur);
                }
                catch (Exception x) { e.Erreur = x.Message; }
                finally { if (pris) Monitor.Exit(verrouCom); }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.IsBackground = true;
            t.Start();
            if (!t.Join(delaiMs))
            {
                e.Abandon = true;
                if (!t.Join(15000)) { erreur = L.T("trop long, laissé de côté"); Programme.Trace("Nettoyage : « " + nom + " » ne répond plus, laissé de côté"); return -1; }
                if (e.Erreur == null) e.Erreur = L.T("trop long, arrêté");
            }
            erreur = e.Erreur;
            return e.Resultat;
        }

        static void Liberer(IntPtr p) { if (p != IntPtr.Zero) Marshal.FreeCoTaskMem(p); }

        static long Appeler(string nom, bool vider, Action<long> progres, Func<bool> stop, out string erreur)
        {
            erreur = null;
            string chemin = Nettoyage.BaseGestionnaires + "\\" + nom;
            object o = null;
            using (var cle = Registry.LocalMachine.OpenSubKey(chemin, true) ?? Registry.LocalMachine.OpenSubKey(chemin, false))
            {
                if (cle == null) { erreur = L.T("absent de ce Windows"); return -1; }
                Guid clsid;
                try { clsid = new Guid((cle.GetValue("") as string ?? "").Trim()); }
                catch { erreur = L.T("absent de ce Windows"); return -1; }
                try
                {
                    var type = Type.GetTypeFromCLSID(clsid, false);
                    if (type == null) { erreur = L.T("absent de ce Windows"); return -1; }
                    o = Activator.CreateInstance(type);
                    IntPtr hk = cle.Handle.DangerousGetHandle();
                    string volume = Nettoyage.LecteurSysteme + "\\";
                    IntPtr n1, n2, n3; uint drapeaux; int hr;
                    var v2 = o as IEmptyVolumeCache2;
                    if (v2 != null)
                    {
                        hr = v2.InitializeEx(hk, volume, nom, out n1, out n2, out n3, out drapeaux);
                        Liberer(n1); Liberer(n2); Liberer(n3);
                    }
                    else
                    {
                        hr = ((IEmptyVolumeCache)o).Initialize(hk, volume, out n1, out n2, out drapeaux);
                        Liberer(n1); Liberer(n2);
                    }
                    if (hr == 1) return 0;   // S_FALSE : rien à nettoyer sur ce disque
                    if (hr < 0) { erreur = "0x" + hr.ToString("X8"); return -1; }
                    var cache = (IEmptyVolumeCache)o;
                    var rappel = new RappelVolume(progres, stop);
                    long taille = 0;
                    hr = cache.GetSpaceUsed(out taille, rappel);
                    long res = hr < 0 ? -1 : taille;
                    if (hr == E_ABORT) erreur = L.T("trop long, arrêté");
                    else if (hr < 0) erreur = "0x" + hr.ToString("X8");
                    if (vider && hr >= 0 && taille > 0 && !stop())
                    {
                        long libere = 0;
                        var rappel2 = new RappelVolume(delegate (long x) { libere = x; if (progres != null) progres(x); }, stop);
                        hr = cache.Purge(taille, rappel2);
                        if (hr == E_ABORT) erreur = L.T("arrêté");
                        else if (hr < 0) erreur = "0x" + hr.ToString("X8");
                        res = hr < 0 ? libere : Math.Max(libere, taille);
                    }
                    uint d2;
                    try { cache.Deactivate(out d2); } catch { }
                    return res;
                }
                finally { if (o != null) { try { Marshal.ReleaseComObject(o); } catch { } } }
            }
        }
    }
}
