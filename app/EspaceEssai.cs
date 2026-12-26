// Tweakium : auto-test de l'analyseur d'espace disque (EspaceDisque.cs, EspaceRegles.cs, CarteBlocs.cs).
// Le disque de Windows est lu pour de vrai (lecture seule) et comparé à ce que Windows annonce, un dossier est comparé à un
// parcours normal, et les règles de protection sont vérifiées une par une. Rien n'est supprimé, sauf sur la machine de test
// GitHub (TWEAKIUM_ESSAI_CORBEILLE=yes) : un dossier créé exprès part à la Corbeille, puis elle est vidée.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Threading;

namespace Tweakium
{
    public static class EssaiEspace
    {
        public static void Essai(Action<bool, string> verifier, Action<string> l)
        {
            Action<string, Action> partie = delegate (string nom, Action a)
            {
                try { a(); }
                catch (Exception e) { verifier(false, "espace disque, " + nom + " : " + e); }
            };
            partie("types", delegate { Types(verifier); });
            partie("protection", delegate { Protections(verifier); });
            partie("parcours normal", delegate { Parcours(verifier); });
            partie("disque de Windows", delegate { Systeme(verifier, l); });
            if (string.Equals(Environment.GetEnvironmentVariable("TWEAKIUM_ESSAI_CORBEILLE"), "yes", StringComparison.OrdinalIgnoreCase)) partie("Corbeille", delegate { Corbeille(verifier); });
        }

        static void Types(Action<bool, string> verifier)
        {
            var cas = new[] { new[] { "film.MKV", "Vidéos" }, new[] { "photo.jpeg", "Photos et images" }, new[] { "son.flac", "Musique" }, new[] { "Appli.exe", "Programmes" },
                              new[] { "sauvegarde.zip", "Archives" }, new[] { "jeu.pak", "Jeux" }, new[] { "lettre.docx", "Autres" }, new[] { "sansextension", "Autres" } };
            var faux = cas.Where(c => TypesFichiers.Noms[TypesFichiers.De(c[0])] != c[1]).Select(c => c[0] + " = " + TypesFichiers.Noms[TypesFichiers.De(c[0])]).ToList();
            verifier(faux.Count == 0, "espace disque : type de fichier selon l'extension (" + cas.Length + " cas)" + (faux.Count > 0 ? " : " + string.Join(", ", faux) : ""));
        }

        static void Protections(Action<bool, string> verifier)
        {
            string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows), c = win.Substring(0, 2), profil = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            var refuses = new[] { c, c + "\\", win, win + "\\System32", win + "\\System32\\drivers\\etc\\hosts", win.ToUpperInvariant() + "\\WinSxS", pf, pf + "\\Common Files", c + "\\pagefile.sys", c + "\\hiberfil.sys",
                                  c + "\\System Volume Information", c + "\\$Recycle.Bin\\S-1-5-18", c + "\\ProgramData", c + "\\ProgramData\\Microsoft\\Windows", c + "\\Users", profil, profil + "\\Documents", profil + "\\Downloads",
                                  profil + "\\NTUSER.DAT", profil + "\\AppData", local, local + "\\Microsoft\\Windows", c + "\\Users\\Default\\Desktop", "D:\\SteamLibrary\\steamapps\\common\\Un jeu", "\\\\serveur\\partage", "" };
            var permis = new[] { profil + "\\Downloads\\film.mkv", profil + "\\Videos\\Vacances", profil + "\\Documents\\lettre.docx", c + "\\Un dossier à moi", "D:\\Sauvegardes\\2024", local + "\\UneAppli\\cache" };
            var passe = refuses.Where(x => !ReglesEspace.De(x, true).Protege).ToList();
            var bloque = permis.Where(x => ReglesEspace.De(x, false).Protege).ToList();
            verifier(passe.Count == 0, "espace disque : " + refuses.Length + " emplacements de Windows et des logiciels refusés" + (passe.Count > 0 ? ", mais pas : " + string.Join(", ", passe) : ""));
            verifier(bloque.Count == 0, "espace disque : " + permis.Length + " fichiers personnels acceptés" + (bloque.Count > 0 ? ", mais pas : " + string.Join(", ", bloque) : ""));
            // La règle est relue au moment de supprimer : la demande est refusée même si la page s'est trompée.
            string r = ReglesEspace.Supprimer(win + "\\notepad.exe", false);
            verifier(r != null && File.Exists(win + "\\notepad.exe"), "espace disque : supprimer un fichier de Windows est refusé (" + r + ")");
        }

