// Tweakium : le profil qui part avec Windows quand tu réinstalles (dans l'ISO ou sur la clé).
// Tu choisis ce qui part : ton profil actuel, un profil selon l'usage ou un profil enregistré.
// Tu choisis aussi ce qui se passe au premier démarrage : tout appliquer tout seul, ou voir d'abord ce qui va changer.
// La fenêtre s'ouvre juste après le téléchargement d'un ISO (IsoTweakium.cs), depuis l'étape 3 (bouton « Mettre mon
// profil dans l'ISO ») et depuis la ligne « Profil emporté : … Changer » de l'étape 3.
// La copie de Tweakium et de ce profil sur la clé est faite par CleReglee.cs ; ce fichier remplit ses deux accroches.
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Tweakium
{
    public static class CleProfil
    {
        public static string Source = "Actuel";     // « Actuel », « Usage » ou « Fichier »
        public static string Usage;                 // nom du profil selon l'usage (Source = « Usage »)
        public static string FichierChoisi;         // profil enregistré (Source = « Fichier »)
        public static bool Auto = true;             // premier démarrage : ce qui est sans risque s'applique sans attendre de clic
        public static event Action Change;
        public static FrameworkElement Etape3;      // carte « Créer la clé » de la page Réinstallation

        public static string FichierUsage { get { return Path.Combine(Programme.Dossier, "cle-profil-usage.json"); } }

        // Nombre de réglages du profil actuel : ce qui est coché et ce qui est déjà fait sur ce PC (comme Profils.Enregistrer).
        public static int NombreActuel()
        {
            try { return Selection.Cochees("*").Select(t => t.Id).Concat(Etat.Ids).Distinct(StringComparer.OrdinalIgnoreCase).Count(); }
            catch { return 0; }
        }

        static int NombreDansFichier(string f)
        {
            try { return J.L(J.Lire(J.LireFichier(f)), "Reglages").Count; } catch { return 0; }
        }

        // Fichier à emporter. null = profil actuel (enregistré au moment de préparer l'ISO ou la clé).
        public static string FichierChoisiPourCle()
        {
            if (Source == "Usage" && File.Exists(FichierUsage)) return FichierUsage;
            if (Source == "Fichier" && FichierChoisi != null && File.Exists(FichierChoisi)) return FichierChoisi;
            return null;
        }

        // Les choix passent à CleReglee (accroches ProfilChoisi et SansApercu).
        public static void Appliquer()
        {
            CleReglee.ProfilChoisi = FichierChoisiPourCle();
            CleReglee.SansApercu = Auto;
            if (Change != null) U.Proteger(Change);
        }

        static string Quoi(string source, string usage, string fichier)
        {
            if (source == "Usage" && usage != null) return "le profil « " + usage + " » (" + U.Pluriel(NombreDansFichier(FichierUsage), "réglage", "réglages") + ")";
            if (source == "Fichier" && fichier != null) return "« " + Path.GetFileName(fichier) + " » (" + U.Pluriel(NombreDansFichier(fichier), "réglage", "réglages") + ")";
            return "ton profil actuel (" + U.Pluriel(NombreActuel(), "réglage", "réglages") + ")";
        }

        public static string Resume()
        {
            string s = Source;
            if (FichierChoisiPourCle() == null) s = "Actuel";
            return "Profil emporté : " + Quoi(s, Usage, FichierChoisi) + ". Au premier démarrage : " + (Auto ? "il s'applique tout seul." : "Tweakium te montre d'abord ce qui va changer.");
        }

        // ----- Juste après le téléchargement de l'ISO : la proposition (le téléchargement vient de la page Réinstallation) -----
        public static void ApresIso(string iso)
        {
            if (Captures.Dossier != null || AutoTest.Fichier != null) return;
            U.Plus_tard(delegate { IsoTweakium.Proposer(iso, true); });
        }

        // ----- Ligne de l'étape 3, sous les options de CleReglee : ce qui part avec Windows, et « Changer » -----
        public static void Ligne(StackPanel p)
        {
            var g = U.Grille("*", "Auto");
            g.Margin = new Thickness(24, 0, 0, 6);
            g.MaxWidth = 436;
            g.HorizontalAlignment = HorizontalAlignment.Left;
            var t = U.Texte(Resume(), Coul.Discret, 12, new Thickness(0));
            t.TextWrapping = TextWrapping.Wrap;
            t.VerticalAlignment = VerticalAlignment.Center;
            var b = U.Bouton("Changer", delegate { Choisir(null, false); }, "BoutonLien", null);
            b.VerticalAlignment = VerticalAlignment.Top;
            System.Windows.Automation.AutomationProperties.SetName(b, "Changer le profil emporté");
            U.Cellule(g, t, 0); U.Cellule(g, b, 1);
            p.Children.Add(g);
            Change += delegate { t.Text = L.T(Resume()); };
            t.IsVisibleChanged += delegate { if (t.IsVisible) t.Text = L.T(Resume()); };
        }

        // ----- La fenêtre de choix. iso non nul : il s'agit de mettre le profil dans cet ISO -----
        // Renvoie true si on valide ; rien ne change si on ferme ou si on dit non.
        public static bool Choisir(string iso, bool apresTelechargement)
        {
            return Boite.Montrer(Contenu(iso, apresTelechargement)) == MessageBoxResult.Yes;
        }

        // Aussi utilisé par les captures (fenêtre montrée sans attendre).
        public static ContenuBoite Contenu(string iso, bool apresTelechargement)
        {
            string source = FichierChoisiPourCle() == null ? "Actuel" : Source, usage = Usage, fichier = FichierChoisi;
            bool auto = Auto;
            var c = new ContenuBoite();
            c.Barre = "Tweakium : réinstallation";
            c.Glyphe = "E896";
            c.Couleur = Coul.Vert;
            c.Largeur = 640;
            if (iso != null)
            {
                c.Titre = apresTelechargement ? "Ton ISO est prêt. Y mettre ton profil et Tweakium ?" : "Mettre ton profil et Tweakium dans l'ISO ?";
                c.Intro = "Windows s'installera déjà réglé : au premier démarrage, ton profil s'applique et Tweakium est sur le Bureau. Tweakium ajoute à l'ISO ton profil, les options d'installation de l'étape 3 (compte local, sans TPM…) et Tweakium lui-même.";
                c.Blocs.Add(new[] { "ISO", Path.GetFileName(iso) + "  →  " + Path.GetFileName(IsoTweakium.Sortie(iso)) + "\nL'ISO d'origine est gardé. Il faut autant de place libre que sa taille." });
            }
            else
            {
                c.Titre = "Ce qui part avec Windows";
                c.Intro = "Ce profil va dans l'ISO et sur la clé, avec Tweakium. Au premier démarrage, il s'applique et Tweakium est sur le Bureau.";
            }

            var sp = new StackPanel();
            sp.Margin = new Thickness(0, 16, 0, 0);
            sp.Children.Add(U.Gras("Quel profil ?", Coul.Texte, 14));
            var detail = U.Texte("", Coul.Discret, 12.5, new Thickness(0, 0, 0, 4));
            detail.TextWrapping = TextWrapping.Wrap;
            Action majDetail = delegate
            {
                if (source == "Usage") detail.Text = L.T("Selon tes réponses. Ce qui ne va pas avec le PC où tu installes Windows est laissé de côté là-bas.");
                else if (source == "Fichier") detail.Text = fichier;
                else detail.Text = L.T("Ce qui est coché dans Tweakium et ce qu'il a déjà fait sur ce PC, avec tes logiciels et tes réponses.");
            };
            bool pret = false, retour = false;
            WrapPanel puces = null;
            Action<string> revenir = delegate (string v)
            {
                retour = true;
                foreach (RadioButton rb in puces.Children) if ((string)rb.Tag == v) rb.IsChecked = true;
                retour = false;
            };
            Action majLibelles = null;
            puces = Etapes.Puces("CleSource", new[]
            {
                new[] { "Actuel", "" },
                new[] { "Usage", "", "Jeu, bureautique, streaming… Quelques questions sur ce que tu utilises, puis le profil est préparé (rien n'est coché ni changé sur ce PC)." },
                new[] { "Fichier", "", "Un fichier profil-tweakium.json, fait avec « Enregistrer mon profil » ou trouvé dans une sauvegarde." }
            }, source, delegate
            {
                if (!pret || retour) return;
                string v = Etapes.C("CleSource");
                if (v == "Usage")
                {
                    string nom = ChoisirUsage();
                    if (nom == null) { revenir(source); return; }
                    usage = nom;
                }
                else if (v == "Fichier")
                {
                    string f = ChoisirFichier();
                    if (f == null) { revenir(source); return; }
                    fichier = f;
                }
                source = v;
                majDetail();
                majLibelles();
            });
            majLibelles = delegate
            {
                foreach (RadioButton rb in puces.Children)
                {
                    string v = (string)rb.Tag;
                    if (v == "Actuel") rb.Content = L.T("Mon profil actuel (" + U.Pluriel(NombreActuel(), "réglage", "réglages") + ")");
                    else if (v == "Usage") rb.Content = L.T(usage != null && source == "Usage" ? "Profil « " + usage + " » (" + U.Pluriel(NombreDansFichier(FichierUsage), "réglage", "réglages") + ")" : "Un profil selon l'usage…");
                    else rb.Content = L.T(fichier != null && source == "Fichier" ? Path.GetFileName(fichier) + " (" + U.Pluriel(NombreDansFichier(fichier), "réglage", "réglages") + ")" : "Un profil enregistré…");
                }
            };
            majLibelles();
            sp.Children.Add(puces);
            sp.Children.Add(detail);
            majDetail();

            var t2 = U.Gras("Au premier démarrage de Windows", Coul.Texte, 14);
            t2.Margin = new Thickness(0, 12, 0, 0);
            sp.Children.Add(t2);
            sp.Children.Add(Etapes.Puces("ClePremier", new[]
            {
                new[] { "Auto", "Tout appliquer tout seul", "Un point de restauration d'abord, puis ce qui est sans risque s'applique sans question. Les réglages orange et rouges attendent ton accord. Tweakium montre ensuite ce qu'il a fait." },
                new[] { "Apercu", "Me montrer d'abord ce qui va changer", "Tweakium s'ouvre avec la liste et attend ton clic sur « Appliquer »." }
            }, auto ? "Auto" : "Apercu", delegate { auto = Etapes.C("ClePremier") != "Apercu"; }));
            var note = U.Texte("Pendant l'installation, laisse la clé branchée jusqu'au premier bureau : c'est là que Tweakium se copie sur le PC. Ça marche avec la clé de Tweakium, Rufus, un DVD ou une machine virtuelle, mais pas avec Ventoy.", Coul.Sous, 12.5, new Thickness(0, 4, 0, 0));
            note.TextWrapping = TextWrapping.Wrap;
            sp.Children.Add(note);
            pret = true;
            c.Extra = sp;

            c.Choix.Add(new Choix(iso != null ? "Non merci" : "Annuler", MessageBoxResult.No));
            c.Choix.Add(new Choix(iso != null ? "Oui, dans l'ISO" : "Valider", MessageBoxResult.Yes) { Principal = true, Glyphe = "E73E" });
            c.SiFerme = MessageBoxResult.No;
            c.CouleurPrincipal = Coul.Vert;
            c.PrincipalCree = delegate (Button b)
            {
                b.Click += delegate
                {
                    Source = source; Usage = usage; FichierChoisi = fichier; Auto = auto;
                    Appliquer();
                };
            };
            return c;
        }

        // « À quoi sert ton PC ? » puis ses questions ; le profil est écrit à part, sans rien cocher dans Tweakium.
        static string ChoisirUsage()
        {
            string choix = null;
            var w = PageAccueil.FenetreUsage(delegate (string nom) { choix = nom; });
            if (w == null) { Journal.Ecrire("Aucun profil dans le catalogue.", "Erreur"); return null; }
            w.ShowDialog();
            if (choix == null) return null;
            try { return Profils.EnregistrerPourCle(choix, FichierUsage) ? choix : null; }
            catch (Exception e) { Journal.Ecrire("Profil non préparé : " + e.Message, "Erreur"); return null; }
        }

        static string ChoisirFichier()
        {
            var d = new Microsoft.Win32.OpenFileDialog();
            d.Filter = "Profil Tweakium (*.json)|*.json";
            d.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (d.ShowDialog(U.Fenetre) != true) return null;
            object p = null;
            try { p = J.Lire(J.LireFichier(d.FileName)); } catch { }
            if (p == null || J.S(p, "Outil") != "Tweakium")
            {
                U.Question("Ce fichier n'est pas un profil de Tweakium.", "Tweakium", MessageBoxButton.OK, MessageBoxImage.Warning);
                return null;
            }
            return d.FileName;
        }
    }
}
