﻿// Tweakium : l'application complète en un seul .exe.
// Tout l'outil (Tweakium.ps1, catalogue, scripts Ultimate) est rangé dans une archive intégrée au .exe.
// Au lancement, l'archive est lue EN MÉMOIRE et le moteur PowerShell de Windows est chargé DANS ce
// programme : aucune fenêtre console, aucun fichier de l'outil extrait sur le disque.
// Seuls sont écrits : tes réglages, journaux et profils (C:\ProgramData\Tweakium), et les scripts
// Ultimate dans un dossier temporaire, uniquement quand tu en lances un.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Management.Automation;
using System.Management.Automation.Language;
using System.Management.Automation.Runspaces;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Tweakium")]
[assembly: AssemblyProduct("Tweakium")]
[assembly: AssemblyCompany("ireptorr")]
[assembly: AssemblyCopyright("Tweakium. Crédits et licences dans l'application.")]
[assembly: AssemblyDescription("Tweakium : réglages Windows 11 en français")]
[assembly: AssemblyVersion("3.4.0.0")]
[assembly: AssemblyFileVersion("3.4.0.0")]

// Petit écran de démarrage, affiché seulement si le chargement dure plus d'une seconde.
// Le script le ferme quand la fenêtre de l'outil est affichée ($Global:TweakiumEcran.Fermer()).
public class EcranDemarrage
{
    Form fenetre;
    volatile bool ferme;

    public void Lancer()
    {
        var t = new Thread(() =>
        {
            Thread.Sleep(1000);
            if (ferme) return;
            fenetre = new Form();
            fenetre.FormBorderStyle = FormBorderStyle.None;
            fenetre.StartPosition = FormStartPosition.CenterScreen;
            fenetre.Size = new Size(360, 130);
            fenetre.BackColor = Color.FromArgb(24, 28, 37);
            fenetre.ShowInTaskbar = true;
            fenetre.Text = "Tweakium";
            try { fenetre.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            var titre = new Label { Text = "Tweakium", ForeColor = Color.FromArgb(241, 243, 248), Font = new Font("Segoe UI Semibold", 16f), AutoSize = true, Location = new Point(24, 26), BackColor = Color.Transparent };
            var sous = new Label { Text = "Chargement…", ForeColor = Color.FromArgb(182, 189, 202), Font = new Font("Segoe UI", 10f), AutoSize = true, Location = new Point(26, 70), BackColor = Color.Transparent };
            var barre = new ProgressBar { Style = ProgressBarStyle.Marquee, MarqueeAnimationSpeed = 25, Location = new Point(26, 100), Size = new Size(308, 6) };
            fenetre.Controls.Add(titre); fenetre.Controls.Add(sous); fenetre.Controls.Add(barre);
            fenetre.Shown += (s, e) => { if (ferme) fenetre.Close(); };
            Application.Run(fenetre);
        });
        t.IsBackground = true;
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
    }

    public void Fermer()
    {
        ferme = true;
        try
        {
            Form f = fenetre;
            if (f != null && f.IsHandleCreated) f.BeginInvoke(new Action(() => f.Close()));
        }
        catch { }
    }
}

static class Programme
{
    const string Titre = "Tweakium";
    static readonly string DossierDonnees = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Tweakium");
    static StreamWriter journal;

    static void Ecrire(string ligne)
    {
        try { lock (typeof(Programme)) { if (journal != null) { journal.WriteLine(ligne); journal.Flush(); } } } catch { }
    }

    static void Erreur(string texte) { MessageBox.Show(texte, Titre, MessageBoxButtons.OK, MessageBoxIcon.Error); }

    // Lit l'archive intégrée : chemin relatif (avec \) -> octets.
    static Hashtable LireFichiers()
    {
        var fichiers = new Hashtable(StringComparer.OrdinalIgnoreCase);
        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Tweakium.zip"))
        {
            if (s == null) return null;
            using (var zip = new ZipArchive(s, ZipArchiveMode.Read))
            {
                foreach (ZipArchiveEntry e in zip.Entries)
                {
                    string nom = e.FullName.Replace('/', '\\');
                    if (nom.EndsWith("\\") || nom.Contains("..")) continue;
                    using (Stream es = e.Open())
                    using (var m = new MemoryStream()) { es.CopyTo(m); fichiers[nom] = m.ToArray(); }
                }
            }
        }
        return fichiers;
    }

    static string Texte(byte[] octets)
    {
        string t = Encoding.UTF8.GetString(octets);
        return (t.Length > 0 && t[0] == '\uFEFF') ? t.Substring(1) : t;
    }

