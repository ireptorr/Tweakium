// Tweakium : hôte PowerShell minimal des scripts que Tweakium lance lui-même (voir Silencieux.cs).
// Le texte des scripts va dans le journal du bas, leurs questions dans une fenêtre de Tweakium, et rien
// n'attend jamais une touche : il n'y a pas de console à l'écran.
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Management.Automation;
using System.Management.Automation.Host;
using System.Security;
using System.Text;
using System.Threading;

namespace Tweakium
{
    sealed class HotePS : PSHost
    {
        readonly Guid id = Guid.NewGuid();
        readonly UiHote ui;
        readonly PSObject prive = new PSObject();
        readonly CultureInfo culture = Thread.CurrentThread.CurrentCulture, cultureUI = Thread.CurrentThread.CurrentUICulture;
        public int? Code;   // valeur donnée à « exit »

        // ligne : une ligne de texte (avec les marques §§ de Silencieux) ; question : réponse de l'utilisateur ("" si le script est arrêté).
        public HotePS(Action<string> ligne, Func<string, string> question)
        {
            ui = new UiHote(ligne, question);
            // Couleurs lues ou changées par certains scripts ($Host.PrivateData.ErrorForegroundColor…).
            string[] noms = { "ErrorForegroundColor", "ErrorBackgroundColor", "WarningForegroundColor", "WarningBackgroundColor", "DebugForegroundColor",
                              "DebugBackgroundColor", "VerboseForegroundColor", "VerboseBackgroundColor", "ProgressForegroundColor", "ProgressBackgroundColor" };
            foreach (string n in noms)
                prive.Properties.Add(new PSNoteProperty(n, n.EndsWith("BackgroundColor") ? ConsoleColor.Black : (n.StartsWith("Error") ? ConsoleColor.Red : ConsoleColor.Yellow)));
        }

        public override CultureInfo CurrentCulture { get { return culture; } }
        public override CultureInfo CurrentUICulture { get { return cultureUI; } }
        public override Guid InstanceId { get { return id; } }
        public override string Name { get { return "Tweakium"; } }
        public override PSHostUserInterface UI { get { return ui; } }
        public override Version Version { get { return new Version(1, 0); } }
        public override PSObject PrivateData { get { return prive; } }
        public override void EnterNestedPrompt() { }
        public override void ExitNestedPrompt() { }
        public override void NotifyBeginApplication() { }
        public override void NotifyEndApplication() { }
        public override void SetShouldExit(int exitCode) { Code = exitCode; }
    }

    sealed class UiHote : PSHostUserInterface
    {
        readonly Action<string> ligne;
        readonly Func<string, string> question;
        readonly RawHote raw = new RawHote();
        readonly StringBuilder tampon = new StringBuilder();
        ConsoleColor? couleur;

        public UiHote(Action<string> ligne, Func<string, string> question) { this.ligne = ligne; this.question = question; }

        public override PSHostRawUserInterface RawUI { get { return raw; } }

        string Demander(string invite) { Vider(); return question(invite ?? "") ?? ""; }

        public override string ReadLine() { return Demander(""); }

        public override SecureString ReadLineAsSecureString() { return Secret(Demander("")); }

        static SecureString Secret(string texte)
        {
            var s = new SecureString();
            foreach (char c in texte ?? "") s.AppendChar(c);
            s.MakeReadOnly();
            return s;
        }

        // Texte écrit par morceaux (Write-Host -NoNewline, Out-Host…) : envoyé ligne par ligne.
        void Ajouter(string texte, ConsoleColor? c)
        {
            lock (tampon)
            {
                if (c.HasValue && !couleur.HasValue) couleur = c;
                tampon.Append(texte);
                string s = tampon.ToString();
                int i;
                while ((i = s.IndexOf('\n')) >= 0)
                {
                    Emettre(s.Substring(0, i));
                    s = s.Substring(i + 1);
                }
                tampon.Length = 0;
                tampon.Append(s);
            }
        }

        void Vider()
        {
            lock (tampon)
            {
                if (tampon.Length > 0) Emettre(tampon.ToString());
                tampon.Length = 0;
                couleur = null;
            }
        }

        void Emettre(string texte) { ligne(couleur.HasValue ? "§§H|" + couleur.Value + "|" + texte : texte); }

        public override void Write(string value) { Ajouter(value, null); }
        public override void Write(ConsoleColor foregroundColor, ConsoleColor backgroundColor, string value) { Ajouter(value, foregroundColor); }
        public override void WriteLine(string value) { Ajouter(value, null); Vider(); }
        public override void WriteLine(ConsoleColor foregroundColor, ConsoleColor backgroundColor, string value) { Ajouter(value, foregroundColor); Vider(); }
        public override void WriteErrorLine(string value) { Vider(); ligne("§§E|" + value); }
        public override void WriteWarningLine(string message) { Vider(); ligne("§§H|Yellow|" + message); }
        public override void WriteDebugLine(string message) { }
        public override void WriteVerboseLine(string message) { }
        public override void WriteProgress(long sourceId, ProgressRecord record) { }

