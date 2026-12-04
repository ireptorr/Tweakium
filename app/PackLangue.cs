// Tweakium : prend chez Microsoft seulement les fichiers d'une langue (pack de langue, fonctionnalités de langue et
// « satellites »), dans l'ISO officiel « Languages and Optional Features » de Windows 11 24H2/25H2, sans télécharger
// ses 5,8 Go : son système de fichiers (UDF) est lu par petits morceaux (requêtes HTTP « Range »), puis seuls les
// fichiers de la langue. Lien donné par Microsoft Learn (page « Add language packs to a Windows 11 multi-session image »).
// Ce fichier ne dépend d'aucun autre : l'essai sur GitHub (Test Tweakium) le charge seul.
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;

namespace Tweakium
{
    public class PackLangue
    {
        public const string UrlOfficielle = "https://software-static.download.prss.microsoft.com/dbazure/888969d5-f34g-4e03-ac9d-1f9786c66749/26100.1.240331-1435.ge_release_amd64fre_CLIENT_LOF_PACKAGES_OEM.iso";
        public const long TailleOfficielle = 6251841536;
        public const string Dossier = "LanguagesAndOptionalFeatures";

        public class Element
        {
            public string Nom;
            public string Chemin;   // dans l'ISO, « LanguagesAndOptionalFeatures\… »
            public bool EstDossier;
            public uint Bloc;       // bloc de son entrée UDF (File Entry) dans la partition
            public long Taille = -1;
        }

        // Le serveur renvoie tout le fichier au lieu du morceau demandé : impossible de ne prendre qu'une langue.
        public class SansMorceaux : Exception
        {
            public SansMorceaux() : base("le serveur ne permet pas de lire le fichier par morceaux") { }
        }

        class Entree
        {
            public bool Dossier;
            public long Longueur;
            public List<long[]> Morceaux = new List<long[]>();   // { position en octets (-1 = zéros), longueur }
            public byte[] Dedans;                                 // petites données rangées dans l'entrée elle-même
        }

        const int S = 2048;
        readonly string url;
        long partition;     // premier secteur de la partition UDF
        uint racine;        // bloc de l'entrée du dossier racine
        public long TailleIso = -1;
        public int Requetes;
        public long Recus;

        public PackLangue() : this(UrlOfficielle) { }
        public PackLangue(string url) { this.url = url; }

        // ----- Lecture par morceaux -----
        HttpWebResponse Requete(long de, long a)
        {
            try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "Tweakium";
            req.AllowAutoRedirect = true;
            req.Timeout = 60000;
            req.ReadWriteTimeout = 120000;
            req.AddRange(de, a);
            Requetes++;
            var rep = (HttpWebResponse)req.GetResponse();
            if (rep.StatusCode != HttpStatusCode.PartialContent) { rep.Close(); throw new SansMorceaux(); }
            // « Content-Range: bytes 0-2047/6251841536 » : la taille totale dit si c'est bien le fichier attendu.
            string cr = rep.Headers["Content-Range"];
            long total;
            int i = cr == null ? -1 : cr.LastIndexOf('/');
            if (i > 0 && long.TryParse(cr.Substring(i + 1), out total)) TailleIso = total;
            return rep;
        }

        byte[] Lire(long position, int longueur)
        {
            var b = new byte[longueur];
            using (var rep = Requete(position, position + longueur - 1))
            using (var s = rep.GetResponseStream())
            {
                int lu = 0, n;
                while (lu < longueur && (n = s.Read(b, lu, longueur - lu)) > 0) lu += n;
                if (lu < longueur) throw new IOException("réponse coupée (" + lu + " octets sur " + longueur + ")");
                Recus += lu;
            }
            return b;
        }

        static int U16(byte[] b, int o) { return b[o] | (b[o + 1] << 8); }
        static uint U32(byte[] b, int o) { return (uint)(b[o] | (b[o + 1] << 8) | (b[o + 2] << 16) | (b[o + 3] << 24)); }
        static long U64(byte[] b, int o) { return (long)U32(b, o) | ((long)U32(b, o + 4) << 32); }

