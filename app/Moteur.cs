// Tweakium : le moteur PowerShell (Tweakium.ps1 -Moteur) tourne dans son propre fil, jamais sur celui de
// la fenêtre. Les demandes (appliquer, annuler, lancer un script…) passent par une file et sont faites une
// par une ; la fenêtre reste libre pendant ce temps.
using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Management.Automation;
using System.Management.Automation.Runspaces;
using System.Threading;
using System.Windows;

namespace Tweakium
{
    public static class Moteur
    {
        static Thread fil;
        static readonly BlockingCollection<Action> file = new BlockingCollection<Action>();
        static Runspace rs;
        public static volatile bool Pret;
        public static volatile string Erreur;
        static int enCours;
        public static event Action<int> Occupation;     // nombre de demandes en attente (sur le fil de la fenêtre)

        public static void Demarrer(Action<bool> fin)
        {
            fil = new Thread(Boucle);
            fil.IsBackground = true;
            fil.SetApartmentState(ApartmentState.STA);
            fil.Name = "Moteur Tweakium";
            fil.Start();
            // Une fois chargé, le moteur peut avoir regroupé des doublons dans etat.json : l'interface relit son état.
            List<string> ids = null;
            Executer(delegate { Charger(); if (Pret) ids = EtatMoteur(); }, delegate
            {
                if (ids != null) { Etat.Definir(ids); Statuts.Rafraichir(); }
                if (fin != null) fin(Pret);
            });
        }

        public static void Arreter()
        {
            try { file.CompleteAdding(); } catch { }
            try { if (rs != null) rs.Dispose(); } catch { }
        }

        static void Boucle()
        {
            foreach (Action a in file.GetConsumingEnumerable())
            {
                try { a(); } catch (Exception e) { Programme.Trace("Moteur : " + e); }
            }
        }

        static void Charger()
        {
            try
            {
                string script = Programme.TexteInterne("Tweakium.ps1");
                InitialSessionState iss = InitialSessionState.CreateDefault2();
                iss.ExecutionPolicy = Microsoft.PowerShell.ExecutionPolicy.Bypass;
                iss.ApartmentState = ApartmentState.STA;
                iss.ThreadOptions = PSThreadOptions.UseCurrentThread;
                rs = RunspaceFactory.CreateRunspace(iss);
                rs.Open();
                rs.SessionStateProxy.SetVariable("TweakiumFichiers", Programme.Fichiers);
                rs.SessionStateProxy.SetVariable("TweakiumScript", script);
                rs.SessionStateProxy.SetVariable("TweakiumJournal", new Action<string, string>(delegate (string ligne, string niveau) { Journal.Afficher(ligne, niveau); }));
                rs.SessionStateProxy.SetVariable("TweakiumConfirmer", new Func<string, bool>(Confirmer));
                // Scripts lancés sans fenêtre : leur texte va dans le journal du bas.
                rs.SessionStateProxy.SetVariable("TweakiumSilencieux", new Action<string, string>(delegate (string titre, string code) { Silencieux.Lancer(titre, code); }));
                rs.SessionStateProxy.SetVariable("TweakiumSilencieuxFichier", new Action<string, string>(delegate (string titre, string chemin) { Silencieux.LancerFichier(titre, chemin); }));
                rs.SessionStateProxy.Path.SetLocation(Programme.Dossier);
                Programme.Trace("moteur : PowerShell ouvert");
                using (PowerShell ps = PowerShell.Create())
                {
                    ps.Runspace = rs;
                    Brancher(ps);
                    // Chargé « dot-sourcé » : ses fonctions restent disponibles pour les demandes suivantes.
                    ps.AddScript(". ([scriptblock]::Create($Global:TweakiumScript)) -Moteur" + (Programme.Simulation ? " -Simulation" : ""), false);
                    ps.Invoke();
                }
                using (PowerShell ps = PowerShell.Create())
                {
                    ps.Runspace = rs;
                    ps.AddScript("[bool](Get-Command Invoke-MoteurAppliquer -ErrorAction SilentlyContinue)");
                    var r = ps.Invoke();
                    if (r.Count == 0 || !(r[0].BaseObject is bool) || !(bool)r[0].BaseObject) throw new Exception("Les fonctions du moteur ne sont pas chargées.");
                }
                Pret = true;
                Programme.Trace("moteur : Tweakium.ps1 chargé");
            }
            catch (Exception e)
            {
                Erreur = Detail(e);
                Programme.Trace("moteur : ÉCHEC du chargement : " + e);
            }
        }

        static void Brancher(PowerShell ps)
        {
            ps.Streams.Error.DataAdded += delegate (object s, DataAddedEventArgs e)
            {
                ErrorRecord r = ps.Streams.Error[e.Index];
                Programme.Trace("moteur, erreur : " + r + (r.InvocationInfo != null ? " (ligne " + r.InvocationInfo.ScriptLineNumber + ")" : ""));
            };
            ps.Streams.Warning.DataAdded += delegate (object s, DataAddedEventArgs e) { Programme.Trace("moteur, attention : " + ps.Streams.Warning[e.Index].Message); };
        }