        static string SansRaccourci(string s) { return (s ?? "").Replace("&", ""); }

        public override Dictionary<string, PSObject> Prompt(string caption, string message, Collection<FieldDescription> descriptions)
        {
            Vider();
            if (!string.IsNullOrEmpty(caption)) ligne(caption);
            if (!string.IsNullOrEmpty(message)) ligne(message);
            var r = new Dictionary<string, PSObject>();
            foreach (FieldDescription f in descriptions)
            {
                string rep = Demander(SansRaccourci(string.IsNullOrEmpty(f.Label) ? f.Name : f.Label));
                bool secret = f.ParameterTypeFullName == typeof(SecureString).FullName;
                r[f.Name] = secret ? new PSObject(Secret(rep)) : new PSObject(rep);
            }
            return r;
        }

        // Les choix s'affichent numérotés (« 1. Oui ») : la fenêtre de question en fait des boutons.
        public override int PromptForChoice(string caption, string message, Collection<ChoiceDescription> choices, int defaultChoice)
        {
            Vider();
            if (!string.IsNullOrEmpty(caption)) ligne(caption);
            for (int i = 0; i < choices.Count; i++) ligne((i + 1) + ". " + SansRaccourci(choices[i].Label));
            string rep = Demander(string.IsNullOrEmpty(message) ? caption : message).Trim();
            int n;
            if (int.TryParse(rep, out n) && n >= 1 && n <= choices.Count) return n - 1;
            for (int i = 0; i < choices.Count && rep.Length > 0; i++)
            {
                string l = choices[i].Label ?? "";
                int e = l.IndexOf('&');
                if (string.Equals(SansRaccourci(l), rep, StringComparison.OrdinalIgnoreCase)) return i;
                if (e >= 0 && e + 1 < l.Length && rep.Length == 1 && char.ToUpperInvariant(l[e + 1]) == char.ToUpperInvariant(rep[0])) return i;
            }
            return defaultChoice >= 0 && defaultChoice < choices.Count ? defaultChoice : 0;
        }

        public override PSCredential PromptForCredential(string caption, string message, string userName, string targetName)
        {
            throw new NotSupportedException();
        }

        public override PSCredential PromptForCredential(string caption, string message, string userName, string targetName, PSCredentialTypes allowedCredentialTypes, PSCredentialUIOptions options)
        {
            throw new NotSupportedException();
        }
    }

    // Pas de console : tailles fixes, et une touche attendue (« appuie sur une touche ») revient tout de suite.
    sealed class RawHote : PSHostRawUserInterface
    {
        public RawHote()
        {
            BackgroundColor = ConsoleColor.Black;
            ForegroundColor = ConsoleColor.Gray;
            BufferSize = new Size(220, 3000);
            WindowSize = new Size(220, 50);
            CursorSize = 25;
            WindowTitle = "Tweakium";
        }

        public override ConsoleColor BackgroundColor { get; set; }
        public override ConsoleColor ForegroundColor { get; set; }
        public override Size BufferSize { get; set; }
        public override Coordinates CursorPosition { get; set; }
        public override int CursorSize { get; set; }
        public override Coordinates WindowPosition { get; set; }
        public override Size WindowSize { get; set; }
        public override string WindowTitle { get; set; }
        public override bool KeyAvailable { get { return false; } }
        public override Size MaxPhysicalWindowSize { get { return new Size(220, 50); } }
        public override Size MaxWindowSize { get { return new Size(220, 50); } }
        public override void FlushInputBuffer() { }
        public override KeyInfo ReadKey(ReadKeyOptions options) { return new KeyInfo(13, '\r', (ControlKeyStates)0, true); }

        public override BufferCell[,] GetBufferContents(Rectangle rectangle)
        {
            int h = Math.Max(0, Math.Min(3000, rectangle.Bottom - rectangle.Top + 1)), l = Math.Max(0, Math.Min(220, rectangle.Right - rectangle.Left + 1));
            return new BufferCell[h, l];
        }

        public override void ScrollBufferContents(Rectangle source, Coordinates destination, Rectangle clip, BufferCell fill) { }
        public override void SetBufferContents(Coordinates origin, BufferCell[,] contents) { }
        public override void SetBufferContents(Rectangle rectangle, BufferCell fill) { }
    }
}
