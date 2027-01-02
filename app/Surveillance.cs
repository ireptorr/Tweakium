// Tweakium : réglages surveillés. Une mise à jour de Windows remet parfois des valeurs comme avant ou réinstalle des
// applis supprimées. Tweakium compare ce qu'il a fait (etat.json) avec l'état réel du PC, le signale à l'Accueil, et
// le refait en un clic sans toucher aux valeurs d'origine gardées pour « Annuler ».
// Option : une tâche planifiée lance « Tweakium.exe -Verifier » à l'ouverture de session (rien ne reste en mémoire) ;
// s'il y a du nouveau, une notification de Windows le dit, et un clic ouvre Tweakium.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace Tweakium
{
    public static class Surveillance
    {
        const string NomTache = "Tweakium\\Surveillance";
        static string Fichier { get { return Path.Combine(Programme.Dossier, "surveillance.json"); } }

        // ----- Réglages défaits -----
        // appx : noms des applis installées (null = ne pas regarder les applis).
        // Un réglage n'est signalé que s'il a déjà été vu en place depuis qu'il est appliqué (« VusEnPlace ») :
        // une appli que Windows refuse de retirer, ou une valeur que Windows n'a jamais acceptée, n'est pas « défaite ».
        // Deux réglages appliqués qui veulent des valeurs différentes au même endroit ne sont pas signalés non plus.
        // Ce que tu as changé toi-même dans Tweakium n'est jamais « défait par Windows » :
        // - un lot éclaté en plusieurs lignes (ex. « Couper les effets visuels de Windows ») n'est pas surveillé : ce sont ses lignes
        //   qui le sont, une par une, et « Le remettre » sur lui referait tout le lot par-dessus tes choix ligne par ligne ;
        // - une valeur remise par une autre ligne que tu as éteinte est notée « Laisses » dans etat.json (Set-ValeursLaissees du moteur).
        // Une valeur que Tweakium n'a pas écrite n'est pas « défaite » non plus : quand une mise à jour de Tweakium ajoute des valeurs
        // à une ligne déjà allumée, seules celles sauvées dans etat.json au moment où tu l'as allumée sont surveillées.
        public static List<Reglage> Ecarts(IEnumerable<string> ids, HashSet<string> appx)
        {
            var liste = Surveillables(ids);
            string json = File.Exists(Etat.Fichier) ? J.LireFichier(Etat.Fichier) : null;
            var laisses = LireLaisses(json);
            var ecrites = LireEcrites(json);
            var voulues = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var t in liste)
            {
                foreach (var o in t.Registre) Noter(voulues, o.Chemin + "|" + o.Nom, (o.Type ?? "") + ":" + Convert.ToString(o.Valeur, System.Globalization.CultureInfo.InvariantCulture));
                foreach (var sv in t.Services) Noter(voulues, "service|" + sv.Nom, sv.Start.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            var prefs = LirePrefs();
            var vus = new HashSet<string>(J.L(prefs, "VusEnPlace"), StringComparer.OrdinalIgnoreCase);
            int avant = vus.Count;
            int retires = vus.RemoveWhere(x => !liste.Any(t => string.Equals(t.Id, x, StringComparison.OrdinalIgnoreCase)));   // annulés depuis
            var l = new List<Reglage>();
            var ctx = new Detection.Contexte { Appx = appx, Attendre = true };
            foreach (var t in liste)
            {
                if (!string.IsNullOrEmpty(t.Appx) && appx == null) continue;   // applis pas encore lues
                bool d;
                HashSet<string> miens, faites;
                if (!laisses.TryGetValue(t.Id, out miens)) miens = null;
                if (!ecrites.TryGetValue(t.Id, out faites)) faites = null;
                try { d = Defait(t, appx, voulues, ctx, miens, faites); } catch { continue; }
                if (!d) vus.Add(t.Id);
                else if (vus.Contains(t.Id)) l.Add(t);
            }
            if (vus.Count != avant || retires > 0) { prefs["VusEnPlace"] = vus.ToArray(); EcrirePrefs(prefs); }
            return l;
        }

        // Réglages appliqués qu'on surveille : ceux du catalogue, sauf les lots éclatés (leurs lignes sont surveillées une par une).
        static List<Reglage> Surveillables(IEnumerable<string> ids)
        {
            var liste = new List<Reglage>();
            foreach (string id in ids) { Reglage t; if (Cat.ParId.TryGetValue(id, out t) && !t.Eclate) liste.Add(t); }
            return liste;
        }

        // etat.json : pour chaque réglage, les valeurs (« chemin|nom » en minuscules) que tu as changées toi-même par une autre ligne.
        static Dictionary<string, HashSet<string>> LireLaisses(string json)
        {
            var r = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(json)) return r;
            try
            {
                var d = J.D(J.Lire(json));
                if (d == null) return r;
                foreach (var e in d)
                {
                    var l = J.L(e.Value, "Laisses");
                    if (l.Count > 0) r[e.Key] = new HashSet<string>(l.Select(x => x.ToLowerInvariant()), StringComparer.Ordinal);
                }
            }
            catch (Exception x) { Programme.Trace("etat.json (Laisses) : " + x.Message); }
            return r;
        }

        // etat.json : pour chaque réglage, les valeurs (« chemin|nom » en minuscules) sauvées avant que Tweakium ne les écrive.
        // Un réglage sans cette liste (ancien etat.json, ou rien à sauver) n'apparaît pas : toutes ses valeurs restent surveillées.
        static Dictionary<string, HashSet<string>> LireEcrites(string json)
        {
            var r = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(json)) return r;
            try
            {
                var d = J.D(J.Lire(json));
                if (d == null) return r;
                foreach (var e in d)
                {
                    var l = new HashSet<string>(StringComparer.Ordinal);
                    var reg = J.V(e.Value, "Registre") as IList;
                    if (reg != null)
                        foreach (object s in reg)
                        {
                            string chemin = J.S(s, "Chemin"), nom = J.S(s, "Nom");
                            if (!string.IsNullOrEmpty(chemin) && nom != null) l.Add(Cle(chemin, nom));
                        }
                    if (l.Count > 0) r[e.Key] = l;
                }
            }
            catch (Exception x) { Programme.Trace("etat.json (Registre) : " + x.Message); }
            return r;
        }

        static string Cle(string chemin, string nom) { return (chemin + "|" + nom).ToLowerInvariant(); }

        static void Noter(Dictionary<string, HashSet<string>> d, string cle, string valeur)
        {
            HashSet<string> v;
            if (!d.TryGetValue(cle, out v)) { v = new HashSet<string>(StringComparer.OrdinalIgnoreCase); d[cle] = v; }
            v.Add(valeur);
        }

        static bool Defait(Reglage t, HashSet<string> appx, Dictionary<string, HashSet<string>> voulues, Detection.Contexte ctx, HashSet<string> laisses, HashSet<string> ecrites = null)
        {
            if (!string.IsNullOrEmpty(t.Appx))
                return appx != null && (t.Appx.Split(',').Select(m => m.Trim()).Where(m => m.Length > 0).Any(m => appx.Any(a => Comme(a, m))) || Statuts.ProgrammePresent(t, ctx));
            if (t.Irreversible) return false;
            // Réglage fait par une commande (plan d'alimentation, veille prolongée, tâches…) : sa lecture de l'état réel.
            if (t.Registre.Count == 0 && t.Services.Count == 0) return t.Verifier != null && t.Verifier.Count > 0 && Detection.Evaluer(t, ctx) == false;
            HashSet<string> v;
            foreach (var o in t.Registre)
            {
                if (voulues.TryGetValue(o.Chemin + "|" + o.Nom, out v) && v.Count > 1) continue;
                if (laisses != null && laisses.Contains(Cle(o.Chemin, o.Nom))) continue;
                if (ecrites != null && !ecrites.Contains(Cle(o.Chemin, o.Nom))) continue;   // ajoutée à la ligne après que tu l'as allumée
                bool ok = string.Equals(o.Type, "Supprimer", StringComparison.OrdinalIgnoreCase) ? Reg.Absente(o.Chemin, o.Nom) : Reg.Teste(o.Chemin, o.Nom, o.Valeur);
                if (!ok) return true;
            }
            foreach (var s in t.Services)
            {
                if (voulues.TryGetValue("service|" + s.Nom, out v) && v.Count > 1) continue;
                string cle = @"HKLM:\SYSTEM\CurrentControlSet\Services\" + s.Nom;
                if (laisses != null && laisses.Contains(Cle(cle, "Start"))) continue;
                if (ecrites != null && !ecrites.Contains(Cle(cle, "Start"))) continue;
                if (!Reg.Existe(cle)) continue;
                if (!Reg.Teste(cle, "Start", s.Start.ToString(System.Globalization.CultureInfo.InvariantCulture))) return true;
            }
            return false;
        }

        static bool Comme(string texte, string motif)
        {
            return Regex.IsMatch(texte, "^" + Regex.Escape(motif).Replace("\\*", ".*").Replace("\\?", ".") + "$", RegexOptions.IgnoreCase);
        }

        // Réglages défaits pas encore signalés ni ignorés (notification toutes les 3 heures, Notifications.cs) : ils sont notés
        // comme signalés, dans la même liste que la vérification à l'ouverture de session (« -Verifier »).
        public static List<Reglage> ASignaler(IEnumerable<string> ids)
        {
            var ecarts = Ecarts(ids, AppxDuRegistre());
            var d = LirePrefs();
            var deja = new HashSet<string>(J.L(d, "Signales"), StringComparer.OrdinalIgnoreCase);
            var ignores = new HashSet<string>(J.L(d, "Ignores"), StringComparer.OrdinalIgnoreCase);
            var nouveaux = ecarts.Where(t => !deja.Contains(t.Id) && !ignores.Contains(t.Id)).ToList();
            d["Signales"] = ecarts.Select(t => t.Id).ToArray();
            EcrirePrefs(d);
            return nouveaux;
        }

        // Vus dans le bandeau de l'Accueil, fenêtre devant toi : pas de notification pour eux ensuite.
        static void MarquerVus(List<Reglage> l)
        {
            if (l == null || l.Count == 0) return;
            var d = LirePrefs();
            var deja = J.L(d, "Signales");
            var tous = deja.Concat(l.Select(t => t.Id)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            if (tous.Length == deja.Count) return;
            d["Signales"] = tous;
            EcrirePrefs(d);
        }

        // Applis installées pour la session ouverte, lues dans le registre (rapide, sans PowerShell) : nom du paquet sans version.
        public static HashSet<string> AppxDuRegistre()
        {
            var r = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string k in Reg.SousCles(@"HKCU:\Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages") ?? new string[0])
            {
                int i = k.IndexOf('_');
                r.Add(i > 0 ? k.Substring(0, i) : k);
            }
            return r;
        }

        // Auto-test : lot éclaté hors surveillance, valeurs laissées lues dans etat.json et jamais signalées.
        public static IEnumerable<KeyValuePair<bool, string>> Verifications()
        {
            Reglage lot;
            bool masque = Cat.ParId.TryGetValue("WU_WPFTweaksDisplay", out lot) && lot.Masque && lot.Eclate;
            var visible = Cat.Reglages.FirstOrDefault(x => !x.Masque && !x.Eclate && string.IsNullOrEmpty(x.Appx));
            var s = Surveillables(new[] { "WU_WPFTweaksDisplay", visible == null ? "" : visible.Id });
            yield return new KeyValuePair<bool, string>(masque && visible != null && s.Count == 1 && s[0] == visible,
                "Surveillance : ancien lot « effets visuels » (éclaté) jamais signalé, ses lignes et les autres surveillées");
            var l = LireLaisses("{\"A\":{\"Date\":\"2026-12-06T01:00:00\",\"Registre\":[],\"Laisses\":[\"HKCU:\\\\Control Panel\\\\Desktop|DragFullWindows\"]},\"B\":{\"Date\":\"2026-12-06T01:00:00\"}}");
            yield return new KeyValuePair<bool, string>(l.ContainsKey("A") && l["A"].Contains(Cle(@"HKCU:\Control Panel\Desktop", "DragFullWindows")) && !l.ContainsKey("B"),
                "Surveillance : valeurs laissées lues dans etat.json");
            // Valeur absente (clé d'essai qui n'existe pas) : défaite, sauf si elle a été laissée par une autre ligne.
            var essai = new Reglage { Id = "ESSAI_Surveillance", Nom = "essai" };
            essai.Registre.Add(new OpRegistre { Chemin = @"HKCU:\Software\Tweakium-essai-" + Guid.NewGuid().ToString("N"), Nom = "Valeur", Type = "DWord", Valeur = 1 });
            var voulues = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
            var ctx = new Detection.Contexte();
            bool sans = Defait(essai, null, voulues, ctx, null);
            bool avec = Defait(essai, null, voulues, ctx, new HashSet<string>(new[] { Cle(essai.Registre[0].Chemin, "Valeur") }, StringComparer.Ordinal));
            yield return new KeyValuePair<bool, string>(sans && !avec, "Surveillance : une valeur changée par toi dans Tweakium n'est pas « défaite par Windows » (sans : " + sans + ", laissée : " + avec + ")");
            // Valeur ajoutée à la ligne après qu'elle a été allumée (absente des sauvegardes d'etat.json) : pas « défaite ».
            var e = LireEcrites("{\"A\":{\"Date\":\"2026-12-19T10:00:00\",\"Registre\":[{\"Chemin\":\"HKCU:\\\\Software\\\\X\",\"Nom\":\"Y\",\"Existait\":false}]},\"B\":{\"Date\":\"2026-12-19T10:00:00\",\"Registre\":[]}}");
            bool lue = e.ContainsKey("A") && e["A"].Contains(Cle(@"HKCU:\Software\X", "Y")) && !e.ContainsKey("B");
            bool ajoutee = Defait(essai, null, voulues, ctx, null, new HashSet<string>(new[] { Cle(@"HKCU:\Software\Autre", "Valeur") }, StringComparer.Ordinal));
            bool sauvee = Defait(essai, null, voulues, ctx, null, new HashSet<string>(new[] { Cle(essai.Registre[0].Chemin, "Valeur") }, StringComparer.Ordinal));
            yield return new KeyValuePair<bool, string>(lue && !ajoutee && sauvee, "Surveillance : une valeur ajoutée à une ligne déjà allumée n'est pas « défaite » (lue : " + lue + ", ajoutée : " + ajoutee + ", sauvée : " + sauvee + ")");
        }

        // ----- Préférences -----
        static Dictionary<string, object> LirePrefs()
        {
            try { if (File.Exists(Fichier)) { var d = J.D(J.Lire(J.LireFichier(Fichier))); if (d != null) return d; } } catch { }
            return new Dictionary<string, object>();
        }
        static void EcrirePrefs(Dictionary<string, object> d)
        {
            try { Directory.CreateDirectory(Programme.Dossier); File.WriteAllText(Fichier, J.Ecrire(d), new UTF8Encoding(true)); } catch { }
        }
        public static bool Active { get { return J.B(LirePrefs(), "Active"); } }

        // ----- Tâche planifiée -----
        static int Schtasks(string arguments)
        {
            try
            {
                var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "schtasks.exe"), arguments);
                psi.UseShellExecute = false; psi.CreateNoWindow = true; psi.WindowStyle = ProcessWindowStyle.Hidden;
                psi.RedirectStandardOutput = true; psi.RedirectStandardError = true;
                using (var p = Process.Start(psi)) { p.StandardOutput.ReadToEnd(); p.StandardError.ReadToEnd(); p.WaitForExit(20000); return p.ExitCode; }
            }
            catch (Exception e) { Programme.Trace("schtasks : " + e.Message); return -1; }
        }

        public static bool Activer(bool oui)
        {
            var d = LirePrefs();
            if (Programme.Simulation) { Journal.Ecrire("(simulation) tâche planifiée « " + NomTache + " » non " + (oui ? "créée" : "supprimée") + ".", "Attention"); return true; }
            bool ok;
            if (oui)
            {
                string utilisateur = Environment.UserDomainName + "\\" + Environment.UserName;
                // À l'ouverture de ta session, 2 minutes après (le temps que Windows démarre), avec les droits administrateur, sans fenêtre.
                ok = Schtasks("/Create /F /TN \"" + NomTache + "\" /SC ONLOGON /DELAY 0002:00 /RL HIGHEST /IT /RU \"" + utilisateur + "\" /TR \"\\\"" + Programme.Exe + "\\\" -Verifier\"") == 0;
                if (ok) d["Exe"] = Programme.Exe;
            }
            else ok = Schtasks("/Delete /F /TN \"" + NomTache + "\"") == 0 || Schtasks("/Query /TN \"" + NomTache + "\"") != 0;
            if (ok) { d["Active"] = oui; EcrirePrefs(d); }
            Journal.Ecrire(ok ? (oui ? "Surveillance activée : à chaque ouverture de session, Tweakium vérifie que Windows n'a pas défait tes réglages, sans rien laisser tourner." : "Surveillance désactivée (tâche planifiée supprimée).") : "La tâche planifiée n'a pas pu être " + (oui ? "créée." : "supprimée."), ok ? "OK" : "Erreur");
            return ok;
        }

        // Au lancement : si Tweakium.exe a changé de place, la tâche est refaite avec le nouveau chemin.
        public static void VerifierChemin()
        {
            var d = LirePrefs();
            if (!J.B(d, "Active") || Programme.Simulation) return;
            if (string.Equals(J.S(d, "Exe"), Programme.Exe, StringComparison.OrdinalIgnoreCase)) return;
            U.Fond(delegate { Activer(true); }, null);
        }

        // ----- Mode « -Verifier » : sans fenêtre, à l'ouverture de session -----
        public static int Verifier()
        {
            try
            {
                string cache = Path.Combine(Programme.Dossier, "cache");
                var fichier = Directory.Exists(cache) ? new DirectoryInfo(cache).GetFiles("catalogue-*.json").OrderByDescending(f => f.LastWriteTime).FirstOrDefault() : null;
                if (fichier == null) return 0;
                if (!Cat.Charger(J.LireFichier(fichier.FullName))) return 0;
                Etat.LireFichier();
                var ecarts = Ecarts(Etat.Ids, AppxDuRegistre());
                var d = LirePrefs();
                var deja = new HashSet<string>(J.L(d, "Signales"), StringComparer.OrdinalIgnoreCase);
                var ignores = new HashSet<string>(J.L(d, "Ignores"), StringComparer.OrdinalIgnoreCase);
                var nouveaux = ecarts.Where(t => !deja.Contains(t.Id) && !ignores.Contains(t.Id)).ToList();
                d["Signales"] = ecarts.Select(t => t.Id).ToArray();
                d["DerniereVerification"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                EcrirePrefs(d);
                if (nouveaux.Count == 0) return 0;
                Notifier(nouveaux);
            }
            catch (Exception e) { try { File.AppendAllText(Path.Combine(Programme.Dossier, "surveillance-erreur.txt"), DateTime.Now + " " + e + Environment.NewLine); } catch { } }
            return 0;
        }

        static void Notifier(List<Reglage> nouveaux)
        {
            var icone = new System.Windows.Forms.NotifyIcon();
            try { icone.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Programme.Exe); } catch { icone.Icon = System.Drawing.SystemIcons.Information; }
            icone.Text = "Tweakium";
            icone.Visible = true;
            int n = nouveaux.Count;
            string titre = L.T(n > 1 ? "Windows a défait " + n + " de tes réglages" : "Windows a défait un de tes réglages");
            string texte = string.Join(", ", nouveaux.Take(3).Select(t => t.Nom).ToArray()) + (n > 3 ? "…" : "") + "\n" + L.T("Clique ici pour les remettre en un clic.");
            System.Windows.Forms.Timer fin = new System.Windows.Forms.Timer();
            Action ouvrir = delegate
            {
                try { Process.Start(Programme.Exe); } catch { }
                icone.Visible = false;
                System.Windows.Forms.Application.Exit();
            };
            icone.BalloonTipClicked += delegate { ouvrir(); };
            icone.Click += delegate { ouvrir(); };
            fin.Interval = 60000;
            fin.Tick += delegate { fin.Stop(); icone.Visible = false; System.Windows.Forms.Application.Exit(); };
            icone.ShowBalloonTip(20000, titre, texte, System.Windows.Forms.ToolTipIcon.Info);
            fin.Start();
            System.Windows.Forms.Application.Run();
            icone.Dispose();
        }

        // ----- Bandeau de l'Accueil -----
        static Border bandeau;
        static StackPanel contenu;
        static List<Reglage> derniers = new List<Reglage>();
        static bool calcul;

        static bool abonne;
        public static UIElement Bandeau()
        {
            bandeau = U.Carte(new Thickness(0, 8, 0, 0), new Thickness(16, 8, 8, 8));
            bandeau.Visibility = Visibility.Collapsed;
            contenu = new StackPanel();
            bandeau.Child = contenu;
            if (!abonne) { Statuts.Changes += Recalculer; abonne = true; }
            // Page construite après le premier calcul des états : on n'attend pas le prochain.
            if (Statuts.ParId.Count > 0) U.Plus_tard(Recalculer);
            VerifierChemin();
            return bandeau;
        }

        static void Recalculer()
        {
            if (calcul || bandeau == null || Cat.Reglages.Count == 0) return;
            var ids = Etat.Ids.ToList();
            calcul = true;
            List<Reglage> res = null;
            // Mêmes applis que la vérification sans fenêtre (celles de ta session), pour que les deux disent la même chose.
            U.Fond(delegate { res = Ecarts(ids, AppxDuRegistre()); }, delegate
            {
                calcul = false;
                derniers = res ?? new List<Reglage>();
                Montrer();
                if (Notifications.FenetreDevant) { var vus = derniers; U.Fond(delegate { MarquerVus(vus); }, null); }
            });
        }

        // Réglages « défaits » montrés en exemple pendant les captures (rien n'est lu ni réécrit).
        static List<Reglage> exemple;
        public static void Exemple(string[] ids)
        {
            exemple = ids == null || ids.Length == 0 ? null : Cat.Reglages.Where(t => ids.Contains(t.Id)).ToList();
            if (bandeau != null) Montrer();
        }

        // Une seule ligne, comme « réglages faits » juste au-dessus : l'icône, le titre, les actions à droite.
        // L'explication est dans l'infobulle du titre et en tête de la liste dépliée.
        static void Montrer()
        {
            contenu.Children.Clear();
            bandeau.Background = Coul.P(Coul.Carte);
            var d = LirePrefs();
            var ignores = new HashSet<string>(J.L(d, "Ignores"), StringComparer.OrdinalIgnoreCase);
            var aMontrer = (exemple ?? derniers).Where(t => !ignores.Contains(t.Id)).ToList();
            bool actif = J.B(d, "Active");
            if (aMontrer.Count > 0)
            {
                // Orange = état à surveiller : teinte légère et bord orange discret, pas un cadre qui crie.
                bandeau.Background = Coul.PA(Coul.Orange, 0x14);
                bandeau.BorderBrush = Coul.PA(Coul.Orange, 0x66);
                bandeau.BorderThickness = new Thickness(1);
                const string explication = ("Ça arrive surtout après une mise à jour de Windows (valeur remise comme avant, appli réinstallée). Tweakium peut les refaire exactement comme avant ; « Annuler » remettra toujours les valeurs d'origine.");
                var g = U.Grille("Auto", "*", "Auto");
                g.MinHeight = 38;
                var gl = U.Glyphe("E7BA", 16, Coul.Orange);
                gl.Margin = new Thickness(0, 0, 12, 0);
                gl.VerticalAlignment = VerticalAlignment.Center;
                var titre = U.Gras(aMontrer.Count > 1 ? "Windows a défait " + aMontrer.Count + " de tes réglages" : "Windows a défait un de tes réglages", Coul.Texte, Police.Nom);
                titre.VerticalAlignment = VerticalAlignment.Center;
                titre.TextTrimming = TextTrimming.CharacterEllipsis;
                titre.ToolTip = L.T(explication);
                var liste = new StackPanel();
                liste.Margin = new Thickness(28, 8, 6, 6);
                liste.Visibility = Visibility.Collapsed;
                liste.Children.Add(U.Texte(explication, Coul.Sous, Police.Petit, new Thickness(0, 0, 0, 6)));
                foreach (var t in aMontrer.Take(40)) liste.Children.Add(U.Texte("•  " + t.Nom + (string.IsNullOrEmpty(t.Appx) ? "" : " (appli revenue)"), Coul.Sous, Police.Petit, new Thickness(0, 1, 0, 1)));
                if (!actif)
                {
                    var prevenir = U.Bouton("Me prévenir la prochaine fois", delegate { if (Activer(true)) Montrer(); }, "BoutonLien", "EA8F");
                    prevenir.HorizontalAlignment = HorizontalAlignment.Left;
                    prevenir.Margin = new Thickness(-8, 6, 0, 0);
                    prevenir.ToolTip = L.T("À chaque ouverture de session, Tweakium vérifie (en une seconde, sans rester en mémoire) et une notification te prévient.");
                    liste.Children.Add(prevenir);
                }
                Button voir = null;
                voir = U.Bouton("Voir lesquels", delegate { bool v = liste.Visibility != Visibility.Visible; liste.Visibility = v ? Visibility.Visible : Visibility.Collapsed; voir.Content = L.T(v ? "Cacher la liste" : "Voir lesquels"); }, "BoutonLien", null);
                voir.FontWeight = FontWeights.SemiBold;
                voir.Foreground = Coul.P(Coul.Texte);
                var remettre = U.Bouton(aMontrer.Count > 1 ? "Les remettre" : "Le remettre", delegate { Reappliquer(aMontrer); }, null, "E72C");
                var ignorer = U.BoutonIcone("E711", "Ignorer", delegate
                {
                    var p = LirePrefs();
                    p["Ignores"] = J.L(p, "Ignores").Concat(aMontrer.Select(t => t.Id)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
                    EcrirePrefs(p);
                    Montrer();
                });
                ignorer.ToolTip = L.T("Ne plus signaler ces réglages-là (tu les as peut-être changés toi-même).");
                var boutons = U.Pile(Orientation.Horizontal);
                boutons.VerticalAlignment = VerticalAlignment.Center;
                boutons.Margin = new Thickness(12, 0, 0, 0);
                voir.Margin = new Thickness(0, 0, 4, 0);
                remettre.Margin = new Thickness(0, 0, 4, 0);
                boutons.Children.Add(voir); boutons.Children.Add(remettre); boutons.Children.Add(ignorer);
                U.Cellule(g, gl, 0); U.Cellule(g, titre, 1); U.Cellule(g, boutons, 2);
                contenu.Children.Add(g);
                contenu.Children.Add(liste);
                bandeau.Visibility = Visibility.Visible;
                return;
            }
            // Rien de défait : proposer la surveillance une fois que Tweakium a fait quelque chose, sauf si on a dit non.
            if (!actif && Etat.Ids.Count > 0 && !J.B(d, "Refuse"))
            {
                bandeau.BorderBrush = Coul.P(Coul.Bord);
                bandeau.BorderThickness = new Thickness(1);
                var g = U.Grille("Auto", "*", "Auto");
                g.MinHeight = 38;
                var gl = U.Glyphe("EA8F", 16, Coul.Discret);
                gl.Margin = new Thickness(0, 0, 12, 0);
                gl.VerticalAlignment = VerticalAlignment.Center;
                var question = U.Gras("Être prévenu si une mise à jour de Windows défait tes réglages ?", Coul.Texte, Police.Nom);
                question.VerticalAlignment = VerticalAlignment.Center;
                question.TextWrapping = TextWrapping.Wrap;
                question.ToolTip = L.T("À chaque ouverture de session, Tweakium vérifie en une seconde, puis se ferme. S'il y a du nouveau, une notification te le dit.");
                var boutons = U.Pile(Orientation.Horizontal);
                boutons.VerticalAlignment = VerticalAlignment.Center;
                boutons.Margin = new Thickness(12, 0, 0, 0);
                var oui = U.Bouton("Oui, me prévenir", delegate { if (Activer(true)) Montrer(); }, null, "E73E");
                var non = U.Bouton("Non merci", delegate { var p = LirePrefs(); p["Refuse"] = true; EcrirePrefs(p); Montrer(); }, "BoutonLien", null);
                oui.Margin = new Thickness(0, 0, 4, 0);
                boutons.Children.Add(oui); boutons.Children.Add(non);
                U.Cellule(g, gl, 0); U.Cellule(g, question, 1); U.Cellule(g, boutons, 2);
                contenu.Children.Add(g);
                bandeau.Visibility = Visibility.Visible;
                return;
            }
            bandeau.Visibility = Visibility.Collapsed;
        }

        static void Reappliquer(List<Reglage> liste)
        {
            int applis = liste.Count(t => !string.IsNullOrEmpty(t.Appx));
            string msg = "Refaire " + U.Pluriel(liste.Count, "réglage", "réglages") + " exactement comme Tweakium les avait faits ?" +
                         (applis > 0 ? "\n\n" + U.Pluriel(applis, "appli revenue sera supprimée", "applis revenues seront supprimées") + " à nouveau." : "") +
                         "\n\nLes valeurs d'origine gardées pour « Annuler » ne changent pas.";
            if (!U.Oui(msg)) return;
            Moteur.Appeler("Invoke-MoteurReappliquer", Moteur.P("Ids", liste.Select(t => t.Id).ToArray()), delegate
            {
                Statuts.LireAppx();
                Statuts.Rafraichir();
            }, true);
        }
    }
}
