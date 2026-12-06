// Tweakium : mesure des images par seconde (FPS) dans un jeu, avant et après tes réglages.
// Utilise PresentMon, l'outil libre d'Intel (licence MIT) que les testeurs de matériel utilisent : il lit les images
// envoyées à l'écran par le jeu, pour toutes les cartes graphiques (Nvidia, AMD, Intel). Tweakium le télécharge
// depuis sa page GitHub officielle la première fois, vérifie sa signature, et le lance sans fenêtre.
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
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Tweakium
{
    public static class MesureFps
    {
        static string Dossier { get { return Path.Combine(Programme.Dossier, "PresentMon"); } }
        static string Exe { get { return Path.Combine(Dossier, "PresentMon.exe"); } }
        static string FichierMesures { get { return Path.Combine(Programme.Dossier, "mesures-fps.json"); } }
        const string LienSecours = "https://github.com/GameTechDev/PresentMon/releases/download/v2.3.1/PresentMon-2.3.1-x64.exe";

        static TextBox jeux;
        static WrapPanel fenetres;   // programmes ouverts : un clic remplit le champ
        static StackPanel zone;
        static Button bouton;
        static TextBlock etat;
        static bool enCours;
        static string choixDuree = "60";

        // Carte ajoutée à la page Mesures, au style des pages refaites : carré de couleur, une phrase, le mode d'emploi
        // derrière « Détails », un bouton principal plein, le dernier résultat en grandes tuiles et l'historique en tableau.
        public const string Couleur = Teinte.Menthe;
        public static void Ajouter(StackPanel liste)
        {
            StackPanel corps;
            liste.Children.Add(Cartes.Carte("E7FC", Couleur, "Images par seconde dans un jeu", "Mesure ton jeu au même endroit, avant puis après tes réglages.",
                "Lance ton jeu et mets-toi toujours au même endroit (même carte, même scène). Choisis-le ici puis clique sur « Mesurer » : tu as 10 secondes pour revenir dans le jeu, la mesure se fait ensuite toute seule. Refais-la après tes réglages pour comparer.\n" +
                "Tweakium utilise PresentMon d'Intel (libre, licence MIT), téléchargé une fois depuis sa page GitHub officielle et vérifié (signature d'Intel). Il compte chaque image que le jeu envoie à l'écran, quelle que soit ta carte graphique. « 1 % bas » : la vitesse pendant les 1 % de moments les plus lents ; c'est ce qui se ressent comme des saccades, plus que la moyenne. Un écart de moins de 3 % entre deux mesures est dans la marge normale.", out corps));
            corps.Children.Add(Etapes.Section("Ton jeu"));
            var ligne = new WrapPanel();
            jeux = Etapes.ChampTexte("", 280, "Programme du jeu (ex. : cs2.exe)");
            jeux.Height = 34;
            jeux.Margin = new Thickness(0, 0, 8, 8);
            jeux.ToolTip = L.T("Le programme du jeu (son nom de fichier .exe). Lance le jeu d'abord, puis « Actualiser » et clique sur son nom.");
            ligne.Children.Add(jeux);
            var actualiser = U.Bouton("Actualiser", RemplirJeux, null, "E72C");
            actualiser.Margin = new Thickness(0, 0, 8, 8);
            ligne.Children.Add(actualiser);
            corps.Children.Add(ligne);
            fenetres = new WrapPanel();
            fenetres.Margin = new Thickness(0, 0, 0, 4);
            corps.Children.Add(fenetres);
            corps.Children.Add(Etapes.Section("Durée"));
            corps.Children.Add(Etapes.Puces("DureeFps", new List<string[]> { new[] { "30", "30 secondes" }, new[] { "60", "1 minute" }, new[] { "120", "2 minutes" } }, choixDuree, delegate { choixDuree = Etapes.C("DureeFps") ?? "60"; }));
            bouton = Etapes.Principal("Mesurer", Mesurer, "E7FC", Couleur);
            var effacer = U.Bouton("Effacer ces mesures", delegate
            {
                if (!U.Oui("Effacer toutes les mesures d'images par seconde ?")) return;
                try { File.Delete(FichierMesures); } catch { }
                Montrer();
            }, null, "E74D");
            Etapes.Boutons(corps, bouton, effacer);
            etat = Etapes.Note("");
            corps.Children.Add(etat);
            zone = new StackPanel();
            zone.Margin = new Thickness(0, 6, 0, 0);
            corps.Children.Add(zone);
            RemplirJeux();
            Montrer();
        }

        // Programmes avec une fenêtre visible, sans ceux de Windows et les plus courants qui ne sont pas des jeux.
        static readonly Regex PasUnJeu = new Regex(@"^(explorer|Tweakium|ApplicationFrameHost|SystemSettings|TextInputHost|ShellExperienceHost|StartMenuExperienceHost|SearchHost|LockApp|chrome|msedge|firefox|brave|opera|Discord|Spotify|steamwebhelper|EpicGamesLauncher|EADesktop|Battle\.net|Origin|GalaxyClient|devenv|Code|notepad|Taskmgr|mmc|cmd|powershell|WindowsTerminal|OpenConsole|conhost|obs64|NVIDIA Share|NVIDIA app|nvcplui|RadeonSoftware|WhatsApp|Teams|ms-teams|Outlook|WINWORD|EXCEL|POWERPNT|vlc|mpc-hc64|Telegram|Signal|Slack|claude|ChatGPT|Notion|Obsidian|Figma|thunderbird|Zoom|Skype|OneDrive|steam|upc|RiotClientServices|RiotClientUx|Overwolf|MSIAfterburner|RTSS|HWiNFO64|HWiNFO32|cpuz|Everything|7zFM|WinRAR|qbittorrent|Photoshop|Acrobat|AcroRd32|CalculatorApp|mspaint|SnippingTool|ScreenClippingHost|Razer Synapse|Razer Synapse 3|iCUE|lghub|SteelSeriesGG|ArmouryCrate|ShareX|Parsec|AnyDesk|TeamViewer|Twitch|Streamlabs OBS|PowerToys.*|GameBar|XboxPcApp|Playnite.DesktopApp|Ubisoft Connect)$", RegexOptions.IgnoreCase);

        static void RemplirJeux()
        {
            string avant = jeux.Text;
            var noms = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in Process.GetProcesses())
            {
                try { if (p.MainWindowHandle != IntPtr.Zero && p.SessionId != 0 && !PasUnJeu.IsMatch(p.ProcessName)) noms.Add(p.ProcessName + ".exe"); }
                catch { }
                finally { p.Dispose(); }
            }
            fenetres.Children.Clear();
            foreach (string n in noms)
            {
                string nom = n;
                var b = U.Bouton(nom, delegate { jeux.Text = nom; }, "BoutonLien", "E7FC");
                b.Margin = new Thickness(0, 0, 8, 4);
                b.ToolTip = L.T("Mesurer ce programme");
                fenetres.Children.Add(b);
            }
            if (string.IsNullOrEmpty(avant) && noms.Count == 1) jeux.Text = noms.Min;   // plusieurs fenêtres : c'est toi qui choisis le jeu
            if (etat != null && noms.Count == 0) etat.Text = L.T("Aucun jeu ouvert : lance ton jeu, puis clique sur « Actualiser ». Tu peux aussi taper le nom de son programme (ex. : cs2.exe).");
        }

        // ----- Téléchargement et vérification de PresentMon (une seule fois) -----
        static string Preparer(Action<string> avance)
        {
            if (File.Exists(Exe) && SignatureIntel(Exe)) return null;
            Directory.CreateDirectory(Dossier);
            try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
            string lien = null, empreinte = null;
            try
            {
                avance("Recherche de la dernière version de PresentMon…");
                object rel = J.Lire(Web.Texte("https://api.github.com/repos/GameTechDev/PresentMon/releases/latest", 20000, "Tweakium"));
                foreach (object a in J.A(rel, "assets"))
                {
                    string nom = J.S(a, "name");
                    if (Regex.IsMatch(nom, @"^PresentMon-[\d.]+-x64\.exe$", RegexOptions.IgnoreCase))
                    {
                        lien = J.S(a, "browser_download_url");
                        string d = J.S(a, "digest");
                        if (d.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)) empreinte = d.Substring(7).ToLowerInvariant();
                        break;
                    }
                }
            }
            catch (Exception e) { Programme.Trace("PresentMon (GitHub) : " + e.Message); }
            if (string.IsNullOrEmpty(lien) || !lien.StartsWith("https://github.com/GameTechDev/PresentMon/", StringComparison.OrdinalIgnoreCase)) lien = LienSecours;
            avance("Téléchargement de PresentMon (Intel, environ 1 Mo)…");
            string temp = Exe + ".tmp";
            // Avec sa barre de progression (visible si la connexion est lente).
            var op = Progression.Commencer("presentmon", "Téléchargement de PresentMon", Coul.Rubrique("Mesures"), "E896");
            try { Progression.Telecharger(lien, temp, op); Progression.Finir(op, 1, "Terminé"); }
            catch { Progression.Finir(op, 2, "Pas terminé"); throw; }
            if (empreinte != null)
            {
                string calc;
                using (var sha = SHA256.Create())
                using (var f = File.OpenRead(temp)) calc = BitConverter.ToString(sha.ComputeHash(f)).Replace("-", "").ToLowerInvariant();
                if (calc != empreinte) { File.Delete(temp); return "le fichier téléchargé ne correspond pas à celui publié par Intel"; }
            }
            if (!SignatureIntel(temp)) { File.Delete(temp); return "le fichier téléchargé n'est pas signé par Intel"; }
            if (File.Exists(Exe)) File.Delete(Exe);
            File.Move(temp, Exe);
            Journal.Ecrire("PresentMon téléchargé et vérifié : " + Exe, "OK");
            return null;
        }

        // Signature Authenticode valide et émise pour Intel (vérifiée par Windows, via Get-AuthenticodeSignature).
        static bool SignatureIntel(string fichier)
        {
            try
            {
                string code = "$s = Get-AuthenticodeSignature -LiteralPath '" + fichier.Replace("'", "''") + "'; [string]$s.Status + '|' + [string]$s.SignerCertificate.Subject";
                string r = string.Join("", Silencieux.PowerShellInterne(code, 30000).ToArray()).Trim();
                // L'organisation du certificat (O=) doit être Intel Corporation : « Intel » ailleurs dans le nom ne suffit pas.
                return r.StartsWith("Valid|", StringComparison.OrdinalIgnoreCase) && Regex.IsMatch(r, @"(^|[|,]\s*)O=""?Intel Corporation""?\s*(,|$)", RegexOptions.IgnoreCase);
            }
            catch { return false; }
        }

        // ----- Mesure -----
        static void Mesurer()
        {
            if (enCours) return;
            string jeu = (jeux.Text ?? "").Trim();
            if (jeu.Length == 0) { etat.Text = L.T("Choisis ou tape d'abord le programme du jeu."); return; }
            if (!jeu.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) jeu += ".exe";
            if (!Regex.IsMatch(jeu, @"^[\w .()+\-]+\.exe$")) { etat.Text = L.T("Nom de programme invalide."); return; }
            int duree = 60; int.TryParse(choixDuree, out duree);
            enCours = true;
            bouton.IsEnabled = false;
            string csv = Path.Combine(Dossier, "capture.csv");
            string erreur = null;
            Dictionary<string, object> res = null;
            Action<string> avance = delegate (string t) { U.SurUI(delegate { etat.Text = L.T(t); }); };
            U.Fond(delegate
            {
                try
                {
                    erreur = Preparer(avance);
                    if (erreur != null) return;
                    if (File.Exists(csv)) File.Delete(csv);
                    var fin = DateTime.Now.AddSeconds(10 + duree);
                    var minuteur = new System.Threading.Timer(delegate
                    {
                        int reste = (int)Math.Ceiling((fin - DateTime.Now).TotalSeconds);
                        if (reste > duree) avance("Reviens dans ton jeu : la mesure commence dans " + (reste - duree) + " s…");
                        else if (reste > 0) avance("Mesure en cours dans " + jeu + " : encore " + reste + " s…");
                    }, null, 0, 1000);
                    try
                    {
                        string args = "--process_name \"" + jeu + "\" --output_file \"" + csv + "\" --delay 10 --timed " + duree + " --terminate_after_timed --no_console_stats --stop_existing_session --session_name Tweakium";
                        Silencieux.Executer(Exe, args, (duree + 60) * 1000);
                    }
                    finally { minuteur.Dispose(); }
                    if (!File.Exists(csv)) { erreur = "aucune image vue : le jeu était-il ouvert, et au premier plan ?"; return; }
                    res = Analyser(csv, jeu, out erreur);
                }
                catch (Exception e) { erreur = e.Message; }
            }, delegate
            {
                enCours = false;
                bouton.IsEnabled = true;
                if (res == null) { etat.Text = L.T("Mesure impossible : " + erreur); Journal.Ecrire("Mesure des images par seconde impossible : " + erreur, "Attention"); return; }
                try { System.Media.SystemSounds.Asterisk.Play(); } catch { }
                var l = Lire();
                l.Add(res);
                try { File.WriteAllText(FichierMesures, J.Ecrire(l), new UTF8Encoding(true)); } catch (Exception e) { Journal.Ecrire("Mesure non enregistrée : " + e.Message, "Erreur"); }
                etat.Text = L.T("Mesure terminée : " + Convert.ToString(res["Fps"], CultureInfo.InvariantCulture) + " images par seconde en moyenne.");
                Journal.Ecrire("Images par seconde dans " + jeu + " : " + Convert.ToString(res["Fps"], CultureInfo.InvariantCulture) + " en moyenne, " + Convert.ToString(res["Bas1"], CultureInfo.InvariantCulture) + " au 1 % bas.", "OK");
                Montrer();
            });
        }

        // Lit le CSV de PresentMon : temps entre deux images (ms) de la fenêtre de jeu qui en a envoyé le plus.
        static Dictionary<string, object> Analyser(string csv, string jeu, out string erreur)
        {
            erreur = null;
            var lignes = File.ReadAllLines(csv);
            if (lignes.Length < 2) { erreur = "aucune image vue : le jeu était-il ouvert, et au premier plan ?"; return null; }
            var tete = lignes[0].Split(',').Select(x => x.Trim()).ToList();
            int cTemps = tete.IndexOf("MsBetweenPresents");
            if (cTemps < 0) cTemps = tete.IndexOf("FrameTime");
            int cChaine = tete.IndexOf("SwapChainAddress");
            int cAffiche = tete.IndexOf("MsBetweenDisplayChange");
            if (cTemps < 0) { erreur = "format de PresentMon inattendu"; return null; }
            var parChaine = new Dictionary<string, List<double>>();
            var affichees = new Dictionary<string, List<double>>();
            foreach (string l in lignes.Skip(1))
            {
                var c = l.Split(',');
                if (c.Length <= cTemps) continue;
                double v;
                if (!double.TryParse(c[cTemps], NumberStyles.Float, CultureInfo.InvariantCulture, out v) || v <= 0 || v > 2000) continue;
                string ch = cChaine >= 0 && c.Length > cChaine ? c[cChaine] : "";
                List<double> lst;
                if (!parChaine.TryGetValue(ch, out lst)) { lst = new List<double>(); parChaine[ch] = lst; affichees[ch] = new List<double>(); }
                lst.Add(v);
                double a;
                if (cAffiche >= 0 && c.Length > cAffiche && double.TryParse(c[cAffiche], NumberStyles.Float, CultureInfo.InvariantCulture, out a) && a > 0) affichees[ch].Add(a);
            }
            if (parChaine.Count == 0) { erreur = "aucune image exploitable"; return null; }
            var cle = parChaine.OrderByDescending(x => x.Value.Count).First().Key;
            var t = parChaine[cle];
            if (t.Count < 30) { erreur = "trop peu d'images (" + t.Count + ") : le jeu était-il au premier plan ?"; return null; }
            var tri = t.OrderBy(x => x).ToList();
            double total = t.Sum();
            Func<double, double> centile = p => tri[Math.Min(tri.Count - 1, (int)Math.Floor(p * (tri.Count - 1)))];
            var m = new Dictionary<string, object>();
            m["Date"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            m["Jeu"] = jeu;
            m["Duree"] = Math.Round(total / 1000.0);
            m["Fps"] = Math.Round(1000.0 * t.Count / total, 1);
            m["Bas1"] = Math.Round(1000.0 / centile(0.99), 1);       // 1 % des images les plus lentes
            m["Bas01"] = Math.Round(1000.0 / centile(0.999), 1);     // 0,1 %
            m["TempsMoyen"] = Math.Round(total / t.Count, 2);
            double moy = total / t.Count;
            m["Ecart"] = Math.Round(Math.Sqrt(t.Sum(x => (x - moy) * (x - moy)) / t.Count), 2);   // régularité (plus bas = plus fluide)
            m["Saccades"] = t.Count(x => x > 2.5 * moy);
            if (affichees[cle].Count > 10) m["FpsAffiche"] = Math.Round(1000.0 * affichees[cle].Count / affichees[cle].Sum(), 1);
            return m;
        }

        static List<object> Lire()
        {
            var l = new List<object>();
            try
            {
                if (File.Exists(FichierMesures))
                {
                    object o = J.Lire(J.LireFichier(FichierMesures));
                    var lst = o as System.Collections.IList;
                    if (lst != null) { foreach (object x in lst) l.Add(x); }
                    else if (o != null) l.Add(o);
                }
            }
            catch { }
            // Captures d'écran sans mesure sur le PC : deux mesures d'exemple (jamais enregistrées), pour montrer les résultats.
            if (l.Count == 0 && BlocsTypes.EnCaptures)
            {
                l.Add(new Dictionary<string, object> { { "Date", "04/12 18:05" }, { "Jeu", "cs2.exe" }, { "Fps", 212.4 }, { "Bas1", 141.2 }, { "Bas01", 98.6 }, { "TempsMoyen", 4.71 }, { "Saccades", 31 } });
                l.Add(new Dictionary<string, object> { { "Date", "04/12 18:40" }, { "Jeu", "cs2.exe" }, { "Fps", 231.8 }, { "Bas1", 163.5 }, { "Bas01", 117.2 }, { "TempsMoyen", 4.31 }, { "Saccades", 18 } });
            }
            return l;
        }

        static void Montrer()
        {
            if (zone == null) return;
            zone.Children.Clear();
            var l = Lire();
            if (l.Count == 0) { zone.Children.Add(Cartes.NouvelEtat(Coul.Discret, "E7FC", "Aucune mesure pour l'instant", "Lance ton jeu, choisis-le ici, puis « Mesurer ».").Cadre); return; }
            // Dernière mesure en grandes tuiles, comparée à la première du même jeu (au-delà de 3 %, la marge normale).
            object der = l[l.Count - 1];
            string jeuDer = J.S(der, "Jeu");
            object pre = l.FirstOrDefault(x => J.S(x, "Jeu") == jeuDer);
            bool seule = ReferenceEquals(pre, der) || pre == null;
            zone.Children.Add(Etapes.Section("Dernière mesure : " + jeuDer));
            var tuiles = new List<Cartes.Chiffre>();
            foreach (var x in new[] { new[] { "Fps", "Moyenne", "FPS", "E7FC" }, new[] { "Bas1", "1 % bas", "FPS", "E9D9" }, new[] { "Bas01", "0,1 % bas", "FPS", "E9D9" }, new[] { "Saccades", "Saccades", "", "E7BA" } })
            {
                var t = Cartes.NouveauChiffre(x[1], x[3]);
                if (J.V(der, x[0]) == null) { Cartes.PoserBrut(t, "—", L.T("non mesuré"), Coul.Discret); tuiles.Add(t); continue; }
                double v = J.N(der, x[0]);
                string coul = Coul.Discret, sous = L.T("première mesure de ce jeu");
                if (!seule && J.V(pre, x[0]) != null) sous = Cartes.Ecart(v, J.N(pre, x[0]), x[0] == "Saccades", true, null, 3, out coul) + "  " + L.T("depuis la première mesure");
                Cartes.PoserBrut(t, v.ToString(x[0] == "Saccades" ? "0" : "0.#", L.Culture) + (x[2].Length > 0 ? " " + x[2] : ""), sous, coul);
                tuiles.Add(t);
            }
            zone.Children.Add(Cartes.Rangee(tuiles.ToArray()));
            var cols = new[] { new[] { "Date", "Date" }, new[] { "Jeu", "Jeu" }, new[] { "Fps", "Moyenne (FPS)" }, new[] { "Bas1", "1 % bas" }, new[] { "Bas01", "0,1 % bas" }, new[] { "TempsMoyen", "Temps par image (ms)" }, new[] { "Saccades", "Saccades" } };
            var lignes = new List<string[]>();
            var couleurs = new List<string[]>();
            for (int ri = 0; ri < l.Count; ri++)
            {
                string jeu = J.S(l[ri], "Jeu");
                object reference = l.FirstOrDefault(x => J.S(x, "Jeu") == jeu);   // première mesure du même jeu
                var ligne = new string[cols.Length];
                var cl = new string[cols.Length];
                for (int ci = 0; ci < cols.Length; ci++)
                {
                    string k = cols[ci][0];
                    string txt = J.S(l[ri], k);
                    if (txt.Length == 0) txt = "—";
                    if (ci >= 2 && !ReferenceEquals(reference, l[ri]) && reference != null)
                    {
                        double v = J.N(l[ri], k), v0 = J.N(reference, k);
                        if (v0 > 0)
                        {
                            double pc = (v - v0) / v0 * 100.0;
                            bool mieux = (k == "TempsMoyen" || k == "Saccades") ? pc < 0 : pc > 0;
                            if (Math.Abs(pc) >= 3) { cl[ci] = mieux ? Coul.Vert : Coul.Orange; txt += "  (" + (pc > 0 ? "+" : "") + Math.Round(pc) + " %)"; }
                        }
                    }
                    ligne[ci] = txt;
                }
                lignes.Add(ligne);
                couleurs.Add(cl);
            }
            var tableau = new StackPanel();
            tableau.Children.Add(Cartes.Tableau(cols.Select(x => x[1]).ToArray(), lignes, couleurs));
            tableau.Children.Add(Etapes.Note("En vert : mieux que la première mesure du même jeu, en orange : moins bien (seulement au-delà de 3 %, la marge normale). « Saccades » : images qui ont mis plus de 2,5 fois le temps moyen."));
            zone.Children.Add(Etapes.Repliable("Toutes les mesures (" + l.Count + ")", tableau, "Mesures|Fps", false));
        }
    }
}
