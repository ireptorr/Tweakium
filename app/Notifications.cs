// Tweakium : notifications de Windows (en bas à droite de l'écran, puis dans le centre de notifications).
// Seulement quand Tweakium n'est pas devant toi : fenêtre réduite, cachée derrière une autre, ou gardée en fond près de
// l'horloge. Devant toi, la barre de progression et les petits messages de la fenêtre suffisent.
// - une nouvelle version de Tweakium est sortie (une seule fois par version) ;
// - une longue tâche est finie : téléchargement de Windows, « Créer ton ISO », clé USB, sauvegarde, installations winget,
//   pilote, réparation de Windows… (Progression.Terminee), ou ce que la fenêtre aurait affiché en bas (Toast) ;
// - Windows a défait des réglages (vérifié toutes les 3 heures, comme le bandeau de l'Accueil, Surveillance.cs) ;
// - un pilote Nvidia plus récent que le tien est sorti (vérifié une fois par jour, VeilleNvidia.cs).
// Une nouvelle version ou un nouveau pilote met aussi un petit chiffre sur l'icône de Tweakium (PastilleBarre).
// Un clic sur la notification ramène Tweakium devant, sur la bonne page.
// Fermer la fenêtre : la première fois, Tweakium demande s'il doit rester en fond (icône près de l'horloge) ou quitter,
// et garde la réponse (À propos > Notifications). Une tâche en cours peut toujours finir en fond.
// Les notifications passent par l'icône de Tweakium près de l'horloge (Shell_NotifyIcon) : Windows 10 et 11 les montrent
// comme les autres, et le clic revient bien à Tweakium, qui tourne en administrateur (une notification « WinRT » ne
// pourrait pas lui renvoyer le clic). Rien n'est envoyé sur Internet : c'est Windows qui les affiche.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using SD = System.Drawing;
using WF = System.Windows.Forms;

namespace Tweakium
{
    public static class Notifications
    {
        // Les sortes de notifications, allumées d'office.
        public const string Maj = "MiseAJour", Taches = "Taches", Defaits = "Defaits", Pilote = "PiloteNvidia";
        public const string NomRamener = @"Global\Tweakium.Ramener";   // un 2e Tweakium lancé ramène celui qui est ouvert
        const int DureeMinTache = 15;   // secondes : en dessous, la tâche finit pendant que tu regardes encore

        static FenetrePrincipale fp;
        static WF.NotifyIcon icone;
        static bool enFond;              // fenêtre cachée : Tweakium reste près de l'horloge
        static bool quitter;             // vraie fermeture (menu de l'icône, Windows qui s'éteint)
        static string pageAuClic;
        static Action actionAuClic;
        static DateTime derniereTache = DateTime.MinValue;
        static WindowState dernierEtat = WindowState.Normal;
        static bool rechercheDepuisMenu, exemple;
        public static event Action Change;

        public static bool EnFond { get { return enFond; } }

        // Captures et auto-test : pas de vraie notification, et la croix ferme vraiment.
        static bool Essais { get { return Captures.Dossier != null || AutoTest.Fichier != null || CapturesPages.Dossier != null; } }

        // ----- Préférences (C:\ProgramData\Tweakium\notifications.json) -----
        static Dictionary<string, object> prefs;
        static string Fichier { get { return Path.Combine(Programme.Dossier, "notifications.json"); } }
        static Dictionary<string, object> Prefs
        {
            get
            {
                if (prefs == null)
                {
                    try { if (File.Exists(Fichier)) prefs = J.D(J.Lire(J.LireFichier(Fichier))); } catch { }
                    if (prefs == null) prefs = new Dictionary<string, object>();
                }
                return prefs;
            }
        }
        static void Enregistrer()
        {
            try { Directory.CreateDirectory(Programme.Dossier); File.WriteAllText(Fichier, J.Ecrire(Prefs), new UTF8Encoding(true)); }
            catch (Exception e) { Programme.Trace("Notifications : préférences non enregistrées : " + e.Message); }
        }
        public static bool Voulue(string sorte) { return J.V(Prefs, sorte) == null || J.B(Prefs, sorte); }
        public static void Vouloir(string sorte, bool oui) { Prefs[sorte] = oui; Enregistrer(); }

        // Ce que d'autres parties de Tweakium gardent dans le même fichier (dernier pilote Nvidia vu, VeilleNvidia.cs).
        public static string Valeur(string cle) { return J.S(Prefs, cle); }
        public static void Garder(string cle, string valeur) { Prefs[cle] = valeur ?? ""; Enregistrer(); }

        // Quand on ferme la fenêtre : "" = demander (la première fois), "fond" = rester près de l'horloge, "quitter".
        public static string Fermeture
        {
            get { string f = J.S(Prefs, "Fermeture"); return f == "fond" || f == "quitter" ? f : ""; }
            set { Prefs["Fermeture"] = value ?? ""; Enregistrer(); if (Change != null) Change(); }
        }

        // ----- Branchement sur la fenêtre -----
        public static void Init(FenetrePrincipale f)
        {
            fp = f;
            var w = f.Fenetre;
            IconeHorloge.AutoriserBarreRecreee();   // l'Explorateur qui redémarre prévient Tweakium (administrateur), voir IconeHorloge.cs
            w.Closing += QuandFermeture;
            w.StateChanged += delegate { if (w.WindowState != WindowState.Minimized) dernierEtat = w.WindowState; };
            // De retour devant la fenêtre : les notifications de Tweakium n'ont plus lieu d'être (l'icône part avec elles).
            w.Activated += delegate { if (!enFond && !exemple) RetirerIcone(); };
            if (Application.Current != null)
            {
                Application.Current.SessionEnding += delegate { quitter = true; };   // Windows s'éteint : on ne retient rien
                Application.Current.Exit += delegate { Fin(); };
            }
            Progression.Terminee += TacheFinie;
            if (!Essais && !Programme.Simulation) U.FondSta(VerifierLancement, null);   // Tweakium.exe déplacé : la tâche suit
            var t = new DispatcherTimer();
            t.Interval = TimeSpan.FromHours(3);
            t.Tick += delegate { VerifierDefaits(); };
            t.Start();
            EcouterRamener();
        }

        // La fenêtre (ou une de ses fenêtres de dialogue) est devant toi.
        public static bool FenetreDevant
        {
            get
            {
                if (fp == null || enFond) return false;
                var w = fp.Fenetre;
                if (!w.IsVisible || w.WindowState == WindowState.Minimized) return false;
                if (Application.Current == null) return w.IsActive;
                foreach (Window x in Application.Current.Windows) if (x.IsActive) return true;
                return false;
            }
        }

        // ----- Envoyer -----
        // true = la notification est partie. forcer : même devant la fenêtre et quel que soit le réglage (bouton « Essayer »).
        public static bool Envoyer(string sorte, string titre, string texte, bool ok, string page, Action action, bool forcer)
        {
            if (!forcer && (Essais || !Voulue(sorte) || FenetreDevant)) return false;
            try
            {
                MontrerIcone();
                pageAuClic = page;
                actionAuClic = action;
                icone.ShowBalloonTip(10000, Couper(titre, 63), Couper(string.IsNullOrEmpty(texte) ? " " : texte, 255), ok ? WF.ToolTipIcon.None : WF.ToolTipIcon.Warning);
                Programme.Trace("Notification : " + titre);
                return true;
            }
            catch (Exception e) { Programme.Trace("Notification impossible : " + e.Message); return false; }
        }

        static string Couper(string s, int max)
        {
            s = s ?? "";
            return s.Length <= max ? s : s.Substring(0, max - 1) + "…";
        }

