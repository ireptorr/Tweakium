// Tweakium : téléchargement des ISO de Windows dans l'outil, sans aucune fenêtre. La progression va dans le journal
// du bas et dans le badge « Travail en cours », l'empreinte SHA-256 est calculée à la fin, puis l'ISO est repris tout
// seul à l'étape « Créer la clé USB ».
// Copies vérifiées : quand l'empreinte officielle d'un ISO est connue (ISO LTSC, figés depuis leur sortie), Tweakium le
// prend directement sur archive.org, qui accepte les programmes, en plusieurs morceaux à la fois. La copie n'est
// gardée que si son SHA-256 est celui de l'ISO de Microsoft.
// Hébergeurs protégés par une vérification humaine (buzzheavier.com : défi Cloudflare ; zerofs.link : CAPTCHA) : leur
// page s'ouvre dans une fenêtre de Tweakium (FenetreWeb.cs, WebView2), la personne clique elle-même, et le fichier
// arrive directement dans le bon dossier. Sans WebView2, la page s'ouvre dans le navigateur et Tweakium suit le
// fichier dans Téléchargements. Tweakium ne résout ni ne contourne jamais ces protections.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Tweakium
{
    public static class Telechargements
    {
        public static event Action<string> Avancement;   // texte du badge du bas (null = plus rien en cours)
        public static event Action<string> IsoPret;       // chemin de l'ISO prêt (sur le fil de la fenêtre)
        static int enCours;
        public static bool EnCours { get { return enCours != 0; } }
        // Sa barre de progression (Progression.cs, clé « iso ») : pourcentage, vitesse, temps restant, bouton « Arrêter ».
        public const string CleOperation = "iso";
        static Operation op;
        static volatile bool arret;
        // Ce que dit le journal après « Arrêter » : il dépend de l'étape (téléchargement, suivi du navigateur, empreinte).
        static string messageArret;

        class ProduitMG { public string Page, Motif; }
        static readonly Dictionary<string, ProduitMG> Produits = new Dictionary<string, ProduitMG>
        {
            { "W11", new ProduitMG { Page = "https://massgrave.dev/windows_11_links", Motif = "_windows_11_consumer_editions_version_*_x64_dvd_*.iso" } },
            { "LTSC", new ProduitMG { Page = "https://massgrave.dev/windows_ltsc_links", Motif = "_windows_11_enterprise_ltsc_2024_x64_dvd_*.iso" } },
            { "IOTLTSC", new ProduitMG { Page = "https://massgrave.dev/windows_ltsc_links", Motif = "_windows_11_iot_enterprise_ltsc_2024_x64_dvd_*.iso" } },
            { "W10", new ProduitMG { Page = "https://massgrave.dev/windows_10_links", Motif = "_windows_10_consumer_editions_version_22h2_*x64_dvd_*.iso" } }
        };
        static readonly Dictionary<string, string> CodesLangue = new Dictionary<string, string>
        {
            { "French", "fr-fr" }, { "French Canadian", "fr-ca" }, { "English", "en-us" }, { "English International", "en-gb" }, { "German", "de-de" },
            { "Spanish", "es-es" }, { "Italian", "it-it" }, { "Portuguese", "pt-pt" }, { "Brazilian Portuguese", "pt-br" }, { "Arabic", "ar-sa" }
        };
        // Hébergeurs qui imposent une vérification humaine à tout programme : leur page s'ouvre (fenêtre de Tweakium).
        static readonly string[] HotesNavigateur = { "buzzheavier.com", "zerofs.link" };

        // ----- ISO dont l'empreinte officielle est connue (fichiers figés : ils ne changent jamais) -----
        // Empreintes : files.rg-adguard.net (liste des fichiers de Microsoft). Copies : archive.org, qui publie le SHA-1 de
        // chaque fichier ; une copie n'est prise que si ce SHA-1 et la taille sont ceux de Microsoft, puis gardée seulement
        // si son SHA-256 l'est aussi. Autres copies : cherchées sur archive.org par le nom exact du fichier.
        public class IsoConnu { public string Nom, Sha256, Sha1; public long Taille; public string[] Copies; }
        public static readonly IsoConnu[] Connus =
        {
            new IsoConnu { Nom = "en-us_windows_11_iot_enterprise_ltsc_2024_x64_dvd_f6b14814.iso", Taille = 5144817664L,
                           Sha256 = "4F59662A96FC1DA48C1B415D6C369D08AF55DDD64E8F1C84E0166D9E50405D7A", Sha1 = "D5DD0A493B6A9C92F7F2A54BB2FB2544587A15FD",
                           Copies = new[] { "en-us_windows_11_iot_enterprise_ltsc_2024_x64_dvd_f6b14814_202411", "windows-11-iot-enterprise-ltsc-2024", "en-us_windows_11_iot_enterprise_ltsc_2024" } }
        };
        public static IsoConnu Connu(string nom)
        {
            if (string.IsNullOrEmpty(nom)) return null;
            // « nom (1).iso » : le même fichier, renommé par un navigateur.
            string n = Regex.Replace(Path.GetFileName(nom), @" \(\d+\)(\.iso)$", "$1", RegexOptions.IgnoreCase);
            return Connus.FirstOrDefault(c => string.Equals(c.Nom, n, StringComparison.OrdinalIgnoreCase));
        }
        // Nombre de morceaux téléchargés à la fois sur les copies (archive.org limite le débit de chaque connexion).
        const int Morceaux = 6;

        // ----- Dossier Téléchargements réel (il peut avoir été déplacé sur un autre disque) -----
        [DllImport("shell32.dll")]
        static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid rfid, uint dwFlags, IntPtr hToken, out IntPtr ppszPath);
        public static string DossierTelechargements
        {
            get
            {
                try
                {
                    IntPtr p;
                    if (SHGetKnownFolderPath(new Guid("374DE290-123F-4565-9164-39C4925E467B"), 0, IntPtr.Zero, out p) == 0)
                    {
                        string d = Marshal.PtrToStringUni(p);
                        Marshal.FreeCoTaskMem(p);
                        if (!string.IsNullOrEmpty(d)) return d;
                    }
                }
                catch { }
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            }
        }

        static bool Prendre(string quoi)
        {
            if (Interlocked.CompareExchange(ref enCours, 1, 0) != 0)
            {
                Journal.Ecrire("Un téléchargement d'ISO est déjà en cours : attends qu'il finisse (voir le journal).", "Attention");
                return false;
            }
            Badge(quoi);
            arret = false;
            op = Progression.Commencer(CleOperation, "Téléchargement de Windows", PageReinstallation.C1, "E896");
            op.Arreter = delegate { arret = true; };
            op.QuestionArret = L.T("Arrêter le téléchargement de Windows ? Ce qui est reçu est gardé : il reprendra là où il s'est arrêté.");
            messageArret = "Téléchargement de l'ISO arrêté. Relance-le : il reprendra là où il s'est arrêté.";
            return true;
        }
        static void Liberer()
        {
            if (op != null && !op.Finie) Progression.Finir(op, 2, "Pas terminé");
            Interlocked.Exchange(ref enCours, 0);
            Badge(null);
        }
        // « Arrêter » sur la barre : le téléchargement s'arrête, le fichier .part reste pour la reprise.
        static void SiArrete()
        {
            if (arret) throw new OperationCanceledException();
        }
        static void Badge(string texte) { U.SurUI(delegate { if (Avancement != null) Avancement(texte); }); }

        static void Fil(Action travail)
        {
            var t = new Thread(delegate ()
            {
                try { travail(); }
                catch (OperationCanceledException)
                {
                    Journal.Ecrire(messageArret ?? "Téléchargement de l'ISO arrêté. Relance-le : il reprendra là où il s'est arrêté.", "Attention");
                    Progression.Finir(op, 3, "Arrêté");
                    Liberer();
                }
                catch (Exception e) { Journal.Ecrire("Téléchargement de l'ISO : " + e.Message, "Erreur"); Programme.Trace("ISO : " + e); Liberer(); }
            });
            t.IsBackground = true;
            t.Name = "Téléchargement ISO";
            t.Start();
        }

        // ----- massgrave.dev -----
        public static void DepuisMassgrave(string cle, string nomProduit, string langue, string dossier)
        {
            ProduitMG p; string code;
            if (!Produits.TryGetValue(cle ?? "", out p) || !CodesLangue.TryGetValue(langue ?? "", out code)) { Journal.Ecrire("ISO : produit ou langue inconnu (" + cle + ", " + langue + ").", "Erreur"); return; }
            if (!Prendre("ISO : recherche du lien…")) return;
            Progression.Etape(op, nomProduit + " (" + code + ")");
            Fil(delegate
            {
                Journal.Ecrire("ISO massgrave.dev : " + nomProduit + " " + code + " (source tierce, choisie par toi).", "Attention");
                Journal.Ecrire("   Lecture de la liste sur " + p.Page + "…");
                string nom;
                string lien = LienMassgrave(cle, code, out nom);
                if (nom == null && code != "en-us")
                {
                    // IoT LTSC n'existe qu'en anglais : on prend l'anglais, et l'étape « Créer ton ISO » y ajoute la langue.
                    Journal.Ecrire("   Pas d'ISO " + code + " pour ce produit : version anglaise (en-us) à la place. Ta langue s'ajoute dans l'ISO à l'étape 3 « Créer ton ISO ».", "Attention");
                    code = "en-us";
                    lien = LienMassgrave(cle, code, out nom);
                    Progression.Etape(op, nomProduit + " (" + code + ")");
                }
                if (nom == null) { Journal.Ecrire("Pas d'ISO " + code + p.Motif + " sur massgrave.dev (cette langue n'existe peut-être pas pour ce produit).", "Erreur"); Liberer(); return; }
                if (lien == null) { Journal.Ecrire("Lien introuvable pour " + nom + " : la page de massgrave.dev a peut-être changé.", "Erreur"); U.SurUI(delegate { U.Lien(p.Page); }); Liberer(); return; }
                string hote = new Uri(lien).Host.ToLowerInvariant();
                Journal.Ecrire("   Fichier : " + nom + " (hébergé sur " + hote + ")");
                // Déjà sur le PC (un téléchargement précédent) : repris tel quel, sans retélécharger plusieurs Go.
                string present = IsoDejaLa(nom, dossier);
                if (present != null)
                {
                    Journal.Ecrire("   Cet ISO est déjà sur ton PC : " + present + ". Il est repris sans être téléchargé à nouveau (supprime-le si tu veux le retélécharger).", "OK");
                    if (Finaliser(present)) return;
                    // Empreinte officielle connue et différente : le fichier vient d'être supprimé, il est téléchargé à nouveau.
                }
                string fichier = Path.Combine(dossier, nom);
                // 1. Copie vérifiée (empreinte officielle connue) : téléchargée directement, sans page ni clic.
                var connu = Connu(nom);
                if (connu != null && DepuisCopies(connu, fichier)) return;
                // 2. Hébergeur protégé : sa page dans une fenêtre de Tweakium, la personne clique elle-même.
                if (HotesNavigateur.Any(h => hote == h || hote.EndsWith("." + h))) { ViaFenetre(lien, nom, hote, dossier); return; }
                if (Telecharger(lien, fichier)) { if (!Finaliser(fichier)) Liberer(); }
                else ViaFenetre(lien, nom, hote, dossier);
            });
        }

        // ----- Copies vérifiées sur archive.org -----
        // true : l'ISO est téléchargé, son SHA-256 est celui de Microsoft et il est repris pour la suite. false : aucune
        // copie utilisable (absente, autre empreinte, serveur indisponible) : on passe à l'hébergeur de massgrave.dev.
        static bool DepuisCopies(IsoConnu c, string fichier)
        {
            Progression.Etape(op, "Recherche d'une copie vérifiée");
            Badge("ISO : recherche d'une copie vérifiée…");
            Journal.Ecrire("   Recherche d'une copie identique à l'ISO de Microsoft sur archive.org (empreinte connue)…");
            var essayes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string id in c.Copies.Concat(ChercherCopies(c.Nom)))
            {
                SiArrete();
                if (!essayes.Add(id)) continue;
                string url;
                try { url = CopieArchive(id, c); }
                catch (Exception e) { Programme.Trace("archive.org " + id + " : " + e.Message); continue; }
                if (url == null) continue;
                Journal.Ecrire("   Copie trouvée : archive.org/details/" + id + " (taille et SHA-1 identiques à ceux de Microsoft).");
                Progression.Etape(op, "Copie vérifiée (archive.org)");
                try
                {
                    if (!TelechargerEnMorceaux(url, fichier, c.Taille)) continue;
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception e)
                {
                    Journal.Ecrire("   Copie archive.org/details/" + id + " : " + e.Message, "Attention");
                    continue;
                }
                if (Finaliser(fichier)) return true;
            }
            Journal.Ecrire("   Aucune copie vérifiée disponible pour l'instant : passage par l'hébergeur de massgrave.dev.", "Attention");
            return false;
        }

        // Lien de téléchargement du fichier dans un élément d'archive.org, s'il a la taille et le SHA-1 attendus (sinon null).
        public static string CopieArchive(string id, IsoConnu c)
        {
            if (!Regex.IsMatch(id ?? "", @"^[A-Za-z0-9._-]+$")) return null;
            object meta = J.Lire(Web.Texte("https://archive.org/metadata/" + id, 30000, "Tweakium"));
            var fichiers = J.V(meta, "files") as object[];
            if (fichiers == null) return null;
            foreach (object f in fichiers)
            {
                string nom = J.S(f, "name");
                if (!string.Equals(nom.Split('/').Last(), c.Nom, StringComparison.OrdinalIgnoreCase)) continue;
                long taille;
                if (!long.TryParse(J.S(f, "size"), out taille) || taille != c.Taille) continue;
                if (!string.Equals(J.S(f, "sha1"), c.Sha1, StringComparison.OrdinalIgnoreCase)) continue;
                return "https://archive.org/download/" + id + "/" + string.Join("/", nom.Split('/').Select(x => Uri.EscapeDataString(x)).ToArray());
            }
            return null;
        }

        // Autres éléments d'archive.org qui portent ce nom de fichier (recherche plein texte ; vérifiés ensuite un par un).
        static IEnumerable<string> ChercherCopies(string nom)
        {
            var ids = new List<string>();
            try
            {
                string q = Uri.EscapeDataString(Path.GetFileNameWithoutExtension(nom));
                object r = J.Lire(Web.Texte("https://archive.org/advancedsearch.php?q=" + q + "&fl%5B%5D=identifier&rows=25&output=json", 30000, "Tweakium"));
                var docs = J.V(J.V(r, "response"), "docs") as object[];
                if (docs != null) foreach (object d in docs) { string id = J.S(d, "identifier"); if (id.Length > 0) ids.Add(id); }
            }
            catch (Exception e) { Programme.Trace("archive.org, recherche : " + e.Message); }
            return ids;
        }

        // Nom et lien de l'ISO d'un produit dans une langue (« fr-fr ») ; nom null = pas dans la liste. Hors du fil de la fenêtre.
        public static string LienMassgrave(string cle, string code, out string nom)
        {
            nom = null;
            ProduitMG p;
            if (!Produits.TryGetValue(cle ?? "", out p)) return null;
            string html = Web.Texte(p.Page, 30000, "Tweakium");
            nom = TrouverNom(html, code + p.Motif);
            return nom == null ? null : TrouverLien(html, nom);
        }
        public static string CodeLangue(string langue) { string c; return CodesLangue.TryGetValue(langue ?? "", out c) ? c : null; }

        // Noms d'ISO de la page qui suivent le motif (« fr-fr_windows_11_..._*.iso »).
        public static string TrouverNom(string html, string motif)
        {
            var re = new Regex("^" + Regex.Escape(motif).Replace("\\*", ".*") + "$", RegexOptions.IgnoreCase);
            foreach (Match m in Regex.Matches(html, @"[a-z]{2}-[a-z]{2}_windows_[a-z0-9_.\-]+?\.iso"))
                if (re.IsMatch(m.Value)) return m.Value;
            return null;
        }

        static readonly Regex Exclus = new Regex(@"^https?://([a-z0-9-]+\.)*(massgrave\.dev|github\.com|githubusercontent\.com|microsoft\.com|live\.com|google\.com|googleapis\.com|gstatic\.com|cloudflare\.com|cloudflareinsights\.com|w3\.org|schema\.org)([/:?#]|$)|\.(css|js|mjs|png|svg|ico|jpe?g|webp|gif|woff2?|ttf|json|xml|txt)([?#]|$)", RegexOptions.IgnoreCase);

        // Lien du fichier : <a href="https://hebergeur/...">nom.iso</a> (guillemets doubles, simples ou absents : la page est minifiée).
        public static string TrouverLien(string html, string nom)
        {
            html = Regex.Replace(Regex.Replace(Regex.Replace(html, @"\\/", "/"), @"\\u002[Ff]", "/"), "&#x2[Ff];|&#47;", "/");
            string lien = null;
            Match m = Regex.Match(html, "<a\\b[^>]*?\\shref\\s*=\\s*[\"']?(https?://[^\"'\\s>]+)[^>]*>(?:\\s|<[^>]+>)*" + Regex.Escape(nom), RegexOptions.IgnoreCase);
            if (m.Success && !Exclus.IsMatch(m.Groups[1].Value)) lien = m.Groups[1].Value;
            if (lien == null)
            {
                // Sinon : un lien externe de la même ligne du tableau, puis le plus proche du nom.
                foreach (Match n in Regex.Matches(html, Regex.Escape(nom)))
                {
                    int pos = n.Index;
                    int debut = Math.Max(html.LastIndexOf("<tr", pos, StringComparison.OrdinalIgnoreCase), html.LastIndexOf("<li", pos, StringComparison.OrdinalIgnoreCase));
                    int f1 = html.IndexOf("</tr>", pos, StringComparison.OrdinalIgnoreCase), f2 = html.IndexOf("</li>", pos, StringComparison.OrdinalIgnoreCase);
                    int fin = f1 < 0 ? f2 : (f2 < 0 ? f1 : Math.Min(f1, f2));
                    if (debut >= 0 && fin > pos && fin - debut < 3000)
                    {
                        foreach (Match u in Regex.Matches(html.Substring(debut, fin - debut), "https?://[^\\s\"'<>\\\\)\\]]+"))
                            if (!Exclus.IsMatch(u.Value)) { lien = u.Value; break; }
                        if (lien != null) break;
                    }
                    int zone = Math.Max(0, pos - 1500);
                    string autour = html.Substring(zone, Math.Min(3000, html.Length - zone));
                    var proches = Regex.Matches(autour, "https?://[^\\s\"'<>\\\\)\\]]+").Cast<Match>().Where(u => !Exclus.IsMatch(u.Value)).OrderBy(u => Math.Abs(u.Index - (pos - zone))).ToList();
                    if (proches.Count > 0) { lien = proches[0].Value; break; }
                }
            }
            if (lien != null) lien = Regex.Replace(lien, "&(quot|#34|#x22|#39|#x27|lt|gt);.*$", "").Replace("&amp;", "&");
            return lien;
        }

        // ----- Microsoft (lien demandé avec Fido, de l'auteur de Rufus) -----
        public static void DepuisMicrosoft(string win, string langue, string dossier)
        {
            if (!Prendre("ISO : lien Microsoft…")) return;
            Progression.Etape(op, "Windows " + win + " (" + langue + ")");
            Fil(delegate
            {
                Journal.Ecrire("ISO Microsoft : Windows " + win + " (" + langue + ", 64 bits).");
                Journal.Ecrire("   Récupération de Fido (github.com/pbatard/Fido), puis demande du lien à Microsoft…");
                string url = LienMicrosoft(win, langue);
                if (url == null)
                {
                    Journal.Ecrire("Microsoft n'a pas donné de lien direct (il bloque parfois ces demandes). La page officielle s'ouvre ; sinon, réessaie plus tard.", "Erreur");
                    U.SurUI(delegate { U.Lien("https://www.microsoft.com/fr-fr/software-download/windows" + win); });
                    Liberer();
                    return;
                }
                string nom = Uri.UnescapeDataString(new Uri(url).Segments.Last());
                if (!nom.EndsWith(".iso", StringComparison.OrdinalIgnoreCase) || nom.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) nom = "Windows" + win + "-" + langue.Replace(" ", "") + "-x64.iso";
                string fichier = Path.Combine(dossier, nom);
                if (Telecharger(url, fichier)) { if (!Finaliser(fichier)) Liberer(); }
                else
                {
                    Journal.Ecrire("Les serveurs de Microsoft ont refusé le téléchargement : la page officielle s'ouvre.", "Erreur");
                    U.SurUI(delegate { U.Lien("https://www.microsoft.com/fr-fr/software-download/windows" + win); });
                    Liberer();
                }
            });
        }

        // Lien direct de l'ISO chez Microsoft, demandé par Fido (null si Microsoft refuse). Hors du fil de la fenêtre.
        // Fido est lu sur son GitHub puis exécuté en mémoire, dans un PowerShell interne à Tweakium : aucun script
        // téléchargé n'est écrit sur le disque ni lancé dans un powershell.exe caché, ce que les antivirus prennent
        // pour un logiciel espion (Microsoft Defender : Behavior:Win32/LummaC2.SA).
        public static string LienMicrosoft(string win, string langue)
        {
            string script = Web.Texte("https://raw.githubusercontent.com/pbatard/Fido/master/Fido.ps1", 30000, "Tweakium");
            if (string.IsNullOrEmpty(script) || !script.Contains("GetUrl")) return null;
            var lignes = new List<string>();
            var iss = System.Management.Automation.Runspaces.InitialSessionState.CreateDefault2();
            iss.ExecutionPolicy = Microsoft.PowerShell.ExecutionPolicy.Bypass;
            using (var rs = System.Management.Automation.Runspaces.RunspaceFactory.CreateRunspace(iss))
            {
                rs.Open();
                rs.SessionStateProxy.SetVariable("ProgressPreference", "SilentlyContinue");
                using (var ps = System.Management.Automation.PowerShell.Create())
                {
                    ps.Runspace = rs;
                    ps.AddScript(script).AddParameter("Win", win).AddParameter("Rel", "Latest").AddParameter("Ed", "Pro")
                      .AddParameter("Lang", langue).AddParameter("Arch", "x64").AddParameter("GetUrl");
                    var entree = new System.Management.Automation.PSDataCollection<System.Management.Automation.PSObject>();
                    entree.Complete();
                    var sortie = new System.Management.Automation.PSDataCollection<System.Management.Automation.PSObject>();
                    var a = ps.BeginInvoke(entree, sortie);
                    if (!a.AsyncWaitHandle.WaitOne(180000))
                    {
                        try { ps.Stop(); } catch { }
                        throw new TimeoutException("pas de réponse après 180 s");
                    }
                    // Fido finit par « exit » quand Microsoft refuse : pas de lien, sans que ce soit une erreur de Tweakium.
                    try { ps.EndInvoke(a); } catch (Exception e) { Programme.Trace("Fido : " + e.Message); }
                    foreach (var o in sortie.ReadAll()) if (o != null) lignes.Add(o.ToString());
                }
            }
            return lignes.Select(l => l.Trim()).LastOrDefault(l => Regex.IsMatch(l, @"^https://[^/]*\.microsoft\.com/", RegexOptions.IgnoreCase));
        }

        // ----- Téléchargement direct (reprend un fichier .part laissé par un essai précédent) -----
        // Renvoie false si l'hébergeur refuse les programmes (403, page web au lieu du fichier).
        static bool Telecharger(string url, string fichier)
        {
            try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
            Directory.CreateDirectory(Path.GetDirectoryName(fichier));
            string partiel = fichier + ".part";
            long deja = File.Exists(partiel) ? new FileInfo(partiel).Length : 0;
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "Tweakium";
            req.AllowAutoRedirect = true;
            req.MaximumAutomaticRedirections = 10;
            req.Timeout = 60000;
            req.ReadWriteTimeout = 120000;
            if (deja > 0) req.AddRange(deja);
            HttpWebResponse rep;
            try { rep = (HttpWebResponse)req.GetResponse(); }
            catch (WebException e)
            {
                var r = e.Response as HttpWebResponse;
                if (r != null && ((int)r.StatusCode == 403 || (int)r.StatusCode == 429 || (int)r.StatusCode == 503))
                {
                    Journal.Ecrire("   " + new Uri(url).Host + " refuse les téléchargements automatiques (code " + (int)r.StatusCode + ").", "Attention");
                    r.Close();
                    return false;
                }
                if (r != null && (int)r.StatusCode == 416) { r.Close(); deja = 0; File.Delete(partiel); return Telecharger(url, fichier); }
                throw;
            }
            using (rep)
            {
                string type = rep.ContentType ?? "";
                if (type.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) && rep.ContentLength < 100L * 1024 * 1024)
                {
                    Journal.Ecrire("   " + new Uri(url).Host + " a renvoyé une page web au lieu de l'ISO.", "Attention");
                    return false;
                }
                bool reprise = rep.StatusCode == HttpStatusCode.PartialContent && deja > 0;
                if (!reprise) deja = 0;
                long total = rep.ContentLength > 0 ? rep.ContentLength + deja : -1;
                Journal.Ecrire("   Téléchargement depuis " + rep.ResponseUri.Host + (total > 0 ? " (" + U.Taille(total) + ")" : "") + " vers " + fichier + (reprise ? ", reprise à " + U.Taille(deja) : "") + ".");
                var chrono = System.Diagnostics.Stopwatch.StartNew();
                long recu = deja, depuisDebut = 0;
                int dernierPalier = total > 0 ? (int)(deja * 10 / total) : 0;
                DateTime dernierBadge = DateTime.MinValue, dernierJournal = DateTime.Now;
                using (var s = rep.GetResponseStream())
                using (var f = new FileStream(partiel, reprise ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.Read, 1 << 20))
                {
                    var tampon = new byte[1 << 20];
                    int n;
                    Progression.Octets(op, recu, total);
                    while ((n = s.Read(tampon, 0, tampon.Length)) > 0)
                    {
                        SiArrete();
                        f.Write(tampon, 0, n);
                        recu += n; depuisDebut += n;
                        Progression.Octets(op, recu, total);
                        if ((DateTime.Now - dernierBadge).TotalSeconds >= 1)
                        {
                            dernierBadge = DateTime.Now;
                            Badge(total > 0 ? "ISO : " + (recu * 100 / total) + " % (" + U.Taille(recu) + " / " + U.Taille(total) + ")" : "ISO : " + U.Taille(recu));
                        }
                        int palier = total > 0 ? (int)(recu * 10 / total) : (int)(recu / (500L << 20));
                        if (palier > dernierPalier || (DateTime.Now - dernierJournal).TotalMinutes >= 2)
                        {
                            dernierPalier = Math.Max(dernierPalier, palier);
                            dernierJournal = DateTime.Now;
                            double debit = depuisDebut / Math.Max(1, chrono.Elapsed.TotalSeconds);
                            string reste = total > 0 && debit > 0 ? ", encore environ " + Duree((total - recu) / debit) : "";
                            Journal.Ecrire("   ISO : " + (total > 0 ? (recu * 100 / total) + " % (" + U.Taille(recu) + " sur " + U.Taille(total) + ")" : U.Taille(recu)) + ", " + U.Taille((long)debit) + "/s" + reste + ".");
                        }
                    }
                }
                if (total > 0 && recu < total) throw new IOException("connexion coupée à " + U.Taille(recu) + " sur " + U.Taille(total) + ". Relance le téléchargement : il reprendra où il s'est arrêté.");
            }
            if (new FileInfo(partiel).Length < 100L * 1024 * 1024)
            {
                File.Delete(partiel);
                Journal.Ecrire("   Le fichier reçu est trop petit pour un ISO.", "Attention");
                return false;
            }
            if (File.Exists(fichier)) File.Delete(fichier);
            File.Move(partiel, fichier);
            return true;
        }

        // ----- Téléchargement en plusieurs morceaux à la fois (copies vérifiées) -----
        // Les serveurs comme archive.org limitent le débit de chaque connexion : le fichier est coupé en morceaux reçus en
        // même temps. « .part.morceaux » garde ce que chaque morceau a reçu : un arrêt (bouton, coupure, Tweakium fermé)
        // reprend là où il s'était arrêté. false : le serveur ne sert pas ce fichier (taille différente, pas de reprise).
        static bool TelechargerEnMorceaux(string url, string fichier, long taille)
        {
            try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
            if (ServicePointManager.DefaultConnectionLimit < 4 * Morceaux) ServicePointManager.DefaultConnectionLimit = 4 * Morceaux;
            Directory.CreateDirectory(Path.GetDirectoryName(fichier));
            // Adresse finale (archive.org renvoie vers un de ses serveurs) et taille réelle, demandées avec un seul octet.
            string finale; long total = -1;
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "Tweakium";
            req.Timeout = 60000;
            req.AddRange(0L, 0L);
            using (var rep = (HttpWebResponse)req.GetResponse())
            {
                finale = rep.ResponseUri.AbsoluteUri;
                var m = Regex.Match(rep.Headers["Content-Range"] ?? "", @"/(\d+)\s*$");
                if (rep.StatusCode != HttpStatusCode.PartialContent || !m.Success || !long.TryParse(m.Groups[1].Value, out total)) total = -1;
            }
            if (total <= 0 || (taille > 0 && total != taille))
            {
                Journal.Ecrire("   Ce serveur ne sert pas le fichier attendu (" + (total > 0 ? U.Taille(total) : "taille inconnue") + ").", "Attention");
                return false;
            }
            string partiel = fichier + ".part", carnet = fichier + ".part.morceaux";
            long[][] morceaux = LireCarnet(carnet, total);
            if (morceaux == null || !File.Exists(partiel) || new FileInfo(partiel).Length != total)
            {
                morceaux = new long[Morceaux][];
                long part = total / Morceaux;
                for (int i = 0; i < Morceaux; i++) morceaux[i] = new[] { i * part, i == Morceaux - 1 ? total - 1 : (i + 1) * part - 1, 0L };
                using (var f = new FileStream(partiel, FileMode.Create, FileAccess.Write, FileShare.ReadWrite)) f.SetLength(total);
                EcrireCarnet(carnet, total, morceaux);
            }
            long deja = morceaux.Sum(x => x[2]);
            Journal.Ecrire("   Copie vérifiée : téléchargement depuis " + new Uri(finale).Host + " en " + Morceaux + " morceaux à la fois (" + U.Taille(total) + ") vers " + fichier + (deja > 0 ? ", reprise à " + U.Taille(deja) : "") + ".");
            string erreur = null;
            var fils = new List<Thread>();
            for (int i = 0; i < morceaux.Length; i++)
            {
                long[] mc = morceaux[i];
                if (mc[2] >= mc[1] - mc[0] + 1) continue;
                var t = new Thread(delegate ()
                {
                    int essais = 0;
                    while (!arret && erreur == null && mc[2] < mc[1] - mc[0] + 1)
                    {
                        try
                        {
                            var r = (HttpWebRequest)WebRequest.Create(finale);
                            r.UserAgent = "Tweakium";
                            r.Timeout = 60000;
                            r.ReadWriteTimeout = 120000;
                            r.AddRange(mc[0] + mc[2], mc[1]);
                            using (var rep = (HttpWebResponse)r.GetResponse())
                            {
                                if (rep.StatusCode != HttpStatusCode.PartialContent) throw new IOException("le serveur ne sert plus de morceaux (code " + (int)rep.StatusCode + ")");
                                using (var s = rep.GetResponseStream())
                                using (var f = new FileStream(partiel, FileMode.Open, FileAccess.Write, FileShare.ReadWrite, 1 << 16))
                                {
                                    f.Position = mc[0] + mc[2];
                                    var tampon = new byte[1 << 18];
                                    int n;
                                    while (!arret && (n = s.Read(tampon, 0, (int)Math.Min(tampon.Length, mc[1] - mc[0] + 1 - mc[2]))) > 0)
                                    {
                                        f.Write(tampon, 0, n);
                                        Interlocked.Add(ref mc[2], n);
                                        essais = 0;
                                    }
                                }
                            }
                        }
                        catch (Exception e)
                        {
                            if (arret) break;
                            if (++essais > 8) { erreur = e.Message; break; }
                            Programme.Trace("Morceau " + mc[0] + " : " + e.Message + " (essai " + essais + ")");
                            Thread.Sleep(Math.Min(30000, 1000 * essais * essais));
                        }
                    }
                });
                t.IsBackground = true;
                t.Name = "Morceau ISO " + i;
                fils.Add(t);
                t.Start();
            }
            var chrono = System.Diagnostics.Stopwatch.StartNew();
            DateTime dernierCarnet = DateTime.Now, dernierBadge = DateTime.MinValue;
            int dernierPalier = (int)(deja * 10 / total);
            while (fils.Any(t => t.IsAlive))
            {
                Thread.Sleep(250);
                long recu = morceaux.Sum(x => Interlocked.Read(ref x[2]));
                Progression.Octets(op, recu, total);
                if ((DateTime.Now - dernierBadge).TotalSeconds >= 1) { dernierBadge = DateTime.Now; Badge("ISO : " + (recu * 100 / total) + " % (" + U.Taille(recu) + " / " + U.Taille(total) + ")"); }
                if ((DateTime.Now - dernierCarnet).TotalSeconds >= 2) { dernierCarnet = DateTime.Now; EcrireCarnet(carnet, total, morceaux); }
                int palier = (int)(recu * 10 / total);
                if (palier > dernierPalier)
                {
                    dernierPalier = palier;
                    double debit = (recu - deja) / Math.Max(1, chrono.Elapsed.TotalSeconds);
                    Journal.Ecrire("   ISO : " + (recu * 100 / total) + " % (" + U.Taille(recu) + " sur " + U.Taille(total) + "), " + U.Taille((long)debit) + "/s" + (debit > 0 ? ", encore environ " + Duree((total - recu) / debit) : "") + ".");
                }
            }
            EcrireCarnet(carnet, total, morceaux);
            SiArrete();
            if (erreur != null) throw new IOException("connexion perdue (" + erreur + "). Relance le téléchargement : il reprendra là où il s'est arrêté.");
            if (morceaux.Any(x => x[2] < x[1] - x[0] + 1)) throw new IOException("téléchargement incomplet. Relance-le : il reprendra là où il s'est arrêté.");
            try { File.Delete(carnet); } catch { }
            if (File.Exists(fichier)) File.Delete(fichier);
            File.Move(partiel, fichier);
            return true;
        }

        // Carnet des morceaux : une ligne « total », puis « début fin reçus » par morceau.
        static long[][] LireCarnet(string carnet, long total)
        {
            try
            {
                if (!File.Exists(carnet)) return null;
                var lignes = File.ReadAllLines(carnet);
                if (lignes.Length < 2 || lignes[0].Trim() != total.ToString()) return null;
                var r = lignes.Skip(1).Where(l => l.Trim().Length > 0).Select(l => l.Trim().Split(' ').Select(long.Parse).ToArray()).ToArray();
                if (r.Length == 0 || r.Any(x => x.Length != 3 || x[2] < 0 || x[2] > x[1] - x[0] + 1)) return null;
                return r;
            }
            catch { return null; }
        }
        static void EcrireCarnet(string carnet, long total, long[][] morceaux)
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine(total.ToString());
                foreach (var x in morceaux) sb.AppendLine(x[0] + " " + x[1] + " " + Interlocked.Read(ref x[2]));
                File.WriteAllText(carnet + ".tmp", sb.ToString());
                if (File.Exists(carnet)) File.Delete(carnet);
                File.Move(carnet + ".tmp", carnet);
            }
            catch (Exception e) { Programme.Trace("Carnet des morceaux : " + e.Message); }
        }

        static string Duree(double secondes)
        {
            if (secondes < 90) return Math.Max(1, (int)Math.Round(secondes)) + " s";
            if (secondes < 5400) return (int)Math.Round(secondes / 60) + " min";
            return (secondes / 3600).ToString("0.0") + " h";
        }

        // ----- Hébergeur protégé : sa page dans une fenêtre de Tweakium (FenetreWeb.cs) -----
        // La personne clique elle-même sur le bouton de téléchargement (Tweakium ne fait jamais la vérification à sa place) ;
        // le fichier va directement dans le dossier choisi. Sans WebView2 sur ce PC : la page s'ouvre dans le navigateur.
        static void ViaFenetre(string lien, string nom, string hote, string dossier)
        {
            var fin = new ManualResetEvent(false);
            string recu = null, erreur = null;
            bool ouverte = false, repli = false;
            palierFenetre = 0;
            Badge("ISO : clique sur le bouton de téléchargement dans la fenêtre de Tweakium");
            Progression.Indetermine(op);
            Progression.Etape(op, "En attente de ton clic dans la fenêtre de Tweakium");
            op.QuestionArret = L.T("Arrêter le téléchargement de Windows ? Il faudra le recommencer.");
            op.Arreter = delegate { arret = true; U.SurUI(delegate { try { NavigateurIntegre.Annuler(); } catch { } }); };
            U.SurUI(delegate
            {
                try
                {
                    ouverte = NavigateurIntegre.Telecharger(lien, nom, hote, dossier, op, delegate (string f, string e, bool r)
                    {
                        recu = f; erreur = e; repli = r;
                        fin.Set();
                    });
                }
                catch (Exception x) { Programme.Trace("Fenêtre intégrée (WebView2) : " + x); }
                if (!ouverte) fin.Set();
            });
            fin.WaitOne();
            if (!ouverte || repli)
            {
                if (erreur != null) Programme.Trace("Fenêtre intégrée : " + erreur);
                op.QuestionArret = L.T("Arrêter le téléchargement de Windows ? Ce qui est reçu est gardé : il reprendra là où il s'est arrêté.");
                op.Arreter = delegate { arret = true; };
                ViaNavigateur(lien, nom, hote);
                return;
            }
            if (recu != null)
            {
                Journal.Ecrire("   ISO reçu par la fenêtre de Tweakium : " + recu, "OK");
                if (!Finaliser(recu)) Liberer();
                return;
            }
            if (arret)
            {
                Journal.Ecrire("Téléchargement de l'ISO arrêté.", "Attention");
                Progression.Finir(op, 3, "Arrêté");
            }
            else if (string.IsNullOrEmpty(erreur)) Journal.Ecrire("Fenêtre fermée avant le téléchargement : rien n'a été téléchargé.", "Attention");
            else Journal.Ecrire("Téléchargement de l'ISO : " + erreur, "Erreur");
            Liberer();
        }

        // Octets reçus par la fenêtre intégrée (sur le fil de la fenêtre) : badge du bas et une ligne de journal par dizaine.
        static long palierFenetre;
        public static void AvancerFenetre(long recu, long total)
        {
            if (op == null) return;
            Progression.Octets(op, recu, total);
            Badge(total > 0 ? "ISO : " + (recu * 100 / total) + " % (" + U.Taille(recu) + " / " + U.Taille(total) + ")" : "ISO : " + U.Taille(recu));
            long palier = total > 0 ? recu * 10 / total : recu / (500L << 20);
            if (palier > palierFenetre)
            {
                palierFenetre = palier;
                Journal.Ecrire("   ISO : " + (total > 0 ? (recu * 100 / total) + " % (" + U.Taille(recu) + " sur " + U.Taille(total) + ")" : U.Taille(recu) + " reçus") + ".");
            }
        }

        // ISO complet du même nom déjà là (dossier choisi, puis Téléchargements) : « nom.iso » ou « nom (1).iso ».
        // Un navigateur ne donne le nom final qu'à la fin du téléchargement, et Tweakium renomme son .part à la fin :
        // un fichier à ce nom est donc complet. null = pas trouvé.
        static string IsoDejaLa(string nom, string dossier)
        {
            string base_ = Path.GetFileNameWithoutExtension(nom);
            var final = new Regex("^" + Regex.Escape(base_) + @"( \(\d+\))?\.iso$", RegexOptions.IgnoreCase);
            foreach (string d in new[] { dossier, DossierTelechargements }.Where(x => !string.IsNullOrEmpty(x)).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                FileInfo[] fichiers;
                try { fichiers = new DirectoryInfo(d).GetFiles("*.iso"); } catch { continue; }
                foreach (var f in fichiers.Where(x => final.IsMatch(x.Name) && x.Length > 1073741824L).OrderByDescending(x => x.LastWriteTime))
                {
                    try { using (new FileStream(f.FullName, FileMode.Open, FileAccess.Read, FileShare.Read)) { } }
                    catch { continue; }   // encore ouvert par un programme (copie en cours)
                    return f.FullName;
                }
            }
            return null;
        }

        static bool FichierEnCours(FileInfo f)
        {
            return f.Extension.Equals(".crdownload", StringComparison.OrdinalIgnoreCase) || f.Extension.Equals(".part", StringComparison.OrdinalIgnoreCase)
                || f.Extension.Equals(".download", StringComparison.OrdinalIgnoreCase) || f.Extension.Equals(".partial", StringComparison.OrdinalIgnoreCase);
        }

        // ----- Sans WebView2 : la page s'ouvre dans le navigateur, Tweakium suit le fichier dans Téléchargements -----
        static void ViaNavigateur(string lien, string nom, string hote)
        {
            string dossier = DossierTelechargements;
            Journal.Ecrire(hote + " bloque les programmes (vérification humaine). La page du fichier s'ouvre dans ton navigateur : clique sur le bouton de téléchargement. Tweakium suit le téléchargement dans " + dossier + " et reprend l'ISO tout seul.", "Attention");
            // Seuls les fichiers écrits après l'ouverture de la page comptent : un ancien fichier du dossier n'est
            // jamais pris pour le nouveau téléchargement.
            DateTime debut = DateTime.Now.AddSeconds(-5);
            // « Arrêter » arrête le suivi de Tweakium, pas le navigateur : la question et le journal le disent.
            op.QuestionArret = L.T("Arrêter le suivi du téléchargement ? Ton navigateur continue de son côté : annule-le dans ses téléchargements si tu n'en veux plus.");
            messageArret = "Tweakium ne suit plus le téléchargement. Ton navigateur continue de son côté : annule-le dans ses téléchargements si tu n'en veux plus.";
            U.SurUI(delegate { U.Lien(lien); });
            string base_ = Path.GetFileNameWithoutExtension(nom);
            var final = new Regex("^" + Regex.Escape(base_) + @"( \(\d+\))?\.iso$", RegexOptions.IgnoreCase);
            DateTime limite = DateTime.Now.AddHours(4);
            long tailleAvant = -1, dernierPalier = 0, tailleJournal = 0;
            DateTime heureJournal = DateTime.Now;
            bool lenteurDite = false, attenteDite = false;
            int stable = 0;
            Badge("ISO : en attente de ton clic dans le navigateur");
            Progression.Indetermine(op);
            Progression.Etape(op, "En attente de ton clic dans le navigateur");
            while (DateTime.Now < limite)
            {
                Thread.Sleep(2000);
                SiArrete();
                FileInfo[] fichiers;
                try { fichiers = new DirectoryInfo(dossier).GetFiles(); } catch { continue; }
                // En cours : .crdownload (Chrome, Edge), .part (Firefox), .download / .partial (autres). Le nom du
                // fichier n'est pas toujours connu : Chrome écrit d'abord « Unconfirmed 123.crdownload », traduit dans la
                // langue de Windows (« Non confirmé », « Nicht bestätigt »…). Tout fichier en cours créé depuis
                // l'ouverture de la page compte donc, en plus de ceux qui portent le nom de l'ISO.
                var encours = fichiers.Where(f => FichierEnCours(f)
                                                    && (f.Name.StartsWith(base_, StringComparison.OrdinalIgnoreCase) || f.CreationTime > debut)
                                                    && f.LastWriteTime > DateTime.Now.AddMinutes(-2)).OrderByDescending(f => f.Length).FirstOrDefault();
                var fini = fichiers.Where(f => final.IsMatch(f.Name) && f.Length > 1073741824L && f.LastWriteTime > debut).OrderByDescending(f => f.LastWriteTime).FirstOrDefault();
                if (encours != null)
                {
                    stable = 0;
                    Badge("ISO (navigateur) : " + U.Taille(encours.Length));
                    Progression.Etape(op, "Reçu par ton navigateur");
                    Progression.Octets(op, encours.Length, -1);
                    long palier = encours.Length / (500L << 20);
                    if (palier > dernierPalier)
                    {
                        // Débit depuis la ligne précédente du journal.
                        double secondes = Math.Max(1, (DateTime.Now - heureJournal).TotalSeconds);
                        double debit = tailleJournal > 0 ? (encours.Length - tailleJournal) / secondes : -1;
                        dernierPalier = palier; tailleJournal = encours.Length; heureJournal = DateTime.Now;
                        if (debit > 0) Journal.Ecrire("   ISO (navigateur) : " + U.Taille(encours.Length) + " reçus, " + U.Taille((long)debit) + "/s.");
                        else Journal.Ecrire("   ISO (navigateur) : " + U.Taille(encours.Length) + " reçus.");
                    }
                    else if (tailleJournal == 0 && encours.Length > 0) { tailleJournal = encours.Length; heureJournal = DateTime.Now; }
                    // Lent (moins de 2 Mo/s sur au moins une minute) : le débit vient surtout de l'hébergeur, dit une fois.
                    if (!lenteurDite && tailleJournal > 0 && (DateTime.Now - heureJournal).TotalSeconds >= 60
                        && (encours.Length - tailleJournal) / (DateTime.Now - heureJournal).TotalSeconds < 2.0 * 1024 * 1024)
                    {
                        lenteurDite = true;
                        Journal.Ecrire("   Téléchargement lent : le débit dépend surtout de " + hote + ", un hébergeur gratuit qui varie beaucoup selon l'heure (de quelques centaines de Ko/s à plusieurs dizaines de Mo/s). Laisse-le continuer : il accélère souvent tout seul.", "Attention");
                    }
                    continue;
                }
                // Le fichier en cours ne bouge plus depuis 2 minutes : souvent, le navigateur a tout reçu mais attend une
                // réponse (fichier rare à « Conserver », ou dossier à choisir). Dit une fois.
                if (!attenteDite && fini == null)
                {
                    var arrete = fichiers.Where(f => FichierEnCours(f) && f.CreationTime > debut && f.Length > 1073741824L
                                                     && f.LastWriteTime < DateTime.Now.AddMinutes(-1)).FirstOrDefault();
                    if (arrete != null)
                    {
                        attenteDite = true;
                        Journal.Ecrire("   Ton navigateur a reçu " + U.Taille(arrete.Length) + " puis plus rien. S'il attend ta réponse, ouvre ses téléchargements et clique sur « Conserver » (ou choisis le dossier Téléchargements).", "Attention");
                        Progression.Etape(op, "Ton navigateur attend peut-être ta réponse (« Conserver »)");
                    }
                }
                if (fini == null) continue;
                // Terminé quand la taille ne bouge plus et que le navigateur a lâché le fichier.
                if (fini.Length != tailleAvant) { tailleAvant = fini.Length; stable = 0; continue; }
                if (++stable < 2) continue;
                try { using (new FileStream(fini.FullName, FileMode.Open, FileAccess.Read, FileShare.Read)) { } }
                catch { stable = 0; continue; }
                Journal.Ecrire("   ISO reçu par le navigateur : " + fini.FullName, "OK");
                if (!Finaliser(fini.FullName)) Liberer();
                return;
            }
            Journal.Ecrire("Tweakium a arrêté d'attendre l'ISO (4 h). S'il est ailleurs, choisis-le avec « Choisir un autre ISO » à l'étape 3.", "Attention");
            Liberer();
        }

        // ----- Fin : empreinte SHA-256, puis l'ISO devient celui de l'étape « Créer ton ISO » -----
        // false : l'empreinte officielle de ce fichier est connue et ce n'est pas elle (fichier abîmé ou modifié) ; il est
        // supprimé et rien n'est libéré (l'appelant essaie une autre copie ou appelle Liberer).
        static bool Finaliser(string fichier)
        {
            Badge("ISO : calcul de l'empreinte…");
            Journal.Ecrire("   Calcul de l'empreinte SHA-256…");
            Progression.Indetermine(op);
            Progression.Etape(op, "Calcul de l'empreinte SHA-256");
            // Le bouton « Arrêter » reste pendant le calcul (plusieurs Go à lire) : l'ISO est gardé, rien n'est effacé.
            op.QuestionArret = L.T("Arrêter le calcul de l'empreinte ? L'ISO est gardé : relance « Télécharger l'ISO » pour qu'il soit repris.");
            messageArret = "Calcul de l'empreinte arrêté. L'ISO est gardé : relance « Télécharger l'ISO » pour qu'il soit repris.";
            string h;
            using (var sha = SHA256.Create())
            using (var f = new FileStream(fichier, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20))
            {
                // Lu par morceaux : la barre avance pendant le calcul (un ISO fait plusieurs Go).
                var tampon = new byte[1 << 20];
                long lu = 0, taille = f.Length;
                int n;
                while ((n = f.Read(tampon, 0, tampon.Length)) > 0)
                {
                    SiArrete();
                    sha.TransformBlock(tampon, 0, n, null, 0);
                    lu += n;
                    Progression.Octets(op, lu, taille);
                }
                sha.TransformFinalBlock(tampon, 0, 0);
                h = BitConverter.ToString(sha.Hash).Replace("-", "");
            }
            var connu = Connu(fichier);
            if (connu != null && !string.Equals(h, connu.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                Journal.Ecrire("   Empreinte SHA-256 différente de celle de l'ISO de Microsoft (" + h + " au lieu de " + connu.Sha256 + ") : fichier abîmé ou modifié, il est supprimé.", "Erreur");
                try { File.Delete(fichier); } catch { }
                // Le téléchargement qui suit (autre copie, ou à nouveau) reprend les phrases du téléchargement.
                op.QuestionArret = L.T("Arrêter le téléchargement de Windows ? Ce qui est reçu est gardé : il reprendra là où il s'est arrêté.");
                messageArret = "Téléchargement de l'ISO arrêté. Relance-le : il reprendra là où il s'est arrêté.";
                return false;
            }
            try { File.WriteAllText(fichier + ".sha256.txt", h + "  " + Path.GetFileName(fichier) + Environment.NewLine); } catch { }
            try { Directory.CreateDirectory(Programme.Dossier); File.WriteAllText(PageReinstallation.FichierDernierIso, fichier); } catch { }
            Journal.Ecrire("ISO prêt : " + fichier + " (" + U.Taille(new FileInfo(fichier).Length) + ").", "OK");
            if (connu != null) Journal.Ecrire("   SHA-256 vérifié : identique à l'ISO de Microsoft " + connu.Nom + " (" + h + ").", "OK");
            else Journal.Ecrire("   SHA-256 : " + h + ". Compare-la avec une empreinte publique (cherche « " + Path.GetFileName(fichier) + " sha256 ») avant d'installer.");
            Journal.Ecrire("   Il est repris tout seul à l'étape 3 « Créer ton ISO ».", "OK");
            Progression.Etape(op, connu != null ? "Empreinte vérifiée : identique à l'ISO de Microsoft" : Path.GetFileName(fichier));
            Progression.Finir(op, 1, "ISO prêt");
            Liberer();
            U.SurUI(delegate { if (IsoPret != null) IsoPret(fichier); });
            return true;
        }
    }
}
