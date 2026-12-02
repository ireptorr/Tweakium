// Tweakium : pages de réglages (une par thème) et page Services, lignes, packs, cases cochées,
// appliquer / annuler (le travail est fait par le moteur PowerShell, dans son fil).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Tweakium
{
    // ----- Ce qui est coché (gardé ici, pas dans les cases : les pages pas encore ouvertes sont à jour aussi) -----
    public static class Selection
    {
        public static readonly HashSet<string> Reglages = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public static readonly HashSet<string> Scripts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public static readonly HashSet<string> Logiciels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public static event Action Changee;
        public static void Signaler() { if (Changee != null) Changee(); }

        public static void Cocher(string id, bool oui) { if (oui) Reglages.Add(id); else Reglages.Remove(id); }

        // Coche ou décoche les réglages d'une page (« * » = toutes) selon un filtre.
        public static void Definir(string page, Func<Reglage, bool> filtre)
        {
            foreach (var t in Cat.DePage(page))
            {
                bool oui = filtre(t);
                if (oui && !Materiel.Visible(t)) oui = false;
                Cocher(t.Id, oui);
            }
            Signaler();
            if (FenetrePrincipale.Instance != null) FenetrePrincipale.Instance.ToutActualiser();
        }
        public static void ViderScripts(string page)
        {
            foreach (var u in Cat.Ultimate) if (page == "*" || u.Theme == page) Scripts.Remove(u.Fichier);
            Signaler();
            if (FenetrePrincipale.Instance != null) FenetrePrincipale.Instance.ToutActualiser();
        }
        public static List<Reglage> Cochees(string page) { return Cat.DePage(page).Where(t => Reglages.Contains(t.Id)).ToList(); }
        public static List<ScriptU> ScriptsCoches(string page) { return Cat.Ultimate.Where(u => Scripts.Contains(u.Fichier) && (page == "*" || u.Theme == page)).ToList(); }
    }

    // ----- Interrupteur avec son libellé (« Ne rien faire » / « Appliquer »…) -----
    public static class Interrupteur
    {
        public static CheckBox Creer(string eteint, string allume)
        {
            var c = new CheckBox();
            var lib = new TextBlock();
            lib.FontSize = 11.5; lib.Width = 92; lib.FontWeight = FontWeights.SemiBold; lib.TextWrapping = TextWrapping.NoWrap;
            lib.Text = eteint; lib.Foreground = Coul.P(Coul.Discret);
            c.Content = lib;
            c.Checked += delegate { lib.Text = allume; lib.Foreground = Coul.P(Coul.Lilas); };
            c.Unchecked += delegate { lib.Text = eteint; lib.Foreground = Coul.P(Coul.Discret); };
            c.Indeterminate += delegate { lib.Text = "En partie"; lib.Foreground = Coul.P(Coul.Lilas); };
            return c;
        }
    }

    // ----- Textes et étiquettes des réglages -----
    public static class Infos
    {
        public static readonly string[] NomsDemarrage = { "Démarrage du noyau", "Système", "Automatique", "Manuel", "Désactivé" };
        public static string Demarrage(int? v)
        {
            if (v == null) return "absent de ce Windows";
            return v.Value >= 0 && v.Value < NomsDemarrage.Length ? NomsDemarrage[v.Value] : v.Value.ToString();
        }

        // Étiquette affichée pour un état : texte, couleur, explication.
        public static string[] Etiquette(string s, Reglage t)
        {
            if (string.IsNullOrEmpty(s)) return null;
            if (t != null && t.EstService && !(Programme.Simulation && s == "Appliqué"))
            {
                if (s == "Appliqué") return new[] { "Coupé par l'outil", Coul.Accent, "Tweakium a coupé ce service. Le bouton ↶ de la ligne le remet comme avant." };
                if (s == "Déjà en place") return new[] { "Déjà réglé ainsi", Coul.Bleu, "Le démarrage de ce service est déjà réglé comme l'outil le ferait. Rien à faire." };
            }
            switch (s)
            {
                case "Appliqué":
                    if (Programme.Simulation) return new[] { "Simulé (rien écrit)", Coul.Orange, "Mode simulation : l'outil a fait semblant. Rien n'a été changé sur ton PC, et ça disparaît à la fermeture." };
                    return new[] { "Fait par l'outil", Coul.Accent, "Tweakium a fait ce réglage. Le bouton ↶ de la ligne remet exactement comme avant." };
                case "Déjà en place": return new[] { "Déjà actif", Coul.Bleu, "Windows est déjà réglé comme ça (de base, ou par un autre outil). Rien à faire." };
                case "Installée": return new[] { "Appli présente", Coul.Discret, "Cette appli est installée sur ton PC." };
                case "Absente": return new[] { "Déjà supprimée", Coul.Bleu, "Cette appli n'est pas (ou plus) installée. Rien à faire." };
                case "Absent": return new[] { "Absent de ce Windows", Coul.Discret, "Ce service n'existe pas sur ton Windows. Rien à faire." };
            }
            return null;
        }

        public static string TexteConfirmation(Reglage t)
        {
            string titre = t.Niveau == "C" ? "RISQUÉ" : "ATTENTION";
            string txt = "[" + titre + "]  " + t.Nom + "\n\n" + t.Description + "\n\nRisque : " + t.Risque;
            if (t.Irreversible) txt += "\n\nCe réglage NE PEUT PAS être annulé par l'outil (le point de restauration reste possible).";
            else txt += "\n\nAnnulable ensuite avec le bouton « Annuler ».";
            txt += "\n\nOui = l'appliquer     Non = le passer     Annuler = tout arrêter";
            return txt;
        }

        public static void DescriptionReglage(Reglage t, string glyphePage)
        {
            var pastilles = new List<string[]> { Detail.P(Coul.NomNiveau(t.Niveau), Coul.Niveau(t.Niveau)) };
            var et = Etiquette(Statuts.De(t.Id), t);
            if (et != null) pastilles.Add(Detail.P(et[0], et[1]));
            string extra = !string.IsNullOrEmpty(t.Theme) ? "Rangé dans : " + t.Theme + " › " + t.Section + "." : "Catégorie : " + t.Categorie + ".";
            foreach (var s in t.Services)
                extra += "\nService " + s.Nom + " : actuellement " + Demarrage(Reg.Entier(@"HKLM:\SYSTEM\CurrentControlSet\Services\" + s.Nom, "Start")) + ".";
            if (t.Presets.Count > 0) extra += "\nPreset : " + string.Join(", ", t.Presets.Select(p => p == "Recommande" ? "Recommandé" : p).ToArray()) + ".";
            if (t.Redemarrage) extra += "\nRedémarrage nécessaire.";
            if (t.Explorateur) extra += "\nL'explorateur redémarre (la barre des tâches clignote).";
            if (t.Irreversible) extra += "\nPAS D'ANNULATION par l'outil : seul le point de restauration permet de revenir.";
            else extra += "\nAnnulable avec le bouton ↶ de la ligne.";
            string inc = t.Incompatible;
            if (inc != null) extra += "\nPas pour ce PC : " + inc;
            Detail.Afficher(t.Nom, !string.IsNullOrEmpty(t.Theme) ? Cat.GlypheSection(t) : glyphePage, pastilles, t.Description, "Risque : " + t.Risque, extra);
            Detail.Apercu(Apercus.Creer(t.Id, 0));
        }

        public static void DescriptionUltimate(ScriptU u)
        {
            string extra = "Rangé dans : " + u.Theme + " › " + u.Section + ".\nFichier : Ultimate\\" + u.Fichier;
            if (!string.IsNullOrEmpty(u.Bloques)) extra += "\n\nTéléchargements bloqués (venaient du GitHub de l'auteur) : " + u.Bloques + ". Le script ouvre le site officiel à la place et s'arrête.";
            string texte = u.Description;
            if (!string.IsNullOrEmpty(u.Options)) texte += "\n\nMenu du script : " + u.Options;
            string risque = !string.IsNullOrEmpty(u.Annulation) ? "Pour revenir en arrière : " + u.Annulation : "";
            Detail.Afficher(u.Nom, "E756", new[] { Detail.P(Coul.NomNiveau(u.Niveau), Coul.Niveau(u.Niveau)), Detail.P("Script", Coul.Bleu) }, texte, risque, extra);
        }
    }

    // ----- Appliquer / annuler -----
    public static class Operations
    {
        // Appliquer ce qui est coché dans une page (« * » = partout) : questions d'abord, puis le moteur fait tout.
        public static void Appliquer(string page)
        {
            var liste = Selection.Cochees(page);
            var scripts = Selection.ScriptsCoches(page);
            if (liste.Count == 0 && scripts.Count == 0) { Journal.Ecrire("Coche au moins un réglage ou un script.", "Attention"); return; }
            int risques = liste.Count(t => t.Niveau != "S");
            string msg = "Appliquer " + liste.Count + " réglage(s)";
            if (scripts.Count > 0) msg += " et lancer " + scripts.Count + " script(s) Ultimate";
            msg += " ?\n\nUn point de restauration sera créé d'abord.\nLes réglages déjà appliqués par l'outil sont ignorés.";
            if (risques > 0) msg += "\n\n" + risques + " élément(s) orange ou rouge : je te demanderai pour chacun.";
            if (scripts.Count > 0) msg += "\n\nScripts (après les réglages, sans fenêtre ; leurs questions s'affichent dans Tweakium) :\n" + string.Join("\n", scripts.Select(u => "  •  " + u.Nom).ToArray());
            if (!U.Oui(msg)) return;

            // Chaque élément orange ou rouge est proposé un par un (Oui / Non / Annuler = tout arrêter).
            var aFaire = liste.Where(t => !Etat.Contient(t.Id) || t.Irreversible).ToList();
            if (liste.Count > 0 && aFaire.Count == 0 && scripts.Count == 0) { Journal.Ecrire("Rien de nouveau à appliquer.", "Attention"); return; }
            var retenus = new List<Reglage>();
            foreach (var t in aFaire)
            {
                if (t.Niveau == "A" || t.Niveau == "C")
                {
                    var r = U.Question(Infos.TexteConfirmation(t), "Tweakium : " + Coul.NomNiveau(t.Niveau), MessageBoxButton.YesNoCancel, t.Niveau == "C" ? MessageBoxImage.Stop : MessageBoxImage.Warning);
                    if (r == MessageBoxResult.Cancel || r == MessageBoxResult.None) { Journal.Ecrire("Arrêt demandé : rien n'a été modifié.", "Attention"); return; }
                    if (r != MessageBoxResult.Yes) { Journal.Ecrire("Passé (tu as répondu non) : " + t.Nom); continue; }
                }
                retenus.Add(t);
            }
            var scriptsRetenus = new List<ScriptU>();
            foreach (var u in scripts)
            {
                if (u.Niveau != "S")
                {
                    var r = U.Question(Coul.NomNiveau(u.Niveau) + " : lancer « " + u.Nom + " » ?\n\n" + u.Description, "Tweakium : script Ultimate", MessageBoxButton.YesNo, u.Niveau == "C" ? MessageBoxImage.Stop : MessageBoxImage.Warning);
                    if (r != MessageBoxResult.Yes) continue;
                }
                scriptsRetenus.Add(u);
            }
            if (retenus.Count == 0 && scriptsRetenus.Count == 0) { Journal.Ecrire("Rien à appliquer.", "Attention"); return; }
            string[] fichiers = scriptsRetenus.Select(u => u.Fichier).ToArray();
            foreach (var u in scriptsRetenus) Selection.Scripts.Remove(u.Fichier);
            Selection.Signaler();
            if (FenetrePrincipale.Instance != null) FenetrePrincipale.Instance.ToutActualiser();
            if (retenus.Count > 0)
            {
                Moteur.Appeler("Invoke-MoteurAppliquer", Moteur.P("Ids", retenus.Select(t => t.Id).ToArray()), delegate
                {
                    if (fichiers.Length > 0) Moteur.Appeler("Start-MoteurScripts", Moteur.P("Fichiers", fichiers, "PointRestauration", false));
                }, true);
            }
            else Moteur.Appeler("Start-MoteurScripts", Moteur.P("Fichiers", fichiers, "PointRestauration", true));
        }

        public static void AnnulerSelection(string page)
        {
            var liste = Selection.Cochees(page).Where(t => Etat.Contient(t.Id)).ToList();
            if (liste.Count == 0) { Journal.Ecrire("Aucun réglage coché n'a été appliqué par l'outil.", "Attention"); return; }
            if (!U.Oui("Annuler " + liste.Count + " réglage(s) et remettre les valeurs d'origine ?")) return;
            Moteur.Appeler("Undo-MoteurIds", Moteur.P("Ids", liste.Select(t => t.Id).ToArray()), null, true);
        }

        public static void AnnulerUn(Reglage t)
        {
            if (!U.Oui("Annuler « " + t.Nom + " » et remettre les valeurs d'origine ?")) return;
            Moteur.Appeler("Undo-MoteurIds", Moteur.P("Ids", new[] { t.Id }), null, true);
        }

        public static void ToutAnnuler()
        {
            var ids = Etat.Ids.Where(i => Cat.ParId.ContainsKey(i)).ToArray();
            if (ids.Length == 0) return;
            if (!U.Oui("Annuler les " + ids.Length + " réglage(s) appliqués par l'outil et remettre Windows comme avant ?", MessageBoxImage.Warning)) return;
            Moteur.Appeler("Undo-MoteurIds", Moteur.P("Ids", ids), null, true);
        }

        public static void PointRestauration() { Moteur.Appeler("New-PointRestauration", null); }

        public static void LancerUltimate(ScriptU u)
        {
            string msg = "";
            if (u.Niveau == "C") msg += "RISQUÉ\n\n"; else if (u.Niveau == "A") msg += "ATTENTION\n\n";
            msg += "Lancer « " + u.Nom + " » (Ultimate) ?\n\n" + u.Description;
            if (!string.IsNullOrEmpty(u.Options)) msg += "\n\nMenu : " + u.Options;
            if (!string.IsNullOrEmpty(u.Annulation)) msg += "\n\nPour revenir en arrière : " + u.Annulation;
            msg += "\n\nUn point de restauration est créé d'abord. Le script tourne sans fenêtre : son texte s'affiche dans le journal du bas, et ses questions dans une petite fenêtre de Tweakium (certains textes restent en anglais).";
            var icone = u.Niveau == "C" ? MessageBoxImage.Stop : (u.Niveau == "A" ? MessageBoxImage.Warning : MessageBoxImage.Question);
            if (U.Question(msg, "Tweakium : Ultimate", MessageBoxButton.YesNo, icone) != MessageBoxResult.Yes) return;
            Moteur.Appeler("Start-MoteurUltimate", Moteur.P("Fichier", u.Fichier));
        }

        public static void SiteUltimate(ScriptU u)
        {
            if (u.SiteUrl == "LOGICIELS")
            {
                FenetrePrincipale.Instance.Montrer("Logiciels");
                var p = FenetrePrincipale.Instance.PageDe("Logiciels");
                if (p != null && p.Recherche != null && !string.IsNullOrEmpty(u.SiteNom)) p.Recherche.Text = u.SiteNom;
                Journal.Ecrire("Ce logiciel s'installe depuis la page Logiciels (winget, source officielle).");
            }
            else U.Lien(u.SiteUrl);
        }
    }

    // ----- Ligne d'un réglage -----
    public class ElemReglage : Element
    {
        public Reglage T;
        public ElemPack Pack;
        public string GlyphePage;
        CheckBox caseC;
        Border statut, actuel, incompat;
        Button annuler;
        bool sync;

        public ElemReglage(Reglage t, string glyphePage) { T = t; GlyphePage = glyphePage; }
        public string Niveau { get { return T.Niveau; } }
        public bool Correspond(string q, string filtre)
        {
            return (q.Length == 0 || T.TexteRecherche.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                && (filtre == "Tous" || T.Niveau == filtre)
                && Materiel.Visible(T);
        }

        protected override UIElement Construire()
        {
            var carte = U.Carte();
            if (Pack != null) carte.Margin = new Thickness(28, 0, 0, 6);
            var g = U.Grille("Auto", "Auto", "*", "Auto", "Auto");
            bool service = T.EstService;
            caseC = service ? Interrupteur.Creer("Laisser", "Couper") : Interrupteur.Creer("Ne rien faire", "Appliquer");
            caseC.Margin = new Thickness(0, 0, 12, 0);
            caseC.ToolTip = service ? "Allumé = ce service sera coupé quand tu cliqueras sur Appliquer. Éteint = on n'y touche pas."
                                    : "Allumé = ce réglage sera fait quand tu cliqueras sur Appliquer. Éteint = on n'y touche pas.";
            caseC.Checked += delegate { Change(true); };
            caseC.Unchecked += delegate { Change(false); };
            var icone = U.Icone(Cat.GlypheSection(T), T.Niveau == "S" ? Coul.Neutre : Coul.Niveau(T.Niveau), 32, 16, 14);
            icone.Margin = new Thickness(0, 0, 12, 0);
            var textes = new StackPanel();
            textes.VerticalAlignment = VerticalAlignment.Center;
            textes.Children.Add(U.Gras(T.Nom, Coul.Texte, 13.5));
            textes.Children.Add(U.Texte(U.Resume(T.Description), Coul.Discret, 12, new Thickness(0, 2, 12, 0)));
            var pastilles = new WrapPanel();
            pastilles.Margin = new Thickness(0, 6, 0, 0);
            if (service)
            {
                actuel = U.Pastille("Maintenant : …", Coul.Discret);
                actuel.ToolTip = "État actuel de ce service sur ton PC (ce n'est pas un bouton).";
                pastilles.Children.Add(actuel);
            }
            statut = U.Pastille("Appliqué", Coul.Accent);
            statut.Visibility = Visibility.Collapsed;
            pastilles.Children.Add(statut);
            if (T.Recommande) pastilles.Children.Add(U.Pastille("Recommandé", Coul.Violet));
            if (Cat.AApercu(T.Id))
            {
                var pa = U.Pastille("Aperçu", Coul.Rose);
                pa.ToolTip = "Aperçu";
                ToolTipService.SetShowDuration(pa, 60000);
                string id = T.Id;
                pa.ToolTipOpening += delegate { var v = Apercus.Creer(id, 300); if (v != null) pa.ToolTip = v; };
                pastilles.Children.Add(pa);
            }
            foreach (string us in T.Usages) pastilles.Children.Add(U.Pastille(us, Coul.Bleu));
            pastilles.Children.Add(U.Pastille(Coul.NomNiveau(T.Niveau), Coul.Niveau(T.Niveau)));
            incompat = U.Pastille("Pas pour ce PC", Coul.Discret);
            incompat.Visibility = Visibility.Collapsed;
            pastilles.Children.Add(incompat);
            textes.Children.Add(pastilles);
            annuler = U.BoutonIcone("E7A7", "Annuler ce réglage (remettre les valeurs d'origine)", delegate { Operations.AnnulerUn(T); });
            annuler.Margin = new Thickness(4, 0, 0, 0);
            U.Cellule(g, caseC, 0); U.Cellule(g, icone, 1); U.Cellule(g, textes, 2); U.Cellule(g, annuler, 4);
            carte.Child = g;
            carte.MouseEnter += delegate { carte.Background = Coul.P(Coul.Survol); Detail.Demander(delegate { Infos.DescriptionReglage(T, GlyphePage); }); };
            carte.MouseLeave += delegate { carte.Background = Coul.P(Coul.Carte); };
            carte.MouseLeftButtonUp += delegate { if (caseC.IsEnabled) caseC.IsChecked = caseC.IsChecked != true; };
            return carte;
        }

        void Change(bool oui)
        {
            if (sync) return;
            Selection.Cocher(T.Id, oui);
            if (Pack != null) Pack.ActualiserSiConstruit();
            Selection.Signaler();
        }

        public override void Actualiser()
        {
            sync = true;
            try { caseC.IsChecked = Selection.Reglages.Contains(T.Id); }
            finally { sync = false; }
            string s = Statuts.De(T.Id);
            var et = Infos.Etiquette(s, T);
            if (et != null)
            {
                U.MajPastille(statut, et[0], et[1]);
                statut.ToolTip = et[2];
                statut.Visibility = Visibility.Visible;
            }
            else statut.Visibility = Visibility.Collapsed;
            if (actuel != null && T.Services.Count > 0)
            {
                InfoService ea;
                if (Statuts.ServicesActuels.TryGetValue(T.Services[0].Nom, out ea))
                {
                    U.MajPastille(actuel, ea.Etat, ea.Couleur);
                    actuel.ToolTip = ea.Aide;
                }
            }
            annuler.IsEnabled = Etat.Contient(T.Id);
            annuler.Visibility = T.Irreversible ? Visibility.Hidden : Visibility.Visible;
            string inc = T.Incompatible;
            incompat.Visibility = inc != null ? Visibility.Visible : Visibility.Collapsed;
            incompat.ToolTip = inc;
        }
    }

    // ----- Pack : les réglages sûrs d'une section en un seul interrupteur, qu'on peut déplier -----
    public class ElemPack : Element
    {
        public string Section;
        public List<ElemReglage> Membres = new List<ElemReglage>();
        public bool Ouvert;
        public PageReglages Page;
        CheckBox caseC;
        Border info;
        Button fleche;
        bool sync;

        public string Titre { get { return "Pack sûr : " + Section; } }
        IEnumerable<ElemReglage> Actifs { get { return Membres.Where(m => Materiel.Visible(m.T)); } }

        protected override UIElement Construire()
        {
            var carte = U.Carte();
            var g = U.Grille("Auto", "Auto", "*", "Auto");
            caseC = Interrupteur.Creer("Ne rien faire", "Appliquer tout");
            caseC.Margin = new Thickness(0, 0, 12, 0);
            caseC.ToolTip = "Allumé = tous les réglages de ce pack seront faits quand tu cliqueras sur Appliquer.";
            caseC.Click += delegate
            {
                if (sync) return;
                bool oui = caseC.IsChecked == true;
                foreach (var m in Actifs) { Selection.Cocher(m.T.Id, oui); m.ActualiserSiConstruit(); }
                Actualiser();
                Selection.Signaler();
            };
            var icone = U.Icone("E8F1", Coul.Neutre, 32, 16, 14);
            icone.Margin = new Thickness(0, 0, 12, 0);
            var textes = new StackPanel();
            textes.VerticalAlignment = VerticalAlignment.Center;
            textes.Children.Add(U.Gras(Titre, Coul.Texte, 13.5));
            string noms = string.Join(", ", Membres.Take(3).Select(m => m.T.Nom).ToArray());
            if (Membres.Count > 3) noms += " et " + (Membres.Count - 3) + " autres";
            var resume = U.Texte(noms, Coul.Discret, 12, new Thickness(0, 2, 12, 0));
            resume.TextTrimming = TextTrimming.CharacterEllipsis;
            resume.TextWrapping = TextWrapping.NoWrap;
            textes.Children.Add(resume);
            var bas = new WrapPanel();
            bas.Margin = new Thickness(0, 6, 0, 0);
            info = U.Pastille(Membres.Count + " réglages", Coul.Vert);
            bas.Children.Add(info);
            textes.Children.Add(bas);
            fleche = U.BoutonIcone(Ouvert ? "E70E" : "E70D", "Voir les réglages du pack un par un", Basculer);
            U.Cellule(g, caseC, 0); U.Cellule(g, icone, 1); U.Cellule(g, textes, 2); U.Cellule(g, fleche, 3);
            carte.Child = g;
            carte.MouseEnter += delegate
            {
                carte.Background = Coul.P(Coul.Survol);
                string liste = string.Join("\n", Membres.Select(m => "•  " + m.T.Nom).ToArray());
                Detail.Demander(delegate
                {
                    Detail.Afficher(Titre, "E8F1", new[] { Detail.P("Sûr", Coul.Vert) },
                        "Les réglages sans risque de cette section, en un seul interrupteur. Clique sur la ligne pour les voir un par un et en retirer si tu veux.\n\n" + liste,
                        "", "Chaque réglage reste annulable un par un.");
                });
            };
            carte.MouseLeave += delegate { carte.Background = Coul.P(Coul.Carte); };
            carte.MouseLeftButtonUp += delegate { Basculer(); };
            return carte;
        }

        public void Basculer()
        {
            Ouvert = !Ouvert;
            if (fleche != null) fleche.Content = U.Chr(Ouvert ? "E70E" : "E70D");
            if (Page != null) Page.Filtrer(false);
        }

        public override void Actualiser()
        {
            var actifs = Actifs.ToList();
            int n = actifs.Count(m => Selection.Reglages.Contains(m.T.Id));
            sync = true;
            try
            {
                if (n == 0) caseC.IsChecked = false;
                else if (n == actifs.Count) caseC.IsChecked = true;
                else caseC.IsChecked = null;
            }
            finally { sync = false; }
            U.MajPastille(info, n == 0 ? actifs.Count + " réglages" : n + " / " + actifs.Count + " cochés", Coul.Vert);
        }
    }

    // ----- Ligne d'un script Ultimate -----
    public class ElemUltimate : Element
    {
        public ScriptU S;
        CheckBox caseC;
        bool sync;
        public ElemUltimate(ScriptU u) { S = u; }
        public string TexteRecherche { get { return S.Nom + " " + S.Description + " " + S.Fichier + " Ultimate script"; } }
        public bool Correspond(string q, string filtre)
        {
            return (q.Length == 0 || TexteRecherche.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) && (filtre == "Tous" || S.Niveau == filtre);
        }

        protected override UIElement Construire()
        {
            var carte = U.Carte();
            var g = U.Grille("Auto", "Auto", "*", "Auto", "Auto");
            caseC = Interrupteur.Creer("Ne pas lancer", "Lancer");
            caseC.Margin = new Thickness(0, 0, 12, 0);
            caseC.ToolTip = "Allumé = ce script sera lancé quand tu cliqueras sur Appliquer (ou clique « Lancer » pour le lancer tout de suite)";
            caseC.Checked += delegate { if (!sync) { Selection.Scripts.Add(S.Fichier); Selection.Signaler(); } };
            caseC.Unchecked += delegate { if (!sync) { Selection.Scripts.Remove(S.Fichier); Selection.Signaler(); } };
            var icone = U.Icone("E756", Coul.Script, 32, 16, 14);
            icone.Margin = new Thickness(0, 0, 12, 0);
            icone.ToolTip = "Script : s'ouvre dans sa propre fenêtre avec son menu";
            var textes = new StackPanel();
            textes.VerticalAlignment = VerticalAlignment.Center;
            textes.Children.Add(U.Gras(S.Nom, Coul.Texte, 13.5));
            textes.Children.Add(U.Texte(U.Resume(S.Description), Coul.Discret, 12, new Thickness(0, 2, 12, 0)));
            var pastilles = new WrapPanel();
            pastilles.Margin = new Thickness(0, 6, 0, 0);
            pastilles.Children.Add(U.Pastille("Script", Coul.Script));
            pastilles.Children.Add(U.Pastille(Coul.NomNiveau(S.Niveau), Coul.Niveau(S.Niveau)));
            textes.Children.Add(pastilles);
            var boutons = U.Pile(Orientation.Horizontal);
            boutons.VerticalAlignment = VerticalAlignment.Center;
            if (!string.IsNullOrEmpty(S.SiteUrl))
                boutons.Children.Add(U.BoutonIcone("E8A7", S.SiteUrl == "LOGICIELS" ? "Voir dans Logiciels" : "Ouvrir le site officiel", delegate { Operations.SiteUltimate(S); }));
            if (!S.SiteSeul)
            {
                var b = U.Bouton("Lancer", delegate { Operations.LancerUltimate(S); }, null, "E768");
                b.Padding = new Thickness(12, 5, 12, 5);
                b.Margin = new Thickness(6, 0, 0, 0);
                boutons.Children.Add(b);
            }
            else
            {
                caseC.IsEnabled = false;
                caseC.ToolTip = "Ce script ouvre seulement un site officiel : utilise le bouton à droite.";
            }
            U.Cellule(g, caseC, 0); U.Cellule(g, icone, 1); U.Cellule(g, textes, 2); U.Cellule(g, boutons, 4);
            carte.Child = g;
            carte.MouseEnter += delegate { carte.Background = Coul.P(Coul.Survol); Detail.Demander(delegate { Infos.DescriptionUltimate(S); }); };
            carte.MouseLeave += delegate { carte.Background = Coul.P(Coul.Carte); };
            return carte;
        }

        public override void Actualiser()
        {
            sync = true;
            try { caseC.IsChecked = Selection.Scripts.Contains(S.Fichier); } finally { sync = false; }
        }
    }

    // ----- Service indispensable (affiché pour information, jamais modifiable) -----
    public class ElemGarde : Element
    {
        public ServiceGarde S;
        public ElemGarde(ServiceGarde s) { S = s; }
        public bool Correspond(string q, string filtre)
        {
            return (q.Length == 0 || (S.Affiche + " " + S.Nom + " " + S.Description).IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) && (filtre == "Tous" || filtre == "C");
        }
        protected override UIElement Construire()
        {
            var carte = U.Carte();
            var g = U.Grille("Auto", "*", "Auto");
            var ic = new Border();
            ic.Width = 40; ic.Margin = new Thickness(0, 0, 14, 0);
            var gl = U.Glyphe("E72E", 14, Coul.Discret);
            gl.HorizontalAlignment = HorizontalAlignment.Center;
            ic.Child = gl;
            var textes = new StackPanel();
            textes.Children.Add(U.Gras(S.Affiche + "  (" + S.Nom + ")", Coul.Sous, 13.5));
            textes.Children.Add(U.Texte(U.Resume(S.Description, 140), Coul.Discret, 12, new Thickness(0, 2, 12, 0)));
            U.Cellule(g, ic, 0); U.Cellule(g, textes, 1); U.Cellule(g, U.Pastille("À garder", Coul.Rouge), 2);
            carte.Child = g;
            carte.MouseEnter += delegate
            {
                carte.Background = Coul.P(Coul.Survol);
                Detail.Demander(delegate
                {
                    string etat = Infos.Demarrage(Reg.Entier(@"HKLM:\SYSTEM\CurrentControlSet\Services\" + S.Nom, "Start"));
                    Detail.Afficher(S.Affiche + "  (" + S.Nom + ")", "E72E", new[] { Detail.P("À garder", Coul.Rouge) }, S.Description,
                        "Ce service n'est pas proposé : le couper casse une fonction importante de Windows (d'autres outils le font quand même).\nCe que ça casse : " + S.Casse,
                        "Actuellement : " + etat + ".");
                });
            };
            carte.MouseLeave += delegate { carte.Background = Coul.P(Coul.Carte); };
            return carte;
        }
    }

    // ----- Page de réglages (liste virtualisée, rangée en sections) -----
    public abstract class PageReglages : Page
    {
        protected class Bloc { public ElemSection Titre; public List<Element> Entrees = new List<Element>(); }
        protected List<Element> tete = new List<Element>();
        protected List<Bloc> blocs = new List<Bloc>();
        protected List<Element> tous = new List<Element>();

        protected PageReglages() { Virtuelle = true; AvecRecherche = true; AvecFiltres = true; }

        // Menu de gauche : nombre de réglages de cette page faits par Tweakium (rien si aucun).
        public override string NombreActuel()
        {
            var l = Cle == "Services" ? (IEnumerable<Reglage>)Cat.Services : Cat.DePage(Cle);
            int n = l.Count(t => Etat.Contient(t.Id));
            return n > 0 ? n.ToString() : "";
        }
        public override string InfoNombre(string n) { return n + (Cle == "Services" ? " service(s) coupé(s)" : " réglage(s) appliqué(s)") + " par Tweakium sur cette page"; }

        protected abstract void Assembler();   // remplit tete et blocs

        protected override void Remplir()
        {
            Reassembler();
            Boutons_();
        }
        protected virtual void Boutons_() { }

        void Reassembler()
        {
            tete.Clear(); blocs.Clear();
            Assembler();
            tous = new List<Element>();
            foreach (var b in blocs)
                foreach (var e in b.Entrees)
                {
                    tous.Add(e);
                    var pk = e as ElemPack;
                    if (pk != null) tous.AddRange(pk.Membres.Cast<Element>());
                }
            Filtrer(true);
        }

        // Liste affichée : recherche, niveau, matériel ; un pack fermé cache ses réglages (sauf pendant une recherche).
        public void Filtrer(bool haut)
        {
            string q = TexteRecherche;
            var liste = new List<Element>(tete);
            foreach (var b in blocs)
            {
                var items = new List<Element>();
                foreach (var e in b.Entrees)
                {
                    var pk = e as ElemPack;
                    if (pk != null)
                    {
                        var ok = pk.Membres.Where(m => m.Correspond(q, Filtre)).ToList();
                        if (ok.Count == 0) continue;
                        items.Add(pk);
                        if (pk.Ouvert || q.Length > 0) items.AddRange(ok.Cast<Element>());
                        continue;
                    }
                    var r = e as ElemReglage;
                    if (r != null) { if (r.Correspond(q, Filtre)) items.Add(r); continue; }
                    var u = e as ElemUltimate;
                    if (u != null) { if (u.Correspond(q, Filtre)) items.Add(u); continue; }
                    var gd = e as ElemGarde;
                    if (gd != null) { if (gd.Correspond(q, Filtre)) items.Add(gd); continue; }
                    var ca = e as ElemCartes;
                    if (ca != null) { if (ca.Correspond(q, Filtre)) items.Add(ca); continue; }
                    items.Add(e);
                }
                if (items.Count == 0) continue;
                if (b.Titre != null) liste.Add(b.Titre);
                liste.AddRange(items);
            }
            Elements.Remplacer(liste);
            if (haut)
            {
                var sv = ListeVirtuelle.Defilement(ListeV);
                if (sv != null) sv.ScrollToTop();
            }
        }

        public override void QuandFiltre() { Filtrer(true); }
        public override void QuandMateriel() { Reassembler(); }
        public override void Actualiser() { foreach (var e in tous) e.ActualiserSiConstruit(); }

        public override void MajCompteur()
        {
            int n = 0, risques = 0;
            foreach (var e in tous)
            {
                var r = e as ElemReglage;
                if (r != null && Selection.Reglages.Contains(r.T.Id)) { n++; if (r.T.Niveau != "S") risques++; }
                var u = e as ElemUltimate;
                if (u != null && Selection.Scripts.Contains(u.S.Fichier)) { n++; if (u.S.Niveau != "S") risques++; }
            }
            Compteur.Text = n == 0 ? "Rien de sélectionné"
                : risques > 0 ? n + " sélectionné(s), dont " + risques + " orange ou rouge (confirmation pour chacun)"
                : n + " sélectionné(s)";
        }

        // Boutons du bas communs aux pages de réglages.
        protected void BarreReglages(params Button[] extras)
        {
            foreach (var b in extras) AjouterBouton(b);
            AjouterBouton(U.Bouton("Tout décocher", delegate { Selection.Definir(Cle, t => false); Selection.ViderScripts(Cle); }, null, "E894"));
            AjouterBouton(U.Bouton("Annuler la sélection", delegate { Operations.AnnulerSelection(Cle); }, "BoutonDanger", "E7A7"));
            AjouterBouton(U.Bouton("Appliquer la sélection", delegate { Operations.Appliquer(Cle); }, "BoutonAccent", "E73E"));
        }

        // Sections d'un thème avec packs, réglages et scripts (aussi utilisé par la page Outils).
        public static List<Element> Sections(string cle, string glyphePage, bool packs, PageReglages page, List<ElemSection> titres)
        {
            var res = new List<Element>();
            var sections = new List<SectionT>();
            var th = Cat.Theme(cle);
            if (th != null) sections.AddRange(th.Sections);
            else if (cle == "Outils") sections.AddRange(Cat.SectionsOutils);
            var reglages = Cat.DePage(cle).ToList();
            var scripts = Cat.Ultimate.Where(u => u.Theme == cle).OrderBy(u => Coul.OrdreNiveau(u.Niveau)).ThenBy(u => u.Nom, StringComparer.CurrentCultureIgnoreCase).ToList();
            foreach (string s in reglages.Select(t => t.Section).Concat(scripts.Select(u => u.Section)))
                if (!sections.Any(x => x.Nom == s)) sections.Add(new SectionT { Nom = s, Glyphe = "E713" });
            foreach (var sec in sections)
            {
                var r = reglages.Where(t => t.Section == sec.Nom)
                                .OrderBy(t => Coul.OrdreNiveau(t.Niveau)).ThenBy(t => t.Recommande ? 0 : 1).ThenBy(t => t.Nom, StringComparer.CurrentCultureIgnoreCase).ToList();
                var u = scripts.Where(x => x.Section == sec.Nom).ToList();
                if (r.Count + u.Count == 0) continue;
                var titre = new ElemSection(sec.Nom + "  ·  " + (r.Count + u.Count), sec.Glyphe);
                if (titres != null) titres.Add(titre);
                res.Add(titre);
                if (packs)
                {
                    var surs = r.Where(t => t.Niveau == "S" && !t.Irreversible && !t.Console && t.Incompatible == null).ToList();
                    if (surs.Count >= 3)
                    {
                        var pk = new ElemPack { Section = sec.Nom, Page = page };
                        foreach (var t in surs) pk.Membres.Add(new ElemReglage(t, glyphePage) { Pack = pk });
                        res.Add(pk);
                        r = r.Where(t => !surs.Contains(t)).ToList();
                    }
                }
                foreach (var t in r) res.Add(new ElemReglage(t, glyphePage));
                foreach (var x in u) res.Add(new ElemUltimate(x));
            }
            return res;
        }

        // Range une suite « titre, éléments, titre, éléments… » en blocs.
        protected void RangerEnBlocs(List<Element> suite)
        {
            Bloc b = null;
            foreach (var e in suite)
            {
                var s = e as ElemSection;
                if (s != null) { b = new Bloc { Titre = s }; blocs.Add(b); continue; }
                if (b == null) { b = new Bloc(); blocs.Add(b); }
                b.Entrees.Add(e);
            }
        }
    }

    public class PageTheme : PageReglages
    {
        public PageTheme(ThemeT th)
        {
            Cle = th.Nom; Titre = th.Nom; SousTitre = th.Intro; Glyphe = th.Glyphe;
            Nombre = (Cat.DePage(th.Nom).Count() + Cat.Ultimate.Count(u => u.Theme == th.Nom)).ToString();
        }
        protected override void Assembler()
        {
            tete.Add(new ElemAide(Cat.AideReglages));
            RangerEnBlocs(Sections(Cle, Glyphe, true, this, null));
        }
        protected override void Boutons_()
        {
            BarreReglages(
                U.Bouton("Cocher les sûrs", delegate { Selection.Definir(Cle, t => t.Niveau == "S"); }, null, "E8FB"),
                U.Bouton("Cocher le recommandé", delegate { Selection.Definir(Cle, t => t.Recommande); }, null, "E734"));
        }
    }

    public class PageServices : PageReglages
    {
        public PageServices()
        {
            Cle = "Services"; Titre = "Services"; Glyphe = "E770";
            SousTitre = "Seulement les services qu'on peut couper sans casser Windows. Ceux à garder sont à la fin.";
            Nombre = Cat.Services.Count.ToString();
        }
        protected override void Assembler()
        {
            tete.Add(new ElemAide(Cat.AideServices));
            var b1 = new Bloc { Titre = new ElemSection("Sans risque pour toi", "E8FB") };
            foreach (var t in Cat.Services.Where(x => x.Niveau == "S")) b1.Entrees.Add(new ElemReglage(t, Glyphe));
            var b2 = new Bloc { Titre = new ElemSection("À couper seulement si tu n'utilises pas ce qui est décrit", "E7BA") };
            foreach (var t in Cat.Services.Where(x => x.Niveau != "S")) b2.Entrees.Add(new ElemReglage(t, Glyphe));
            var b3 = new Bloc { Titre = new ElemSection("À garder : ne pas couper", "E72E") };
            foreach (var s in Cat.AGarder) b3.Entrees.Add(new ElemGarde(s));
            blocs.Add(b1); blocs.Add(b2); blocs.Add(b3);
        }
        protected override void Boutons_()
        {
            BarreReglages(U.Bouton("Cocher les sûrs", delegate { Selection.Definir("Services", t => t.Niveau == "S"); }, null, "E8FB"));
        }
    }
}