        // Le parcours normal (disques exFAT, FAT32…), sur un dossier créé pour l'essai.
        static void Parcours(Action<bool, string> verifier)
        {
            string d = Path.Combine(Path.GetTempPath(), "Tweakium-essai-espace");
            try
            {
                if (Directory.Exists(d)) Directory.Delete(d, true);
                Directory.CreateDirectory(d + "\\Vidéos\\Été");
                Directory.CreateDirectory(d + "\\Vide");
                File.WriteAllBytes(d + "\\Vidéos\\Été\\plage.mp4", Octets(3000000));
                File.WriteAllBytes(d + "\\Vidéos\\ville.mp4", Octets(1000000));
                File.WriteAllBytes(d + "\\notes.txt", Octets(5000));
                var a = EspaceDisque.Parcourir(d, d, new SuiviAnalyse());
                int videos = a.EnfantNomme(a.R, "vidéos"), plage = videos < 0 ? -1 : a.EnfantNomme(a.EnfantNomme(videos, "Été"), "plage.mp4");
                long v = videos < 0 ? 0 : a.Octets(videos);
                verifier(a.Fichiers(a.R) == 3 && v >= 4000000 && v < 4200000 && a.Enfants(a.R)[0] == videos && plage > 0 && a.Chemin(plage) == d + "\\Vidéos\\Été\\plage.mp4",
                         "espace disque : parcours normal (" + a.Fichiers(a.R) + " fichiers sur 3, « Vidéos » = " + U.Taille(v) + ", " + (plage > 0 ? a.Chemin(plage).Substring(d.Length) : "plage.mp4 introuvable") + ")");
                int n;
                var gros = a.PlusGros(1, null, 10, out n);
                verifier(n == 2 && a.Nom(gros[0]) == "plage.mp4", "espace disque : plus gros fichiers d'un type");
                a.PlusGros(-1, "VILLE", 10, out n);
                verifier(n == 1, "espace disque : recherche par nom");
                long avant = a.Octets(a.R);
                a.Retirer(plage, false);
                verifier(!a.Vivant(plage) && a.Fichiers(a.R) == 2 && a.Octets(a.R) < avant - 2900000 && a.Octets(videos) < 1100000, "espace disque : un fichier parti disparaît de tous ses dossiers");
                var s = new SuiviAnalyse { Arreter = true };
                verifier(EspaceDisque.Parcourir(d, d, s) == null, "espace disque : « Arrêter » arrête l'analyse");
            }
            finally { try { Directory.Delete(d, true); } catch { } }
        }
        static byte[] Octets(int n) { var b = new byte[n]; for (int i = 0; i < n; i++) b[i] = (byte)(i * 31 + i / 256); return b; }

        // Le vrai disque de Windows, lu dans sa table des fichiers.
        static void Systeme(Action<bool, string> verifier, Action<string> l)
        {
            var d = EspaceDisque.Disques().FirstOrDefault(x => x.Systeme);
            verifier(d != null, "espace disque : disque de Windows trouvé");
            if (d == null) return;
            var a = EspaceDisque.Analyser(d, new SuiviAnalyse());
            if (a == null) { verifier(false, "espace disque : analyse de " + d.Lettre + " vide"); return; }
            double ecart = 100.0 * (a.Octets(a.R) - a.Pris) / a.Pris;
            string quoi = "espace disque : " + d.Lettre + " (" + d.Format + ") lu en " + a.Secondes.ToString("0.0") + " s, " + a.Fichiers(a.R).ToString("N0") + " fichiers, " + U.Taille(a.Octets(a.R)) + " trouvés pour " + U.Taille(a.Pris) + " pris (" + ecart.ToString("+0.00;-0.00") + " %)";
            if (d.Rapide) verifier(a.Rapide && Math.Abs(ecart) < 2, quoi); else l("INFO    " + quoi);
            l("INFO    espace disque : mémoire " + (GC.GetTotalMemory(true) >> 20) + " Mo ; " + string.Join(", ", Enumerable.Range(0, TypesFichiers.Nombre).Select(k => TypesFichiers.Noms[k] + " " + U.Taille(a.PlaceType[k]))));

            // Des dossiers qui ne bougent pas pendant l'essai, comptés aussi par Windows. Les polices ont toutes un 2e nom dans WinSxS.
            foreach (string f in new[] { Environment.GetFolderPath(Environment.SpecialFolder.Windows) + "\\Fonts", Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFiles) })
            {
                int i = a.Trouver(f), lus = i > 0 ? a.Fichiers(i) : 0, vrais = Directory.GetFiles(f, "*", SearchOption.AllDirectories).Length;
                verifier(i > 0 && a.EstDossier(i) && Math.Abs(lus - vrais) <= vrais / 50, "espace disque : " + f + " = " + lus + " fichiers (Windows : " + vrais + ")");
            }