        static string Detail(Exception e)
        {
            string d = e.Message;
            var rte = e as RuntimeException;
            if (rte != null && rte.ErrorRecord != null && rte.ErrorRecord.InvocationInfo != null)
                d += " (ligne " + rte.ErrorRecord.InvocationInfo.ScriptLineNumber + " : " + (rte.ErrorRecord.InvocationInfo.Line ?? "").Trim() + ")";
            return d;
        }

        // Question Oui / Non posée par le moteur : affichée par la fenêtre (le moteur attend la réponse).
        static bool Confirmer(string message)
        {
            bool r = false;
            try
            {
                Application.Current.Dispatcher.Invoke(new Action(delegate
                {
                    r = U.Question(message, "Tweakium", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;
                }));
            }
            catch { }
            return r;
        }

        static void Executer(Action travail, Action fin)
        {
            Interlocked.Increment(ref enCours);
            Signaler();
            file.Add(delegate
            {
                try { travail(); }
                finally
                {
                    Interlocked.Decrement(ref enCours);
                    U.SurUI(delegate { Signaler(); if (fin != null) fin(); });
                }
            });
        }
        static void Signaler()
        {
            int n = enCours;
            U.SurUI(delegate { if (Occupation != null) Occupation(n); });
        }

        // Appelle une fonction du moteur avec des paramètres nommés. fin(résultats) est appelé sur le fil de la fenêtre.
        // etat = après l'appel, relit ce que l'outil a appliqué et rafraîchit les états affichés.
        public static void Appeler(string fonction, IDictionary parametres, Action<List<object>> fin, bool etat)
        {
            List<object> res = new List<object>();
            List<string> ids = null;
            Executer(delegate
            {
                if (!Pret)
                {
                    Journal.Ecrire("Le moteur PowerShell n'a pas pu démarrer : " + (Erreur ?? "raison inconnue") + ". Détail dans " + Programme.FichierTrace, "Erreur");
                    return;
                }
                try
                {
                    using (PowerShell ps = PowerShell.Create())
                    {
                        ps.Runspace = rs;
                        Brancher(ps);
                        ps.AddCommand(fonction);
                        if (parametres != null) foreach (DictionaryEntry p in parametres) ps.AddParameter((string)p.Key, p.Value);
                        foreach (PSObject o in ps.Invoke()) res.Add(o == null ? null : o.BaseObject);
                    }
                }
                catch (Exception e)
                {
                    Journal.Ecrire("Erreur du moteur (" + fonction + ") : " + Detail(e), "Erreur");
                    Programme.Trace(e.ToString());
                }
                if (etat) ids = EtatMoteur();
            }, delegate
            {
                if (ids != null) { Detection.Oublier(); Etat.Definir(ids); Statuts.Rafraichir(); }
                if (fin != null) fin(res);
            });
        }
        public static void Appeler(string fonction, IDictionary parametres) { Appeler(fonction, parametres, null, false); }

        static List<string> EtatMoteur()
        {
            var ids = new List<string>();
            try
            {
                using (PowerShell ps = PowerShell.Create())
                {
                    ps.Runspace = rs;
                    ps.AddCommand("Get-EtatMoteur");
                    foreach (PSObject o in ps.Invoke())
                    {
                        if (o == null) continue;
                        var tab = o.BaseObject as IEnumerable;
                        if (tab != null && !(o.BaseObject is string)) { foreach (object x in tab) if (x != null) ids.Add(x.ToString()); }
                        else ids.Add(o.ToString());
                    }
                }
            }
            catch (Exception e) { Programme.Trace("Get-EtatMoteur : " + e.Message); return null; }
            return ids;
        }

        // Exporte le catalogue (premier lancement d'une version).
        public static void ExporterCatalogue(string chemin, Action<bool> fin)
        {
            bool ok = false;
            Executer(delegate
            {
                if (!Pret) return;
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(chemin));
                    string temp = chemin + ".tmp";
                    using (PowerShell ps = PowerShell.Create())
                    {
                        ps.Runspace = rs;
                        Brancher(ps);
                        ps.AddCommand("Export-CatalogueMoteur").AddParameter("Chemin", temp);
                        ps.Invoke();
                    }
                    if (File.Exists(chemin)) File.Delete(chemin);
                    File.Move(temp, chemin);
                    ok = true;
                    Programme.Trace("catalogue exporté : " + chemin);
                }
                catch (Exception e) { Erreur = Detail(e); Programme.Trace("Export du catalogue : " + e); }
            }, delegate { if (fin != null) fin(ok); });
        }

        // Paramètres nommés : P("Ids", tableau, "Verbe", "install")…
        public static Hashtable P(params object[] paires)
        {
            var h = new Hashtable();
            for (int i = 0; i + 1 < paires.Length; i += 2) h[paires[i]] = paires[i + 1];
            return h;
        }
    }
}
