// Tweakium : pages Réinstallation (sauvegarde, ISO, clé USB) et Après réinstallation (profil, activation, langue, retour de la sauvegarde).
// Les longues opérations (copie, téléchargements, clé USB) tournent sans fenêtre, en arrière-plan : leur avancement
// s'affiche dans le journal du bas et la fenêtre de l'outil ne se fige jamais.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Tweakium
{
    // ----- Petits blocs communs aux pages « en cartes » (Réinstallation, Après, Pilotes, Mesures…) -----
    public static class Etapes
    {
        // Choix faits avec les puces (clé du groupe -> valeur), comme $Script:ChoixReinst.
        public static readonly Dictionary<string, string> Choix = new Dictionary<string, string>();
        public static readonly Dictionary<string, CheckBox> Options = new Dictionary<string, CheckBox>();

        public static Border Carte(string glyphe, string couleur, string titre, string texte, out StackPanel corps) { return Carte(glyphe, couleur, titre, texte, null, out corps); }

        // Une phrase sous le titre ; le texte technique (details) reste derrière « Détails », un bouton à droite du titre
        // (comme sur les lignes des réglages). L'icône est neutre, sans carré : le vert, l'orange et le rouge sont réservés au risque.
        public static Border Carte(string glyphe, string couleur, string titre, string texte, string details, out StackPanel corps)
        {
            var gl = U.Glyphe(glyphe, 20, Coul.Sous);
            gl.Margin = new Thickness(0, 0, 14, 0);
            return Construire(gl, titre, texte, details, out corps);
        }

        // Étape numérotée (page Réinstallation) : un carré de la couleur de l'étape avec son numéro, comme les icônes du menu.
        public static Border Etape(int numero, string couleur, string titre, string texte, string details, out StackPanel corps)
        {
            var b = new Border();
            b.Width = 34; b.Height = 34;
            b.CornerRadius = new CornerRadius(9);
            b.Background = Coul.Fixe(couleur);
            b.VerticalAlignment = VerticalAlignment.Center;
            b.Margin = new Thickness(0, 0, 14, 0);
            var n = new TextBlock();
            n.Text = numero.ToString();
            n.FontSize = Police.Carte;
            n.FontWeight = FontWeights.Bold;
            n.Foreground = Coul.Fixe(Coul.Encre);
            n.HorizontalAlignment = HorizontalAlignment.Center;
            n.VerticalAlignment = VerticalAlignment.Center;
            b.Child = n;
            return Construire(b, titre, texte, details, out corps);
        }

        public static Border Construire(FrameworkElement icone, string titre, string texte, string details, out StackPanel corps)
        {
            var c = U.Carte(new Thickness(0, 0, 0, 12), new Thickness(20, 16, 20, 16));
            var sp = new StackPanel();
            var haut = U.Grille("Auto", "*", "Auto");
            var tt = U.Titre(titre, Police.Section);
            tt.VerticalAlignment = VerticalAlignment.Center;
            tt.TextWrapping = TextWrapping.Wrap;
            U.Cellule(haut, icone, 0); U.Cellule(haut, tt, 1);
            sp.Children.Add(haut);
            if (!string.IsNullOrEmpty(texte))
            {
                var t = U.Texte(texte, Coul.Sous, Police.Nom, new Thickness(0, 8, 0, 8));
                t.LineHeight = 20;
                t.MaxWidth = 860;
                t.HorizontalAlignment = HorizontalAlignment.Left;
                sp.Children.Add(t);
            }
            if (!string.IsNullOrEmpty(details))
            {
                var plus = U.Texte(details, Coul.Sous, Police.Corps, new Thickness(0, 0, 0, 10));
                plus.LineHeight = 19;
                plus.MaxWidth = 860;
                plus.HorizontalAlignment = HorizontalAlignment.Left;
                plus.Visibility = Visibility.Collapsed;
                Button b = null;
                b = U.Bouton("Détails", delegate
                {
                    bool voir = plus.Visibility != Visibility.Visible;
                    plus.Visibility = voir ? Visibility.Visible : Visibility.Collapsed;
                    b.Content = L.T(voir ? "Moins" : "Détails");
                }, null, null);
                b.Padding = new Thickness(12, 6, 12, 6);
                b.Margin = new Thickness(12, 0, 0, 0);
                b.VerticalAlignment = VerticalAlignment.Center;
                System.Windows.Automation.AutomationProperties.SetName(b, "Détails : " + titre);
                U.Cellule(haut, b, 2);
                sp.Children.Add(plus);
            }
            c.Child = sp;
            corps = sp;
            return c;
        }

        // Bouton principal d'une étape, de la couleur de l'étape (comme « Tout activer » sur les pages de réglages).
        public static Button Principal(string texte, Action clic, string glyphe, string couleur)
        {
            var b = U.Bouton(texte, clic, "BoutonAccent", glyphe);
            b.Background = Coul.Fixe(couleur);
            b.BorderBrush = Coul.Fixe(couleur);
            b.Foreground = Coul.Fixe(Coul.Encre);
            b.Padding = new Thickness(18, 8, 20, 8);
            var sp = b.Content as StackPanel;
            var t = sp != null && sp.Children.Count > 1 ? sp.Children[1] as TextBlock : null;
            if (t != null) { t.FontSize = Police.Nom; t.FontWeight = FontWeights.SemiBold; }
            return b;
        }

        // Titre d'une partie d'une étape (« Langue de Windows », « Ta sauvegarde »…).
        public static TextBlock Section(string titre)
        {
            var t = U.Gras(titre, Coul.Texte, Police.Nom);
            t.Margin = new Thickness(0, 14, 0, 6);
            t.HorizontalAlignment = HorizontalAlignment.Left;
            return t;
        }

        // Petite ligne d'explication, toujours alignée à gauche (une largeur max seule la centrerait dans une fenêtre large).
        public static TextBlock Note(string texte)
        {
            var t = U.Texte(texte, Coul.Discret, Police.Petit, new Thickness(0, 0, 0, 6));
            t.MaxWidth = 860;
            t.HorizontalAlignment = HorizontalAlignment.Left;
            return t;
        }

        public static void Boutons(Panel corps, params Button[] boutons)
        {
            var wp = new WrapPanel();
            wp.Margin = new Thickness(0, 4, 0, 0);
            foreach (var b in boutons) { b.Margin = new Thickness(0, 0, 8, 8); wp.Children.Add(b); }
            corps.Children.Add(wp);
        }

        public static TextBlock Sous(string texte, Thickness marge) { return U.Texte(texte, Coul.Texte, Police.Petit, marge); }

        // Partie repliable d'une carte : un titre avec chevron, toute la ligne est cliquable (TitreRepliable).
        // replieeAuDepart : repliée à chaque ouverture de Tweakium, pour garder la carte courte.
        public static StackPanel Repliable(string titre, UIElement contenu, string cle, bool replieeAuDepart)
        {
            var sp = new StackPanel();
            sp.Margin = new Thickness(0, 6, 0, 4);
            if (replieeAuDepart) Repli.Mettre(cle, true);
            Action maj = delegate { contenu.Visibility = Repli.Est(cle) ? Visibility.Collapsed : Visibility.Visible; };
            var t = U.Gras(titre, Coul.Texte, Police.Nom);
            t.TextWrapping = TextWrapping.Wrap;
            var entete = new TitreRepliable(cle, titre, t, maj);
            entete.HorizontalAlignment = HorizontalAlignment.Left;
            sp.Children.Add(entete);
            sp.Children.Add(contenu);
            maj();
            return sp;
        }

        // Puces de choix (même style que les filtres). options : { valeur, libellé, aide? }.
        public static WrapPanel Puces(string groupe, IList<string[]> options, string defaut, Action apres)
        {
            var wp = new WrapPanel();
            wp.Margin = new Thickness(0, 4, 0, 10);
            string nomGroupe = "Puces" + groupe + Guid.NewGuid().ToString("N");
            foreach (var o in options)
            {
                var rb = new RadioButton();
                var st = U.Style("Puce");
                if (st != null) rb.Style = st;
                rb.GroupName = nomGroupe;
                rb.Margin = new Thickness(0, 0, 6, 6);
                rb.Content = o[1];
                rb.Tag = o[0];
                if (o.Length >= 3 && !string.IsNullOrEmpty(o[2])) rb.ToolTip = o[2];
                string v = o[0];
                rb.Checked += delegate { Choix[groupe] = v; if (apres != null) U.Proteger(apres); };
                if (v == defaut) rb.IsChecked = true;
                wp.Children.Add(rb);
            }
            if (!Choix.ContainsKey(groupe) && defaut != null) Choix[groupe] = defaut;
            return wp;
        }
        public static string C(string groupe) { string v; return Choix.TryGetValue(groupe, out v) ? v : null; }

        public static CheckBox Option(string cle, string texte, bool defaut, string aide)
        {
            var cb = new CheckBox();
            cb.Content = U.Texte(texte, Coul.Sous, Police.Petit);
            cb.IsChecked = defaut;
            cb.Margin = new Thickness(0, 4, 0, 4);
            cb.HorizontalAlignment = HorizontalAlignment.Left;
            if (!string.IsNullOrEmpty(aide)) cb.ToolTip = aide;
            if (cle != null) Options[cle] = cb;
            return cb;
        }
        public static bool O(string cle) { CheckBox c; return Options.TryGetValue(cle, out c) && c.IsChecked == true; }

        public static TextBox ChampTexte(string texte, double largeur, string indice)
        {
            var tb = new TextBox();
            var st = U.Style("Recherche");
            if (st != null) tb.Style = st;
            tb.Text = texte ?? "";
            tb.Tag = indice ?? "";
            tb.Width = largeur;
            tb.Height = 32;
            tb.HorizontalAlignment = HorizontalAlignment.Left;
            return tb;
        }

        public static string Telechargements { get { return Tweakium.Telechargements.DossierTelechargements; } }
    }

    // ----- Page Réinstallation -----
    public class PageReinstallation : Page
    {
        public static string FichierDernierIso { get { return Path.Combine(Programme.Dossier, "dernier-iso.txt"); } }
        public const string TitreCle = "Création de la clé USB Windows";   // titre du script de Start-CreationCle (Tweakium.ps1)
        public const string TitreSauvegarde = "Sauvegarde avant formatage";   // titre du script de Start-Sauvegarde (Tweakium.ps1)
        static readonly string[][] Langues =
        {
            new[] { "French", "Français" }, new[] { "French Canadian", "Français (Canada)" }, new[] { "English", "English (US)" }, new[] { "English International", "English (UK)" },
            new[] { "German", "Deutsch" }, new[] { "Spanish", "Español" }, new[] { "Italian", "Italiano" }, new[] { "Portuguese", "Português (Portugal)" },
            new[] { "Brazilian Portuguese", "Português (Brasil)" }, new[] { "Arabic", "العربية" }
        };

        readonly Dictionary<string, CheckBox> casesSauvegarde = new Dictionary<string, CheckBox>();
        StackPanel zoneDisques, zoneClesUsb;
        TextBlock texteTaille, texteIso, texteContenu, texteLangue, texteIsoCle, texteCible, etatIso, etatCle;
        Button boutonCle, boutonIso;
        Deroulant choixLangue;
        List<string> codesLangue = new List<string>();   // codes des langues du menu (null = garder celle de l'ISO)
        // Couleur des étapes et de leurs tâches (téléchargement, sauvegarde, ISO, clé) : celle de la rubrique, une seule pour la page.
        internal const string CouleurEtapes = Teinte.Pervenche;
        StackPanel zoneSauvegarde;
        TextBlock texteSauvegarde, texteTotal;
        CheckBox caseDansIso;        // « La copier aussi dans l'ISO »
        bool? dansIsoChoisi;         // ce que tu as choisi pour cette case (sinon : selon le disque de la sauvegarde)
        string isoLu;                // ISO dont le contenu est affiché
        ContenuIso contenuAffiche;
        string dossierSauvegarde;    // dossier « Sauvegarde-PC-… » proposé à l'étape 3
        int lectureSauvegarde;       // numéro de la dernière lecture (une plus récente remplace l'autre)
        class PartSauvegarde { public string Nom; public string[] Chemins; public long Taille; public CheckBox Case; }
        List<PartSauvegarde> partsSauvegarde = new List<PartSauvegarde>();
        bool exemple;                // captures : un ISO d'exemple est affiché, la vraie lecture attend
        string langueAvantExemple;   // captures : choix de langue remis après l'exemple
        bool langueExemple;          // captures : l'exemple a changé la langue
        TextBox nomVolume, nomCompte;
        string isoChoisi;
        // ISO choisi à la main avec « Choisir un autre ISO » : il sert même pendant un téléchargement de l'étape 1.
        bool isoALaMain;
        // ISO en cours de téléchargement à l'étape 1 (et pas d'ISO choisi à la main) : « Créer l'ISO » et « Créer la clé »
        // attendent la fin, sinon ils prendraient un autre ISO (ou aucun).
        bool AttendTelechargement { get { return Telechargements.EnCours && !isoALaMain; } }
        bool telechargementVu;
        bool calculTaille;
        DispatcherTimer minuteurIso;
        class CleUsb { public int Numero; public string Nom; public long Taille; public string Lettres = ""; }
        List<CleUsb> cles = new List<CleUsb>();
        // Une étape réussie fait descendre la page jusqu'à la suivante (Enchainement.cs).
        public Enchainement Enchaine;
        Button boutonDemarrer;       // étape 5 : « Redémarrer sur la clé »
        TextBlock texteMenu;         // étape 5 : touche du menu de démarrage de ce PC

        public PageReinstallation()
        {
            Cle = "Réinstallation"; Titre = "Réinstallation"; Glyphe = "E777";
            SousTitre = "Réinstaller Windows proprement, étape par étape. Rien n'est effacé sans que tu le confirmes.";
        }

        protected override void Remplir()
        {
            StackPanel corps;
            // 1. ISO : massgrave.dev par défaut (choix de l'auteur) ; la source Microsoft est repliée dessous.
            string langue = LangueParDefaut();
            var e1 = Etapes.Etape(1, Couleur, "Télécharger Windows", "Choisis l'édition et la langue. L'ISO se télécharge pendant que tu fais l'étape 2.", "Windows 11 et Windows 10 viennent directement de Microsoft (lien officiel obtenu avec Fido), sans clic ni page à ouvrir.\nLes LTSC 2024 ne sont pas proposés au public par Microsoft : massgrave.dev liste les fichiers Microsoft, hébergés chez des tiers. Leur empreinte officielle est connue pour toutes les langues : Tweakium les prend directement sur des copies d'archive.org, plusieurs serveurs à la fois, et ne les garde que si leur SHA-256 est celui de Microsoft. Si aucune copie ne répond, la page de l'hébergeur s'ouvre dans une fenêtre de Tweakium, pubs bloquées : tu cliques sur le bouton de téléchargement et le fichier arrive directement dans le bon dossier.\nSi un disque de sauvegarde est choisi à l'étape 2, l'ISO va dans son dossier ISO ; sinon dans Téléchargements. La progression s'affiche sous le bouton.", out corps);
            corps.Children.Add(Etapes.Sous("Édition", new Thickness(0, 4, 0, 0)));
            corps.Children.Add(Etapes.Puces("ProduitMG", new[] { new[] { "W11", "Windows 11 grand public" }, new[] { "LTSC", "Windows 11 Entreprise LTSC 2024" }, new[] { "IOTLTSC", "Windows 11 IoT Entreprise LTSC 2024", "En anglais seulement : l'étape 3 y ajoute ta langue." }, new[] { "W10", "Windows 10 22H2" } }, "W11", null));
            // Langue de l'ISO : seulement celles où l'édition existe (IoT LTSC : l'anglais seul), celle de ce PC d'office.
            // Les puces se refont quand l'édition change (MajLanguesIso).
            var pucesEdition = corps.Children[corps.Children.Count - 1] as Panel;
            corps.Children.Add(Etapes.Sous("Langue", new Thickness(0)));
            zoneLangueIso = new StackPanel();
            corps.Children.Add(zoneLangueIso);
            MajLanguesIso();
            if (pucesEdition != null) foreach (var rb in pucesEdition.Children.OfType<RadioButton>()) rb.Checked += delegate { MajLanguesIso(); };
            Etapes.Boutons(corps,
                Etapes.Principal("Télécharger l'ISO", TelechargerMassgrave, "E896", Couleur),
                U.Bouton("Quelle version choisir ?", MontrerEditions, null, "E897"),
                U.Bouton("Page massgrave.dev", delegate { var p = Cat.Massgrave.FirstOrDefault(m => m.Cle == Etapes.C("ProduitMG")); if (p != null) U.Lien(p.Page); }, null, "E8A7"));
            // Barre du téléchargement (pourcentage, Mo, vitesse, temps restant, « Arrêter »), ici et dans le menu de gauche.
            corps.Children.Add(Progression.Zone(Tweakium.Telechargements.CleOperation));
            // Replié : l'ISO officiel, directement chez Microsoft.
            var ms = new StackPanel();
            ms.Margin = new Thickness(30, 0, 0, 0);
            ms.Children.Add(Etapes.Note("L'ISO officiel, depuis les serveurs de Microsoft (méthode Fido, de l'auteur de Rufus). Grand public seulement : Famille, Pro, Éducation…"));
            ms.Children.Add(Etapes.Puces("Windows", new[] { new[] { "11", "Windows 11 (dernière version)" }, new[] { "10", "Windows 10 22H2" } }, "11", null));
            ms.Children.Add(Etapes.Puces("LangueMS", Langues, langue, null));
            Etapes.Boutons(ms,
                U.Bouton("Télécharger chez Microsoft", TelechargerMicrosoft, null, "E896"),
                U.Bouton("Page Microsoft", delegate { U.Lien("https://www.microsoft.com/fr-fr/software-download/windows" + Etapes.C("Windows")); }, null, "E8A7"),
                U.Bouton("Évaluation Entreprise LTSC", delegate { U.Lien("https://www.microsoft.com/fr-fr/evalcenter/download-windows-11-enterprise"); }, null, "E8A7"));
            corps.Children.Add(Etapes.Repliable("Autre source : directement chez Microsoft", ms, Repli.Cle(Cle, "Source Microsoft"), true));
            Liste.Children.Add(e1);
            cartes["1"] = e1;

            // 2. Sauvegarde (pendant que l'ISO se télécharge)
            var e2 = Etapes.Etape(2, Couleur, "Sauvegarder tes fichiers", "Une copie sur un autre disque : le formatage efface tout le disque de Windows.", "Rien n'est supprimé : c'est une copie. Tu peux la lancer pendant que l'ISO se télécharge.\nElle reste sur ce disque : Tweakium la remet depuis lui après l'installation (étape 3).\nLa liste des applis sert à les réinstaller d'un coup avec winget.\nLes caches et les dossiers node_modules des projets JavaScript (refaits par npm install) ne sont pas copiés.", out corps);
            corps.Children.Add(Etapes.Sous("Sur quel disque", new Thickness(0, 4, 0, 0)));
            zoneDisques = new StackPanel();
            zoneDisques.Children.Add(U.Texte("Recherche des disques…", Coul.Discret, Police.Petit, new Thickness(0, 4, 0, 10)));
            corps.Children.Add(zoneDisques);
            corps.Children.Add(Etapes.Sous("Quoi sauvegarder", new Thickness(0, 4, 0, 4)));
            foreach (var x in Cat.ElementsSauvegarde)
            {
                var cb = Etapes.Option(null, x.Nom, x.Defaut, x.Chemin);
                casesSauvegarde[x.Cle] = cb;
                corps.Children.Add(cb);
            }
            foreach (var x in new[] { new object[] { "_Applis", "Liste de tes applis (pour les réinstaller avec winget)", true }, new object[] { "_Pilotes", "Pilotes installés", true }, new object[] { "_Wifi", "Réseaux Wi-Fi (mots de passe en clair)", false } })
            {
                var cb = Etapes.Option(null, (string)x[1], (bool)x[2], null);
                casesSauvegarde[(string)x[0]] = cb;
                corps.Children.Add(cb);
            }
            texteTaille = Etapes.Note("Clique « Estimer la taille » pour savoir si ça rentre.");
            texteTaille.Margin = new Thickness(0, 8, 0, 8);
            corps.Children.Add(texteTaille);
            Etapes.Boutons(corps, Etapes.Principal("Lancer la sauvegarde", Sauvegarder, "E8F7", Couleur), U.Bouton("Estimer la taille", EstimerTaille, null, "E9D9"), U.Bouton("Actualiser les disques", delegate { ListerDisques(false); }, null, "E72C"));
            corps.Children.Add(Progression.Zone(TitreSauvegarde));
            Liste.Children.Add(e2);
            cartes["2"] = e2;

            // 3. Créer ton ISO : ce qui part avec Windows, mis d'un coup dans un nouvel ISO (IsoTweakium.cs) et sur la clé de l'étape 4.
            var e3 = Etapes.Etape(3, Couleur, "Créer ton ISO", "Ta langue et Tweakium dans un nouvel ISO. Ta sauvegarde revient toute seule.", "Le nouvel ISO « …-Tweakium.iso » est écrit à côté de l'original, qui est gardé : il faut autant de place libre que sa taille.\nTa langue : Tweakium prend seulement ses fichiers dans le pack de langues officiel de Microsoft (environ 100 Mo, pas les 5,8 Go du pack entier) et les met dans l'ISO. Windows l'ajoute pendant son installation (environ 2 minutes de plus) et la met par défaut. Les écrans de l'installation restent dans la langue de l'ISO.\nTa sauvegarde : elle reste sur son disque et Tweakium la remet depuis lui à ta première session. Coche « La copier aussi dans l'ISO » si ce disque sera effacé ou débranché.\nLe nouvel ISO sert aussi pour Rufus, Ventoy, une machine virtuelle ou un DVD.", out corps);
            corps.Children.Add(Etapes.Section("ISO de départ"));
            texteIso = U.Gras("", Coul.Texte, Police.Nom);
            texteIso.HorizontalAlignment = HorizontalAlignment.Left;
            corps.Children.Add(texteIso);
            texteContenu = Etapes.Note("");
            corps.Children.Add(texteContenu);
            Etapes.Boutons(corps,
                U.Bouton("Choisir un autre ISO", ChoisirIso, null, "E8E5"),
                U.Bouton("Empreinte SHA-256", delegate
                {
                    string i = IsoTweakium.Origine(IsoPourCle());
                    if (i != null) U.FenetrePS("Empreinte de l'ISO", "Write-Host 'Calcul en cours...'; Write-Host (Get-FileHash -Algorithm SHA256 -LiteralPath " + U.PSChaine(i) + ").Hash -ForegroundColor Green", true);
                    else Journal.Ecrire("Aucun ISO trouvé.", "Attention");
                }, null, "E8D7"));
            // Langue de Windows : celle de ce PC par défaut. Si l'ISO ne l'a pas, elle est ajoutée dans son image (PackLangue.cs).
            corps.Children.Add(Etapes.Section("Langue de Windows"));
            choixLangue = new Deroulant(300);
            choixLangue.Bouton.HorizontalAlignment = HorizontalAlignment.Left;
            choixLangue.Bouton.Margin = new Thickness(0, 0, 0, 6);
            choixLangue.Choisi = delegate (int k)
            {
                Etapes.Choix["LangueAjout"] = k >= 0 && k < codesLangue.Count ? codesLangue[k] ?? "" : "";
                PoserLangue();
                AfficherLangue();
            };
            RemplirLangues();
            corps.Children.Add(choixLangue.Bouton);
            texteLangue = Etapes.Note("");
            corps.Children.Add(texteLangue);
            corps.Children.Add(Etapes.Section("Avec Windows"));
            CleReglee.Options(corps);   // Tweakium et ton profil, pilotes réseau (CleReglee.cs, CleProfil.cs)
            // Ta sauvegarde (étape 2) : elle reste sur son disque, et Tweakium la remet depuis lui à ta première session (rien à
            // recopier : c'est le plus rapide). Copiée dans l'ISO seulement si ce disque risque d'être effacé, ou si tu le demandes.
            corps.Children.Add(Etapes.Section("Ta sauvegarde"));
            texteSauvegarde = Etapes.Note("");
            corps.Children.Add(texteSauvegarde);
            caseDansIso = Etapes.Option(null, "La copier aussi dans l'ISO (plus long : seulement si ce disque sera effacé ou débranché)", false, null);
            caseDansIso.Visibility = Visibility.Collapsed;
            caseDansIso.Click += delegate { dansIsoChoisi = caseDansIso.IsChecked == true; MajDansIso(); };
            corps.Children.Add(caseDansIso);
            zoneSauvegarde = new StackPanel();
            zoneSauvegarde.Margin = new Thickness(28, 0, 0, 0);
            corps.Children.Add(zoneSauvegarde);
            texteTotal = Etapes.Note("");
            texteTotal.Margin = new Thickness(0, 4, 0, 6);
            texteTotal.Visibility = Visibility.Collapsed;
            corps.Children.Add(texteTotal);
            Etapes.Boutons(corps,
                U.Bouton("Choisir une autre sauvegarde", ChoisirSauvegarde, null, "E8B7"),
                U.Bouton("Actualiser", delegate { LireSauvegarde(dossierSauvegarde); }, null, "E72C"));
            // Réponses d'installation (autounattend.xml), repliées : les valeurs par défaut conviennent à presque tout le monde.
            var rep = new StackPanel();
            rep.Margin = new Thickness(30, 0, 0, 0);
            rep.Children.Add(Etapes.Option("SansTpm", "Supprimer l'exigence de TPM 2.0, Secure Boot et 4 Go de RAM", true, null));
            rep.Children.Add(Etapes.Option("SansCompteMS", "Supprimer l'exigence d'un compte Microsoft en ligne", true, null));
            var ligneCompte = new WrapPanel();
            ligneCompte.Children.Add(Etapes.Option("CompteLocal", "Créer un compte local nommé", true, "Compte administrateur sans mot de passe : Windows te demandera d'en choisir un à la 2e ouverture de session."));
            nomCompte = Etapes.ChampTexte(Environment.UserName, 150, "");
            nomCompte.Height = 30;
            nomCompte.Margin = new Thickness(8, 0, 0, 0);
            ligneCompte.Children.Add(nomCompte);
            rep.Children.Add(ligneCompte);
            rep.Children.Add(Etapes.Option("Region", "Mêmes clavier, région et fuseau horaire que ce PC", true, null));
            rep.Children.Add(Etapes.Option("SansCollecte", "Désactiver les questions de collecte de données", true, null));
            rep.Children.Add(Etapes.Option("SansBitLocker", "Désactiver le chiffrement BitLocker automatique", true, null));
            Etapes.Boutons(rep, U.Bouton("Enregistrer seulement autounattend.xml", delegate
            {
                Moteur.Appeler("Save-XmlInstallation", Moteur.P("OptionsXml", OptionsXml(), "CompteSaisi", nomCompte.Text), delegate (List<object> r)
                {
                    string f = r.Count > 0 && r[r.Count - 1] != null ? r[r.Count - 1].ToString() : null;
                    if (f == null) return;
                    U.Lancer("explorer.exe", "/select,\"" + f + "\"");
                    Journal.Ecrire("Fichier de réponses enregistré : " + f, "OK");
                }, false);
            }, null, "E74E"));
            var repli = Etapes.Repliable("Installation sans questions : compte local, sans TPM, sans compte Microsoft…", rep, Repli.Cle(Cle, "Réponses d'installation"), true);
            repli.Margin = new Thickness(0, 10, 0, 4);
            corps.Children.Add(repli);
            boutonIso = Etapes.Principal("Créer l'ISO", delegate { IsoTweakium.Proposer(IsoTweakium.Origine(IsoPourCle())); }, "E7B8", Couleur);
            Etapes.Boutons(corps, boutonIso);
            etatIso = Etapes.Note("");
            etatIso.Foreground = Coul.P(Coul.Orange);
            etatIso.Visibility = Visibility.Collapsed;
            corps.Children.Add(etatIso);
            corps.Children.Add(Progression.Zone(IsoTweakium.Titre));
            Liste.Children.Add(e3);
            cartes["3"] = e3;
            IsoTweakium.Brancher(e3, OptionsXml, delegate { return nomCompte.Text; }, Choix, delegate (string f) { isoChoisi = f; MajIso(); if (Enchaine != null) Enchaine.Faite(3); });

            // 4. Clé USB : créée par l'outil lui-même, avec les options de Rufus (repliées), et l'ISO de l'étape 3.
            var e4 = Etapes.Etape(4, Couleur, "Créer la clé USB", "Choisis la clé : Tweakium te demande une seule fois avant de l'effacer, en te montrant son nom et sa lettre.", "Comme Rufus, mais dans Tweakium, avec les mêmes options : schéma de partition, système de fichiers, Windows To Go. Les options par défaut conviennent à presque tous les PC.", out corps);
            corps.Children.Add(Etapes.Sous("Clé USB", new Thickness(0, 4, 0, 0)));
            zoneClesUsb = new StackPanel();
            corps.Children.Add(zoneClesUsb);
            texteIsoCle = Etapes.Note("");
            texteIsoCle.Margin = new Thickness(0, 6, 0, 4);
            corps.Children.Add(texteIsoCle);

            // Deux colonnes qui passent l'une sous l'autre quand la fenêtre est étroite.
            var grilleOpt = new WrapPanel();
            grilleOpt.Margin = new Thickness(30, 0, 0, 0);
            var gauche = new StackPanel(); gauche.Margin = new Thickness(0, 0, 24, 0); gauche.Width = 360;
            var droite = new StackPanel(); droite.Width = 460;
            gauche.Children.Add(Etapes.Sous("Type d'image", new Thickness(0, 8, 0, 0)));
            gauche.Children.Add(Etapes.Puces("Mode", new[] { new[] { "Standard", "Installation standard" }, new[] { "WTG", "Windows To Go", "Windows installé sur la clé, qui démarre depuis elle sur n'importe quel PC." } }, "Standard", MajCible));
            gauche.Children.Add(Etapes.Sous("Schéma de partition", new Thickness(0, 2, 0, 0)));
            gauche.Children.Add(Etapes.Puces("Schema", new[] { new[] { "GPT", "GPT" }, new[] { "MBR", "MBR" } }, "GPT", MajCible));
            gauche.Children.Add(Etapes.Sous("Système de fichiers", new Thickness(0, 2, 0, 0)));
            gauche.Children.Add(Etapes.Puces("Fs", new[] { new[] { "FAT32", "FAT32", "Démarre partout. L'image de plus de 4 Go est découpée automatiquement." }, new[] { "NTFS", "NTFS", "Pas de limite de 4 Go. Ajoute la petite partition UEFI:NTFS de Rufus." } }, "FAT32", MajCible));
            gauche.Children.Add(Etapes.Sous("Taille d'unité d'allocation", new Thickness(0, 2, 0, 0)));
            gauche.Children.Add(Etapes.Puces("Cluster", new[] { new[] { "0", "Par défaut" }, new[] { "4096", "4 Ko" }, new[] { "8192", "8 Ko" }, new[] { "16384", "16 Ko" }, new[] { "32768", "32 Ko" }, new[] { "65536", "64 Ko" } }, "0", null));
            gauche.Children.Add(Etapes.Sous("Nom de volume", new Thickness(0, 2, 0, 4)));
            nomVolume = Etapes.ChampTexte("WINSTALL", 220, "");
            gauche.Children.Add(nomVolume);
            texteCible = U.Texte("", Coul.Discret, Police.Petit, new Thickness(0, 8, 0, 0));
            gauche.Children.Add(texteCible);

            droite.Children.Add(Etapes.Sous("Formatage", new Thickness(0, 8, 0, 2)));
            droite.Children.Add(Etapes.Option("Rapide", "Formatage rapide", true, "Éteint = formatage complet (plus lent, réécrit toute la clé)."));
            droite.Children.Add(Etapes.Option("LabelEtendu", "Créer un nom étendu et une icône (autorun.inf)", true, null));
            droite.Children.Add(Etapes.Option("BlocsDefectueux", "Vérifier les blocs défectueux (long)", false, "Écrit un motif sur toute la clé puis le relit, comme Rufus. Compte plusieurs minutes par Go."));
            droite.Children.Add(Etapes.Puces("Passes", new[] { new[] { "1", "1 passage" }, new[] { "2", "2 passages" }, new[] { "4", "4 passages" } }, "1", null));
            droite.Children.Add(Etapes.Option("WtgSansDisques", "Windows To Go : empêcher l'accès aux disques internes", true, "Évite que Windows To Go modifie les disques du PC sur lequel tu le démarres."));
            grilleOpt.Children.Add(gauche);
            grilleOpt.Children.Add(droite);
            var repliCle = Etapes.Repliable("Options de la clé (comme Rufus) : GPT, FAT32, Windows To Go…", grilleOpt, Repli.Cle(Cle, "Options de la clé"), true);
            repliCle.Margin = new Thickness(0, 4, 0, 4);
            corps.Children.Add(repliCle);
            MajCible();
            boutonCle = Etapes.Principal("Créer la clé", CreerCle, "E88E", Couleur);
            Button rufus = null;
            rufus = U.Bouton("Rufus (secours)", delegate
            {
                // Un clic à la fois : Rufus met du temps à s'afficher (il lit les disques au démarrage).
                rufus.IsEnabled = false;
                Moteur.Appeler("Start-Rufus", null);
                var m = new DispatcherTimer();
                m.Interval = TimeSpan.FromSeconds(8);
                m.Tick += delegate { m.Stop(); rufus.IsEnabled = true; };
                m.Start();
            }, null, "E768");
            Etapes.Boutons(corps, boutonCle, U.Bouton("Actualiser", delegate { ListerClesUsb(false); isoLu = null; MajIso(); }, null, "E72C"), rufus);
            etatCle = Etapes.Note("");
            etatCle.Foreground = Coul.P(Coul.Orange);
            etatCle.Visibility = Visibility.Collapsed;
            corps.Children.Add(etatCle);
            corps.Children.Add(Progression.Zone(TitreCle));
            // Pendant que l'ISO se prépare, qu'une clé se crée ou que l'ISO est lu, les boutons qui les croiseraient sont grisés.
            Silencieux.Occupation += delegate { MajBoutons(); };
            IsoTweakium.EtatChange += MajBoutons;
            MajBoutons();
            Liste.Children.Add(e4);
            cartes["4"] = e4;

            // 5. Démarrer sur la clé : le PC redémarre une seule fois dessus (DemarrageCle.cs), sans passer par le BIOS.
            var e5 = Etapes.Etape(5, Couleur, "Démarrer sur la clé", "Le PC redémarre une seule fois sur la clé, et l'installation de Windows commence.", "Tweakium demande au PC de démarrer une fois sur la clé, comme le menu de démarrage du BIOS : l'ordre habituel revient tout seul ensuite. Laisse la clé branchée.\nSi le PC ne voit pas encore la clé (souvent quand elle a été branchée après l'allumage), Tweakium te propose d'ouvrir le BIOS/UEFI pour la choisir.", out corps);
            boutonDemarrer = Etapes.Principal("Redémarrer sur la clé", RedemarrerSurCle, "E7E8", Couleur);
            var bios = U.Bouton("Ouvrir le BIOS/UEFI", delegate
            {
                string coupe = Progression.Actives ? "\n\n" + DemarrageCle.Coupure : "";
                if (!U.Oui("Redémarrer dans le BIOS/UEFI ?\n\nLe PC redémarre tout de suite dans les réglages de sa carte mère : choisis la clé dans le menu de démarrage (« Boot Override », « Boot Menu »…). Enregistre ton travail avant." + coupe)) return;
                if (Programme.Simulation) { Journal.Ecrire("(simulation) Le PC n'est pas redémarré.", "Attention"); return; }
                U.Lancer(Path.Combine(Environment.SystemDirectory, "shutdown.exe"), "/r /fw /t 0");
            }, null, "E713");
            bios.Visibility = DemarrageCle.Uefi ? Visibility.Visible : Visibility.Collapsed;   // ancien BIOS : Windows ne sait pas l'ouvrir
            Etapes.Boutons(corps, boutonDemarrer, bios);
            texteMenu = Etapes.Note("");
            corps.Children.Add(texteMenu);
            string[] menuDemarrage = null;
            U.Fond(delegate { menuDemarrage = DemarrageCle.MenuDemarrage(); }, delegate { texteMenu.Text = DemarrageCle.TexteMenu(menuDemarrage); });
            Liste.Children.Add(e5);
            cartes["5"] = e5;

            // 6. La suite se fait après l'installation (profil, activation, sauvegarde) : page Après réinstallation.
            var e6 = Etapes.Etape(6, Couleur, "Après l'installation", "La page Après réinstallation te guide : ton profil, l'activation, ta sauvegarde.", null, out corps);
            Etapes.Boutons(corps, Etapes.Principal("Ouvrir Après réinstallation", delegate { FenetrePrincipale.Instance.Montrer("Après réinstallation"); }, "E72A", Couleur));
            Liste.Children.Add(e6);
            cartes["6"] = e6;

            // Chaque étape réussie fait descendre la page jusqu'à la suivante, qui s'allume de sa couleur. L'ISO se télécharge
            // pendant que tu sauvegardes : la page descend dès qu'il arrive vraiment, sans attendre la fin.
            Enchaine = new Enchainement(this);
            Enchaine.Etape(1, e1, Couleur); Enchaine.Etape(2, e2, Couleur); Enchaine.Etape(3, e3, Couleur); Enchaine.Etape(4, e4, Couleur); Enchaine.Etape(5, e5, Couleur); Enchaine.Etape(6, e6, Couleur);
            Enchaine.ApresDebut(Tweakium.Telechargements.CleOperation, 1);
            Enchaine.ApresFin(TitreSauvegarde, 2);
            Enchaine.ApresFin(TitreCle, 4);   // l'étape 3 (l'ISO) : quand le nouvel ISO existe vraiment (IsoTweakium, ci-dessus)

            // Réinitialiser sans clé USB
            var e7 = Etapes.Carte("E777", Coul.Rouge, "Autre solution : réinitialiser ce PC", "Windows peut se réinstaller seul, sans clé USB. Sauvegarde d'abord (étape 2).", "Paramètres > Système > Récupération > Réinitialiser ce PC, avec « Téléchargement dans le cloud ».", out corps);
            Etapes.Boutons(corps, U.Bouton("Ouvrir Récupération", delegate { U.Lancer("ms-settings:recovery", null); }, null, "E8A7"));
            Liste.Children.Add(e7);

            // ISO téléchargé par l'outil : il devient tout de suite celui de l'étape 3 (« Créer ton ISO »), puis de la clé.
            Telechargements.IsoPret += delegate (string chemin) { isoChoisi = chemin; isoALaMain = false; MajIso(); MajBoutons(); };
            // Début et fin d'un téléchargement : les boutons des étapes 3 et 4 attendent puis reviennent.
            Telechargements.Avancement += delegate (string texte)
            {
                if (Telechargements.EnCours == telechargementVu) return;
                telechargementVu = Telechargements.EnCours;
                MajIso();
                MajBoutons();
            };
            // Lectures lentes (disques, clés USB, ISO) : en arrière-plan.
            ListerDisques(false);
            ListerClesUsb(false);
            MajIso();
            LireSauvegarde(null);
            // L'ISO en cours de téléchargement est repéré dès qu'il est prêt (pas quand la fenêtre est réduite).
            minuteurIso = new DispatcherTimer();
            minuteurIso.Interval = TimeSpan.FromSeconds(3);
            minuteurIso.Tick += delegate
            {
                if (Grille.Visibility != Visibility.Visible) return;
                var w = U.Fenetre;
                if (w != null && w.WindowState == WindowState.Minimized) return;
                MajIso();
            };
            minuteurIso.Start();
        }

        // Position d'une étape (« 2 », « 3 », « 4 ») dans la page, pour les captures d'écran ; -1 si elle n'existe pas.
        readonly Dictionary<string, FrameworkElement> cartes = new Dictionary<string, FrameworkElement>();
        public double PositionSection(string t)
        {
            FrameworkElement e;
            if (Liste == null || t == null || !cartes.TryGetValue(t, out e)) return -1;
            try { return Math.Max(0, e.TranslatePoint(new Point(0, 0), Liste).Y - 10); } catch { return -1; }
        }

        void MajBoutons()
        {
            if (boutonCle == null || boutonIso == null) return;
            bool iso = IsoTweakium.EnCours || Silencieux.EnCours(IsoTweakium.Titre);
            bool cle = Silencieux.EnCours(TitreCle);
            bool lecture = ContenuIso.LectureEnCours;
            bool attente = AttendTelechargement;
            boutonCle.IsEnabled = !iso && !cle && !lecture && !attente;
            boutonIso.IsEnabled = !iso && !cle && !lecture && !attente;
            Libelle(boutonCle, cle ? "Clé en cours de création…" : iso ? "ISO en préparation…" : attente ? "ISO en téléchargement…" : "Créer la clé");
            Libelle(boutonIso, iso ? "ISO en préparation…" : lecture ? "Lecture de l'ISO…" : attente ? "ISO en téléchargement…" : "Créer l'ISO");
            string ti = iso ? "L'ISO se prépare : suis-le dans le journal en bas. « Créer la clé » revient tout seul à la fin."
                      : cle ? "Une clé est en cours de création : attends la fin pour refaire l'ISO."
                      : attente ? "L'ISO se télécharge encore (étape 1) : « Créer l'ISO » revient tout seul à la fin. Tu peux aussi choisir un autre ISO." : "";
            string tc = iso ? "L'ISO de l'étape 3 se prépare : la clé le prendra une fois prêt. « Créer la clé » revient tout seul à la fin."
                      : cle ? "La clé est en cours de création : suis-la dans le journal en bas."
                      : attente ? "L'ISO se télécharge encore (étape 1) : « Créer la clé » revient tout seul à la fin." : "";
            etatIso.Text = L.T(ti);
            etatIso.Visibility = ti.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            etatCle.Text = L.T(tc);
            etatCle.Visibility = tc.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        // Étape 5 : la clé choisie à l'étape 4 (ou la seule branchée) ; son entrée de démarrage est cherchée en arrière-plan.
        void RedemarrerSurCle()
        {
            string choisi = Etapes.C("Usb");
            var cle = cles.FirstOrDefault(c => c.Numero.ToString() == choisi) ?? (cles.Count == 1 ? cles[0] : null);
            if (cle == null)
            {
                U.Question(cles.Count == 0 ? "Aucune clé USB branchée.\n\nBranche la clé créée à l'étape 4, puis clique « Actualiser » dans l'étape 4."
                                           : "Choisis d'abord la clé à l'étape 4.", "Tweakium", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            boutonDemarrer.IsEnabled = false;
            Libelle(boutonDemarrer, "Recherche de la clé…");
            bool uefi = false;
            DemarrageCle.Entree trouvee = null;
            string[] menu = null;
            int numero = cle.Numero;
            string nom = cle.Nom;
            U.Fond(delegate
            {
                uefi = DemarrageCle.Uefi;
                menu = DemarrageCle.MenuDemarrage();
                if (uefi) trouvee = DemarrageCle.Trouver(DemarrageCle.Entrees(), nom, DemarrageCle.Volumes(numero));
            }, delegate
            {
                boutonDemarrer.IsEnabled = true;
                Libelle(boutonDemarrer, "Redémarrer sur la clé");
                Programme.Trace("Démarrer sur la clé : " + nom + " (disque " + numero + "), " + (uefi ? "UEFI" : "BIOS") + ", entrée " + (trouvee != null ? trouvee.Id + " " + trouvee.Description : "introuvable"));
                DemarrageCle.Proposer(nom + (cle.Lettres.Length > 0 ? " (" + cle.Lettres + ")" : ""), uefi, trouvee, menu);
            });
        }

        // Change le texte d'un bouton fait par U.Bouton (icône + texte).
        static void Libelle(Button b, string texte)
        {
            var sp = b.Content as StackPanel;
            var tb = sp != null && sp.Children.Count > 1 ? sp.Children[1] as TextBlock : null;
            if (tb != null) tb.Text = L.T(texte); else b.Content = L.T(texte);
            System.Windows.Automation.AutomationProperties.SetName(b, L.T(texte));
        }

        // « Quelle version choisir ? » : les éditions proposées à l'étape 1, comparées ligne par ligne, et celle que Tweakium
        // conseille selon l'usage. Faits vérifiés le 05/12/2026 : TPM et Secure Boot facultatifs sur IoT (configuration
        // minimale de Microsoft) ; Store remis par wsreset -i (action de la page Outils) ; en jeu, des mesures indépendantes
        // Pro / LTSC donnent les mêmes images par seconde à quelques pour cent près : le gain vient de ce qui ne tourne plus
        // en fond. Jamais un mot sur l'activation : la licence de chacun le regarde.
        public static ContenuBoite Editions()
        {
            var c = new ContenuBoite();
            c.Barre = "Tweakium : réinstallation";
            c.Glyphe = "E897";
            c.Couleur = Coul.Accent;
            c.Largeur = 900;
            c.Titre = "Quelle version de Windows choisir ?";
            c.Intro = "Toutes sont de vrais Windows de Microsoft. Pour jouer et pour la plupart des PC, Tweakium conseille IoT LTSC 2024.";
            c.Extra = TableauEditions();
            c.Choix.Add(new Choix("Fermer", MessageBoxResult.Cancel));
            c.Choix.Add(new Choix("Choisir IoT LTSC 2024", MessageBoxResult.Yes) { Principal = true, Glyphe = "E73E" });
            c.SiFerme = MessageBoxResult.Cancel;
            return c;
        }

        // Colonnes : IoT LTSC (conseillée), grand public, Entreprise LTSC, Windows 10. Mêmes noms que les puces de l'étape 1.
        static readonly string[] NomsEditions = { "Windows 11 IoT Entreprise LTSC 2024", "Windows 11 grand public", "Windows 11 Entreprise LTSC 2024", "Windows 10 22H2" };
        static readonly string[][] LignesEditions =
        {
            new[] { "Pour qui", "Jouer, un PC rapide, un PC sans puce TPM", "Le Game Pass et le Store sans rien ajouter", "Une entreprise avec une licence en volume", "Personne : il n'est plus corrigé" },
            new[] { "Applis incluses", "Ni Store, ni Copilot, ni widgets, ni pubs", "Store, Xbox, Copilot, widgets, applis ajoutées", "Les mêmes qu'IoT LTSC", "Store, Xbox, applis ajoutées" },
            new[] { "Mises à jour", "Correctifs seulement, jusqu'en octobre 2034", "Correctifs et une grande mise à jour par an", "Correctifs seulement, jusqu'en octobre 2029", "Plus aucune depuis octobre 2026" },
            new[] { "Store et Game Pass", "Absents, remis en un clic (page Outils)", "Inclus d'office", "Absents, remis en un clic (page Outils)", "Inclus d'office" },
            new[] { "Langues de l'ISO", "Anglais : l'étape 3 ajoute ta langue", "Toutes les langues", "Presque toutes les langues", "Toutes les langues" },
            new[] { "TPM, Secure Boot", "Facultatifs", "Exigés", "Exigés", "Facultatifs" },
            new[] { "Licence", "Vendue avec des appareils, par leurs fabricants", "En vente partout, souvent déjà liée à ton PC", "Vendue aux entreprises (contrat en volume)", "Plus vendue par Microsoft" }
        };

        // Tableau des éditions : une ligne par question, la colonne conseillée encadrée de la couleur de la page (bord 2 px,
        // fond teinté) avec le badge plein « Recommandé ». Puis la note honnête sur les jeux.
        static FrameworkElement TableauEditions()
        {
            string coul = CouleurEtapes;
            int n = LignesEditions.Length;
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });
            for (int k = 0; k < NomsEditions.Length; k++) g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            for (int i = 0; i <= n; i++) g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Filets entre les lignes (dessous), puis le cadre de la colonne conseillée.
            for (int i = 1; i <= n; i++)
            {
                var filet = new Border();
                filet.BorderThickness = new Thickness(0, 1, 0, 0);
                filet.BorderBrush = Coul.P(Coul.Bord);
                Grid.SetRow(filet, i);
                Grid.SetColumnSpan(filet, NomsEditions.Length + 1);
                g.Children.Add(filet);
            }
            var cadre = new Border();
            cadre.CornerRadius = new CornerRadius(12);
            cadre.BorderThickness = new Thickness(2);
            cadre.BorderBrush = Coul.P(coul);
            cadre.Background = Coul.PA(coul, Apparence.Clair ? 0x24 : 0x14);
            Grid.SetColumn(cadre, 1);
            Grid.SetRowSpan(cadre, n + 1);
            g.Children.Add(cadre);

            // En-têtes : nom de chaque édition. Le badge de la conseillée est posé à cheval sur le haut de son cadre.
            for (int k = 0; k < NomsEditions.Length; k++)
            {
                var nom = U.Gras(NomsEditions[k], Coul.Texte, Police.Nom);
                nom.LineHeight = 19;
                nom.Margin = new Thickness(12, 18, 12, 8);
                nom.VerticalAlignment = VerticalAlignment.Bottom;
                Grid.SetColumn(nom, k + 1);
                g.Children.Add(nom);
            }
            var badge = BadgeRecommande(coul);
            badge.VerticalAlignment = VerticalAlignment.Top;
            badge.Margin = new Thickness(12, -10, 0, 0);
            Grid.SetColumn(badge, 1);
            g.Children.Add(badge);
            // Lignes : la question à gauche, une réponse par édition.
            for (int i = 0; i < n; i++)
            {
                var l = LignesEditions[i];
                var q = U.Gras(l[0], Coul.Sous, Police.Petit);
                q.Margin = new Thickness(0, 6, 8, 6);
                q.LineHeight = 17;
                Grid.SetRow(q, i + 1);
                g.Children.Add(q);
                for (int k = 1; k < l.Length; k++)
                {
                    var t = U.Texte(l[k], k == 1 ? Coul.Texte : Coul.Neutre, Police.Corps);
                    t.Margin = new Thickness(12, 5, 12, 5);
                    t.LineHeight = 18;
                    Grid.SetRow(t, i + 1);
                    Grid.SetColumn(t, k);
                    g.Children.Add(t);
                }
            }

            var zone = new StackPanel();
            zone.Margin = new Thickness(0, 22, 0, 0);
            zone.Children.Add(g);
            var note = U.Grille("Auto", "*");
            note.Margin = new Thickness(0, 10, 0, 0);
            var gl = U.Glyphe("E946", Police.Petit, Coul.Discret);
            gl.VerticalAlignment = VerticalAlignment.Top;
            gl.Margin = new Thickness(0, 4, 10, 0);
            var nt = U.Texte("En jeu, les images par seconde changent peu d'une version à l'autre : le gain d'IoT LTSC, c'est un Windows plus léger et plus calme.", Coul.Sous, Police.Corps);
            nt.LineHeight = 19.5;
            U.Cellule(note, gl, 0);
            U.Cellule(note, nt, 1);
            zone.Children.Add(note);
            return zone;
        }

        // Badge plein de la couleur de la page, étoile et texte en encre : le même dans tous les thèmes (comme les carrés de
        // rubrique). Coins de 6 px : jamais de pilule.
        static Border BadgeRecommande(string coul)
        {
            var badge = new Border();
            badge.CornerRadius = new CornerRadius(6);
            badge.Padding = new Thickness(8, 2, 10, 2);
            badge.HorizontalAlignment = HorizontalAlignment.Left;
            badge.Background = Coul.Fixe(coul);
            var bl = U.Pile(Orientation.Horizontal);
            var etoile = U.Glyphe("E735", Police.Petit, null);
            etoile.Foreground = Coul.Fixe(Coul.Encre);
            etoile.Margin = new Thickness(0, 0, 6, 0);
            etoile.VerticalAlignment = VerticalAlignment.Center;
            var bt = U.Gras("Recommandé", null, Police.Petit);
            bt.Foreground = Coul.Fixe(Coul.Encre);
            bt.TextWrapping = TextWrapping.NoWrap;
            bt.VerticalAlignment = VerticalAlignment.Center;
            bl.Children.Add(etoile);
            bl.Children.Add(bt);
            badge.Child = bl;
            return badge;
        }

        // « Choisir IoT LTSC 2024 » : la puce de l'édition, à l'étape 1, est cochée (comme un clic dessus).
        void MontrerEditions()
        {
            if (Boite.Montrer(Editions()) == MessageBoxResult.Yes) ChoisirEdition("IOTLTSC");
        }
        // Coche une édition de l'étape 1 (« W11 », « LTSC », « IOTLTSC », « W10 ») comme un clic sur sa puce (captures aussi).
        public void ChoisirEdition(string valeur)
        {
            FrameworkElement e1;
            if (valeur == null || !cartes.TryGetValue("1", out e1)) return;
            var pile = new Stack<object>();
            pile.Push(e1);
            while (pile.Count > 0)
            {
                var o = pile.Pop();
                var rb = o as RadioButton;
                if (rb != null && (rb.GroupName ?? "").StartsWith("PucesProduitMG") && (rb.Tag as string) == valeur) { rb.IsChecked = true; return; }
                var d = o as DependencyObject;
                if (d == null) continue;
                foreach (var enfant in LogicalTreeHelper.GetChildren(d)) pile.Push(enfant);
            }
        }

        // En revenant sur la page : disques et clés USB relus sans bruit (rien ne bouge si rien n'a changé).
        bool dejaAffichee;
        public override void Affichee()
        {
            if (zoneClesUsb == null) return;
            if (Enchaine != null) Enchaine.Reprendre();   // une étape a réussi pendant que tu étais ailleurs
            if (!dejaAffichee) { dejaAffichee = true; return; }
            MajIso();
            ListerDisques(true);
            ListerClesUsb(true);
            if (!exemple) LireSauvegarde(dossierSauvegarde);
        }

        // ----- 1. Sauvegarde -----
        string signatureDisques;
        void ListerDisques(bool discret)
        {
            var liste = new List<string[]>();
            U.Fond(delegate
            {
                string sys = (Environment.GetEnvironmentVariable("SystemDrive") ?? "C:").TrimEnd('\\');
                foreach (var d in DriveInfo.GetDrives())
                {
                    try
                    {
                        if (d.DriveType != DriveType.Fixed && d.DriveType != DriveType.Removable) continue;
                        string id = d.Name.TrimEnd('\\');
                        if (string.Equals(id, sys, StringComparison.OrdinalIgnoreCase) || !d.IsReady || d.TotalSize <= 0) continue;
                        string nom = string.IsNullOrEmpty(d.VolumeLabel) ? "Disque" : d.VolumeLabel;
                        liste.Add(new[] { id, id + " " + nom + " (" + Math.Round(d.AvailableFreeSpace / 1073741824.0) + " Go libres)" });
                    }
                    catch { }
                }
            }, delegate
            {
                string sig = string.Join("|", liste.Select(x => x[0] + "=" + x[1]).ToArray());
                if (discret && sig == signatureDisques) return;
                signatureDisques = sig;
                // Le disque choisi reste choisi s'il est toujours là.
                string avant = Etapes.C("Disque");
                string garde = avant != null && liste.Any(x => x[0] == avant) ? avant : null;
                Etapes.Choix.Remove("Disque");
                zoneDisques.Children.Clear();
                if (liste.Count > 0) zoneDisques.Children.Add(Etapes.Puces("Disque", liste, garde, null));
                else zoneDisques.Children.Add(U.Texte("Aucun autre disque trouvé : branche un disque externe ou une clé USB, puis clique « Actualiser les disques ».", Coul.Orange, Police.Petit, new Thickness(0, 4, 0, 10)));
            });
        }

        List<ElementSauvegarde> ElementsCoches() { return Cat.ElementsSauvegarde.Where(e => casesSauvegarde.ContainsKey(e.Cle) && casesSauvegarde[e.Cle].IsChecked == true).ToList(); }
        static string LocalLow { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @"AppData\LocalLow"); } }

        void EstimerTaille()
        {
            if (calculTaille) return;
            calculTaille = true;
            var dossiers = new List<string>();
            foreach (var e in ElementsCoches()) { if (!string.IsNullOrEmpty(e.Chemin)) dossiers.Add(e.Chemin); if (e.Cle == "JeuxSauv") dossiers.Add(LocalLow); }
            string cible = Etapes.C("Disque");
            texteTaille.Text = L.T("Calcul de la taille en cours…");
            long total = 0, libre = -1;
            U.Fond(delegate
            {
                foreach (string d in dossiers) total += TailleDossier(d);
                if (cible != null) { try { libre = new DriveInfo(cible).AvailableFreeSpace; } catch { } }
            }, delegate
            {
                calculTaille = false;
                double go = Math.Round(total / 1073741824.0, 1);
                string txt = "Taille à copier : environ " + go + " Go (sans compter la liste des applis et les pilotes, quelques centaines de Mo).";
                if (cible != null && libre >= 0)
                {
                    double l = Math.Round(libre / 1073741824.0, 1);
                    txt += " Place libre sur " + cible + " : " + l + " Go." + (l < go ? " PAS ASSEZ DE PLACE." : " C'est bon.");
                }
                texteTaille.Text = L.T(txt);
            });
        }
        static long TailleDossier(string d)
        {
            long t = 0;
            var pile = new Stack<string>();
            if (Directory.Exists(d)) pile.Push(d);
            while (pile.Count > 0)
            {
                string c = pile.Pop();
                try
                {
                    var di = new DirectoryInfo(c);
                    if ((di.Attributes & FileAttributes.ReparsePoint) != 0 && c != d) continue;
                    foreach (var f in di.EnumerateFiles()) { try { t += f.Length; } catch { } }
                    foreach (var s in di.EnumerateDirectories()) pile.Push(s.FullName);
                }
                catch { }
            }
            return t;
        }

        void Sauvegarder()
        {
            string cible = Etapes.C("Disque");
            if (cible == null) { U.Question("Choisis d'abord le disque de destination (un autre disque que celui de Windows).", "Tweakium", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            var elements = ElementsCoches();
            bool applis = casesSauvegarde["_Applis"].IsChecked == true, pilotes = casesSauvegarde["_Pilotes"].IsChecked == true, wifi = casesSauvegarde["_Wifi"].IsChecked == true;
            if (elements.Count == 0 && !(applis || pilotes || wifi)) { Journal.Ecrire("Coche au moins un élément à sauvegarder.", "Attention"); return; }
            string dest = Path.Combine(cible + "\\", "Sauvegarde-PC-" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm"));
            string msg = "Copier vers " + dest + " :\n\n" + string.Join("\n", elements.Select(e => "  •  " + e.Nom).ToArray());
            if (applis) msg += "\n  •  Liste des applis installées (+ fichier pour les réinstaller avec winget)";
            if (pilotes) msg += "\n  •  Pilotes installés (hors Windows)";
            if (wifi) msg += "\n  •  Réseaux Wi-Fi enregistrés (mots de passe en clair dans le fichier : garde ce disque pour toi)";
            msg += "\n\nRien n'est supprimé sur ce PC : c'est une copie. Une fenêtre montre la progression.";
            if (U.Question(msg, "Tweakium : sauvegarde", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            // Ton profil Tweakium part avec la sauvegarde (rechargé par la page « Après réinstallation »).
            try { Directory.CreateDirectory(dest); Profils.Enregistrer(Path.Combine(dest, "profil-tweakium.json")); }
            catch (Exception e) { Journal.Ecrire("Profil non enregistré dans la sauvegarde : " + e.Message, "Attention"); }
            Moteur.Appeler("Start-Sauvegarde", Moteur.P("Destination", dest, "Elements", elements.Select(e => e.Cle).ToArray(), "Applis", applis, "Pilotes", pilotes, "Wifi", wifi));
            // L'étape 3 la propose : « Actualiser » (ou revenir sur la page) relit ses dossiers une fois la copie finie.
            dossierSauvegarde = dest;
            LireSauvegarde(dest);
        }

        // ----- 2. ISO -----
        // Langues de l'étape 1 selon l'édition. IoT LTSC n'existe qu'en anglais : une seule puce, et la langue que l'étape 3
        // ajoutera est annoncée dessous. Les autres éditions existent dans toutes les langues de la liste : celle de ce PC
        // est choisie d'office, ou celle choisie à la main avant (gardée quand on passe par IoT puis revient).
        StackPanel zoneLangueIso;
        static string langueIsoMain;   // langue choisie à la main à l'étape 1 (null = celle de ce PC)
        bool majLangues;
        void MajLanguesIso()
        {
            if (zoneLangueIso == null) return;
            majLangues = true;
            zoneLangueIso.Children.Clear();
            if (Etapes.C("ProduitMG") == "IOTLTSC")
            {
                zoneLangueIso.Children.Add(Etapes.Puces("Langue", new[] { new[] { "English", "English (US)" } }, "English", null));
                Etapes.Choix["Langue"] = "English";
                string voulue = LangueVoulue();
                string nom = voulue == null ? "" : ContenuIso.NomLangue(voulue);
                if (nom.Length > 0) nom = char.ToUpper(nom[0], CultureInfo.CurrentCulture) + nom.Substring(1);
                var note = Etapes.Note(voulue != null && !voulue.StartsWith("en", StringComparison.OrdinalIgnoreCase)
                    ? L.F("IoT LTSC n'existe qu'en anglais. L'étape 3 y ajoute ta langue : {0}.", nom)
                    : L.T("IoT LTSC n'existe qu'en anglais."));
                note.Margin = new Thickness(0, -4, 0, 10);
                zoneLangueIso.Children.Add(note);
            }
            else
            {
                string garde = langueIsoMain ?? LangueParDefaut();
                zoneLangueIso.Children.Add(Etapes.Puces("Langue", Langues, garde, delegate
                {
                    if (majLangues) return;
                    string v = Etapes.C("Langue");
                    langueIsoMain = v == LangueParDefaut() ? null : v;
                    LangueEtape3();
                }));
                Etapes.Choix["Langue"] = garde;
            }
            majLangues = false;
            LangueEtape3();
        }
        // L'étape 3 suit : sa langue d'office est celle de l'ISO téléchargé (ou celle de ce PC pour IoT LTSC).
        void LangueEtape3()
        {
            if (choixLangue == null) return;
            RemplirLangues();
            AfficherLangue();
        }

        // Langue proposée d'office : celle de la personne (ContenuIso.LanguePersonne), anglais si elle n'est pas dans la liste.
        static string LangueParDefaut()
        {
            var c = ContenuIso.LanguePersonne;
            string n = c == null ? "" : c.Name.ToLowerInvariant(), l = c == null ? "" : c.TwoLetterISOLanguageName.ToLowerInvariant();
            if (n == "fr-ca") return "French Canadian";
            if (l == "fr") return "French";
            if (n == "en-us" || n.Length == 0) return "English";
            if (l == "en") return "English International";
            if (n == "pt-br") return "Brazilian Portuguese";
            if (l == "pt") return "Portuguese";
            if (l == "de") return "German";
            if (l == "es") return "Spanish";
            if (l == "it") return "Italian";
            if (l == "ar") return "Arabic";
            return "English";
        }

        string DossierIso() { string d = Etapes.C("Disque"); return d != null ? d + "\\ISO" : Etapes.Telechargements; }

        void TelechargerMassgrave()
        {
            var prod = Cat.Massgrave.FirstOrDefault(m => m.Cle == Etapes.C("ProduitMG"));
            string langue = Etapes.C("Langue");
            if (prod == null || langue == null) return;
            // Windows 11 grand public et Windows 10 : directement chez Microsoft (officiel, rapide, sans clic ni pub) ;
            // massgrave.dev seulement si Microsoft refuse. Les LTSC n'existent pas en téléchargement public chez Microsoft.
            if (prod.Cle == "W11" || prod.Cle == "W10")
            {
                string win = prod.Cle == "W11" ? "11" : "10", dossier = DossierIso();
                string texte = "Windows " + win + " (" + langue + ", 64 bits) se télécharge directement chez Microsoft : le fichier officiel, rapide, sans clic ni page à ouvrir.\n\nVers : " + dossier
                             + "\n\nSi Microsoft refuse la demande (cela arrive), Tweakium prend l'ISO sur massgrave.dev à la place. Continuer ?";
                if (U.Question(texte, "Tweakium : ISO Windows", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
                Telechargements.DepuisMicrosoft(win, langue, dossier, prod.Cle, prod.Nom);
                return;
            }
            // LTSC 2024 (Entreprise et IoT) : empreinte officielle connue pour toutes les langues (Telechargements.Connus),
            // donc copie vérifiée sans page ni clic ; sinon page de l'hébergeur dans la fenêtre de Tweakium, pubs bloquées.
            string msg = L.F("{0}, langue {1}.", prod.Nom, langue) + "\n\n";
            if (prod.Cle == "IOTLTSC" && langue != "English")
                msg += L.T("IoT LTSC n'existe qu'en anglais : Tweakium télécharge la version anglaise, puis l'étape 3 « Créer ton ISO » y ajoute ta langue.") + "\n\n";
            msg += L.T("Microsoft ne propose pas les LTSC en téléchargement public, mais leur empreinte officielle est connue : Tweakium télécharge l'ISO depuis des copies d'archive.org (plusieurs serveurs à la fois), sans clic, et le supprime si son SHA-256 n'est pas celui de Microsoft.\n\nSi aucune copie n'est disponible, la page de l'hébergeur listé par massgrave.dev s'ouvre dans une fenêtre de Tweakium, pubs bloquées : tu cliques sur son bouton de téléchargement. Continuer ?");
            if (U.Question(msg, "Tweakium : ISO Windows LTSC", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            Telechargements.DepuisMassgrave(prod.Cle, prod.Nom, langue, DossierIso());
        }

        void TelechargerMicrosoft()
        {
            string win = Etapes.C("Windows"), langue = Etapes.C("LangueMS"), dossier = DossierIso();
            string msg = "Télécharger Windows " + win + " (" + langue + ", 64 bits) depuis les serveurs de Microsoft vers :\n" + dossier + "\n\nEnviron 6 à 7 Go. Le lien est obtenu avec Fido (script officiel de l'auteur de Rufus, github.com/pbatard/Fido), puis le fichier vient directement de Microsoft. À la fin, l'empreinte SHA-256 s'affiche : compare-la avec celle publiée par Microsoft sur sa page de téléchargement.";
            if (U.Question(msg, "Tweakium : ISO Windows", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            Telechargements.DepuisMicrosoft(win, langue, dossier);
        }

        // ----- 3. Clé USB -----
        // Tous les disques USB de 8 Go ou plus sont proposés (clés, SSD et disques durs externes), jamais un disque interne
        // ni celui de Windows. Leurs lettres sont affichées pour reconnaître le bon ; la création demande une fois, en nommant le disque.
        string signatureCles;
        void ListerClesUsb(bool discret)
        {
            var trouvees = new List<CleUsb>();
            string erreur = null;
            if (!discret)
            {
                signatureCles = null;
                zoneClesUsb.Children.Clear();
                zoneClesUsb.Children.Add(U.Texte("Recherche des clés USB…", Coul.Discret, Police.Petit, new Thickness(0, 4, 0, 10)));
            }
            U.Fond(delegate
            {
                try
                {
                    var portee = new ManagementScope(@"\\.\root\Microsoft\Windows\Storage");
                    var lettres = new Dictionary<int, List<string>>();
                    try
                    {
                        using (var s = new ManagementObjectSearcher(portee, new ObjectQuery("SELECT DiskNumber, DriveLetter FROM MSFT_Partition")))
                            foreach (ManagementObject p in s.Get())
                                using (p)
                                {
                                    object l = p["DriveLetter"];
                                    char c = l is char ? (char)l : l == null ? '\0' : (char)Convert.ToInt32(l);
                                    if (!char.IsLetter(c)) continue;
                                    int n = Convert.ToInt32(p["DiskNumber"]);
                                    if (!lettres.ContainsKey(n)) lettres[n] = new List<string>();
                                    lettres[n].Add(c + ":");
                                }
                    }
                    catch { }
                    using (var s = new ManagementObjectSearcher(portee, new ObjectQuery("SELECT Number, FriendlyName, Size, BusType, IsBoot, IsSystem FROM MSFT_Disk")))
                        foreach (ManagementObject d in s.Get())
                            using (d)
                            {
                                if (Convert.ToInt32(d["BusType"]) != 7) continue;
                                if (Convert.ToBoolean(d["IsBoot"]) || Convert.ToBoolean(d["IsSystem"])) continue;
                                long taille = Convert.ToInt64(d["Size"]);
                                if (taille <= 7L * 1073741824) continue;
                                int n = Convert.ToInt32(d["Number"]);
                                List<string> l;
                                trouvees.Add(new CleUsb { Numero = n, Nom = Convert.ToString(d["FriendlyName"]).Trim(), Taille = taille, Lettres = lettres.TryGetValue(n, out l) ? string.Join(" ", l.OrderBy(x => x).ToArray()) : "" });
                            }
                }
                catch (Exception e) { erreur = e.Message; }
            }, delegate
            {
                string sig = (erreur ?? "") + "|" + string.Join("|", trouvees.Select(c => c.Numero + "=" + c.Nom + "=" + c.Taille + "=" + c.Lettres).ToArray());
                if (discret && sig == signatureCles) return;
                signatureCles = sig;
                // La clé choisie reste choisie seulement si c'est la même (même numéro, même nom, même taille).
                string avant = Etapes.C("Usb");
                var ancienne = avant == null ? null : cles.FirstOrDefault(c => c.Numero.ToString() == avant);
                cles = trouvees;
                zoneClesUsb.Children.Clear();
                Etapes.Choix.Remove("Usb");
                if (cles.Count > 0)
                {
                    string garde = cles.Count == 1 ? cles[0].Numero.ToString() : null;
                    if (garde == null && ancienne != null && cles.Any(c => c.Numero == ancienne.Numero && c.Nom == ancienne.Nom && c.Taille == ancienne.Taille)) garde = avant;
                    var opts = cles.Select(c => new[] { c.Numero.ToString(), c.Nom + " (" + Math.Round(c.Taille / 1073741824.0) + " Go) - disque n°" + c.Numero + (c.Lettres.Length > 0 ? " - " + c.Lettres : "") }).ToList();
                    zoneClesUsb.Children.Add(Etapes.Puces("Usb", opts, garde, null));
                }
                else zoneClesUsb.Children.Add(U.Texte(erreur != null ? "Lecture des disques impossible : " + erreur : "Aucune clé ni disque USB de 8 Go ou plus trouvé. Branche-le puis clique « Actualiser ».", Coul.Orange, Police.Petit, new Thickness(0, 4, 0, 10)));
            });
        }

        void ChoisirIso()
        {
            var d = new Microsoft.Win32.OpenFileDialog();
            d.Filter = "Image disque (*.iso)|*.iso";
            d.Title = "Choisir l'ISO de Windows";
            if (d.ShowDialog(U.Fenetre) == true) { isoChoisi = d.FileName; isoALaMain = true; MajIso(); MajBoutons(); }
        }

        // ISO proposé d'office : celui choisi à la main, sinon le dernier téléchargé par l'outil, sinon le plus récent
        // des dossiers Téléchargements et Bureau.
        string IsoPourCle()
        {
            if (isoChoisi != null && File.Exists(isoChoisi)) return isoChoisi;
            try { if (File.Exists(FichierDernierIso)) { string x = File.ReadAllText(FichierDernierIso).Trim(); if (x.Length > 0 && File.Exists(x)) return x; } } catch { }
            FileInfo meilleur = null;
            foreach (string dossier in new[] { Etapes.Telechargements, Environment.GetFolderPath(Environment.SpecialFolder.Desktop) })
            {
                try
                {
                    if (!Directory.Exists(dossier)) continue;
                    foreach (var f in new DirectoryInfo(dossier).EnumerateFiles("*.iso"))
                        if (f.Length > 1073741824L && (meilleur == null || f.LastWriteTime > meilleur.LastWriteTime)) meilleur = f;
                }
                catch { }
            }
            return meilleur == null ? null : meilleur.FullName;
        }
        void MajIso()
        {
            if (texteIso == null) return;
            string i = null, depart = null;
            U.Fond(delegate { i = IsoPourCle(); depart = IsoTweakium.Origine(i); }, delegate
            {
                if (exemple) return;
                if (AttendTelechargement) texteIso.Text = L.T("L'ISO se télécharge à l'étape 1 : il sera pris tout seul à la fin.");
                else texteIso.Text = depart != null ? Path.GetFileName(depart) : L.T("Aucun ISO pour l'instant : télécharge-le à l'étape 1, ou choisis-en un.");
                texteIso.ToolTip = depart;
                texteIsoCle.Text = L.T(i != null ? "Avec : " + Path.GetFileName(i) + (Etapes.O("TweakiumSurCle") ? ", Tweakium et ton profil" : "") : "Pas encore d'ISO : télécharge-le à l'étape 1.");
                LireContenu(depart);
            });
        }

        // Langue et édition de l'ISO, lues une fois par fichier (ContenuIso.cs). Pas pendant une clé ou un ISO en cours :
        // ils ouvrent le même fichier, et la lecture le refermerait sous leurs pieds.
        void LireContenu(string iso)
        {
            if (iso == null) { isoLu = null; AfficherContenu(null); return; }
            // Une seule lecture par ISO (même ratée) : « Actualiser » la refait.
            if (string.Equals(iso, isoLu, StringComparison.OrdinalIgnoreCase)) return;
            var connu = ContenuIso.Connu(iso);
            if (connu != null) { isoLu = iso; AfficherContenu(connu); return; }
            if (ContenuIso.LectureEnCours || IsoTweakium.EnCours || Silencieux.EnCours(IsoTweakium.Titre) || Silencieux.EnCours(TitreCle)) return;
            isoLu = iso;
            texteContenu.Text = L.T("Lecture de la langue et de l'édition de l'ISO…");
            ContenuIso.Lire(iso, delegate (ContenuIso c) { MajBoutons(); if (string.Equals(iso, isoLu, StringComparison.OrdinalIgnoreCase)) AfficherContenu(c); });
            MajBoutons();
        }

        void AfficherContenu(ContenuIso c)
        {
            contenuAffiche = c;
            if (c == null) { texteContenu.Text = ""; AfficherLangue(); return; }
            if (c.Erreur != null || (c.Langues.Length == 0 && c.Editions.Length == 0))
            {
                texteContenu.Text = L.F("Langue et édition : pas pu les lire ({0}).", c.Erreur ?? L.T("ce n'est peut-être pas un ISO de Windows"));
                AfficherLangue();
                return;
            }
            string langues = c.Langues.Length == 0 ? "?" : string.Join(", ", c.Langues.Select(ContenuIso.NomLangue).ToArray());
            string editions = c.Editions.Length == 0 ? "?" : c.Editions.Length == 1 ? c.Editions[0] : L.F("{0} éditions", c.Editions.Length);
            texteContenu.Text = langues + "  ·  " + editions;
            texteContenu.ToolTip = c.Editions.Length > 1 ? string.Join("\n", c.Editions) : null;
            AfficherLangue();
        }

        // Langue voulue pour Windows, en code (« fr-FR ») : celle choisie à l'étape 3, sinon celle de Windows sur ce PC.
        // null = garder la langue de l'ISO.
        static string LangueVoulue()
        {
            string c;
            if (Etapes.Choix.TryGetValue("LangueAjout", out c)) return string.IsNullOrEmpty(c) ? null : c;
            // Une autre langue choisie à la main à l'étape 1, pour une édition qui l'a : l'ISO sera déjà dans cette langue.
            if (langueIsoMain != null && Etapes.C("ProduitMG") != "IOTLTSC")
            {
                string code = Telechargements.CodeLangue(langueIsoMain);
                if (!string.IsNullOrEmpty(code)) return code;
            }
            var pc = ContenuIso.LanguePersonne;
            return pc != null && !string.IsNullOrEmpty(pc.Name) ? pc.Name : null;
        }

        // Menu des langues : celle de ce PC, puis celles de l'étape 1 ; la dernière ligne garde la langue de l'ISO.
        void RemplirLangues()
        {
            codesLangue = new List<string>();
            var noms = new List<string>();
            var pc = ContenuIso.LanguePersonne;
            var codes = new List<string> { pc != null ? pc.Name : null, LangueVoulue() };
            codes.AddRange(Langues.Select(l => Telechargements.CodeLangue(l[0])));
            foreach (string code in codes)
            {
                if (string.IsNullOrEmpty(code)) continue;
                string nom = null;
                try { var ci = new CultureInfo(code); if (codesLangue.Contains(ci.Name, StringComparer.OrdinalIgnoreCase)) continue; codesLangue.Add(ci.Name); nom = ci.NativeName; }
                catch { continue; }
                noms.Add(nom.Length > 0 ? char.ToUpper(nom[0], CultureInfo.CurrentCulture) + nom.Substring(1) : nom);
            }
            codesLangue.Add(null);
            noms.Add("Ne rien ajouter : garder la langue de l'ISO");
            choixLangue.Options(noms, -1);
            PoserLangue();
        }

        // Le menu montre le choix actuel.
        void PoserLangue()
        {
            if (choixLangue == null) return;
            string v = LangueVoulue();
            int i = codesLangue.FindIndex(x => string.Equals(x, v, StringComparison.OrdinalIgnoreCase));
            choixLangue.Poser(i >= 0 ? i : codesLangue.Count - 1, null);
        }

        // Langue de Windows : déjà dans l'ISO, ajoutée dans l'ISO (Windows 11 24H2 et 25H2), ou impossible à ajouter ici.
        void AfficherLangue()
        {
            if (choixLangue == null) return;
            var c = contenuAffiche;
            texteLangue.Foreground = Coul.P(Coul.Discret);
            if (c == null || c.Erreur != null || c.Langues.Length == 0)
            {
                texteLangue.Text = L.T("Tweakium regarde si l'ISO a déjà cette langue dès qu'un ISO est choisi.");
                return;
            }
            string langues = string.Join(", ", c.Langues.Select(ContenuIso.NomLangue).ToArray());
            string voulue = LangueVoulue();
            if (voulue == null) { texteLangue.Text = L.F("Windows sera en {0}, la langue de l'ISO.", langues); return; }
            if (c.Langues.Any(l => string.Equals(l, voulue, StringComparison.OrdinalIgnoreCase)))
            {
                texteLangue.Text = L.T("Déjà dans cet ISO : rien à ajouter.");
                return;
            }
            if (!c.LangueAjoutable)
            {
                texteLangue.Foreground = Coul.P(Coul.Orange);
                texteLangue.Text = L.F("Pas possible avec cet ISO : Tweakium ajoute une langue seulement à Windows 11 24H2 ou 25H2. Windows sera en {0}.", langues);
                return;
            }
            texteLangue.Text = L.T("Ajoutée à Windows pendant son installation (environ 2 minutes de plus) et mise par défaut. Environ 100 Mo chez Microsoft.");
        }

        // Langue ajoutée dans l'ISO par « Créer l'ISO » : voulue, absente de l'ISO, et l'ISO peut la recevoir.
        string LangueAjoutee
        {
            get
            {
                var c = contenuAffiche;
                string v = LangueVoulue();
                if (v == null || c == null || c.Erreur != null || c.Langues.Length == 0 || !c.LangueAjoutable) return null;
                return c.Langues.Any(l => string.Equals(l, v, StringComparison.OrdinalIgnoreCase)) ? null : v;
            }
        }

        // ----- Ta sauvegarde dans l'ISO -----
        // Lit le dossier de sauvegarde (celui de l'étape 2, sinon le plus récent des autres disques) et ses tailles, en arrière-plan.
        void LireSauvegarde(string dossier)
        {
            if (zoneSauvegarde == null || exemple) return;
            int n = ++lectureSauvegarde;
            var parts = new List<PartSauvegarde>();
            string trouve = dossier;
            int risque = 0;
            texteSauvegarde.Text = L.T("Recherche de ta sauvegarde…");
            U.Fond(delegate
            {
                if (trouve == null || !Directory.Exists(trouve)) trouve = PageApres.TrouverSurDisques();
                if (trouve != null) { parts = PartsDe(trouve); risque = RisqueDisque(trouve); }
            }, delegate
            {
                if (n != lectureSauvegarde || exemple) return;
                dossierSauvegarde = trouve;
                MontrerSauvegarde(parts, risque);
            });
        }

        // Ce qu'une sauvegarde contient, regroupé comme à l'étape 2 (hors du fil de la fenêtre).
        static List<PartSauvegarde> PartsDe(string dossier)
        {
            var parts = new List<PartSauvegarde>();
            try
            {
                foreach (var d in new DirectoryInfo(dossier).GetDirectories())
                {
                    var e = Cat.ElementsSauvegarde.FirstOrDefault(x => string.Equals(x.Cle, d.Name, StringComparison.OrdinalIgnoreCase));
                    string nom = e != null ? e.Nom : d.Name == "Pilotes" ? "Pilotes sauvegardés" : d.Name == "Wi-Fi" ? "Réseaux Wi-Fi" : d.Name;
                    parts.Add(new PartSauvegarde { Nom = nom, Chemins = new[] { d.FullName }, Taille = TailleDossier(d.FullName) });
                }
                var applis = new[] { "applis-winget.json", "applis-installees.txt", "applis-hors-winget.txt" }.Select(f => Path.Combine(dossier, f)).Where(File.Exists).ToArray();
                if (applis.Length > 0) parts.Add(new PartSauvegarde { Nom = "Liste de tes applis, réinstallées avec winget", Chemins = applis, Taille = applis.Sum(f => new FileInfo(f).Length) });
            }
            catch { }
            return parts;
        }

        // risque : 0 sur un autre disque que Windows, 1 sur le même disque physique (une partition comme D: peut être effacée avec
        // lui pendant l'installation), 2 sur une clé USB (qui pourrait servir à installer Windows).
        void MontrerSauvegarde(List<PartSauvegarde> parts, int risque)
        {
            partsSauvegarde = parts;
            zoneSauvegarde.Children.Clear();
            texteSauvegarde.Foreground = Coul.P(Coul.Discret);
            if (dossierSauvegarde == null || parts.Count == 0)
            {
                texteSauvegarde.Text = L.T(dossierSauvegarde == null ? "Aucune sauvegarde trouvée : fais-la à l'étape 2, ou choisis son dossier." : "Cette sauvegarde est vide pour l'instant : clique « Actualiser » quand elle est finie.");
                texteSauvegarde.ToolTip = null;
                caseDansIso.Visibility = Visibility.Collapsed;
                MajDansIso();
                return;
            }
            string disque = Path.GetPathRoot(dossierSauvegarde).TrimEnd('\\');
            texteSauvegarde.Text = risque == 1 ? L.F("Ta sauvegarde ({0}) est sur le même disque que Windows : si tu effaces ce disque pendant l'installation, elle part avec. Copie-la dans l'ISO.", disque)
                                 : risque == 2 ? L.F("Elle est sur une clé USB ({0}) : n'installe pas Windows avec cette clé, ou copie-la dans l'ISO.", disque)
                                 : L.F("Elle reste sur le disque {0}, et Tweakium la remet toute seule à ta première session. Rien à recopier dans l'ISO.", disque);
            if (risque != 0) texteSauvegarde.Foreground = Coul.P(Coul.Orange);
            texteSauvegarde.ToolTip = dossierSauvegarde;
            caseDansIso.Visibility = Visibility.Visible;
            caseDansIso.IsChecked = dansIsoChoisi ?? risque != 0;
            foreach (var x in parts)
            {
                // Les gros dossiers grossissent l'ISO et la clé d'autant : décochés d'office au-delà de 4 Go.
                var cb = Etapes.Option(null, L.T(x.Nom) + " (" + U.Taille(x.Taille) + ")", x.Taille <= 4L << 30, null);
                cb.Click += delegate { MajTotal(); };
                x.Case = cb;
                zoneSauvegarde.Children.Add(cb);
            }
            MajDansIso();
        }

        bool SauvegardeDansIso { get { return caseDansIso != null && caseDansIso.IsChecked == true && caseDansIso.Visibility == Visibility.Visible; } }

        void MajDansIso()
        {
            zoneSauvegarde.Visibility = SauvegardeDansIso ? Visibility.Visible : Visibility.Collapsed;
            MajTotal();
        }

        // Numéro du disque physique d'une lettre de lecteur (« D »), ou -1.
        static int DisqueDe(string lettre)
        {
            try
            {
                if (string.IsNullOrEmpty(lettre)) return -1;
                char l = char.ToUpperInvariant(lettre[0]);
                var portee = new ManagementScope(@"\\.\root\Microsoft\Windows\Storage");
                using (var s = new ManagementObjectSearcher(portee, new ObjectQuery("SELECT DriveLetter, DiskNumber FROM MSFT_Partition")))
                    foreach (ManagementObject p in s.Get())
                        using (p)
                        {
                            object o = p["DriveLetter"];
                            if (o == null) continue;
                            char d = o is char ? (char)o : (char)Convert.ToInt32(o);
                            if (char.ToUpperInvariant(d) == l) return Convert.ToInt32(p["DiskNumber"]);
                        }
            }
            catch { }
            return -1;
        }

        // Hors du fil de la fenêtre. Voir MontrerSauvegarde pour les valeurs.
        static int RisqueDisque(string dossier)
        {
            try
            {
                string racine = Path.GetPathRoot(dossier);
                if (new DriveInfo(racine).DriveType == DriveType.Removable) return 2;
                int d = DisqueDe(racine);
                if (d >= 0 && d == DisqueDe(Environment.GetEnvironmentVariable("SystemDrive") ?? "C:")) return 1;
            }
            catch { }
            return 0;
        }

        // Taille ajoutée à l'ISO, et la clé qu'il faudra.
        void MajTotal()
        {
            var ch = partsSauvegarde.Where(x => x.Case != null && x.Case.IsChecked == true).ToList();
            if (ch.Count == 0 || !SauvegardeDansIso) { texteTotal.Visibility = Visibility.Collapsed; return; }
            long total = ch.Sum(x => x.Taille), iso = 0;
            try { string i = contenuAffiche != null ? contenuAffiche.Iso : null; if (i != null && File.Exists(i)) iso = new FileInfo(i).Length; } catch { }
            if (iso == 0) iso = 6L << 30;
            long cle = 8;
            while (cle << 30 < (iso + total) * 105 / 100 && cle < 2048) cle *= 2;
            texteTotal.Text = L.F("Total : {0}. Nouvel ISO d'environ {1} : clé USB de {2} Go minimum.", U.Taille(total), U.Taille(iso + total), cle);
            texteTotal.Foreground = Coul.P(total > 32L << 30 ? Coul.Orange : Coul.Discret);
            texteTotal.Visibility = Visibility.Visible;
        }

        void ChoisirSauvegarde()
        {
            using (var d = new System.Windows.Forms.FolderBrowserDialog())
            {
                d.Description = L.T("Choisis le dossier « Sauvegarde-PC-… » fait à l'étape 2");
                if (d.ShowDialog() == System.Windows.Forms.DialogResult.OK) LireSauvegarde(d.SelectedPath);
            }
        }

        // Ce que « Créer l'ISO » emporte en plus des réponses d'installation (IsoTweakium.cs).
        ChoixIso Choix()
        {
            var ch = new ChoixIso();
            ch.Langue = LangueAjoutee;
            // Sauvegarde restée sur son disque : Tweakium la retrouve par son nom à ta première session (CleReglee.cs).
            if (!SauvegardeDansIso && dossierSauvegarde != null && partsSauvegarde.Count > 0) ch.SauvegardeSurDisque = dossierSauvegarde;
            var cochees = partsSauvegarde.Where(x => x.Case != null && x.Case.IsChecked == true).ToList();
            if (SauvegardeDansIso && cochees.Count > 0 && dossierSauvegarde != null)
            {
                var chemins = cochees.SelectMany(x => x.Chemins).ToList();
                // Le profil et le mode d'emploi de la sauvegarde partent avec (quelques Ko).
                foreach (string f in new[] { "profil-tweakium.json", "COMMENT-RESTAURER.txt" })
                {
                    string c = Path.Combine(dossierSauvegarde, f);
                    if (File.Exists(c) && !chemins.Contains(c)) chemins.Add(c);
                }
                ch.Sauvegarde = chemins.ToArray();
                ch.TailleSauvegarde = cochees.Sum(x => x.Taille);
            }
            return ch;
        }

        // Captures : l'étape 3 avec un ISO IoT LTSC anglais d'exemple (la case de la langue et l'édition se voient) et une
        // sauvegarde d'exemple. Rien n'est lu ni écrit ; false remet la vraie lecture.
        public void ExempleIso(bool oui)
        {
            if (texteIso == null || oui == exemple) return;
            exemple = oui;
            isoLu = null;
            if (!oui)
            {
                if (langueExemple)
                {
                    if (langueAvantExemple == null) Etapes.Choix.Remove("LangueAjout"); else Etapes.Choix["LangueAjout"] = langueAvantExemple;
                    langueExemple = false;
                    PoserLangue();
                }
                MajIso();
                LireSauvegarde(dossierSauvegarde);
                return;
            }
            // L'ISO IoT LTSC n'existe qu'en anglais : l'exemple y ajoute la langue choisie (le français si c'est l'anglais).
            string voulue = LangueVoulue();
            if (voulue == null || voulue.StartsWith("en", StringComparison.OrdinalIgnoreCase))
            {
                string av;
                langueAvantExemple = Etapes.Choix.TryGetValue("LangueAjout", out av) ? av : null;
                langueExemple = true;
                Etapes.Choix["LangueAjout"] = "fr-FR";
                PoserLangue();
            }
            ++lectureSauvegarde;   // une lecture de la vraie sauvegarde encore en cours ne remplace pas l'exemple
            string lg = "en-US";
            var c = new ContenuIso
            {
                Iso = Path.Combine(Etapes.Telechargements, lg.ToLowerInvariant() + "_windows_11_iot_enterprise_ltsc_2024_x64_dvd.iso"),
                Langues = new[] { lg },
                Editions = new[] { "Windows 11 IoT Enterprise LTSC", "Windows 11 IoT Enterprise Subscription LTSC" },
                Version = "10.0.26100.1742"
            };
            texteIso.Text = Path.GetFileName(c.Iso);
            texteIsoCle.Text = L.T("Avec : " + Path.GetFileName(c.Iso) + ", Tweakium et ton profil");
            AfficherContenu(c);
            dossierSauvegarde = @"E:\Sauvegarde-PC-2026-12-04_16-20";
            var g = Cat.ElementsSauvegarde;
            Func<string, string> nomDe = cle => { var e = g.FirstOrDefault(x => x.Cle == cle); return e != null ? e.Nom : cle; };
            MontrerSauvegarde(new List<PartSauvegarde>
            {
                new PartSauvegarde { Nom = nomDe("Bureau"), Chemins = new string[0], Taille = 1288490189L },
                new PartSauvegarde { Nom = nomDe("Documents"), Chemins = new string[0], Taille = 3435973837L },
                new PartSauvegarde { Nom = nomDe("Images"), Chemins = new string[0], Taille = 24910810317L },
                new PartSauvegarde { Nom = nomDe("JeuxSauv"), Chemins = new string[0], Taille = 912680550L },
                new PartSauvegarde { Nom = "Réseaux Wi-Fi", Chemins = new string[0], Taille = 24576L },
                new PartSauvegarde { Nom = "Liste de tes applis, réinstallées avec winget", Chemins = new string[0], Taille = 18432L }
            }, 0);
        }

        void MajCible()
        {
            if (texteCible == null) return;
            bool gpt = Etapes.C("Schema") != "MBR";
            bool ntfs = Etapes.C("Fs") == "NTFS";
            string t = gpt ? "Système cible : UEFI (sans CSM). Pour les PC récents (2012 et après)." : "Système cible : BIOS ou UEFI. Démarre aussi sur les vieux PC.";
            if (ntfs) t += " NTFS : une petite partition UEFI:NTFS (de Rufus, prise sur son GitHub officiel) est ajoutée pour le démarrage UEFI ; sur certains PC il faut couper Secure Boot.";
            if (Etapes.C("Mode") == "WTG") t += " Windows To Go : Windows est installé SUR la clé et démarre depuis elle (clé rapide de 32 Go ou plus conseillée).";
            texteCible.Text = L.T(t);
        }

        Hashtable OptionsXml()
        {
            var h = new Hashtable();
            foreach (string k in new[] { "SansTpm", "SansCompteMS", "CompteLocal", "Region", "SansCollecte", "SansBitLocker", "Rapide", "BlocsDefectueux", "LabelEtendu", "WtgSansDisques", "TweakiumSurCle", "PiloteReseau" })
                h[k] = Etapes.O(k);
            // Langue de Windows dans autounattend.xml : seulement si l'ISO l'a déjà, ou si « Créer l'ISO » l'ajoute.
            string voulue = LangueVoulue();
            var c = contenuAffiche;
            if (voulue != null && c != null && c.Erreur == null && (LangueAjoutee != null || c.Langues.Any(l => string.Equals(l, voulue, StringComparison.OrdinalIgnoreCase))))
                h["LangueWindows"] = voulue;
            return h;
        }

        void CreerCle()
        {
            string num = Etapes.C("Usb");
            string iso = IsoPourCle();
            if (num == null) { U.Question("Choisis d'abord la clé USB.", "Tweakium", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (iso == null) { U.Question("Aucun ISO : télécharge-le (étape 1) ou clique « Choisir un autre ISO ».", "Tweakium", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            // L'ISO avec ton profil s'écrit encore : la clé le reprendra une fois prêt (et les deux ouvriraient le même ISO).
            if (IsoTweakium.EnCours || Silencieux.EnCours(IsoTweakium.Titre))
            {
                U.Question("Ton ISO avec ton profil est encore en préparation (suis-le dans le journal en bas).\n\nAttends la ligne « ISO prêt », puis clique de nouveau « Créer la clé » : elle prendra ce nouvel ISO.", "Tweakium", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (Silencieux.EnCours(TitreCle)) { U.Question("Une clé est déjà en cours de création : suis-la dans le journal en bas.", "Tweakium", MessageBoxButton.OK, MessageBoxImage.Information); return; }
            if (ContenuIso.LectureEnCours) { Journal.Ecrire("Lecture de l'ISO en cours : réessaie dans quelques secondes.", "Attention"); return; }
            var cle = cles.FirstOrDefault(c => c.Numero.ToString() == num);
            if (cle == null) { U.Question("Cette clé n'est plus là : clique « Actualiser ».", "Tweakium", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            bool wtgDemande = Etapes.C("Mode") == "WTG";
            // Ta langue et ta sauvegarde partent dans l'ISO de l'étape 3 : la clé se fait ensuite avec lui.
            if (!wtgDemande && LangueAjoutee != null && !IsoTweakium.LangueDansIso(iso, LangueAjoutee))
            {
                U.Question(L.F("{0} s'ajoute dans l'ISO : clique d'abord « Créer l'ISO » à l'étape 3. La clé prendra ensuite ce nouvel ISO.", ContenuIso.NomLangue(LangueAjoutee)), "Tweakium", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            // Ta sauvegarde sur cette clé : la créer l'effacerait (sauf si elle est déjà copiée dans l'ISO).
            if (dossierSauvegarde != null && !(SauvegardeDansIso && string.Equals(iso, IsoTweakium.IsoAvecSauvegarde, StringComparison.OrdinalIgnoreCase)) && DisqueDe(Path.GetPathRoot(dossierSauvegarde)) == cle.Numero)
            {
                U.Question(L.F("Ta sauvegarde est sur cette clé ({0}) : la créer l'effacerait. Prends une autre clé, ou coche « La copier aussi dans l'ISO » à l'étape 3 et refais l'ISO.", dossierSauvegarde), "Tweakium", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!wtgDemande && SauvegardeDansIso && partsSauvegarde.Any(x => x.Case != null && x.Case.IsChecked == true) && !string.Equals(iso, IsoTweakium.IsoAvecSauvegarde, StringComparison.OrdinalIgnoreCase))
            {
                if (U.Question("Ta sauvegarde part dans l'ISO de l'étape 3, pas directement sur la clé. Clique d'abord « Créer l'ISO », puis « Créer la clé ».\n\nCréer quand même la clé sans ta sauvegarde ?", "Tweakium", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            }
            try
            {
                long tailleIso = new FileInfo(iso).Length;
                if (tailleIso > cle.Taille * 97 / 100)
                {
                    U.Question(L.F("L'ISO ({0}) ne rentre pas sur cette clé ({1}). Prends une clé plus grande, ou décoche des dossiers de ta sauvegarde puis refais l'ISO.", U.Taille(tailleIso), U.Taille(cle.Taille)), "Tweakium", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }
            catch { }
            string schema = Etapes.C("Schema") == "MBR" ? "MBR" : "GPT";
            bool wtg = Etapes.C("Mode") == "WTG";
            string fs = wtg || Etapes.C("Fs") == "NTFS" ? "NTFS" : "FAT32";
            int cluster; int.TryParse(Etapes.C("Cluster") ?? "0", out cluster);
            int passes = 0; if (Etapes.O("BlocsDefectueux")) int.TryParse(Etapes.C("Passes") ?? "1", out passes);
            string nom = System.Text.RegularExpressions.Regex.Replace((nomVolume.Text ?? "").Trim(), @"[^\w \-]", "");
            if (nom.Length == 0) nom = "WINSTALL";
            string label = fs == "FAT32" ? nom.ToUpperInvariant().Substring(0, Math.Min(11, nom.Length)) : nom.Substring(0, Math.Min(32, nom.Length));
            string desc = cle.Nom + ", " + Math.Round(cle.Taille / 1073741824.0) + " Go, disque n°" + cle.Numero + (cle.Lettres.Length > 0 ? ", " + cle.Lettres : "");
            string resume = "Schéma " + schema + ", " + fs + (cluster > 0 ? ", unités de " + cluster + " octets" : "") + ", nom « " + label + " »" +
                            (wtg ? ", Windows To Go" : ", installation standard") + (!Etapes.O("Rapide") ? ", formatage complet" : "") +
                            (passes > 0 ? ", test des blocs (" + U.Pluriel(passes, "passage", "passages") + ")" : "") + CleReglee.Resume(wtg);
            if (Programme.Simulation)
            {
                U.Question("Mode simulation : la clé " + desc + " n'est pas effacée.\n\nOptions choisies : " + resume, "Tweakium", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            // Une seule confirmation (choix d'Abel) : elle nomme le disque, sa taille, son numéro et ses lettres.
            string m1 = "TOUT CE QUI EST SUR CE DISQUE SERA EFFACÉ :\n\n    " + desc + "\n\npour y mettre :\n    " + iso + "\n\n" + resume + "\n\nVérifie que c'est le bon disque. Débranche tes autres clés et disques externes pour éviter toute erreur.\n\nEffacer ce disque et créer la clé ?";
            if (U.Question(m1, "Tweakium : effacer la clé ?", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            var choix = new Hashtable();
            choix["Schema"] = schema; choix["Fs"] = fs; choix["Cluster"] = cluster.ToString(); choix["Mode"] = wtg ? "WTG" : "Standard"; choix["Passes"] = passes.ToString();
            Moteur.Appeler("Start-CreationCle", Moteur.P("Numero", cle.Numero, "Iso", iso, "Choix", choix, "OptionsXml", OptionsXml(), "CompteSaisi", nomCompte.Text, "NomVolume", nomVolume.Text, "DossierTweakium", CleReglee.Preparer(wtg)));
        }
    }

    // ----- Page Après réinstallation -----
    public class PageApres : Page
    {
        static readonly string[][] EtapesApres =
        {
            new[] { "Fichiers", "Fichiers (Bureau, Documents, Images, sauvegardes de jeux…)" },
            new[] { "Applis", "Applis (réinstallées avec winget)" },
            new[] { "Pilotes", "Pilotes sauvegardés" },
            new[] { "Wifi", "Réseaux Wi-Fi" }
        };
        // Langues proposées à l'étape 3 (Windows Update les fournit à toutes les éditions de Windows 11).
        static readonly string[] LanguesWindows = { "fr-FR", "fr-CA", "en-US", "en-GB", "de-DE", "es-ES", "it-IT", "pt-PT", "pt-BR", "nl-NL", "ar-SA", "ja-JP" };
        readonly Dictionary<string, CheckBox> cases = new Dictionary<string, CheckBox>();
        string dossier;
        TextBlock texte, texteSauvegarde, texteLangue;
        string langue;
        // Une étape réussie fait descendre la page jusqu'à la suivante (Enchainement.cs).
        public Enchainement Enchaine;

        public PageApres()
        {
            Cle = "Après réinstallation"; Titre = "Après réinstallation"; Glyphe = "E895";
            SousTitre = "Tout remettre en place après la réinstallation, dans l'ordre.";
        }

        // Même présentation que la page Réinstallation : étapes numérotées de couleur, une phrase chacune, le détail derrière
        // « Détails », un bouton principal de la couleur de l'étape. Dans l'ordre : ton profil, l'activation, la langue, ta
        // sauvegarde, les pilotes, puis un redémarrage.
        protected override void Remplir()
        {
            StackPanel corps;
            // 1. Profil : celui de la sauvegarde, sinon un profil selon l'usage
            Enchaine = new Enchainement(this);
            Border a1, a2, a3, a4, a5, a6;
            Liste.Children.Add(a1 = Etapes.Etape(1, Couleur, "Recharger ton profil", "Tes réglages d'avant : Tweakium les coche, tu vérifies, puis tu appliques.",
                "Le profil est dans ta sauvegarde (dossier « Sauvegarde-PC-… » de la page Réinstallation, sur un autre disque) : tes réglages, tes scripts, tes logiciels, les entrées masquées du clic droit et tes réponses aux questions.\nPas de sauvegarde ? Choisis un profil selon l'usage de ton PC.", out corps));
            texte = Etapes.Note(L.T("Recherche de ta sauvegarde sur tes autres disques…"));
            corps.Children.Add(texte);
            Etapes.Boutons(corps,
                Etapes.Principal("Recharger mon profil", RechargerProfil, "E8E5", Couleur),
                U.Bouton("Profil selon l'usage", PageAccueil.OptimiserPC, null, "E945"),
                U.Bouton("Choisir la sauvegarde", Choisir, null, "E8DA"),
                U.Bouton("Autre fichier", delegate { if (Profils.Importer(null)) Enchaine.Faite(1); }, null, "E8B7"));

            // 2. Activation (uniquement les moyens officiels)
            Liste.Children.Add(a2 = Etapes.Etape(2, Couleur, "Activer Windows", "Ta licence revient seule si tu as remis la même édition. Sinon, entre ta clé.",
                "Uniquement les moyens officiels : licence liée à ton compte Microsoft ou à ta carte mère. Aucun outil d'activation pirate n'est inclus.\nAprès un changement de matériel, l'utilitaire de résolution des problèmes (Paramètres > Activation > Résoudre les problèmes) réactive une licence numérique liée à ton compte Microsoft.", out corps));
            Etapes.Boutons(corps,
                Etapes.Principal("État de la licence", delegate { U.FenetrePS("État de la licence", "cscript.exe //nologo \"$env:SystemRoot\\System32\\slmgr.vbs\" /dli; cscript.exe //nologo \"$env:SystemRoot\\System32\\slmgr.vbs\" /xpr", true); }, "E9D9", Couleur),
                U.Bouton("Clé de la carte mère", delegate { U.FenetrePS("Clé du BIOS / UEFI", "$k = (Get-CimInstance -ClassName SoftwareLicensingService).OA3xOriginalProductKey; if ($k) { Write-Host \"Clé d'origine du PC : $k\" -ForegroundColor Green; Write-Host (\"Édition prévue : \" + (Get-CimInstance -ClassName SoftwareLicensingService).OA3xOriginalProductKeyDescription) } else { Write-Host \"Aucune clé dans la carte mère (PC monté soi-même ou licence achetée à part).\" -ForegroundColor Yellow }", true); }, null, "E8D7"),
                U.Bouton("Entrer une clé produit", delegate { U.FenetrePS("Entrer une clé produit", "$k = Read-Host \"Clé produit (XXXXX-XXXXX-XXXXX-XXXXX-XXXXX)\"; if ($k -match \"^([A-Z0-9]{5}-){4}[A-Z0-9]{5}$\") { cscript.exe //nologo \"$env:SystemRoot\\System32\\slmgr.vbs\" /ipk $k; cscript.exe //nologo \"$env:SystemRoot\\System32\\slmgr.vbs\" /ato } else { Write-Host \"Format de clé invalide.\" -ForegroundColor Red }", false); }, null, "E8D7"),
                U.Bouton("Paramètres > Activation", delegate { U.Lancer("ms-settings:activation", null); }, null, "E713"));

            // 3. Langue : celle de Tweakium proposée quand Windows n'y est pas (une ISO anglaise, par exemple).
            Liste.Children.Add(a3 = Etapes.Etape(3, Couleur, "Windows dans ta langue", "Seulement si Windows n'est pas déjà dans ta langue.",
                "Elle vient de Windows Update : il faut Internet, et que Windows Update ne soit pas coupé. Déconnecte-toi ensuite (ou redémarre) pour voir Windows dans cette langue.\nSi tu as ajouté ta langue dans l'ISO (page Réinstallation, étape 3), Windows y est déjà : rien à faire ici.", out corps));
            var pc = ContenuIso.LangueDuPc;
            string codePc = pc != null ? pc.Name : null;
            string voulue = codePc, deTweakium;
            if ((pc == null || !string.Equals(pc.TwoLetterISOLanguageName, L.Code, StringComparison.OrdinalIgnoreCase)) &&
                new Dictionary<string, string> { { "fr", "fr-FR" }, { "en", "en-US" }, { "es", "es-ES" }, { "pt", "pt-BR" }, { "de", "de-DE" } }.TryGetValue(L.Code ?? "", out deTweakium))
                voulue = deTweakium;
            var codes = new List<string>();
            var noms = new List<string>();
            foreach (string c in new[] { voulue, codePc }.Concat(LanguesWindows))
            {
                if (string.IsNullOrEmpty(c) || codes.Contains(c, StringComparer.OrdinalIgnoreCase)) continue;
                try
                {
                    string nom = new CultureInfo(c).NativeName;
                    codes.Add(c);
                    noms.Add(nom.Length > 0 ? char.ToUpper(nom[0], CultureInfo.CurrentCulture) + nom.Substring(1) : nom);
                }
                catch { }
            }
            var menu = new Deroulant(300);
            menu.Bouton.HorizontalAlignment = HorizontalAlignment.Left;
            menu.Bouton.Margin = new Thickness(0, 0, 0, 6);
            menu.Options(noms, -1);
            menu.Choisi = delegate (int k) { if (k >= 0 && k < codes.Count) { langue = codes[k]; menu.Poser(k, null); MajLangue(); } };
            langue = codes.Count > 0 ? codes[0] : "en-US";
            menu.Poser(0, null);
            corps.Children.Add(menu.Bouton);
            texteLangue = Etapes.Note("");
            corps.Children.Add(texteLangue);
            MajLangue();
            Etapes.Boutons(corps,
                Etapes.Principal("Installer cette langue", delegate { string lg = langue; Enchaine.ApresFin("Langue " + lg, 3); U.FenetrePS("Langue " + lg, "Write-Host 'Téléchargement et installation de " + lg + " (plusieurs minutes)...' -ForegroundColor Cyan; Install-Language -Language '" + lg + "' -CopyToSettings; Write-Host 'Installée.' -ForegroundColor Green; Get-InstalledLanguage | Format-Table -AutoSize", false); }, "E896", Couleur),
                U.Bouton("La mettre par défaut", delegate { string lg = langue; Enchaine.ApresFin("Langue par défaut " + lg, 3); U.FenetrePS("Langue par défaut " + lg, "Set-SystemPreferredUILanguage -Language '" + lg + "'; Set-WinUILanguageOverride -Language '" + lg + "'; Set-WinUserLanguageList -LanguageList '" + lg + "' -Force; Copy-UserInternationalSettingsToSystem -WelcomeScreen $true -NewUser $true; Write-Host 'Fait. Déconnecte-toi (ou redémarre) pour voir Windows dans cette langue.' -ForegroundColor Green", false); }, null, "E8AB"),
                U.Bouton("Langues installées", delegate { U.FenetrePS("Langues installées", "Get-InstalledLanguage | Format-Table -AutoSize; Write-Host \"Langue d'affichage : $(Get-SystemPreferredUILanguage)\"", true); }, null, "E8FD"),
                U.Bouton("Paramètres > Langue", delegate { U.Lancer("ms-settings:regionlanguage", null); }, null, "E713"));

            // 4. Ta sauvegarde : fichiers, applis, pilotes sauvegardés, Wi-Fi
            Liste.Children.Add(a4 = Etapes.Etape(4, Couleur, "Remettre ta sauvegarde", "Coche ce qui revient, puis clique « Tout remettre ».",
                "Le dossier de sauvegarde est celui de l'étape 1. Les fichiers déjà là ne sont pas écrasés s'ils sont plus récents ; une fenêtre montre l'avancement.\nSi tu as installé Windows avec l'ISO de Tweakium (page Réinstallation, étape 3), ta sauvegarde a déjà été remise à ta première session.", out corps));
            foreach (var x in EtapesApres)
            {
                var cb = Etapes.Option(null, x[1], true, null);
                cases[x[0]] = cb;
                corps.Children.Add(cb);
            }
            texteSauvegarde = Etapes.Note("");
            texteSauvegarde.Margin = new Thickness(0, 4, 0, 6);
            corps.Children.Add(texteSauvegarde);
            Etapes.Boutons(corps, Etapes.Principal("Tout remettre", ToutRemettre, "E768", Couleur));
            corps.Children.Add(Progression.Zone("Après réinstallation"));

            // 5. Pilotes à jour
            Liste.Children.Add(a5 = Etapes.Etape(5, Couleur, "Mettre tes pilotes à jour", "Carte graphique, carte mère, réseau : les dernières versions, sans les surcouches des marques.", null, out corps));
            Etapes.Boutons(corps, Etapes.Principal("Ouvrir la page Pilotes", delegate { FenetrePrincipale.Instance.Montrer("Pilotes"); }, "E72A", Couleur));

            // 6. Redémarrer : la langue, les pilotes et certains réglages ne sont pris en compte qu'après.
            Liste.Children.Add(a6 = Etapes.Etape(6, Couleur, "Redémarrer", "La langue, les pilotes et certains réglages s'appliquent après un redémarrage.", null, out corps));
            Etapes.Boutons(corps, Etapes.Principal("Redémarrer le PC", delegate
            {
                if (!U.Oui("Redémarrer maintenant ?")) return;
                if (Programme.Simulation) { Journal.Ecrire("(simulation) Le PC n'est pas redémarré.", "Attention"); return; }
                U.Lancer(Path.Combine(Environment.SystemDirectory, "shutdown.exe"), "/r /t 0");
            }, "E777", Couleur));

            // Chaque étape réussie fait descendre la page jusqu'à la suivante : profil chargé, langue installée, sauvegarde
            // remise. L'activation et les pilotes n'ont pas de « réussi » sûr : tu descends toi-même.
            Enchaine.Etape(1, a1, Couleur); Enchaine.Etape(2, a2, Couleur); Enchaine.Etape(3, a3, Couleur);
            Enchaine.Etape(4, a4, Couleur); Enchaine.Etape(5, a5, Couleur); Enchaine.Etape(6, a6, Couleur);
            Enchaine.ApresFin("Après réinstallation", 4);

            string trouve = null;
            U.Fond(delegate { trouve = Trouver(); }, delegate { if (dossier == null) dossier = trouve; MajTexte(); });
        }

        public override void Affichee() { if (Enchaine != null) Enchaine.Reprendre(); }   // une étape a réussi pendant que tu étais ailleurs

        // Ligne sous le menu des langues : Windows y est-il déjà ?
        void MajLangue()
        {
            var pc = ContenuIso.LangueDuPc;
            bool deja = pc != null && string.Equals(pc.Name, langue, StringComparison.OrdinalIgnoreCase);
            texteLangue.Text = L.T(deja ? "Windows est déjà dans cette langue : rien à faire." : "Windows Update la télécharge : il faut Internet, quelques minutes.");
        }

        // Profil de la sauvegarde (étape 1) : coche tes réglages ; tu vérifies puis tu appliques.
        void RechargerProfil()
        {
            if (dossier == null || !Directory.Exists(dossier)) { U.Question("Aucune sauvegarde trouvée : branche le disque et clique « Choisir le dossier de sauvegarde », ou choisis un profil selon l'usage.", "Tweakium", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            string f = Path.Combine(dossier, "profil-tweakium.json");
            if (!File.Exists(f)) f = Path.Combine(dossier, "profil-tweaker-abel.json");   // sauvegarde faite avec l'ancien nom
            if (File.Exists(f)) { if (Profils.Importer(f)) Enchaine.Faite(1); }
            else U.Question("Pas de profil dans cette sauvegarde. Choisis un profil selon l'usage, ou « Charger un autre fichier ».", "Tweakium", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        // La sauvegarde venue avec Windows (dans l'ISO) d'abord, puis celle que l'ISO a notée (restée sur son disque), sinon le
        // dossier « Sauvegarde-PC-… » le plus récent des autres disques.
        public static string Trouver()
        {
            if (Directory.Exists(CleReglee.SauvegardeVenue)) return CleReglee.SauvegardeVenue;
            try
            {
                string note = Path.Combine(CleReglee.SurLeNouveauPc, CleReglee.NoteSauvegarde);
                string nom = File.Exists(note) ? (File.ReadAllLines(note).FirstOrDefault() ?? "").Trim() : "";
                string x = nom.Length > 0 ? TrouverSurDisques(nom) : null;
                if (x != null) return x;
            }
            catch { }
            return TrouverSurDisques();
        }

        // nom : le dossier précis d'une sauvegarde (« Sauvegarde-PC-2026-12-04_18-10 »), sinon le plus récent.
        public static string TrouverSurDisques(string nom = null)
        {
            string sys = (Environment.GetEnvironmentVariable("SystemDrive") ?? "C:").TrimEnd('\\') + "\\";
            foreach (var d in DriveInfo.GetDrives())
            {
                try
                {
                    if (string.Equals(d.Name, sys, StringComparison.OrdinalIgnoreCase) || (d.DriveType != DriveType.Fixed && d.DriveType != DriveType.Removable) || !d.IsReady) continue;
                    var x = Directory.GetDirectories(d.RootDirectory.FullName, nom ?? "Sauvegarde-PC-*").OrderByDescending(s => s, StringComparer.OrdinalIgnoreCase).FirstOrDefault();
                    if (x != null) return x;
                }
                catch { }
            }
            return null;
        }

        // Étapes 1 et 4 : la sauvegarde trouvée (son nom et son disque, le chemin complet en info-bulle).
        void MajTexte()
        {
            if (dossier == null)
            {
                texte.Text = L.T("Aucune sauvegarde trouvée sur tes autres disques : branche le disque puis clique « Choisir la sauvegarde ».");
                texteSauvegarde.Text = L.T("Choisis d'abord ta sauvegarde (étape 1).");
                texte.ToolTip = texteSauvegarde.ToolTip = null;
                return;
            }
            string nom = Path.GetFileName(dossier.TrimEnd('\\'));
            texte.Text = string.Equals(dossier, CleReglee.SauvegardeVenue, StringComparison.OrdinalIgnoreCase)
                ? L.T("Ta sauvegarde est venue avec Windows.")
                : L.F("Ta sauvegarde : {0}, sur {1}", nom, Path.GetPathRoot(dossier).TrimEnd('\\'));
            texteSauvegarde.Text = L.F("Depuis : {0}", dossier);
            texte.ToolTip = texteSauvegarde.ToolTip = dossier;
        }

        void Choisir()
        {
            using (var d = new System.Windows.Forms.FolderBrowserDialog())
            {
                d.Description = L.T("Choisis le dossier « Sauvegarde-PC-… » créé avant le formatage");
                if (d.ShowDialog() == System.Windows.Forms.DialogResult.OK) { dossier = d.SelectedPath; MajTexte(); }
            }
        }

        void ToutRemettre()
        {
            if (dossier == null || !Directory.Exists(dossier)) { U.Question("Choisis d'abord le dossier de sauvegarde.", "Tweakium", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            var choix = EtapesApres.Where(x => cases[x[0]].IsChecked == true).ToList();
            if (choix.Count == 0) return;
            string msg = "Remettre depuis :\n" + dossier + "\n\n" + string.Join("\n", choix.Select(x => "  •  " + x[1]).ToArray()) + "\n\nLes fichiers déjà présents ne sont pas écrasés s'ils sont plus récents. Une fenêtre montre la progression.";
            if (U.Question(msg, "Tweakium : après réinstallation", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            Moteur.Appeler("Start-AssistantApres", Moteur.P("Source", dossier, "Etapes", choix.Select(x => x[0]).ToArray()));
        }
    }
}