        // Une nouvelle version est sortie (MiseAJour.Verifier) : une seule notification par version, jamais pour une version ignorée.
        public static void NouvelleVersion(string v)
        {
            if (string.IsNullOrEmpty(v)) return;
            bool demandee = rechercheDepuisMenu;
            rechercheDepuisMenu = false;
            if (!demandee && (BandeauMaj.Ignoree(v) || J.S(Prefs, "VersionSignalee") == v)) return;
            if (Envoyer(Maj, L.F("Tweakium {0} est disponible", v),
                        L.F("Tu as la {0}. Clique ici pour mettre à jour : tes réglages et tout ce que tu as fait sont gardés.", Programme.Version),
                        true, null, delegate { BandeauMaj.Montrer(true); }, demandee))
            {
                Prefs["VersionSignalee"] = v;
                Enregistrer();
            }
        }

        // Un pilote Nvidia plus récent que le tien (VeilleNvidia.cs) : une seule notification par version. Devant la fenêtre,
        // rien ne part (la pastille et « Nouveau » à côté de Pilotes suffisent) : elle partira quand tu n'y seras plus.
        public static void NouveauPilote(string v, string installe)
        {
            if (string.IsNullOrEmpty(v) || J.S(Prefs, "PiloteSignale") == v) return;
            if (Envoyer(Pilote, L.F("Pilote Nvidia {0} disponible", v),
                        L.F("Tu as le {0}. Clique ici pour l'installer depuis la page Pilotes.", installe ?? "?"),
                        true, "Pilotes", null, false))
            {
                Prefs["PiloteSignale"] = v;
                Enregistrer();
            }
        }

        // Recherche lancée depuis le menu de l'icône : la réponse arrive aussi en notification (à jour, ou GitHub injoignable).
        public static void ApresRecherche()
        {
            if (!rechercheDepuisMenu || MiseAJour.Version != null) return;
            rechercheDepuisMenu = false;
            if (MiseAJour.Injoignable) Envoyer(Maj, L.T("GitHub ne répond pas"), L.T("Vérifie ta connexion à Internet, puis réessaie."), false, "À propos", null, true);
            else if (MiseAJour.Verifiee) Envoyer(Maj, L.T("Tweakium est à jour"), L.T("Tu as la " + Programme.Version + ", la dernière version publiée."), true, "À propos", null, true);
        }

        // Une opération avec une barre de progression vient de finir (fil de la fenêtre).
        static void TacheFinie(Operation o)
        {
            if (o == null || !o.Montree || Progression.Exemple) return;
            if (o.Cle == "maj" || o.Cle == "essai-fenetre") return;   // mise à jour de Tweakium : son bandeau s'en charge
            if ((o.FinLe - o.Debut).TotalSeconds < DureeMinTache) return;
            string suite = o.Etat == 1 ? L.T("Clique ici pour revenir dans Tweakium.") : L.T("Clique ici pour voir ce qui s'est passé.");
            if (Envoyer(Taches, L.T(o.Titre ?? o.Cle ?? "Tweakium"), Progression.TexteFin(o) + "\n" + suite, o.Etat == 1, o.Page, null, false))
                derniereTache = DateTime.Now;
        }

        // Ce que la fenêtre affiche en bas (« 12 réglages faits », « Carte réseau : appliqué »…) quand tu n'es pas devant.
        public static void DepuisFenetre(string message, bool ok)
        {
            if (string.IsNullOrEmpty(message) || fp == null || FenetreDevant || Essais) return;
            if ((DateTime.Now - derniereTache).TotalSeconds < 5) return;   // la fin de la même tâche vient d'être annoncée
            Envoyer(Taches, ok ? L.T("Tweakium a fini") : L.T("Tweakium a besoin de toi"), L.T(message), ok, null, null, false);
        }

        // Réglages défaits par Windows (une mise à jour, souvent) : vérifiés toutes les 3 heures quand tu n'es pas devant.
        static void VerifierDefaits()
        {
            if (Essais || !Voulue(Defaits) || FenetreDevant || Cat.Reglages.Count == 0 || Etat.Ids.Count == 0) return;
            var ids = Etat.Ids.ToList();
            List<Reglage> nouveaux = null;
            U.Fond(delegate { nouveaux = Surveillance.ASignaler(ids); }, delegate
            {
                if (nouveaux == null || nouveaux.Count == 0 || FenetreDevant) return;
                int n = nouveaux.Count;
                string titre = L.T(n > 1 ? "Windows a défait " + n + " de tes réglages" : "Windows a défait un de tes réglages");
                string texte = string.Join(", ", nouveaux.Take(3).Select(t => t.Nom).ToArray()) + (n > 3 ? "…" : "") + "\n" + L.T("Clique ici pour les remettre en un clic.");
                Envoyer(Defaits, titre, texte, false, "Accueil", delegate { Statuts.Rafraichir(true); }, false);
            });
        }

        // Bouton « Essayer une notification » (À propos).
        public static void Essai()
        {
            if (!Envoyer(Taches, L.T("Les notifications de Tweakium marchent"), L.T("Elles arrivent ici quand Tweakium n'est pas devant toi. Clique dessus pour revenir dans Tweakium."), true, "À propos", null, true))
                Toast.Montrer("Windows n'a pas pu afficher la notification.", null, null, false);
        }

        // ----- Ramener la fenêtre devant -----
        public static void Ramener(string page, Action action)
        {
            if (fp == null) return;
            var w = fp.Fenetre;
            enFond = false;
            try
            {
                if (!w.IsVisible) w.Show();
                if (w.WindowState == WindowState.Minimized) w.WindowState = dernierEtat;
                w.Activate();
                // Windows ne laisse pas toujours une fenêtre passer devant d'elle-même : un instant au premier plan.
                w.Topmost = true;
                w.Topmost = false;
                w.Focus();
            }
            catch (Exception e) { Programme.Trace("Ramener la fenêtre : " + e.Message); }
            RetirerIcone();
            if (!string.IsNullOrEmpty(page) && fp.PageDe(page) != null) fp.Montrer(page);
            if (action != null) U.Plus_tard(action);
        }

        // Un 2e Tweakium lancé (raccourci, Bureau) prévient celui qui est ouvert, même caché près de l'horloge.
        static void EcouterRamener()
        {
            if (Essais) return;
            try
            {
                bool cree;
                var signal = new EventWaitHandle(false, EventResetMode.AutoReset, NomRamener, out cree);
                var t = new Thread(delegate ()
                {
                    while (true)
                    {
                        try { signal.WaitOne(); } catch { return; }
                        U.SurUI(delegate { Ramener(null, null); });
                    }
                });
                t.IsBackground = true;
                t.Name = "Ramener Tweakium";
                t.Start();
            }
            catch (Exception e) { Programme.Trace("Notifications : signal pour ramener la fenêtre indisponible : " + e.Message); }
        }

        // Appelé par le 2e Tweakium (SeuleFenetre) : true si celui qui est ouvert a été prévenu.
        public static bool DemanderRamener()
        {
            try
            {
                EventWaitHandle e;
                if (!EventWaitHandle.TryOpenExisting(NomRamener, out e)) return false;
                using (e) e.Set();
                return true;
            }
            catch { return false; }
        }

