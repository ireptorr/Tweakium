// Tweakium : met ton profil, tes réglages d'installation, ta sauvegarde, ta langue et Tweakium lui-même DANS l'ISO de Windows.
// Le nouvel ISO (« …-Tweakium.iso », à côté de l'original, qui est gardé) contient en plus, à sa racine :
//   autounattend.xml : les réponses de l'étape « Créer ton ISO » (compte local, sans TPM…) et les commandes qui recopient Tweakium ;
//   \Tweakium : Tweakium.exe, ton profil, le petit script des applis retirées (préparés par CleReglee.cs) et ta sauvegarde ;
//   \$WinPEDriver$ : les pilotes réseau de ce PC, si l'option est cochée (Windows les installe pendant l'installation).
//   \Tweakium\langue : ta langue, si elle manque à l'ISO (fichiers de Microsoft pris par PackLangue.cs). Windows l'ajoute
//   pendant son installation (ScriptIso.CodeLangue, lancé par autounattend.xml) : l'image de Windows n'est jamais modifiée.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Tweakium
{
    // Ce que la page Réinstallation demande en plus des réponses d'installation.
    public class ChoixIso
    {
        public string Langue;          // « fr-FR » à ajouter à Windows pendant son installation, ou null
        public string[] Sauvegarde = new string[0];   // dossiers et fichiers de ta sauvegarde copiés dans l'ISO
        public long TailleSauvegarde;
        public string SauvegardeSurDisque;            // ou : ta sauvegarde, restée sur son disque (remise depuis lui)
    }

    public static class IsoTweakium
    {
        static Func<Hashtable> optionsXml;
        static Func<string> compte;
        static Func<ChoixIso> choixIso;
        static Action<string> isoFait;
        static bool enCours;
        public static event Action EtatChange;   // début et fin de la préparation (sur le fil de la fenêtre)
        public static bool EnCours
        {
            get { return enCours; }
            set { enCours = value; U.SurUI(delegate { if (EtatChange != null) EtatChange(); }); }
        }
        public const string Titre = "ISO avec ton profil";
        // Dernier ISO fait avec une sauvegarde dedans (la clé USB vérifie qu'elle part bien de lui).
        public static string IsoAvecSauvegarde;

        // Appelé une fois par la page Réinstallation : options de l'étape, nom du compte, langue et sauvegarde, ISO prêt pour la clé.
        public static void Brancher(FrameworkElement etape, Func<Hashtable> options, Func<string> nomCompte, Func<ChoixIso> choix, Action<string> fait)
        {
            optionsXml = options; compte = nomCompte; choixIso = choix; isoFait = fait;
            CleProfil.Etape3 = etape;
            CleProfil.Appliquer();
        }

        // « Windows-11.iso » -> « Windows-11-Tweakium.iso » (un ISO déjà fait est refait sous le même nom).
        // ISO de départ de « Créer ton ISO » : quand l'ISO proposé est un « …-Tweakium.iso » déjà fait et que l'original est
        // encore à côté, le nouvel ISO repart de l'original (sans les ajouts de la fois d'avant, qui sont refaits).
        public static string Origine(string iso)
        {
            if (string.IsNullOrEmpty(iso)) return iso;
            try
            {
                string nom = Path.GetFileNameWithoutExtension(iso);
                if (!nom.EndsWith("-Tweakium", StringComparison.OrdinalIgnoreCase)) return iso;
                string o = Path.Combine(Path.GetDirectoryName(iso), nom.Substring(0, nom.Length - 9) + Path.GetExtension(iso));
                return File.Exists(o) ? o : iso;
            }
            catch { return iso; }
        }

        public static string Sortie(string iso)
        {
            string nom = Path.GetFileNameWithoutExtension(iso);
            if (nom.EndsWith("-Tweakium", StringComparison.OrdinalIgnoreCase)) nom = nom.Substring(0, nom.Length - 9);
            return Path.Combine(Path.GetDirectoryName(iso), nom + "-Tweakium.iso");
        }

        // Bouton « Créer l'ISO » : tout ce qui est coché part d'un coup dans un nouvel ISO.
        public static void Proposer(string iso)
        {
            if (string.IsNullOrEmpty(iso) || !File.Exists(iso))
            {
                U.Question("Aucun ISO : télécharge-le à l'étape 1, ou clique « Choisir un autre ISO ».", "Tweakium", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (EnCours) { Journal.Ecrire("Un ISO est déjà en préparation : suis-le dans le journal en bas.", "Attention"); return; }
            // Une clé en cours lit peut-être cet ISO : le refaire maintenant la casserait.
            if (Silencieux.EnCours(PageReinstallation.TitreCle))
            {
                U.Question("Une clé USB est en cours de création : attends qu'elle soit finie avant de refaire l'ISO.", "Tweakium", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (ContenuIso.LectureEnCours) { Journal.Ecrire("Lecture de l'ISO en cours : réessaie dans quelques secondes.", "Attention"); return; }
            var ch = choixIso != null ? choixIso() : new ChoixIso();
            if (ch.Sauvegarde.Length > 0 && !Etapes.O("TweakiumSurCle"))
            {
                U.Question("Ta sauvegarde est remise par Tweakium à ta première session : coche aussi « Ajouter Tweakium et mon profil ».", "Tweakium", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            string quoi = "";
            if (ch.Langue != null) quoi += "\n    •  " + L.F("{0}, ajouté à Windows pendant son installation et mis par défaut (environ 100 Mo chez Microsoft)", ContenuIso.NomLangue(ch.Langue));
            if (Etapes.O("TweakiumSurCle")) quoi += "\n    •  " + L.T("Tweakium et ton profil");
            if (ch.Sauvegarde.Length > 0) quoi += "\n    •  " + L.F("ta sauvegarde ({0}), remise à ta première session", U.Taille(ch.TailleSauvegarde));
            else if (ch.SauvegardeSurDisque != null && Etapes.O("TweakiumSurCle")) quoi += "\n    •  " + L.F("ta sauvegarde, remise depuis {0} à ta première session (elle reste sur ce disque)", Path.GetPathRoot(ch.SauvegardeSurDisque).TrimEnd('\\'));
            if (Etapes.O("PiloteReseau")) quoi += "\n    •  " + L.T("les pilotes réseau de ce PC");
            quoi += "\n    •  " + L.T("les réponses d'installation (autounattend.xml)");
            string msg = L.F("Créer « {0} » à côté de l'ISO d'origine, qui est gardé ?", Path.GetFileName(Sortie(iso))) + "\n\n" + L.T("Avec :") + quoi +
                         "\n\n" + (ch.TailleSauvegarde > 0 ? L.F("Il faut autant de place libre que la taille de l'ISO, plus {0} pour ta sauvegarde.", U.Taille(ch.TailleSauvegarde)) : L.T("Il faut autant de place libre que la taille de l'ISO.")) +
                         " " + L.T("Suis l'avancement dans le journal en bas.");
            if (U.Question(msg, "Tweakium : créer l'ISO", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            Lancer(iso, ch);
        }

        public static void Lancer(string iso, ChoixIso ch)
        {
            string sortie = Sortie(iso);
            var h = optionsXml != null ? optionsXml() : new Hashtable();
            bool pilotes = Etapes.O("PiloteReseau");
            bool tweakium = Etapes.O("TweakiumSurCle");
            if (Programme.Simulation)
            {
                U.Question("Mode simulation : aucun ISO n'est écrit.\n\nISO prévu : " + sortie + (tweakium ? "\n" + CleProfil.Resume() : "") + (pilotes ? "\nAvec les pilotes réseau de ce PC." : "") +
                           (ch.Langue != null ? "\nLangue ajoutée pendant l'installation : " + ch.Langue + "." : "") +
                           (ch.Sauvegarde.Length > 0 ? "\nSauvegarde : " + string.Join(", ", ch.Sauvegarde.Select(Path.GetFileName).ToArray()) + "." : ""), "Tweakium", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            string dossier = CleReglee.Preparer(false);
            if (tweakium && string.IsNullOrEmpty(dossier)) { Journal.Ecrire("Tweakium n'a pas pu être préparé : l'ISO n'est pas modifié.", "Erreur"); return; }
            // Sauvegarde restée sur son disque : son nom part dans l'ISO, Tweakium la retrouve à ta première session.
            if (tweakium && ch.Sauvegarde.Length == 0 && ch.SauvegardeSurDisque != null)
            {
                try { File.WriteAllText(Path.Combine(dossier, CleReglee.NoteSauvegarde), Path.GetFileName(ch.SauvegardeSurDisque.TrimEnd('\\')) + "\r\n" + ch.SauvegardeSurDisque + "\r\n", new System.Text.UTF8Encoding(true)); }
                catch (Exception e) { Journal.Ecrire("Ta sauvegarde ne sera pas remise toute seule : " + e.Message, "Attention"); }
            }
            EnCours = true;
            // Une seule barre du début à la fin : les fichiers de la langue, puis le script (même clé : Silencieux la reprend).
            var op = Progression.Commencer(Titre, "Créer ton ISO", PageReinstallation.CouleurEtapes, "E7B8");
            if (ch.Langue == null) { Ecrire(iso, sortie, h, dossier, pilotes, ch, null); return; }
            // Les fichiers de la langue d'abord (en arrière-plan), puis le script.
            string paquets = null;
            U.Fond(delegate { paquets = TelechargerLangue(ch.Langue, op); }, delegate
            {
                if (paquets == null) { EnCours = false; Progression.Finir(op, 2, "Pas terminé"); Journal.Ecrire("L'ISO n'est pas modifié.", "Erreur"); return; }
                Ecrire(iso, sortie, h, dossier, pilotes, ch, paquets);
            });
        }

        static void Ecrire(string iso, string sortie, Hashtable h, string dossier, bool pilotes, ChoixIso ch, string paquets)
        {
            Moteur.Appeler("Save-XmlInstallation", Moteur.P("OptionsXml", h, "CompteSaisi", compte != null ? compte() : ""), delegate (List<object> r)
            {
                string xml = r.Count > 0 && r[r.Count - 1] != null ? r[r.Count - 1].ToString() : null;
                if (xml == null || !File.Exists(xml)) { EnCours = false; Progression.Finir(Progression.De(Titre), 2, "Pas terminé"); Journal.Ecrire("autounattend.xml n'a pas pu être écrit : l'ISO n'est pas modifié.", "Erreur"); return; }
                // Copie à part : créer une clé entre-temps réécrit autounattend.xml.
                string xmlIso = Path.Combine(Programme.Dossier, "autounattend-iso.xml");
                try { File.Copy(xml, xmlIso, true); }
                catch (Exception e) { EnCours = false; Progression.Finir(Progression.De(Titre), 2, "Pas terminé"); Journal.Ecrire("autounattend.xml : " + e.Message, "Erreur"); return; }
                string entete = "$iso = " + U.PSChaine(iso) + "\r\n$sortie = " + U.PSChaine(sortie) + "\r\n$xml = " + U.PSChaine(xmlIso) +
                                "\r\n$tweakium = " + U.PSChaine(dossier ?? "") + "\r\n$pilotes = $" + pilotes +
                                "\r\n$langue = " + U.PSChaine(paquets != null ? ch.Langue : "") + "\r\n$paquets = " + U.PSChaine(paquets ?? "") + "\r\n$codeLangue = " + U.PSChaine(ScriptIso.CodeLangue) +
                                "\r\n$sauvegarde = @(" + string.Join(", ", ch.Sauvegarde.Select(U.PSChaine).ToArray()) + ")\r\n$tailleSauvegarde = " + ch.TailleSauvegarde +
                                "\r\n$dernier = " + U.PSChaine(PageReinstallation.FichierDernierIso) + "\r\n";
                bool avecSauvegarde = ch.Sauvegarde.Length > 0;
                string langue = paquets != null ? ch.Langue : null;
                Silencieux.Lancer(Titre, entete + ScriptIso.CodeOuvrir + ScriptIso.Code, null, null, delegate (int code)
                {
                    EnCours = false;
                    if (code == 0 && File.Exists(sortie))
                    {
                        IsoAvecSauvegarde = avecSauvegarde ? sortie : null;
                        NoterLangue(sortie, langue);
                        Journal.Ecrire("ISO prêt : " + sortie + ". L'étape 4 le reprend pour la clé.", "OK");
                        if (isoFait != null) isoFait(sortie);
                    }
                    else if (code != -2) Journal.Ecrire("L'ISO n'a pas pu être refait (voir les lignes au-dessus). L'ISO d'origine n'a pas bougé.", "Erreur");
                });
            }, false);
        }

        // Fichiers de la langue, pris chez Microsoft dans son ISO officiel de langues sans le télécharger en entier (PackLangue.cs).
        // Gardés dans ProgramData\Tweakium\langues\<langue> pour la fois suivante. Hors du fil de la fenêtre ; null = échec (déjà dit).
        static string TelechargerLangue(string langue, Operation op)
        {
            string dossier = Path.Combine(Path.Combine(Programme.Dossier, "langues"), langue);
            try
            {
                Journal.Ecrire(L.F("{0} : recherche de ses fichiers dans le pack de langues officiel de Microsoft (Windows 11 24H2 et 25H2)…", langue));
                Progression.Etape(op, "Recherche de ta langue chez Microsoft");
                var p = new PackLangue();
                p.Ouvrir();
                var fichiers = p.FichiersDe(langue);
                if (!fichiers.Any(f => PackLangue.EstPackPrincipal(f.Nom))) { Journal.Ecrire(L.F("{0} n'est pas dans le pack de langues de Microsoft.", langue), "Erreur"); return null; }
                Journal.Ecrire(L.F("{0} : {1} fichiers à prendre chez Microsoft (environ 100 Mo, seulement cette langue).", langue, fichiers.Count));
                // Taille de chaque fichier d'abord : la barre montre « 54 Mo sur 154 Mo », la vitesse et le temps restant.
                long total = 0, avant = 0;
                foreach (var f in fichiers) total += p.Taille(f);
                Progression.Etape(op, "Fichiers de ta langue : " + langue);
                Progression.Octets(op, 0, total);
                int fait = 0, palier = 0;
                foreach (var f in fichiers)
                {
                    long debut = avant;
                    p.Telecharger(f, Path.Combine(dossier, f.Nom), delegate (long recu) { Progression.Octets(op, debut + recu, total); });
                    avant += f.Taille;
                    Progression.Octets(op, avant, total);
                    fait++;
                    int pc = fait * 100 / fichiers.Count;
                    if (pc >= palier + 25) { palier = pc - pc % 25; Journal.Ecrire(L.F("{0} : {1} % ({2} reçus).", langue, palier, U.Taille(p.Recus))); }
                }
                return dossier;
            }
            catch (PackLangue.SansMorceaux)
            {
                Journal.Ecrire("Le serveur de Microsoft n'a pas laissé prendre seulement ta langue. Réessaie plus tard.", "Erreur");
                return null;
            }
            catch (Exception e)
            {
                Journal.Ecrire(L.F("Fichiers de la langue {0} : {1}", langue, e.Message), "Erreur");
                return null;
            }
        }

        // Ta langue mise dans cet ISO par « Créer l'ISO » (\Tweakium\langue) : notée avec la date de l'ISO, pour que la clé
        // sache qu'elle n'a plus à attendre un nouvel ISO.
        public static string FichierLangueIso { get { return Path.Combine(Programme.Dossier, "langue-iso.txt"); } }
        static void NoterLangue(string iso, string langue)
        {
            try
            {
                if (langue == null) { if (File.Exists(FichierLangueIso)) File.Delete(FichierLangueIso); return; }
                File.WriteAllLines(FichierLangueIso, new[] { iso, File.GetLastWriteTimeUtc(iso).Ticks.ToString(), langue });
            }
            catch { }
        }
        public static bool LangueDansIso(string iso, string langue)
        {
            try
            {
                if (iso == null || langue == null || !File.Exists(FichierLangueIso)) return false;
                string[] l = File.ReadAllLines(FichierLangueIso);
                return l.Length >= 3 && string.Equals(l[0], iso, StringComparison.OrdinalIgnoreCase) && l[1] == File.GetLastWriteTimeUtc(iso).Ticks.ToString() &&
                       string.Equals(l[2], langue, StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        // Vérifications de l'auto-test : les scripts se lisent sans erreur, et IMAPI sait remplacer l'image de Windows
        // et ajouter un dossier de sauvegarde (essai sur un mini dossier dans TEMP, effacé ensuite ; aucun ISO n'est écrit).
        public static IEnumerable<KeyValuePair<bool, string>> Verifications()
        {
            foreach (var x in new[] { new[] { "ISO avec ton profil : script lisible", "$iso = 'a'\r\n" + ScriptIso.Code }, new[] { "ISO avec ta langue : script lisible", ScriptIso.CodeLangue }, new[] { "ISO ouvert sans lettre de lecteur : script lisible", ScriptIso.CodeOuvrir + "$avant = Get-Date\r\n" + ScriptIso.CodeNettoyer } })
            {
                System.Management.Automation.Language.Token[] jetons;
                System.Management.Automation.Language.ParseError[] erreurs;
                System.Management.Automation.Language.Parser.ParseInput(x[1], out jetons, out erreurs);
                yield return new KeyValuePair<bool, string>(erreurs.Length == 0, x[0] + (erreurs.Length > 0 ? " (" + erreurs[0].Message + ", ligne " + erreurs[0].Extent.StartLineNumber + ")" : ""));
            }
            yield return new KeyValuePair<bool, string>(Sortie(@"C:\x\Win11_24H2.iso") == @"C:\x\Win11_24H2-Tweakium.iso" && Sortie(@"C:\x\Win11_24H2-Tweakium.iso") == @"C:\x\Win11_24H2-Tweakium.iso", "ISO avec ton profil : nom du nouvel ISO");
            string r = Essai();
            yield return new KeyValuePair<bool, string>(r.StartsWith("OK", StringComparison.Ordinal), "ISO avec ton profil : image de Windows et sauvegarde ajoutées par IMAPI (" + r + ")");
        }

        // Mêmes appels IMAPI que ScriptIso.Code, dans un PowerShell sur un fil STA comme Silencieux.
        static string Essai()
        {
            string r = "pas de réponse";
            var fil = new System.Threading.Thread(delegate ()
            {
                try
                {
                    var iss = System.Management.Automation.Runspaces.InitialSessionState.CreateDefault2();
                    iss.ExecutionPolicy = Microsoft.PowerShell.ExecutionPolicy.Bypass;
                    iss.ApartmentState = System.Threading.ApartmentState.STA;
                    iss.ThreadOptions = System.Management.Automation.Runspaces.PSThreadOptions.UseCurrentThread;
                    using (var rs = System.Management.Automation.Runspaces.RunspaceFactory.CreateRunspace(iss))
                    {
                        rs.Open();
                        using (var ps = System.Management.Automation.PowerShell.Create())
                        {
                            ps.Runspace = rs;
                            ps.AddScript(ScriptIso.CodeEssai);
                            foreach (var o in ps.Invoke()) if (o != null) r = o.ToString();
                        }
                    }
                }
                catch (Exception e) { r = "ERREUR " + e.Message; }
            });
            fil.SetApartmentState(System.Threading.ApartmentState.STA);
            fil.IsBackground = true;
            fil.Start();
            if (!fil.Join(TimeSpan.FromSeconds(60))) r = "ERREUR trop long";
            return r;
        }
    }
}
