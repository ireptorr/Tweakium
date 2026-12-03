// Tweakium : pages de réglages (une par thème) et page Services. Interrupteurs directs : allumé = fait
// tout de suite, éteint = remis comme avant (le travail est fait par le moteur PowerShell, dans son fil).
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

        // Question posée avant d'allumer un réglage orange, rouge, définitif ou qui ne sert pas sur ce PC.
        public static string TexteDirect(Reglage t)
        {
            string inc = t.Incompatible;
            string txt = "« " + t.Nom + " »\n\n" + t.Description + "\n\nLe risque : " + (string.IsNullOrEmpty(t.Risque) ? "aucun connu." : t.Risque);
            if (inc != null) txt += "\n\nPas pour ce PC : " + inc;
            if (t.Irreversible) txt += "\n\nCe réglage NE S'ANNULE PAS avec l'interrupteur. Seul le point de restauration permet de revenir.";
            else txt += "\n\nPour revenir en arrière : éteins l'interrupteur.";
            return txt + "\n\nLe faire maintenant ?";
        }

        // Contenu de « Détails » : ce que ça change, le risque, comment revenir en arrière (et l'aperçu s'il y en a un).
        public static UIElement Details(Reglage t)
        {
            var sp = new StackPanel();
            var g = U.Grille("*", "*", "*");
            string change = t.Description ?? "";
            if (t.Redemarrage) change += "\nIl faut redémarrer le PC pour que ce soit pris en compte.";
            if (t.Explorateur) change += "\nLa barre des tâches clignote un instant (l'explorateur redémarre).";
            foreach (var sv in t.Services)
                change += "\nService " + sv.Nom + " : " + Demarrage(Reg.Entier(@"HKLM:\SYSTEM\CurrentControlSet\Services\" + sv.Nom, "Start")) + " en ce moment.";
            string risque = string.IsNullOrEmpty(t.Risque) ? "Aucun connu." : t.Risque;
            if (t.Usages != null && t.Usages.Count > 0) risque += "\nÀ éviter si tu utilises : " + string.Join(", ", t.Usages.ToArray()) + ".";
            string inc = t.Incompatible;
            if (inc != null) risque += "\nPas pour ce PC : " + inc;
            string retour;
            if (t.Irreversible) retour = "Pas d'annulation par Tweakium : seul le point de restauration, créé juste avant, permet de revenir.";
            else if (Statuts.De(t.Id) == "Déjà en place") retour = "Windows était déjà réglé ainsi : Tweakium n'y a pas touché, il n'y a rien à annuler.";
            else if (t.EstService) retour = "Éteins l'interrupteur : le service retrouve son démarrage d'avant.";
            else retour = "Éteins l'interrupteur : Tweakium remet exactement les valeurs d'avant.";
            U.Cellule(g, Colonne(t.EstService ? "Ce que ça coupe" : "Ce que ça change", change), 0);
            U.Cellule(g, Colonne("Le risque", risque), 1);
            U.Cellule(g, Colonne("Revenir en arrière", retour), 2);
            sp.Children.Add(g);
            if (Cat.AApercu(t.Id))
            {
                var a = Apercus.Creer(t.Id, 0);
                if (a != null)
                {
                    var cadre = new Border();
                    cadre.MaxWidth = 520;
                    cadre.HorizontalAlignment = HorizontalAlignment.Left;
                    cadre.Margin = new Thickness(0, 10, 0, 0);
                    cadre.Child = a;
                    sp.Children.Add(cadre);
                }
            }
            return sp;
        }

        public static UIElement DetailsScript(ScriptU u)
        {
            var g = U.Grille("*", "*", "*");
            string fait = u.Description ?? "";
            if (!string.IsNullOrEmpty(u.Options)) fait += "\nSon menu : " + u.Options;
            string risque = u.Niveau == "C" ? "Risqué : je te demande avant, et un point de restauration est créé d'abord."
                          : u.Niveau == "A" ? "Prudence : lis bien ce qu'il fait. Je te demande avant de le lancer."
                          : "Aucun connu. Un point de restauration est créé d'abord.";
            if (!string.IsNullOrEmpty(u.Bloques)) risque += "\nTéléchargements bloqués (ils venaient du GitHub de l'auteur) : " + u.Bloques + ". Le script ouvre le site officiel à la place.";
            string retour = !string.IsNullOrEmpty(u.Annulation) ? u.Annulation : "Le script ne propose pas de retour : le point de restauration créé avant le permet.";
            U.Cellule(g, Colonne("Ce que ça fait", fait), 0);
            U.Cellule(g, Colonne("Le risque", risque), 1);
            U.Cellule(g, Colonne("Revenir en arrière", retour), 2);
            return g;
        }

        static UIElement Colonne(string titre, string texte)
        {
            var sp = new StackPanel();
            sp.Margin = new Thickness(0, 0, 20, 0);
            var t = U.Gras(titre, Coul.Sous, 12);
            t.Margin = new Thickness(0, 0, 0, 4);
            sp.Children.Add(t);
            var x = U.Texte(texte, Coul.Neutre, 13.5);
            x.LineHeight = 19.5;
            sp.Children.Add(x);
            return sp;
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
            string msg = "Appliquer " + U.Pluriel(liste.Count, "réglage", "réglages");
            if (scripts.Count > 0) msg += " et lancer " + U.Pluriel(scripts.Count, "script", "scripts");
            msg += " ?\n\nUn point de restauration sera créé d'abord.\nLes réglages déjà appliqués par l'outil sont ignorés.";
            if (risques > 0) msg += "\n\n" + (risques > 1 ? risques + " sont orange ou rouges : je te demanderai pour chacun." : "1 est orange ou rouge : je te le demanderai.");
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
            if (!U.Oui("Annuler " + U.Pluriel(liste.Count, "réglage", "réglages") + " et remettre les valeurs d'origine ?")) return;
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
            if (!U.Oui((ids.Length > 1 ? "Annuler les " + ids.Length + " réglages faits" : "Annuler le réglage fait") + " par Tweakium et remettre Windows comme avant ?\n\nChaque valeur d'origine est remise exactement. Les applis supprimées ne reviennent pas (réinstalle-les depuis le Store).", MessageBoxImage.Warning)) return;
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

    // ----- Interrupteurs directs : allumé = fait tout de suite sur le PC, éteint = remis comme avant -----
    public static class Direct
    {
        public static readonly HashSet<string> EnCours = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public static readonly HashSet<string> Definitifs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);   // faits pendant cette session, sans annulation possible
        static bool pointFait;

        public static IEnumerable<Reglage> DeLaPage(string cle) { return cle == "Services" ? (IEnumerable<Reglage>)Cat.Services : Cat.DePage(cle); }

        // État réel du PC : fait par Tweakium, ou déjà réglé ainsi (Windows, un autre outil, appli absente).
        public static bool Allume(Reglage t)
        {
            if (Etat.Contient(t.Id) || Definitifs.Contains(t.Id)) return true;
            string s = Statuts.De(t.Id);
            return s == "Déjà en place" || s == "Absente";
        }

        // Raison pour laquelle l'interrupteur ne peut pas bouger (null = il peut).
        public static string Bloque(Reglage t)
        {
            if (EnCours.Contains(t.Id)) return "Tweakium s'en occupe…";
            if (Etat.Contient(t.Id)) return null;
            if (Definitifs.Contains(t.Id)) return "Fait pour de bon : ce réglage ne s'annule pas avec l'interrupteur (le point de restauration le permet).";
            string s = Statuts.De(t.Id);
            if (s == "Déjà en place") return t.EstService ? "Ce service est déjà réglé ainsi : rien à faire ni à annuler." : "Windows est déjà réglé ainsi (de base ou par un autre outil) : rien à faire ni à annuler.";
            if (s == "Absente") return "Cette appli n'est pas (ou plus) sur ton PC : rien à faire.";
            if (s == "Absent") return "Ce service n'existe pas sur ton Windows : rien à faire.";
            return null;
        }

        // « Tout le vert » d'une page : sans risque, annulable, utile sur ce PC, sans usage à protéger, pas encore fait.
        public static List<Reglage> Verts(string cle)
        {
            return DeLaPage(cle).Where(t => t.Niveau == "S" && !t.Irreversible && !t.Console && (t.Usages == null || t.Usages.Count == 0)
                                            && t.Incompatible == null && Materiel.Visible(t) && !Allume(t) && !EnCours.Contains(t.Id)).ToList();
        }

        public static void Basculer(Reglage t, bool allumer, string couleur)
        {
            if (t == null || EnCours.Contains(t.Id)) return;
            if (allumer)
            {
                if (Allume(t) || !Confirmer(t)) return;
                Lancer(new List<Reglage> { t }, true, couleur, null);
            }
            else
            {
                if (!Etat.Contient(t.Id)) return;
                Lancer(new List<Reglage> { t }, false, couleur, null);
            }
        }

        // Orange, rouge, définitif ou « pas pour ce PC » : je demande avant. Vert : c'est fait tout de suite.
        static bool Confirmer(Reglage t)
        {
            if (t.Niveau == "S" && !t.Irreversible && t.Incompatible == null) return true;
            var icone = t.Niveau == "C" ? MessageBoxImage.Stop : MessageBoxImage.Warning;
            return U.Question(Infos.TexteDirect(t), "Tweakium : " + Coul.NomNiveau(t.Niveau), MessageBoxButton.YesNo, icone) == MessageBoxResult.Yes;
        }

        public static void ToutActiver(string cle, string couleur)
        {
            var l = Verts(cle);
            if (l.Count == 0) { Toast.Montrer("Tout le vert de cette page est déjà activé.", null, couleur, true); return; }
            Lancer(l, true, couleur, "tous");
        }

        public static void RemettreCommeAvant(string cle, string couleur)
        {
            var l = DeLaPage(cle).Where(t => Etat.Contient(t.Id) && !EnCours.Contains(t.Id)).ToList();
            if (l.Count == 0) return;
            bool svc = cle == "Services";
            string quoi = svc ? U.Pluriel(l.Count, "service coupé", "services coupés") : U.Pluriel(l.Count, "réglage fait", "réglages faits");
            if (!U.Oui("Remettre comme avant les " + quoi + " par Tweakium sur cette page ?\n\nChaque valeur d'origine est remise exactement.")) return;
            Lancer(l, false, couleur, "tous");
        }

        static void Lancer(List<Reglage> liste, bool allumer, string couleur, string groupe)
        {
            var ids = liste.Select(t => t.Id).ToArray();
            if (ids.Length == 0) return;
            foreach (string id in ids) EnCours.Add(id);
            Actualiser();
            if (allumer && !pointFait) Toast.Montrer("Je crée d'abord un point de restauration (une seule fois par session), puis j'applique…", null, couleur, true);
            Moteur.Appeler(allumer ? "Invoke-MoteurDirect" : "Undo-MoteurIds", Moteur.P("Ids", ids), delegate (List<object> res)
            {
                foreach (string id in ids) EnCours.Remove(id);
                var faits = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (allumer)
                {
                    // Le moteur renvoie « FAIT:<id> » pour chaque réglage vraiment appliqué.
                    foreach (object o in res)
                    {
                        string s = o as string;
                        if (s != null && s.StartsWith("FAIT:", StringComparison.Ordinal)) faits.Add(s.Substring(5));
                    }
                    if (faits.Count > 0) pointFait = true;
                    foreach (var t in liste) if (t.Irreversible && faits.Contains(t.Id)) Definitifs.Add(t.Id);
                }
                else foreach (var t in liste) if (!Etat.Contient(t.Id)) faits.Add(t.Id);
                Actualiser();
                Resultat(liste.Where(t => faits.Contains(t.Id)).ToList(), liste.Count, allumer, couleur, groupe);
            }, true);
        }

        // Message en bas : ce qui a été fait, avec « Annuler » pour revenir aussitôt.
        static void Resultat(List<Reglage> faits, int total, bool allumer, string couleur, string groupe)
        {
            if (faits.Count == 0)
            {
                Toast.Montrer(total == 1 ? "Pas fait : le détail est dans le journal en bas." : "Rien n'a été fait : le détail est dans le journal en bas.", null, couleur, false);
                return;
            }
            bool svc = faits.All(t => t.EstService);
            string msg;
            if (faits.Count == 1 && groupe == null)
            {
                var t = faits[0];
                if (allumer) msg = t.Nom + (Programme.Simulation ? " : simulé, rien n'a été écrit." : svc ? " : service coupé." : " : activé sur ton PC.");
                else msg = t.Nom + (svc ? " : service remis comme avant." : " : annulé, ton PC est comme avant.");
            }
            else
            {
                string n = U.Pluriel(faits.Count, svc ? "service" : "réglage", svc ? "services" : "réglages");
                bool pl = faits.Count > 1;
                if (allumer) msg = n + (Programme.Simulation ? (pl ? " simulés, rien n'a été écrit." : " simulé, rien n'a été écrit.") : (pl ? " activés sur ton PC." : " activé sur ton PC."));
                else msg = n + (pl ? " remis comme avant." : " remis comme avant.");
            }
            if (faits.Count < total) msg += " " + U.Pluriel(total - faits.Count, "pas fait", "pas faits") + " : voir le journal.";
            if (allumer && faits.Any(t => t.Redemarrage)) msg += " Redémarre le PC pour finir.";

            Action annuler = null;
            if (allumer)
            {
                var annulables = faits.Where(t => !t.Irreversible).ToList();
                if (annulables.Count > 0) annuler = delegate { Lancer(annulables, false, couleur, groupe); };
            }
            else
            {
                var remis = faits.ToList();
                annuler = delegate
                {
                    var ok = remis.Where(t => !Allume(t) && Confirmer(t)).ToList();
                    if (ok.Count > 0) Lancer(ok, true, couleur, groupe);
                };
            }
            Toast.Montrer(msg, annuler, couleur, true);
        }

        static void Actualiser()
        {
            var f = FenetrePrincipale.Instance;
            if (f == null) return;
            f.ToutActualiser();
            f.MajNombres();
        }
    }

    // ----- Ligne d'un réglage : nom, risque en texte, description, « Détails », état et interrupteur -----
    public class ElemReglage : Element
    {
        public Reglage T;
        public string Couleur;
        CheckBox bascule;
        TextBlock etat, note;
        Button details;
        Border panneau;
        bool detailFait;

        public ElemReglage(Reglage t, string couleur) { T = t; Couleur = couleur; }
        public bool Correspond(string q)
        {
            return (q.Length == 0 || (T.TexteRecherche ?? T.Nom ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) && Materiel.Visible(T);
        }

        protected override UIElement Construire()
        {
            var carte = U.Carte(new Thickness(0, 0, 0, 8), new Thickness(18, 14, 16, 14));
            var pile = new StackPanel();
            var g = U.Grille("*", "Auto", "Auto");

            var textes = new StackPanel();
            textes.VerticalAlignment = VerticalAlignment.Center;
            textes.Margin = new Thickness(0, 0, 16, 0);
            var ligne = new WrapPanel();
            var nom = U.Gras(T.Nom, Coul.Texte, 15);
            nom.Margin = new Thickness(0, 0, 12, 2);
            nom.VerticalAlignment = VerticalAlignment.Center;
            ligne.Children.Add(nom);
            var risque = U.Risque(T.Niveau);
            risque.Margin = new Thickness(0, 0, 0, 2);
            ligne.Children.Add(risque);
            textes.Children.Add(ligne);
            var desc = U.Texte(U.Resume(T.Description, 170), Coul.Sous, 13.5, new Thickness(0, 3, 0, 0));
            desc.LineHeight = 19;
            textes.Children.Add(desc);
            note = U.Texte("", Coul.Discret, 12.5, new Thickness(0, 5, 0, 0));
            note.Visibility = Visibility.Collapsed;
            textes.Children.Add(note);

            details = U.Bouton("Détails", BasculerDetails, null, null);
            details.Padding = new Thickness(12, 6, 12, 6);
            details.Margin = new Thickness(0, 0, 16, 0);
            details.VerticalAlignment = VerticalAlignment.Center;
            System.Windows.Automation.AutomationProperties.SetName(details, "Détails : " + T.Nom);

            var droite = U.Pile(Orientation.Horizontal);
            droite.VerticalAlignment = VerticalAlignment.Center;
            etat = U.Gras("", Coul.Discret, 13);
            etat.Width = 120;
            etat.TextAlignment = TextAlignment.Right;
            etat.TextWrapping = TextWrapping.NoWrap;
            etat.VerticalAlignment = VerticalAlignment.Center;
            etat.Margin = new Thickness(0, 0, 12, 0);
            bascule = new CheckBox();
            bascule.Background = Coul.P(Couleur);
            bascule.Margin = new Thickness(0, 0, -10, 0);   // le modèle garde 10 px pour un texte qu'il n'y a pas
            System.Windows.Automation.AutomationProperties.SetName(bascule, T.Nom);
            ToolTipService.SetShowOnDisabled(bascule, true);
            bascule.Click += delegate
            {
                // WPF a déjà inversé la case : on la remet à l'état réel, le moteur décidera.
                bool voulu = bascule.IsChecked == true;
                Actualiser();
                Direct.Basculer(T, voulu, Couleur);
            };
            droite.Children.Add(etat);
            droite.Children.Add(bascule);

            U.Cellule(g, textes, 0); U.Cellule(g, details, 1); U.Cellule(g, droite, 2);
            pile.Children.Add(g);

            panneau = new Border();
            panneau.Visibility = Visibility.Collapsed;
            panneau.BorderBrush = Coul.P(Coul.Bord);
            panneau.BorderThickness = new Thickness(0, 1, 0, 0);
            panneau.Margin = new Thickness(0, 12, 0, 0);
            panneau.Padding = new Thickness(0, 12, 0, 0);
            pile.Children.Add(panneau);
            carte.Child = pile;
            return carte;
        }

        // Pour les captures : ouvre « Détails » (construit la ligne si besoin).
        public void OuvrirDetails()
        {
            var v = Visuel;
            if (v != null && panneau != null && panneau.Visibility != Visibility.Visible) BasculerDetails();
        }

        void BasculerDetails()
        {
            if (!detailFait) { panneau.Child = Infos.Details(T); detailFait = true; }
            bool ouvrir = panneau.Visibility != Visibility.Visible;
            panneau.Visibility = ouvrir ? Visibility.Visible : Visibility.Collapsed;
            details.Content = ouvrir ? "Moins" : "Détails";
        }

        public override void Actualiser()
        {
            bool on = Direct.Allume(T);
            string bloque = Direct.Bloque(T);
            bascule.IsChecked = on;
            bascule.IsEnabled = bloque == null;
            string s = Statuts.De(T.Id);
            string txt, coul;
            if (Direct.EnCours.Contains(T.Id)) { txt = "En cours…"; coul = Coul.Sous; }
            else if (Etat.Contient(T.Id))
            {
                if (Programme.Simulation) { txt = "Simulé"; coul = Coul.Sous; }
                else { txt = T.EstService ? "Coupé" : "Activé"; coul = Couleur; }
            }
            else if (Direct.Definitifs.Contains(T.Id)) { txt = "Fait (définitif)"; coul = Couleur; }
            else if (s == "Déjà en place") { txt = T.EstService ? "Déjà coupé" : "Déjà fait"; coul = Coul.Sous; }
            else if (s == "Absente") { txt = "Déjà supprimée"; coul = Coul.Sous; }
            else if (s == "Absent") { txt = "Absent"; coul = Coul.Discret; }
            else { txt = T.EstService ? "Laissé" : "Désactivé"; coul = Coul.Discret; }
            etat.Text = txt;
            etat.Foreground = Coul.P(coul);
            bascule.ToolTip = bloque ?? (on ? (T.EstService ? "Éteins pour remettre le service comme avant." : "Éteins pour remettre comme avant.")
                                            : (T.Niveau == "S" && !T.Irreversible ? "Allume : c'est fait tout de suite." : "Allume : je te demande avant de le faire."));

            var lignes = new List<string>();
            if (T.EstService && T.Services.Count > 0)
            {
                InfoService ea;
                if (Statuts.ServicesActuels.TryGetValue(T.Services[0].Nom, out ea)) lignes.Add(ea.Etat);
            }
            string inc = T.Incompatible;
            if (inc != null) lignes.Add("Pas pour ce PC : " + inc);
            if (T.Irreversible && !on) lignes.Add("Ne s'annule pas avec l'interrupteur");
            note.Text = string.Join("  ·  ", lignes.ToArray());
            note.Visibility = lignes.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            if (detailFait && panneau.Visibility == Visibility.Visible) panneau.Child = Infos.Details(T);
        }
    }

    // ----- Titre de section : « Jeu », et combien sont activés -----
    public class ElemTitreSection : Element
    {
        public string Texte, Fixe;              // Fixe : texte à droite du titre quand il n'y a rien à compter
        public List<Reglage> Reglages = new List<Reglage>();
        TextBlock compte;

        protected override UIElement Construire()
        {
            var sp = U.Pile(Orientation.Horizontal);
            sp.Margin = new Thickness(2, 22, 0, 10);
            var t = U.Titre(Texte, 18);
            t.VerticalAlignment = VerticalAlignment.Bottom;
            compte = U.Texte("", Coul.Sous, 13, new Thickness(12, 0, 0, 2));
            compte.VerticalAlignment = VerticalAlignment.Bottom;
            sp.Children.Add(t);
            sp.Children.Add(compte);
            return sp;
        }

        public override void Actualiser()
        {
            if (Fixe != null) { compte.Text = Fixe; return; }
            var vis = Reglages.Where(x => Materiel.Visible(x)).ToList();
            int n = vis.Count(x => Direct.Allume(x));
            bool svc = vis.Count > 0 && vis.All(x => x.EstService);
            compte.Text = n + " sur " + vis.Count + (svc ? (n > 1 ? " coupés" : " coupé") : (n > 1 ? " activés" : " activé"));
        }
    }

    // ----- Bandeau en haut d'une page : « Tout le vert de cette page en un clic » -----
    public class ElemBandeau : Element
    {
        public string Cle, Couleur;
        public bool Services;                   // page Services : pas de « Tout activer » (les services se choisissent un par un)
        Border cadre;
        TextBlock texte;
        Button activer, remettre;

        protected override UIElement Construire()
        {
            cadre = new Border();
            cadre.CornerRadius = new CornerRadius(12);
            cadre.Padding = new Thickness(20, 16, 16, 16);
            cadre.Margin = new Thickness(0, 2, 0, 4);
            cadre.Background = Coul.PA(Couleur, 0x1A);
            cadre.BorderBrush = Coul.PA(Couleur, 0x59);
            cadre.BorderThickness = new Thickness(1);
            var g = U.Grille("*", "Auto", "Auto");
            var textes = new StackPanel();
            textes.VerticalAlignment = VerticalAlignment.Center;
            textes.Children.Add(U.Gras(Services ? "Services coupés par Tweakium" : "Tout le vert de cette page en un clic", Coul.Texte, 16.5));
            texte = U.Texte("", Coul.Sous, 13.5, new Thickness(0, 3, 12, 0));
            textes.Children.Add(texte);
            remettre = U.Bouton("Remettre la page comme avant", delegate { Direct.RemettreCommeAvant(Cle, Couleur); }, "BoutonLien", "E7A7");
            remettre.Margin = new Thickness(0, 0, 8, 0);
            remettre.VerticalAlignment = VerticalAlignment.Center;
            activer = U.Bouton("Tout activer", delegate { Direct.ToutActiver(Cle, Couleur); }, "BoutonAccent", null);
            activer.Background = Coul.Fixe(Couleur);
            activer.BorderBrush = Coul.Fixe(Couleur);
            activer.Foreground = Coul.Fixe(Coul.Encre);
            activer.FontSize = 14.5;
            activer.Padding = new Thickness(20, 10, 20, 10);
            activer.Margin = new Thickness(0);
            activer.VerticalAlignment = VerticalAlignment.Center;
            U.Cellule(g, textes, 0); U.Cellule(g, remettre, 1); U.Cellule(g, activer, 2);
            cadre.Child = g;
            return cadre;
        }

        public override void Actualiser()
        {
            int faits = Direct.DeLaPage(Cle).Count(t => Etat.Contient(t.Id));
            if (Services)
            {
                texte.Text = U.Pluriel(faits, "service coupé", "services coupés") + " sur cette page. Chacun se remet comme avant avec son interrupteur.";
                activer.Visibility = Visibility.Collapsed;
                cadre.Visibility = faits > 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            else
            {
                int n = Direct.Verts(Cle).Count;
                texte.Text = n == 0 ? "Tout le vert est déjà activé." : U.Pluriel(n, "réglage sans risque pas encore activé.", "réglages sans risque pas encore activés.");
                activer.Visibility = n > 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            remettre.Visibility = faits > 0 ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    // ----- Script (Ultimate) : pas d'interrupteur, un bouton « Lancer » -----
    public class ElemScript : Element
    {
        public ScriptU S;
        Button details;
        Border panneau;
        public ElemScript(ScriptU u) { S = u; }
        public bool Correspond(string q)
        {
            return q.Length == 0 || (S.Nom + " " + S.Description + " " + S.Fichier + " script").IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        protected override UIElement Construire()
        {
            var carte = U.Carte(new Thickness(0, 0, 0, 8), new Thickness(18, 14, 16, 14));
            var pile = new StackPanel();
            var g = U.Grille("*", "Auto", "Auto");
            var textes = new StackPanel();
            textes.VerticalAlignment = VerticalAlignment.Center;
            textes.Margin = new Thickness(0, 0, 16, 0);
            var ligne = new WrapPanel();
            var nom = U.Gras(S.Nom, Coul.Texte, 15);
            nom.Margin = new Thickness(0, 0, 12, 2);
            ligne.Children.Add(nom);
            ligne.Children.Add(U.Risque(S.Niveau));
            textes.Children.Add(ligne);
            var desc = U.Texte(U.Resume(S.Description, 170), Coul.Sous, 13.5, new Thickness(0, 3, 0, 0));
            desc.LineHeight = 19;
            textes.Children.Add(desc);

            details = U.Bouton("Détails", delegate
            {
                bool ouvrir = panneau.Visibility != Visibility.Visible;
                if (ouvrir && panneau.Child == null) panneau.Child = Infos.DetailsScript(S);
                panneau.Visibility = ouvrir ? Visibility.Visible : Visibility.Collapsed;
                details.Content = ouvrir ? "Moins" : "Détails";
            }, null, null);
            details.Padding = new Thickness(12, 6, 12, 6);
            details.Margin = new Thickness(0, 0, 12, 0);
            details.VerticalAlignment = VerticalAlignment.Center;
            System.Windows.Automation.AutomationProperties.SetName(details, "Détails : " + S.Nom);

            var actions = U.Pile(Orientation.Horizontal);
            actions.VerticalAlignment = VerticalAlignment.Center;
            if (!string.IsNullOrEmpty(S.SiteUrl))
            {
                var site = U.Bouton(S.SiteUrl == "LOGICIELS" ? "Voir dans Installer" : "Site officiel", delegate { Operations.SiteUltimate(S); }, S.SiteSeul ? null : "BoutonLien", "E8A7");
                site.Margin = new Thickness(0, 0, S.SiteSeul ? 0 : 8, 0);
                actions.Children.Add(site);
            }
            if (!S.SiteSeul)
            {
                var b = U.Bouton("Lancer", delegate { Operations.LancerUltimate(S); }, null, "E768");
                b.Padding = new Thickness(16, 9, 16, 9);
                b.FontWeight = FontWeights.SemiBold;
                b.Margin = new Thickness(0);
                System.Windows.Automation.AutomationProperties.SetName(b, "Lancer : " + S.Nom);
                actions.Children.Add(b);
            }
            U.Cellule(g, textes, 0); U.Cellule(g, details, 1); U.Cellule(g, actions, 2);
            pile.Children.Add(g);
            panneau = new Border();
            panneau.Visibility = Visibility.Collapsed;
            panneau.BorderBrush = Coul.P(Coul.Bord);
            panneau.BorderThickness = new Thickness(0, 1, 0, 0);
            panneau.Margin = new Thickness(0, 12, 0, 0);
            panneau.Padding = new Thickness(0, 12, 0, 0);
            pile.Children.Add(panneau);
            carte.Child = pile;
            return carte;
        }
    }

    // ----- Service indispensable (affiché pour information, jamais modifiable) -----
    public class ElemGarde : Element
    {
        public ServiceGarde S;
        public ElemGarde(ServiceGarde s) { S = s; }
        public bool Correspond(string q)
        {
            return q.Length == 0 || (S.Affiche + " " + S.Nom + " " + S.Description).IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
        }
        protected override UIElement Construire()
        {
            var carte = U.Carte(new Thickness(0, 0, 0, 8), new Thickness(18, 14, 16, 14));
            var g = U.Grille("*", "Auto");
            var textes = new StackPanel();
            textes.Margin = new Thickness(0, 0, 16, 0);
            textes.Children.Add(U.Gras(S.Affiche + "  (" + S.Nom + ")", Coul.Texte, 15));
            var d = U.Texte(U.Resume(S.Description, 170), Coul.Sous, 13.5, new Thickness(0, 3, 0, 0));
            d.LineHeight = 19;
            textes.Children.Add(d);
            if (!string.IsNullOrEmpty(S.Casse)) textes.Children.Add(U.Texte("Le couper casse : " + S.Casse, Coul.Discret, 12.5, new Thickness(0, 5, 0, 0)));
            var droite = U.Pile(Orientation.Horizontal);
            droite.VerticalAlignment = VerticalAlignment.Center;
            var gl = U.Glyphe("E72E", 14, Coul.Sous);
            gl.Margin = new Thickness(0, 0, 8, 0);
            droite.Children.Add(gl);
            droite.Children.Add(U.Gras("À garder", Coul.Sous, 13));
            droite.ToolTip = "Tweakium ne propose pas de le couper : ça casserait une fonction importante de Windows.";
            U.Cellule(g, textes, 0); U.Cellule(g, droite, 1);
            carte.Child = g;
            return carte;
        }
    }

    // ----- Page de réglages (liste virtualisée, rangée en sections) -----
    public abstract class PageReglages : Page
    {
        protected class Bloc { public Element Titre; public List<Element> Entrees = new List<Element>(); }
        protected List<Element> tete = new List<Element>();
        protected List<Bloc> blocs = new List<Bloc>();
        protected List<Element> tous = new List<Element>();

        // Une phrase sous le titre de chaque page de réglages (plus de carte d'aide).
        public const string PhraseInterrupteurs = "Chaque interrupteur montre ton PC tel qu'il est : tu l'allumes, c'est fait ; tu l'éteins, c'est annulé.";

        protected PageReglages() { Virtuelle = true; AvecRecherche = true; AvecLegende = true; }

        // Menu de gauche : nombre de réglages de cette page faits par Tweakium (rien si aucun).
        public override string NombreActuel()
        {
            int n = Direct.DeLaPage(Cle).Count(t => Etat.Contient(t.Id));
            return n > 0 ? n.ToString() : "";
        }
        public override string InfoNombre(string n)
        {
            int k;
            int.TryParse(n, out k);
            return (Cle == "Services" ? U.Pluriel(k, "service coupé", "services coupés") : U.Pluriel(k, "réglage fait", "réglages faits")) + " par Tweakium sur cette page";
        }

        protected abstract void Assembler();   // remplit tete et blocs

        protected override void Remplir() { Reassembler(); }

        void Reassembler()
        {
            tete.Clear(); blocs.Clear();
            Assembler();
            tous = new List<Element>(tete);
            foreach (var b in blocs)
            {
                if (b.Titre != null) tous.Add(b.Titre);
                tous.AddRange(b.Entrees);
            }
            Filtrer(true);
        }

        // Liste affichée : recherche et matériel.
        public void Filtrer(bool haut)
        {
            string q = TexteRecherche;
            var liste = new List<Element>(tete);
            foreach (var b in blocs)
            {
                var items = new List<Element>();
                foreach (var e in b.Entrees)
                {
                    var r = e as ElemReglage;
                    if (r != null) { if (r.Correspond(q)) items.Add(r); continue; }
                    var u = e as ElemScript;
                    if (u != null) { if (u.Correspond(q)) items.Add(u); continue; }
                    var gd = e as ElemGarde;
                    if (gd != null) { if (gd.Correspond(q)) items.Add(gd); continue; }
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

        public ElemReglage PremierReglage() { return tous.OfType<ElemReglage>().FirstOrDefault(r => r.Correspond("")); }

        public override void QuandFiltre() { Filtrer(true); }
        public override void QuandMateriel() { Reassembler(); }
        public override void Actualiser() { foreach (var e in tous) e.ActualiserSiConstruit(); }

        // Sections d'un thème : réglages avec leur interrupteur, puis tous les scripts dans « Scripts à lancer ».
        public static List<Element> Sections(string cle, string couleur)
        {
            var res = new List<Element>();
            var sections = new List<SectionT>();
            var th = Cat.Theme(cle);
            if (th != null) sections.AddRange(th.Sections);
            else if (cle == "Outils") sections.AddRange(Cat.SectionsOutils);
            var reglages = Cat.DePage(cle).ToList();
            foreach (string s in reglages.Select(t => t.Section))
                if (!sections.Any(x => x.Nom == s)) sections.Add(new SectionT { Nom = s, Glyphe = "E713" });
            foreach (var sec in sections)
            {
                var r = reglages.Where(t => t.Section == sec.Nom)
                                .OrderBy(t => Coul.OrdreNiveau(t.Niveau)).ThenBy(t => t.Recommande ? 0 : 1).ThenBy(t => t.Nom, StringComparer.CurrentCultureIgnoreCase).ToList();
                if (r.Count == 0) continue;
                res.Add(new ElemTitreSection { Texte = sec.Nom, Reglages = r });
                foreach (var t in r) res.Add(new ElemReglage(t, couleur));
            }
            var scripts = Cat.Ultimate.Where(u => u.Theme == cle).OrderBy(u => Coul.OrdreNiveau(u.Niveau)).ThenBy(u => u.Nom, StringComparer.CurrentCultureIgnoreCase).ToList();
            if (scripts.Count > 0)
            {
                res.Add(new ElemTitreSection { Texte = "Scripts à lancer", Fixe = "Ils tournent sans fenêtre : leurs questions s'affichent dans Tweakium." });
                foreach (var u in scripts) res.Add(new ElemScript(u));
            }
            return res;
        }

        // Range une suite « titre, éléments, titre, éléments… » en blocs.
        protected void RangerEnBlocs(List<Element> suite)
        {
            Bloc b = null;
            foreach (var e in suite)
            {
                if (e is ElemTitreSection || e is ElemSection) { b = new Bloc { Titre = e }; blocs.Add(b); continue; }
                if (b == null) { b = new Bloc(); blocs.Add(b); }
                b.Entrees.Add(e);
            }
        }
    }

    public class PageTheme : PageReglages
    {
        public PageTheme(ThemeT th)
        {
            Cle = th.Nom; Titre = th.Nom; Glyphe = th.Glyphe;
            SousTitre = (string.IsNullOrEmpty(th.Intro) ? "" : th.Intro + " ") + PhraseInterrupteurs;
        }
        protected override void Assembler()
        {
            tete.Add(new ElemBandeau { Cle = Cle, Couleur = Couleur });
            RangerEnBlocs(Sections(Cle, Couleur));
        }
    }

    public class PageServices : PageReglages
    {
        public PageServices()
        {
            Cle = "Services"; Titre = "Services"; Glyphe = "E770";
            SousTitre = "Seulement ceux qu'on peut couper sans casser Windows, à choisir un par un. Allumé, le service est coupé tout de suite ; éteint, il revient comme avant.";
        }
        protected override void Assembler()
        {
            tete.Add(new ElemBandeau { Cle = Cle, Couleur = Couleur, Services = true });
            var surs = Cat.Services.Where(x => x.Niveau == "S").ToList();
            var autres = Cat.Services.Where(x => x.Niveau != "S").ToList();
            var b1 = new Bloc { Titre = new ElemTitreSection { Texte = "Sans risque pour toi", Reglages = surs } };
            foreach (var t in surs) b1.Entrees.Add(new ElemReglage(t, Couleur));
            var b2 = new Bloc { Titre = new ElemTitreSection { Texte = "À couper seulement si tu n'utilises pas ce qui est décrit", Reglages = autres } };
            foreach (var t in autres) b2.Entrees.Add(new ElemReglage(t, Couleur));
            var b3 = new Bloc { Titre = new ElemTitreSection { Texte = "À garder", Fixe = "Pour information : Tweakium n'y touche pas." } };
            foreach (var s in Cat.AGarder) b3.Entrees.Add(new ElemGarde(s));
            blocs.Add(b1); blocs.Add(b2); blocs.Add(b3);
        }
    }
}