        // ----- Fermer la fenêtre -----
        static void QuandFermeture(object s, System.ComponentModel.CancelEventArgs e)
        {
            if (e.Cancel || quitter || Essais || L.Relancer || BandeauMaj.Relancer) return;
            string choix = Fermeture;
            string tache = TacheEnCours();
            // Fermée depuis la barre des tâches alors qu'elle est réduite : la question doit se voir.
            if ((choix == "" || (choix == "quitter" && tache != null)) && fp != null && fp.Fenetre.WindowState == WindowState.Minimized)
                fp.Fenetre.WindowState = dernierEtat;
            if (choix == "")
            {
                // Première fermeture : la question, une seule fois (la réponse est gardée).
                var r = Boite.Montrer(ContenuFermeture(tache, true));
                if (r == MessageBoxResult.Cancel) { e.Cancel = true; return; }   // croix ou Échap : rien ne se ferme
                choix = r == MessageBoxResult.Yes ? "fond" : "quitter";
                Fermeture = choix;
            }
            else if (choix == "quitter" && tache != null)
            {
                // Tu as choisi de quitter, mais quelque chose tourne : le finir en fond, cette fois seulement ?
                var r = Boite.Montrer(ContenuFermeture(tache, false));
                if (r == MessageBoxResult.Cancel) { e.Cancel = true; return; }
                if (r == MessageBoxResult.Yes) choix = "fond";
            }
            if (choix == "fond") { e.Cancel = true; PasserEnFond(); }
        }

        // Ce qui tourne encore (null = rien) : « Téléchargement de Windows (45 %) ».
        static string TacheEnCours()
        {
            var o = Progression.Liste().FirstOrDefault(x => !x.Finie);
            if (o != null) return L.T(o.Titre ?? o.Cle ?? "") + (o.Pourcent >= 0 ? " (" + L.F("{0} %", (int)Math.Floor(o.Pourcent)) + ")" : "");
            if (fp != null && fp.Occupe) return L.T("Un travail de Tweakium");
            return null;
        }

        // Fenêtre de la fermeture : la première fois (question gardée), ou quand une tâche tourne alors que tu as choisi de quitter.
        public static ContenuBoite ContenuFermeture(string tache, bool premiereFois)
        {
            var c = new ContenuBoite();
            c.Barre = "Fermer Tweakium";
            c.Glyphe = "EA8F";
            c.Couleur = Coul.Rubrique("À propos");
            c.CouleurPrincipal = c.Couleur;
            c.SiFerme = MessageBoxResult.Cancel;
            if (premiereFois)
            {
                c.Titre = "Garder Tweakium en fond ?";
                c.Intro = "Il reste près de l'horloge, sans fenêtre, pour te prévenir d'une nouvelle version, de la fin d'un téléchargement ou de réglages défaits par Windows. Clique sur son icône pour le rouvrir, clic droit pour le quitter.\n\nTon choix est gardé : tu peux le changer dans À propos > Notifications.";
                if (tache != null) c.Alerte = L.F("En cours : {0}. Si tu quittes, ça s'arrête.", tache);
                c.Choix.Add(new Choix("Quitter", MessageBoxResult.No) { Glyphe = "E711" });
                c.Choix.Add(new Choix("Rester en fond", MessageBoxResult.Yes) { Principal = true, Glyphe = "E73E" });
            }
            else
            {
                c.Titre = "Une tâche est en cours";
                c.Intro = L.F("{0} n'est pas fini. Tweakium peut le finir en fond, près de l'horloge, et te prévenir quand c'est fait.", tache ?? L.T("Un travail de Tweakium"));
                c.Choix.Add(new Choix("Quitter quand même", MessageBoxResult.No) { Glyphe = "E711" });
                c.Choix.Add(new Choix("Finir en fond", MessageBoxResult.Yes) { Principal = true, Glyphe = "E73E" });
            }
            c.Largeur = 560;
            return c;
        }

        // Lancé avec Windows (-Fond, Programme.cs) : pas de fenêtre, seulement l'icône près de l'horloge.
        public static void CommencerEnFond()
        {
            enFond = true;
            MontrerIcone();
            MettreEnAvant();
            Programme.Trace("Lancé avec Windows : Tweakium attend en fond, près de l'horloge.");
        }

        static void PasserEnFond()
        {
            if (fp == null) return;
            enFond = true;
            MontrerIcone();
            if (!IconeHorloge.Presente(icone))
            {
                // Windows refuse l'icône (pas de barre des tâches, Explorateur arrêté ou bloqué) : cachée, la fenêtre serait
                // perdue. Elle est réduite dans la barre des tâches à la place, et l'icône reste demandée.
                enFond = false;
                fp.Fenetre.WindowState = WindowState.Minimized;
                Programme.Trace("Icône près de l'horloge refusée par Windows : la fenêtre est réduite au lieu d'être cachée.");
                return;
            }
            MettreEnAvant();
            // Posée ne veut pas dire visible : Windows range les nouvelles icônes derrière la flèche ^, ou nulle part quand
            // cette flèche est coupée. Introuvable, Tweakium tournerait sans qu'on puisse le rouvrir : on regarde d'abord.
            if (VueApres(1500) == false)
            {
                bool fleche = IconeHorloge.FlecheIconesCachees;
                Programme.Trace("Icône près de l'horloge posée mais cachée par Windows (" + (fleche ? "derrière la flèche ^)." : "flèche ^ coupée : elle ne se voit nulle part)."));
                if (!J.B(Prefs, "IconeCacheeExpliquee"))
                {
                    Prefs["IconeCacheeExpliquee"] = true;
                    Enregistrer();
                    if (Boite.Montrer(ContenuIconeCachee(fleche)) == MessageBoxResult.Yes) U.Lancer("ms-settings:taskbar", null);
                }
                if (!fleche)
                {
                    // Rien près de l'horloge : la fenêtre reste réduite dans la barre des tâches, là où on la retrouve.
                    enFond = false;
                    fp.Fenetre.WindowState = WindowState.Minimized;
                    Programme.Trace("La fenêtre est réduite au lieu d'être cachée.");
                    return;
                }
            }
            fp.Fenetre.Hide();
            Programme.Trace("Tweakium reste en fond, près de l'horloge.");
            if (!J.B(Prefs, "FondExplique"))
            {
                Prefs["FondExplique"] = true;
                Enregistrer();
                Envoyer(Taches, L.T("Tweakium reste en fond"), L.T("Clique sur son icône près de l'horloge pour le rouvrir, ou fais un clic droit pour le quitter."), true, null, null, true);
            }
            GC.Collect();   // l'interface n'est plus dessinée : la mémoire qu'elle tenait est rendue
        }

        // L'icône se voit-elle près de l'horloge ? Regardé hors du fil de l'interface (l'Explorateur dessine une nouvelle
        // icône un peu après l'avoir reçue, et peut tarder à répondre) ; la fenêtre continue d'être dessinée pendant ce temps.
        static bool? VueApres(int maxMs)
        {
            if (icone == null) return null;
            string texte = icone.Text;
            bool? vue = null;
            var cadre = new DispatcherFrame();
            var limite = new DispatcherTimer();
            limite.Interval = TimeSpan.FromMilliseconds(maxMs + 3000);   // Explorateur bloqué : on ne reste pas coincé
            limite.Tick += delegate { limite.Stop(); cadre.Continue = false; };
            var t = new Thread(delegate ()
            {
                var fin = DateTime.Now.AddMilliseconds(maxMs);
                bool? v;
                do { Thread.Sleep(300); v = IconeHorloge.Visible(texte); } while (v == false && DateTime.Now < fin);
                U.SurUI(delegate { vue = v; limite.Stop(); cadre.Continue = false; });
            });
            t.IsBackground = true;
            t.Name = "Icône près de l'horloge";
            t.Start();
            limite.Start();
            Dispatcher.PushFrame(cadre);
            return vue;
        }