        // ----- Système de fichiers UDF (ECMA-167, UDF 1.02 comme les ISO de Microsoft) -----
        public void Ouvrir()
        {
            byte[] ancre = Lire(256L * S, S);
            if (U16(ancre, 0) != 2) throw new InvalidDataException("pas de système de fichiers UDF dans ce fichier");
            uint lgSuite = U32(ancre, 16), posSuite = U32(ancre, 20);
            byte[] suite = Lire((long)posSuite * S, (int)Math.Min(Math.Max(lgSuite, (uint)S), 32u * S));
            bool p = false, v = false;
            uint blocFsd = 0;
            for (int o = 0; o + S <= suite.Length; o += S)
            {
                int tag = U16(suite, o);
                if (tag == 5) { partition = U32(suite, o + 188); p = true; }
                else if (tag == 6)
                {
                    if (U32(suite, o + 212) != S) throw new InvalidDataException("taille de bloc UDF inattendue");
                    if (U32(suite, o + 268) > 0 && suite[o + 440] != 1) throw new InvalidDataException("partition UDF d'un type non pris en charge");
                    blocFsd = U32(suite, o + 252);
                    v = true;
                }
                else if (tag == 8) break;
            }
            if (!p || !v) throw new InvalidDataException("descripteurs UDF incomplets");
            byte[] fsd = Lire((partition + blocFsd) * S, S);
            if (U16(fsd, 0) != 256) throw new InvalidDataException("descripteur d'ensemble de fichiers UDF introuvable");
            racine = U32(fsd, 404);
        }

        Entree LireEntree(uint bloc)
        {
            byte[] b = Lire((partition + bloc) * S, S);
            int tag = U16(b, 0);
            if (tag != 261 && tag != 266) throw new InvalidDataException("entrée UDF inattendue (" + tag + ")");
            int debut = tag == 261 ? 176 + (int)U32(b, 168) : 216 + (int)U32(b, 208);
            int lad = (int)U32(b, tag == 261 ? 172 : 212);
            if (debut < 0 || lad < 0 || debut + lad > S) throw new InvalidDataException("entrée UDF abîmée");
            var e = new Entree { Dossier = b[27] == 4, Longueur = U64(b, 56) };
            int type = U16(b, 34) & 7;
            if (type == 3)
            {
                e.Dedans = new byte[Math.Min(lad, (int)Math.Min(e.Longueur, int.MaxValue))];
                Array.Copy(b, debut, e.Dedans, 0, e.Dedans.Length);
                return e;
            }
            int taille = type == 0 ? 8 : type == 1 ? 16 : 0;
            if (taille == 0) throw new InvalidDataException("descripteurs d'allocation UDF non pris en charge");
            long reste = e.Longueur;
            for (int o = debut; o + taille <= debut + lad && reste > 0; o += taille)
            {
                uint l = U32(b, o);
                long lg = l & 0x3FFFFFFF;
                int genre = (int)(l >> 30);
                if (lg == 0) break;
                if (genre == 3) throw new InvalidDataException("suite de descripteurs UDF non prise en charge");
                long utile = Math.Min(lg, reste);
                e.Morceaux.Add(new long[] { genre == 0 ? (partition + U32(b, o + 4)) * S : -1, utile });
                reste -= utile;
            }
            if (reste > 0) throw new InvalidDataException("fichier incomplet dans l'ISO");
            return e;
        }

        byte[] Donnees(Entree e)
        {
            if (e.Dedans != null) return e.Dedans;
            if (e.Longueur > 64L << 20) throw new InvalidDataException("dossier UDF trop grand");
            var tout = new byte[e.Longueur];
            int o = 0;
            foreach (var m in e.Morceaux)
            {
                if (m[0] >= 0) Array.Copy(Lire(m[0], (int)m[1]), 0, tout, o, (int)m[1]);
                o += (int)m[1];
            }
            return tout;
        }

        static string Nom(byte[] d, int o, int n)
        {
            if (n <= 1) return "";
            if (d[o] == 16)
            {
                var sb = new StringBuilder();
                for (int i = o + 1; i + 1 < o + n; i += 2) sb.Append((char)((d[i] << 8) | d[i + 1]));
                return sb.ToString();
            }
            return Encoding.GetEncoding(28591).GetString(d, o + 1, n - 1);
        }

        List<Element> Contenu(uint bloc, string chemin)
        {
            var e = LireEntree(bloc);
            if (!e.Dossier) throw new InvalidDataException(chemin + " n'est pas un dossier");
            byte[] d = Donnees(e);
            var liste = new List<Element>();
            int o = 0;
            while (o + 38 <= d.Length && U16(d, o) == 257)
            {
                int car = d[o + 18], lfi = d[o + 19], liu = U16(d, o + 36);
                if ((car & 0x0C) == 0 && lfi > 0 && o + 38 + liu + lfi <= d.Length)
                {
                    string nom = Nom(d, o + 38 + liu, lfi);
                    liste.Add(new Element { Nom = nom, Chemin = chemin == "" ? nom : chemin + "\\" + nom, EstDossier = (car & 2) != 0, Bloc = U32(d, o + 24) });
                }
                o += (38 + liu + lfi + 3) & ~3;
            }
            return liste;
        }