            // Chaque dossier fait la somme de ce qu'il contient, du plus gros au plus petit.
            int dossiers = 0, faux = 0;
            for (int k = 0; k < a.N && dossiers < 20000; k++)
            {
                if (!a.Vivant(k) || !a.EstDossier(k)) continue;
                dossiers++;
                var e = a.Enfants(k);
                long somme = 0, avant = long.MaxValue;
                bool ordre = true;
                foreach (int x in e) { somme += a.Octets(x); if (a.Octets(x) > avant) ordre = false; avant = a.Octets(x); }
                if (!ordre || somme > a.Octets(k)) faux++;
            }
            verifier(faux == 0, "espace disque : " + dossiers + " dossiers = la somme de leur contenu" + (faux > 0 ? ", sauf " + faux : ""));

            var t = System.Diagnostics.Stopwatch.StartNew();
            int n;
            var gros = a.PlusGros(-1, null, 500, out n);
            long recherche = t.ElapsedMilliseconds;
            verifier(gros.Count > 0 && recherche < 1500, "espace disque : plus gros fichiers en " + recherche + " ms, le premier : " + (gros.Count > 0 ? a.Chemin(gros[0]) + " (" + U.Taille(a.Octets(gros[0])) + ")" : "aucun"));
            Carte(a, verifier);
        }

        // La carte : rien ne dépasse, aucun bloc n'en cache un autre, et le dessin reste court.
        static void Carte(ArbreDisque a, Action<bool, string> verifier)
        {
            const double large = 900, haut = 640;
            var blocs = CarteBlocs.Ranger(a, a.R, large, haut);
            var pleins = blocs.Where(b => !b.Cadre).ToList();
            var tout = new Rect(0, 0, large, haut);
            int dehors = blocs.Count(b => !tout.Contains(b.R)), dessus = 0;
            for (int x = 0; x < pleins.Count; x++)
                for (int y = x + 1; y < pleins.Count; y++)
                {
                    var c = Rect.Intersect(pleins[x].R, pleins[y].R);
                    if (!c.IsEmpty && c.Width >= 1 && c.Height >= 1) dessus++;
                }
            verifier(pleins.Count > 50 && dehors == 0 && dessus <= pleins.Count / 50, "espace disque : carte de " + blocs.Count + " blocs, " + dehors + " dehors, " + dessus + " l'un sur l'autre");
            long dessin = -1;
            Application.Current.Dispatcher.Invoke(new Action(delegate
            {
                var c = new CarteBlocs();
                c.Measure(new Size(large, haut));
                c.Arrange(new Rect(0, 0, large, haut));
                c.Montrer(a, a.R);
                c.Montrer(a, a.R);      // la 2e fois : sans la mise en route de WPF
                dessin = c.DureeDessin;
            }), DispatcherPriority.Normal);
            verifier(dessin >= 0 && dessin < 250, "espace disque : carte dessinée en " + dessin + " ms");
        }

        // Machine de test GitHub seulement : un vrai dossier part à la Corbeille, avec le code de la page.
        static void Corbeille(Action<bool, string> verifier)
        {
            string d = Environment.GetFolderPath(Environment.SpecialFolder.Windows).Substring(0, 2) + "\\Tweakium essai Corbeille";
            Directory.CreateDirectory(d + "\\dedans");
            File.WriteAllBytes(d + "\\dedans\\gros fichier.bin", Octets(2000000));
            string r = "pas lancé";
            var th = new Thread(delegate () { try { r = ReglesEspace.Supprimer(d, true); } catch (Exception e) { r = e.Message; } });
            th.SetApartmentState(ApartmentState.STA);
            th.Start();
            th.Join(60000);
            verifier(r == null && !Directory.Exists(d), "espace disque : dossier envoyé à la Corbeille" + (r != null ? " : " + r : ""));
            string bac = d.Substring(0, 3) + "$Recycle.Bin";
            Func<int> dedans = delegate { try { return Directory.GetFiles(bac, "gros fichier.bin", SearchOption.AllDirectories).Length; } catch { return Directory.GetDirectories(bac).Sum(x => { try { return Directory.GetFiles(x, "gros fichier.bin", SearchOption.AllDirectories).Length; } catch { return 0; } }); } };
            int avant = dedans();
            bool vide = ReglesEspace.ViderCorbeille(d.Substring(0, 3));
            int apres = dedans();
            verifier(avant == 1 && vide && apres == 0, "espace disque : il était dans la Corbeille (" + avant + "), puis elle est vidée (" + apres + ")");
        }
    }
}
