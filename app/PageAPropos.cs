// Tweakium : pages « À propos » et « Crédits », au style des pages en cartes de couleur (StyleCartes.cs).
// - À propos : un bandeau, un résumé en une ligne (réglages, sources, langues), puis une carte par sujet : mises à
//   jour (un clic, Tweakium se met à jour lui-même et se rouvre), pour quel PC, comment Tweakium protège ton PC,
//   téléchargements, et tes données.
// - Crédits : un bandeau, trois tuiles, les sources rangées en trois cartes (réglages de Windows, carte graphique et réseau,
//   outils téléchargés au besoin), une tuile par source (licence, nombre de réglages, lien), puis la source de chaque
//   réglage dans un bloc repliable avec une recherche.
// Une seule couleur par page, celle de sa rubrique. Formes : coins de 6 à 12 px, jamais de pilule ni de rond.
// Vert, orange et rouge = état et risque seulement.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Tweakium
{
    // ----- Page À propos -----
    public class PageAPropos : Page
    {
        const string Bleu = "#46C2FF";   // bleu de « Installer » et du bandeau des mises à jour : un téléchargement
        Cartes.Etat etatMaj;
        WrapPanel boutonsMaj;
        Border carteNotifications;
        bool abonne;

        public PageAPropos()
        {
            Cle = "À propos"; Titre = "À propos"; Glyphe = "E946";
            SousTitre = "Ce qu'est Tweakium, comment il protège ton PC, et ses mises à jour.";
        }

        // Vérification discrète des mises à jour, une fois l'outil prêt.
        public override void PreparerEnAvance() { if (MiseAJour.Depot() != null) MiseAJour.Verifier(true); }

        public override void Affichee() { Actualiser(); }

        protected override void Remplir()
        {
            StackPanel corps;
            string depot = MiseAJour.Depot();

            var bandeau = Cartes.NouveauBandeau(Couleur, null, "Des réglages de Windows simples, expliqués et réversibles.");
            bandeau.Gras.Text = "Tweakium " + Programme.Version;   // un nom et un numéro : rien à traduire
            bandeau.Gras.Visibility = Visibility.Visible;
            if (depot != null) bandeau.Boutons.Children.Add(Cartes.Lien("Page GitHub", delegate { U.Lien("https://github.com/" + depot); }, "E8A7"));
            Liste.Children.Add(bandeau.Cadre);

            // Résumé en une ligne (plus de tuiles : ces chiffres ne signalent aucun état). La recherche de mise à jour
            // n'a qu'un bouton, dans la carte « Mises à jour » juste dessous.
            int reglages = Cat.Reglages.Count(t => !t.Masque);
            var resume = U.Texte(U.Pluriel(reglages, "réglage", "réglages").Replace(reglages.ToString(), reglages.ToString("N0", L.Culture)) + "  ·  " + PageCredits.Infos.Length + " sources  ·  5 langues", Coul.Sous, Police.Corps, new Thickness(2, 0, 0, 14));
            resume.ToolTip = "FR · EN · ES · PT · DE";
            Liste.Children.Add(resume);

            // Mises à jour : un clic, Tweakium se met à jour lui-même, au même endroit, et se rouvre.
            var cMaj = Cartes.Carte("E895", Couleur, "Mises à jour", "Un clic suffit : Tweakium se met à jour lui-même, au même endroit, et se rouvre tout seul.",
                "Tweakium demande à GitHub la dernière version publiée au démarrage, puis toutes les 6 heures s'il reste ouvert : une seule adresse, aucune donnée sur toi ni sur ton PC.\n" +
                "Le nouveau Tweakium est vérifié (taille, empreinte SHA-256 donnée par GitHub, nom du produit), puis il prend la place de l'ancien, sous le même nom : tes raccourcis continuent de marcher, et l'ancienne version est supprimée dès que Tweakium s'est rouvert.\n" +
                "Tes réglages et tout ce que tu as fait (C:\\ProgramData\\Tweakium) ne bougent pas.", out corps);
            Liste.Children.Add(cMaj);
            etatMaj = Cartes.NouvelEtat(Coul.Discret, "E895", "", "");
            corps.Children.Add(etatMaj.Cadre);
            boutonsMaj = new WrapPanel();
            boutonsMaj.Margin = new Thickness(0, 4, 0, 0);
            corps.Children.Add(boutonsMaj);

            // Notifications de Windows quand Tweakium n'est pas devant toi, et ce que fait la croix (Notifications.cs).
            carteNotifications = Notifications.Carte(Couleur);
            Liste.Children.Add(carteNotifications);

            // Pour quel PC.
            Liste.Children.Add(Cartes.Carte("E7F4", Couleur, "Pour quel PC", "Windows 10 et 11, toutes éditions (LTSC comprise), sur PC fixe ou portable, avec une carte Nvidia, AMD ou Intel.",
                "Tweakium lit ton matériel et cache ce qui ne concerne pas ton PC (les réglages Nvidia sans carte Nvidia, par exemple). Ses conseils s'adaptent à ce qu'il détecte.", out corps));

            // Comment Tweakium protège ton PC : le risque en couleur, puis ce qui est fait avant chaque changement.
            Liste.Children.Add(Cartes.Carte("EA18", Couleur, "Comment Tweakium protège ton PC", "Chaque réglage dit son risque, et tout ce qui peut s'annuler s'annule en un clic.", null, out corps));
            var eVert = Cartes.NouvelEtat(Coul.Vert, "E73E", "Sans risque", "Un profil peut le cocher d'avance.");
            var eOrange = Cartes.NouvelEtat(Coul.Orange, "E7BA", "Prudence", "Jamais coché d'avance : Tweakium te demande.");
            var eRouge = Cartes.NouvelEtat(Coul.Rouge, "E783", "Risqué", "Jamais coché d'avance, avec un avertissement.");
            foreach (var e in new[] { eVert, eOrange, eRouge }) e.Cadre.Margin = new Thickness(0, 0, 8, 8);
            corps.Children.Add(Colonnes(new List<FrameworkElement> { eVert.Cadre, eOrange.Cadre, eRouge.Cadre }, 3, 200, 8));
            corps.Children.Add(Point("E777", "Point de restauration", "Windows en crée un avant chaque série de réglages."));
            corps.Children.Add(Point("E7A7", "Retour en arrière", "La valeur d'origine est gardée : le bouton ↶ remet exactement l'état d'avant."));
            corps.Children.Add(Point("E7BA", "Ce qui ne s'annule pas", "Supprimer une appli, par exemple : c'est signalé avant de le faire."));

            // Téléchargements.
            Liste.Children.Add(Cartes.Carte("E896", Couleur, "Téléchargements", "Seulement depuis les sources officielles des éditeurs, vérifiés quand c'est possible.",
                "Logiciels : winget (sources officielles des éditeurs). Rufus, PresentMon et les autres outils : pris sur leur GitHub officiel au besoin, signature vérifiée.\n" +
                "Aucun .exe n'est pris sur le GitHub d'Ultimate ni dans le pack CAPET : Tweakium ouvre le site officiel.\n" +
                "Seul élément exclu : le script « Keys » d'Ultimate (activation illégale de Windows).", out corps));

            // Tes données.
            Liste.Children.Add(Cartes.Carte("E8B7", Couleur, "Tes données", "Tout ce que Tweakium garde reste sur ton PC, dans un seul dossier.",
                "Valeurs d'origine des réglages : " + Etat.Fichier + "\nJournal complet : " + Journal.Fichier, out corps));
            Etapes.Boutons(corps,
                U.Bouton("Ouvrir le dossier de Tweakium", delegate { U.Explorer(Programme.Dossier); }, null, "E838"),
                U.Bouton("Ouvrir le journal", delegate { U.Lancer("notepad.exe", "\"" + Journal.Fichier + "\""); }, null, "E81C"));

            // Pied de page : licence et crédits.
            var pied = new WrapPanel();
            pied.Margin = new Thickness(2, 2, 0, 12);
            var note = U.Texte("Tweakium est sous licence MIT. Les sources de chaque réglage et leurs licences sont dans la page Crédits.", Coul.Discret, Police.Petit);
            note.VerticalAlignment = VerticalAlignment.Center;
            note.Margin = new Thickness(0, 0, 10, 0);
            pied.Children.Add(note);
            pied.Children.Add(Cartes.Lien("Voir les crédits", delegate { AllerA("Crédits"); }, "E8D4"));
            Liste.Children.Add(pied);

            if (!abonne)
            {
                abonne = true;
                MiseAJour.Change += Actualiser;
                BandeauMaj.Change += Actualiser;
            }
            Actualiser();
        }

        // Captures : hauteur de la carte « Notifications » dans la page.
        public double PositionNotifications()
        {
            if (Liste == null || carteNotifications == null) return -1;
            try { return Math.Max(0, carteNotifications.TranslatePoint(new Point(0, 0), Liste).Y - 10); } catch { return -1; }
        }

        void Rechercher()
        {
            if (MiseAJour.Depot() == null) { Actualiser(); return; }
            etatMaj.Poser(Coul.Discret, "E895", "Recherche d'une mise à jour…", "Tweakium demande à GitHub la dernière version publiée.");
            MiseAJour.Verifier(false);
        }

        // État des mises à jour : tuile d'état de la carte et ses boutons.
        void Actualiser()
        {
            if (etatMaj == null) return;
            string v = Programme.Version;
            boutonsMaj.Children.Clear();
            if (BandeauMaj.Installee)
            {
                etatMaj.Poser(Bleu, "E895", "Tweakium " + BandeauMaj.VersionInstallee + " est installé", "Il s'ouvrira au prochain lancement de Tweakium.");
                Ajouter(Etapes.Principal("Redémarrer maintenant", BandeauMaj.Installer, "E72C", Bleu));
            }
            else if (MiseAJour.Version != null)
            {
                etatMaj.Poser(Bleu, "E896", "Tweakium " + MiseAJour.Version + " est disponible", "Tu as la " + v + ". Tes réglages et tout ce que tu as fait sont gardés.");
                Ajouter(Etapes.Principal("Mettre à jour", BandeauMaj.Installer, "E896", Bleu));
                if (!string.IsNullOrEmpty(MiseAJour.Page)) { string page = MiseAJour.Page; Ajouter(U.Bouton("Nouveautés", delegate { U.Lien(page); }, null, "E8A7")); }
            }
            else if (MiseAJour.Depot() == null)
            {
                etatMaj.Poser(Coul.Discret, "E895", "Pas de dépôt GitHub réglé", "Fichier github-repo.txt.");
            }
            else if (MiseAJour.Injoignable)
            {
                etatMaj.Poser(Coul.Orange, "E7BA", "GitHub ne répond pas", "Vérifie ta connexion à Internet, puis réessaie.");
                Ajouter(U.Bouton("Réessayer", Rechercher, null, "E72C"));
            }
            else if (MiseAJour.Verifiee)
            {
                etatMaj.Poser(Coul.Vert, "E73E", "Tweakium est à jour", "Tu as la " + v + ", la dernière version publiée.");
                Ajouter(U.Bouton("Rechercher une mise à jour", Rechercher, null, "E72C"));
            }
            else
            {
                etatMaj.Poser(Coul.Discret, "E895", "Pas encore vérifié", "Tweakium regarde tout seul au démarrage, s'il a Internet.");
                Ajouter(U.Bouton("Rechercher une mise à jour", Rechercher, null, "E72C"));
            }
            // La fenêtre des nouveautés de cette version (Nouveautes.cs), montrée seule après chaque mise à jour.
            if (!BandeauMaj.Installee && MiseAJour.Version == null && Nouveautes.CetteVersion)
                Ajouter(U.Bouton("Nouveautés de la " + v, Nouveautes.MontrerCetteVersion, null, "E735"));
            boutonsMaj.Visibility = boutonsMaj.Children.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        void Ajouter(Button b)
        {
            b.Margin = new Thickness(0, 0, 8, 8);
            boutonsMaj.Children.Add(b);
        }

        // Une ligne : petite icône, un mot en gras, une phrase.
        static FrameworkElement Point(string glyphe, string titre, string texte)
        {
            var g = U.Grille("Auto", "*");
            g.Margin = new Thickness(0, 6, 0, 2);
            var ic = U.Icone(glyphe, Coul.Sous, 30, 8, 14);
            ic.Margin = new Thickness(0, 0, 12, 0);
            ic.VerticalAlignment = VerticalAlignment.Top;
            var t = new TextBlock();
            t.TextWrapping = TextWrapping.Wrap;
            t.VerticalAlignment = VerticalAlignment.Center;
            t.MaxWidth = 860;
            t.HorizontalAlignment = HorizontalAlignment.Left;
            t.FontSize = Police.Corps;
            t.LineHeight = 20;
            t.Inlines.Add(new System.Windows.Documents.Run(L.T(titre)) { FontWeight = FontWeights.SemiBold, Foreground = Coul.P(Coul.Texte) });
            t.Inlines.Add(new System.Windows.Documents.Run("  " + L.T(texte)) { Foreground = Coul.P(Coul.Sous) });
            U.Cellule(g, ic, 0); U.Cellule(g, t, 1);
            return g;
        }

        public static void AllerA(string cle)
        {
            var fp = FenetrePrincipale.Instance;
            if (fp != null) U.Fenetre.Dispatcher.BeginInvoke(new Action(delegate { fp.Montrer(cle); }));
        }

        // Tuiles sur plusieurs colonnes (moins quand la page est étroite) ; chaque rangée prend la hauteur de sa plus grande tuile.
        public static Grid Colonnes(List<FrameworkElement> tuiles, int maxColonnes, double largeurMin, double ecart)
        {
            var g = new Grid();
            g.Margin = new Thickness(0, 4, -ecart, 0);
            int actuel = 0;
            Action placer = delegate
            {
                int n = maxColonnes;
                if (g.ActualWidth > 0) n = Math.Max(1, Math.Min(maxColonnes, (int)Math.Floor(g.ActualWidth / largeurMin)));
                if (n == 2 && tuiles.Count == 3) n = 1;   // 3 tuiles : jamais 2 + 1
                if (n == actuel) return;
                actuel = n;
                g.ColumnDefinitions.Clear();
                g.RowDefinitions.Clear();
                for (int c = 0; c < n; c++) g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                for (int r = 0; r < (tuiles.Count + n - 1) / n; r++) g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                for (int i = 0; i < tuiles.Count; i++) { Grid.SetRow(tuiles[i], i / n); Grid.SetColumn(tuiles[i], i % n); }
            };
            foreach (var t in tuiles)
            {
                var p = t.Parent as Panel;
                if (p != null) p.Children.Remove(t);
                g.Children.Add(t);
            }
            placer();
            g.SizeChanged += delegate { placer(); };
            return g;
        }
    }

    // ----- Page Crédits -----
    public class PageCredits : Page
    {
        // Nom, ce qui est repris, licence, adresse.
        public static readonly string[][] Infos =
        {
            new[] { "Ma sélection", "Réglages écrits pour cet outil.", "", "" },
            new[] { "WinUtil", "ChrisTitusTech/winutil, Copyright (c) 2022 CT Tech Group LLC.", "Licence MIT", "https://github.com/ChrisTitusTech/winutil" },
            new[] { "Ultimate", "FR33THYFR33THY/Ultimate, Copyright (c) FR33THY. Réglages repris en interrupteurs ; trois scripts inclus dans le dossier Ultimate.", "Licence MIT", "https://github.com/FR33THYFR33THY/Ultimate" },
            new[] { "CAPET", "Pack « OPTI W11 » de CAPETLEVRAI. Réglages réécrits, aucun fichier du pack n'est inclus.", "Réglages réécrits", "https://www.youtube.com/user/capetlevrai" },
            new[] { "ThisIsWin11", "builtbybel/ThisIsWin11, Copyright (c) 2021 Builtbybel. Tous ses réglages (OpenTweaks), plugins et scripts, réécrits ici.", "Licence MIT", "https://github.com/builtbybel/ThisIsWin11" },
            new[] { "Bloatynosy", "builtbybel/Bloatynosy, Copyright (c) 2024 A Belim app creation (Builtbybel). Le successeur de ThisIsWin11 : ses idées récentes réécrites ici (éclairage dynamique, presse-papiers dans le cloud, Windows à la une sur l'écran de verrouillage, menu Démarrer, connexion, import et liens rapides d'Edge) et des valeurs ajoutées à des réglages existants.", "Licence MIT", "https://github.com/builtbybel/Bloatynosy" },
            new[] { "WindowsSpyBlocker", "crazy-max/WindowsSpyBlocker, Copyright (c) 2016-2022 CrazyMax. Listes de blocage « spy », « extra » et « update » (pare-feu et fichier hosts).", "Licence MIT", "https://github.com/crazy-max/WindowsSpyBlocker" },
            new[] { "Win11Debloat", "Raphire/Win11Debloat, Copyright (c) 2020 Raphire. Réglages, listes d'applis à supprimer, tâches de télémétrie et modèle de menu Démarrer vide, réécrits ici.", "Licence MIT", "https://github.com/Raphire/Win11Debloat" },
            new[] { "Windows-11-Fix-Tweaks", "kubaam/Windows-11-Fix-Tweaks, Copyright (c) 2025 Jakub Ambrus. Idées réécrites ici : l'exécution automatique bloquée sur tous les lecteurs, le raccourci « Tous les paramètres (Mode Dieu) » et les minuteries du démarrage remises comme Windows d'origine (page Diagnostic).", "Licence MIT", "https://github.com/kubaam/Windows-11-Fix-Tweaks" },
            new[] { "Winaero", "Winaero Tweaker, Sergey Tkachenko. Fonctions recréées à la main : aucun fichier de Winaero n'est inclus (sa licence interdit la redistribution).", "Logiciel gratuit, non redistribuable", "https://winaero.com/winaero-tweaker/" },
            new[] { "Services", "Liste des services : reprise d'Ultimate et de WinUtil, avec les explications de cet outil.", "MIT", "" },
            new[] { "NVAPI", "SDK NVAPI de Nvidia, Copyright (c) 2019-2026 NVIDIA Corporation. Liste des réglages publics du pilote (pages Nvidia).", "Licence MIT", "https://github.com/NVIDIA/nvapi" },
            new[] { "Profile Inspector", "Orbmu2k/nvidiaProfileInspector, Copyright (c) 2016 Orbmu2k. Noms et valeurs des réglages cachés du pilote, format .nip (page Nvidia Profile Inspector). Son .exe n'est ni inclus ni lancé.", "Licence MIT", "https://github.com/Orbmu2k/nvidiaProfileInspector" },
            new[] { "RTX Video Tuner", "marcmy/RTX-Video-Tuner. Emplacement des réglages vidéo RTX (super résolution, HDR) dans le registre du pilote, réécrit ici.", "Licence MIT", "https://github.com/marcmy/RTX-Video-Tuner" },
            new[] { "Cartes réseau", "Documentation de Microsoft (mots-clés standard des pilotes réseau, TcpAckFrequency) et d'Intel (réglages pour une faible latence). Page Carte réseau : réglages réécrits ici.", "Documentation", "https://learn.microsoft.com/windows-hardware/drivers/network/standardized-inf-keywords-for-network-devices" },
            new[] { "GamingPCSetup", "djdallmann/GamingPCSetup : mesures de latence des cartes réseau (modération des interruptions, contrôle de flux, mémoires de réception) et guide d'après-installation. Conseils réécrits pour la page Carte réseau et pour plusieurs réglages (son pendant les appels, TRIM du SSD, NetBIOS, caches de shaders, tâches de fond), aucun fichier repris.", "Conseils réécrits", "https://github.com/djdallmann/GamingPCSetup" },
            new[] { "Rufus", "Pete Batard / Akeo. Pas inclus : téléchargé sur le GitHub officiel au besoin, signature vérifiée.", "GPLv3", "https://github.com/pbatard/rufus" },
            new[] { "Fido", "Pete Batard / Akeo. Script lu sur le GitHub officiel pour obtenir les liens Microsoft.", "GPLv3", "https://github.com/pbatard/Fido" },
            new[] { "massgrave.dev", "Liste des ISO officielles Microsoft (téléchargement seulement, aucun script d'activation).", "", "https://massgrave.dev/" },
            new[] { "archive.org", "Internet Archive. Copies publiques des ISO, prises seulement si leur empreinte est celle de Microsoft.", "", "https://archive.org/" },
            new[] { "FluentCleaner", "builtbybel/FluentCleaner, Copyright (c) 2026 A Belim app creation. Ses règles des nettoyeurs de Windows (Winsys.ini, Winsys2.ini) et son pack de règles « AI Tools » (ai-tools.ini) sont inclus tels quels ; le moteur de la page Nettoyage est réécrit ici, son .exe n'est ni inclus ni lancé.", "Licence MIT", "https://github.com/builtbybel/FluentCleaner" },
            new[] { "Winapp2", "Projet Winapp2 (MoscaDotTo/Winapp2). Winapp2.ini, la liste des caches, journaux et fichiers temporaires de milliers d'applis, est incluse sans changement (version livrée avec FluentCleaner). Tweakium n'en montre que les règles sûres.", "Licence CC BY-SA 4.0", "https://github.com/MoscaDotTo/Winapp2" },
            new[] { "WebView2", "Microsoft. Fenêtre de Tweakium où s'ouvre la page d'un hébergeur de fichiers (tu y cliques toi-même) ; ses bibliothèques sont incluses dans l'exe.", "Licence BSD", "https://www.nuget.org/packages/Microsoft.Web.WebView2" },
            new[] { "PresentMon", "GameTechDev/PresentMon, Copyright (c) Intel Corporation. Mesure des images par seconde (page Mesures). Pas inclus : téléchargé sur le GitHub officiel la première fois, signature d'Intel vérifiée.", "Licence MIT", "https://github.com/GameTechDev/PresentMon" },
            new[] { "Disable Passkeys", "Extension de TheConfax. Pas incluse : installée depuis les boutiques officielles de Chrome, Edge et Firefox, seulement si tu allumes le réglage qui bloque les clés d'accès.", "Licence MIT", "https://chromewebstore.google.com/detail/oapdndjfcfdeimbeemphceonhagcnlml" }
        };

        // Les cartes : titre, phrase, icône, (couleur : celle de la page), sources.
        static readonly object[][] Groupes =
        {
            new object[] { "Réglages de Windows", "Les projets d'où viennent les réglages, réécrits et expliqués ici.", "E770", null,
                           new[] { "Ma sélection", "WinUtil", "Ultimate", "CAPET", "ThisIsWin11", "Bloatynosy", "WindowsSpyBlocker", "Win11Debloat", "Windows-11-Fix-Tweaks", "Winaero", "Services" } },
            new object[] { "Carte graphique et réseau", "Ce qui sert aux pages Nvidia, Nvidia Profile Inspector et Carte réseau.", "E950", null,
                           new[] { "NVAPI", "Profile Inspector", "RTX Video Tuner", "Cartes réseau", "GamingPCSetup" } },
            new object[] { "Outils pris au besoin", "Pas inclus dans Tweakium : pris sur leur site officiel, seulement quand tu en as besoin.", "E896", null,
                           new[] { "Rufus", "Fido", "massgrave.dev", "archive.org", "PresentMon", "Disable Passkeys" } },
            new object[] { "Inclus dans Tweakium", "Bibliothèques et listes de règles livrées dans l'exe, avec leur licence.", "E8F1", null,
                           new[] { "WebView2", "Winapp2", "FluentCleaner" } }
        };

        TextBox listeReglages, recherche;
        List<string> lignes;

        public PageCredits()
        {
            Cle = "Crédits"; Titre = "Crédits"; Glyphe = "E8D4";
            SousTitre = "D'où viennent les réglages, et sous quelle licence.";
        }

        protected override void Remplir()
        {
            StackPanel corps;
            string depot = MiseAJour.Depot() ?? "ireptorr/Tweakium";

            var compte = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            int repris = 0;
            foreach (var t in Cat.Reglages)
            {
                if (t.Masque) continue;
                bool autre = false;
                foreach (string s in t.Sources)
                {
                    int n; compte.TryGetValue(s, out n); compte[s] = n + 1;
                    if (!string.Equals(s, "Ma sélection", StringComparison.OrdinalIgnoreCase)) autre = true;
                }
                if (autre) repris++;
            }
            int u0; compte.TryGetValue("Ultimate", out u0); compte["Ultimate"] = u0 + Cat.Ultimate.Count;

            var bandeau = Cartes.NouveauBandeau(Couleur, "Merci à ces projets.", "Leurs réglages sont réécrits et expliqués dans Tweakium, chacun avec sa source.");
            bandeau.Boutons.Children.Add(Cartes.Plein("Textes des licences", delegate { U.Lien("https://github.com/" + depot + "/blob/main/THIRD-PARTY-LICENSES.txt"); }, "E8A5", Couleur));
            Liste.Children.Add(bandeau.Cadre);

            var tSources = Cartes.NouveauChiffre("Sources", "E8D4");
            var tRepris = Cartes.NouveauChiffre("Réglages repris", "E713");
            var tMit = Cartes.NouveauChiffre("Sous licence MIT", "E8A5");
            tSources.Poser(Infos.Length.ToString(L.Culture), "projets et documentations", Couleur);
            tRepris.Poser(repris.ToString("N0", L.Culture), "avec leur source", Couleur);
            tMit.Poser(Infos.Count(i => i[2] == "Licence MIT" || i[2] == "MIT").ToString(L.Culture), "libres de réutilisation", Couleur);
            Liste.Children.Add(Cartes.Rangee(tSources, tRepris, tMit));

            foreach (var gr in Groupes)
            {
                string couleur = Couleur;
                Liste.Children.Add(Cartes.Carte((string)gr[2], couleur, (string)gr[0], (string)gr[1], null, out corps));
                var tuiles = new List<FrameworkElement>();
                foreach (string nom in (string[])gr[4])
                {
                    var i = Infos.FirstOrDefault(x => x[0] == nom);
                    if (i == null) continue;
                    int n; compte.TryGetValue(nom, out n);
                    tuiles.Add(Tuile(i, couleur, n));
                }
                corps.Children.Add(PageAPropos.Colonnes(tuiles, 2, 380, 10));
            }

            var note = Etapes.Note("Les textes complets des licences sont dans THIRD-PARTY-LICENSES.txt (dans le dépôt GitHub de Tweakium).");
            note.Margin = new Thickness(2, 0, 0, 14);
            Liste.Children.Add(note);

            // Réglage par réglage : bloc repliable, avec une recherche.
            lignes = Cat.Reglages.Where(t => !t.Masque).Select(t => L.T(t.Nom) + "  :  " + string.Join(", ", t.Sources.ToArray()))
                .Concat(Cat.Ultimate.Select(x => x.Nom + "  :  Ultimate (" + x.Fichier + ")"))
                .OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase).ToList();
            var bloc = Cartes.NouveauPliable(U.Icone("E8FD", Couleur, 40, 10, 18), "Réglage par réglage", "La source de chacun des " + lignes.Count + " réglages.", "credits-reglages");
            var sp = new StackPanel();
            sp.Margin = new Thickness(0, 4, 0, 4);
            recherche = new TextBox();
            var st = U.Style("Recherche");
            if (st != null) recherche.Style = st;
            recherche.Tag = L.T("Rechercher un réglage ou une source…");
            recherche.Height = 38;
            recherche.MaxWidth = 420;
            recherche.HorizontalAlignment = HorizontalAlignment.Left;
            recherche.Margin = new Thickness(0, 4, 0, 10);
            recherche.TextChanged += delegate { Filtrer(); };
            sp.Children.Add(recherche);
            listeReglages = new TextBox();
            listeReglages.IsReadOnly = true;
            listeReglages.TextWrapping = TextWrapping.Wrap;
            listeReglages.BorderThickness = new Thickness(0);
            listeReglages.Background = Coul.P(Coul.Carte);
            listeReglages.Foreground = Coul.P(Coul.Sous);
            listeReglages.FontSize = Police.Petit;
            listeReglages.Padding = new Thickness(0, 0, 8, 6);
            listeReglages.MaxHeight = 420;
            listeReglages.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            sp.Children.Add(listeReglages);
            var ligne = new Border();
            ligne.Background = Coul.P(Coul.Carte);
            ligne.BorderBrush = Coul.P(Coul.Bord);
            ligne.BorderThickness = new Thickness(0, 1, 0, 0);
            ligne.Padding = new Thickness(16, 6, 14, 8);
            ligne.Child = sp;
            bloc.Lignes.Children.Add(ligne);
            bloc.Maj();
            Liste.Children.Add(bloc.Racine);
            Filtrer();
        }

        void Filtrer()
        {
            if (listeReglages == null || lignes == null) return;
            string q = recherche != null ? recherche.Text.Trim() : "";
            var l = q.Length == 0 ? lignes : lignes.Where(x => x.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0).ToList();
            listeReglages.Text = l.Count > 0 ? string.Join("\n", l.ToArray()) : L.T("Aucun réglage ne correspond.");
        }

        // Une source : carré de couleur avec son initiale, nom, licence et nombre de réglages, ce qui est repris, lien.
        static Border Tuile(string[] i, string couleur, int n)
        {
            var b = new Border();
            b.CornerRadius = new CornerRadius(12);
            b.BorderThickness = new Thickness(1);
            b.BorderBrush = Coul.P(Coul.Bord);
            b.Background = Coul.P(Coul.Surface);
            b.Padding = new Thickness(14, 12, 10, 12);
            b.Margin = new Thickness(0, 0, 10, 10);
            var g = U.Grille("Auto", "*", "Auto");

            var carre = new Border();
            carre.Width = 34; carre.Height = 34;
            carre.CornerRadius = new CornerRadius(9);
            carre.Background = Coul.Fixe(couleur);
            carre.VerticalAlignment = VerticalAlignment.Top;
            carre.Margin = new Thickness(0, 0, 12, 0);
            var lettre = new TextBlock();
            lettre.Text = Initiale(i[0]);
            lettre.FontSize = 15;
            lettre.FontWeight = FontWeights.Bold;
            lettre.Foreground = Coul.Fixe(Coul.Encre);
            lettre.HorizontalAlignment = HorizontalAlignment.Center;
            lettre.VerticalAlignment = VerticalAlignment.Center;
            carre.Child = lettre;

            var sp = new StackPanel();
            var nom = U.Gras(i[0], Coul.Texte, Police.Nom);
            nom.TextWrapping = TextWrapping.Wrap;
            sp.Children.Add(nom);
            var tags = new WrapPanel();
            tags.Margin = new Thickness(0, 6, 0, 0);
            if (i[2].Length > 0) tags.Children.Add(U.Pastille(i[2], couleur));
            if (n > 0) tags.Children.Add(U.Pastille(U.Pluriel(n, "réglage", "réglages"), Coul.Discret));
            if (tags.Children.Count > 0) sp.Children.Add(tags);
            var d = U.Texte(i[1], Coul.Sous, Police.Corps, new Thickness(0, 4, 0, 0));
            d.LineHeight = 19;
            sp.Children.Add(d);

            U.Cellule(g, carre, 0); U.Cellule(g, sp, 1);
            if (i[3].Length > 0)
            {
                string url = i[3];
                var lien = U.BoutonIcone("E8A7", url, delegate { U.Lien(url); });
                lien.VerticalAlignment = VerticalAlignment.Top;
                lien.Margin = new Thickness(8, -2, 0, 0);
                U.Cellule(g, lien, 2);
                b.Cursor = Cursors.Hand;
                b.ToolTip = url;
                b.MouseEnter += delegate { b.Background = Coul.P(Coul.Survol); };
                b.MouseLeave += delegate { b.Background = Coul.P(Coul.Surface); };
                b.MouseLeftButtonUp += delegate (object s, MouseButtonEventArgs e)
                {
                    if (e.OriginalSource is DependencyObject && EstDans((DependencyObject)e.OriginalSource, lien)) return;
                    U.Lien(url);
                };
            }
            b.Child = g;
            return b;
        }

        static bool EstDans(DependencyObject d, DependencyObject cible)
        {
            while (d != null)
            {
                if (ReferenceEquals(d, cible)) return true;
                d = d is System.Windows.Media.Visual ? System.Windows.Media.VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d);
            }
            return false;
        }

        static string Initiale(string nom)
        {
            foreach (char c in nom) if (char.IsLetterOrDigit(c)) return char.ToUpperInvariant(c).ToString();
            return "•";
        }
    }
}
