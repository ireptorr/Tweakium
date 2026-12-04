// Tweakium : auto-test (lancer avec -Simulation -Test "fichier.txt"). Ne modifie rien sur le PC.
// Vérifie l'exécution sans fenêtre (couleurs, questions, erreurs, programmes externes, passage par le moteur),
// les liens des ISO sur massgrave.dev et le lien Microsoft (Fido, sans télécharger), écrit le résultat puis ferme Tweakium.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace Tweakium
{
    public static class AutoTest
    {
        public static string Fichier;   // non nul = mode test
        static readonly List<string> rapport = new List<string>();
        static int echecs;

        static void L(string s) { lock (rapport) rapport.Add(DateTime.Now.ToString("HH:mm:ss") + "  " + s); }
        static void Verifier(bool ok, string quoi) { if (!ok) Interlocked.Increment(ref echecs); L((ok ? "OK      " : "ÉCHEC   ") + quoi); }

        const string CodeTest =
@"Write-Host 'vert' -ForegroundColor Green
Write-Host 'jaune' -ForegroundColor Yellow
Write-Host 'accents : éèàçù « » ✓'
'tube-1', 'tube-2' | Write-Host -ForegroundColor Cyan
cmd /c echo sortie-de-cmd
Write-Error 'erreur-de-test'
$r = Read-Host 'Choisis 1 ou 2'
Write-Host ('reponse=' + $r)
cmd /c pause
Pause
Clear-Host
Write-Progress -Activity 'Auto-test' -Status 'etape-test' -PercentComplete 42 -CurrentOperation '1048576/2097152'
Write-Output 'objet-de-sortie'
exit 3
";

        // Sections repliables : l'état se retient et se relit (fenetre.txt), puis on remet celui d'avant.
        static void TesterRepli()
        {
            var avant = Repli.Copie();
            try
            {
                string a = Repli.Cle("Nvidia avancé", "Synchro et fréquence"), b = Repli.Cle("Jeu et performances", "Jeu; souris");
                string c = Repli.Cle("Interface", "Apparence");
                Repli.ParDefaut();
                Repli.Mettre(a, true); Repli.Mettre(b, true); Repli.Mettre(c, false);
                string texte = Repli.Texte();
                Repli.ParDefaut();
                Repli.Lire(texte);
                Verifier(Repli.Est(a) && Repli.Est(b) && !Repli.Est(Repli.Cle("Nvidia", "Écrans")), "Sections repliables : état retenu puis relu (" + texte + ")");
                Repli.Mettre(a, false);
                Verifier(!Repli.Est(a) && Repli.Est(b), "Sections repliables : une section se déplie seule");
                // Grandes pages : catégories fermées d'office ; celle qu'on a ouverte le reste d'un lancement à l'autre.
                Verifier(Repli.Est(Repli.Cle(PageExplorateur.Nom, "Menu clic droit"), true) && !Repli.Est(c, true), "Catégories fermées d'office, celle ouverte exprès retenue");
            }
            catch (Exception x) { Verifier(false, "Sections repliables : " + x.Message); }
            finally { Repli.Remettre(avant); }
        }

        // Page Carte réseau : cartes trouvées, réglages du pilote lus, chaque ligne lue. En simulation, chaque ligne
        // possible est aussi « écrite » dans les deux sens (rien n'est écrit pour de vrai, la carte n'est pas relancée).
        static void TesterReseau()
        {
            try
            {
                Reglage ult;
                Verifier(!Cat.ParId.TryGetValue("ULT_CartesReseau", out ult) || ult.Masque,
                    "Carte réseau : « Couper les économies d'énergie de la carte réseau » (Ultimate) repris par la page, masqué ailleurs (une seule ligne)");
                var cartes = Reseau.Lister();
                if (cartes.Count == 0) { L("INFO    Carte réseau : aucune carte Ethernet ou Wi-Fi branchée"); return; }
                foreach (var c in cartes)
                {
                    var ps = Reseau.Params(c);
                    Dictionary<string, string[]> liaisons = null;
                    try { liaisons = Reseau.LireLiaisons(c); } catch (Exception x) { L("INFO    Carte réseau : composants illisibles (" + x.Message + ")"); }
                    var morceaux = new List<string>();
                    int possibles = 0;
                    foreach (var l in Reseau.Lignes)
                    {
                        var e = Reseau.Lire(l, c, ps, liaisons);
                        if (!e.Possible) { morceaux.Add(l.Nom + " = pas disponible"); continue; }
                        possibles++;
                        morceaux.Add(l.Nom + " = " + (e.Actif ? "activé" : "désactivé"));
                        if (Programme.Simulation) { Reseau.Ecrire(l, c, ps, !e.Actif); Reseau.Ecrire(l, c, ps, e.Actif); }
                    }
                    Verifier(ps.Count > 0 && possibles > 0, "Carte réseau « " + c.Nom + " » (" + c.Modele + ", " + c.TexteVitesse + ", pilote " + c.Pilote + ") : "
                        + ps.Count + " réglages du pilote, " + possibles + " lignes possibles, composants " + (liaisons == null ? "non lus" : liaisons.Count + " lus"));
                    L("INFO    Carte réseau « " + c.Nom + " » : " + string.Join(" ; ", morceaux.ToArray()));
                }
            }
            catch (Exception x) { Verifier(false, "Carte réseau : " + x.Message); }
        }

        // Pages Nvidia : lien avec le pilote, profils, écrans, listes de réglages. Lecture seulement, sauf en simulation
        // où un profil de test est créé, réglé, exporté puis supprimé dans la mémoire du pilote (rien n'est enregistré).
        static void TesterNvidia()
        {
            var debut = DateTime.Now;
            if (!Nv.Demarrer()) { L("INFO    Nvidia : pas de pilote Nvidia (" + Nv.Raison + ")"); return; }
            L("OK      Nvidia : " + Nv.NomCarte + ", pilote " + Nv.VersionPilote + " (" + Nv.Branche + "), " + Nv.CheminDll);
            try
            {
                var profils = Nv.Profils();
                Verifier(profils.Count > 100, "Nvidia : " + profils.Count + " profils lus, global « " + Nv.NomProfilGlobal() + " »");
                int tech = profils.Count(p => PageNvidia.Technique(p.Nom));
                Verifier(PageNvidia.Technique("0x0C41:0x0097") && !PageNvidia.Technique("007 Legends") && !PageNvidia.Technique("[Remix] Painkiller"),
                    "Nvidia : " + tech + " profils techniques (« 0x… ») reconnus, cachés dans « Un jeu précis… »");
                var dj = DateTime.Now;
                var jeux = JeuxInstalles.Calculer();
                L("INFO    Nvidia : " + jeux.Count + " jeux installés reconnus en " + (int)(DateTime.Now - dj).TotalMilliseconds + " ms (" + JeuxInstalles.NbDossiers + " dossiers, " + JeuxInstalles.NbExe + " .exe) : "
                    + string.Join(", ", jeux.Select(kv => kv.Key.Trim() + " [" + string.Join(", ", kv.Value.Take(2).ToArray()) + "]").Take(15).ToArray()));
                var g = Nv.Reglages(null);
                L("INFO    Nvidia : " + g.Count + " réglages posés dans le profil global, dont " + g.Count(v => v.ModifieParToi) + " par toi");
                int poses = 0, defaut = 0;
                var inconnues = new List<string>();
                foreach (var l in NvPanneau.Lignes)
                {
                    foreach (uint id in l.Ids) { if (Nv.Lire(null, id) == null) defaut++; else poses++; }
                    var et = NvPanneau.Lire(l, null);
                    if (et.Option < 0) inconnues.Add(l.Nom + " = " + string.Join("/", et.Valeurs.Select(x => "0x" + x.ToString("X")).ToArray()));
                }
                L("OK      Nvidia : " + NvPanneau.Lignes.Count + " lignes du panneau lues (" + poses + " valeurs posées dans le profil global, " + defaut + " par défaut du pilote)");
                if (inconnues.Count > 0) L("INFO    Nvidia : valeur sans nom dans la liste : " + string.Join(" ; ", inconnues.ToArray()));
            }
            catch (Exception x) { Verifier(false, "Nvidia, profils : " + x.Message); }
            try
            {
                // Pilote à jour ? (même question que l'en-tête de la page Nvidia)
                Verifier(PiloteNvidia.Comparer("621.47", "625.10") < 0 && PiloteNvidia.Comparer("625.10", "625.10") == 0 && PiloteNvidia.Comparer("626.02", "625.10") > 0, "Nvidia : comparaison des versions du pilote");
                string dev = PiloteNvidia.Dev(), err;
                var res = dev == null ? null : PiloteNvidia.Demander(dev, PiloteNvidia.Studio, null, out err);
                if (res == null) L("INFO    Nvidia : dernier pilote pas trouvé (carte " + (dev ?? "?") + ")");
                else L("INFO    Nvidia : installé " + Nv.VersionPilote + ", dernier " + res[0] + " (" + res[1] + ") : " + (PiloteNvidia.Comparer(Nv.VersionPilote, res[0]) >= 0 ? "à jour" : "pas à jour"));
            }
            catch (Exception x) { Verifier(false, "Nvidia, dernier pilote : " + x.Message); }
            try
            {
                NvCatalogue.Charger();
                var t = NvCatalogue.Tout;
                Verifier(t.Count > 300 && t.Values.Count(m => m.Csn) >= 100 && t.Values.Count(m => m.Sdk) >= 100,
                    "Nvidia : " + t.Count + " réglages connus (" + t.Values.Count(m => m.Csn) + " Profile Inspector, " + t.Values.Count(m => m.Sdk) + " SDK, " + t.Values.Count(m => m.Pilote) + " pilote, " + t.Values.Count(m => m.Nom != m.Anglais) + " en français)");
            }
            catch (Exception x) { Verifier(false, "Nvidia, listes de réglages : " + x.Message); }
            try
            {
                var ecrans = Ecrans.Lister();
                Verifier(ecrans.Count > 0, "Nvidia : " + ecrans.Count + " écran(s) : " + string.Join(" ; ", ecrans.Select(e => e.Nom + " " + e.Largeur + "×" + e.Hauteur + " " + e.Frequence + " Hz").ToArray()));
                foreach (var e in ecrans)
                {
                    uint id = Nv.IdEcran(e.NomGdi);
                    if (id == 0) { L("INFO    Nvidia : " + e.Nom + " n'est pas sur la carte Nvidia"); continue; }
                    var c = Nv.LireCouleur(id);
                    var vrr = Nv.Vrr(id);
                    var vib = Nv.LireVibrance(e.NomGdi);
                    var te = Nv.LireTeinte(e.NomGdi);
                    var perso = Nv.ResolutionsPerso(id);
                    L("OK      Nvidia, " + e.Nom + " : modes " + Ecrans.Modes(e.NomGdi).Count + ", couleurs " + (c == null ? "illisibles" : "format " + c.Format + " plage " + c.Plage + " bpc " + c.Bpc)
                      + ", mise à l'échelle " + Nv.LireMiseAEchelle(id) + ", G-SYNC " + (vrr == null ? "?" : string.Join("/", vrr.Select(b => b ? "1" : "0").ToArray()))
                      + ", vibrance " + (vib == null ? "non" : vib[0] + " (" + vib[1] + "-" + vib[2] + ")") + ", teinte " + (te == null ? "non" : te[0].ToString())
                      + ", " + perso.Count + " résolution(s) perso");
                }
            }
            catch (Exception x) { Verifier(false, "Nvidia, écrans : " + x.Message); }
            if (Programme.Simulation)
            {
                const string nom = "Tweakium auto-test";
                string f = Path.Combine(Path.GetTempPath(), "tweakium-test.nip");
                try
                {
                    if (Nv.ProfilExiste(nom)) Nv.SupprimerProfil(nom);
                    Nv.CreerProfil(nom);
                    Nv.AjouterAppli(nom, "tweakium-auto-test.exe");
                    Nv.Ecrire(nom, 0x1057EB71, 1);
                    var v = Nv.Lire(nom, 0x1057EB71);
                    Verifier(v != null && v.Lieu == 0 && v.Dword == 1 && v.ModifieParToi, "Nvidia (simulation) : réglage écrit et relu dans un profil de test");
                    Verifier(Nv.ProfilDe("tweakium-auto-test.exe") == nom, "Nvidia (simulation) : programme rattaché au profil de test");
                    int n = Nv.ExporterNip(new[] { nom }, f, false);
                    Nv.SupprimerProfil(nom);
                    string r = Nv.ImporterNip(f);
                    var v2 = Nv.Lire(nom, 0x1057EB71);
                    Verifier(n == 1 && v2 != null && v2.Dword == 1, "Nvidia (simulation) : export puis import .nip (" + n + " réglage, " + r + ")");
                    Nv.SupprimerProfil(nom);
                    var sc = Nv.Scanner(null);
                    L("OK      Nvidia : scan de " + sc.Total + " profils, " + sc.Modifies.Count + " changé(s) ou créé(s) par toi, " + sc.Vues.Count + " réglages avec des valeurs de Nvidia");
                }
                catch (Exception x) { Verifier(false, "Nvidia (simulation) : " + x.Message); }
                finally { try { File.Delete(f); } catch { } }
            }
            L("INFO    Nvidia : tests en " + (int)(DateTime.Now - debut).TotalMilliseconds + " ms");
        }

        public static void Lancer(FenetrePrincipale f)
        {
            if (string.IsNullOrEmpty(Fichier)) return;
            L("Tweakium " + Programme.Version + (Programme.Simulation ? " (simulation)" : "") + ", test démarré");
            L("Dossier Téléchargements : " + Telechargements.DossierTelechargements);
            var sortie = new List<string>();
            var questions = new List<string>();
            Silencieux.RepondreAuto = delegate (string titre, string question, List<string> contexte)
            {
                lock (questions) questions.Add(question + " | contexte : " + string.Join(" / ", contexte.ToArray()));
                return "2";
            };
            int fini = 0;
            // 1. Script sans fenêtre, lancé directement.
            Silencieux.Lancer("Auto-test", CodeTest, null, delegate (string l) { lock (sortie) sortie.Add(l); }, delegate (int code)
            {
                List<string> s;
                lock (sortie) s = new List<string>(sortie);
                L("Sortie du script (" + s.Count + " ligne(s)) : " + string.Join(" ‖ ", s.ToArray()));
                Verifier(code == 3, "code de sortie 3 (reçu " + code + ")");
                Verifier(s.Contains("vert") && s.Contains("jaune"), "Write-Host passe par le journal");
                Verifier(s.Contains("tube-1") && s.Contains("tube-2"), "Write-Host reçoit aussi ce qu'on lui passe par | (une ligne par objet)");
                Verifier(s.Any(x => x.Contains("éèàçù")), "accents conservés");
                Verifier(s.Any(x => x.Contains("sortie-de-cmd")), "sortie d'un programme externe (cmd)");
                Verifier(s.Any(x => x.Contains("erreur-de-test")), "Write-Error passe par le journal");
                Verifier(s.Contains("reponse=2"), "Read-Host répondu par Tweakium");
                Verifier(s.Contains("objet-de-sortie"), "Write-Output passe par le journal");
                lock (questions) Verifier(questions.Count == 1, "une question posée : " + string.Join(" ; ", questions.ToArray()));
                var op = Progression.De("Auto-test");
                Verifier(op != null && op.Etape == "etape-test" && op.Total == 2097152 && op.Etat == 2,
                         "Write-Progress d'un script donne sa barre de progression (" + (op == null ? "aucune" : op.Etape + ", " + op.Fait + "/" + op.Total + ", état " + op.Etat) + ")");
                Interlocked.Increment(ref fini);
            });
            // 2. Même chose en passant par le moteur PowerShell (comme les actions de la page Outils).
            bool moteurVu = false;
            Action<string, int> surFin = null;
            surFin = delegate (string titre, int code)
            {
                if (titre != "Auto-test moteur") return;
                moteurVu = true;
                Verifier(code == 0, "script lancé par le moteur, sans fenêtre (code " + code + ")");
                Silencieux.Fini -= surFin;
                Interlocked.Increment(ref fini);
            };
            Silencieux.Fini += surFin;
            Moteur.Appeler("Start-FenetrePowerShell", Moteur.P("Titre", "Auto-test moteur", "Code", "Write-Host 'moteur-ok' -ForegroundColor Green", "Toujours", true));

            // 1 bis. Catalogue sain : identifiants uniques, titres et textes présents, niveaux valides, aucun réglage
            // rangé par défaut (une source mal lue finissait dans une rubrique « Divers » vide de sens).
            {
                var visibles = Cat.Reglages.Where(t => !t.Masque).ToList();
                var doublons = Cat.Reglages.GroupBy(t => t.Id, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
                Verifier(doublons.Count == 0, "identifiants uniques" + (doublons.Count > 0 ? " (en double : " + string.Join(", ", doublons.Take(8).ToArray()) + ")" : ""));
                var titres = visibles.Where(t => (t.Nom ?? "").Trim().Length < 6 || t.Nom.TrimEnd().EndsWith(":")).Select(t => t.Id).ToList();
                Verifier(titres.Count == 0, "titres complets" + (titres.Count > 0 ? " (" + string.Join(", ", titres.Take(8).ToArray()) + ")" : ""));
                var vides = visibles.Where(t => TextesSimples.Ligne(t).Trim().Length < 15).Select(t => t.Id).ToList();
                Verifier(vides.Count == 0, "descriptions présentes" + (vides.Count > 0 ? " (" + string.Join(", ", vides.Take(8).ToArray()) + ")" : ""));
                // Les sources ne s'affichent que dans Crédits : aucun titre ne doit en citer une (« Ultimate Performance » est le nom anglais du plan Windows, pas la source).
                var sources = new[] { "WinUtil", "CAPET", "Winaero", "Ultimate", "ThisIsWin11", "WindowsSpyBlocker", "Win11Debloat", "(version " };
                var cites = visibles.Where(t => sources.Any(x => (t.Nom ?? "").Replace("Ultimate Performance", "").IndexOf(x, StringComparison.OrdinalIgnoreCase) >= 0)).Select(t => t.Id).ToList();
                Verifier(cites.Count == 0, "aucune source dans les titres" + (cites.Count > 0 ? " (" + cites.Count + " : " + string.Join(", ", cites.Take(8).ToArray()) + ")" : ""));
                var divers = visibles.Where(t => t.Section == "Divers").Select(t => t.Id).ToList();
                Verifier(divers.Count == 0, "aucun réglage dans « Divers »" + (divers.Count > 0 ? " (" + divers.Count + " : " + string.Join(", ", divers.Take(8).ToArray()) + ")" : ""));
                // Une seule ligne par chose : un service n'est coupé que par une seule ligne visible dans toute l'appli.
                var parService = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
                foreach (var t in visibles)
                    foreach (var s in t.Services)
                    {
                        List<string> l;
                        if (!parService.TryGetValue(s.Nom, out l)) { l = new List<string>(); parService[s.Nom] = l; }
                        l.Add(t.Id);
                    }
                var deux = parService.Where(kv => kv.Value.Count > 1).Select(kv => kv.Key + " (" + string.Join(", ", kv.Value.ToArray()) + ")").ToList();
                Verifier(deux.Count == 0, "une seule ligne par service" + (deux.Count > 0 ? " (en double : " + string.Join(" ; ", deux.Take(8).ToArray()) + ")" : ""));
                var simples = visibles.Count(t => !string.IsNullOrEmpty(t.Ligne));
                L("Textes simples : " + simples + " réglage(s) sur " + visibles.Count + " ; sans : " + string.Join(", ", visibles.Where(t => string.IsNullOrEmpty(t.Ligne)).Select(t => t.Id).Take(40).ToArray()));
                // Une phrase courte (une ligne) sous chaque nom : le texte complet est dans « Détails ».
                var sansCourt = visibles.Where(t => string.IsNullOrEmpty(t.Court)).Select(t => t.Id).ToList();
                Verifier(sansCourt.Count == 0, "phrase courte sous chaque réglage (" + (visibles.Count - sansCourt.Count) + " sur " + visibles.Count + (sansCourt.Count > 0 ? " ; sans : " + string.Join(", ", sansCourt.Take(12).ToArray()) : "") + ")");
                var longues = visibles.Where(t => (t.Court ?? "").Length > 70).Select(t => t.Id + " (" + t.Court.Length + ")").ToList();
                if (longues.Count > 0) L("INFO    phrases courtes de plus de 70 caractères : " + string.Join(", ", longues.Take(20).ToArray()));
                var gardesSans = Cat.AGarder.Where(x => string.IsNullOrEmpty(x.Court)).Select(x => x.Nom).ToList();
                Verifier(gardesSans.Count == 0, "phrase courte sous chaque service à garder" + (gardesSans.Count > 0 ? " (sans : " + string.Join(", ", gardesSans.ToArray()) + ")" : ""));
                var reseauSans = Reseau.Lignes.Where(x => string.IsNullOrEmpty(x.Court) || x.Court.Length > 70).Select(x => x.Nom).ToList();
                Verifier(reseauSans.Count == 0, "phrase courte sous chaque réglage de la carte réseau" + (reseauSans.Count > 0 ? " (sans ou trop longue : " + string.Join(", ", reseauSans.ToArray()) + ")" : ""));
                var sectionsSans = Cat.Themes.Where(th => !th.Repliable).SelectMany(th => th.Sections.Where(x => string.IsNullOrEmpty(x.Phrase) && Cat.DePage(th.Nom).Any(t => t.Section == x.Nom)).Select(x => th.Nom + "|" + x.Nom)).ToList();
                Verifier(sectionsSans.Count == 0, "phrase sous chaque catégorie" + (sectionsSans.Count > 0 ? " (sans : " + string.Join(", ", sectionsSans.ToArray()) + ")" : ""));
                // Page Explorateur Windows : tout ce qui touche à l'Explorateur y est regroupé, et nulle part ailleurs.
                var explo = Cat.DePage(PageExplorateur.Nom).ToList();
                var attendus = new[] { "WA_OuvrirCePC", "WA_MasquerAccueil", "WA_MasquerGalerie", "W11D_Objets3D", "WA_PubsExplorateur", "Extensions", "CAP_MenuClassique", "WA_MenuAlimentation", "EXP_Compact", "EXP_NouveauAllege" };
                var manquent = attendus.Where(id => !explo.Any(t => t.Id == id)).ToList();
                var ailleurs = visibles.Where(t => t.Theme != PageExplorateur.Nom && (t.Id.StartsWith("EXP_") || t.Id.StartsWith("WA_Volet") || t.Id.StartsWith("WA_Menu") || t.Id.StartsWith("WA_Retirer") || t.Id.StartsWith("WA_Masquer"))).Select(t => t.Id).ToList();
                Verifier(explo.Count >= 50 && manquent.Count == 0 && ailleurs.Count == 0, "page Explorateur Windows : " + explo.Count + " réglages en " + explo.Select(t => t.Section).Distinct().Count() + " catégories"
                    + (manquent.Count > 0 ? " ; manquent : " + string.Join(", ", manquent.ToArray()) : "") + (ailleurs.Count > 0 ? " ; ailleurs : " + string.Join(", ", ailleurs.ToArray()) : ""));
            }
            // 1 ter bis. Réglages rendus inutiles par un autre : chaque identifiant existe.
            {
                var inconnus = Cat.Inutiles.SelectMany(kv => new[] { kv.Key }.Concat(kv.Value.Si))
                                  .Where(id => !Cat.ParId.ContainsKey(id) && !Cat.Doublons.ContainsKey(id)).Distinct().ToList();
                Verifier(Cat.Inutiles.Count >= 7 && inconnus.Count == 0 && Cat.Inutiles.Values.All(i => i.Si.Count > 0 && !string.IsNullOrEmpty(i.Note)),
                         "réglages rendus inutiles par un autre : " + Cat.Inutiles.Count + (inconnus.Count > 0 ? " ; inconnus : " + string.Join(", ", inconnus.ToArray()) : ""));
            }
            // 1 ter. ISO avec ton profil (IsoTweakium.cs) : le script se lit sans erreur, le nouvel ISO est bien nommé.
            foreach (var v in IsoTweakium.Verifications()) Verifier(v.Key, v.Value);
            foreach (var v in ContenuIso.Verifications()) Verifier(v.Key, v.Value);
            foreach (var v in PackLangue.Verifications()) Verifier(v.Key, v.Value);
            foreach (var v in Progression.Verifications()) Verifier(v.Key, v.Value);

            // 2 bis. Interrupteur direct, en simulation seulement : allumer un réglage vert puis l'éteindre.
            if (Programme.Simulation)
            {
                var t = Cat.Reglages.FirstOrDefault(x => !x.Masque && x.Niveau == "S" && !x.Irreversible && !x.Console && !x.Script && string.IsNullOrEmpty(x.Appx)
                                                         && x.Registre.Count > 0 && x.Services.Count == 0 && !Etat.Contient(x.Id));
                if (t == null) { L("INFO    interrupteur direct : aucun réglage vert simple trouvé"); Interlocked.Increment(ref fini); }
                else
                {
                    string id = t.Id;
                    Moteur.Appeler("Invoke-MoteurDirect", Moteur.P("Ids", new[] { id }), delegate (List<object> res)
                    {
                        bool marque = res.Any(o => (o as string) == "FAIT:" + id);
                        Verifier(marque && Etat.Contient(id), "interrupteur direct allumé : « " + t.Nom + " » (réponse du moteur : " + string.Join(", ", res.Select(o => o == null ? "null" : o.ToString()).ToArray()) + ")");
                        Moteur.Appeler("Undo-MoteurIds", Moteur.P("Ids", new[] { id }), delegate
                        {
                            Verifier(!Etat.Contient(id), "interrupteur direct éteint : « " + t.Nom + " » remis comme avant");
                            // « Déjà fait » sans trace : éteindre remet le réglage de base de Windows ; appli absente : réinstallation.
                            var appli = Cat.Reglages.FirstOrDefault(x => !string.IsNullOrEmpty(x.Appx) && !x.LotApplis);
                            Moteur.Appeler("Reset-MoteurDefaut", Moteur.P("Ids", new[] { id }), delegate (List<object> r2)
                            {
                                Verifier(r2.Any(o => (o as string) == "FAIT:" + id) && !Etat.Contient(id), "réglage de base de Windows remis (simulation) : « " + t.Nom + " »");
                                if (appli == null) { L("INFO    réinstallation d'appli : aucune appli dans le catalogue"); Interlocked.Increment(ref fini); return; }
                                Moteur.Appeler("Install-MoteurApplis", Moteur.P("Ids", new[] { appli.Id }), delegate (List<object> r3)
                                {
                                    Verifier(r3.Any(o => (o as string) == "FAIT:" + appli.Id), "appli réinstallée (simulation) : « " + appli.Nom + " »");
                                    Interlocked.Increment(ref fini);
                                }, true);
                            }, true);
                        }, true);
                    }, true);
                }
            }
            else Interlocked.Increment(ref fini);

            // 3. Liens des ISO (lecture des pages seulement) et lien Microsoft (Fido), en arrière-plan.
            U.Fond(delegate
            {
                foreach (var e in new[] { new[] { "W11", "French" }, new[] { "LTSC", "French" }, new[] { "IOTLTSC", "French" }, new[] { "IOTLTSC", "English" }, new[] { "W10", "French" } })
                {
                    try
                    {
                        string nom, lien = null;
                        lien = Telechargements.LienMassgrave(e[0], Telechargements.CodeLangue(e[1]), out nom);
                        if (nom == null && e[0] == "IOTLTSC" && e[1] != "English") L("INFO    massgrave IOTLTSC " + e[1] + " : n'existe qu'en anglais (Tweakium prend l'anglais et « Créer ton ISO » y ajoute la langue)");
                        else Verifier(nom != null && lien != null, "massgrave " + e[0] + " " + e[1] + " : " + (nom ?? "(pas de nom)") + " -> " + (lien ?? "(pas de lien)"));
                    }
                    catch (Exception x) { Verifier(false, "massgrave " + e[0] + " " + e[1] + " : " + x.Message); }
                }
                try
                {
                    string url = Telechargements.LienMicrosoft("11", "French");
                    // Microsoft refuse parfois ces demandes : noté, sans compter comme un échec de Tweakium.
                    L((url != null ? "OK      " : "INFO    ") + "Microsoft (Fido) Windows 11 French : " + (url != null ? new Uri(url).Host + " (" + url.Length + " caractères)" : "pas de lien (refus de Microsoft ?)"));
                }
                catch (Exception x) { L("INFO    Microsoft (Fido) : " + x.Message); }
                TesterNvidia();
                TesterRepli();
                TesterReseau();
                TypesLogiciels.AutoTest(Verifier, delegate (string texteTypes) { L(texteTypes); });
            }, delegate
            {
                // Attend la fin des deux scripts (au plus 60 s), puis écrit le rapport et ferme.
                var debut = DateTime.Now;
                var m = new System.Windows.Threading.DispatcherTimer();
                m.Interval = TimeSpan.FromMilliseconds(500);
                m.Tick += delegate
                {
                    if (fini < 3 && (DateTime.Now - debut).TotalSeconds < 60) return;
                    m.Stop();
                    if (!moteurVu) Verifier(false, "script lancé par le moteur : pas de fin reçue");
                    if (fini < 1) Verifier(false, "script direct : pas de fin reçue");
                    L(echecs == 0 ? "RÉSULTAT : tout est bon." : "RÉSULTAT : " + echecs + " échec(s).");
                    try
                    {
                        string d = Path.GetDirectoryName(Path.GetFullPath(Fichier));
                        if (!string.IsNullOrEmpty(d)) Directory.CreateDirectory(d);
                        lock (rapport) File.WriteAllLines(Fichier, rapport.ToArray(), new UTF8Encoding(true));
                    }
                    catch (Exception x) { Programme.Trace("Auto-test : rapport non écrit : " + x.Message); }
                    Silencieux.RepondreAuto = null;
                    U.Plus_tard(delegate { f.Fenetre.Close(); });
                };
                m.Start();
            });
        }
    }
}