        // Contenu d'un dossier de l'ISO (« » = la racine, « LanguagesAndOptionalFeatures »…).
        public List<Element> Lister(string chemin)
        {
            uint bloc = racine;
            string fait = "";
            foreach (string part in (chemin ?? "").Split(new[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries))
            {
                Element trouve = null;
                foreach (var x in Contenu(bloc, fait)) if (x.EstDossier && string.Equals(x.Nom, part, StringComparison.OrdinalIgnoreCase)) { trouve = x; break; }
                if (trouve == null) throw new DirectoryNotFoundException(chemin + " absent de l'ISO");
                bloc = trouve.Bloc;
                fait = trouve.Chemin;
            }
            return Contenu(bloc, fait);
        }

        public long Taille(Element f)
        {
            if (f.Taille < 0) f.Taille = LireEntree(f.Bloc).Longueur;
            return f.Taille;
        }

        // Télécharge un fichier de l'ISO. Déjà là avec la bonne taille : rien à faire. progres(reçus pour ce fichier).
        public void Telecharger(Element f, string fichier, Action<long> progres)
        {
            var e = LireEntree(f.Bloc);
            f.Taille = e.Longueur;
            if (File.Exists(fichier) && new FileInfo(fichier).Length == e.Longueur) return;
            Directory.CreateDirectory(Path.GetDirectoryName(fichier));
            string partiel = fichier + ".part";
            long recu = 0;
            var tampon = new byte[1 << 20];
            using (var sortie = new FileStream(partiel, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20))
            {
                if (e.Dedans != null) { sortie.Write(e.Dedans, 0, e.Dedans.Length); recu = e.Dedans.Length; }
                foreach (var m in e.Morceaux)
                {
                    if (m[0] < 0) { sortie.SetLength(sortie.Length + m[1]); sortie.Seek(0, SeekOrigin.End); recu += m[1]; continue; }
                    using (var rep = Requete(m[0], m[0] + m[1] - 1))
                    using (var s = rep.GetResponseStream())
                    {
                        long reste = m[1];
                        int n;
                        while (reste > 0 && (n = s.Read(tampon, 0, (int)Math.Min(tampon.Length, reste))) > 0)
                        {
                            sortie.Write(tampon, 0, n);
                            reste -= n; recu += n; Recus += n;
                            if (progres != null) progres(recu);
                        }
                        if (reste > 0) throw new IOException("téléchargement coupé (" + f.Nom + ")");
                    }
                }
            }
            if (new FileInfo(partiel).Length != e.Longueur) throw new IOException("taille inattendue (" + f.Nom + ")");
            if (File.Exists(fichier)) File.Delete(fichier);
            File.Move(partiel, fichier);
        }

        // ----- Quels fichiers pour une langue -----
        // Polices à ajouter pour les langues dont l'écriture n'est pas latine (liste de Microsoft, « Language and region FODs »).
        static readonly Dictionary<string, string> Polices = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "ar-SA", "Arab" }, { "he-IL", "Hebr" }, { "ja-JP", "Jpan" }, { "ko-KR", "Kore" }, { "zh-CN", "Hans" }, { "zh-TW", "Hant" }, { "th-TH", "Thai" }
        };

        // Le pack de langue, ses fonctionnalités (base, écriture manuscrite, reconnaissance de texte, synthèse et
        // reconnaissance vocales, polices) et les satellites « ~fr-FR~ » (la langue des fonctionnalités de Windows ;
        // seuls ceux des fonctionnalités présentes dans l'image sont ajoutés).
        public static bool DeLaLangue(string nom, string langue)
        {
            string n = (nom ?? "").ToLowerInvariant(), c = (langue ?? "").ToLowerInvariant();
            if (c.Length < 2 || !n.EndsWith(".cab")) return false;
            if (n == "microsoft-windows-client-language-pack_x64_" + c + ".cab") return true;
            if (n.StartsWith("microsoft-windows-languagefeatures-") && n.Contains("-" + c + "-package~") && n.Contains("~amd64~")) return true;
            string police;
            if (Polices.TryGetValue(c, out police) && n.StartsWith("microsoft-windows-languagefeatures-fonts-" + police.ToLowerInvariant() + "-package~") && n.Contains("~amd64~")) return true;
            return n.Contains("~" + c + "~");
        }

        public static bool EstPackPrincipal(string nom)
        {
            return (nom ?? "").StartsWith("Microsoft-Windows-Client-Language-Pack_", StringComparison.OrdinalIgnoreCase);
        }

        public static bool EstFonctionnaliteDeLangue(string nom)
        {
            return (nom ?? "").StartsWith("Microsoft-Windows-LanguageFeatures-", StringComparison.OrdinalIgnoreCase);
        }

        // L'écriture au stylet et la reconnaissance vocale ne sont pas prises : peu de gens s'en servent, Windows les
        // télécharge si on en a besoin, et elles allongeaient l'ajout de la langue (environ 50 Mo de plus).
        public static bool Utile(string nom)
        {
            string n = (nom ?? "").ToLowerInvariant();
            return !EstFonctionnaliteDeLangue(nom) || !(n.Contains("-handwriting-") || n.Contains("-speech-"));
        }

