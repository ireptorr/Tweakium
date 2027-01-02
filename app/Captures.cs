// Tweakium : captures d'écran automatiques pour le README (lancer avec -Simulation -Captures "dossier").
// Fait le tour de quelques pages dans chaque thème, enregistre une image PNG nette (2x) de la fenêtre pour chacune,
// remet le thème, la taille de la fenêtre et la page d'avant, puis ferme Tweakium.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Tweakium
{
    public static class Captures
    {
        public static string Dossier;   // non nul = mode captures
        public static string Seulement; // non nul : seulement les images dont le nom commence par un de ces textes (-Seulement reseau ou -Seulement jeu-noir,services)

        static readonly List<string> faitsCapture = new List<string>();

        class Etape
        {
            public string Theme, Page, Fichier;
            public string Recherche;        // non nul : la page est filtrée sur ce texte (un identifiant de réglage, par exemple)
            public bool Bas, Details, Fait;
            public bool Anciens;            // textes d'origine des sources (capture « avant »)
            public string Deplier;          // page Services : groupe à déplier (« S », « A », « G ») ; page de réglages : catégorie à ouvrir
            public string Boite;            // fenêtre de dialogue à montrer : « groupe:A », « reglage:<id> », « question »
            public int Attente = 1600;
            public bool MenuReduit;         // menu de gauche réduit à une barre d'icônes
            public double Defiler;          // descendre de tant de pixels dans la page avant la capture
            public string Section;          // page Nvidia : descendre jusqu'à cette section
            public bool Replie;             // page Nvidia avancé : toutes les sections repliées
            public string[] Faits;          // réglages comptés comme faits par Tweakium pendant cette capture (simulation)
            public string[] Defaits;        // Accueil : réglages montrés comme « défaits par Windows » (exemple, rien n'est lu)
            public double Hauteur;          // fenêtre moins haute (le menu de gauche défile)
            public double Largeur;          // fenêtre moins large (images de tout l'écran : plus petite que l'écran, la barre des tâches reste visible)
            public double Echelle;          // < 1 : tout est réduit, comme sur un écran plus large que celui de GitHub (pages en deux colonnes)
            public bool Ascenseur;          // ascenseur du menu montré comme sous la souris
            public bool ExempleIso;         // page Réinstallation : étape 3 avec un ISO IoT LTSC anglais d'exemple, rien n'est lu sur le disque
            public string Edition;          // page Réinstallation : édition cochée à l'étape 1 (« IOTLTSC »… ; sinon « W11 », celle d'office)
            public string Barres;           // barres de progression d'exemple (Progression.Exemples) : « Réinstallation », « Accueil », « Logiciels »
            public int Enchainer;           // Réinstallation / Après : cette étape « réussit », la page descend à la suivante (Enchainement.cs)
            public int Images;              // avec Enchainer : nombre d'images prises pendant le mouvement (fichier-00-<ms>.png…)
            public int Image;               // image en cours
            public System.Diagnostics.Stopwatch Debut;
            public bool Sauvegarde;         // vraie sauvegarde (Saved Games, LocalLow, liste des applis) puis le journal du bas, à la fin
            public bool Ecran;              // image de tout l'écran (notification de Windows, menu de l'icône près de l'horloge)
            public int Patience;            // page Nettoyage : secondes déjà attendues la fin de l'analyse
            public string Clic;             // réglage « Déjà fait » éteint d'un clic (remis comme Windows de base) : 3 images, voir le minuteur
        }

        public static void Lancer(FenetrePrincipale f)
        {
            if (string.IsNullOrEmpty(Dossier)) return;
            try { Directory.CreateDirectory(Dossier); }
            catch (Exception e) { Programme.Trace("Captures : dossier impossible à créer : " + e.Message); return; }
            var plan = new List<Etape>();
            foreach (var th in new[] { new[] { "Noir", "noir" }, new[] { "Blanc", "blanc" }, new[] { "Bleu nuit", "bleu-nuit" } })
            {
                plan.Add(new Etape { Theme = th[0], Page = "Accueil", Fichier = "accueil-" + th[1] });
                plan.Add(new Etape { Theme = th[0], Page = "Accueil", Fichier = "accueil-bas-" + th[1], Bas = true });   // profils et « Où en est ton PC ? »
                plan.Add(new Etape { Theme = th[0], Page = "Jeu et performances", Fichier = "jeu-" + th[1] });   // catégories fermées d'office
                plan.Add(new Etape { Theme = th[0], Page = "Jeu et performances", Fichier = "jeu-ouvert-" + th[1], Deplier = "Jeu" });
                plan.Add(new Etape { Theme = th[0], Page = "Jeu et performances", Fichier = "jeu-details-" + th[1], Deplier = "Jeu", Details = true });
                plan.Add(new Etape { Theme = th[0], Page = "Désinstaller", Fichier = "desinstaller-" + th[1], Attente = 2600 });
                plan.Add(new Etape { Theme = th[0], Page = "Logiciels", Fichier = "logiciels-" + th[1], Attente = 3000 });
                plan.Add(new Etape { Theme = th[0], Page = "Menu clic droit", Fichier = "menu-" + th[1], Attente = 2200 });
                plan.Add(new Etape { Theme = th[0], Page = "Réinstallation", Fichier = "reinstallation-" + th[1] });
                plan.Add(new Etape { Theme = th[0], Page = "Services", Fichier = "services-" + th[1] });
                plan.Add(new Etape { Theme = th[0], Page = "Confidentialité et réseau", Fichier = "confidentialite-" + th[1] });
                plan.Add(new Etape { Theme = th[0], Page = "Navigateurs", Fichier = "navigateurs-" + th[1] });
                plan.Add(new Etape { Theme = th[0], Page = "Navigateurs", Fichier = "navigateurs-chrome-" + th[1], Deplier = "Google Chrome" });
            }
            // Permissions des applis (l'ancienne rubrique « Divers ») et page Mesures.
            plan.Add(new Etape { Theme = "Noir", Page = "Confidentialité et réseau", Fichier = "permissions-noir", Recherche = "bloquer les applis du Store", Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Mesures", Fichier = "mesures-noir" });
            // Haut de l'Accueil avec des réglages faits et trois « défaits par Windows » (bandeau de Surveillance.cs).
            plan.Add(new Etape { Theme = "Noir", Page = "Accueil", Fichier = "accueil-haut-noir", Faits = new[] { "FinDeTache", "Hibernation", "WPBT", "AppsCompagnons", "EcranBleuDetaille", "ModeJeu", "GameDVR", "WA_MasquerAccueil", "WA_DefilementFin", "VieuxJeux", "NAV_Edge_Copilot", "W11D_TachesTelemetrie" }, Defaits = new[] { "GameDVR", "WA_MasquerAccueil", "W11D_TachesTelemetrie" }, Attente = 2400 });
            plan.Add(new Etape { Theme = "Blanc", Page = "Accueil", Fichier = "accueil-haut-blanc", Faits = new[] { "FinDeTache", "Hibernation", "WPBT", "AppsCompagnons", "EcranBleuDetaille", "ModeJeu", "GameDVR", "WA_MasquerAccueil", "WA_DefilementFin", "VieuxJeux", "NAV_Edge_Copilot", "W11D_TachesTelemetrie" }, Defaits = new[] { "GameDVR", "WA_MasquerAccueil", "W11D_TachesTelemetrie" }, Attente = 2400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Accueil", Fichier = "accueil-haut-propose-noir", Faits = new[] { "FinDeTache", "Hibernation", "WPBT", "AppsCompagnons", "EcranBleuDetaille", "ModeJeu", "GameDVR", "WA_MasquerAccueil", "WA_DefilementFin", "VieuxJeux", "NAV_Edge_Copilot", "W11D_TachesTelemetrie" }, Attente = 2400 });
            // Menu de gauche : l'infobulle d'une ligne avec un nombre (ici 7 services coupés), dessinée dans l'image.
            foreach (var th in new[] { new[] { "Noir", "noir" }, new[] { "Blanc", "blanc" } })
                plan.Add(new Etape { Theme = th[0], Page = "Services", Fichier = "bulle-menu-" + th[1], Boite = "bulle-menu:Services", Faits = new[] { "SVC_Fax", "SVC_MapsBroker", "SVC_RetailDemo", "SVC_ALG", "SVC_AJRouter", "SVC_WMPNetworkSvc", "SVC_PhoneSvc" }, Attente = 2000 });
            // Champ de recherche rempli (la petite croix qui l'efface).
            plan.Add(new Etape { Theme = "Noir", Page = "Désinstaller", Fichier = "recherche-croix-noir", Recherche = "nv", Attente = 2600 });
            plan.Add(new Etape { Theme = "Blanc", Page = "Navigateurs", Fichier = "recherche-croix-blanc", Recherche = "Copilot", Attente = 2000 });
            // Page Installer filtrée sur les outils de capture d'écran (ShareX, OBS, ScreenApp…).
            plan.Add(new Etape { Theme = "Noir", Page = "Logiciels", Fichier = "installer-capture-noir", Recherche = "capture", Attente = 2600 });
            plan.Add(new Etape { Theme = "Blanc", Page = "Logiciels", Fichier = "installer-capture-blanc", Recherche = "capture", Attente = 2600 });
            // Pages refaites au style des cartes de couleur : Diagnostic, Mesures, Pilotes, Installer et Menu clic droit, en haut et en bas.
            foreach (var th in new[] { new[] { "Noir", "noir" }, new[] { "Blanc", "blanc" }, new[] { "Bleu nuit", "bleu-nuit" } })
            {
                plan.Add(new Etape { Theme = th[0], Page = "Diagnostic", Fichier = "page-diagnostic-" + th[1], Attente = 5000 });
                plan.Add(new Etape { Theme = th[0], Page = "Mesures", Fichier = "page-mesures-" + th[1], Attente = 1600 });
                plan.Add(new Etape { Theme = th[0], Page = "Pilotes", Fichier = "page-pilotes-" + th[1], Attente = 3000 });
                plan.Add(new Etape { Theme = th[0], Page = "Logiciels", Fichier = "page-logiciels-" + th[1], Attente = 3000 });
                plan.Add(new Etape { Theme = th[0], Page = "Menu clic droit", Fichier = "page-menu-" + th[1], Attente = 2600 });
            }
            foreach (var pg in new[] { new[] { "Diagnostic", "diagnostic" }, new[] { "Mesures", "mesures" }, new[] { "Pilotes", "pilotes" }, new[] { "Logiciels", "logiciels" }, new[] { "Menu clic droit", "menu" } })
                plan.Add(new Etape { Theme = "Noir", Page = pg[0], Fichier = "page-" + pg[1] + "-bas-noir", Bas = true, Attente = 2600 });
            // Page Pilotes avec les listes d'exemple : pilotes de chipset Intel de 2016 proposés par Windows Update alors que ceux
            // installés (datés exprès du 18/07/1968) sont plus récents, et la liste des pilotes installés.
            foreach (var th in new[] { new[] { "Noir", "noir" }, new[] { "Blanc", "blanc" } })
            {
                plan.Add(new Etape { Theme = th[0], Page = "Pilotes", Fichier = "pilotes-wu-" + th[1], Boite = "pilotes:wu", Attente = 3000 });
                plan.Add(new Etape { Theme = th[0], Page = "Pilotes", Fichier = "pilotes-installes-" + th[1], Boite = "pilotes:inventaire", Attente = 3000 });
            }
            // Pages À propos et Crédits refaites en cartes de couleur (haut, milieu et bas).
            foreach (var th in new[] { new[] { "Noir", "noir" }, new[] { "Blanc", "blanc" }, new[] { "Bleu nuit", "bleu-nuit" } })
            {
                plan.Add(new Etape { Theme = th[0], Page = "À propos", Fichier = "apropos-" + th[1], Attente = 2600 });
                plan.Add(new Etape { Theme = th[0], Page = "Crédits", Fichier = "credits-" + th[1], Attente = 1600 });
            }
            plan.Add(new Etape { Theme = "Noir", Page = "À propos", Fichier = "apropos-milieu-noir", Defiler = 620, Attente = 1600 });
            plan.Add(new Etape { Theme = "Noir", Page = "À propos", Fichier = "apropos-bas-noir", Bas = true, Attente = 1600 });
            plan.Add(new Etape { Theme = "Noir", Page = "Crédits", Fichier = "credits-milieu-noir", Defiler = 900, Attente = 1600 });
            // Notifications de Windows : la carte de la page À propos, la question à la première fermeture (avec une tâche en
            // cours), puis le vrai menu de l'icône près de l'horloge, pris à l'écran.
            foreach (var th in new[] { new[] { "Noir", "noir" }, new[] { "Blanc", "blanc" }, new[] { "Bleu nuit", "bleu-nuit" } })
                plan.Add(new Etape { Theme = th[0], Page = "À propos", Fichier = "notifications-" + th[1], Section = "Notifications", Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Accueil", Fichier = "notifications-fermer-noir", Boite = "fermer", Attente = 1400 });
            plan.Add(new Etape { Theme = "Blanc", Page = "Accueil", Fichier = "notifications-fermer-blanc", Boite = "fermer", Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Réinstallation", Fichier = "notifications-fermer-tache-noir", Boite = "fermer-tache", Section = "1", Barres = "Réinstallation", Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Accueil", Fichier = "notifications-icone-cachee-noir", Boite = "icone-cachee", Attente = 1400 });
            plan.Add(new Etape { Theme = "Blanc", Page = "Accueil", Fichier = "notifications-icone-cachee-blanc", Boite = "icone-cachee", Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Accueil", Fichier = "notifications-icone-fleche-noir", Boite = "icone-fleche", Attente = 1400 });
            // (Les notifications elles-mêmes ne se voient pas sur les machines de GitHub : « Ne pas déranger » y est allumé.)
            plan.Add(new Etape { Theme = "Noir", Page = "À propos", Fichier = "notifications-ecran-menu-noir", Boite = "notification:menu", Ecran = true, Attente = 1400 });
            // Un nouveau pilote Nvidia (exemple) : le petit chiffre sur l'icône de Tweakium, dans la barre des tâches et près
            // de l'horloge, la ligne du menu de l'icône, et « Nouveau » à côté de Pilotes.
            // Fenêtre plus petite que l'écran : une fenêtre qui le couvre en entier cache la barre des tâches. Sans rien à
            // installer (pas de chiffre, comme jusqu'ici), puis avec un nouveau pilote.
            plan.Add(new Etape { Theme = "Noir", Page = "Pilotes", Fichier = "pastille-ecran-vide-noir", Boite = "pastille-vide", Ecran = true, Largeur = 820, Hauteur = 560, Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Pilotes", Fichier = "pastille-ecran-noir", Boite = "pastille", Ecran = true, Largeur = 820, Hauteur = 560, Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Crédits", Fichier = "credits-bas-noir", Bas = true, Attente = 1600 });
            // Premier lancement après une mise à jour : la fenêtre des nouveautés, dans les trois thèmes (avant : seulement le petit
            // message en bas, « nouveautes-avant »), et son bouton dans À propos.
            foreach (var th in new[] { new[] { "Noir", "noir" }, new[] { "Blanc", "blanc" }, new[] { "Bleu nuit", "bleu-nuit" } })
                plan.Add(new Etape { Theme = th[0], Page = "Accueil", Fichier = "nouveautes-" + th[1], Boite = "nouveautes", Attente = 1600 });
            plan.Add(new Etape { Theme = "Noir", Page = "Accueil", Fichier = "nouveautes-avant-noir", Boite = "nouveautes-avant", Attente = 1600 });
            // Menu clic droit comme sur un écran large (l'avant / après passe à droite) : en haut, au milieu puis en bas de la liste
            // (l'aperçu doit rester à l'écran pendant le défilement).
            plan.Add(new Etape { Theme = "Noir", Page = "Menu clic droit", Fichier = "page-menu-large-noir", Echelle = 0.7, Deplier = "Windows", Attente = 2600 });
            plan.Add(new Etape { Theme = "Noir", Page = "Menu clic droit", Fichier = "page-menu-large-milieu-noir", Echelle = 0.7, Deplier = "Windows", Defiler = 700, Attente = 2600 });
            plan.Add(new Etape { Theme = "Noir", Page = "Menu clic droit", Fichier = "page-menu-large-bas-noir", Echelle = 0.7, Deplier = "Windows", Bas = true, Attente = 2600 });
            // Rubrique Navigateurs : une ligne avec « Détails » ouvert (Edge est présent sur tous les Windows 11).
            plan.Add(new Etape { Theme = "Noir", Page = "Navigateurs", Fichier = "navigateurs-details-noir", Recherche = "NAV_Edge_Copilot", Details = true, Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Jeu et performances", Fichier = "plein-ecran-details-noir", Recherche = "ULT_FSE", Details = true, Attente = 2000 });   // « Pour qui » d'un réglage qui ne convient pas à tous les joueurs
            // Réglage qui peut casser l'Alt+Tab en jeu (règle « AltTab ») : rouge, avec son avertissement, et la fenêtre qui demande avant.
            plan.Add(new Etape { Theme = "Noir", Page = "Graphismes", Fichier = "alttab-mpo-details-noir", Recherche = "WU_MPOComplet", Details = true, Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Graphismes", Fichier = "alttab-mpo-boite-noir", Boite = "reglage:WU_MPOComplet", Attente = 1600 });
            plan.Add(new Etape { Theme = "Noir", Page = "Graphismes", Fichier = "alttab-carte-graphique-noir", Recherche = "MPO", Attente = 2000 });
            // « Détails » en cases avec icônes : un réglage sans risque qui demande un redémarrage, en noir et en blanc.
            plan.Add(new Etape { Theme = "Noir", Page = "Graphismes", Fichier = "details-cases-noir", Recherche = "VieuxJeux", Details = true, Attente = 2000 });
            plan.Add(new Etape { Theme = "Blanc", Page = "Graphismes", Fichier = "details-cases-blanc", Recherche = "VieuxJeux", Details = true, Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Navigateurs", Fichier = "navigateurs-flags-noir", Recherche = "(flag)", Attente = 2000 });
            // Fenêtre « Installer l'appli » bloquée : les lignes de chaque navigateur installé, puis celle de Chrome avec « Détails » ouvert.
            plan.Add(new Etape { Theme = "Noir", Page = "Navigateurs", Fichier = "navigateurs-applis-noir", Recherche = "InstallApplis", Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Navigateurs", Fichier = "navigateurs-applis-details-noir", Recherche = "NAV_Chrome_InstallApplis", Details = true, Attente = 2000 });
            // Services rangés en groupes, un groupe déplié, et les fenêtres de dialogue dans le style de Tweakium.
            plan.Add(new Etape { Theme = "Noir", Page = "Services", Fichier = "services-groupe-ouvert-noir", Deplier = "A", Attente = 2200 });
            plan.Add(new Etape { Theme = "Noir", Page = "Services", Fichier = "boite-groupe-noir", Boite = "groupe:A", Attente = 1800 });
            plan.Add(new Etape { Theme = "Noir", Page = "Services", Fichier = "boite-groupe-surs-noir", Boite = "groupe:S", Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Applis Windows", Fichier = "boite-prudence-noir", Boite = "reglage:WU_WPFTweaksRemoveOneDrive", Attente = 1600 });
            plan.Add(new Etape { Theme = "Blanc", Page = "Applis Windows", Fichier = "boite-prudence-blanc", Boite = "reglage:WU_WPFTweaksRemoveOneDrive", Attente = 1600 });
            plan.Add(new Etape { Theme = "Noir", Page = "Services", Fichier = "boite-service-noir", Boite = "reglage:SVC_Spooler", Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Accueil", Fichier = "boite-question-noir", Boite = "question", Attente = 1400 });
            // Page Nettoyage (une liste des règles de Winapp2 pour les applis de la machine), le panneau des fichiers d'une ligne,
            // le tri par nom, la question avant de cocher une ligne rouge, et la confirmation de la tuile « Nettoyer le PC »
            // (tailles d'exemple, rien n'est lu).
            foreach (var th in new[] { new[] { "Noir", "noir" }, new[] { "Blanc", "blanc" }, new[] { "Bleu nuit", "bleu-nuit" } })
                plan.Add(new Etape { Theme = th[0], Page = "Nettoyage", Fichier = "nettoyage-" + th[1], Attente = 2500 });
            plan.Add(new Etape { Theme = "Noir", Page = "Nettoyage", Fichier = "nettoyage-milieu-noir", Defiler = 700, Attente = 1600 });
            plan.Add(new Etape { Theme = "Noir", Page = "Nettoyage", Fichier = "nettoyage-bas-noir", Bas = true, Attente = 1600 });
            plan.Add(new Etape { Theme = "Noir", Page = "Nettoyage", Fichier = "nettoyage-panneau-noir", Boite = "nettoyage:panneau", Echelle = 0.7, Attente = 1600 });
            plan.Add(new Etape { Theme = "Blanc", Page = "Nettoyage", Fichier = "nettoyage-panneau-blanc", Boite = "nettoyage:panneau", Echelle = 0.7, Attente = 1600 });
            plan.Add(new Etape { Theme = "Noir", Page = "Nettoyage", Fichier = "nettoyage-tri-nom-noir", Boite = "nettoyage:tri-nom", Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Nettoyage", Fichier = "nettoyage-groupe-noir", Boite = "nettoyage:groupe", Echelle = 0.7, Attente = 1600 });
            plan.Add(new Etape { Theme = "Blanc", Page = "Nettoyage", Fichier = "nettoyage-groupe-blanc", Boite = "nettoyage:groupe", Echelle = 0.7, Attente = 1600 });
            plan.Add(new Etape { Theme = "Noir", Page = "Nettoyage", Fichier = "nettoyage-cocher-noir", Boite = "nettoyage:cocher", Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Accueil", Fichier = "nettoyage-confirmer-noir", Boite = "nettoyage:confirmer", Attente = 1400 });
            // La même avec Chrome et Discord ouverts : leurs fichiers seront laissés (avant / après de « nettoyage-confirmer-noir »).
            plan.Add(new Etape { Theme = "Noir", Page = "Accueil", Fichier = "nettoyage-ouvert-noir", Boite = "nettoyage:ouvert", Attente = 1400 });
            // Page Espace disque : le vrai disque de la machine, un dossier choisi, l'arbre déplié, un bloc de la carte choisi, un dossier
            // ouvert, les plus gros fichiers, les extensions, un type de la légende, une petite fenêtre, et la question avant la
            // Corbeille (rien n'est supprimé).
            foreach (var th in new[] { new[] { "Noir", "noir" }, new[] { "Blanc", "blanc" }, new[] { "Bleu nuit", "bleu-nuit" } })
                plan.Add(new Etape { Theme = th[0], Page = "Espace disque", Fichier = "espace-disque-" + th[1], Boite = "espace:choisi", Echelle = 0.7, Attente = 1600 });
            foreach (string quoi in new[] { "arbre", "bloc", "extensions", "extension" })
                plan.Add(new Etape { Theme = "Noir", Page = "Espace disque", Fichier = "espace-disque-" + quoi + "-noir", Boite = "espace:" + quoi, Echelle = 0.7, Attente = 1400 });
            plan.Add(new Etape { Theme = "Blanc", Page = "Espace disque", Fichier = "espace-disque-extensions-blanc", Boite = "espace:extensions", Echelle = 0.7, Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Espace disque", Fichier = "espace-disque-petit-arbre-noir", Boite = "espace:arbre", Largeur = 1100, Hauteur = 760, Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Espace disque", Fichier = "espace-disque-petit-extensions-noir", Boite = "espace:extensions", Largeur = 1100, Hauteur = 760, Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Espace disque", Fichier = "espace-disque-dossier-noir", Boite = "espace:dossier", Echelle = 0.7, Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Espace disque", Fichier = "espace-disque-fichiers-noir", Boite = "espace:fichiers", Echelle = 0.7, Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Espace disque", Fichier = "espace-disque-type-noir", Boite = "espace:type", Echelle = 0.7, Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Espace disque", Fichier = "espace-disque-petit-noir", Boite = "espace:choisi", Largeur = 1100, Hauteur = 760, Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Espace disque", Fichier = "espace-disque-confirmer-noir", Boite = "espace:confirmer", Attente = 1400 });
            // « Mettre à jour mes logiciels » : la liste à cocher (exemple, rien n'est lu ni lancé), dans les trois thèmes, et la
            // question que la tuile posait avant (« maj-logiciels-avant »), pour l'avant / après.
            foreach (var th in new[] { new[] { "Noir", "noir" }, new[] { "Blanc", "blanc" }, new[] { "Bleu nuit", "bleu-nuit" } })
                plan.Add(new Etape { Theme = th[0], Page = "Accueil", Fichier = "maj-logiciels-" + th[1], Boite = "maj-logiciels", Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Accueil", Fichier = "maj-logiciels-avant-noir", Boite = "maj-logiciels-avant", Attente = 1400 });
            plan.Add(new Etape { Theme = "Blanc", Page = "Accueil", Fichier = "nettoyage-confirmer-blanc", Boite = "nettoyage:confirmer", Attente = 1400 });
            // Réinstallation : le profil emporté (« Changer »), l'étape 1 (source Microsoft repliée), l'étape 3 « Créer ton ISO »
            // (langue ajoutée dans l'ISO, sauvegarde à remettre, ce qui part avec Windows) et l'étape 4 « Créer la clé USB ».
            plan.Add(new Etape { Theme = "Noir", Page = "Réinstallation", Fichier = "boite-profil-emporte-noir", Boite = "profil-emporte", Attente = 1400 });
            plan.Add(new Etape { Theme = "Blanc", Page = "Réinstallation", Fichier = "boite-profil-emporte-blanc", Boite = "profil-emporte", Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Réinstallation", Fichier = "reinstallation-bas-noir", Bas = true, Attente = 1600 });
            plan.Add(new Etape { Theme = "Noir", Page = "Réinstallation", Fichier = "reinstallation-etape1-noir", Section = "1", Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Réinstallation", Fichier = "reinstallation-etape1-iot-noir", Section = "1", Edition = "IOTLTSC", ExempleIso = true, Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Réinstallation", Fichier = "reinstallation-etape3-noir", Section = "3", Attente = 4000 });
            plan.Add(new Etape { Theme = "Blanc", Page = "Réinstallation", Fichier = "reinstallation-etape3-blanc", Section = "3", Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Réinstallation", Fichier = "reinstallation-etape3-iso-noir", Section = "3", ExempleIso = true, Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Réinstallation", Fichier = "reinstallation-etape4-noir", Section = "4", Attente = 1400 });
            // Étape 5 « Démarrer sur la clé » et la fenêtre quand le PC ne voit pas encore la clé (BIOS/UEFI ou menu de démarrage).
            plan.Add(new Etape { Theme = "Noir", Page = "Réinstallation", Fichier = "reinstallation-etape5-noir", Section = "5", Attente = 1800 });
            plan.Add(new Etape { Theme = "Blanc", Page = "Réinstallation", Fichier = "reinstallation-etape5-blanc", Section = "5", Attente = 1800 });
            plan.Add(new Etape { Theme = "Noir", Page = "Réinstallation", Fichier = "boite-demarrer-cle-noir", Section = "5", Boite = "demarrer-cle", Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Réinstallation", Fichier = "boite-editions-noir", Boite = "editions", Attente = 1400 });
            // Les étapes s'enchaînent : la sauvegarde (étape 2) réussit, la page descend jusqu'à l'étape 3, qui s'allume. Images
            // prises pendant le mouvement (ralenti, le nom de chaque image donne son moment réel en ms) pour en faire une animation.
            plan.Add(new Etape { Theme = "Noir", Page = "Réinstallation", Fichier = "enchainement-etape3-noir", Section = "2", Enchainer = 2, Images = 30, Attente = 1600 });
            plan.Add(new Etape { Theme = "Blanc", Page = "Réinstallation", Fichier = "enchainement-etape4-blanc", Section = "3", Enchainer = 3, Images = 30, Attente = 1600 });
            plan.Add(new Etape { Theme = "Noir", Page = "Après réinstallation", Fichier = "enchainement-apres-noir", Enchainer = 1, Images = 30, Attente = 1600 });
            // Ultimate : réglages repris en interrupteurs (plus de « Scripts à lancer »), page Outils (BIOS, pour un jeu précis).
            // Détails avec dessin : « Sans ce réglage » à gauche, « Avec ce réglage » à droite.
            plan.Add(new Etape { Theme = "Noir", Page = "Interface", Fichier = "apercu-cote-noir", Recherche = "WA_DefilementFin", Details = true, Attente = 2000 });
            plan.Add(new Etape { Theme = "Blanc", Page = "Interface", Fichier = "apercu-cote-blanc", Recherche = "WA_DefilementFin", Details = true, Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Graphismes", Fichier = "ultimate-graphismes-noir", Recherche = "ULT_", Attente = 1800 });
            plan.Add(new Etape { Theme = "Noir", Page = "Jeu et performances", Fichier = "ultimate-jeu-noir", Recherche = "ULT_", Attente = 1600 });
            plan.Add(new Etape { Theme = "Noir", Page = "Sécurité", Fichier = "ultimate-securite-noir", Recherche = "ULT_", Attente = 1600 });
            // Réglages qui affaiblissent une protection de Windows : la ligne le dit en couleur, la fenêtre de confirmation le répète.
            plan.Add(new Etape { Theme = "Noir", Page = "Sécurité", Fichier = "protection-defender-noir", Recherche = "Defender", Attente = 1600 });
            plan.Add(new Etape { Theme = "Noir", Page = "Sécurité", Fichier = "boite-protection-noir", Boite = "reglage:WA_DefenderOff", Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Graphismes", Fichier = "graphismes-bas-noir", Bas = true, Attente = 1600 });
            plan.Add(new Etape { Theme = "Noir", Page = "Outils", Fichier = "outils-noir", Attente = 1800 });
            plan.Add(new Etape { Theme = "Noir", Page = "Outils", Fichier = "outils-bios-noir", Recherche = "BIOS", Attente = 1600 });
            plan.Add(new Etape { Theme = "Noir", Page = "Outils", Fichier = "outils-jeu-noir", Recherche = "programme", Attente = 1600 });
            // Réglages repris de Win11Debloat : IA et confidentialité, interface, lots d'applis et fenêtre de confirmation au pluriel.
            plan.Add(new Etape { Theme = "Noir", Page = "Confidentialité et réseau", Fichier = "w11d-confidentialite-noir", Recherche = "W11D_", Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Confidentialité et réseau", Fichier = "w11d-details-noir", Recherche = "W11D_TachesTelemetrie", Details = true, Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Interface", Fichier = "w11d-interface-noir", Recherche = "W11D_", Attente = 2000 });
            // Page Explorateur Windows : catégories fermées, puis la colonne de gauche et le clic droit ouverts, et la recherche « Ce PC ».
            plan.Add(new Etape { Theme = "Noir", Page = "Explorateur Windows", Fichier = "explorateur-noir", Attente = 2000 });
            plan.Add(new Etape { Theme = "Blanc", Page = "Explorateur Windows", Fichier = "explorateur-blanc", Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Explorateur Windows", Fichier = "explorateur-gauche-noir", Deplier = "Colonne de gauche", Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Explorateur Windows", Fichier = "explorateur-affichage-noir", Deplier = "Affichage des fichiers", Attente = 2000 });
            // Page Interface : la catégorie « Effets visuels » (les cases de Windows, une par interrupteur) sous « Fenêtres et notifications ».
            plan.Add(new Etape { Theme = "Noir", Page = "Interface", Fichier = "effets-interface-noir", Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Interface", Fichier = "effets-apparence-noir", Deplier = "Apparence", Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Interface", Fichier = "effets-ouvert-noir", Deplier = "Effets visuels", Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Interface", Fichier = "effets-ouvert-bas-noir", Deplier = "Effets visuels", Defiler = 560, Attente = 2000 });
            plan.Add(new Etape { Theme = "Blanc", Page = "Interface", Fichier = "effets-ouvert-blanc", Deplier = "Effets visuels", Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Interface", Fichier = "effets-faits-noir", Deplier = "Effets visuels", Faits = new[] { "EV_Peek", "EV_OmbrePointeur", "EV_AnimFenetres", "EV_AnimBarre" }, Attente = 3000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Interface", Fichier = "effets-details-noir", Recherche = "EV_OmbreFenetres", Details = true, Attente = 2000 });
            // Flèche des raccourcis : « Détails » ouvert (icône transparente, plus de carrés noirs).
            plan.Add(new Etape { Theme = "Noir", Page = "Explorateur Windows", Fichier = "fleche-raccourci-details-noir", Recherche = "WA_FlecheRaccourci", Details = true, Attente = 2000 });
            // Réglages déjà faits hors de Tweakium (Windows, un autre outil) : « Déjà actif » dès le premier lancement.
            plan.Add(new Etape { Theme = "Noir", Page = "Jeu et performances", Fichier = "jeu-souris-noir", Deplier = "Souris et clavier", Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Explorateur Windows", Fichier = "explorateur-clic-droit-noir", Deplier = "Menu clic droit", Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Explorateur Windows", Fichier = "explorateur-ce-pc-noir", Recherche = "Ce PC", Attente = 2000 });
            // « Accueil » masqué : les réglages qui ne touchent qu'« Accueil » sont grisés, avec une note.
            plan.Add(new Etape { Theme = "Noir", Page = "Explorateur Windows", Fichier = "explorateur-inutile-noir", Deplier = "Accueil et fichiers récents", Faits = new[] { "WA_MasquerAccueil" }, Attente = 4000 });
            // Idées reprises de Windows-11-Fix-Tweaks : AutoRun coupé par la stratégie (catégorie « Copier, ouvrir, supprimer »),
            // « Tous les paramètres (Mode Dieu) » dans les raccourcis Windows de la page Outils.
            plan.Add(new Etape { Theme = "Noir", Page = "Explorateur Windows", Fichier = "explorateur-copier-noir", Deplier = "Copier, ouvrir, supprimer", Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Outils", Fichier = "outils-raccourcis-noir", Recherche = "paramètres", Attente = 1600 });
            // Les deux réglages d'exécution automatique, celui de la stratégie compté comme fait : l'autre est grisé (« Peu utile »).
            plan.Add(new Etape { Theme = "Noir", Page = "Explorateur Windows", Fichier = "explorateur-autorun-noir", Recherche = "exécution automatique", Faits = new[] { "EXP_AutoRunTousLecteurs" }, Attente = 2000 });
            // Diagnostic, section « Ce qui freine ton PC » (avec windows=timers-changed : minuteries du démarrage changées).
            plan.Add(new Etape { Theme = "Noir", Page = "Diagnostic", Fichier = "diagnostic-conseils-noir", Defiler = 520, Attente = 5000 });
            // Veille des sources (19/12/2026) : catégories qui gagnent des lignes (Bloatynosy, Winaero 1.66), textes changés
            // (« Détails » ouvert) et page Installer (DuckDuckGo, Krita, WinDirStat). Même nom avant et après.
            plan.Add(new Etape { Theme = "Noir", Page = "Confidentialité et réseau", Fichier = "veille-telemetrie-noir", Deplier = "Télémétrie et diagnostic", Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Interface", Fichier = "veille-verrouillage-noir", Deplier = "Connexion et verrouillage", Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Interface", Fichier = "veille-demarrer-noir", Recherche = "épingl", Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Applis Windows", Fichier = "veille-store-noir", Deplier = "Store et applis", Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Navigateurs", Fichier = "veille-edge-noir", Recherche = "NAV_Edge_", Bas = true, Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Navigateurs", Fichier = "veille-chrome-ia-noir", Recherche = "NAV_Chrome_IA", Details = true, Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Navigateurs", Fichier = "veille-edge-copilot-noir", Recherche = "NAV_Edge_Copilot", Details = true, Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Confidentialité et réseau", Fichier = "veille-copilot-noir", Recherche = "W11D_Copilot", Details = true, Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Confidentialité et réseau", Fichier = "veille-recherche-store-noir", Recherche = "WU_WPFTweaksDisableStoreSearch", Details = true, Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Explorateur Windows", Fichier = "veille-dossiers-noir", Recherche = "DossiersAuto", Details = true, Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Logiciels", Fichier = "veille-installer-disques-noir", Recherche = "place sur tes disques", Attente = 2600 });
            plan.Add(new Etape { Theme = "Noir", Page = "Logiciels", Fichier = "veille-installer-navigateurs-noir", Recherche = "Navigateur", Attente = 2600 });
            plan.Add(new Etape { Theme = "Noir", Page = "Logiciels", Fichier = "veille-installer-dessin-noir", Recherche = "dessin", Attente = 2600 });
            // Veille des sources (26/12/2026) : l'envoi des fichiers suspects de Defender en ligne à part (orange, avec sa fenêtre de
            // confirmation), textes de la télémétrie, de « Désinstaller OneDrive » et des applis sponsorisées (« Détails » ouvert).
            // Même nom avant et après ; la ligne Defender et sa fenêtre n'existent qu'après.
            plan.Add(new Etape { Theme = "Noir", Page = "Sécurité", Fichier = "veille2-defender-noir", Recherche = "Defender", Bas = true, Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Sécurité", Fichier = "veille2-defender-details-noir", Recherche = "W11D_EnvoiEchantillons", Details = true, Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Sécurité", Fichier = "veille2-defender-boite-noir", Boite = "reglage:W11D_EnvoiEchantillons", Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Confidentialité et réseau", Fichier = "veille2-telemetrie-noir", Recherche = "Telemetrie", Details = true, Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Applis Windows", Fichier = "veille2-onedrive-noir", Recherche = "WU_WPFTweaksRemoveOneDrive", Details = true, Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Applis Windows", Fichier = "veille2-sponsorisees-noir", Recherche = "W11D_AppxSponsorisees", Details = true, Attente = 2000 });
            // Veille des sources (02/01/2027) : touches rémanentes (seul le raccourci coupé), Copilot de bureau, interrupteur
            // « Microsoft Store » de la recherche, 3 lignes d'Edge, recherche sans le cloud, Copilot dans Office (« Détails »
            // ouvert), puis les règles de nettoyage de ChatGPT et Codex (test.yml windows=ai-tools crée leurs dossiers).
            // Même nom avant et après ; les deux lignes neuves et les règles n'existent qu'après.
            plan.Add(new Etape { Theme = "Noir", Page = "Jeu et performances", Fichier = "veille3-touches-noir", Recherche = "TouchesRemanentes", Details = true, Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Applis Windows", Fichier = "veille3-copilot-noir", Recherche = "WU_WPFAppxMicrosoft_Copilot", Details = true, Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Confidentialité et réseau", Fichier = "veille3-recherche-store-noir", Recherche = "WU_WPFTweaksDisableStoreSearch", Details = true, Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Navigateurs", Fichier = "veille3-edge-promos-noir", Recherche = "NAV_Edge_Promos", Details = true, Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Navigateurs", Fichier = "veille3-edge-copilot-noir", Recherche = "NAV_Edge_Copilot", Details = true, Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Navigateurs", Fichier = "veille3-edge-modele-noir", Recherche = "NAV_Edge_ModeleIA", Details = true, Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Confidentialité et réseau", Fichier = "veille3-recherche-cloud-noir", Recherche = "W11D_RechercheCloud", Details = true, Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Confidentialité et réseau", Fichier = "veille3-copilot-office-noir", Recherche = "W11D_CopilotOffice", Details = true, Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Nettoyage", Fichier = "veille3-nettoyage-chatgpt-noir", Recherche = "chatgpt", Boite = "nettoyage:regle:AITools:ChatGPT Desktop Cache", Echelle = 0.7, Attente = 2500 });
            plan.Add(new Etape { Theme = "Noir", Page = "Nettoyage", Fichier = "veille3-nettoyage-codex-noir", Recherche = "codex", Attente = 2500 });
            // Appli déjà supprimée : l'interrupteur éteint la réinstalle (« Détails » ouvert).
            plan.Add(new Etape { Theme = "Noir", Page = "Applis Windows", Fichier = "appli-reinstaller-noir", Recherche = "WU_WPFAppxMicrosoft_BingWeather", Details = true, Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Applis Windows", Fichier = "w11d-applis-noir", Recherche = "W11D_Appx", Attente = 2000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Applis Windows", Fichier = "w11d-boite-lot-noir", Boite = "reglage:W11D_AppxSponsorisees", Attente = 1600 });
            // Avant/après des textes : même réglage, « Détails » ouvert, textes d'origine puis textes simples.
            foreach (var ex in new[] { new[] { "WU_WPFFeaturenfs", "Confidentialité et réseau", "nfs" }, new[] { "MPO", "Graphismes", "mpo" },
                                       new[] { "WU_WPFAppxMicrosoft_XboxIdentityProvider", "Applis Windows", "xbox" }, new[] { "SVC_Spooler", "Services", "service" },
                                       new[] { "CompressionMemoire", "Jeu et performances", "memoire" } })
            {
                plan.Add(new Etape { Theme = "Noir", Page = ex[1], Fichier = "texte-" + ex[2] + "-avant", Recherche = ex[0], Details = true, Anciens = true, Attente = 2000 });
                plan.Add(new Etape { Theme = "Noir", Page = ex[1], Fichier = "texte-" + ex[2] + "-apres", Recherche = ex[0], Details = true, Attente = 1400 });
            }
            // Programmes au démarrage (noms courts) et Après réinstallation (étapes dans l'ordre).
            plan.Add(new Etape { Theme = "Noir", Page = "Démarrage", Fichier = "demarrage-noir", Attente = 3000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Démarrage", Fichier = "demarrage-bas-noir", Bas = true, Attente = 1600 });
            // Fenêtre « Ajouter un programme au démarrage » (choisir un .exe ou un raccourci, options, fenêtre réduite).
            plan.Add(new Etape { Theme = "Noir", Page = "Démarrage", Fichier = "demarrage-ajouter-noir", Boite = "demarrage-ajouter", Attente = 1600 });
            plan.Add(new Etape { Theme = "Blanc", Page = "Démarrage", Fichier = "demarrage-ajouter-blanc", Boite = "demarrage-ajouter", Attente = 1600 });
            plan.Add(new Etape { Theme = "Noir", Page = "Après réinstallation", Fichier = "apres-noir", Attente = 1800 });
            plan.Add(new Etape { Theme = "Noir", Page = "Après réinstallation", Fichier = "apres-bas-noir", Bas = true, Attente = 1400 });
            // Menu de gauche réduit à une barre d'icônes (Services : catégorie « Système » ouverte, puis Jeu en Blanc).
            plan.Add(new Etape { Theme = "Noir", Page = "Services", Fichier = "menu-reduit-noir", MenuReduit = true });
            plan.Add(new Etape { Theme = "Blanc", Page = "Jeu et performances", Fichier = "menu-reduit-blanc", MenuReduit = true });
            // Fenêtre basse : le menu défile. Ascenseur fin dans la marge (caché tant que la souris n'est pas sur le menu).
            plan.Add(new Etape { Theme = "Noir", Page = "Services", Fichier = "menu-ascenseur-reduit-noir", MenuReduit = true, Hauteur = 620, Ascenseur = true });
            plan.Add(new Etape { Theme = "Noir", Page = "Services", Fichier = "menu-ascenseur-repos-noir", MenuReduit = true, Hauteur = 620 });
            plan.Add(new Etape { Theme = "Blanc", Page = "Services", Fichier = "menu-ascenseur-ouvert-blanc", Hauteur = 620, Ascenseur = true });
            plan.Add(new Etape { Theme = "Bleu nuit", Page = "Services", Fichier = "menu-ascenseur-reduit-nuit", MenuReduit = true, Hauteur = 620, Ascenseur = true });
            plan.Add(new Etape { Theme = "Noir", Page = "Accueil", Fichier = "boite-usage-noir", Boite = "usage", Attente = 1400 });
            // Fenêtre de désinstallation (exemple, rien n'est lancé) : désinstalleur suivi jusqu'à sa vraie fin, logiciel encore
            // dans la liste (fini dans un autre programme), puis restes trouvés tout seuls.
            plan.Add(new Etape { Theme = "Noir", Page = "Désinstaller", Fichier = "desinstaller-suivi-noir", Boite = "desinstaller:suivi", Attente = 1400 });
            plan.Add(new Etape { Theme = "Blanc", Page = "Désinstaller", Fichier = "desinstaller-suivi-blanc", Boite = "desinstaller:suivi", Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Désinstaller", Fichier = "desinstaller-encore-noir", Boite = "desinstaller:encore", Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Désinstaller", Fichier = "desinstaller-restes-noir", Boite = "desinstaller:restes", Attente = 1400 });
            // Bandeau « Une nouvelle version est disponible » (exemple avec la version suivante), pendant le téléchargement, puis installée.
            foreach (var th in new[] { new[] { "Noir", "noir" }, new[] { "Blanc", "blanc" }, new[] { "Bleu nuit", "bleu-nuit" } })
                plan.Add(new Etape { Theme = th[0], Page = "Accueil", Fichier = "nouvelle-version-" + th[1], Boite = "nouvelle-version", Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Accueil", Fichier = "nouvelle-version-telechargement-noir", Boite = "nouvelle-version:telechargement", Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Accueil", Fichier = "nouvelle-version-prete-noir", Boite = "nouvelle-version:prete", Attente = 1400 });
            // Barres de progression (exemples figés : rien n'est téléchargé ni copié) : pages, menu de gauche, tuiles de l'Accueil.
            plan.Add(new Etape { Theme = "Noir", Page = "Réinstallation", Fichier = "progression-etape1-noir", Section = "1", Barres = "Réinstallation", Attente = 1400 });
            plan.Add(new Etape { Theme = "Blanc", Page = "Réinstallation", Fichier = "progression-etape1-blanc", Section = "1", Barres = "Réinstallation", Attente = 1400 });
            plan.Add(new Etape { Theme = "Bleu nuit", Page = "Réinstallation", Fichier = "progression-etape1-bleu-nuit", Section = "1", Barres = "Réinstallation", Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Réinstallation", Fichier = "progression-etape2-noir", Section = "2", Barres = "Réinstallation", Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Réinstallation", Fichier = "progression-etape3-noir", Section = "3", Barres = "Réinstallation", Echelle = 0.7, Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Accueil", Fichier = "progression-accueil-noir", Barres = "Accueil", Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Accueil", Fichier = "progression-menu-reduit-noir", Barres = "Accueil", MenuReduit = true, Attente = 1400 });
            plan.Add(new Etape { Theme = "Noir", Page = "Logiciels", Fichier = "progression-logiciels-noir", Barres = "Logiciels", Attente = 1600 });
            // Page Carte réseau : rien n'est changé, c'est seulement lu (composants lus en arrière-plan).
            plan.Add(new Etape { Theme = "Noir", Page = "Carte réseau", Fichier = "reseau-noir", Attente = 3500 });
            plan.Add(new Etape { Theme = "Noir", Page = "Carte réseau", Fichier = "reseau-latence-noir", Section = "Latence en jeu", Attente = 1500 });
            plan.Add(new Etape { Theme = "Noir", Page = "Carte réseau", Fichier = "reseau-details-noir", Details = true, Attente = 1500 });
            plan.Add(new Etape { Theme = "Noir", Page = "Carte réseau", Fichier = "reseau-bas-noir", Bas = true, Attente = 1500 });
            plan.Add(new Etape { Theme = "Blanc", Page = "Carte réseau", Fichier = "reseau-blanc", Attente = 1500 });
            plan.Add(new Etape { Theme = "Bleu nuit", Page = "Carte réseau", Fichier = "reseau-bleu-nuit", Attente = 1500 });
            // Pages Nvidia (panneau de configuration et Profile Inspector) : rien n'est changé, c'est seulement lu.
            plan.Add(new Etape { Theme = "Noir", Page = "Nvidia", Fichier = "nvidia-noir", Attente = 6000 });
            plan.Add(new Etape { Theme = "Noir", Page = "Nvidia", Fichier = "nvidia-couleurs-noir", Defiler = 420, Attente = 1500 });
            plan.Add(new Etape { Theme = "Noir", Page = "Nvidia", Fichier = "nvidia-3d-noir", Section = "Paramètres 3D", Attente = 1500 });
            plan.Add(new Etape { Theme = "Noir", Page = "Nvidia", Fichier = "nvidia-sync-noir", Section = "Synchronisation et G-SYNC", Attente = 1500 });
            plan.Add(new Etape { Theme = "Noir", Page = "Nvidia", Fichier = "nvidia-video-noir", Section = "Vidéo", Attente = 1500 });
            plan.Add(new Etape { Theme = "Noir", Page = "Nvidia", Fichier = "nvidia-bas-noir", Bas = true, Attente = 1500 });
            plan.Add(new Etape { Theme = "Noir", Page = "Nvidia", Fichier = "nvidia-jeu-noir", Boite = "profil-nvidia", Attente = 6000 });
            plan.Add(new Etape { Theme = "Blanc", Page = "Nvidia", Fichier = "nvidia-blanc", Attente = 1500 });
            plan.Add(new Etape { Theme = "Noir", Page = "Nvidia avancé", Fichier = "nvidia-avance-noir", Attente = 4500 });
            plan.Add(new Etape { Theme = "Noir", Page = "Nvidia avancé", Fichier = "nvidia-avance-dlss-noir", Recherche = "dlss", Attente = 1800 });
            plan.Add(new Etape { Theme = "Noir", Page = "Nvidia avancé", Fichier = "nvidia-avance-replie-noir", Replie = true, Attente = 1500 });
            plan.Add(new Etape { Theme = "Noir", Page = "Jeu et performances", Fichier = "sections-repliees-noir", Replie = true, Attente = 1500 });
            // Fin d'une vraie sauvegarde (étape 2 de Réinstallation), journal ouvert : elle copie des dossiers, donc seulement sur
            // une machine de test de GitHub, et seulement quand on la demande par son nom (-Seulement sauvegarde-journal).
            if (!string.IsNullOrEmpty(Seulement) && Seulement.IndexOf("sauvegarde-journal", StringComparison.OrdinalIgnoreCase) >= 0
                && string.Equals(Environment.GetEnvironmentVariable("GITHUB_ACTIONS"), "true", StringComparison.OrdinalIgnoreCase))
                plan.Add(new Etape { Theme = "Noir", Page = "Réinstallation", Fichier = "sauvegarde-journal-noir", Section = "2", Sauvegarde = true, Attente = 1500 });
            // Clic sur un interrupteur « Déjà fait » (remis comme Windows de base) : l'interrupteur doit suivre le clic. Il écrit dans
            // le registre quand Tweakium n'est pas en simulation : seulement sur une machine de test de GitHub, et seulement quand on
            // le demande par son nom (-Seulement interrupteur ; « windows: transparency-off » met d'abord la transparence à 0).
            if (!string.IsNullOrEmpty(Seulement) && Seulement.IndexOf("interrupteur", StringComparison.OrdinalIgnoreCase) >= 0
                && string.Equals(Environment.GetEnvironmentVariable("GITHUB_ACTIONS"), "true", StringComparison.OrdinalIgnoreCase))
                plan.Add(new Etape { Theme = "Noir", Page = "Interface", Fichier = "interrupteur-clic-noir", Recherche = "CAP_TIW_Transparence", Clic = "CAP_TIW_Transparence", Attente = 2500 });
            if (!string.IsNullOrEmpty(Seulement))
            {
                var debuts = Seulement.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToArray();   // plusieurs débuts possibles : -Seulement jeu-noir,services
                plan = plan.Where(e => debuts.Any(d => e.Fichier.StartsWith(d, StringComparison.OrdinalIgnoreCase))).ToList();
            }
            string themeAvant = Apparence.Choisi;
            bool menuAvant = f.MenuReduit;
            var replisAvant = Repli.Copie();   // captures avec chaque page dans son état d'office, puis l'état d'avant
            Repli.ParDefaut();
            string pageAvant = f.Courante != null ? f.Courante.Cle : "Accueil";
            var w = f.Fenetre;
            var etatAvant = w.WindowState;
            double gauche = w.Left, haut = w.Top, largeur = w.Width, hauteur = w.Height;
            w.WindowState = WindowState.Normal;
            w.Left = 20; w.Top = 10; w.Width = 1720; w.Height = 1000;
            var racineFenetre = w.Content as FrameworkElement;
            var transfoAvant = racineFenetre != null ? racineFenetre.LayoutTransform : null;
            Programme.Trace("Captures : " + plan.Count + " image(s) vers " + Dossier);

            int i = -1;
            bool sauvegardeFinie = false;
            DateTime debutSauvegarde = DateTime.MinValue, finSauvegarde = DateTime.MinValue;
            Silencieux.Fini += delegate (string titre, int code) { if (titre == PageReinstallation.TitreSauvegarde) { sauvegardeFinie = true; finSauvegarde = DateTime.Now; } };
            var minuteur = new DispatcherTimer(DispatcherPriority.ApplicationIdle);
            Action suivante = null;
            suivante = delegate
            {
                i++;
                if (i >= plan.Count)
                {
                    minuteur.Stop();
                    TextesSimples.Anciens = false;
                    FermerBulle();
                    foreach (var pg in new[] { "Confidentialité et réseau", "Graphismes", "Applis Windows", "Services", "Jeu et performances", "Nvidia avancé", "Désinstaller", "Navigateurs" })
                    {
                        var pv = f.PageDe(pg);
                        if (pv != null && pv.Recherche != null && pv.Recherche.Text.Length > 0) pv.Recherche.Text = "";
                    }
                    Repli.Remettre(replisAvant);
                    f.ChoisirTheme(themeAvant);
                    if (f.MenuReduit != menuAvant) f.ReduireMenu(menuAvant);
                    f.Montrer(pageAvant);
                    if (racineFenetre != null) racineFenetre.LayoutTransform = transfoAvant ?? Transform.Identity;
                    w.Left = gauche; w.Top = haut; w.Width = largeur; w.Height = hauteur;
                    w.WindowState = etatAvant;
                    try { File.WriteAllText(Path.Combine(Dossier, "fini.txt"), DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss")); } catch { }
                    Programme.Trace("Captures : terminé");
                    U.Plus_tard(delegate { w.Close(); });
                    return;
                }
                var e = plan[i];
                Toast.Cacher();
                FermerBulle();
                // Réglages « faits » pour cette capture seulement : ceux de la capture d'avant sont retirés.
                // Le moteur les fait aussi (simulation) : sinon, quand il relit son état, l'interface les oublierait.
                bool avait = faitsCapture.Count > 0;
                if (avait) Moteur.Appeler("Undo-MoteurIds", Moteur.P("Ids", faitsCapture.ToArray()), null, true);
                foreach (string id in faitsCapture) Etat.Ids.Remove(id);
                faitsCapture.Clear();
                if (Programme.Simulation) foreach (string id in e.Faits ?? new string[0]) if (Etat.Ids.Add(id)) faitsCapture.Add(id);
                if (faitsCapture.Count > 0) Moteur.Appeler("Invoke-MoteurDirect", Moteur.P("Ids", faitsCapture.ToArray()), null, true);
                if (avait || faitsCapture.Count > 0) { f.ToutActualiser(); f.MajNombres(); }
                BandeauMaj.FinExemple();
                Notifications.FinExemple();
                VeilleNvidia.Exemple(false);
                Surveillance.Exemple(e.Defaits);
                if (e.Barres != null) Progression.Exemples(e.Barres); else Progression.FinExemples();
                TextesSimples.Anciens = e.Anciens;
                f.ChoisirTheme(e.Theme);
                if (f.MenuReduit != e.MenuReduit) f.ReduireMenu(e.MenuReduit);
                if (w.Height != (e.Hauteur > 0 ? e.Hauteur : 1000)) w.Height = e.Hauteur > 0 ? e.Hauteur : 1000;
                if (w.Width != (e.Largeur > 0 ? e.Largeur : 1720)) w.Width = e.Largeur > 0 ? e.Largeur : 1720;
                if (racineFenetre != null) racineFenetre.LayoutTransform = e.Echelle > 0 ? new ScaleTransform(e.Echelle, e.Echelle) : (transfoAvant ?? Transform.Identity);
                f.MontrerAscenseurMenu(e.Ascenseur);
                f.Montrer(e.Page);
                var p = f.PageDe(e.Page);
                var pntc = p as PageNettoyage;
                if (pntc != null) pntc.PourCapture(null);   // panneau fermé, tri par taille
                var pedc = p as PageEspaceDisque;
                if (pedc != null) pedc.PourCapture(null);   // tout le disque, rien de choisi
                var pmc = p as PageMenu;
                if (pmc != null && e.Deplier != null) pmc.Deplier(e.Deplier);
                if (p != null && p.Recherche != null)
                {
                    string q = e.Recherche ?? "";
                    if (p.Recherche.Text != q) p.Recherche.Text = q;
                    var prf = p as PageReglages;
                    if (prf != null) prf.Filtrer(true);
                }
                if (p != null && p.Defile != null)
                {
                    if (e.Bas) p.Defile.ScrollToEnd(); else p.Defile.ScrollToHome();
                    if (e.Defiler > 0) p.Defile.ScrollToVerticalOffset(e.Defiler);
                    var pn = p as PageNvidia;
                    if (pn != null && e.Section != null)
                    {
                        p.Defile.UpdateLayout();
                        double y = pn.PositionSection(e.Section);
                        if (y >= 0) p.Defile.ScrollToVerticalOffset(y);
                    }
                    var pri = p as PageReinstallation;
                    if (pri != null) pri.ExempleIso(e.ExempleIso);
                    if (pri != null) pri.ChoisirEdition(e.Edition ?? "W11");
                    if (pri != null && e.Section != null)
                    {
                        p.Defile.UpdateLayout();
                        double y = pri.PositionSection(e.Section);
                        if (y >= 0) p.Defile.ScrollToVerticalOffset(y);
                    }
                    var pap = p as PageAPropos;
                    if (pap != null && e.Section == "Notifications")
                    {
                        p.Defile.UpdateLayout();
                        double y = pap.PositionNotifications();
                        if (y >= 0) p.Defile.ScrollToVerticalOffset(y);
                    }
                    var prx = p as PageReseau;
                    if (prx != null && e.Details) { prx.OuvrirPremierDetails(); p.Defile.UpdateLayout(); }
                    if (prx != null && e.Section != null)
                    {
                        p.Defile.UpdateLayout();
                        double y = prx.PositionSection(e.Section);
                        if (y >= 0) p.Defile.ScrollToVerticalOffset(y);
                    }
                }
                if (p != null && p.ListeV != null)
                {
                    var sv = ListeVirtuelle.Defilement(p.ListeV);
                    if (sv != null) sv.ScrollToVerticalOffset(e.Defiler);
                }
                var pna2 = p as PageNvidiaAvance;
                if (pna2 != null) pna2.ToutReplier(e.Replie);
                var pr2 = p as PageReglages;
                // Grandes pages : catégories fermées d'office, sauf celle demandée (Deplier) ; Replie : tout fermé sauf la première.
                if (pr2 != null && !(p is PageServices)) { if (e.Replie) pr2.ToutReplier(true, true); else pr2.EtatDOffice(e.Deplier); }
                // Catégorie ouverte juste au-dessus : la page est plus longue, on descend seulement maintenant.
                if (pr2 != null && e.Defiler > 0 && p.ListeV != null)
                {
                    p.ListeV.UpdateLayout();
                    var svr = ListeVirtuelle.Defilement(p.ListeV);
                    if (svr != null) svr.ScrollToVerticalOffset(e.Defiler);
                }
                var pth = p as PageTheme;
                if (pth != null) pth.DeplierSeul(e.Deplier);   // thème repliable (Navigateurs) : tout replié, sauf la section demandée
                var psv = p as PageServices;
                if (psv != null)
                {
                    // Groupes repliés, sauf celui demandé.
                    foreach (string cle in new[] { "S", "A", "G" })
                    {
                        var gr = psv.Groupe(cle);
                        if (gr != null && gr.Replie == (e.Deplier == cle)) gr.Basculer();
                    }
                }
                minuteur.Interval = TimeSpan.FromMilliseconds(e.Attente);
                minuteur.Tag = e;
                minuteur.Start();
            };
            minuteur.Tick += delegate
            {
                minuteur.Stop();
                var e = (Etape)minuteur.Tag;
                if (e.Sauvegarde && !e.Fait)
                {
                    e.Fait = true;
                    try
                    {
                        if (Journal.Boite != null) Journal.Boite.Clear();
                        if (Journal.SurAlerte != null) Journal.SurAlerte("Info");   // journal du bas ouvert, plus haut pour lire la fin en entier
                        var zj = w.FindName("ZoneJournal") as FrameworkElement;
                        if (zj != null) zj.Height = 330;
                        sauvegardeFinie = false;
                        debutSauvegarde = DateTime.Now;
                        Moteur.Appeler("Start-Sauvegarde", Moteur.P("Destination", Path.Combine(Path.GetTempPath(), "Sauvegarde-PC-test"), "Elements", new[] { "JeuxSauv" },
                                                                    "Applis", true, "Pilotes", false, "Wifi", false));
                    }
                    catch (Exception x) { Programme.Trace("Capture sauvegarde : " + x.Message); sauvegardeFinie = true; }
                    minuteur.Interval = TimeSpan.FromMilliseconds(2000);
                    minuteur.Start();
                    return;
                }
                // Jusqu'à la fin du script, puis 2,5 s pour que sa carte de progression affiche « Terminé ».
                if (e.Sauvegarde && (!sauvegardeFinie || (DateTime.Now - finSauvegarde).TotalSeconds < 2.5) && (DateTime.Now - debutSauvegarde).TotalMinutes < 10)
                {
                    minuteur.Interval = TimeSpan.FromMilliseconds(1000);
                    minuteur.Start();
                    return;
                }
                // Page Nettoyage : l'analyse (tailles de chaque règle) finit avant la capture, 2 minutes au plus.
                // Pareil pour la lecture du disque de la page Espace disque.
                var pnt = f.PageDe(e.Page) as PageNettoyage;
                var ped = f.PageDe(e.Page) as PageEspaceDisque;
                if ((pnt != null && pnt.EnAnalyse || ped != null && ped.EnAnalyse) && e.Patience < 120)
                {
                    e.Patience++;
                    minuteur.Interval = TimeSpan.FromMilliseconds(1000);
                    minuteur.Start();
                    return;
                }
                if (e.Boite != null && !e.Fait)
                {
                    e.Fait = true;
                    try { OuvrirBoite(f, e); }
                    catch (Exception x) { Programme.Trace("Capture fenêtre : " + x.Message); }
                    minuteur.Interval = TimeSpan.FromMilliseconds(e.Ecran ? 3500 : 1000);   // la notification de Windows glisse depuis le bord
                    minuteur.Start();
                    return;
                }
                if (e.Ecran)
                {
                    try { Notifications.ImageEcran(Path.Combine(Dossier, e.Fichier + ".png")); }
                    catch (Exception x) { Programme.Trace("Capture " + e.Fichier + " : " + x.Message); }
                    Notifications.FinExemple();
                    suivante();
                    return;
                }
                if (e.Details && !e.Fait)
                {
                    // Une ligne avec « Détails » ouvert, et le message du bas tel qu'il s'affiche après un clic sur un interrupteur.
                    e.Fait = true;
                    try
                    {
                        var pr = f.PageDe(e.Page) as PageReglages;
                        var r = pr == null ? null : (e.Recherche != null ? pr.ReglageId(e.Recherche) : pr.PremierReglage());
                        if (r != null && e.Recherche != null)
                        {
                            r.OuvrirDetails();
                            r.MontrerTextes();
                        }
                        else if (r != null)
                        {
                            r.OuvrirDetails();
                            r.MontrerTextes();
                            Toast.Montrer(r.T.Nom + (Direct.Allume(r.T) ? " : activé sur ton PC." : " : annulé, ton PC est comme avant."), delegate { }, r.Couleur, true);
                        }
                    }
                    catch (Exception x) { Programme.Trace("Capture détails : " + x.Message); }
                    minuteur.Interval = TimeSpan.FromMilliseconds(900);
                    minuteur.Start();
                    return;
                }
                if (e.Clic != null)
                {
                    // Une image tout de suite après le clic (« En cours… »), une juste après la réponse du moteur (l'interrupteur
                    // revenait alors sur « Déjà fait » le temps de relire le PC), une 3 s plus tard (le PC relu).
                    Reglage t;
                    if (e.Image == 0)
                    {
                        var prc = f.PageDe(e.Page) as PageReglages;
                        var rc = prc == null ? null : prc.ReglageId(e.Clic);
                        if (rc == null || !Cat.ParId.TryGetValue(e.Clic, out t)) { Programme.Trace("Captures : clic, réglage introuvable : " + e.Clic); suivante(); return; }
                        Programme.Trace("Captures : clic sur " + e.Clic + " (état : " + Statuts.De(e.Clic) + ", allumé : " + Direct.Allume(t) + ", retour : " + Direct.ModeRetour(t) + ")");
                        Direct.Basculer(t, false, rc.Couleur);
                        e.Debut = System.Diagnostics.Stopwatch.StartNew();
                        e.Image = 1;
                        minuteur.Interval = TimeSpan.FromMilliseconds(1);
                        minuteur.Start();
                        return;
                    }
                    if (e.Image == 2 && Direct.EnCours.Contains(e.Clic) && e.Debut.Elapsed.TotalSeconds < 20)
                    {
                        minuteur.Interval = TimeSpan.FromMilliseconds(15);
                        minuteur.Start();
                        return;
                    }
                    string nomImage = e.Image == 1 ? "1-en-cours" : e.Image == 2 ? "2-juste-apres" : "3-trois-secondes-apres";
                    Cat.ParId.TryGetValue(e.Clic, out t);
                    Programme.Trace("Captures : clic, image " + nomImage + " à " + (long)e.Debut.Elapsed.TotalMilliseconds + " ms (état : " + Statuts.De(e.Clic) + ", allumé : " + (t != null && Direct.Allume(t)) + ", en cours : " + Direct.EnCours.Contains(e.Clic) + ")");
                    try { Enregistrer(w, Path.Combine(Dossier, e.Fichier + "-" + nomImage + ".png"), null); }
                    catch (Exception x) { Programme.Trace("Capture " + e.Fichier + " : " + x.Message); }
                    e.Image++;
                    if (e.Image <= 3)
                    {
                        minuteur.Interval = TimeSpan.FromMilliseconds(e.Image == 2 ? 15 : 3000);
                        minuteur.Start();
                        return;
                    }
                    suivante();
                    return;
                }
                if (e.Enchainer > 0)
                {
                    // 1re fois : l'étape « réussit ». Puis une image toutes les 120 ms pendant le défilement, puis toutes les 1,2 s
                    // pendant que la carte s'éteint (tout est ralenti 6 fois : le nom garde le moment réel).
                    if (e.Debut == null)
                    {
                        Enchainement.Ralenti = 6;
                        var en = f.PageDe(e.Page) is PageReinstallation ? ((PageReinstallation)f.PageDe(e.Page)).Enchaine : f.PageDe(e.Page) is PageApres ? ((PageApres)f.PageDe(e.Page)).Enchaine : null;
                        if (en != null) en.Faite(e.Enchainer);
                        e.Debut = System.Diagnostics.Stopwatch.StartNew();
                        minuteur.Interval = TimeSpan.FromMilliseconds(30);
                        minuteur.Start();
                        return;
                    }
                    long ms = (long)(e.Debut.Elapsed.TotalMilliseconds / Enchainement.Ralenti);
                    try { Enregistrer(w, Path.Combine(Dossier, e.Fichier + "-" + e.Image.ToString("00") + "-" + ms + ".png"), null, 1); }
                    catch (Exception x) { Programme.Trace("Capture " + e.Fichier + " : " + x.Message); }
                    e.Image++;
                    if (e.Image < e.Images)
                    {
                        minuteur.Interval = TimeSpan.FromMilliseconds(e.Image < 20 ? 120 : 1200);
                        minuteur.Start();
                        return;
                    }
                    Enchainement.Ralenti = 1;
                    suivante();
                    return;
                }
                var dlg = FenetreTweakium.Ouverte;
                try { Enregistrer(w, Path.Combine(Dossier, e.Fichier + ".png"), e.Boite != null ? dlg : null); }
                catch (Exception x) { Programme.Trace("Capture " + e.Fichier + " : " + x.Message); }
                if (e.Boite != null && dlg != null) { try { dlg.Close(); } catch { } }
                suivante();
            };
            U.Plus_tard(delegate { suivante(); });
        }

        // Ouvre (sans attendre de réponse) la fenêtre de dialogue d'une étape.
        static void OuvrirBoite(FenetrePrincipale f, Etape e)
        {
            if (e.Boite.StartsWith("groupe:", StringComparison.Ordinal))
            {
                var ps = f.PageDe("Services") as PageServices;
                var g = ps == null ? null : ps.Groupe(e.Boite.Substring(7));
                if (g == null) return;
                var reste = Direct.ACouper(g.Visibles());
                if (reste.Count == 0) reste = g.Visibles();
                QuestionsServices.Demander(g, reste, true);
            }
            else if (e.Boite.StartsWith("nouvelle-version", StringComparison.Ordinal))
            {
                BandeauMaj.Exemple(e.Boite.Length > 17 ? e.Boite.Substring(17) : "");
            }
            else if (e.Boite == "fermer" || e.Boite == "fermer-tache")
            {
                Boite.Construire(Notifications.ContenuFermeture(e.Boite == "fermer" ? null : L.T("Téléchargement de Windows") + " (" + L.F("{0} %", 45) + ")", true), null).Show();
            }
            else if (e.Boite == "icone-cachee" || e.Boite == "icone-fleche")
            {
                Boite.Construire(Notifications.ContenuIconeCachee(e.Boite == "icone-fleche"), null).Show();
            }
            else if (e.Boite == "pastille" || e.Boite == "pastille-vide")
            {
                // Tweakium devant les autres fenêtres, puis le menu de son icône près de l'horloge, mise à côté de l'horloge.
                var w = f.Fenetre;
                w.Topmost = true;
                w.Topmost = false;
                Notifications.ExempleBarre();
                VeilleNvidia.Exemple(e.Boite == "pastille");
                Notifications.Exemple("menu");
                Notifications.ExempleEnAvant();
            }
            else if (e.Boite.StartsWith("notification", StringComparison.Ordinal))
            {
                Notifications.Exemple(e.Boite.Length > 13 ? e.Boite.Substring(13) : "maj");
            }
            else if (e.Boite.StartsWith("bulle-menu:", StringComparison.Ordinal))
            {
                // Infobulle d'une ligne du menu de gauche, ouverte comme sous la souris (à droite de la ligne).
                var pg = f.PageDe(e.Boite.Substring(11));
                if (pg == null || pg.Nav == null || pg.Nav.ToolTip == null) return;
                var tt = pg.Nav.ToolTip as ToolTip;
                if (tt == null) { tt = new ToolTip(); tt.Content = pg.Nav.ToolTip; bulleCreee = true; }
                var st = f.Fenetre.TryFindResource(typeof(ToolTip)) as Style;
                if (st != null && tt.Style == null) tt.Style = st;
                tt.PlacementTarget = pg.Nav;
                tt.Placement = System.Windows.Controls.Primitives.PlacementMode.Right;
                tt.HorizontalOffset = 8;
                tt.IsOpen = true;
                bulle = tt;
            }
            else if (e.Boite == "demarrage-ajouter")
            {
                AjoutDemarrage.Fenetre(null, null).Show();
            }
            else if (e.Boite.StartsWith("reglage:", StringComparison.Ordinal))
            {
                Reglage t;
                if (!Cat.ParId.TryGetValue(e.Boite.Substring(8), out t)) return;
                Boite.Construire(Boite.ContenuReglage(t, false), null).Show();
            }
            else if (e.Boite == "profil-nvidia")
            {
                // Fenêtre « Un jeu précis… » : la liste des jeux installés se remplit dès que la recherche est finie.
                var w = PageNvidia.FenetreProfil("Réglages pour un jeu précis", "Cherche le jeu par son nom ou celui de son .exe. Nvidia a déjà un profil pour la plupart des jeux.", false, delegate { });
                if (w != null) w.Show();
            }
            else if (e.Boite.StartsWith("desinstaller:", StringComparison.Ordinal))
            {
                FenetreDesinstallation.Exemple(e.Boite.Substring(13)).Show();
            }
            else if (e.Boite.StartsWith("pilotes:", StringComparison.Ordinal))
            {
                // Page Pilotes : listes d'exemple (Windows Update et pilotes installés), puis la carte demandée en haut.
                var pp = f.PageDe("Pilotes") as PagePilotes;
                if (pp == null || pp.Defile == null) return;
                pp.Exemple();
                pp.Defile.UpdateLayout();
                double y = pp.PositionSection(e.Boite.Substring(8));
                if (y >= 0) pp.Defile.ScrollToVerticalOffset(y);
            }
            else if (e.Boite == "usage")
            {
                var u = PageAccueil.FenetreUsage(null);
                if (u != null) u.Show();
            }
            else if (e.Boite == "demarrer-cle")
            {
                Boite.Construire(DemarrageCle.ContenuBios(DemarrageCle.MenuDemarrage(), null), null).Show();
            }
            else if (e.Boite == "profil-emporte")
            {
                Boite.Construire(CleProfil.Contenu(null, false), null).Show();
            }
            else if (e.Boite == "nouveautes")
            {
                Nouveautes.Exemple();
            }
            else if (e.Boite == "nouveautes-avant")
            {
                Toast.Montrer("Tweakium est à jour : version " + BandeauMaj.Suivante(Programme.Version) + ".", null, Teinte.Azur, true);   // ce que montrait Tweakium avant la fenêtre
            }
            else if (e.Boite == "editions")
            {
                Boite.Construire(PageReinstallation.Editions(), null).Show();
            }
            else if (e.Boite == "maj-logiciels")
            {
                MisesAJourLogiciels.Exemple().Show();
            }
            else if (e.Boite == "maj-logiciels-avant")
            {
                Boite.Construire(Boite.ContenuQuestion(MisesAJourLogiciels.QuestionAvant, "Tweakium", MessageBoxButton.YesNo, MessageBoxImage.Question), null).Show();
            }
            else if (e.Boite == "nettoyage:confirmer")
            {
                Boite.Construire(Nettoyage.ConfirmationExemple(), null).Show();
            }
            else if (e.Boite == "nettoyage:ouvert")
            {
                Boite.Construire(Nettoyage.ConfirmationExemple(new List<string> { "Google Chrome", "Discord" }), null).Show();
            }
            else if (e.Boite == "nettoyage:panneau" || e.Boite == "nettoyage:tri-nom" || e.Boite == "nettoyage:groupe" || e.Boite.StartsWith("nettoyage:regle:", StringComparison.Ordinal))
            {
                var pnt = f.PageDe("Nettoyage") as PageNettoyage;
                if (pnt != null) pnt.PourCapture(e.Boite.Substring(10));
            }
            else if (e.Boite.StartsWith("espace:"))
            {
                var ped = f.PageDe("Espace disque") as PageEspaceDisque;
                if (ped != null) ped.PourCapture(e.Boite.Substring(7));
            }
            else if (e.Boite == "nettoyage:cocher")
            {
                Boite.Construire(PageNettoyage.ExempleConfirmer(), null).Show();
            }
            else if (e.Boite == "question")
            {
                Boite.Construire(Boite.ContenuQuestion("Nettoyer le PC ?\n\n• fichiers temporaires (les tiens et ceux de Windows) de plus de 2 heures ;\n• cache de Windows Update ;\n• corbeille.\n\nRien d'autre n'est touché.", "Tweakium", MessageBoxButton.YesNo, MessageBoxImage.Question), null).Show();
            }
        }

        // Infobulle ouverte pour une capture (dessinée dans l'image : c'est une fenêtre à part).
        static ToolTip bulle;
        static bool bulleCreee;
        static void FermerBulle()
        {
            if (bulle == null) return;
            try { bulle.IsOpen = false; if (bulleCreee) bulle.Content = null; } catch { }
            bulle = null; bulleCreee = false;
        }

        // Image de la fenêtre (sans la barre de titre), deux fois plus fine que l'écran ; dlg = fenêtre de dialogue posée au centre.
        static void Enregistrer(Window w, string fichier, FenetreTweakium dlg) { Enregistrer(w, fichier, dlg, 2); }
        // echelle : 2 = deux fois la taille de la fenêtre (images du README) ; 1 = sa taille (images d'une animation).
        static void Enregistrer(Window w, string fichier, FenetreTweakium dlg, int echelle)
        {
            var racine = w.Content as FrameworkElement;
            if (racine == null) return;
            double l = racine.ActualWidth, h = racine.ActualHeight;
            if (l <= 0 || h <= 0) return;
            // La racine peut être réduite (LayoutTransform des fenêtres étroites, Echelle des captures) : l'image prend
            // sa taille à l'écran. Avant, elle gardait la taille non réduite, d'où une bande vide à droite et en bas
            // (l'ascenseur semblait flotter au milieu de la fenêtre).
            var reduction = racine.LayoutTransform as ScaleTransform;
            if (reduction != null && reduction.ScaleX > 0 && reduction.ScaleX < 1) { l *= reduction.ScaleX; h *= reduction.ScaleY; }
            var rtb = new RenderTargetBitmap((int)Math.Ceiling(l * echelle), (int)Math.Ceiling(h * echelle), 96 * echelle, 96 * echelle, PixelFormats.Pbgra32);
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                dc.DrawRectangle(w.Background, null, new Rect(0, 0, l, h));
                var vb = new VisualBrush(racine);
                vb.ViewboxUnits = BrushMappingMode.Absolute;
                vb.Viewbox = new Rect(0, 0, l, h);
                vb.ViewportUnits = BrushMappingMode.Absolute;
                vb.Viewport = new Rect(0, 0, l, h);
                vb.Stretch = Stretch.Fill;
                dc.DrawRectangle(vb, null, new Rect(0, 0, l, h));
                if (bulle != null && bulle.IsOpen && bulle.ActualWidth > 0)
                {
                    try
                    {
                        var src = PresentationSource.FromVisual(racine);
                        Point a = bulle.PointToScreen(new Point(0, 0)), o = racine.PointToScreen(new Point(0, 0));
                        Point d = src == null ? new Point(a.X - o.X, a.Y - o.Y) : src.CompositionTarget.TransformFromDevice.Transform(new Point(a.X - o.X, a.Y - o.Y));
                        dc.DrawRectangle(new VisualBrush(bulle) { Stretch = Stretch.Fill }, null, new Rect(Math.Round(d.X), Math.Round(d.Y), bulle.ActualWidth, bulle.ActualHeight));
                    }
                    catch (Exception x) { Programme.Trace("Capture infobulle : " + x.Message); }
                }
                var r = dlg != null ? dlg.Racine : null;
                if (r != null && r.ActualWidth > 0 && r.ActualHeight > 0)
                {
                    double dw = r.ActualWidth, dh = r.ActualHeight;
                    var vd = new VisualBrush(r);
                    vd.Stretch = Stretch.Fill;
                    dc.DrawRectangle(vd, null, new Rect(Math.Round((l - dw) / 2), Math.Round(Math.Max(0, (h - dh) / 2)), dw, dh));
                }
            }
            rtb.Render(dv);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            using (var s = File.Create(fichier)) enc.Save(s);
        }
    }
}
