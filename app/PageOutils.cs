using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Tweakium
{
    // Groupe de cartes ou de boutons (côte à côte, ou empilés), filtré par la recherche et par niveau.
    public class ElemCartes : Element
    {
        public class Entree
        {
            public string Texte, Niveau;      // Niveau null = visible seulement avec le filtre « Tous »
            public Func<FrameworkElement> Fabrique;
            public FrameworkElement Visuel;
            public bool Visible = true;
        }
        public List<Entree> Entrees = new List<Entree>();
        public bool EnPile;
        public Action Apres;                  // appelé une fois le groupe affiché (ex. : télécharger les icônes)

        public void Ajouter(string texte, string niveau, Func<FrameworkElement> fabrique)
        {
            Entrees.Add(new Entree { Texte = texte ?? "", Niveau = niveau, Fabrique = fabrique });
        }

        public bool Correspond(string q, string filtre)
        {
            bool un = false;
            foreach (var e in Entrees)
            {
                bool ok = (q.Length == 0 || e.Texte.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                          && (filtre == "Tous" || (e.Niveau != null && e.Niveau == filtre));
                e.Visible = ok;
                if (e.Visuel != null) e.Visuel.Visibility = ok ? Visibility.Visible : Visibility.Collapsed;
                if (ok) un = true;
            }
            return un;
        }

        protected override UIElement Construire()
        {
            Panel p = EnPile ? (Panel)new StackPanel() : new WrapPanel();
            foreach (var e in Entrees)
            {
                FrameworkElement v = null;
                try { v = e.Fabrique(); }
                catch (Exception ex) { Programme.Trace("Carte : " + ex.Message); }
                if (v == null) continue;
                e.Visuel = v;
                if (!e.Visible) v.Visibility = Visibility.Collapsed;
                p.Children.Add(v);
            }
            if (Apres != null) U.Plus_tard(Apres);
            return p;
        }
    }

    // ----- Page Outils : réglages du thème Outils, actions ponctuelles, sites officiels, raccourcis -----
    public class PageOutils : PageReglages
    {
        public PageOutils()
        {
            Cle = "Outils"; Titre = "Outils"; Glyphe = "EC7A";
            SousTitre = "Actions ponctuelles, sites officiels et raccourcis vers Windows. Rien ne s'ouvre : l'avancement s'affiche dans le journal en bas.";
        }

        protected override void Assembler()
        {
            // Réglages rangés dans Outils, s'il y en a. Les scripts d'Ultimate gardés ont leur bloc à eux, plus bas.
            RangerEnBlocs(Sections("Outils", Couleur));

            // Actions ponctuelles : lancées par le moteur (retrouvées par leur nom), sans fenêtre.
            var actions = new ElemCartes();
            foreach (var a in Cat.Actions.Where(x => !x.Nom.StartsWith(PageExplorateur.ActionIcones, StringComparison.OrdinalIgnoreCase)))   // icônes : page Explorateur Windows
            {
                var x = a;
                actions.Ajouter(x.Nom + " " + x.Info, x.Niveau, delegate { return CarteAction(x); });
            }
            AjouterBloc("Actions ponctuelles", "E756", actions);

            // Pour un jeu précis : scripts d'Ultimate qui demandent le programme visé (leurs questions s'affichent dans Tweakium).
            var jeu = Cat.Ultimate.Where(u => u.Theme == "Outils").OrderBy(u => u.Nom, StringComparer.CurrentCultureIgnoreCase).ToList();
            if (jeu.Count > 0)
            {
                var bj = new Bloc { Titre = new ElemTitreSection { Texte = "Pour un jeu précis", Fixe = "Tweakium te demande le programme visé, puis ne change que lui." } };
                foreach (var u in jeu) bj.Entrees.Add(new ElemScript(u));
                blocs.Add(bj);
            }

            // Sites officiels : juste des liens, rien n'est téléchargé par l'outil.
            var sites = new ElemCartes();
            foreach (var o in Cat.Outils.Where(x => Array.IndexOf(PageDiagnostic.SitesDeTest, x.Nom) < 0))   // outils de test : page Diagnostic
            {
                var x = o;
                sites.Ajouter(x.Nom + " " + x.Info + " " + x.Url, null, delegate { return CarteSite(x); });
            }
            sites.Apres = IconesSites.Telecharger;
            AjouterBloc("Sites officiels", "E774", sites);

            // Raccourcis vers les panneaux de Windows.
            var raccourcis = new ElemCartes();
            foreach (var q in Cat.Panneaux)
            {
                string nom = q.Nom;
                raccourcis.Ajouter(nom, null, delegate
                {
                    var b = U.Bouton(nom, delegate { Moteur.Appeler("Start-MoteurPanneau", Moteur.P("Nom", nom)); }, null, "E8A7");
                    b.Margin = new Thickness(0, 0, 8, 8);
                    return b;
                });
            }
            AjouterBloc("Raccourcis Windows", "E8A7", raccourcis);

            // L'outil lui-même.
            var outil = new ElemCartes();
            outil.Ajouter("Dossier du journal et de l'état", null, delegate { return BoutonOutil("Dossier du journal et de l'état", "E8B7", delegate { U.Explorer(Programme.Dossier); }); });
            outil.Ajouter("Créer un point de restauration", null, delegate { return BoutonOutil("Créer un point de restauration", "E81C", Operations.PointRestauration); });
            outil.Ajouter("Restauration du système", null, delegate { return BoutonOutil("Restauration du système", "E7A7", delegate { U.Lancer("rstrui.exe", null); }); });
            outil.Ajouter("Dossier des scripts Ultimate", null, delegate
            {
                return BoutonOutil("Dossier des scripts Ultimate", "E8B7", delegate
                {
                    Moteur.Appeler("Get-MoteurDossierUltimate", null, delegate (List<object> r)
                    {
                        string d = r.Count > 0 && r[0] != null ? r[0].ToString() : null;
                        if (!string.IsNullOrEmpty(d)) U.Explorer(d);
                        else Journal.Ecrire("Dossier des scripts Ultimate introuvable.", "Attention");
                    }, false);
                });
            });
            outil.Ajouter("Recharger les icônes des logiciels", null, delegate { return BoutonOutil("Recharger les icônes des logiciels", "E8B9", IconesSites.Retenter); });
            outil.Ajouter("winget est-il là ? Vérifier winget", null, delegate
            {
                return BoutonOutil("Vérifier winget", "E9CE", delegate
                {
                    string w = PageLogiciels.TrouverWinget();
                    if (w != null) Journal.Ecrire("winget trouvé : " + w, "OK");
                    else Journal.Ecrire("winget introuvable. Outils : « Installer ou réparer winget ».", "Attention");
                });
            });
            AjouterBloc("L'outil", "E90F", outil);

            // Ce qui n'est pas repris de Winaero Tweaker (pour information).
            if (Cat.WinaeroNonApplicables.Count > 0)
            {
                var winaero = new ElemCartes { EnPile = true };
                winaero.Ajouter(string.Join(" ", Cat.WinaeroNonApplicables) + " Winaero", null, delegate
                {
                    var c = U.Carte(new Thickness(0, 0, 0, 6), new Thickness(16, 12, 16, 12));
                    var sp = new StackPanel();
                    foreach (string l in Cat.WinaeroNonApplicables) sp.Children.Add(U.Texte("•  " + l, Coul.Sous, 12.5, new Thickness(0, 2, 0, 2)));
                    c.Child = sp;
                    return c;
                });
                AjouterBloc("Winaero Tweaker : non repris (sans effet sur Windows 11)", "E946", winaero);
            }
        }

        void AjouterBloc(string titre, string glyphe, ElemCartes contenu)
        {
            if (contenu.Entrees.Count == 0) return;
            var b = new Bloc { Titre = new ElemTitreSection { Texte = titre, Fixe = "" } };
            b.Entrees.Add(contenu);
            blocs.Add(b);
        }

        static FrameworkElement CarteAction(ActionP a)
        {
            string coul = Coul.Niveau(a.Niveau);
            var b = U.Bouton("Lancer", delegate { LancerAction(a); }, a.Niveau == "S" ? "BoutonAccent" : null, "E756");
            var c = CarteO.Creer("E756", coul, a.Nom, a.Info, b, new[] { Coul.NomNiveau(a.Niveau), coul });
            U.Survol(c.Carte);
            return c.Carte;
        }

        public static void LancerAction(ActionP a)
        {
            var image = a.Niveau == "C" ? MessageBoxImage.Stop : (a.Niveau == "A" ? MessageBoxImage.Warning : MessageBoxImage.Question);
            var r = U.Question(a.Nom + "\n\n" + a.Info + "\n\nLancer ? Rien ne s'ouvre : l'avancement s'affiche dans le journal en bas.", "Tweakium : " + Coul.NomNiveau(a.Niveau), MessageBoxButton.YesNo, image);
            if (r != MessageBoxResult.Yes) return;
            Moteur.Appeler("Start-MoteurAction", Moteur.P("Nom", a.Nom));
        }

        static FrameworkElement CarteSite(OutilSite o)
        {
            string url = o.Url;
            var b = U.Bouton("Ouvrir le site", delegate { U.Lien(url); }, null, "E8A7");
            var c = CarteO.Creer(string.IsNullOrEmpty(o.Glyphe) ? "E774" : o.Glyphe, Coul.Accent, o.Nom, o.Info, b, null);
            c.Icone.Child = IconesSites.Creer(url, string.IsNullOrEmpty(o.Glyphe) ? "E774" : o.Glyphe, 20);
            U.Survol(c.Carte);
            return c.Carte;
        }

        static FrameworkElement BoutonOutil(string texte, string glyphe, Action clic)
        {
            var b = U.Bouton(texte, clic, null, glyphe);
            b.Margin = new Thickness(0, 0, 8, 8);
            return b;
        }
    }
}