        // Fenêtre (une seule fois) : l'icône de Tweakium est cachée par Windows, et comment la montrer.
        public static ContenuBoite ContenuIconeCachee(bool fleche)
        {
            var c = new ContenuBoite();
            c.Barre = "Fermer Tweakium";
            c.Glyphe = "EA8F";
            c.Couleur = Coul.Rubrique("À propos");
            c.CouleurPrincipal = c.Couleur;
            c.SiFerme = MessageBoxResult.No;
            if (fleche)
            {
                c.Titre = "L'icône de Tweakium est derrière la flèche ^";
                c.Intro = "Windows range les nouvelles icônes derrière la flèche ^, près de l'horloge : Tweakium t'y attend.\n\nPour l'avoir toujours en vue : Paramètres de Windows > Personnalisation > Barre des tâches, puis allume Tweakium dans les autres icônes.";
            }
            else
            {
                c.Titre = "Windows cache l'icône de Tweakium";
                c.Intro = "Sur ce PC, Windows ne montre pas l'icône de Tweakium près de l'horloge, et la flèche ^ des icônes cachées est coupée : en fond, Tweakium serait introuvable. Sa fenêtre reste donc réduite dans la barre des tâches.\n\nPour l'avoir près de l'horloge : Paramètres de Windows > Personnalisation > Barre des tâches, puis allume Tweakium dans les autres icônes.";
            }
            c.Choix.Add(new Choix("Compris", MessageBoxResult.No) { Glyphe = "E73E" });
            c.Choix.Add(new Choix("Ouvrir les paramètres", MessageBoxResult.Yes) { Principal = true, Glyphe = "E713" });
            c.Largeur = 560;
            return c;
        }

        // « Quitter Tweakium » (menu de l'icône) : vraie fermeture, même si une tâche tourne encore (on demande d'abord).
        static void Quitter()
        {
            if (fp == null) return;
            string tache = TacheEnCours();
            if (tache != null)
            {
                Ramener(null, null);
                if (!U.Oui(L.F("{0} n'est pas fini. Quitter Tweakium quand même ?", tache), MessageBoxImage.Warning)) return;
            }
            quitter = true;
            fp.Fenetre.Close();
        }

        // ----- Icône près de l'horloge -----
        // Windows peut la perdre (Explorateur qui redémarre) ou la refuser sans le dire (pas encore prêt à l'ouverture de
        // session) : tant qu'elle doit se voir, elle est vérifiée toutes les 15 secondes et remise si besoin (IconeHorloge.cs).
        static DispatcherTimer garde;
        static bool verificationEnCours, sansReglagesParIcone;
        static SD.Icon iconeSeule, iconeChiffre;   // l'icône de Tweakium, et la même avec le petit chiffre (PastilleBarre)
        static int chiffre;

        // Le petit chiffre en bas à droite de l'icône près de l'horloge : nouvelle version, nouveau pilote (0 = l'icône seule).
        public static void Pastille(int n)
        {
            chiffre = n;
            if (icone != null) PoserChiffre();
        }

        static void PoserChiffre()
        {
            if (iconeSeule == null) iconeSeule = icone.Icon;
            SD.Icon avant = iconeChiffre;
            try
            {
                iconeChiffre = chiffre > 0 && iconeSeule != null ? PastilleBarre.IconeAvec(iconeSeule, chiffre) : null;
                icone.Icon = iconeChiffre ?? iconeSeule;
            }
            catch (Exception e) { Programme.Trace("Chiffre sur l'icône près de l'horloge : " + e.Message); iconeChiffre = null; icone.Icon = iconeSeule; }
            if (avant != null && !ReferenceEquals(avant, iconeChiffre)) avant.Dispose();
        }

        static WF.NotifyIcon NouvelleIcone()
        {
            var i = new WF.NotifyIcon();
            try
            {
                using (var flux = Assembly.GetExecutingAssembly().GetManifestResourceStream("Tweakium.ico"))
                    if (flux != null) i.Icon = new SD.Icon(flux, WF.SystemInformation.SmallIconSize);
            }
            catch { }
            if (i.Icon == null) { try { i.Icon = SD.Icon.ExtractAssociatedIcon(Programme.Exe); } catch { i.Icon = SD.SystemIcons.Application; } }
            i.Text = "Tweakium";
            return i;
        }

        static void MontrerIcone()
        {
            if (icone == null)
            {
                icone = NouvelleIcone();
                icone.MouseClick += delegate (object s, WF.MouseEventArgs e) { if (e.Button == WF.MouseButtons.Left) U.Plus_tard(delegate { Ramener(null, null); }); };
                icone.BalloonTipClicked += delegate
                {
                    string p = pageAuClic; Action a = actionAuClic;
                    pageAuClic = null; actionAuClic = null;
                    U.Plus_tard(delegate { Ramener(p, a); });
                };
                // Clic droit : le menu de Tweakium (MenuTweakium.cs), pas celui de Windows Forms.
                icone.MouseUp += delegate (object s, WF.MouseEventArgs e) { if (e.Button == WF.MouseButtons.Right) OuvrirMenu(SourisEcran()); };
                if (chiffre > 0) PoserChiffre();
            }
            if (!icone.Visible)
            {
                icone.Visible = true;
                IconeHorloge.Brancher(icone);
            }
            // Windows Forms croit l'icône posée même quand Windows l'a refusée : on vérifie, et on la redemande.
            if (!IconeHorloge.Presente(icone)) Remettre("refusée par Windows");
            Garder();
        }

        // Retirée puis reposée : Windows la reprend comme une nouvelle icône.
        static void Remettre(string pourquoi)
        {
            if (icone == null) return;
            try
            {
                IconeHorloge.Reposer(icone);
                Programme.Trace("Icône près de l'horloge remise (" + pourquoi + ") : " + (IconeHorloge.Presente(icone) ? "elle est là." : "Windows la refuse encore, nouvel essai dans 15 s."));
            }
            catch (Exception e) { Programme.Trace("Icône près de l'horloge : " + e.Message); }
        }

        static void Garder()
        {
            if (Essais) return;
            if (garde == null)
            {
                garde = new DispatcherTimer();
                garde.Tick += delegate { Verifier(); };
            }
            if (!garde.IsEnabled)
            {
                garde.Interval = TimeSpan.FromSeconds(2);   // un 1er tour vite (Windows 11 vient de découvrir l'icône), puis toutes les 15 s
                garde.Start();
            }
        }