    // Raccourci « Tweakium » dans le menu Démarrer (tous les utilisateurs), mis à jour si le .exe a bougé.
    static void RaccourciMenuDemarrer()
    {
        try
        {
            string exe = Application.ExecutablePath;
            string lnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), "Tweakium.lnk");
            Type type = Type.GetTypeFromProgID("WScript.Shell");
            if (type == null) return;
            object shell = Activator.CreateInstance(type);
            object raccourci = type.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnk });
            Type tr = raccourci.GetType();
            string cible = tr.InvokeMember("TargetPath", BindingFlags.GetProperty, null, raccourci, null) as string;
            if (File.Exists(lnk) && string.Equals(cible, exe, StringComparison.OrdinalIgnoreCase)) return;
            tr.InvokeMember("TargetPath", BindingFlags.SetProperty, null, raccourci, new object[] { exe });
            tr.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, raccourci, new object[] { Path.GetDirectoryName(exe) });
            tr.InvokeMember("IconLocation", BindingFlags.SetProperty, null, raccourci, new object[] { exe + ",0" });
            tr.InvokeMember("Description", BindingFlags.SetProperty, null, raccourci, new object[] { "Réglages Windows 11 en français" });
            tr.InvokeMember("Save", BindingFlags.InvokeMethod, null, raccourci, null);
        }
        catch (Exception e) { Ecrire("Raccourci du menu Démarrer non créé : " + e.Message); }
    }

    [STAThread]
    static int Main(string[] args)
    {
        Application.EnableVisualStyles();
        bool simulation = false;
        foreach (string a in args)
            if (string.Equals(a, "-Simulation", StringComparison.OrdinalIgnoreCase) || string.Equals(a, "/simulation", StringComparison.OrdinalIgnoreCase)) simulation = true;

        // L'outil s'appelait « Tweaker Abel » : ses données sont reprises (dossier renommé), et l'ancien raccourci retiré.
        try
        {
            string ancien = Path.Combine(Path.GetDirectoryName(DossierDonnees), "TweakerAbel");
            if (Directory.Exists(ancien) && !Directory.Exists(DossierDonnees)) Directory.Move(ancien, DossierDonnees);
            string ancienLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), "Tweaker Abel.lnk");
            if (File.Exists(ancienLnk)) File.Delete(ancienLnk);
        }
        catch { }
        string fichierJournal = Path.Combine(DossierDonnees, "dernier-lancement.txt");
        try
        {
            Directory.CreateDirectory(DossierDonnees);
            journal = new StreamWriter(fichierJournal, false, new UTF8Encoding(true));
        }
        catch { }
        Ecrire("Tweakium : démarrage (" + DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss") + ")" + (simulation ? " en simulation" : ""));

        var ecran = new EcranDemarrage();
        ecran.Lancer();
        int code = 0;
        try
        {
            Hashtable fichiers = LireFichiers();
            if (fichiers == null || !fichiers.ContainsKey("Tweakium.ps1"))
                throw new Exception("Ce Tweakium.exe ne contient pas l'outil. Refais-le avec lanceur\\Compiler-Exe.cmd.");

            // Vérification de la syntaxe de tous les scripts avant de lancer quoi que ce soit.
            var erreurs = new StringBuilder();
            foreach (DictionaryEntry f in fichiers)
            {
                string nom = (string)f.Key;
                if (!nom.EndsWith(".ps1", StringComparison.OrdinalIgnoreCase) || nom.StartsWith("Ultimate\\", StringComparison.OrdinalIgnoreCase)) continue;
                Token[] jetons; ParseError[] errs;
                Parser.ParseInput(Texte((byte[])f.Value), out jetons, out errs);
                foreach (ParseError pe in errs) erreurs.AppendLine(nom + ", ligne " + pe.Extent.StartLineNumber + " : " + pe.Message);
            }
            if (erreurs.Length > 0) throw new Exception("Erreur de syntaxe dans l'outil :\n" + erreurs);

            RaccourciMenuDemarrer();
            Environment.SetEnvironmentVariable("TWEAKIUM_EXE", Application.ExecutablePath);

            InitialSessionState iss = InitialSessionState.CreateDefault();
            iss.ExecutionPolicy = Microsoft.PowerShell.ExecutionPolicy.Bypass;
            iss.ApartmentState = ApartmentState.STA;
            iss.ThreadOptions = PSThreadOptions.UseCurrentThread;
            using (Runspace rs = RunspaceFactory.CreateRunspace(iss))
            {
                rs.Open();
                rs.SessionStateProxy.SetVariable("TweakiumFichiers", fichiers);
                rs.SessionStateProxy.SetVariable("TweakiumEcran", ecran);
                rs.SessionStateProxy.Path.SetLocation(DossierDonnees);
                using (PowerShell ps = PowerShell.Create())
                {
                    ps.Runspace = rs;
                    ps.Streams.Information.DataAdded += (s, e) => Ecrire(ps.Streams.Information[e.Index].ToString());
                    ps.Streams.Warning.DataAdded += (s, e) => Ecrire("ATTENTION : " + ps.Streams.Warning[e.Index].Message);
                    ps.Streams.Error.DataAdded += (s, e) => { ErrorRecord r = ps.Streams.Error[e.Index]; Ecrire("ERREUR : " + r + (r.InvocationInfo != null ? " (ligne " + r.InvocationInfo.ScriptLineNumber + ")" : "")); };
                    ps.AddScript(Texte((byte[])fichiers["Tweakium.ps1"]));
                    if (simulation) ps.AddParameter("Simulation");
                    ps.Invoke();
                }
            }
            Ecrire("Tweakium fermé normalement.");
        }
        catch (Exception e)
        {
            code = 1;
            ecran.Fermer();
            string detail = e.Message;
            var rte = e as RuntimeException;
            if (rte != null && rte.ErrorRecord != null && rte.ErrorRecord.InvocationInfo != null)
                detail += "\n(ligne " + rte.ErrorRecord.InvocationInfo.ScriptLineNumber + " : " + rte.ErrorRecord.InvocationInfo.Line.Trim() + ")";
            Ecrire("==================== ERREUR ====================");
            Ecrire(e.ToString());
            Erreur("Tweakium n'a pas pu démarrer.\n\n" + detail + "\n\nLe détail complet est dans :\n" + fichierJournal);
        }
        finally
        {
            ecran.Fermer();
            try { if (journal != null) journal.Dispose(); } catch { }
        }
        return code;
    }
}
