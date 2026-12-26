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
                              new[] { "sauvegarde.zip", "Archives" }, new[] { "appli.MSIXBUNDLE", "Programmes" }, new[] { "jeu.pak", "Jeux" }, new[] { "lettre.docx", "Autres" }, new[] { "sansextension", "Autres" } };
            var faux = cas.Where(c => TypesFichiers.Noms[TypesFichiers.De(c[0])] != c[1]).Select(c => c[0] + " = " + TypesFichiers.Noms[TypesFichiers.De(c[0])]).ToList();
            verifier(faux.Count == 0, "espace disque : type de fichier selon l'extension (" + cas.Length + " cas)" + (faux.Count > 0 ? " : " + string.Join(", ", faux) : ""));
            // L'extension elle-même : ce qui suit le dernier point, sans se faire avoir par une phrase ou un nom caché.
            var ext = new[] { new[] { "film.MKV", "mkv" }, new[] { "projet.unitypackage", "unitypackage" }, new[] { "a.b.tar.gz", "gz" }, new[] { ".gitignore", null }, new[] { "sansextension", null },
                              new[] { "Lettre à M. Dupont", null }, new[] { "fin.", null }, new[] { "x.beaucouptroplonguepouruneextension", null }, new[] { "note.été", null } };
            var rates = ext.Where(c => { var k = new CleExtension(); return (k.LireNom(c[0].ToCharArray(), 0, c[0].Length) ? k.ToString() : null) != c[1]; }).Select(c => c[0]).ToList();
            verifier(rates.Count == 0, "espace disque : extension d'un nom de fichier (" + ext.Length + " cas)" + (rates.Count > 0 ? ", ratés : " + string.Join(", ", rates) : ""));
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
                var recent = new DateTime(2024, 6, 15, 14, 30, 20);
                File.SetLastWriteTime(d + "\\Vidéos\\Été\\plage.mp4", recent);
                File.SetLastWriteTime(d + "\\Vidéos\\ville.mp4", recent.AddYears(-3));
                File.SetLastWriteTime(d + "\\notes.txt", DateTime.Now.AddYears(30));        // date fausse : elle ne compte pas pour son dossier
                var a = EspaceDisque.Parcourir(d, d, new SuiviAnalyse());
                int videos = a.EnfantNomme(a.R, "vidéos"), plage = videos < 0 ? -1 : a.EnfantNomme(a.EnfantNomme(videos, "Été"), "plage.mp4");
                long v = videos < 0 ? 0 : a.Octets(videos);
                verifier(a.Fichiers(a.R) == 3 && v >= 4000000 && v < 4200000 && a.Enfants(a.R)[0] == videos && plage > 0 && a.Chemin(plage) == d + "\\Vidéos\\Été\\plage.mp4",
                         "espace disque : parcours normal (" + a.Fichiers(a.R) + " fichiers sur 3, « Vidéos » = " + U.Taille(v) + ", " + (plage > 0 ? a.Chemin(plage).Substring(d.Length) : "plage.mp4 introuvable") + ")");
                verifier(a.Dossiers(a.R) == 3 && a.Dossiers(videos) == 1 && a.Dossiers(plage) == 0 && a.Vide(a.EnfantNomme(a.R, "Vide")), "espace disque : dossiers comptés à tous les étages (" + a.Dossiers(a.R) + " sur 3)");
                verifier(a.Modifie(plage) == recent && a.Modifie(videos) == recent && a.Modifie(a.R) == recent, "espace disque : date d'un fichier, et celle du dernier fichier modifié pour ses dossiers (" + a.Modifie(plage) + ", " + a.Modifie(a.R) + ")");
                var mp4 = a.Extensions.FirstOrDefault(x => x.Nom == ".mp4");
                verifier(mp4 != null && mp4.Nombre == 2 && mp4.Place == v && mp4.Type == 1 && a.Extensions.Sum(x => x.Nombre) == 3 && a.Extensions.Sum(x => x.Place) == a.Octets(a.R), "espace disque : liste par extension (.mp4 : " + (mp4 == null ? "absente" : mp4.Nombre + " fichiers, " + U.Taille(mp4.Place)) + ")");
                int n;
                a.PlusGros(-1, null, 10, out n, a.Extension(plage));
                verifier(n == 2, "espace disque : fichiers d'une extension");
                var gros = a.PlusGros(1, null, 10, out n);
                verifier(n == 2 && a.Nom(gros[0]) == "plage.mp4", "espace disque : plus gros fichiers d'un type");
                a.PlusGros(-1, "VILLE", 10, out n);
                verifier(n == 1, "espace disque : recherche par nom");
                long avant = a.Octets(a.R);
                a.Retirer(plage, false);
                verifier(!a.Vivant(plage) && a.Fichiers(a.R) == 2 && a.Octets(a.R) < avant - 2900000 && a.Octets(videos) < 1100000 && mp4.Nombre == 1 && a.Modifie(videos) == recent.AddYears(-3), "espace disque : un fichier parti disparaît de tous ses dossiers, de son extension et des dates");
                int ete = a.EnfantNomme(videos, "Été");
                a.Retirer(ete, false);
                verifier(a.Dossiers(a.R) == 2 && a.Dossiers(videos) == 0, "espace disque : un dossier parti n'est plus compté");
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
                var vrais = Directory.GetFiles(f, "*", SearchOption.AllDirectories);
                int i = a.Trouver(f), lus = i > 0 ? a.Fichiers(i) : 0, sous = i > 0 ? a.Dossiers(i) : 0, vraisSous = Directory.GetDirectories(f, "*", SearchOption.AllDirectories).Length;
                verifier(i > 0 && a.EstDossier(i) && Math.Abs(lus - vrais.Length) <= vrais.Length / 50 && Math.Abs(sous - vraisSous) <= vraisSous / 50,
                         "espace disque : " + f + " = " + lus + " fichiers et " + sous + " dossiers (Windows : " + vrais.Length + " et " + vraisSous + ")");
                if (i <= 0) continue;
                // Date de chaque fichier, à la seconde, et le nombre de .dll (ou de polices) du dossier.
                int dates = 0;
                string ext = vrais.GroupBy(x => Path.GetExtension(x).ToLowerInvariant()).OrderByDescending(x => x.Count()).First().Key;
                foreach (string v in vrais)
                {
                    int k = a.Trouver(v);
                    var m = k < 0 ? null : a.Modifie(k);
                    if (m != null && Math.Abs((m.Value - File.GetLastWriteTime(v)).TotalSeconds) <= 1) dates++;
                }
                int memes = Compter(a, i, ext), vraisMemes = vrais.Count(x => Path.GetExtension(x).ToLowerInvariant() == ext);
                verifier(dates >= vrais.Length - vrais.Length / 50, "espace disque : " + dates + " dates sur " + vrais.Length + " pareilles que dans Windows ; dernière modification du dossier : " + a.Modifie(i));
                verifier(Math.Abs(memes - vraisMemes) <= vraisMemes / 50, "espace disque : " + memes + " fichiers " + ext + " (Windows : " + vraisMemes + ")");
            }
            verifier(a.Extensions.Sum(x => (long)x.Nombre) == a.Fichiers(a.R) && a.Extensions.Sum(x => x.Place) == a.PlaceType.Sum(), "espace disque : " + a.Extensions.Count.ToString("N0") + " extensions = tous les fichiers ; les plus grosses : "
                     + string.Join(", ", a.Extensions.OrderByDescending(x => x.Place).Take(5).Select(x => (x.Nom.Length > 0 ? x.Nom : "sans") + " " + U.Taille(x.Place) + " (" + x.Nombre.ToString("N0") + ")")));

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
            Application.Current.Dispatcher.Invoke(new Action(delegate
            {
                var page = FenetrePrincipale.Instance == null ? null : FenetrePrincipale.Instance.PageDe(EspaceDisque.Cle) as PageEspaceDisque;
                try { if (page == null) l("INFO    espace disque : page pas ouverte"); else page.Essai(a, d, verifier); }
                catch (Exception e) { verifier(false, "espace disque, page : " + e); }
            }), DispatcherPriority.Normal);
        }
        static int Compter(ArbreDisque a, int dossier, string ext)
        {
            int n = 0;
            foreach (int e in a.Enfants(dossier)) n += a.EstDossier(e) ? Compter(a, e, ext) : a.Extensions[a.Extension(e)].Nom == ext ? 1 : 0;
            return n;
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