        static void Verifier()
        {
            garde.Interval = TimeSpan.FromSeconds(15);
            if (icone == null || !icone.Visible) { garde.Stop(); return; }
            if (enFond) MettreEnAvant();
            if (verificationEnCours) return;
            IntPtr h; int n;
            if (!IconeHorloge.Lire(icone, out h, out n)) return;
            string texte = icone.Text;
            verificationEnCours = true;
            // Hors du fil de l'interface : si l'Explorateur est bloqué, c'est ce fil-là qui attend, pas la fenêtre.
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool la = IconeHorloge.Presente(h, n, texte);
                U.SurUI(delegate
                {
                    verificationEnCours = false;
                    if (!la && icone != null && icone.Visible) Remettre("disparue de la barre des tâches");
                });
            });
        }

        // Windows 11 : l'icône à côté de l'horloge, pas derrière la flèche ^ (ni invisible quand la flèche est coupée). Une
        // seule fois par icône que Windows connaît : ton choix dans ses Paramètres reste le tien. Windows ne connaît l'icône
        // qu'après l'avoir reçue, et en voit une nouvelle si le .exe change de place : la garde regarde à chaque tour.
        static void MettreEnAvant()
        {
            if (sansReglagesParIcone || Essais || icone == null) return;
            var deja = new HashSet<string>(J.L(Prefs, "IconesEnAvant"), StringComparer.OrdinalIgnoreCase);
            var nouvelles = IconeHorloge.MettreEnAvant(deja);
            if (nouvelles == null)
            {
                if (!IconeHorloge.ReglagesParIcone) sansReglagesParIcone = true;   // Windows 10 : il n'y a que la flèche ^
                return;
            }
            if (nouvelles.Count == 0) return;
            foreach (string n in nouvelles) deja.Add(n);
            Prefs["IconesEnAvant"] = deja.ToArray();
            Enregistrer();
            Programme.Trace("Icône près de l'horloge mise à côté de l'horloge (Windows 11, " + string.Join(", ", nouvelles.ToArray()) + ").");
            Remettre("mise à côté de l'horloge");   // reposée : Windows relit son réglage
        }

        static void RetirerIcone()
        {
            if (icone == null || enFond) return;
            icone.Visible = false;
            if (garde != null) garde.Stop();
        }

        static void Fin()
        {
            if (garde != null) garde.Stop();
            if (icone == null) return;
            try { icone.Visible = false; icone.Dispose(); } catch { }
            icone = null;
            if (iconeChiffre != null) { iconeChiffre.Dispose(); iconeChiffre = null; }
        }

        // Menu de l'icône : le logo et la version en tête, puis ouvrir, rechercher une mise à jour, quitter.
        static MenuTweakium OuvrirMenu(System.Windows.Point ecran)
        {
            var choix = new List<ChoixMenu>();
            var ouvrir = new ChoixMenu("E8A7", "Ouvrir Tweakium", true, delegate { Ramener(null, null); });
            ouvrir.Gras = true;
            choix.Add(ouvrir);
            // Ce que compte le petit chiffre de l'icône, chacun un clic plus loin.
            if (VeilleNvidia.Disponible)
                choix.Add(new ChoixMenu("E7F4", "Pilote Nvidia " + VeilleNvidia.Dernier + " disponible", true, delegate { Ramener("Pilotes", null); }));
            if (PastilleBarre.MajDisponible)
                choix.Add(new ChoixMenu("E896", "Tweakium " + MiseAJour.Version + " est disponible", true, delegate { Ramener(null, delegate { BandeauMaj.Montrer(true); }); }));
            choix.Add(new ChoixMenu("E895", "Rechercher une mise à jour", true, delegate
            {
                if (MiseAJour.Depot() == null) { Ramener("À propos", null); return; }
                rechercheDepuisMenu = true;
                MiseAJour.Verifier(false);
            }));
            choix.Add(ChoixMenu.Separation());
            choix.Add(new ChoixMenu("E7E8", "Quitter Tweakium", true, Quitter));
            return MenuTweakium.Ouvrir(choix, ecran, false, null, MenuTweakium.Entete());
        }

        static System.Windows.Point SourisEcran()
        {
            var p = WF.Control.MousePosition;
            return new System.Windows.Point(p.X, p.Y);
        }

        // ----- Carte « Notifications » de la page À propos -----
        public static Border Carte(string couleur)
        {
            StackPanel corps;
            var carte = Cartes.Carte("EA8F", couleur, "Notifications", "Windows te prévient quand Tweakium n'est pas devant toi : nouvelle version, téléchargement fini, réglages défaits.",
                "Seulement quand la fenêtre de Tweakium est réduite, cachée derrière une autre ou gardée en fond près de l'horloge : devant toi, la fenêtre suffit.\n" +
                "Un clic sur la notification ramène Tweakium sur la bonne page. Rien n'est envoyé sur Internet : c'est Windows qui affiche la notification.\n" +
                "Une nouvelle version ou un nouveau pilote ajoute aussi un petit chiffre sur l'icône de Tweakium, dans la barre des tâches, jusqu'à ce qu'il soit installé.", out corps);
            var lignes = new StackPanel();
            lignes.Margin = new Thickness(0, 2, 0, 10);
            lignes.Children.Add(Ligne("E895", "Nouvelle version de Tweakium", "Une seule fois par version.", Maj, true));
            // Seulement sur un PC avec une carte Nvidia (pas encore lue : la ligne reste, comme sur les captures).
            if (!Materiel.Pret || Materiel.Nvidia || Materiel.ToutAfficher || Captures.Dossier != null)
                lignes.Children.Add(Ligne("E7F4", "Nouveau pilote Nvidia", "Vérifié une fois par jour chez Nvidia, tant que Tweakium est ouvert ou en fond.", Pilote, false));
            lignes.Children.Add(Ligne("E896", "Fin d'un téléchargement ou d'une longue tâche", "ISO de Windows, « Créer ton ISO », clé USB, sauvegarde, installations, pilote, réparation de Windows…", Taches, false));
            lignes.Children.Add(Ligne("E7BA", "Réglages défaits par Windows", "Vérifié toutes les 3 heures quand Tweakium reste ouvert ou en fond.", Defaits, false));
            lignes.Children.Add(LigneFermeture());
            lignes.Children.Add(LigneLancement());
            corps.Children.Add(lignes);
            // Toutes les notifications coupées dans Windows (réglage de Windows, ou « Désactiver toutes les notifications ») : on le dit.
            if (CoupeesDansWindows())
            {
                var note = Cartes.NouvelEtat(Coul.Orange, "E7BA", "Windows n'affiche aucune notification", "Elles sont coupées dans les paramètres de Windows : Tweakium ne peut pas te prévenir tant qu'elles le restent.");
                note.Cadre.Margin = new Thickness(0, 0, 0, 10);
                corps.Children.Add(note.Cadre);
            }
            // Pastilles de la barre des tâches coupées dans Windows : le petit chiffre ne se verra pas sur le bouton de Tweakium.
            if (PastilleBarre.CacheesDansWindows)
            {
                var note = Cartes.NouvelEtat(Coul.Orange, "E7BA", "Windows cache les pastilles de la barre des tâches", "Le petit chiffre ne se voit pas sur le bouton de Tweakium. Pour le voir : Paramètres de Windows > Personnalisation > Barre des tâches > Comportements de la barre des tâches, puis coche « Afficher les badges sur les applications de la barre des tâches ».");
                note.Cadre.Margin = new Thickness(0, 0, 0, 10);
                corps.Children.Add(note.Cadre);
            }
            Etapes.Boutons(corps,
                U.Bouton("Essayer une notification", Essai, null, "EA8F"),
                U.Bouton("Notifications de Windows", delegate { U.Lancer("ms-settings:notifications", null); }, null, "E713"));
            return carte;
        }

        static FrameworkElement Ligne(string glyphe, string titre, string texte, string sorte, bool premiere)
        {
            var g = U.Grille("Auto", "*", "Auto");
            g.Margin = new Thickness(0, 10, 0, 10);
            var ic = U.Glyphe(glyphe, 16, Coul.Sous);
            ic.Margin = new Thickness(2, 2, 14, 0);
            ic.VerticalAlignment = VerticalAlignment.Top;
            var tx = new StackPanel();
            tx.VerticalAlignment = VerticalAlignment.Center;
            tx.Children.Add(U.Gras(titre, Coul.Texte, Police.Nom));
            var ph = U.Texte(texte, Coul.Sous, Police.Petit, new Thickness(0, 2, 0, 0));
            ph.TextWrapping = TextWrapping.Wrap;
            tx.Children.Add(ph);
            var cb = Interrupteur.Creer("Coupée", "Activée");
            cb.Margin = new Thickness(16, 0, 0, 0);
            cb.VerticalAlignment = VerticalAlignment.Center;
            cb.IsChecked = Voulue(sorte);
            System.Windows.Automation.AutomationProperties.SetName(cb, L.T(titre));
            cb.Click += delegate
            {
                Vouloir(sorte, cb.IsChecked == true);
                if (sorte == Pilote) VeilleNvidia.Rallumer();   // rallumé : on regarde tout de suite ; coupé : le chiffre part
                else if (sorte == Maj) PastilleBarre.Rafraichir();
            };
            U.Cellule(g, ic, 0); U.Cellule(g, tx, 1); U.Cellule(g, cb, 2);
            return Separer(g, premiere);
        }

        static FrameworkElement LigneFermeture()
        {
            var g = U.Grille("Auto", "*", "Auto");
            g.Margin = new Thickness(0, 10, 0, 10);
            var ic = U.Glyphe("E8BB", 16, Coul.Sous);
            ic.Margin = new Thickness(2, 2, 14, 0);
            ic.VerticalAlignment = VerticalAlignment.Top;
            var tx = new StackPanel();
            tx.VerticalAlignment = VerticalAlignment.Center;
            tx.Children.Add(U.Gras("Quand tu fermes la fenêtre", Coul.Texte, Police.Nom));
            var ph = U.Texte("", Coul.Sous, Police.Petit, new Thickness(0, 2, 0, 0));
            ph.TextWrapping = TextWrapping.Wrap;
            tx.Children.Add(ph);
            var choix = new[] { "", "fond", "quitter" };
            var phrases = new[]
            {
                "Tweakium te demande la prochaine fois.",
                "Tweakium reste près de l'horloge et te prévient. Clic droit sur son icône > Quitter pour le fermer.",
                "Tweakium se ferme. Si une tâche tourne encore, il te propose de la finir en fond."
            };
            var d = new Deroulant(250);
            d.Options(new[] { "Me demander", "Rester en fond", "Quitter Tweakium" }, Array.IndexOf(choix, Fermeture));
            ph.Text = L.T(phrases[Math.Max(0, Array.IndexOf(choix, Fermeture))]);
            d.Choisi = delegate (int i) { Fermeture = choix[i]; d.Poser(i, null); ph.Text = L.T(phrases[i]); };
            d.Bouton.Margin = new Thickness(16, 0, 0, 0);
            d.Bouton.VerticalAlignment = VerticalAlignment.Center;
            System.Windows.Automation.AutomationProperties.SetName(d.Bouton, L.T("Quand tu fermes la fenêtre"));
            U.Cellule(g, ic, 0); U.Cellule(g, tx, 1); U.Cellule(g, d.Bouton, 2);
            return Separer(g, false);
        }

        // Interrupteur « Lancer Tweakium avec Windows » (éteint d'office) : l'état vient du Planificateur de tâches lui-même.
        static FrameworkElement LigneLancement()
        {
            var g = U.Grille("Auto", "*", "Auto");
            g.Margin = new Thickness(0, 10, 0, 10);
            var ic = U.Glyphe("E7E8", 16, Coul.Sous);
            ic.Margin = new Thickness(2, 2, 14, 0);
            ic.VerticalAlignment = VerticalAlignment.Top;
            var tx = new StackPanel();
            tx.VerticalAlignment = VerticalAlignment.Center;
            tx.Children.Add(U.Gras("Lancer Tweakium avec Windows", Coul.Texte, Police.Nom));
            var ph = U.Texte("Il démarre caché près de l'horloge quand tu ouvres ta session, prêt à te prévenir. Clique sur son icône pour l'ouvrir.", Coul.Sous, Police.Petit, new Thickness(0, 2, 0, 0));
            ph.TextWrapping = TextWrapping.Wrap;
            tx.Children.Add(ph);
            var cb = Interrupteur.Creer("Coupé", "Activé");
            cb.Margin = new Thickness(16, 0, 0, 0);
            cb.VerticalAlignment = VerticalAlignment.Center;
            cb.IsChecked = false;
            cb.IsEnabled = false;   // le temps de lire la tâche
            System.Windows.Automation.AutomationProperties.SetName(cb, L.T("Lancer Tweakium avec Windows"));
            bool actif = false;
            U.FondSta(delegate { actif = LanceAvecWindows; }, delegate { cb.IsChecked = actif; cb.IsEnabled = true; });
            cb.Click += delegate
            {
                bool oui = cb.IsChecked == true;
                cb.IsEnabled = false;
                string erreur = null;
                U.FondSta(delegate { erreur = LancerAvecWindows(oui); }, delegate
                {
                    cb.IsEnabled = true;
                    if (erreur != null)
                    {
                        cb.IsChecked = !oui;
                        Journal.Ecrire("La tâche planifiée n'a pas pu être " + (oui ? "créée" : "supprimée") + " : " + erreur, "Erreur");
                        return;
                    }
                    string m = oui ? "Tweakium se lancera avec Windows, caché près de l'horloge." : "Tweakium ne se lance plus avec Windows.";
                    Journal.Ecrire(Programme.Simulation ? "(simulation) " + m + " Rien n'est écrit." : m, Programme.Simulation ? "Attention" : "OK");
                    Toast.Montrer(m, null, Coul.Rubrique("À propos"), true);
                });
            };
            U.Cellule(g, ic, 0); U.Cellule(g, tx, 1); U.Cellule(g, cb, 2);
            return Separer(g, false);
        }

        // ----- Lancer Tweakium avec Windows -----
        // Tâche planifiée « \Tweakium\Lancement », à l'ouverture de ta session et 30 secondes après : Tweakium tourne en
        // administrateur, et Windows ne lance jamais un programme administrateur depuis la clé Run sans le demander.
        // Elle est faite par le Planificateur de tâches lui-même (Schedule.Service), sans console ni script, avec ce que
        // schtasks ne sait pas régler : priorité normale (celle d'une tâche planifiée est basse d'office, l'appli serait
        // moins fluide), pas d'arrêt au bout de 3 jours, ni sur batterie. Tweakium démarre caché près de l'horloge (-Fond).
        const string DossierTache = "\\Tweakium", NomLancement = "Lancement";

        static dynamic Planificateur()
        {
            dynamic ts = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
            ts.Connect();
            return ts;
        }

        // Le .exe que lance la tâche (null : pas de tâche).
        static string ExeDuLancement()
        {
            try
            {
                dynamic t = Planificateur().GetFolder(DossierTache).GetTask(NomLancement);
                string xml = Convert.ToString((object)t.Xml) ?? "";
                var m = System.Text.RegularExpressions.Regex.Match(xml, "<Command>([^<]*)</Command>");
                return m.Success ? System.Net.WebUtility.HtmlDecode(m.Groups[1].Value).Trim('"') : "";
            }
            catch { return null; }
        }

        public static bool LanceAvecWindows { get { return ExeDuLancement() != null; } }

        // null = fait ; sinon le message d'erreur. En simulation, rien n'est écrit.
        public static string LancerAvecWindows(bool oui)
        {
            if (Programme.Simulation) return null;
            try
            {
                dynamic ts = Planificateur();
                if (oui)
                {
                    dynamic dossier;
                    try { dossier = ts.GetFolder(DossierTache); }
                    catch { dossier = ts.GetFolder("\\").CreateFolder(DossierTache.TrimStart('\\'), null); }
                    dossier.RegisterTask(NomLancement, XmlLancement(), 6, null, null, 3, null);   // 6 : créer ou remplacer ; 3 : ta session ouverte
                    Programme.Trace("Tâche de lancement avec Windows enregistrée : " + Programme.Exe);
                }
                else if (ExeDuLancement() != null)
                {
                    ts.GetFolder(DossierTache).DeleteTask(NomLancement, 0);
                    Programme.Trace("Tâche de lancement avec Windows supprimée.");
                }
                return null;
            }
            catch (Exception e) { Programme.Trace("Lancement avec Windows : " + e); return e.Message; }
        }

        // Tweakium.exe déplacé depuis : la tâche est refaite avec le nouveau chemin (au lancement, en arrière-plan).
        static void VerifierLancement()
        {
            string exe = ExeDuLancement();
            if (string.IsNullOrEmpty(exe) || string.IsNullOrEmpty(Programme.Exe) || string.Equals(exe, Programme.Exe, StringComparison.OrdinalIgnoreCase)) return;
            LancerAvecWindows(true);
        }

        // Essai sur une machine de GitHub (-EssaiLancement) : la vraie tâche est créée, relue (chemin, réglages) puis supprimée.
        public static int EssaiLancement(string fichier)
        {
            var r = new List<string>();
            bool ok = true;
            try
            {
                string err = LancerAvecWindows(true);
                r.Add("Create: " + (err ?? "ok"));
                string exe = ExeDuLancement();
                r.Add("Exe in the task: " + (exe ?? "(no task)"));
                ok &= err == null && string.Equals(exe, Programme.Exe, StringComparison.OrdinalIgnoreCase);
                try
                {
                    dynamic t = Planificateur().GetFolder(DossierTache).GetTask(NomLancement);
                    dynamic s = t.Definition.Settings;
                    string prio = Convert.ToString((object)s.Priority), limite = Convert.ToString((object)s.ExecutionTimeLimit);
                    bool batterie = (bool)s.DisallowStartIfOnBatteries || (bool)s.StopIfGoingOnBatteries;
                    r.Add("Priority: " + prio + ", time limit: " + limite + ", battery rules: " + batterie + ", run level: " + Convert.ToString((object)t.Definition.Principal.RunLevel));
                    ok &= prio == "4" && limite == "PT0S" && !batterie;
                    r.Add(Convert.ToString((object)t.Xml));
                }
                catch (Exception e) { r.Add("Read: " + e.Message); ok = false; }
                err = LancerAvecWindows(true);   // une 2e fois (case rallumée, ou exe déplacé) : remplace sans erreur
                r.Add("Create again: " + (err ?? "ok"));
                ok &= err == null;
                err = LancerAvecWindows(false);
                r.Add("Delete: " + (err ?? "ok") + ", task " + (ExeDuLancement() == null ? "gone" : "STILL THERE"));
                ok &= err == null && ExeDuLancement() == null;
                err = LancerAvecWindows(false);
                r.Add("Delete when there is none: " + (err ?? "ok"));
                ok &= err == null;
            }
            catch (Exception e) { r.Add("ERROR: " + e); ok = false; }
            r.Add(ok ? "RESULT: OK" : "RESULT: FAILED");
            try { File.WriteAllLines(fichier, r.ToArray(), new UTF8Encoding(false)); } catch { }
            return ok ? 0 : 1;
        }

        // Essai sur une machine de GitHub (-EssaiIcone <dossier>) : la vraie icône près de l'horloge, mise à côté de l'horloge
        // (Windows 11), perdue dans le dos de Windows Forms puis l'Explorateur arrêté : elle doit revenir à chaque fois.
        // Images de la barre des tâches : icone-0-cachee, icone-1-direct (réglage écrit), icone-2-reposee, icone-3-apres-explorateur.
        public static int EssaiIcone(string dossier)
        {
            var r = new List<string>();
            bool ok = true;
            WF.NotifyIcon i = null;
            try
            {
                Directory.CreateDirectory(dossier);
                // Une étape d'avant peut avoir laissé l'Explorateur arrêté : la barre des tâches doit être là pour commencer.
                if (!AttendreBarre(1))
                {
                    System.Diagnostics.Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"));
                    r.Add("Explorer was not running: started (taskbar " + (AttendreBarre(30) ? "ready" : "STILL MISSING") + ").");
                    Pomper(5000);
                }
                IconeHorloge.AutoriserBarreRecreee();
                i = NouvelleIcone();
                i.Visible = true;
                IconeHorloge.Brancher(i);
                IntPtr h; int n;
                bool lu = IconeHorloge.Lire(i, out h, out n);
                r.Add("Icon window and number read: " + lu + " (window " + h + ", number " + n + ")");
                ok &= lu;
                bool la = IconeHorloge.Presente(i);
                r.Add("Shown near the clock: " + la);
                ok &= la;
                r.Add("Per-icon settings (Windows 11 tray): " + IconeHorloge.ReglagesParIcone);
                if (IconeHorloge.ReglagesParIcone)
                {
                    int k = 0;
                    while (k < 40 && IconeHorloge.Decrire().StartsWith("No entry")) { Pomper(250); k++; }
                    r.Add("Windows knows the icon after " + (k * 250) + " ms: " + IconeHorloge.Decrire());
                    Pomper(1500);
                    ImageBarre(Path.Combine(dossier, "icone-0-cachee.png"));
                    r.Add("Hidden (before): " + IconeHorloge.DecrireEmplacement(i) + " | seen in the taskbar (UI Automation): " + VisibleEssai(i));
                    var e = IconeHorloge.MettreEnAvant(new string[0]);
                    r.Add("Moved next to the clock: " + (e == null ? "Windows does not know the icon" : (e.Count == 0 ? "nothing to do" : string.Join(", ", e.ToArray()))));
                    ok &= e != null && e.Count > 0;
                    Pomper(3000);
                    ImageBarre(Path.Combine(dossier, "icone-1-direct.png"));
                    r.Add("After the setting (live): " + IconeHorloge.DecrireEmplacement(i) + " | seen in the taskbar (UI Automation): " + VisibleEssai(i));
                    IconeHorloge.Reposer(i);
                    Pomper(2000);
                    ImageBarre(Path.Combine(dossier, "icone-2-reposee.png"));
                    r.Add("After putting it back: " + IconeHorloge.DecrireEmplacement(i) + " | seen in the taskbar (UI Automation): " + VisibleEssai(i));
                    r.Add(IconeHorloge.Decrire());
                    // Déjà mise en avant par Tweakium : on n'y retouche plus (le choix fait ensuite dans les Paramètres reste).
                    var encore = IconeHorloge.MettreEnAvant(new HashSet<string>(e ?? new List<string>()));
                    r.Add("Second pass leaves it alone: " + (encore != null && encore.Count == 0));
                    ok &= encore != null && encore.Count == 0;
                }
                // Perdue sans que Windows Forms le sache (il la croit toujours là) : la garde la voit et la remet.
                bool retiree = IconeHorloge.RetirerEnDouce(i);
                bool absente = !IconeHorloge.Presente(i);
                if (absente) IconeHorloge.Reposer(i);
                bool remise = IconeHorloge.Presente(i);
                r.Add("Lost behind Windows Forms' back: removed " + retiree + ", seen missing " + absente + ", put back " + remise);
                ok &= retiree && absente && remise;
                // L'Explorateur qui redémarre : la barre des tâches renaît vide et envoie « TaskbarCreated ».
                foreach (var p in System.Diagnostics.Process.GetProcessesByName("explorer")) { try { p.Kill(); } catch { } }
                r.Add("Explorer stopped.");
                Pomper(4000);
                if (!AttendreBarre(4))
                {
                    System.Diagnostics.Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"));
                    r.Add("Explorer started again by the test (Windows did not restart it).");
                }
                int s = 0;
                bool revenue = false;
                for (; s < 45 && !revenue; s++) { Pomper(1000); revenue = IconeHorloge.Presente(i); }
                r.Add("Back after Explorer restarted, on its own (TaskbarCreated): " + (revenue ? "yes, after " + s + " s" : "NO"));
                ok &= revenue;
                Pomper(4000);
                ImageBarre(Path.Combine(dossier, "icone-3-apres-explorateur.png"));
                bool? vue = VisibleEssai(i);
                r.Add("Seen in the taskbar after Explorer restarted (UI Automation): " + vue + ", hidden icon menu (^) on: " + IconeHorloge.FlecheIconesCachees);
                if (IconeHorloge.ReglagesParIcone) ok &= vue == true;   // réglage écrit plus haut : l'Explorateur neuf l'a lu
            }
            catch (Exception e) { r.Add("ERROR: " + e); ok = false; }
            finally { if (i != null) { try { i.Visible = false; i.Dispose(); } catch { } } }
            r.Add(ok ? "RESULT: OK" : "RESULT: FAILED");
            try { File.WriteAllLines(Path.Combine(dossier, "icone.txt"), r.ToArray(), new UTF8Encoding(false)); } catch { }
            return ok ? 0 : 1;
        }

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        static extern IntPtr FindWindow(string classe, string titre);

        // La barre des tâches est-elle là (au plus secondes secondes d'attente) ?
        static bool AttendreBarre(int secondes)
        {
            var fin = DateTime.Now.AddSeconds(secondes);
            do
            {
                if (FindWindow("Shell_TrayWnd", null) != IntPtr.Zero) return true;
                Pomper(250);
            } while (DateTime.Now < fin);
            return false;
        }

        // UI Automation depuis un autre fil (comme dans l'appli), en laissant passer les messages de Windows.
        static bool? VisibleEssai(WF.NotifyIcon i)
        {
            string texte = i.Text;
            bool? v = null;
            bool fini = false;
            var t = new Thread(delegate () { v = IconeHorloge.Visible(texte); fini = true; });
            t.IsBackground = true;
            t.Start();
            var fin = DateTime.Now.AddSeconds(10);
            while (!fini && DateTime.Now < fin) Pomper(100);
            return v;
        }

        // Laisse passer les messages de Windows (TaskbarCreated, clics) pendant ms millisecondes.
        static void Pomper(int ms)
        {
            var fin = DateTime.Now.AddMilliseconds(ms);
            while (DateTime.Now < fin) { WF.Application.DoEvents(); Thread.Sleep(50); }
        }

        // Le bas de l'écran principal (la barre des tâches et l'horloge).
        static void ImageBarre(string fichier)
        {
            try
            {
                var b = WF.Screen.PrimaryScreen.Bounds;
                int haut = Math.Min(b.Height, 120), large = Math.Min(b.Width, 900);
                using (var bmp = new SD.Bitmap(large, haut))
                {
                    using (var g = SD.Graphics.FromImage(bmp)) g.CopyFromScreen(b.Right - large, b.Bottom - haut, 0, 0, bmp.Size);
                    bmp.Save(fichier, SD.Imaging.ImageFormat.Png);
                }
            }
            catch { }
        }

        static string XmlLancement()
        {
            string u = SecurityElement.Escape(WindowsIdentity.GetCurrent().Name);
            return "<?xml version=\"1.0\" encoding=\"UTF-16\"?>"
                + "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">"
                + "<RegistrationInfo><Author>Tweakium</Author><Description>" + SecurityElement.Escape(L.T("Lance Tweakium caché près de l'horloge quand tu ouvres ta session (À propos > Notifications).")) + "</Description></RegistrationInfo>"
                + "<Triggers><LogonTrigger><Enabled>true</Enabled><UserId>" + u + "</UserId><Delay>PT30S</Delay></LogonTrigger></Triggers>"
                + "<Principals><Principal id=\"Author\"><UserId>" + u + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>"
                + "<Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>"
                + "<StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><AllowHardTerminate>true</AllowHardTerminate><StartWhenAvailable>false</StartWhenAvailable>"
                + "<IdleSettings><StopOnIdleEnd>false</StopOnIdleEnd><RestartOnIdle>false</RestartOnIdle></IdleSettings>"
                + "<AllowStartOnDemand>true</AllowStartOnDemand><Enabled>true</Enabled><Hidden>false</Hidden><ExecutionTimeLimit>PT0S</ExecutionTimeLimit><Priority>4</Priority></Settings>"
                + "<Actions Context=\"Author\"><Exec><Command>" + SecurityElement.Escape(Programme.Exe) + "</Command><Arguments>-Fond</Arguments></Exec></Actions></Task>";
        }

        // Un filet entre deux lignes (pas au-dessus de la première).
        static FrameworkElement Separer(FrameworkElement ligne, bool premiere)
        {
            var b = new Border();
            b.BorderBrush = Coul.P(Coul.Bord);
            b.BorderThickness = new Thickness(0, premiere ? 0 : 1, 0, 0);
            b.Child = ligne;
            return b;
        }

        // Toutes les notifications de Windows coupées (Paramètres > Notifications, ou un outil de réglages).
        static bool CoupeesDansWindows()
        {
            try
            {
                using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\PushNotifications"))
                {
                    object v = k != null ? k.GetValue("ToastEnabled") : null;
                    return v is int && (int)v == 0;
                }
            }
            catch { return false; }
        }

        // ----- Captures (README, avant / après) : une vraie notification ou le menu de l'icône, pris à l'écran -----
        public static void Exemple(string quoi)
        {
            exemple = true;
            if (quoi == "menu")
            {
                MontrerIcone();
                var zone = WF.Screen.PrimaryScreen.WorkingArea;
                OuvrirMenu(new System.Windows.Point(zone.Right - 120, zone.Bottom + 20));   // comme un clic droit sur l'icône, dans la barre des tâches
                return;
            }
            if (quoi == "tache")
            {
                Envoyer(Taches, L.T("Téléchargement de Windows"), L.F("{0} en {1}", L.T("ISO prêt"), Progression.Duree(8 * 60)) + "\n" + L.T("Clique ici pour revenir dans Tweakium."), true, null, null, true);
                return;
            }
            string v = BandeauMaj.Suivante(Programme.Version);
            Envoyer(Maj, L.F("Tweakium {0} est disponible", v),
                    L.F("Tu as la {0}. Clique ici pour mettre à jour : tes réglages et tout ce que tu as fait sont gardés.", Programme.Version), true, null, null, true);
        }

        // Captures : l'icône mise à côté de l'horloge dès que Windows la connaît (sinon derrière la flèche ^, invisible
        // sur l'image). Seulement sur la machine de GitHub : MettreEnAvant n'est jamais fait en captures autrement.
        public static void ExempleEnAvant()
        {
            if (icone == null || !IconeHorloge.ReglagesParIcone) return;
            int essais = 0;   // 40 x 200 ms : l'Explorateur vient peut-être de redémarrer (ExempleBarre)
            var t = new DispatcherTimer();
            t.Interval = TimeSpan.FromMilliseconds(200);
            t.Tick += delegate
            {
                var e = icone != null ? IconeHorloge.MettreEnAvant(new string[0]) : new List<string>();
                if ((e != null || ++essais > 40) && t.IsEnabled)
                {
                    t.Stop();
                    if (e != null && e.Count > 0 && icone != null) IconeHorloge.Reposer(icone);
                }
            };
            t.Start();
        }

        // Captures : la barre des tâches doit être là (une étape d'avant de l'essai GitHub peut avoir arrêté l'Explorateur).
        public static void ExempleBarre()
        {
            if (AttendreBarre(1)) return;
            try { System.Diagnostics.Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe")); }
            catch (Exception e) { Programme.Trace("Captures : Explorateur pas relancé : " + e.Message); return; }
            Programme.Trace("Captures : Explorateur relancé, barre des tâches " + (AttendreBarre(30) ? "prête." : "toujours absente."));
            Pomper(4000);   // le temps que les boutons et les icônes près de l'horloge s'y posent
        }

        public static void FinExemple()
        {
            bool etait = exemple;
            exemple = false;
            try
            {
                if (icone == null) return;
                if (etait && MenuTweakium.Ouvert != null) MenuTweakium.Ouvert.Fermer();
                if (!enFond) icone.Visible = false;
            }
            catch { }
        }

        // Image de tout l'écran principal (la notification et le menu sont dessinés par Windows, pas dans la fenêtre).
        public static void ImageEcran(string fichier)
        {
            var b = WF.Screen.PrimaryScreen.Bounds;
            using (var bmp = new SD.Bitmap(b.Width, b.Height))
            {
                using (var g = SD.Graphics.FromImage(bmp)) g.CopyFromScreen(b.Left, b.Top, 0, 0, bmp.Size);
                bmp.Save(fichier, SD.Imaging.ImageFormat.Png);
            }
        }
    }
}
