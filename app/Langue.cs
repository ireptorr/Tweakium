// Tweakium : langue de l'interface. Le texte d'origine est en français ; les autres langues sont des fichiers
// « languages\xx.txt » intégrés au .exe (une ligne par texte : « texte français<TAB>traduction »).
// La traduction se fait à l'affichage (U.Texte et chaque TextBlock qui entre dans la fenêtre) : le code et les
// clés internes restent en français, rien d'autre ne change. Un texte inconnu reste tel quel.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Tweakium
{
    public static class L
    {
        // Code, nom dans sa langue. Ordre du menu.
        public static readonly string[][] Langues =
        {
            new[] { "fr", "Français" }, new[] { "en", "English" }, new[] { "es", "Español" }, new[] { "pt", "Português" }, new[] { "de", "Deutsch" }
        };
        public static string Code = "fr";
        public static bool Fr = true;
        public static bool Relancer;     // langue changée : Tweakium se relance en fermant
        // -TextesManquants fichier : note les textes affichés sans traduction (pour compléter les fichiers de langue).
        public static string FichierManquants;
        // -Langue xx : langue de cette exécution seulement, sans changer le choix enregistré (captures, essais).
        public static string Forcee;
        static readonly HashSet<string> manquants = new HashSet<string>(StringComparer.Ordinal);
        static string FichierChoix { get { return Path.Combine(Programme.Dossier, "langue.txt"); } }

        static readonly Dictionary<string, string> exacts = new Dictionary<string, string>(StringComparer.Ordinal);
        static readonly Dictionary<string, List<Motif>> parDebut = new Dictionary<string, List<Motif>>(StringComparer.Ordinal);
        static readonly Dictionary<string, List<Motif>> parFin = new Dictionary<string, List<Motif>>(StringComparer.Ordinal);
        static readonly List<Motif> autres = new List<Motif>();
        static readonly Dictionary<string, string> deja = new Dictionary<string, string>(StringComparer.Ordinal);
        static readonly object verrou = new object();
        static readonly Regex nombreDevant = new Regex(@"^([0-9][0-9\u00A0\u202F .,]*)\s+(\D.*)$", RegexOptions.Singleline | RegexOptions.Compiled);

        class Motif
        {
            public Regex R;
            public string Sortie;   // traduction avec {0}, {1}… (dans l'ordre des {*} du texte français)
            public int Lettres;     // texte fixe du motif : le plus long est essayé d'abord
        }

        public static bool Existe(string code) { return code != null && Langues.Any(x => x[0] == code); }
        public static string Nom(string code) { var l = Langues.FirstOrDefault(x => x[0] == code); return l != null ? l[1] : code; }

        // Langue choisie dans Tweakium, sinon celle de Windows, sinon l'anglais.
        public static void Choisir()
        {
            string c = null;
            try { if (File.Exists(FichierChoix)) c = File.ReadAllText(FichierChoix, Encoding.UTF8).Trim().ToLowerInvariant(); } catch { }
            if (Existe(Forcee)) c = Forcee;
            if (!Existe(c))
            {
                try { c = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant(); } catch { c = null; }
                if (!Existe(c)) c = "en";
            }
            Code = c;
            Fr = c == "fr";
        }

        public static void Enregistrer(string code)
        {
            try { Directory.CreateDirectory(Programme.Dossier); File.WriteAllText(FichierChoix, code, new UTF8Encoding(false)); } catch { }
        }

        // Culture des nombres et des dates de la langue affichée.
        public static CultureInfo Culture
        {
            get
            {
                try { return CultureInfo.GetCultureInfo(Code == "en" ? "en-US" : Code == "pt" ? "pt-BR" : Code == "es" ? "es-ES" : Code == "de" ? "de-DE" : "fr-FR"); }
                catch { return CultureInfo.InvariantCulture; }
            }
        }

        // Lit les traductions de la langue choisie (archive du .exe). Sans fichier : l'interface reste en français.
        // Un texte absent de la langue choisie s'affiche en anglais plutôt qu'en français.
        public static void Charger()
        {
            if (Fr) return;
            var vus = new HashSet<string>(StringComparer.Ordinal);
            int[] nm = Lire(Code, vus);
            if (nm == null) { Programme.Trace("Langue " + Code + " : fichier absent, interface en français"); Fr = true; return; }
            if (Code != "en") Lire("en", vus);
            foreach (var l in parDebut.Values) l.Sort((a, b) => b.Lettres.CompareTo(a.Lettres));
            foreach (var l in parFin.Values) l.Sort((a, b) => b.Lettres.CompareTo(a.Lettres));
            autres.Sort((a, b) => b.Lettres.CompareTo(a.Lettres));
            Programme.Trace("Langue " + Code + " : " + nm[0] + " textes et " + nm[1] + " motifs");
        }

        static int[] Lire(string code, HashSet<string> vus)
        {
            string t = Programme.TexteInterne("languages\\" + code + ".txt");
            if (t == null) return null;
            int n = 0, m = 0;
            foreach (string brute in t.Split('\n'))
            {
                string ligne = brute.TrimEnd('\r');
                if (ligne.Length == 0 || ligne[0] == '#') continue;
                int tab = ligne.IndexOf('\t');
                if (tab <= 0 || tab == ligne.Length - 1) continue;
                string fr = Normal(Echap(ligne.Substring(0, tab)));
                if (!vus.Add(fr)) continue;
                string tr = Echap(ligne.Substring(tab + 1));
                if (fr.Contains("{*}")) { AjouterMotif(fr, tr); m++; }
                else { exacts[fr] = tr; n++; }
            }
            return new[] { n, m };
        }

        static string Echap(string s)
        {
            if (s.IndexOf('\\') < 0) return s;
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\\' && i + 1 < s.Length)
                {
                    char e = s[++i];
                    sb.Append(e == 'n' ? '\n' : e == 't' ? '\t' : e);
                }
                else sb.Append(c);
            }
            return sb.ToString();
        }

        // Espaces insécables (typographie française) : comparés comme des espaces ordinaires.
        static string Normal(string s) { return s.IndexOf('\u00A0') < 0 && s.IndexOf('\u202F') < 0 ? s : s.Replace('\u00A0', ' ').Replace('\u202F', ' '); }

        static void AjouterMotif(string fr, string tr)
        {
            string[] morceaux = fr.Split(new[] { "{*}" }, StringSplitOptions.None);
            var sb = new StringBuilder("^");
            for (int i = 0; i < morceaux.Length; i++)
            {
                if (i > 0) sb.Append("(.+?)");
                sb.Append(Regex.Escape(morceaux[i]));
            }
            sb.Append("$");
            var mo = new Motif { R = new Regex(sb.ToString(), RegexOptions.Singleline | RegexOptions.CultureInvariant), Sortie = tr, Lettres = morceaux.Sum(x => x.Length) };
            string debut = morceaux[0], fin = morceaux[morceaux.Length - 1];
            if (debut.Length >= 3) Liste(parDebut, debut.Substring(0, 3)).Add(mo);
            else if (fin.Length >= 3) Liste(parFin, fin.Substring(fin.Length - 3)).Add(mo);
            else autres.Add(mo);
        }

        static List<Motif> Liste(Dictionary<string, List<Motif>> d, string cle)
        {
            List<Motif> l;
            if (!d.TryGetValue(cle, out l)) { l = new List<Motif>(); d[cle] = l; }
            return l;
        }

        // Texte prêt à afficher : en français, la typographie (espaces insécables) ; sinon, la traduction.
        public static string T(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            if (Fr) return U.Typo(s);
            lock (verrou)
            {
                string r;
                if (deja.TryGetValue(s, out r)) return r;
                r = Traduire(s, 0);
                if (FichierManquants != null && ReferenceEquals(r, s) && s.Any(char.IsLetter)) manquants.Add(s);
                if (deja.Count > 40000) deja.Clear();
                deja[s] = r;
                return r;
            }
        }

        // Texte avec des valeurs : string.Format sur le texte traduit (les {0} restent à leur place).
        public static string F(string format, params object[] valeurs)
        {
            try { return string.Format(Culture, T(format), valeurs); }
            catch { return string.Format(format, valeurs); }
        }

        static string Traduire(string s, int profondeur)
        {
            if (profondeur > 4 || s.Length == 0) return s;
            // Les espaces autour du texte sont gardés tels quels.
            int a = 0, b = s.Length;
            while (a < b && char.IsWhiteSpace(s[a])) a++;
            while (b > a && char.IsWhiteSpace(s[b - 1])) b--;
            if (a == b) return s;
            string coeur = Normal(s.Substring(a, b - a));
            string r = Coeur(coeur, profondeur);
            if (r == null) return s;
            return s.Substring(0, a) + r + s.Substring(b);
        }

        // null = pas de traduction.
        static string Coeur(string s, int profondeur)
        {
            string r;
            if (exacts.TryGetValue(s, out r)) return r;
            if (!s.Any(char.IsLetter)) return null;
            // Motifs : « Profil « {*} » appliqué. »
            r = ParMotif(s, profondeur);
            if (r != null) return r;
            // Plusieurs lignes : chacune pour elle.
            if (s.IndexOf('\n') >= 0)
            {
                string[] lignes = s.Split('\n');
                bool change = false;
                for (int i = 0; i < lignes.Length; i++)
                {
                    string t = Traduire(lignes[i], profondeur + 1);
                    if (!ReferenceEquals(t, lignes[i]) && t != lignes[i]) { lignes[i] = t; change = true; }
                }
                return change ? string.Join("\n", lignes) : null;
            }
            // Morceaux séparés par « · » (résumés d'une ligne) : chacun pour lui.
            foreach (string sep in new[] { "  ·  ", " · " })
            {
                if (s.IndexOf(sep, StringComparison.Ordinal) < 0) continue;
                string[] parts = s.Split(new[] { sep }, StringSplitOptions.None);
                bool change = false;
                for (int i = 0; i < parts.Length; i++)
                {
                    string t = Traduire(parts[i], profondeur + 1);
                    if (t != parts[i]) { parts[i] = t; change = true; }
                }
                return change ? string.Join(sep, parts) : null;
            }
            // « 3 réglages » : le nombre, puis le reste traduit.
            var m = nombreDevant.Match(s);
            if (m.Success)
            {
                string reste;
                if (exacts.TryGetValue(m.Groups[2].Value, out reste)) return m.Groups[1].Value.TrimEnd() + " " + reste;
            }
            // Liste « A, B, C » (valeurs d'un motif) : chaque élément connu est traduit.
            if (profondeur > 0 && s.IndexOf(", ", StringComparison.Ordinal) > 0)
            {
                string[] el = s.Split(new[] { ", " }, StringSplitOptions.None);
                bool change = false;
                for (int i = 0; i < el.Length; i++)
                {
                    string t;
                    string e = el[i].TrimEnd('.');
                    if (exacts.TryGetValue(e, out t)) { el[i] = t + el[i].Substring(e.Length); change = true; }
                }
                return change ? string.Join(", ", el) : null;
            }
            return null;
        }

        static string ParMotif(string s, int profondeur)
        {
            if (s.Length >= 3)
            {
                List<Motif> l;
                if (parDebut.TryGetValue(s.Substring(0, 3), out l)) { string r = Essayer(l, s, profondeur); if (r != null) return r; }
                if (parFin.TryGetValue(s.Substring(s.Length - 3), out l)) { string r = Essayer(l, s, profondeur); if (r != null) return r; }
            }
            return Essayer(autres, s, profondeur);
        }

        static string Essayer(List<Motif> l, string s, int profondeur)
        {
            foreach (var mo in l)
            {
                var m = mo.R.Match(s);
                if (!m.Success) continue;
                var valeurs = new object[m.Groups.Count - 1];
                for (int i = 1; i < m.Groups.Count; i++) valeurs[i - 1] = Traduire(m.Groups[i].Value, profondeur + 1);
                try { return string.Format(mo.Sortie, valeurs); }
                catch { return null; }
            }
            return null;
        }

        public static void EcrireManquants()
        {
            if (FichierManquants == null) return;
            try
            {
                lock (verrou)
                    File.WriteAllLines(FichierManquants, manquants.OrderBy(x => x, StringComparer.Ordinal).Select(x => x.Replace("\\", "\\\\").Replace("\n", "\\n").Replace("\t", "\\t")).ToArray(), new UTF8Encoding(false));
            }
            catch { }
        }

        // Unités de taille : Go/Mo/Ko en français, GB/MB/KB ailleurs.
        public static string Go { get { return Fr ? "Go" : "GB"; } }
        public static string Mo { get { return Fr ? "Mo" : "MB"; } }
        public static string Ko { get { return Fr ? "Ko" : "KB"; } }
    }
}
