// Tweakium : pages de réglages (une par thème) et page Services. Interrupteurs directs : allumé = fait
// tout de suite, éteint = remis comme avant (le travail est fait par le moteur PowerShell, dans son fil).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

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
            lib.FontSize = Police.Petit; lib.Width = 92; lib.FontWeight = FontWeights.SemiBold; lib.TextWrapping = TextWrapping.NoWrap;
            lib.Text = L.T(eteint); lib.Foreground = Coul.P(Coul.Discret);
            c.Content = lib;
            c.Checked += delegate { lib.Text = L.T(allume); lib.Foreground = Coul.P(Coul.Texte); };
            c.Unchecked += delegate { lib.Text = L.T(eteint); lib.Foreground = Coul.P(Coul.Discret); };
            c.Indeterminate += delegate { lib.Text = L.T("En partie"); lib.Foreground = Coul.P(Coul.Texte); };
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
                if (s == "Déjà en place") return new[] { "Déjà réglé ainsi", Coul.Sous, "Le démarrage de ce service est déjà réglé comme l'outil le ferait. Éteins l'interrupteur pour qu'il puisse de nouveau démarrer." };
            }
            switch (s)
            {
                case "Appliqué":
                    if (Programme.Simulation) return new[] { "Simulé (rien écrit)", Coul.Orange, "Mode simulation : l'outil a fait semblant. Rien n'a été changé sur ton PC, et ça disparaît à la fermeture." };
                    return new[] { "Fait par l'outil", Coul.Accent, "Tweakium a fait ce réglage. Le bouton ↶ de la ligne remet exactement comme avant." };
                case "Déjà en place": return new[] { "Déjà actif", Coul.Sous, "Windows est déjà réglé comme ça (de base, ou par un autre outil). Éteins l'interrupteur pour remettre le réglage de base de Windows." };
                case "Installée":
                    if (t != null && t.LotApplis) return new[] { "Applis présentes", Coul.Discret, "Au moins une de ces applis est installée sur ton PC." };
                    return new[] { "Appli présente", Coul.Discret, "Cette appli est installée sur ton PC." };
                case "Absente":
                    if (t != null && t.LotApplis) return new[] { "Déjà supprimées", Coul.Sous, "Aucune de ces applis n'est installée. Éteins l'interrupteur pour les réinstaller." };
                    return new[] { "Déjà supprimée", Coul.Sous, "Cette appli n'est pas (ou plus) installée. Éteins l'interrupteur pour la réinstaller." };
                case "Absent": return new[] { "Absent de ce Windows", Coul.Discret, "Ce service n'existe pas sur ton Windows. Rien à faire." };
            }
            return null;
        }

        // « Revenir en arrière » : comment défaire ce réglage (Détails et fenêtre de confirmation).
        public static string Retour(Reglage t)
        {
            string retour;
            if (t.LotApplis) retour = "Éteins l'interrupteur : Tweakium les réinstalle si Windows les a encore, sinon il ouvre le Microsoft Store. Le point de restauration créé juste avant marche aussi.";
            else if (!string.IsNullOrEmpty(t.Appx)) retour = "Éteins l'interrupteur : Tweakium la réinstalle si Windows l'a encore, sinon il ouvre le Microsoft Store sur elle. Le point de restauration créé juste avant marche aussi.";
            else if (t.Irreversible) retour = "C'est fait une fois pour toutes : seul le point de restauration, créé juste avant, permet de revenir.";
            else if (Statuts.De(t.Id) == "Déjà en place") retour = Direct.ModeRetour(t) != null ? "Windows était déjà réglé ainsi : éteins l'interrupteur pour remettre le réglage de base de Windows." : "Windows était déjà réglé ainsi : Tweakium n'y a pas touché, il n'y a rien à annuler.";
            else if (t.EstService) retour = "Éteins l'interrupteur : le service redémarre comme avant.";
            else retour = "Éteins l'interrupteur : Tweakium remet exactement les valeurs d'avant.";
            if (t.Redemarrage) retour += "\nDans les deux sens, il faut redémarrer le PC pour que ce soit pris en compte.";
            if (t.Explorateur) retour += "\nLa barre des tâches clignote un instant (l'Explorateur redémarre).";
            return retour;
        }

        // Contenu de « Détails » : ce que ça change, le risque, comment revenir en arrière (et l'aperçu s'il y en a un).
        // Nouveau format : la ligne dit ce que c'est ; « Détails » ajoute pour qui, ce que tu perds et comment revenir.
        public static UIElement Details(Reglage t) { return Details(t, null); }

        // couleur : celle de la page (icône de « Pour qui » et bandeau « Effet réel »).
        public static UIElement Details(Reglage t, string couleur)
        {
            if (!TextesSimples.Nouveaux(t)) return DetailsAnciens(t);
            string acc = string.IsNullOrEmpty(couleur) ? Coul.Accent : couleur;
            var sp = new StackPanel();
            // La ligne ne garde qu'une phrase courte : le texte complet ouvre « Détails ».
            var complet = U.Texte(t.Ligne, Coul.Texte, Police.Nom, new Thickness(2, 0, 0, 14));
            complet.LineHeight = 21;
            complet.MaxWidth = 900;
            complet.HorizontalAlignment = HorizontalAlignment.Left;
            sp.Children.Add(complet);
            if (t.EstService && t.Services.Count > 0)
            {
                InfoService ea;
                if (Statuts.ServicesActuels.TryGetValue(t.Services[0].Nom, out ea))
                {
                    var et = U.Gras(ea.Etat, ea.Couleur, Police.Petit);
                    et.Margin = new Thickness(0, -4, 0, 12);
                    et.ToolTip = L.T(ea.Aide);
                    sp.Children.Add(et);
                }
            }
            var g = U.Grille("*", "*", "*");
            string pour = string.IsNullOrEmpty(t.Pour) ? "Tout le monde." : t.Pour;
            string perds = !string.IsNullOrEmpty(t.Perds) ? t.Perds : (string.IsNullOrEmpty(t.Risque) ? "Rien." : t.Risque);
            bool rien = perds.Trim() == "Rien." || perds.Trim() == "Aucun.";
            if (t.Usages != null && t.Usages.Count > 0) perds += "\nÀ garder si tu utilises : " + string.Join(", ", t.Usages.ToArray()) + ".";
            string inc = t.Incompatible;
            if (inc != null) perds += "\nPas pour ce PC : " + inc;
            string retour = Retour(t);
            if (!t.EstService && t.Services.Count > 0)
                retour += "\nEn ce moment : " + string.Join(", ", t.Services.Select(sv => sv.Nom + " " + Demarrage(Reg.Entier(@"HKLM:\SYSTEM\CurrentControlSet\Services\" + sv.Nom, "Start"))).ToArray()) + ".";
            rien = rien && (t.Usages == null || t.Usages.Count == 0) && inc == null;
            string coulPerds = rien ? Coul.Vert : (t.Niveau == "C" ? Coul.Rouge : Coul.Orange);
            string coulRetour = t.Irreversible ? Coul.Rouge : CoulRetour;
            U.Cellule(g, Tuile("E716", CoulPour, "Pour qui", pour, 0), 0);
            U.Cellule(g, Tuile(rien ? "E73E" : "E7BA", coulPerds, t.EstService ? "Si tu le coupes" : "Ce que tu perds", perds, 1), 1);
            U.Cellule(g, Tuile(t.Irreversible ? "E72E" : "E7A7", coulRetour, "Revenir en arrière", retour, 2), 2);
            sp.Children.Add(g);
            EffetReel.Ajouter(sp, t, acc);   // ce que ça change vraiment (EffetReel.cs)
            AjouterApercu(sp, t);
            return sp;
        }

        static void AjouterApercu(StackPanel sp, Reglage t)
        {
            if (!Cat.AApercu(t.Id)) return;
            var a = Apercus.Creer(t.Id, 0);
            if (a == null) return;
            var cadre = new Border();
            cadre.MaxWidth = 900;
            cadre.HorizontalAlignment = HorizontalAlignment.Left;
            cadre.Margin = new Thickness(0, 10, 0, 0);
            cadre.Child = a;
            sp.Children.Add(cadre);
        }

        // Ancien format (textes d'origine des sources) : seulement pour les captures « avant ».
        static UIElement DetailsAnciens(Reglage t)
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
            if (!string.IsNullOrEmpty(t.Appx)) retour = t.LotApplis ? "Éteins l'interrupteur : Tweakium les réinstalle si Windows les a encore, sinon il ouvre le Microsoft Store." : "Éteins l'interrupteur : Tweakium la réinstalle si Windows l'a encore, sinon il ouvre le Microsoft Store sur elle.";
            else if (t.Irreversible) retour = "Pas d'annulation par Tweakium : seul le point de restauration, créé juste avant, permet de revenir.";
            else if (Statuts.De(t.Id) == "Déjà en place") retour = Direct.ModeRetour(t) != null ? "Windows était déjà réglé ainsi : éteins l'interrupteur pour remettre le réglage de base de Windows." : "Windows était déjà réglé ainsi : Tweakium n'y a pas touché, il n'y a rien à annuler.";
            else if (t.EstService) retour = "Éteins l'interrupteur : le service retrouve son démarrage d'avant.";
            else retour = "Éteins l'interrupteur : Tweakium remet exactement les valeurs d'avant.";
            U.Cellule(g, Colonne(t.EstService ? "Ce que ça coupe" : "Ce que ça change", change), 0);
            U.Cellule(g, Colonne("Le risque", risque), 1);
            U.Cellule(g, Colonne("Revenir en arrière", retour), 2);
            sp.Children.Add(g);
            EffetReel.Ajouter(sp, t);
            if (Cat.AApercu(t.Id))
            {
                var a = Apercus.Creer(t.Id, 0);
                if (a != null)
                {
                    var cadre = new Border();
                    cadre.MaxWidth = 900;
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
            bool simple = !TextesSimples.Anciens && !string.IsNullOrEmpty(u.Ligne);
            string fait = simple ? (string.IsNullOrEmpty(u.Pour) ? "Tout le monde." : u.Pour) : (u.Description ?? "");
            if (!string.IsNullOrEmpty(u.Options)) fait += "\nSon menu : " + u.Options;
            string risque = u.Niveau == "C" ? "Risqué : je te demande avant, et un point de restauration est créé d'abord."
                          : u.Niveau == "A" ? "Prudence : lis bien ce qu'il fait. Je te demande avant de le lancer."
                          : "Aucun connu. Un point de restauration est créé d'abord.";
            if (!string.IsNullOrEmpty(u.Bloques)) risque += "\nTéléchargements bloqués (ils venaient du GitHub de l'auteur) : " + u.Bloques + ". Le script ouvre le site officiel à la place.";
            string retour = !string.IsNullOrEmpty(u.Annulation) ? u.Annulation : "Le script ne propose pas de retour : le point de restauration créé avant le permet.";
            U.Cellule(g, Tuile(simple ? "E716" : "E9F5", CoulPour, simple ? "Pour qui" : "Ce que ça fait", fait, 0), 0);
            U.Cellule(g, Tuile("E7BA", Coul.Niveau(u.Niveau), "Le risque", risque, 1), 1);
            U.Cellule(g, Tuile("E7A7", CoulRetour, "Revenir en arrière", retour, 2), 2);
            return g;
        }

        // Une case de « Détails » : une petite icône et un titre gris, puis le texte. Sans cadre : les cases sont séparées
        // par l'espace seul. Seule l'icône de « Ce que tu perds » garde la couleur du risque ; les autres sont grises.
        // place : 0, 1 ou 2 (colonne), pour des espaces égaux entre les cases ; -1 = case seule.
        public const string CoulPour = Coul.Discret, CoulRetour = Coul.Discret, CoulConseil = Coul.Vert;

        // Case « Conseil » : l'avis en gras, puis pourquoi (pages Carte réseau et Nvidia).
        public static TextBlock TexteConseil(string avis, string pourquoi)
        {
            var tb = new TextBlock();
            tb.TextWrapping = TextWrapping.Wrap;
            tb.FontSize = Police.Corps;
            tb.LineHeight = 19.5;
            var r1 = new System.Windows.Documents.Run(L.T(avis ?? "").TrimEnd('.') + ".");
            r1.FontWeight = FontWeights.SemiBold;
            r1.Foreground = Coul.P(Coul.Texte);
            tb.Inlines.Add(r1);
            if (!string.IsNullOrEmpty(pourquoi))
            {
                tb.Inlines.Add(new System.Windows.Documents.LineBreak());
                var r2 = new System.Windows.Documents.Run(L.T(pourquoi));
                r2.Foreground = Coul.P(Coul.Neutre);
                tb.Inlines.Add(r2);
            }
            return tb;
        }

        public static Border Tuile(string glyphe, string couleur, string titre, string texte, int place)
        {
            var x = U.Texte(texte, Coul.Neutre, Police.Corps);
            x.LineHeight = 19.5;
            return Tuile(glyphe, couleur, titre, x, place);
        }

        public static Border Tuile(string glyphe, string couleur, string titre, UIElement contenu, int place)
        {
            var b = new Border();
            b.Margin = place == 0 ? new Thickness(0, 0, 16, 0) : (place == 1 ? new Thickness(8, 0, 8, 0) : (place == 2 ? new Thickness(16, 0, 0, 0) : new Thickness(0)));
            var sp = new StackPanel();
            var tete = U.Grille("Auto", "*");
            tete.Margin = new Thickness(0, 0, 0, 6);
            var ic = U.Glyphe(glyphe, 13, couleur);
            ic.Margin = new Thickness(0, 0, 8, 0);
            ic.VerticalAlignment = VerticalAlignment.Center;
            var ti = U.Gras(titre, Coul.Sous, Police.Petit);
            ti.VerticalAlignment = VerticalAlignment.Center;
            U.Cellule(tete, ic, 0); U.Cellule(tete, ti, 1);
            sp.Children.Add(tete);
            sp.Children.Add(contenu);
            b.Child = sp;
            return b;
        }

        static UIElement Colonne(string titre, string texte)
        {
            var sp = new StackPanel();
            sp.Margin = new Thickness(0, 0, 20, 0);
            var t = U.Gras(titre, Coul.Sous, Police.Petit);
            t.Margin = new Thickness(0, 0, 0, 4);
            sp.Children.Add(t);
            var x = U.Texte(texte, Coul.Neutre, Police.Corps);
            x.LineHeight = 19.5;
            sp.Children.Add(x);
            return sp;
        }
    }

    // ----- Textes simples (catalogue\Textes.ps1) ou textes d'origine (captures « avant ») -----
    public static class TextesSimples
    {
        public static bool Anciens;
        public static bool Nouveaux(Reglage t) { return !Anciens && !string.IsNullOrEmpty(t.Ligne); }
        public static string Nom(Reglage t) { return Anciens && !string.IsNullOrEmpty(t.NomOrigine) ? t.NomOrigine : t.Nom; }
        public static string Ligne(Reglage t) { return Nouveaux(t) ? t.Ligne : (t.Description ?? ""); }
        // Une ligne sous le nom : la phrase courte (catalogue\TextesCourts.ps1), sinon le début du texte.
        public static string Court(Reglage t)
        {
            if (Anciens) return U.Resume(t.Description ?? "", 170);
            if (!string.IsNullOrEmpty(t.Court)) return t.Court;
            return U.Resume(Ligne(t), 280);
        }
    }

    // ----- Appliquer / annuler -----
    public static class Operations
    {
        public static bool SansQuestion;   // profil appliqué au lancement : l'aperçu a déjà posé la question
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
            if (!SansQuestion && !U.Oui(msg)) return;

            // Chaque élément orange ou rouge est proposé un par un (Oui / Non / Annuler = tout arrêter).
            var aFaire = liste.Where(t => !Etat.Contient(t.Id) || t.Irreversible).ToList();
            if (liste.Count > 0 && aFaire.Count == 0 && scripts.Count == 0) { Journal.Ecrire("Rien de nouveau à appliquer.", "Attention"); return; }
            var retenus = new List<Reglage>();
            foreach (var t in aFaire)
            {
                if (t.Niveau == "A" || t.Niveau == "C")
                {
                    var r = Boite.Reglage(t, true);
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
                    var r = Boite.Montrer(Boite.ContenuScript(u));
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
            if (Boite.Montrer(Boite.ContenuScript(u)) != MessageBoxResult.Yes) return;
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
        // Position demandée par un clic pendant que Tweakium s'en occupe : l'interrupteur la montre aussitôt (grisé, « En cours… »),
        // au lieu de rester sur l'ancienne le temps que le moteur réponde.
        static readonly Dictionary<string, bool> vers = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        static bool pointFait;

        public static IEnumerable<Reglage> DeLaPage(string cle) { return Cat.DePage(cle); }

        // État réel du PC : fait par Tweakium, ou déjà réglé ainsi (Windows, un autre outil, appli absente).
        public static bool Allume(Reglage t)
        {
            bool v;
            if (EnCours.Contains(t.Id) && vers.TryGetValue(t.Id, out v)) return v;
            if (Etat.Contient(t.Id) || Definitifs.Contains(t.Id)) return true;
            string s = Statuts.De(t.Id);
            return s == "Déjà en place" || s == "Absente";
        }

        // Raison pour laquelle l'interrupteur ne peut pas bouger (null = il peut).
        public static string Bloque(Reglage t)
        {
            if (EnCours.Contains(t.Id)) return "Tweakium s'en occupe…";
            if (Etat.Contient(t.Id) || ModeRetour(t) != null) return null;
            if (Definitifs.Contains(t.Id)) return "Fait pour de bon : ce réglage ne s'annule pas avec l'interrupteur (le point de restauration le permet).";
            string s = Statuts.De(t.Id);
            if (s == "Déjà en place") return "Windows est déjà réglé ainsi, et ce réglage n'a pas de valeur de base à remettre.";
            if (s == "Absente") return t.LotApplis ? "Aucune de ces applis n'est sur ton PC : rien à faire." : "Cette appli n'est pas (ou plus) sur ton PC : rien à faire.";
            if (s == "Absent") return "Ce service n'existe pas sur ton Windows : rien à faire.";
            return null;
        }

        // « Activer les réglages sans risque » d'une page : sans risque, annulable, utile sur ce PC, sans usage à protéger, pas encore fait,
        // et pas une affaire de goût ou de choix personnel (AuChoix : apparence, clic droit, DNS, permissions…).
        public static List<Reglage> Verts(string cle)
        {
            return DeLaPage(cle).Where(t => t.Niveau == "S" && !t.AuChoix && !t.Irreversible && !t.Console && (t.Usages == null || t.Usages.Count == 0)
                                            && t.Incompatible == null && Materiel.Visible(t) && !Allume(t) && !EnCours.Contains(t.Id) && Inutile(t) == null).ToList();
        }

        public static void Basculer(Reglage t, bool allumer, string couleur)
        {
            if (t == null || EnCours.Contains(t.Id)) return;
            if (allumer)
            {
                if (Allume(t) || !Confirmer(t)) return;
                Lancer(new List<Reglage> { t }, true, couleur, null);
            }
            else if (Etat.Contient(t.Id)) Lancer(new List<Reglage> { t }, false, couleur, null);
            else
            {
                string mode = ModeRetour(t);
                if (mode != null) LancerRetour(new List<Reglage> { t }, mode, couleur);
            }
        }

        // Ce que fait l'interrupteur éteint quand Tweakium n'a rien gardé à remettre (null = rien de possible) :
        // « Défaut » = remettre le réglage de base de Windows (« Déjà fait » par Windows, un autre outil ou le profil de l'ISO) ;
        // « Appli » = réinstaller l'appli (« Déjà supprimée », ou supprimée pendant cette session).
        public static string ModeRetour(Reglage t)
        {
            if (Etat.Contient(t.Id)) return null;
            string s = Statuts.De(t.Id);
            if (!string.IsNullOrEmpty(t.Appx)) return Definitifs.Contains(t.Id) || s == "Absente" ? "Appli" : null;
            if (Definitifs.Contains(t.Id) || s != "Déjà en place" || t.Irreversible || t.PasDeDefaut) return null;
            bool ecrit = t.Services.Count > 0 || t.DefautScript || t.Registre.Any(o => !string.Equals(o.Type, "Supprimer", StringComparison.OrdinalIgnoreCase));
            return ecrit ? "Défaut" : null;
        }

        // Note quand un autre réglage déjà fait rend celui-ci inutile (null = il garde son intérêt).
        public static string Inutile(Reglage t)
        {
            InutileT i;
            if (!Cat.Inutiles.TryGetValue(t.Id, out i) || Allume(t)) return null;
            foreach (string id in i.Si)
            {
                Reglage r;
                string garde;
                if (!Cat.ParId.TryGetValue(id, out r) && Cat.Doublons.TryGetValue(id, out garde)) Cat.ParId.TryGetValue(garde, out r);
                if (r != null && Allume(r)) return i.Note;
            }
            return null;
        }

        static void LancerRetour(List<Reglage> liste, string mode, string couleur)
        {
            bool appli = mode == "Appli";
            var ids = liste.Select(t => t.Id).ToArray();
            if (ids.Length == 0) return;
            foreach (string id in ids) { EnCours.Add(id); vers[id] = false; }
            Actualiser();
            Moteur.Appeler(appli ? "Install-MoteurApplis" : "Reset-MoteurDefaut", Moteur.P("Ids", ids), delegate (List<object> res)
            {
                foreach (string id in ids) { EnCours.Remove(id); vers.Remove(id); }
                // Le moteur renvoie « FAIT:<id> », « STORE:<id> » ou « SANSSTORE:<id> ».
                var codes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (object o in res)
                {
                    string s = o as string;
                    int i = s == null ? -1 : s.IndexOf(':');
                    if (i > 0) codes[s.Substring(i + 1)] = s.Substring(0, i);
                }
                var faits = liste.Where(t => codes.ContainsKey(t.Id) && codes[t.Id] == "FAIT").ToList();
                foreach (var t in faits) Definitifs.Remove(t.Id);
                // L'état est posé tout de suite : relire tout le PC prend une à deux secondes sur certains PC, et
                // l'interrupteur revenait en attendant sur « Déjà fait » (on recliquait). La relecture le confirme ensuite.
                if (faits.Count > 0) Statuts.Poser(faits.Select(t => t.Id), appli ? "Installée" : "Non appliqué");
                if (appli) Statuts.LireAppx(); else Statuts.Rafraichir();
                Actualiser();
                string msg;
                Action annuler = null;
                bool ok = faits.Count > 0;
                if (faits.Count == 1 && liste.Count == 1)
                {
                    var t = faits[0];
                    if (Programme.Simulation) msg = t.Nom + " : simulé, rien n'a été écrit.";
                    else if (appli) msg = t.Nom + (t.LotApplis ? " : applis réinstallées." : " : appli réinstallée.");
                    else msg = t.Nom + (t.EstService ? " : le service peut de nouveau démarrer." : " : remis comme Windows de base.");
                }
                else if (ok)
                {
                    bool svc = faits.All(t => t.EstService);
                    msg = Programme.Simulation ? U.Pluriel(faits.Count, "réglage simulé", "réglages simulés") + ", rien n'a été écrit."
                        : svc ? U.Pluriel(faits.Count, "service peut", "services peuvent") + " de nouveau démarrer."
                        : U.Pluriel(faits.Count, "réglage remis", "réglages remis") + " comme Windows de base.";
                    if (faits.Count < liste.Count) msg += " " + U.Pluriel(liste.Count - faits.Count, "pas fait", "pas faits") + " : voir le journal.";
                }
                else if (codes.ContainsValue("STORE")) msg = "Le Microsoft Store s'ouvre : clique sur « Obtenir » pour réinstaller.";
                else if (codes.ContainsValue("SANSSTORE")) msg = "Pas de Microsoft Store sur ce PC : installe-le d'abord (page Outils), puis réessaie.";
                else msg = "Pas fait : le détail est dans le journal en bas.";
                if (ok && !appli)
                {
                    var remis = faits.ToList();
                    annuler = delegate
                    {
                        var l = remis.Where(t => !Allume(t) && Confirmer(t)).ToList();
                        if (l.Count > 0) Lancer(l, true, couleur, null);
                    };
                }
                Toast.Montrer(msg, annuler, couleur, ok || codes.ContainsValue("STORE"));
            }, true);
        }

        // Orange, rouge, définitif, « pas pour ce PC » ou qui affaiblit une protection de Windows : je demande avant.
        // Vert : c'est fait tout de suite.
        static bool Confirmer(Reglage t)
        {
            if (t.Niveau == "S" && !t.Irreversible && t.Incompatible == null && t.Protection == null) return true;
            return Boite.Reglage(t, false) == MessageBoxResult.Yes;
        }

        // ----- Groupes de services : tout un groupe d'un coup -----
        // Services du groupe encore à couper (pas déjà coupés, pas bloqués, pas en cours).
        public static List<Reglage> ACouper(IEnumerable<Reglage> l)
        {
            return l.Where(t => !Allume(t) && Bloque(t) == null && !EnCours.Contains(t.Id)).ToList();
        }

        // Gardés d'après ce que tu as dit utiliser (NAS, imprimante, Bluetooth…).
        public static List<Reglage> GardesParUsages(IEnumerable<Reglage> l)
        {
            var u = QuestionsServices.UsagesGardes();
            return l.Where(t => t.Usages != null && t.Usages.Any(x => u.Contains(x))).ToList();
        }

        public static void CouperGroupe(ElemGroupe g)
        {
            var reste = ACouper(g.Visibles());
            if (reste.Count == 0) { Toast.Montrer("Tout ce groupe est déjà coupé.", null, g.Couleur, true); return; }
            var l = QuestionsServices.Demander(g, reste, false);
            if (l == null || l.Count == 0) return;
            Lancer(l, true, g.Couleur, "groupe");
        }

        public static void RemettreGroupe(ElemGroupe g)
        {
            var l = g.Visibles().Where(t => Etat.Contient(t.Id) && !EnCours.Contains(t.Id)).ToList();
            if (l.Count == 0) { LaisserDemarrerGroupe(g); return; }
            var c = new ContenuBoite();
            c.Barre = "Services";
            c.Titre = "Remettre comme avant " + (l.Count > 1 ? "les " + l.Count + " services coupés" : "le service coupé") + " du groupe « " + g.Texte + " » ?";
            c.Intro = "Chaque service retrouve exactement le démarrage qu'il avait avant que Tweakium le coupe. Redémarre ensuite le PC pour finir.";
            c.Glyphe = "E7A7";
            c.Choix.Add(new Choix("Annuler", MessageBoxResult.No));
            c.Choix.Add(new Choix("Remettre comme avant", MessageBoxResult.Yes) { Principal = true });
            c.SiFerme = MessageBoxResult.No;
            if (Boite.Montrer(c) != MessageBoxResult.Yes) return;
            Lancer(l, false, g.Couleur, "groupe");
        }

        // Groupe dont les services étaient déjà coupés avant Tweakium (par Windows, un autre outil ou le profil de l'ISO) :
        // il n'y a pas de valeur d'avant, alors ils repassent en Manuel (en Automatique ceux que le réglage voulait en Manuel).
        static void LaisserDemarrerGroupe(ElemGroupe g)
        {
            var l = g.Visibles().Where(t => !EnCours.Contains(t.Id) && ModeRetour(t) == "Défaut").ToList();
            if (l.Count == 0) return;
            var c = new ContenuBoite();
            c.Barre = "Services";
            c.Titre = "Laisser de nouveau démarrer " + (l.Count > 1 ? "les " + l.Count + " services" : "le service") + " du groupe « " + g.Texte + " » ?";
            c.Intro = "Ils étaient déjà coupés avant Tweakium (par Windows ou un autre outil) : ils pourront de nouveau démarrer quand Windows en a besoin. Redémarre ensuite le PC pour finir.";
            c.Glyphe = "E7A7";
            c.Choix.Add(new Choix("Annuler", MessageBoxResult.No));
            c.Choix.Add(new Choix("Laisser démarrer", MessageBoxResult.Yes) { Principal = true });
            c.SiFerme = MessageBoxResult.No;
            if (Boite.Montrer(c) != MessageBoxResult.Yes) return;
            LancerRetour(l, "Défaut", g.Couleur);
        }

        // ----- Lot d'une catégorie (effets visuels : « Tout couper » / « Tout remettre », comme les choix de Windows) -----
        public static void AllumerLot(IEnumerable<Reglage> l, string couleur)
        {
            var reste = l.Where(t => Materiel.Visible(t) && !Allume(t) && Bloque(t) == null && !EnCours.Contains(t.Id)).ToList();
            if (reste.Count == 0) return;
            reste = reste.Where(t => Confirmer(t)).ToList();
            if (reste.Count > 0) Lancer(reste, true, couleur, "tous");
        }

        // Ce que Tweakium a fait est remis comme avant ; ce qui était déjà réglé ainsi revient au réglage de base de Windows.
        public static void EteindreLot(IEnumerable<Reglage> l, string couleur)
        {
            var vis = l.Where(t => !EnCours.Contains(t.Id)).ToList();
            var faits = vis.Where(t => Etat.Contient(t.Id)).ToList();
            var deBase = vis.Where(t => !Etat.Contient(t.Id) && ModeRetour(t) == "Défaut").ToList();
            if (faits.Count > 0) Lancer(faits, false, couleur, "tous");
            if (deBase.Count > 0) LancerRetour(deBase, "Défaut", couleur);
        }

        public static void ToutActiver(string cle, string couleur)
        {
            var l = Verts(cle);
            if (l.Count == 0) { Toast.Montrer("Tous les réglages sans risque de cette page sont déjà activés.", null, couleur, true); return; }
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
            foreach (string id in ids) { EnCours.Add(id); vers[id] = allumer; }
            Actualiser();
            if (allumer && !pointFait) Toast.Montrer("Je crée d'abord un point de restauration (une seule fois par session), puis j'applique…", null, couleur, true);
            Moteur.Appeler(allumer ? "Invoke-MoteurDirect" : "Undo-MoteurIds", Moteur.P("Ids", ids), delegate (List<object> res)
            {
                foreach (string id in ids) { EnCours.Remove(id); vers.Remove(id); }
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
                if (allumer) msg = n + (Programme.Simulation ? (pl ? " simulés, rien n'a été écrit." : " simulé, rien n'a été écrit.") : svc ? (pl ? " coupés." : " coupé.") : (pl ? " activés sur ton PC." : " activé sur ton PC."));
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
    public class ElemReglage : Element, ILigneBloc
    {
        public Reglage T;
        public string Couleur;
        CheckBox bascule;
        TextBlock etat, note, nom, desc;
        StackPanel textes;
        Button details;
        Border carte, panneau;
        bool detailFait;
        bool joint, derniere;                   // collée sous le titre de sa catégorie ; dernière ligne du bloc
        Brush bord;

        public ElemReglage(Reglage t, string couleur) { T = t; Couleur = couleur; }
        public bool Correspond(string q)
        {
            return (q.Length == 0 || (T.TexteRecherche ?? T.Nom ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) && Materiel.Visible(T) && !PageServices.Absent(T);
        }

        // Une ligne par réglage : le nom (petit carré du risque devant, « Prudence » ou « Risqué » en couleur après),
        // une phrase courte en dessous, puis « Détails » et l'interrupteur. Le texte complet est dans « Détails ».
        protected override UIElement Construire()
        {
            carte = new Border();
            carte.Background = Coul.P(Coul.Carte);
            PoserForme();
            var pile = new StackPanel();
            var g = U.Grille("*", "Auto", "Auto");

            textes = new StackPanel();
            textes.VerticalAlignment = VerticalAlignment.Center;
            textes.Margin = new Thickness(0, 0, 16, 0);
            var tete = U.Grille("Auto", "*");
            var carre = new Border();
            carre.Width = 8; carre.Height = 8;
            carre.CornerRadius = new CornerRadius(2);
            carre.Background = Coul.P(Coul.Niveau(T.Niveau));
            carre.Margin = new Thickness(0, 8, 10, 0);
            carre.VerticalAlignment = VerticalAlignment.Top;
            carre.ToolTip = L.T(Coul.NomNiveau(T.Niveau));
            var ligne = new WrapPanel();
            nom = U.Gras("", Coul.Texte, Police.Nom);
            PoserNom();
            nom.Margin = new Thickness(0, 0, 10, 0);
            nom.VerticalAlignment = VerticalAlignment.Center;
            ligne.Children.Add(nom);
            if (T.Niveau == "A" || T.Niveau == "C")
            {
                var risque = U.Gras(Coul.NomNiveau(T.Niveau), Coul.Niveau(T.Niveau), Police.Petit);
                risque.TextWrapping = TextWrapping.NoWrap;
                risque.Margin = new Thickness(0, 1, 10, 0);
                risque.VerticalAlignment = VerticalAlignment.Center;
                risque.ToolTip = L.T(T.Niveau == "C" ? "Risqué : je te demande avant, jamais activé d'office" : "Prudence : je te demande avant");
                ligne.Children.Add(risque);
            }
            if (T.Irreversible)
            {
                var definitif = U.Gras("Définitif", Coul.Discret, Police.Petit);
                definitif.TextWrapping = TextWrapping.NoWrap;
                definitif.Margin = new Thickness(0, 1, 10, 0);
                definitif.VerticalAlignment = VerticalAlignment.Center;
                definitif.ToolTip = L.T("Ne s'annule pas avec l'interrupteur");
                ligne.Children.Add(definitif);
            }
            U.Cellule(tete, carre, 0); U.Cellule(tete, ligne, 1);
            textes.Children.Add(tete);
            desc = U.Texte(TextesSimples.Court(T), Coul.Sous, Police.Corps, new Thickness(17, 2, 0, 0));
            desc.TextWrapping = TextWrapping.NoWrap;
            desc.TextTrimming = TextTrimming.CharacterEllipsis;
            textes.Children.Add(desc);
            note = U.Texte("", Coul.Discret, Police.Petit, new Thickness(17, 4, 0, 0));
            note.Visibility = Visibility.Collapsed;
            textes.Children.Add(note);

            details = U.BoutonDetails(T.Nom, BasculerDetails);
            U.DeplieAuClic(textes, BasculerDetails);

            var droite = U.Pile(Orientation.Horizontal);
            droite.VerticalAlignment = VerticalAlignment.Center;
            etat = U.Gras("", Coul.Discret, Police.Corps);
            etat.Width = 112;
            etat.TextAlignment = TextAlignment.Right;
            etat.TextWrapping = TextWrapping.NoWrap;
            etat.TextTrimming = TextTrimming.CharacterEllipsis;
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
            droite.Children.Add(details);
            droite.Children.Add(bascule);

            U.Cellule(g, textes, 0); U.Cellule(g, droite, 2);
            pile.Children.Add(g);

            // « Détails » : un fond plus sombre, sans bordure (pas de cartes dans des cartes), aligné sur le texte de la ligne.
            panneau = new Border();
            panneau.Visibility = Visibility.Collapsed;
            panneau.Background = Coul.P(Coul.Barre);
            panneau.CornerRadius = new CornerRadius(8);
            panneau.Margin = new Thickness(17, 10, 0, 2);
            panneau.Padding = new Thickness(14, 12, 14, 12);
            pile.Children.Add(panneau);
            carte.Child = pile;
            return carte;
        }

        // Dans un bloc : pas d'arrondi, un trait au-dessus ; la dernière ligne ferme le bloc. Sinon : une carte à part.
        public void Placer(bool j, bool d, Brush b)
        {
            joint = j; derniere = d; bord = b;
            PoserForme();
        }

        void PoserForme()
        {
            if (carte == null) return;
            carte.BorderBrush = bord ?? Coul.P(Coul.Bord);
            if (joint)
            {
                carte.CornerRadius = derniere ? new CornerRadius(0, 0, 12, 12) : new CornerRadius(0);
                carte.BorderThickness = new Thickness(1, 1, 1, derniere ? 1 : 0);
                carte.Margin = new Thickness(0, 0, 0, derniere ? 10 : 0);
                carte.Padding = new Thickness(16, 10, 14, 10);
            }
            else
            {
                carte.CornerRadius = new CornerRadius(12);
                carte.BorderThickness = new Thickness(1);
                carte.Margin = new Thickness(0, 0, 0, 8);
                carte.Padding = new Thickness(16, 12, 14, 12);
            }
        }

        // Nom en clair ; pour un service, son nom technique en petit et en gris à la suite (utile pour chercher).
        void PoserNom()
        {
            string texte = TextesSimples.Nom(T);
            nom.Inlines.Clear();
            nom.Inlines.Add(new System.Windows.Documents.Run(L.T(texte)));
            if (!T.EstService || T.Services.Count == 0) return;
            string sv = T.Services[0].Nom;
            if (string.IsNullOrEmpty(sv) || texte.IndexOf("(" + sv + ")", StringComparison.OrdinalIgnoreCase) >= 0) return;
            nom.Inlines.Add(U.NomTechnique(sv));
        }

        // Pour les captures avant/après : remet les textes selon TextesSimples.Anciens.
        public void MontrerTextes()
        {
            var v = Visuel;
            if (v == null || nom == null) return;
            PoserNom();
            desc.Text = L.T(TextesSimples.Court(T));
            if (detailFait) panneau.Child = Infos.Details(T, Couleur);
        }

        // Pour les captures : ouvre « Détails » (construit la ligne si besoin).
        public void OuvrirDetails()
        {
            var v = Visuel;
            if (v != null && panneau != null && panneau.Visibility != Visibility.Visible) BasculerDetails();
        }

        void BasculerDetails()
        {
            if (!detailFait) { panneau.Child = Infos.Details(T, Couleur); detailFait = true; }
            bool ouvrir = panneau.Visibility != Visibility.Visible;
            panneau.Visibility = ouvrir ? Visibility.Visible : Visibility.Collapsed;
            U.MajDetails(details, ouvrir);
        }

        public override void Actualiser()
        {
            bool on = Direct.Allume(T);
            string bloque = Direct.Bloque(T);
            bascule.IsChecked = on;
            bascule.IsEnabled = bloque == null;
            string s = Statuts.De(T.Id);
            // À droite, seulement ce qui compte : rien quand le réglage n'est pas fait (l'interrupteur le dit déjà).
            string txt, coul;
            if (Direct.EnCours.Contains(T.Id)) { txt = "En cours…"; coul = Coul.Sous; }
            else if (Etat.Contient(T.Id))
            {
                if (Programme.Simulation) { txt = "Simulé"; coul = Coul.Sous; }
                else { txt = T.EstService ? "Coupé" : "Activé"; coul = Couleur; }
            }
            else if (Direct.Definitifs.Contains(T.Id)) { txt = "Fait (définitif)"; coul = Couleur; }
            else if (s == "Déjà en place") { txt = T.EstService ? "Déjà coupé" : "Déjà fait"; coul = Coul.Sous; }
            else if (s == "Absente") { txt = T.LotApplis ? "Déjà supprimées" : "Déjà supprimée"; coul = Coul.Sous; }
            else if (s == "Absent") { txt = "Absent"; coul = Coul.Discret; }
            else { txt = ""; coul = Coul.Discret; }
            etat.Text = L.T(txt);
            etat.Foreground = Coul.P(coul);
            etat.ToolTip = txt.Length > 0 ? L.T(txt) : null;
            string retour = on ? Direct.ModeRetour(T) : null;
            bascule.ToolTip = bloque ?? (retour == "Appli" ? (T.LotApplis ? "Éteins pour réinstaller ces applis." : "Éteins pour réinstaller l'appli.")
                                       : retour == "Défaut" ? (T.EstService ? "Éteins pour que le service puisse de nouveau démarrer." : "Éteins pour remettre le réglage de base de Windows.")
                                       : on ? (T.EstService ? "Éteins pour remettre le service comme avant." : "Éteins pour remettre comme avant.")
                                       : (T.Niveau == "S" && !T.Irreversible ? "Allume : c'est fait tout de suite." : "Allume : je te demande avant de le faire."));

            // Sous la phrase, seulement ce qui empêche de l'utiliser ici (l'état d'un service est dans « Détails »),
            // ou ce qui le rend inutile (un autre réglage déjà fait) : la ligne est alors grisée.
            string inc = T.Incompatible;
            string inutile = inc == null ? Direct.Inutile(T) : null;
            // Un réglage qui affaiblit une protection de Windows le dit toujours, en orange ou en rouge.
            bool protection = inc == null && inutile == null && T.Protection != null;
            note.Text = inc != null ? L.T("Pas pour ce PC : " + inc) : inutile != null ? L.T(inutile)
                      : protection ? L.T("Affaiblit la sécurité de Windows : " + T.Protection) : "";
            note.Foreground = Coul.P(protection ? Coul.Niveau(T.Niveau == "C" ? "C" : "A") : Coul.Discret);
            note.Visibility = note.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            if (textes != null) textes.Opacity = inutile != null ? 0.55 : 1;
            if (detailFait && panneau.Visibility == Visibility.Visible) panneau.Child = Infos.Details(T, Couleur);
        }
    }

    // ----- Titre de section : « Jeu », et combien sont activés -----
    // Pages de réglages : chaque catégorie est un bloc (icône, nom, une phrase, « 3 sur 7 activés » et une barre) qui
    // s'ouvre d'un clic ; ses réglages s'affichent collés en dessous. Sur les grandes pages, les blocs sont fermés d'office.
    public class ElemTitreSection : Element, ITeteBloc
    {
        public string Texte, Fixe;              // Fixe : texte à droite du titre quand il n'y a rien à compter
        public List<Reglage> Reglages = new List<Reglage>();
        // Section repliable (thème Repliable, ex. Navigateurs : un menu par navigateur) : carte cliquable, chevron et icône.
        public bool Repliable, Replie;
        public string Glyphe, Couleur, CleRepli;
        public Action QuandBascule;             // la page se refiltre
        public static readonly Dictionary<string, bool> Replis = new Dictionary<string, bool>();   // gardé pendant la session
        public static bool EstReplie(string cle) { bool v; return !Replis.TryGetValue(cle, out v) || v; }
        // Section repliable -> site et identifiant winget de son logo (IconesSites.Logo).
        static readonly Dictionary<string, string[]> LogosSections = new Dictionary<string, string[]>
        {
            { "Google Chrome", new[] { "https://www.google.com/chrome/", "Google.Chrome" } },
            { "Brave", new[] { "https://brave.com/", "Brave.Brave" } },
            { "Firefox", new[] { "https://www.mozilla.org/firefox/", "Mozilla.Firefox" } },
            { "Microsoft Edge", new[] { "https://www.microsoft.com/edge", "Microsoft.Edge" } },
        };
        // Catégorie d'une page de réglages : un bloc (Phrase sous le titre). FermeeDOffice : fermée tant qu'on ne l'a pas ouverte.
        public bool Bloc, FermeeDOffice;
        public string Phrase;
        // Autres sections : titre simple qu'on replie d'un clic (Repli : état retenu d'un lancement à l'autre).
        public string Cle;                      // Repli.Cle (posée par la page)
        public bool Fige;                       // recherche en cours : tout est déplié
        TextBlock compte;
        Button chevron;
        TitreRepliable repliable;
        Border cadre, plein;
        bool joint;
        const double LargeurBarre = 88;

        public bool Fermee { get { return !Repliable && Cle != null && !Fige && Repli.Est(Cle, Bloc && FermeeDOffice); } }

        public bool Joignable { get { return Bloc || Repliable; } }
        public Brush Bord { get { return Repliable ? Coul.PA(string.IsNullOrEmpty(Couleur) ? Coul.Sous : Couleur, 0x4D) : Coul.P(Coul.Bord); } }
        public void Joindre(bool j) { joint = j; PoserForme(); }

        protected override UIElement Construire()
        {
            if (Repliable) return Carte();
            if (Bloc) return CarteBloc();
            var sp = U.Pile(Orientation.Horizontal);
            sp.Margin = new Thickness(2, 22, 0, 10);
            var t = U.Titre(Texte, Police.Section);
            t.VerticalAlignment = VerticalAlignment.Bottom;
            compte = U.Texte("", Coul.Sous, Police.Corps, new Thickness(12, 0, 0, 2));
            compte.VerticalAlignment = VerticalAlignment.Bottom;
            sp.Children.Add(t);
            sp.Children.Add(compte);
            if (Cle == null) return sp;
            sp.Margin = new Thickness(0);
            repliable = new TitreRepliable(Cle, Texte, sp, QuandBascule);
            repliable.Margin = new Thickness(0, 12, 0, 4);
            return repliable;
        }

        // Bloc d'une catégorie : toute la carte s'ouvre ou se ferme d'un clic (le chevron aussi, au clavier).
        UIElement CarteBloc()
        {
            string c = string.IsNullOrEmpty(Couleur) ? Coul.Sous : Couleur;
            cadre = new Border();
            cadre.Background = Coul.P(Coul.Carte);
            cadre.BorderBrush = Coul.P(Coul.Bord);
            cadre.Padding = new Thickness(14, 12, 12, 12);
            cadre.Cursor = Cursors.Hand;
            cadre.MouseEnter += delegate { if (!Fige) cadre.Background = Coul.P(Coul.Survol); };
            cadre.MouseLeave += delegate { cadre.Background = Coul.P(Coul.Carte); };
            var g = U.Grille("Auto", "*", "Auto", "Auto");
            var ic = U.Icone(string.IsNullOrEmpty(Glyphe) ? "E713" : Glyphe, c, 42, 10, 19);
            ic.Margin = new Thickness(0, 0, 14, 0);
            ic.VerticalAlignment = VerticalAlignment.Center;
            var textes = new StackPanel();
            textes.VerticalAlignment = VerticalAlignment.Center;
            textes.Margin = new Thickness(0, 0, 16, 0);
            var t = U.Titre(Texte, Police.Carte);
            t.TextWrapping = TextWrapping.NoWrap;
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            textes.Children.Add(t);
            if (!string.IsNullOrEmpty(Phrase))
            {
                var ph = U.Texte(Phrase, Coul.Sous, Police.Corps, new Thickness(0, 2, 0, 0));
                ph.TextWrapping = TextWrapping.NoWrap;
                ph.TextTrimming = TextTrimming.CharacterEllipsis;
                textes.Children.Add(ph);
            }
            var droite = new StackPanel();
            droite.VerticalAlignment = VerticalAlignment.Center;
            compte = U.Texte("", Coul.Sous, Police.Corps);
            compte.TextWrapping = TextWrapping.NoWrap;
            compte.HorizontalAlignment = HorizontalAlignment.Right;
            droite.Children.Add(compte);
            var barre = new Border();
            barre.Width = LargeurBarre; barre.Height = 4;
            barre.CornerRadius = new CornerRadius(2);
            barre.Background = Coul.PA(Coul.Texte, 0x1F);
            barre.HorizontalAlignment = HorizontalAlignment.Right;
            barre.Margin = new Thickness(0, 8, 0, 0);
            plein = new Border();
            plein.Height = 4; plein.Width = 0;
            plein.CornerRadius = new CornerRadius(2);
            plein.Background = Coul.P(c);
            plein.HorizontalAlignment = HorizontalAlignment.Left;
            barre.Child = plein;
            droite.Children.Add(barre);
            chevron = U.BoutonIcone("E70D", Texte, BasculerBloc);
            chevron.Margin = new Thickness(12, 0, 0, 0);
            chevron.VerticalAlignment = VerticalAlignment.Center;
            U.Cellule(g, ic, 0); U.Cellule(g, textes, 1); U.Cellule(g, droite, 2); U.Cellule(g, chevron, 3);
            cadre.Child = g;
            cadre.MouseLeftButtonUp += delegate (object s, MouseButtonEventArgs e)
            {
                if (Fige || ElemGroupe.Dans(e.OriginalSource as DependencyObject, chevron)) return;
                BasculerBloc();
            };
            PoserForme();
            return cadre;
        }

        void BasculerBloc()
        {
            if (Fige || Cle == null) return;
            Repli.Mettre(Cle, !Repli.Est(Cle, FermeeDOffice));
            PoserForme();
            if (QuandBascule != null) QuandBascule();
        }

        // Ouvert : arrondi en haut seulement, les lignes se collent dessous. Fermé : une carte entière.
        void PoserForme()
        {
            if (cadre == null) return;
            if (Repliable)
            {
                cadre.CornerRadius = joint ? new CornerRadius(12, 12, 0, 0) : new CornerRadius(12);
                cadre.Margin = new Thickness(0, 10, 0, joint ? 0 : 6);
                return;
            }
            cadre.CornerRadius = joint ? new CornerRadius(12, 12, 0, 0) : new CornerRadius(12);
            cadre.BorderThickness = joint ? new Thickness(1, 1, 1, 0) : new Thickness(1);
            cadre.Margin = new Thickness(0, 0, 0, joint ? 0 : 10);
            if (chevron == null) return;
            bool ferme = Fermee;
            chevron.Content = U.Chr(ferme ? "E70D" : "E70E");
            string info = L.T((ferme ? "Déplier : " : "Replier : ") + Texte);
            chevron.ToolTip = info;
            System.Windows.Automation.AutomationProperties.SetName(chevron, info);
            chevron.Visibility = Fige ? Visibility.Hidden : Visibility.Visible;
            cadre.Cursor = Fige ? null : Cursors.Hand;
        }

        UIElement Carte()
        {
            string c = string.IsNullOrEmpty(Couleur) ? Coul.Sous : Couleur;
            cadre = new Border();
            cadre.Margin = new Thickness(0, 10, 0, 6);
            cadre.Padding = new Thickness(10, 10, 16, 10);
            cadre.CornerRadius = new CornerRadius(12);
            cadre.Background = Coul.PA(c, 0x12);
            cadre.BorderBrush = Coul.PA(c, 0x4D);
            cadre.BorderThickness = new Thickness(1);
            cadre.Cursor = Cursors.Hand;
            cadre.MouseEnter += delegate { cadre.Background = Coul.PA(c, 0x1E); };
            cadre.MouseLeave += delegate { cadre.Background = Coul.PA(c, 0x12); };
            var g = U.Grille("Auto", "Auto", "*", "Auto");
            chevron = U.BoutonIcone(Replie ? "E76C" : "E70D", (Replie ? "Déplier : " : "Replier : ") + Texte, Basculer);
            chevron.Margin = new Thickness(0, 0, 8, 0);
            chevron.VerticalAlignment = VerticalAlignment.Center;
            var ic = U.Icone(string.IsNullOrEmpty(Glyphe) ? "E713" : Glyphe, c, 34, 9, 17);
            // Navigateurs : le vrai logo (embarqué dans l'exe, engine\icons) dans le même carré ; « Tous les navigateurs » garde son glyphe.
            string[] logo;
            BitmapSource b = LogosSections.TryGetValue(Texte ?? "", out logo) ? IconesSites.Logo(logo[0], logo[1]) : null;
            if (b != null)
            {
                var img = new Image();
                img.Width = 22; img.Height = 22;
                img.Source = b;
                img.HorizontalAlignment = HorizontalAlignment.Center;
                img.VerticalAlignment = VerticalAlignment.Center;
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                ic.Child = img;
            }
            ic.Margin = new Thickness(0, 0, 12, 0);
            ic.VerticalAlignment = VerticalAlignment.Center;
            var t = U.Titre(Texte, Police.Section);
            t.VerticalAlignment = VerticalAlignment.Center;
            compte = U.Gras("", Coul.Sous, Police.Corps);
            compte.VerticalAlignment = VerticalAlignment.Center;
            compte.TextAlignment = TextAlignment.Right;
            U.Cellule(g, chevron, 0); U.Cellule(g, ic, 1); U.Cellule(g, t, 2); U.Cellule(g, compte, 3);
            cadre.Child = g;
            cadre.MouseLeftButtonUp += delegate (object s, MouseButtonEventArgs e)
            {
                if (ElemGroupe.Dans(e.OriginalSource as DependencyObject, chevron)) return;
                Basculer();
            };
            PoserForme();
            return cadre;
        }

        public void Basculer()
        {
            Replie = !Replie;
            if (CleRepli != null) Replis[CleRepli] = Replie;
            if (chevron != null)
            {
                chevron.Content = U.Chr(Replie ? "E76C" : "E70D");
                chevron.ToolTip = L.T((Replie ? "Déplier : " : "Replier : ") + Texte);
            }
            if (QuandBascule != null) QuandBascule();
        }

        public override void Actualiser()
        {
            if (repliable != null) { repliable.Fige = Fige; repliable.Maj(); }
            if (Bloc) PoserForme();
            if (Fixe != null) { compte.Text = L.T(Fixe); return; }
            var vis = Reglages.Where(x => Materiel.Visible(x)).ToList();
            int n = vis.Count(x => Direct.Allume(x));
            bool svc = vis.Count > 0 && vis.All(x => x.EstService);
            compte.Text = L.T(n + " sur " + vis.Count + (svc ? (n > 1 ? " coupés" : " coupé") : (n > 1 ? " activés" : " activé")));
            if (plein != null) plein.Width = vis.Count == 0 ? 0 : Math.Round(LargeurBarre * n / vis.Count);
        }
    }

    // ----- Bandeau en haut d'une page : « 15 réglages sans risque pas encore activés sur cette page » + « Tout activer » -----
    public class ElemBandeau : Element
    {
        public string Cle, Couleur;
        public bool Services;                   // page Services : pas de « Tout activer » (les services se choisissent un par un)
        Border cadre;
        TextBlock gras, texte;
        Button activer, remettre;

        protected override UIElement Construire()
        {
            cadre = new Border();
            cadre.CornerRadius = new CornerRadius(12);
            cadre.Padding = new Thickness(18, 10, 10, 10);
            cadre.Margin = new Thickness(0, 0, 0, 12);
            cadre.MinHeight = 56;
            cadre.Background = Coul.PA(Couleur, 0x14);
            cadre.BorderBrush = Coul.PA(Couleur, 0x59);
            cadre.BorderThickness = new Thickness(1);
            var g = U.Grille("*", "Auto", "Auto");
            // Une seule ligne : le nombre en gras, la suite en clair.
            var phrase = new WrapPanel();
            phrase.VerticalAlignment = VerticalAlignment.Center;
            phrase.Margin = new Thickness(0, 0, 12, 0);
            gras = U.Gras("", Coul.Texte, Police.Nom);
            gras.Margin = new Thickness(0, 0, 6, 0);
            texte = U.Texte("", Coul.Neutre, Police.Nom);
            phrase.Children.Add(gras);
            phrase.Children.Add(texte);
            remettre = U.Bouton("Remettre la page comme avant", delegate { Direct.RemettreCommeAvant(Cle, Couleur); }, "BoutonLien", "E7A7");
            remettre.Margin = new Thickness(0, 0, 8, 0);
            remettre.VerticalAlignment = VerticalAlignment.Center;
            activer = U.Bouton("Tout activer", delegate { Direct.ToutActiver(Cle, Couleur); }, "BoutonAccent", null);
            activer.Background = Coul.Fixe(Couleur);
            activer.BorderBrush = Coul.Fixe(Couleur);
            activer.Foreground = Coul.Fixe(Coul.Encre);
            activer.FontSize = Police.Nom;
            activer.Padding = new Thickness(18, 8, 18, 8);
            activer.Margin = new Thickness(0);
            activer.VerticalAlignment = VerticalAlignment.Center;
            U.Cellule(g, phrase, 0); U.Cellule(g, remettre, 1); U.Cellule(g, activer, 2);
            cadre.Child = g;
            return cadre;
        }

        public override void Actualiser()
        {
            int faits = Direct.DeLaPage(Cle).Count(t => Etat.Contient(t.Id));
            if (Services)
            {
                gras.Text = L.T(U.Pluriel(faits, "service coupé", "services coupés"));
                texte.Text = L.T("par Tweakium. Chacun se remet comme avant avec son interrupteur.");
                activer.Visibility = Visibility.Collapsed;
                cadre.Visibility = faits > 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            else
            {
                int n = Direct.Verts(Cle).Count;
                if (n == 0)
                {
                    gras.Text = "";
                    gras.Visibility = Visibility.Collapsed;
                    texte.Text = L.T("Tous les réglages sans risque de cette page sont déjà activés.");
                }
                else
                {
                    gras.Visibility = Visibility.Visible;
                    gras.Text = L.T(U.Pluriel(n, "réglage sans risque", "réglages sans risque"));
                    texte.Text = L.T(n > 1 ? "pas encore activés sur cette page" : "pas encore activé sur cette page");
                }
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
            return q.Length == 0 || (S.Nom + " " + S.Ligne + " " + S.Description + " " + S.Fichier + " script").IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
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
            var nom = U.Gras(S.Nom, Coul.Texte, Police.Nom);
            nom.Margin = new Thickness(0, 0, 12, 2);
            ligne.Children.Add(nom);
            ligne.Children.Add(U.Risque(S.Niveau));
            textes.Children.Add(ligne);
            bool simple = !TextesSimples.Anciens && !string.IsNullOrEmpty(S.Ligne);
            var desc = U.Texte(U.Resume(simple ? S.Ligne : S.Description, simple ? 280 : 170), Coul.Sous, Police.Corps, new Thickness(0, 4, 0, 0));
            desc.LineHeight = 19;
            textes.Children.Add(desc);

            Action basculer = delegate
            {
                bool ouvrir = panneau.Visibility != Visibility.Visible;
                if (ouvrir && panneau.Child == null) panneau.Child = Infos.DetailsScript(S);
                panneau.Visibility = ouvrir ? Visibility.Visible : Visibility.Collapsed;
                U.MajDetails(details, ouvrir);
            };
            details = U.BoutonDetails(S.Nom, basculer);
            U.DeplieAuClic(textes, basculer);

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
                b.Padding = new Thickness(16, 8, 16, 8);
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
    public class ElemGarde : Element, ILigneBloc
    {
        public ServiceGarde S;
        Border carte, panneau;
        Button details;
        bool joint, derniere;
        Brush bord;
        public ElemGarde(ServiceGarde s) { S = s; }
        public bool Correspond(string q)
        {
            return q.Length == 0 || (S.Affiche + " " + S.Nom + " " + S.Court + " " + S.Description).IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
        }
        protected override UIElement Construire()
        {
            carte = new Border();
            carte.Background = Coul.P(Coul.Carte);
            PoserForme();
            var pile = new StackPanel();
            var g = U.Grille("*", "Auto", "Auto");
            var textes = new StackPanel();
            textes.VerticalAlignment = VerticalAlignment.Center;
            textes.Margin = new Thickness(0, 0, 16, 0);
            var titre = U.Gras(S.Affiche, Coul.Texte, Police.Nom);
            titre.Inlines.Add(U.NomTechnique(S.Nom));
            textes.Children.Add(titre);
            var d = U.Texte(string.IsNullOrEmpty(S.Court) ? U.Resume(S.Description, 280) : S.Court, Coul.Sous, Police.Corps, new Thickness(0, 2, 0, 0));
            d.TextWrapping = TextWrapping.NoWrap;
            d.TextTrimming = TextTrimming.CharacterEllipsis;
            textes.Children.Add(d);
            details = U.BoutonDetails(S.Affiche, BasculerDetails);
            U.DeplieAuClic(textes, BasculerDetails);
            var droite = U.Pile(Orientation.Horizontal);
            droite.VerticalAlignment = VerticalAlignment.Center;
            var gl = U.Glyphe("E72E", 14, Coul.Sous);
            gl.Margin = new Thickness(0, 0, 8, 0);
            droite.Children.Add(gl);
            droite.Children.Add(U.Gras("À garder", Coul.Sous, Police.Corps));
            droite.ToolTip = L.T("Tweakium ne propose pas de le couper : ça casserait une fonction importante de Windows.");
            U.Cellule(g, textes, 0); U.Cellule(g, details, 1); U.Cellule(g, droite, 2);
            pile.Children.Add(g);
            panneau = new Border();
            panneau.Visibility = Visibility.Collapsed;
            panneau.Background = Coul.P(Coul.Barre);
            panneau.CornerRadius = new CornerRadius(8);
            panneau.Margin = new Thickness(0, 10, 0, 2);
            panneau.Padding = new Thickness(14, 12, 14, 12);
            pile.Children.Add(panneau);
            carte.Child = pile;
            return carte;
        }

        void BasculerDetails()
        {
            if (panneau.Child == null)
            {
                var sp = new StackPanel();
                var x = U.Texte(S.Description, Coul.Texte, Police.Nom, new Thickness(2, 0, 0, 0));
                x.LineHeight = 21;
                x.MaxWidth = 900;
                x.HorizontalAlignment = HorizontalAlignment.Left;
                sp.Children.Add(x);
                if (!string.IsNullOrEmpty(S.Casse))
                {
                    var c = Infos.Tuile("E7BA", Coul.Rouge, "Le couper casse", S.Casse, -1);
                    c.Margin = new Thickness(0, 14, 0, 0);
                    sp.Children.Add(c);
                }
                panneau.Child = sp;
            }
            bool ouvrir = panneau.Visibility != Visibility.Visible;
            panneau.Visibility = ouvrir ? Visibility.Visible : Visibility.Collapsed;
            U.MajDetails(details, ouvrir);
        }

        public void Placer(bool j, bool d, Brush b) { joint = j; derniere = d; bord = b; PoserForme(); }

        void PoserForme()
        {
            if (carte == null) return;
            carte.BorderBrush = bord ?? Coul.P(Coul.Bord);
            carte.CornerRadius = joint ? (derniere ? new CornerRadius(0, 0, 12, 12) : new CornerRadius(0)) : new CornerRadius(12);
            carte.BorderThickness = joint ? new Thickness(1, 1, 1, derniere ? 1 : 0) : new Thickness(1);
            carte.Margin = new Thickness(0, 0, 0, joint ? (derniere ? 10 : 0) : 8);
            carte.Padding = joint ? new Thickness(16, 10, 14, 10) : new Thickness(16, 12, 14, 12);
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
        public const string PhraseCategories = "Ouvre une catégorie pour voir ses réglages.";

        // Grande page (au moins 2 catégories et plus de 12 réglages) : ses catégories sont fermées d'office.
        public static bool FermeesDOffice(string cle)
        {
            var th = Cat.Theme(cle);
            if (th == null || th.Repliable) return false;
            var l = Cat.DePage(cle).ToList();
            return l.Count > 12 && l.Select(t => t.Section).Distinct().Count() >= 2;
        }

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
            // Chaque titre de section se replie d'un clic (état retenu par page et par section).
            // Grandes pages : les catégories sont fermées tant qu'on ne les a pas ouvertes (celles ouvertes sont retenues).
            bool fermees = FermeesDOffice(Cle);
            foreach (var b in blocs)
            {
                var ts = b.Titre as ElemTitreSection;
                if (ts != null && !ts.Repliable && ts.Cle == null) { ts.Cle = Repli.Cle(Cle, ts.Texte); ts.QuandBascule = delegate { Filtrer(false); }; }
                if (ts != null && ts.Bloc) ts.FermeeDOffice = fermees;
                var es = b.Titre as ElemSection;
                if (es != null && es.Cle == null) { es.Cle = Repli.Cle(Cle, es.Texte); es.QuandBascule = delegate { Filtrer(false); }; }
            }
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
                    var lp = e as ElemLienPage;
                    if (lp != null) { if (lp.Correspond(q)) items.Add(lp); continue; }
                    var lo = e as ElemLot;
                    if (lo != null) { if (lo.Correspond(q)) items.Add(lo); continue; }
                    items.Add(e);
                }
                if (items.Count == 0) continue;
                if (b.Titre != null) liste.Add(b.Titre);
                var tb = b.Titre as ITeteBloc;
                if (!Ouvert(b.Titre, q)) { if (tb != null) tb.Joindre(false); continue; }   // bloc fermé : seulement son titre
                // Bloc ouvert : ses lignes se collent sous son titre (une seule carte), sinon chacune est une carte à part.
                bool joint = tb != null && tb.Joignable && items.All(x => x is ILigneBloc);
                if (tb != null) tb.Joindre(joint);
                Brush bord = joint ? tb.Bord : null;
                for (int i = 0; i < items.Count; i++)
                {
                    var lb = items[i] as ILigneBloc;
                    if (lb != null) lb.Placer(joint, i == items.Count - 1, bord);
                }
                liste.AddRange(items);
            }
            Elements.Remplacer(liste);
            if (haut)
            {
                var sv = ListeVirtuelle.Defilement(ListeV);
                if (sv != null) sv.ScrollToTop();
            }
        }

        // Bloc ouvert ? Une recherche les ouvre tous.
        bool Ouvert(Element titre, string q)
        {
            var gr = titre as ElemGroupe;
            if (gr != null && gr.Replie && q.Length == 0) return false;   // groupe replié (une recherche les déplie tous)
            var ts = titre as ElemTitreSection;
            if (ts != null && ts.Repliable && ts.Replie && q.Length == 0) return false;
            if (ts != null && !ts.Repliable)
            {
                if (ts.Fige != (q.Length > 0)) { ts.Fige = q.Length > 0; ts.ActualiserSiConstruit(); }
                if (ts.Fermee) return false;
            }
            var es = titre as ElemSection;
            if (es != null)
            {
                if (es.Fige != (q.Length > 0)) { es.Fige = q.Length > 0; es.ActualiserSiConstruit(); }
                if (es.Replie) return false;
            }
            return true;
        }

        // Fenêtre des nouveautés : ouvre cette catégorie (les autres gardent leur état) et la fait venir en haut de la page.
        public void OuvrirSection(string texte)
        {
            ElemTitreSection cible = null;
            foreach (var b in blocs)
            {
                var ts = b.Titre as ElemTitreSection;
                if (ts != null && !ts.Repliable && ts.Cle != null && ts.Texte == texte) { cible = ts; break; }
            }
            if (cible == null) return;
            if (cible.Fermee) { Repli.Mettre(cible.Cle, false); cible.ActualiserSiConstruit(); }
            Filtrer(false);
            if (ListeV != null) ListeVirtuelle.AllerA(ListeV, Elements.IndexOf(cible));
        }

        // Captures : chaque catégorie dans son état d'office, sauf « ouvrir » (null : aucune) qui est ouverte.
        public void EtatDOffice(string ouvrir)
        {
            foreach (var b in blocs)
            {
                var ts = b.Titre as ElemTitreSection;
                if (ts == null || ts.Repliable || ts.Cle == null) continue;
                Repli.Oublier(ts.Cle);
                if (ouvrir != null && ts.Texte == ouvrir) Repli.Mettre(ts.Cle, false);
                ts.ActualiserSiConstruit();
            }
            Filtrer(false);
        }

        // Replie (ou déplie) toutes les sections de la page ; saufPremiere : la première reste ouverte.
        public void ToutReplier(bool replier, bool saufPremiere = false)
        {
            bool premiere = true;
            foreach (var b in blocs)
            {
                string cle = b.Titre is ElemTitreSection ? ((ElemTitreSection)b.Titre).Cle : b.Titre is ElemSection ? ((ElemSection)b.Titre).Cle : null;
                if (cle == null) continue;
                Repli.Mettre(cle, replier && !(saufPremiere && premiere));
                premiere = false;
                b.Titre.ActualiserSiConstruit();
            }
            Filtrer(false);
        }

        public ElemReglage PremierReglage() { return tous.OfType<ElemReglage>().FirstOrDefault(r => r.Correspond("")); }
        public ElemReglage ReglageId(string id) { return tous.OfType<ElemReglage>().FirstOrDefault(r => string.Equals(r.T.Id, id, StringComparison.OrdinalIgnoreCase)); }

        public override void QuandFiltre() { Filtrer(true); }
        public override void QuandMateriel() { Reassembler(); }
        public override void Actualiser() { foreach (var e in tous) e.ActualiserSiConstruit(); }

        // Sections d'un thème : réglages avec leur interrupteur (plus de « Scripts à lancer » : chaque script est devenu un interrupteur ou un bouton d'Outils).
        public static List<Element> Sections(string cle, string couleur)
        {
            var res = new List<Element>();
            var sections = new List<SectionT>();
            var th = Cat.Theme(cle);
            bool repliable = th != null && th.Repliable;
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
                res.Add(new ElemTitreSection { Texte = sec.Nom, Reglages = r, Repliable = repliable, Bloc = !repliable, Phrase = sec.Phrase, Glyphe = sec.Glyphe, Couleur = couleur, CleRepli = cle + "|" + sec.Nom, Replie = repliable && ElemTitreSection.EstReplie(cle + "|" + sec.Nom) });
                foreach (var t in r) res.Add(new ElemReglage(t, couleur));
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
            // Une ligne : ce que contient la page (et, sur les grandes pages, que les catégories s'ouvrent d'un clic).
            SousTitre = (string.IsNullOrEmpty(th.Intro) ? "" : L.T(th.Intro)) + (FermeesDOffice(th.Nom) ? " " + L.T(PhraseCategories) : "");
        }
        protected override void Assembler()
        {
            tete.Add(new ElemBandeau { Cle = Cle, Couleur = Couleur });
            RangerEnBlocs(Sections(Cle, Couleur));
            foreach (var b in blocs)
            {
                var ts = b.Titre as ElemTitreSection;
                if (ts != null && ts.Repliable) ts.QuandBascule = delegate { Filtrer(false); };
            }
        }

        // Sections repliables : n'ouvre que celle-ci (null : toutes repliées). Sert aux captures.
        public void DeplierSeul(string section)
        {
            foreach (var b in blocs)
            {
                var ts = b.Titre as ElemTitreSection;
                if (ts != null && ts.Repliable && ts.Replie == (ts.Texte == section)) ts.Basculer();
            }
        }
    }

    // ----- Page Explorateur Windows : tout ce qui touche à l'Explorateur de fichiers, au même endroit (04/12) -----
    // Les réglages viennent du thème « Explorateur Windows ». En plus : le menu clic droit complet (page à part, ouverte d'ici),
    // et les outils de l'Explorateur dans la barre du bas.
    public class PageExplorateur : PageTheme
    {
        public const string Nom = "Explorateur Windows";
        public const string ActionIcones = "Reconstruire le cache des icônes";   // action de Winaero, lancée d'ici (plus dans Outils)

        public PageExplorateur(ThemeT th) : base(th) { }

        protected override void Remplir()
        {
            AjouterBouton(U.Bouton("Tout le menu clic droit", OuvrirMenu, null, "E8C1"));
            var icones = Cat.Actions.FirstOrDefault(a => a.Nom.StartsWith(ActionIcones, StringComparison.OrdinalIgnoreCase));
            if (icones != null) AjouterBouton(U.Bouton("Réparer les icônes", delegate { PageOutils.LancerAction(icones); }, null, "E8B9"));
            AjouterBouton(U.Bouton("Redémarrer l'explorateur", MenuCD.RedemarrerExplorateur, null, "E72C"));
            base.Remplir();
        }

        protected override void Assembler()
        {
            base.Assembler();
            // En tête de la catégorie « Menu clic droit » : le menu complet, entrée par entrée (Windows et tes logiciels).
            foreach (var b in blocs)
            {
                var ts = b.Titre as ElemTitreSection;
                if (ts == null || ts.Texte != "Menu clic droit") continue;
                b.Entrees.Insert(0, new ElemLienPage
                {
                    Glyphe = "E8C1", Couleur = Couleur,
                    Texte = "Tout le menu clic droit, entrée par entrée",
                    Phrase = "Celles de Windows et de tes logiciels (7-Zip, WinRAR…), avec un avant / après.",
                    Bouton = "Ouvrir", Clic = OuvrirMenu
                });
            }
        }

        public static void OuvrirMenu()
        {
            // Après le clic (comme le bouton Nvidia Profile Inspector) : la page change une fois le clic fini.
            U.Fenetre.Dispatcher.BeginInvoke(new Action(delegate { var fp = FenetrePrincipale.Instance; if (fp != null) fp.Montrer("Menu clic droit"); }));
        }
    }

    // ----- Page Interface : la catégorie « Effets visuels » commence par « Tout couper », comme le choix de Windows -----
    // « Ajuster afin d'obtenir les meilleures performances » : les cases marquées Performances (catalogue\EffetsVisuels.ps1).
    // Le lissage des polices et les miniatures n'en font pas partie.
    public class PageInterface : PageTheme
    {
        public const string Nom = "Interface";
        public const string SectionEffets = "Effets visuels";

        public PageInterface(ThemeT th) : base(th) { }

        public static List<Reglage> EffetsPerformances()
        {
            return Cat.DePage(Nom).Where(t => t.Performances && Materiel.Visible(t)).ToList();
        }

        protected override void Assembler()
        {
            base.Assembler();
            foreach (var b in blocs)
            {
                var ts = b.Titre as ElemTitreSection;
                if (ts == null || ts.Texte != SectionEffets) continue;
                b.Entrees.Insert(0, new ElemLot
                {
                    Glyphe = "E945", Couleur = Couleur,
                    Texte = "Comme « meilleures performances » de Windows",
                    Liste = EffetsPerformances
                });
            }
        }
    }

    // ----- Ligne d'un bloc qui fait tout un lot d'un coup : « Tout couper » et « Tout remettre » -----
    public class ElemLot : Element, ILigneBloc
    {
        public string Glyphe, Couleur, Texte;
        public Func<List<Reglage>> Liste;
        Border carte;
        TextBlock phrase;
        Button couper, remettre;
        bool joint, derniere;
        Brush bord;

        public bool Correspond(string q)
        {
            return q.Length == 0 || (L.T(Texte) + " " + Texte).IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        protected override UIElement Construire()
        {
            carte = new Border();
            carte.Background = Coul.P(Coul.Carte);
            PoserForme();
            var g = U.Grille("Auto", "*", "Auto", "Auto");
            var ic = U.Icone(Glyphe ?? "E945", Couleur ?? Coul.Sous, 32, 8, 15);
            ic.Margin = new Thickness(0, 0, 12, 0);
            ic.VerticalAlignment = VerticalAlignment.Center;
            var textes = new StackPanel();
            textes.VerticalAlignment = VerticalAlignment.Center;
            textes.Margin = new Thickness(0, 0, 16, 0);
            var t = U.Gras(Texte, Coul.Texte, Police.Nom);
            t.TextWrapping = TextWrapping.NoWrap;
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            textes.Children.Add(t);
            phrase = U.Texte("", Coul.Sous, Police.Corps, new Thickness(0, 2, 0, 0));
            phrase.TextWrapping = TextWrapping.NoWrap;
            phrase.TextTrimming = TextTrimming.CharacterEllipsis;
            textes.Children.Add(phrase);
            remettre = U.Bouton("Tout remettre", delegate { Direct.EteindreLot(Liste(), Couleur); }, "BoutonLien", "E7A7");
            remettre.Margin = new Thickness(0, 0, 8, 0);
            remettre.VerticalAlignment = VerticalAlignment.Center;
            couper = U.Bouton("Tout couper", delegate { Direct.AllumerLot(Liste(), Couleur); }, "BoutonAccent", null);
            couper.VerticalAlignment = VerticalAlignment.Center;
            U.Cellule(g, ic, 0); U.Cellule(g, textes, 1); U.Cellule(g, remettre, 2); U.Cellule(g, couper, 3);
            carte.Child = g;
            return carte;
        }

        public override void Actualiser()
        {
            if (phrase == null || Liste == null) return;
            var l = Liste();
            int actifs = l.Count(x => !Direct.Allume(x));
            int coupes = l.Count - actifs;
            string debut = actifs > 0 ? L.T(U.Pluriel(actifs, "effet encore actif", "effets encore actifs")) + "." : L.T("Tous ces effets sont coupés.");
            phrase.Text = debut + " " + L.T("Le lissage des polices et les miniatures restent.");
            bool occupe = l.Any(x => Direct.EnCours.Contains(x.Id));
            couper.Visibility = actifs > 0 ? Visibility.Visible : Visibility.Collapsed;
            remettre.Visibility = coupes > 0 ? Visibility.Visible : Visibility.Collapsed;
            couper.IsEnabled = remettre.IsEnabled = !occupe;
        }

        public void Placer(bool j, bool d, Brush b) { joint = j; derniere = d; bord = b; PoserForme(); }

        void PoserForme()
        {
            if (carte == null) return;
            carte.BorderBrush = bord ?? Coul.P(Coul.Bord);
            carte.CornerRadius = joint ? (derniere ? new CornerRadius(0, 0, 12, 12) : new CornerRadius(0)) : new CornerRadius(12);
            carte.BorderThickness = joint ? new Thickness(1, 1, 1, derniere ? 1 : 0) : new Thickness(1);
            carte.Margin = new Thickness(0, 0, 0, joint ? (derniere ? 10 : 0) : 8);
            carte.Padding = joint ? new Thickness(16, 10, 14, 10) : new Thickness(16, 12, 14, 12);
        }
    }

    // ----- Ligne d'un bloc qui mène à une autre page (icône, texte, phrase et bouton) -----
    public class ElemLienPage : Element, ILigneBloc
    {
        public string Glyphe, Couleur, Texte, Phrase, Bouton;
        public Action Clic;
        Border carte;
        bool joint, derniere;
        Brush bord;

        public bool Correspond(string q)
        {
            return q.Length == 0 || (L.T(Texte) + " " + L.T(Phrase ?? "") + " " + Texte + " " + Phrase).IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        protected override UIElement Construire()
        {
            carte = new Border();
            carte.Background = Coul.P(Coul.Carte);
            PoserForme();
            var g = U.Grille("Auto", "*", "Auto");
            var ic = U.Icone(Glyphe ?? "E8A7", Couleur ?? Coul.Sous, 32, 8, 15);
            ic.Margin = new Thickness(0, 0, 12, 0);
            ic.VerticalAlignment = VerticalAlignment.Center;
            var textes = new StackPanel();
            textes.VerticalAlignment = VerticalAlignment.Center;
            textes.Margin = new Thickness(0, 0, 16, 0);
            var t = U.Gras(Texte, Coul.Texte, Police.Nom);
            t.TextWrapping = TextWrapping.NoWrap;
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            textes.Children.Add(t);
            if (!string.IsNullOrEmpty(Phrase))
            {
                var d = U.Texte(Phrase, Coul.Sous, Police.Corps, new Thickness(0, 2, 0, 0));
                d.TextWrapping = TextWrapping.NoWrap;
                d.TextTrimming = TextTrimming.CharacterEllipsis;
                textes.Children.Add(d);
            }
            var b = U.Bouton(Bouton ?? "Ouvrir", Clic, "BoutonAccent", "E8A7");
            b.VerticalAlignment = VerticalAlignment.Center;
            System.Windows.Automation.AutomationProperties.SetName(b, L.T(Texte));
            U.Cellule(g, ic, 0); U.Cellule(g, textes, 1); U.Cellule(g, b, 2);
            carte.Child = g;
            return carte;
        }

        public void Placer(bool j, bool d, Brush b) { joint = j; derniere = d; bord = b; PoserForme(); }

        void PoserForme()
        {
            if (carte == null) return;
            carte.BorderBrush = bord ?? Coul.P(Coul.Bord);
            carte.CornerRadius = joint ? (derniere ? new CornerRadius(0, 0, 12, 12) : new CornerRadius(0)) : new CornerRadius(12);
            carte.BorderThickness = joint ? new Thickness(1, 1, 1, derniere ? 1 : 0) : new Thickness(1);
            carte.Margin = new Thickness(0, 0, 0, joint ? (derniere ? 10 : 0) : 8);
            carte.Padding = joint ? new Thickness(16, 10, 14, 10) : new Thickness(16, 12, 14, 12);
        }
    }

    // ----- Groupe de services (« Sans risque », « Prudence », « À garder ») : se déplie, et un interrupteur pour tout le groupe -----
    public class ElemGroupe : Element, ITeteBloc
    {
        public PageReglages Page;
        public string Cle, Texte, Sous, Niveau, Couleur;    // Niveau null : groupe pour information, sans interrupteur
        public List<Reglage> Reglages = new List<Reglage>();
        public int Nombre;                                   // groupe d'information : nombre d'éléments
        public bool Replie = true;
        CheckBox bascule;
        TextBlock compte;
        Button chevron;
        Border cadre;
        bool joint;

        // Ouvert : ses services se collent dessous, dans le même contour de couleur.
        public bool Joignable { get { return true; } }
        public Brush Bord { get { return Coul.PA(Niveau != null ? Coul.Niveau(Niveau) : Coul.Sous, 0x4D); } }
        public void Joindre(bool j)
        {
            joint = j;
            if (cadre == null) return;
            cadre.CornerRadius = joint ? new CornerRadius(12, 12, 0, 0) : new CornerRadius(12);
            cadre.Margin = new Thickness(0, 14, 0, joint ? 0 : 8);
        }

        public List<Reglage> Visibles() { return Reglages.Where(x => Materiel.Visible(x) && !PageServices.Absent(x)).ToList(); }

        protected override UIElement Construire()
        {
            string c = Niveau != null ? Coul.Niveau(Niveau) : Coul.Sous;
            cadre = new Border();
            cadre.Margin = new Thickness(0, 14, 0, 8);
            cadre.Padding = new Thickness(10, 12, 16, 12);
            cadre.CornerRadius = new CornerRadius(12);
            cadre.Background = Coul.PA(c, 0x12);
            cadre.BorderBrush = Coul.PA(c, 0x4D);
            cadre.BorderThickness = new Thickness(1);
            cadre.Cursor = Cursors.Hand;
            cadre.MouseEnter += delegate { cadre.Background = Coul.PA(c, 0x1E); };
            cadre.MouseLeave += delegate { cadre.Background = Coul.PA(c, 0x12); };
            var g = U.Grille("Auto", "*", "Auto", "Auto");
            chevron = U.BoutonIcone(Replie ? "E76C" : "E70D", Replie ? "Déplier : " + Texte : "Replier : " + Texte, Basculer);
            chevron.Margin = new Thickness(0, 0, 8, 0);
            chevron.VerticalAlignment = VerticalAlignment.Center;
            var textes = new StackPanel();
            textes.VerticalAlignment = VerticalAlignment.Center;
            var ligne = U.Pile(Orientation.Horizontal);
            var carre = new Border();
            carre.Width = 10; carre.Height = 10;
            carre.CornerRadius = new CornerRadius(2);
            carre.Background = Coul.P(c);
            carre.Margin = new Thickness(0, 2, 10, 0);
            carre.VerticalAlignment = VerticalAlignment.Center;
            ligne.Children.Add(carre);
            ligne.Children.Add(U.Titre(Texte, Police.Section));
            textes.Children.Add(ligne);
            var st = U.Texte(Sous, Coul.Sous, Police.Corps, new Thickness(20, 4, 16, 0));
            st.LineHeight = 18;
            textes.Children.Add(st);
            compte = U.Gras("", Coul.Sous, Police.Corps);
            compte.VerticalAlignment = VerticalAlignment.Center;
            compte.TextAlignment = TextAlignment.Right;
            compte.Margin = new Thickness(0, 0, 14, 0);
            U.Cellule(g, chevron, 0); U.Cellule(g, textes, 1); U.Cellule(g, compte, 2);
            if (Niveau != null)
            {
                bascule = new CheckBox();
                bascule.Background = Coul.P(Couleur);
                bascule.Margin = new Thickness(0, 0, -10, 0);
                System.Windows.Automation.AutomationProperties.SetName(bascule, "Tout le groupe : " + Texte);
                ToolTipService.SetShowOnDisabled(bascule, true);
                bascule.Click += delegate
                {
                    // WPF a déjà changé la case : on la remet à l'état réel, la suite décide.
                    bool voulu = bascule.IsChecked == true;
                    Actualiser();
                    if (voulu) Direct.CouperGroupe(this); else Direct.RemettreGroupe(this);
                };
                U.Cellule(g, bascule, 3);
            }
            cadre.Child = g;
            cadre.MouseLeftButtonUp += delegate (object s, MouseButtonEventArgs e)
            {
                var d = e.OriginalSource as DependencyObject;
                if (Dans(d, bascule) || Dans(d, chevron)) return;
                Basculer();
            };
            Joindre(joint);
            return cadre;
        }

        internal static bool Dans(DependencyObject d, DependencyObject parent)
        {
            if (parent == null) return false;
            while (d != null)
            {
                if (ReferenceEquals(d, parent)) return true;
                d = d is Visual || d is System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d);
            }
            return false;
        }

        public void Basculer()
        {
            Replie = !Replie;
            PageServices.Replis[Cle] = Replie;
            if (chevron != null)
            {
                chevron.Content = U.Chr(Replie ? "E76C" : "E70D");
                chevron.ToolTip = L.T((Replie ? "Déplier : " : "Replier : ") + Texte);
            }
            if (Page != null) Page.Filtrer(false);
        }

        public override void Actualiser()
        {
            if (Niveau == null) { compte.Text = L.T(U.Pluriel(Nombre, "service, jamais touché", "services, jamais touchés")); return; }
            var vis = Visibles();
            int n = vis.Count(x => Direct.Allume(x));
            var reste = Direct.ACouper(vis);
            int gardes = Direct.GardesParUsages(reste).Count;
            bool tous = n > 0 && reste.Count - gardes == 0;
            bascule.IsChecked = tous ? true : (n > 0 ? (bool?)null : false);
            bool occupe = vis.Any(x => Direct.EnCours.Contains(x.Id));
            bascule.IsEnabled = !occupe && (n > 0 || reste.Count > 0);
            string txt = L.T(n + " sur " + vis.Count + (n > 1 ? " coupés" : " coupé"));
            if (n > 0 && gardes > 0) txt += "  ·  " + L.T(gardes + (gardes > 1 ? " gardés" : " gardé"));
            compte.Text = txt;
            bascule.ToolTip = occupe ? "Tweakium s'en occupe…"
                            : tous ? "Éteins pour remettre tout le groupe comme avant."
                            : "Allume pour couper tout le groupe : je te demande d'abord ce que tu utilises (NAS, imprimante, Bluetooth…).";
        }
    }

    // ----- Avant de couper un groupe de services : « Tu utilises… ? » -----
    // Les réponses sont celles des profils de l'Accueil (même fichier), plus quelques questions propres aux services.
    public static class QuestionsServices
    {
        class Q { public string Cle, Texte; public List<string> Usages; public bool Profil; }

        // Usages sans question dans les profils : demandés seulement ici.
        static readonly string[][] Extras =
        {
            new[] { "Presse-papiers", "L'historique du presse-papiers (Win + V)" },
            new[] { "Saisie", "Le clavier tactile ou le panneau d'emojis (Win + point)" },
            new[] { "Multimédia", "Les boutons lecture et pause de Windows (musique, vidéos)" },
            new[] { "MIDI", "Un clavier ou un instrument de musique MIDI" },
            new[] { "Chiffrement", "BitLocker (un disque chiffré par Windows)" },
            new[] { "Dépannage", "Les outils de dépannage automatique de Windows" },
            new[] { "Assistant vocal", "Un assistant à la voix (Copilot, Cortana)" },
            new[] { "Recherche", "La recherche rapide de fichiers de Windows" },
            new[] { "Localisation", "La localisation (météo locale, cartes, « Localiser mon appareil »)" },
            new[] { "Sauvegarde", "Une sauvegarde de Windows (Historique des fichiers, image système, sauvegarde Windows)" },
            new[] { "Contrôle parental", "Le contrôle parental de Microsoft (Microsoft Family Safety)" },
            new[] { "Langues", "Ajouter une langue à Windows (affichage ou clavier)" },
            new[] { "Courrier et calendrier", "Les applis Courrier, Calendrier ou Contacts de Windows" },
            new[] { "Stylet", "Un stylet ou une tablette graphique" }
        };
        static Dictionary<string, bool> extra;
        static string Fichier { get { return Path.Combine(Programme.Dossier, "reponses-services.json"); } }

        static Dictionary<string, bool> Extra()
        {
            if (extra != null) return extra;
            extra = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (File.Exists(Fichier))
                {
                    var d = J.D(J.Lire(J.LireFichier(Fichier)));
                    if (d != null) foreach (var kv in d) if (kv.Value is bool) extra[kv.Key] = (bool)kv.Value;
                }
            }
            catch { }
            return extra;
        }

        static List<Q> Toutes()
        {
            var l = new List<Q>();
            foreach (var q in Cat.Questions)
                if (q.Usages != null && q.Usages.Count > 0) l.Add(new Q { Cle = q.Cle, Texte = q.Texte, Usages = q.Usages, Profil = true });
            var couverts = new HashSet<string>(l.SelectMany(q => q.Usages), StringComparer.OrdinalIgnoreCase);
            foreach (var e in Extras)
                if (!couverts.Contains(e[0])) l.Add(new Q { Cle = e[0], Texte = e[1], Usages = new List<string> { e[0] } });
            return l;
        }

        static bool Reponse(Q q)
        {
            bool v;
            if (q.Profil)
            {
                if (Profils.Reponses == null) Profils.Reponses = Profils.ParDefaut();
                return !Profils.Reponses.TryGetValue(q.Cle, out v) || v;
            }
            return !Extra().TryGetValue(q.Cle, out v) || v;    // pas encore répondu : gardé (dans le doute, on garde)
        }

        // Usages de ce que tu as dit utiliser (sans réponse : tout est gardé).
        public static HashSet<string> UsagesGardes()
        {
            var r = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var q in Toutes()) if (Reponse(q)) foreach (var u in q.Usages) r.Add(u);
            return r;
        }

        static string NomCourt(Reglage t)
        {
            string n = TextesSimples.Nom(t) ?? t.Id;
            int i = n.IndexOf("  (", StringComparison.Ordinal);
            return i > 0 ? n.Substring(0, i) : n;
        }

        // Renvoie les services à couper, ou null si tu annules. capture = fenêtre montrée sans attendre (captures d'écran).
        public static List<Reglage> Demander(ElemGroupe g, List<Reglage> reste, bool capture)
        {
            var usagesReste = new HashSet<string>(reste.Where(t => t.Usages != null).SelectMany(t => t.Usages), StringComparer.OrdinalIgnoreCase);
            var qs = Toutes().Where(q => q.Usages.Any(u => usagesReste.Contains(u))).ToList();
            var cases = new List<KeyValuePair<Q, CheckBox>>();
            List<Reglage> couper = new List<Reglage>(reste);
            Button principal = null;

            var ex = new StackPanel();
            TextBlock resume = U.Texte("", Coul.Neutre, Police.Corps, new Thickness(0, 14, 0, 0));
            TextBlock liste = U.Texte("", Coul.Sous, Police.Petit);
            liste.LineHeight = 18;
            Action maj = delegate
            {
                var gardes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var kv in cases) if (kv.Value.IsChecked == true) foreach (var u in kv.Key.Usages) gardes.Add(u);
                couper = reste.Where(t => t.Usages == null || !t.Usages.Any(u => gardes.Contains(u))).ToList();
                int k = reste.Count - couper.Count;
                resume.Text = L.T("Je coupe " + U.Pluriel(couper.Count, "service", "services") + " sur " + reste.Count
                            + (k > 0 ? ". J'en garde " + k + " pour ce que tu as coché." : "."));
                liste.Text = L.T(string.Join("  ·  ", couper.Select(t => NomCourt(t)).ToArray()));
                if (principal != null)
                {
                    principal.Content = L.T(couper.Count > 0 ? "Couper " + U.Pluriel(couper.Count, "service", "services") : "Rien à couper");
                    principal.IsEnabled = couper.Count > 0;
                }
            };

            if (qs.Count > 0)
            {
                ex.Children.Add(U.Gras("Tu utilises… (coche tout ce qui te sert, même rarement)", Coul.Texte, Police.Nom));
                var grille = new System.Windows.Controls.Primitives.UniformGrid();
                grille.Columns = 2;
                grille.Margin = new Thickness(0, 10, -8, 0);
                foreach (var q in qs)
                {
                    var q0 = q;
                    var lies = reste.Where(t => t.Usages != null && t.Usages.Any(u => q0.Usages.Contains(u))).ToList();
                    var ligne = new Border();
                    ligne.Margin = new Thickness(0, 0, 8, 8);
                    ligne.Padding = new Thickness(12, 10, 12, 10);
                    ligne.CornerRadius = new CornerRadius(8);
                    ligne.Background = Coul.P(Coul.Carte);
                    ligne.BorderBrush = Coul.P(Coul.Bord);
                    ligne.BorderThickness = new Thickness(1);
                    ligne.Cursor = Cursors.Hand;
                    var cb = new CheckBox();
                    var st = U.Style("Case");
                    if (st != null) cb.Style = st;
                    cb.VerticalAlignment = VerticalAlignment.Top;
                    var tx = new StackPanel();
                    tx.Children.Add(U.Texte(q.Texte, Coul.Texte, Police.Corps));
                    var noms = lies.Select(t => NomCourt(t)).ToList();
                    string garde = "Garde " + (noms.Count > 1 ? "ces " + noms.Count + " services : " : "ce service : ") + string.Join(", ", noms.Take(3).ToArray()) + (noms.Count > 3 ? "…" : "");
                    tx.Children.Add(U.Texte(garde, Coul.Discret, Police.Petit, new Thickness(0, 2, 0, 0)));
                    cb.Content = tx;
                    cb.IsChecked = Reponse(q);
                    System.Windows.Automation.AutomationProperties.SetName(cb, q.Texte);
                    cb.Checked += delegate { maj(); };
                    cb.Unchecked += delegate { maj(); };
                    ligne.Child = cb;
                    ligne.MouseLeftButtonUp += delegate (object s, MouseButtonEventArgs e)
                    {
                        if (e.OriginalSource is DependencyObject && ReferenceEquals(e.OriginalSource, ligne)) cb.IsChecked = cb.IsChecked != true;
                    };
                    grille.Children.Add(ligne);
                    cases.Add(new KeyValuePair<Q, CheckBox>(q, cb));
                }
                ex.Margin = new Thickness(0, 18, 0, 0);
                ex.Children.Add(grille);
            }
            ex.Children.Add(resume);
            var voir = U.Bouton("Voir la liste", null, "BoutonLien", "E8FD");
            voir.HorizontalAlignment = HorizontalAlignment.Left;
            voir.Margin = new Thickness(-10, 6, 0, 0);
            var cadreListe = new Border();
            cadreListe.Visibility = Visibility.Collapsed;
            cadreListe.Margin = new Thickness(0, 6, 0, 0);
            cadreListe.Padding = new Thickness(12, 10, 12, 10);
            cadreListe.CornerRadius = new CornerRadius(8);
            cadreListe.Background = Coul.P(Coul.Carte);
            cadreListe.BorderBrush = Coul.P(Coul.Bord);
            cadreListe.BorderThickness = new Thickness(1);
            var defile = new ScrollViewer();
            defile.MaxHeight = 150;
            defile.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            defile.Content = liste;
            cadreListe.Child = defile;
            voir.Click += delegate
            {
                bool ouvrir = cadreListe.Visibility != Visibility.Visible;
                cadreListe.Visibility = ouvrir ? Visibility.Visible : Visibility.Collapsed;
            };
            ex.Children.Add(voir);
            ex.Children.Add(cadreListe);

            var c = new ContenuBoite();
            c.Barre = "Services";
            c.Titre = "Couper tout le groupe « " + g.Texte + " »";
            c.Niveau = g.Niveau;
            c.Glyphe = "E770";
            c.Intro = g.Niveau == "S"
                ? "Avant de couper ces " + reste.Count + " services, coche ce que tu utilises : les services qui vont avec seront gardés. Les autres ne servent à rien sur un PC de jeu."
                : "Ces " + reste.Count + " services servent chacun à quelque chose de précis. Coche tout ce que tu utilises, même rarement : les services qui vont avec seront gardés. Dans le doute, coche.";
            if (g.Niveau != "S") c.Alerte = "Couper un service dont tu te sers casse la fonction qui va avec (impression, Bluetooth, jeux Xbox…). Chaque service se remet ensuite avec son interrupteur, ou tout le groupe d'un coup.";
            c.Extra = ex;
            c.Largeur = 780;
            c.Choix.Add(new Choix("Annuler", MessageBoxResult.No));
            c.Choix.Add(new Choix("Couper", MessageBoxResult.Yes) { Principal = true });
            c.SiFerme = MessageBoxResult.No;
            c.PrincipalCree = delegate (Button b) { principal = b; maj(); };
            if (capture)
            {
                var w = Boite.Construire(c, null);
                w.Show();
                return null;
            }
            if (Boite.Montrer(c) != MessageBoxResult.Yes) return null;

            // Réponses gardées (les mêmes que pour les profils de l'Accueil).
            if (Profils.Reponses == null) Profils.Reponses = Profils.ParDefaut();
            foreach (var kv in cases)
            {
                bool oui = kv.Value.IsChecked == true;
                if (kv.Key.Profil) Profils.Reponses[kv.Key.Cle] = oui; else Extra()[kv.Key.Cle] = oui;
            }
            Profils.EnregistrerReponses();
            try { File.WriteAllText(Fichier, J.Ecrire(Extra()), new UTF8Encoding(true)); } catch { }
            return couper;
        }
    }

    public class PageServices : PageReglages
    {
        public static readonly Dictionary<string, bool> Replis = new Dictionary<string, bool>();
        int absents;

        public PageServices()
        {
            Cle = "Services"; Titre = "Services"; Glyphe = "E770";
            SousTitre = "Rangés par risque. Ouvre un groupe pour choisir un par un, ou coupe tout le groupe : je te demande d'abord ce que tu utilises.";
        }

        // Service qui n'existe pas sur ce Windows : rien à faire, il n'est pas affiché.
        public static bool Absent(Reglage t)
        {
            return t.EstService && !Materiel.ToutAfficher && !Etat.Contient(t.Id) && Statuts.De(t.Id) == "Absent";
        }

        public ElemGroupe Groupe(string cle) { return blocs.Select(b => b.Titre as ElemGroupe).FirstOrDefault(g => g != null && g.Cle == cle); }

        static bool EstReplie(string cle) { bool v; return !Replis.TryGetValue(cle, out v) || v; }

        protected override void Assembler()
        {
            tete.Add(new ElemBandeau { Cle = Cle, Couleur = Couleur, Services = true });
            var liste = Cat.ServicesAffiches().OrderBy(t => TextesSimples.Nom(t), StringComparer.CurrentCultureIgnoreCase).ToList();
            Ajouter("S", "Sans risque", "Rien d'important ne casse sur un PC de jeu.", liste.Where(t => t.Niveau == "S").ToList());
            Ajouter("A", "Prudence", "Chacun sert à quelque chose : coupe seulement ce que tu n'utilises pas.", liste.Where(t => t.Niveau != "S").ToList());
            var g3 = new ElemGroupe { Page = this, Cle = "G", Texte = "À garder", Sous = "Indispensables à Windows : Tweakium n'y touche jamais.", Couleur = Couleur, Nombre = Cat.AGarder.Count, Replie = EstReplie("G") };
            var b3 = new Bloc { Titre = g3 };
            foreach (var s in Cat.AGarder) b3.Entrees.Add(new ElemGarde(s));
            blocs.Add(b3);
        }

        void Ajouter(string niveau, string titre, string sous, List<Reglage> l)
        {
            var g = new ElemGroupe { Page = this, Cle = niveau, Niveau = niveau, Texte = titre, Sous = sous, Couleur = Couleur, Reglages = l, Replie = EstReplie(niveau) };
            var b = new Bloc { Titre = g };
            foreach (var t in l) b.Entrees.Add(new ElemReglage(t, Couleur));
            blocs.Add(b);
        }

        // Les services absents de ce Windows ne sont connus qu'une fois les états lus : la liste est alors refaite.
        public override void Actualiser()
        {
            int n = Cat.ServicesAffiches().Count(t => Absent(t));
            if (n != absents) { absents = n; Filtrer(false); }
            base.Actualiser();
        }
    }
}