        // Fichiers de la langue dans l'ISO officiel, dans l'ordre où Windows doit les recevoir.
        public List<Element> FichiersDe(string langue)
        {
            var liste = new List<Element>();
            foreach (var x in Lister(Dossier)) if (!x.EstDossier && DeLaLangue(x.Nom, langue) && Utile(x.Nom)) liste.Add(x);
            liste.Sort(delegate (Element a, Element b) { return Rang(a.Nom).CompareTo(Rang(b.Nom)) != 0 ? Rang(a.Nom).CompareTo(Rang(b.Nom)) : string.Compare(a.Nom, b.Nom, StringComparison.OrdinalIgnoreCase); });
            return liste;
        }

        // Pack de langue, puis « Basic » (les autres en dépendent), puis les polices, l'écriture manuscrite, la
        // reconnaissance de texte, la synthèse vocale (avant la reconnaissance vocale), puis les satellites.
        static int Rang(string nom)
        {
            string n = nom.ToLowerInvariant();
            if (EstPackPrincipal(nom)) return 0;
            if (!EstFonctionnaliteDeLangue(nom)) return 9;
            if (n.Contains("-basic-")) return 1;
            if (n.Contains("-fonts-")) return 2;
            if (n.Contains("-handwriting-")) return 3;
            if (n.Contains("-ocr-")) return 4;
            if (n.Contains("-texttospeech-")) return 5;
            if (n.Contains("-speech-")) return 6;
            return 7;
        }

        // Nom du paquet dont un satellite donne la langue (« Microsoft-Windows-Notepad-System-FoD-Package »), sinon null.
        public static string PaquetDuSatellite(string nom)
        {
            if (EstPackPrincipal(nom) || EstFonctionnaliteDeLangue(nom)) return null;
            int i = (nom ?? "").IndexOf('~');
            return i > 0 ? nom.Substring(0, i) : null;
        }

        public static IEnumerable<KeyValuePair<bool, string>> Verifications()
        {
            bool ok = DeLaLangue("Microsoft-Windows-Client-Language-Pack_x64_fr-fr.cab", "fr-FR")
                && DeLaLangue("Microsoft-Windows-LanguageFeatures-Basic-fr-fr-Package~31bf3856ad364e35~amd64~~.cab", "fr-FR")
                && DeLaLangue("Microsoft-Windows-Notepad-System-FoD-Package~31bf3856ad364e35~wow64~fr-FR~.cab", "fr-FR")
                && !DeLaLangue("Microsoft-Windows-LanguageFeatures-Basic-fr-ca-Package~31bf3856ad364e35~amd64~~.cab", "fr-FR")
                && !DeLaLangue("Microsoft-Windows-Client-Language-Pack_x64_fr-ca.cab", "fr-FR")
                && DeLaLangue("Microsoft-Windows-LanguageFeatures-Fonts-Arab-Package~31bf3856ad364e35~amd64~~.cab", "ar-SA")
                && !DeLaLangue("Microsoft-Windows-LanguageFeatures-Fonts-Arab-Package~31bf3856ad364e35~amd64~~.cab", "fr-FR")
                && PaquetDuSatellite("Microsoft-Windows-Notepad-System-FoD-Package~31bf3856ad364e35~wow64~fr-FR~.cab") == "Microsoft-Windows-Notepad-System-FoD-Package"
                && Rang("Microsoft-Windows-LanguageFeatures-TextToSpeech-fr-fr-Package~31bf3856ad364e35~amd64~~.cab") < Rang("Microsoft-Windows-LanguageFeatures-Speech-fr-fr-Package~31bf3856ad364e35~amd64~~.cab")
                && Utile("Microsoft-Windows-LanguageFeatures-TextToSpeech-fr-fr-Package~31bf3856ad364e35~amd64~~.cab") && Utile("Microsoft-Windows-LanguageFeatures-Basic-fr-fr-Package~31bf3856ad364e35~amd64~~.cab")
                && !Utile("Microsoft-Windows-LanguageFeatures-Speech-fr-fr-Package~31bf3856ad364e35~amd64~~.cab") && !Utile("Microsoft-Windows-LanguageFeatures-Handwriting-fr-fr-Package~31bf3856ad364e35~amd64~~.cab")
                && Utile("Microsoft-Windows-Client-Language-Pack_x64_fr-fr.cab") && Utile("Microsoft-Windows-Notepad-System-FoD-Package~31bf3856ad364e35~wow64~fr-FR~.cab");
            yield return new KeyValuePair<bool, string>(ok, "Pack de langue : bons fichiers choisis pour une langue");
        }
    }
}
