// Tweakium : téléchargement des ISO de Windows dans l'outil, sans aucune fenêtre. La progression va dans le journal
// du bas et dans le badge « Travail en cours », l'empreinte SHA-256 est calculée à la fin, puis l'ISO est repris tout
// seul à l'étape « Créer la clé USB ».
// Hébergeurs protégés par un défi anti-robot (buzzheavier.com, Cloudflare) : ils refusent tout programme. La page du
// fichier s'ouvre alors dans le navigateur ; après le clic sur « Download », Tweakium suit le fichier dans le dossier
// Téléchargements et le reprend tout seul. Tweakium ne contourne jamais ces protections.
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
        // Hébergeurs qui imposent un défi anti-robot à tout programme : on passe directement par le navigateur.
        static readonly string[] HotesNavigateur = { "buzzheavier.com" };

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
                    Finaliser(present);
                    return;
                }
                if (HotesNavigateur.Any(h => hote == h || hote.EndsWith("." + h))) { ViaNavigateur(lien, nom, hote); return; }
                string fichier = Path.Combine(dossier, nom);
                if (Telecharger(lien, fichier)) Finaliser(fichier);
                else ViaNavigateur(lien, nom, hote);
            });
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
                if (Telecharger(url, fichier)) Finaliser(fichier);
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

        static string Duree(double secondes)
        {
            if (secondes < 90) return Math.Max(1, (int)Math.Round(secondes)) + " s";
            if (secondes < 5400) return (int)Math.Round(secondes / 60) + " min";
            return (secondes / 3600).ToString("0.0") + " h";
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

        // ----- Hébergeur protégé : la page s'ouvre, Tweakium suit le fichier dans Téléchargements -----
        static void ViaNavigateur(string lien, string nom, string hote)
        {
            string dossier = DossierTelechargements;
            Journal.Ecrire(hote + " bloque les programmes (défi anti-robot Cloudflare). La page du fichier s'ouvre : clique sur « Download File ». Tweakium suit le téléchargement dans " + dossier + " et reprend l'ISO tout seul.", "Attention");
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
            Badge("ISO : en attente du clic sur « Download File »");
            Progression.Indetermine(op);
            Progression.Etape(op, "En attente du clic sur « Download File » dans ton navigateur");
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
                Finaliser(fini.FullName);
                return;
            }
            Journal.Ecrire("Tweakium a arrêté d'attendre l'ISO (4 h). S'il est ailleurs, choisis-le avec « Choisir un autre ISO » à l'étape 3.", "Attention");
            Liberer();
        }

        // ----- Fin : empreinte SHA-256, puis l'ISO devient celui de l'étape « Créer ton ISO » -----
        static void Finaliser(string fichier)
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
            try { File.WriteAllText(fichier + ".sha256.txt", h + "  " + Path.GetFileName(fichier) + Environment.NewLine); } catch { }
            try { Directory.CreateDirectory(Programme.Dossier); File.WriteAllText(PageReinstallation.FichierDernierIso, fichier); } catch { }
            Journal.Ecrire("ISO prêt : " + fichier + " (" + U.Taille(new FileInfo(fichier).Length) + ").", "OK");
            Journal.Ecrire("   SHA-256 : " + h + ". Compare-la avec une empreinte publique (cherche « " + Path.GetFileName(fichier) + " sha256 ») avant d'installer.");
            Journal.Ecrire("   Il est repris tout seul à l'étape 3 « Créer ton ISO ».", "OK");
            Progression.Etape(op, Path.GetFileName(fichier));
            Progression.Finir(op, 1, "ISO prêt");
            Liberer();
            U.SurUI(delegate { if (IsoPret != null) IsoPret(fichier); });
        }
    }
}
