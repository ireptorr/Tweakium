// Tweakium : page « Nvidia », tout ce que fait le panneau de configuration Nvidia, sans l'installer.
// Réglages 3D (profils du pilote), écrans (définition, fréquence, couleurs de sortie, mise à l'échelle, vibrance,
// teinte, couleurs du bureau, résolutions personnalisées), G-SYNC, et quelques options du bureau.
// Tout passe par Nv (Nvapi.cs) et par Windows. En simulation, rien n'est enregistré.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Tweakium
{
    // ----- Liste déroulante dans le style de Tweakium (bouton + menu), sans la ComboBox de Windows -----
    public class Deroulant
    {
        public readonly Button Bouton;
        readonly TextBlock texte;
        readonly Popup pop;
        readonly StackPanel liste;
        readonly double largeur;
        List<string> libelles = new List<string>();
        int choisi = -1;
        public Action<int> Choisi;

        public Deroulant(double largeur)
        {
            this.largeur = largeur;
            Bouton = new Button();
            var st = U.Style("Bouton");
            if (st != null) Bouton.Style = st;
            Bouton.Width = largeur;
            Bouton.Padding = new Thickness(12, 6, 10, 6);
            Bouton.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            var g = U.Grille("*", "Auto");
            g.Width = largeur - 26;
            texte = U.Texte("", Coul.Texte, Police.Corps);
            texte.TextWrapping = TextWrapping.NoWrap;
            texte.TextTrimming = TextTrimming.CharacterEllipsis;
            texte.VerticalAlignment = VerticalAlignment.Center;
            var chevron = U.Glyphe("E70D", 10, Coul.Sous);
            chevron.Margin = new Thickness(8, 0, 0, 0);
            U.Cellule(g, texte, 0); U.Cellule(g, chevron, 1);
            Bouton.Content = g;
            pop = new Popup();
            pop.PlacementTarget = Bouton;
            pop.Placement = PlacementMode.Bottom;
            pop.StaysOpen = false;
            pop.AllowsTransparency = true;
            pop.VerticalOffset = 4;
            var cadre = new Border();
            cadre.Background = Coul.P(Coul.Surface);
            cadre.BorderBrush = Coul.P(Coul.BordMoyen);
            cadre.BorderThickness = new Thickness(1);
            cadre.CornerRadius = new CornerRadius(8);
            cadre.Padding = new Thickness(4);
            cadre.MinWidth = largeur;
            cadre.MaxWidth = Math.Max(largeur, 420);
            var sv = new ScrollViewer();
            sv.MaxHeight = 380;
            sv.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            liste = new StackPanel();
            sv.Content = liste;
            cadre.Child = sv;
            pop.Child = cadre;
            Bouton.Click += delegate { Construire(); pop.IsOpen = true; };
        }

        public void Options(IList<string> l, int index) { libelles = new List<string>(l); Poser(index, null); }

        // index = option affichée ; libre = texte affiché si aucune option ne correspond.
        public void Poser(int index, string libre)
        {
            choisi = index;
            texte.Text = L.T(index >= 0 && index < libelles.Count ? libelles[index] : (libre ?? ""));
            Bouton.ToolTip = texte.Text;
        }

        void Construire()
        {
            liste.Children.Clear();
            for (int i = 0; i < libelles.Count; i++)
            {
                int k = i;
                var b = new Border();
                b.CornerRadius = new CornerRadius(6);
                b.Padding = new Thickness(8, 8, 12, 8);
                b.Background = Coul.P(Coul.Surface);
                b.Cursor = Cursors.Hand;
                var g = U.Grille("Auto", "*");
                var coche = U.Glyphe("E73E", 11, Coul.Texte);
                coche.Width = 18;
                coche.Visibility = i == choisi ? Visibility.Visible : Visibility.Hidden;
                var t = U.Texte(libelles[i], i == choisi ? Coul.Texte : Coul.Sous, Police.Corps);
                if (i == choisi) t.FontWeight = FontWeights.SemiBold;
                U.Cellule(g, coche, 0); U.Cellule(g, t, 1);
                b.Child = g;
                U.Survol(b, Coul.Surface);
                b.MouseLeftButtonUp += delegate
                {
                    pop.IsOpen = false;
                    if (k == choisi) return;
                    if (Choisi != null) U.Proteger(delegate { Choisi(k); });
                };
                liste.Children.Add(b);
            }
        }
    }

    // ----- Curseur « ━━━━▮──── 50 % » (comme les curseurs du panneau Nvidia) -----
    // Change : à chaque cran, pendant qu'on glisse (le réglage se voit tout de suite).
    // Fin : une demi-seconde après le dernier cran (pour enregistrer une seule fois).
    public class Curseur
    {
        public readonly Grid Visuel;
        readonly Slider barre;
        readonly TextBlock valeur;
        readonly DispatcherTimer attente;
        public int Min, Max, Pas, Actuel;
        public Func<int, string> Format;
        public Action<int> Change, Fin;
        bool pose;
        static ControlTemplate gabarit;

        public Curseur(int min, int max, int pas, Func<int, string> format)
        {
            Min = min; Max = max; Pas = pas; Format = format;
            barre = new Slider();
            barre.Template = Gabarit();
            barre.Minimum = min; barre.Maximum = max;
            barre.SmallChange = pas; barre.LargeChange = pas * 2;
            barre.TickFrequency = pas; barre.IsSnapToTickEnabled = true;
            barre.IsMoveToPointEnabled = true;
            barre.Width = 230;
            barre.VerticalAlignment = VerticalAlignment.Center;
            barre.Foreground = Coul.P(Coul.Texte);
            barre.BorderBrush = Coul.PA(Coul.Texte, 0x30);
            barre.Background = Coul.P(Coul.Carte);
            barre.FocusVisualStyle = null;
            barre.Cursor = Cursors.Hand;
            valeur = U.Gras("", Coul.Texte, Police.Corps);
            valeur.Width = 54;
            valeur.TextAlignment = TextAlignment.Right;
            valeur.VerticalAlignment = VerticalAlignment.Center;
            Visuel = U.Grille("Auto", "Auto");
            Visuel.VerticalAlignment = VerticalAlignment.Center;
            U.Cellule(Visuel, barre, 0);
            U.Cellule(Visuel, valeur, 1);
            attente = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            attente.Tick += delegate { attente.Stop(); if (Fin != null) Fin(Actuel); };
            barre.ValueChanged += delegate
            {
                int v = Math.Max(Min, Math.Min(Max, (int)Math.Round(barre.Value)));
                valeur.Text = L.T(Format(v));
                if (pose || v == Actuel) { Actuel = v; return; }
                Actuel = v;
                if (Change != null) Change(v);
                attente.Stop(); attente.Start();
            };
        }

        // Place le curseur sans rien appliquer.
        public void Poser(int v)
        {
            Actuel = Math.Max(Min, Math.Min(Max, v));
            pose = true;
            try { barre.Minimum = Min; barre.Value = Actuel; } finally { pose = false; }
            valeur.Text = L.T(Format(Actuel));
        }

        // Rail fin, partie remplie à gauche, poignée rectangulaire (ni pilule ni rond).
        static ControlTemplate Gabarit()
        {
            if (gabarit != null) return gabarit;
            const string x = @"<ControlTemplate xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"" xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"" TargetType=""Slider"">
  <Grid Background=""Transparent"" Height=""26"">
    <Border Height=""4"" CornerRadius=""1"" VerticalAlignment=""Center"" Background=""{TemplateBinding BorderBrush}""/>
    <Track x:Name=""PART_Track"">
      <Track.DecreaseRepeatButton>
        <RepeatButton Focusable=""False"" OverridesDefaultStyle=""True"">
          <RepeatButton.Template><ControlTemplate TargetType=""RepeatButton""><Grid Background=""Transparent""><Border Height=""4"" CornerRadius=""1"" VerticalAlignment=""Center"" Background=""{Binding Foreground, RelativeSource={RelativeSource AncestorType=Slider}}""/></Grid></ControlTemplate></RepeatButton.Template>
        </RepeatButton>
      </Track.DecreaseRepeatButton>
      <Track.IncreaseRepeatButton>
        <RepeatButton Focusable=""False"" OverridesDefaultStyle=""True"">
          <RepeatButton.Template><ControlTemplate TargetType=""RepeatButton""><Grid Background=""Transparent""/></ControlTemplate></RepeatButton.Template>
        </RepeatButton>
      </Track.IncreaseRepeatButton>
      <Track.Thumb>
        <Thumb OverridesDefaultStyle=""True"">
          <Thumb.Template><ControlTemplate TargetType=""Thumb""><Border Width=""12"" Height=""20"" CornerRadius=""3"" BorderThickness=""2"" Background=""{Binding Foreground, RelativeSource={RelativeSource AncestorType=Slider}}"" BorderBrush=""{Binding Background, RelativeSource={RelativeSource AncestorType=Slider}}""/></ControlTemplate></Thumb.Template>
        </Thumb>
      </Track.Thumb>
    </Track>
  </Grid>
</ControlTemplate>";
            gabarit = (ControlTemplate)System.Windows.Markup.XamlReader.Parse(x);
            return gabarit;
        }
    }

    // ----- Un réglage du panneau : une ou plusieurs valeurs du pilote, et les choix proposés -----
    public class NvOption
    {
        public string Nom;
        public uint?[] Vals;      // une valeur par identifiant ; null = n'importe laquelle (non écrite)
        public NvOption(string nom, params uint?[] vals) { Nom = nom; Vals = vals; }
    }

    public class NvLigne
    {
        public string Nom, Desc, Niveau = "S", Rubrique, Conseil;
        public string Avis, Pourquoi;      // le conseil en clair (Avis, quand il n'y a pas une seule bonne valeur) et pourquoi
        public uint[] Ids;
        public List<NvOption> Options = new List<NvOption>();
        public bool Saisie;       // « Autre valeur… » (un nombre) pour le premier identifiant
        public string Unite;
        public bool Interrupteur { get { return Options.Count == 2 && !Saisie; } }

        public NvLigne(string rubrique, string nom, string desc, params uint[] ids) { Rubrique = rubrique; Nom = nom; Desc = desc; Ids = ids; }
        public NvLigne O(string nom, params uint?[] vals) { Options.Add(new NvOption(nom, vals)); return this; }
        // Conseil : conseil = une option (reprise par « Réglages conseillés pour jouer »), ou null avec un avis en clair.
        public NvLigne C(string conseil, string avis, string pourquoi) { Conseil = conseil; Avis = avis; Pourquoi = pourquoi; return this; }

        public string NomOption(uint v)
        {
            foreach (var o in Options) if (o.Vals.Length > 0 && o.Vals[0] == v) return o.Nom;
            return Saisie ? v + (Unite ?? "") : "0x" + v.ToString("X8");
        }
    }

    // État lu d'une ligne pour un profil.
    public class NvEtat
    {
        public uint[] Valeurs;
        public bool[] DansProfil, ParToi;
        public int Option = -1;
        public bool Change { get { return ParToi.Any(x => x); } }
    }

    public static class NvPanneau
    {
        public const uint FORCEOFF = 0x08416747, FORCEON = 0x47814940, PASSIVE = 0x60925292, DEMI = 0x32610244, RAPIDE = 0x18888888;
        public const uint DECHIRURE_NON = 0x96861077, DECHIRURE_OUI = 0x99941284;

        static List<NvLigne> lignes;
        public static List<NvLigne> Lignes { get { if (lignes == null) lignes = Creer(); return lignes; } }

        // Les réglages 3D du panneau Nvidia, avec leurs noms de la version française du panneau.
        static List<NvLigne> Creer()
        {
            var l = new List<NvLigne>();
            const string IPS = "Images par seconde et latence", SYNC = "Synchronisation et G-SYNC", IMG = "Qualité de l'image", TEX = "Filtrage des textures", AA = "Anticrénelage (bords lisses)", SYS = "Cache, OpenGL et Vulkan";

            l.Add(new NvLigne(IPS, "Mode faible latence", "Le processeur prépare moins d'images à l'avance : le jeu réagit plus vite quand tu bouges la souris ou appuies sur une touche (quelques millisecondes de moins). « Ultra » envoie chaque image juste à temps.", 0x007BA09E, 0x0005F543, 0x10835000)
                .O("Désactivé", 0, 0, 0).O("Activé", 1, 1, 0).O("Ultra", 1, 2, 1)
                .C("Activé", null, "Plus de réactivité sans perdre d'images par seconde. « Ultra » gagne encore un peu mais peut faire de petites saccades quand le processeur est à fond. Si un jeu propose NVIDIA Reflex, active Reflex dans le jeu : il fait mieux et remplace ce réglage."));
            var frl = new NvLigne(IPS, "Limite de fréquence d'images max", "Le jeu ne dépasse jamais ce nombre d'images par seconde. La carte travaille moins : moins de chaleur et de bruit, et une image plus régulière.", 0x10835002);
            frl.O("Désactivée", 0);
            foreach (uint f in new uint[] { 30, 60, 75, 90, 97, 120, 141, 144, 160, 162, 165, 200, 237, 240, 360 }) frl.O(f + " i/s", f);
            frl.Saisie = true; frl.Unite = " i/s";
            frl.C(null, "Avec G-SYNC : 3 de moins que la fréquence de ton écran. Sans G-SYNC : Désactivée", "Juste sous la fréquence de l'écran, G-SYNC reste toujours actif et la synchronisation verticale n'ajoute aucun retard. Sans G-SYNC, limiter ne fait que perdre un peu de réactivité.");
            l.Add(frl);
            var bg = new NvLigne(IPS, "Limite de fréquence d'images en arrière-plan", "Quand tu quittes le jeu sans le fermer (Alt+Tab, clic sur l'autre écran), il ralentit à ce nombre d'images par seconde. La carte chauffe et consomme moins pendant ce temps.", 0x10835005);
            bg.O("Désactivée", 0);
            foreach (uint f in new uint[] { 5, 10, 20, 30, 60 }) bg.O(f + " i/s", f);
            bg.Saisie = true; bg.Unite = " i/s";
            bg.C(null, "30 i/s, ou Désactivée si tu regardes souvent le jeu sur un écran en cliquant sur l'autre", "Ça ne change rien quand tu joues. Mais avec deux écrans, un clic sur l'autre écran fait aussi passer le jeu en arrière-plan : il devient saccadé.");
            l.Add(bg);
            l.Add(new NvLigne(IPS, "Mode de gestion de l'alimentation", "Dit si la carte peut baisser sa vitesse quand le jeu lui demande peu. « Performances maximales » la garde à pleine vitesse tant qu'un jeu tourne.", 0x1057EB71)
                .O("Normal", 5).O("Performances maximales", 1).O("Adaptatif", 0).O("Performances constantes", 3)
                .C("Performances maximales", null, "Évite les petites baisses d'images par seconde quand la carte remonte en vitesse. Elle consomme un peu plus, parfois même sur le bureau quand un navigateur utilise la carte : si ça te gêne, choisis-le plutôt jeu par jeu (« Un jeu précis… »)."));
            l.Add(new NvLigne(IPS, "Taux de rafraîchissement préféré", "Si un jeu demande une fréquence plus basse que ton écran (60 Hz par exemple), Nvidia lui donne quand même la plus haute.", 0x0064B541)
                .O("Contrôlé par l'application", 0).O("Le plus élevé disponible", 1)
                .C("Le plus élevé disponible", null, "Plus d'images affichées par seconde : les mouvements sont plus fluides et l'écran réagit plus vite. Ne joue que sur les jeux en plein écran ; sans effet ailleurs."));

            l.Add(new NvLigne(SYNC, "Synchronisation verticale", "L'image attend que l'écran soit prêt : plus de « déchirure » (image coupée en deux quand tu tournes vite). Mais si le jeu va plus vite que l'écran, ça ajoute du retard.", 0x00A879CF, 0x005A375C)
                .O("Utiliser le paramètre de l'application 3D", PASSIVE, null).O("Désactivée", FORCEOFF, null).O("Activée", FORCEON, DECHIRURE_NON)
                .O("Rapide", RAPIDE, null).O("Adaptative", FORCEON, DECHIRURE_OUI).O("Adaptative (demi-taux de rafraîchissement)", DEMI, DECHIRURE_OUI)
                .C(null, "Avec G-SYNC : Activée ici (et coupée dans le jeu). Sans G-SYNC : Utiliser le paramètre de l'application 3D", "Avec G-SYNC, elle ne sert qu'au moment où le jeu dépasse la fréquence de l'écran : plus aucune déchirure, et avec la limite d'images juste en dessous, aucun retard. Sans G-SYNC, c'est un choix : image propre mais plus de retard, ou très réactif avec des déchirures."));
            l.Add(new NvLigne(SYNC, "G-SYNC (tous les écrans compatibles)", "L'écran change sa fréquence pour suivre le jeu, image par image : ni déchirure ni saccade, même quand le jeu descend sous la fréquence de l'écran.", 0x1094F157, 0x1094F1F7, 0x1194F158)
                .O("Désactivé", 0, 0, 0).O("Plein écran", 1, 1, 1).O("Plein écran et fenêtré", 1, 2, 2)
                .C(null, "Plein écran et fenêtré", "Beaucoup de jeux récents tournent en « fenêtré sans bordure » : sans ce choix, G-SYNC n'y marche pas. Si une appli scintille ou saccade (navigateur, vidéo), repasse sur « Plein écran »."));
            l.Add(new NvLigne(SYNC, "Technologie d'écran", "Sert surtout pour un jeu précis : « Fréquence fixe » coupe G-SYNC dans ce jeu seulement.", 0x10A879CF)
                .O("G-SYNC compatible", 0).O("Fréquence fixe", 4).O("G-SYNC coupé", 1)
                .C(null, "G-SYNC compatible", "Ne change que pour un jeu qui scintille ou saccade avec G-SYNC : choisis ce jeu avec « Un jeu précis… » puis « Fréquence fixe »."));
            l.Add(new NvLigne(SYNC, "Indicateur G-SYNC à l'écran", "Écrit « G-SYNC » en haut de l'image quand il est en marche dans le jeu.", 0x008DF510).O("Désactivé", 0).O("Activé", 4)
                .C(null, "Désactivé", "Active-le quelques minutes pour vérifier que G-SYNC marche dans tes jeux, puis coupe-le."));

            l.Add(new NvLigne(IMG, "Mise à l'échelle de l'image (NIS)", "Le jeu calcule une image plus petite, puis Nvidia l'agrandit et l'affine : beaucoup plus d'images par seconde, image un peu moins fine. Une fois activé, choisis une définition plus basse dans le jeu.", 0x10444444).O("Désactivée", 0).O("Activée", 1)
                .C(null, "Désactivée", "Si un jeu propose le DLSS, utilise plutôt le DLSS : l'image est bien plus nette pour le même gain. Le NIS sert pour les jeux sans DLSS ni FSR quand la carte ne suit plus."));
            l.Add(new NvLigne(IMG, "Occlusion ambiante", "Ajoute des ombres douces dans les coins et sous les objets, seulement dans de vieux jeux que Nvidia connaît. Coûte souvent 20 à 40 % d'images par seconde.", 0x00667329).O("Désactivée", 0).O("Performance", 1).O("Qualité", 2)
                .C(null, "Désactivée", "Les jeux récents ont déjà leurs propres ombres de ce type : ici, ça ne fait que ralentir les vieux jeux."));
            l.Add(new NvLigne(IMG, "Filtrage anisotrope", "Rend nets les sols, routes et murs vus de biais ou au loin, au lieu d'être flous.", 0x10D2BB16, 0x101E61A9)
                .O("Contrôlé par l'application", 0, null).O("Désactivé", 1, 1).O("2x", 1, 2).O("4x", 1, 4).O("8x", 1, 8).O("16x", 1, 16)
                .C(null, "Contrôlé par l'application, ou 16x si un jeu a des sols flous", "Il coûte très peu sur la plupart des cartes, un peu plus sur une carte ancienne ou d'entrée de gamme. Forcé pour tous les jeux, il peut abîmer quelques jeux récents qui ont leur propre réglage : mets-le plutôt jeu par jeu."));
            l.Add(new NvLigne(IMG, "Rendu en lancer de rayons (DirectX)", "Le lancer de rayons (reflets et lumières réalistes) des jeux DirectX 12. « Désactivé » l'interdit à tous les jeux, même s'ils le demandent.", 0x00DE429A).O("Activé", 1).O("Désactivé", 0)
                .C(null, "Activé", "Tu le règles ensuite dans chaque jeu. Le couper ici peut faire planter ou mal afficher les jeux qui en ont besoin."));

            l.Add(new NvLigne(TEX, "Filtrage des textures – qualité", "Règle d'un coup les optimisations des textures ci-dessous. « Haute performance » gagne 1 à 3 % d'images par seconde mais les textures scintillent un peu ; « Haute qualité » donne les textures les plus propres.", 0x00CE2691)
                .O("Qualité", 0).O("Haute qualité", 0xFFFFFFF6).O("Performance", 10).O("Haute performance", 20)
                .C(null, "Qualité (la valeur de Nvidia), ou Haute qualité si ta carte a de la marge", "L'écart d'images par seconde est faible sur la plupart des cartes, alors que le scintillement de « Performance » se voit parfois. « Performance » ne vaut le coup que sur une carte qui peine vraiment."));
            l.Add(new NvLigne(TEX, "Filtrage des textures – optimisation de l'échantillon anisotrope", "Prend moins d'échantillons pour le filtrage anisotrope : un tout petit peu plus rapide, textures un peu moins fines au loin.", 0x00E73211).O("Désactivée", 0).O("Activée", 1)
                .C(null, "Désactivée", "Le gain est infime, sauf sur une carte ancienne ou qui peine vraiment : là, active-la."));
            l.Add(new NvLigne(TEX, "Filtrage des textures – optimisation du filtre anisotrope", "Mélange plus simple des textures filtrées : un tout petit peu plus rapide, un peu moins fin.", 0x0084CD70).O("Désactivée", 0).O("Activée", 1)
                .C(null, "Désactivée", "Le gain est infime, sauf sur une carte ancienne ou qui peine vraiment : là, active-la."));
            l.Add(new NvLigne(TEX, "Filtrage des textures – optimisation trilinéaire", "Passage plus simple d'une taille de texture à l'autre : un tout petit peu plus rapide, parfois une ligne visible au sol.", 0x002ECAF2).O("Désactivée", 1).O("Activée", 0)
                .C(null, "Activée (la valeur de Nvidia)", "La différence ne se voit presque jamais."));
            l.Add(new NvLigne(TEX, "Filtrage des textures – polarisation négative de niveau de détail", "Certains jeux rendent leurs textures « trop » nettes, ce qui les fait scintiller. « Limiter » l'empêche.", 0x0019BB68).O("Autoriser", 0).O("Limiter", 1)
                .C(null, "Autoriser (la valeur de Nvidia)", "Passe sur « Limiter » seulement si des textures scintillent quand le filtrage anisotrope est forcé ici."));

            l.Add(new NvLigne(AA, "Anticrénelage – mode", "Qui décide de l'anticrénelage (le lissage des bords en escalier) : le jeu, ou ce panneau.", 0x107EFC5B)
                .O("Contrôlé par l'application", 0).O("Améliorer le paramètre de l'application", 2).O("Remplacer tout paramètre de l'application", 1)
                .C(null, "Contrôlé par l'application", "Les jeux récents lissent mieux eux-mêmes (TAA, DLSS). Le forcer ici ne marche que dans de vieux jeux (DirectX 9, OpenGL)."));
            l.Add(new NvLigne(AA, "Anticrénelage – paramètre", "Force du lissage quand ce panneau remplace celui du jeu. De 2x à 16x : bords de plus en plus lisses, mais jusqu'à 2 ou 3 fois moins d'images par seconde.", 0x10D773D2)
                .O("Aucun", 0).O("2x (multi-échantillons)", 0x0E).O("4x (multi-échantillons)", 0x10).O("8x (mixte)", 0x18).O("16x (mixte)", 0x1A).O("16x (multi-échantillons)", 0x1C)
                .C(null, "Aucun (le jeu décide)", "Ne sert que si le mode ci-dessus remplace le réglage du jeu, et seulement dans de vieux jeux."));
            l.Add(new NvLigne(AA, "Anticrénelage – FXAA", "Lissage rapide de toute l'image, texte et menus compris : moins d'escaliers sur les bords, mais une image un peu floue.", 0x1074C972).O("Désactivé", 0).O("Activé", 1)
                .C(null, "Désactivé", "Il floute tout l'écran. Le lissage du jeu (TAA, DLSS) donne un bien meilleur résultat."));
            l.Add(new NvLigne(AA, "Anticrénelage – correction gamma", "Calcule le lissage des bords en tenant compte de la luminosité : bords plus justes, sans coût.", 0x107D639D).O("Désactivée", 0).O("Activée", 2)
                .C(null, "Activée (la valeur de Nvidia)", "Meilleur résultat sans coût."));
            l.Add(new NvLigne(AA, "Anticrénelage – transparence", "Lisse aussi les feuillages, grillages et cheveux (textures avec des trous) dans les vieux jeux. Coûte des images par seconde.", 0x10FC2D9C).O("Désactivé", 0).O("Multi-échantillons", 4)
                .C(null, "Désactivé", "Les jeux récents s'en occupent eux-mêmes ; ici ça ne fait que coûter."));
            l.Add(new NvLigne(AA, "Anticrénelage multi-image (MFAA)", "Rend l'anticrénelage MSAA d'un jeu presque deux fois moins coûteux, en alternant les points d'une image à l'autre.", 0x0098C1AC).O("Désactivé", 0).O("Activé", 1)
                .C(null, "Désactivé, sauf si tu utilises le MSAA dans un jeu", "Il n'agit qu'avec le MSAA, que peu de jeux récents proposent encore."));

            l.Add(new NvLigne(SYS, "Taille du cache des shaders", "Place réservée sur le disque pour garder les effets graphiques déjà préparés. Plus il y a de place, moins les jeux saccadent au lancement et quand ils découvrent un nouvel endroit.", 0x00AC8497)
                .O("Désactivé", 0).O("4 Go", 0x1000).O("5 Go", 0x1400).O("10 Go", 0x2800).O("16 Go", 0x4000).O("24 Go", 0x6000).O("32 Go", 0x8000).O("48 Go", 0xC000).O("64 Go", 0x10000).O("100 Go", 0x19000).O("Illimitée", 0xFFFFFFFF)
                .C(null, "La valeur de Nvidia, ou 100 Go si tu as beaucoup de jeux et de la place sur le disque", "Quand la place manque, Nvidia efface les plus vieux effets et le jeu doit les refaire : ça saccade. Ne choisis jamais « Désactivé »."));
            l.Add(new NvLigne(SYS, "Optimisation de threads", "Laisse le pilote répartir son travail sur plusieurs cœurs du processeur.", 0x20C1221E).O("Auto", 0).O("Activée", 1).O("Désactivée", 2)
                .C(null, "Auto", "Nvidia sait pour quels jeux ça aide. Forcé, ça peut ralentir quelques vieux jeux."));
            l.Add(new NvLigne(SYS, "Triple mise en mémoire tampon", "Pour les jeux OpenGL avec la synchronisation verticale : une image d'avance de plus, pour ne pas tomber à 30 images par seconde dès que le jeu passe sous 60. Ajoute un peu de retard.", 0x20FDD1F9).O("Désactivée", 0).O("Activée", 1)
                .C(null, "Désactivée", "Sans effet dans les jeux DirectX et Vulkan (presque tous les jeux récents)."));
            l.Add(new NvLigne(SYS, "Méthode de présentation Vulkan/OpenGL", "Comment les jeux Vulkan et OpenGL envoient leurs images à Windows. « Préférer la couche DXGI » les fait passer par le même chemin que les jeux DirectX.", 0x20D690F8)
                .O("Auto", 2).O("Préférer le natif", 0).O("Préférer la couche DXGI", 1)
                .C(null, "Auto", "« Préférer la couche DXGI » aide si G-SYNC, la capture d'écran ou Alt+Tab marchent mal dans un jeu Vulkan ou OpenGL."));
            return l;
        }

        // ----- Lecture et écriture -----
        static readonly Dictionary<uint, uint> defauts = new Dictionary<uint, uint>();

        public static uint Defaut(uint id)
        {
            lock (defauts)
            {
                uint d;
                if (defauts.TryGetValue(id, out d)) return d;
                object o; uint t;
                try { Nv.ValeursPossibles(id, out o, out t); } catch { o = null; }
                d = o is uint ? (uint)o : 0;
                defauts[id] = d;
                return d;
            }
        }

        public static NvEtat Lire(NvLigne l, string profil)
        {
            var e = new NvEtat { Valeurs = new uint[l.Ids.Length], DansProfil = new bool[l.Ids.Length], ParToi = new bool[l.Ids.Length] };
            for (int i = 0; i < l.Ids.Length; i++)
            {
                var v = Nv.Lire(profil, l.Ids[i]);
                if (v != null && v.Valeur is uint) e.Valeurs[i] = (uint)v.Valeur;
                else e.Valeurs[i] = Defaut(l.Ids[i]);
                e.DansProfil[i] = v != null && v.DansLeProfil;
                e.ParToi[i] = v != null && v.ModifieParToi;
            }
            for (int k = 0; k < l.Options.Count && e.Option < 0; k++)
            {
                var o = l.Options[k];
                bool ok = true;
                for (int i = 0; i < l.Ids.Length && ok; i++) if (i < o.Vals.Length && o.Vals[i] != null && o.Vals[i].Value != e.Valeurs[i]) ok = false;
                if (ok) e.Option = k;
            }
            return e;
        }

        public static List<KeyValuePair<uint, uint>> Valeurs(NvLigne l, NvOption o)
        {
            var r = new List<KeyValuePair<uint, uint>>();
            for (int i = 0; i < l.Ids.Length && i < o.Vals.Length; i++) if (o.Vals[i] != null) r.Add(new KeyValuePair<uint, uint>(l.Ids[i], o.Vals[i].Value));
            return r;
        }

        // Ce qu'il faut pour revenir à cet état (annulation) : les valeurs posées par toi, le reste effacé.
        public static Action Retour(NvLigne l, NvEtat e, string profil)
        {
            var remettre = new List<KeyValuePair<uint, uint>>();
            var effacer = new List<uint>();
            for (int i = 0; i < l.Ids.Length; i++)
            {
                if (e.ParToi[i]) remettre.Add(new KeyValuePair<uint, uint>(l.Ids[i], e.Valeurs[i]));
                else effacer.Add(l.Ids[i]);
            }
            return delegate
            {
                if (effacer.Count > 0) Nv.EffacerLot(profil, effacer, "« " + l.Nom + " » remis comme avant");
                if (remettre.Count > 0) Nv.EcrireLot(profil, remettre, "« " + l.Nom + " » remis comme avant");
            };
        }
    }

    // ----- Couleurs d'écran gardées par Tweakium (vibrance, teinte, bureau) et remises à chaque ouverture de session -----
    public static class CouleursEcrans
    {
        public class Reglage { public string Ecran; public int Vibrance = -1, Teinte = -1, Luminosite = 50, Contraste = 50, Gamma = 100; }
        static string Fichier { get { return Path.Combine(Programme.Dossier, "nvidia-ecrans.txt"); } }
        const string Tache = "Tweakium\\Couleurs Nvidia";

        public static List<Reglage> Charger()
        {
            var l = new List<Reglage>();
            try
            {
                if (!File.Exists(Fichier)) return l;
                foreach (string ligne in File.ReadAllLines(Fichier))
                {
                    var p = ligne.Split('|');
                    if (p.Length < 6) continue;
                    var r = new Reglage { Ecran = p[0] };
                    int.TryParse(p[1], out r.Vibrance); int.TryParse(p[2], out r.Teinte);
                    int.TryParse(p[3], out r.Luminosite); int.TryParse(p[4], out r.Contraste); int.TryParse(p[5], out r.Gamma);
                    l.Add(r);
                }
            }
            catch (Exception e) { Programme.Trace("Couleurs Nvidia : " + e.Message); }
            return l;
        }

        public static Reglage De(string ecran)
        {
            var r = Charger().FirstOrDefault(x => string.Equals(x.Ecran, ecran, StringComparison.OrdinalIgnoreCase));
            return r ?? new Reglage { Ecran = ecran };
        }

        public static void Garder(Reglage r)
        {
            if (Programme.Simulation) return;
            var l = Charger().Where(x => !string.Equals(x.Ecran, r.Ecran, StringComparison.OrdinalIgnoreCase)).ToList();
            bool neutre = r.Vibrance < 0 && r.Teinte < 0 && r.Luminosite == 50 && r.Contraste == 50 && r.Gamma == 100;
            if (!neutre) l.Add(r);
            try
            {
                Directory.CreateDirectory(Programme.Dossier);
                File.WriteAllLines(Fichier, l.Select(x => x.Ecran + "|" + x.Vibrance + "|" + x.Teinte + "|" + x.Luminosite + "|" + x.Contraste + "|" + x.Gamma).ToArray());
            }
            catch (Exception e) { Programme.Trace("Couleurs Nvidia : " + e.Message); }
            Tacher(l.Count > 0);
        }

        // Tâche planifiée à l'ouverture de session : Tweakium remet ces couleurs puis se ferme aussitôt (sans fenêtre).
        static void Tacher(bool oui)
        {
            try
            {
                string args = oui
                    ? "/Create /F /TN \"" + Tache + "\" /SC ONLOGON /RL HIGHEST /TR \"\\\"" + Programme.Exe + "\\\" -CouleursNvidia\""
                    : "/Delete /F /TN \"" + Tache + "\"";
                var psi = new System.Diagnostics.ProcessStartInfo("schtasks.exe", args);
                psi.CreateNoWindow = true; psi.UseShellExecute = false;
                using (var p = System.Diagnostics.Process.Start(psi)) p.WaitForExit(10000);
            }
            catch (Exception e) { Programme.Trace("Couleurs Nvidia : tâche : " + e.Message); }
        }

        // Applique tout (au démarrage avec -CouleursNvidia, ou après un changement).
        public static void Appliquer()
        {
            foreach (var r in Charger()) Appliquer(r);
        }

        public static void Appliquer(Reglage r)
        {
            try
            {
                if (r.Vibrance >= 0 && Nv.Demarrer()) Nv.EcrireVibrance(r.Ecran, r.Vibrance);
                if (r.Teinte >= 0 && Nv.Demarrer()) Nv.EcrireTeinte(r.Ecran, r.Teinte);
                Ecrans.Gamma(r.Ecran, r.Luminosite, r.Contraste, r.Gamma / 100.0);
            }
            catch (Exception e) { Programme.Trace("Couleurs Nvidia : " + r.Ecran + " : " + e.Message); }
        }
    }

    public class PageNvidia : Page
    {
        public static string Profil;          // null = tous les jeux (profil global) ; sinon le profil d'un jeu
        readonly Dictionary<NvLigne, Action> rafraichir = new Dictionary<NvLigne, Action>();
        StackPanel zone, zoneEcrans;
        TextBlock texteCible;
        RadioButton rbTous, rbJeu;
        bool pret;

        public PageNvidia()
        {
            Cle = "Nvidia"; Titre = "Nvidia"; Glyphe = "E7F4";
            SousTitre = "Tous les réglages du panneau de configuration Nvidia, sans l'installer. Ils vont directement au pilote de ta carte.";
        }

        public static string NomCible { get { return Profil == null ? "tous les jeux" : "« " + Profil + " »"; } }

        protected override void Remplir()
        {
            zone = new StackPanel();
            zone.Children.Add(U.Texte("Lecture du pilote Nvidia…", Coul.Discret, Police.Corps));
            Liste.Children.Add(zone);
            AjouterBouton(U.Bouton("Réglages conseillés pour jouer", Conseilles, "BoutonAccent", "E945"));
            AjouterBouton(U.Bouton("Tout remettre par défaut", RemettreTout, null, "E777"));
            AjouterBouton(U.Bouton("Nvidia Profile Inspector", delegate { U.Fenetre.Dispatcher.BeginInvoke(new Action(delegate { Aller("Nvidia avancé"); })); }, null, "E713"));
            Charger();
        }

        static void Aller(string cle)
        {
            var fp = FenetrePrincipale.Instance;
            if (fp != null) fp.Montrer(cle);
        }

        public override void Affichee() { if (pret) { Nv.Recharger(); Actualiser(); } }

        void Charger()
        {
            bool ok = false;
            List<Ecran> ecrans = null;
            U.Fond(delegate
            {
                ok = Nv.Demarrer();
                if (ok) { try { Nv.NomProfilGlobal(); } catch (Exception e) { Programme.Trace("Nvidia : " + e.Message); } }
                try { ecrans = Ecrans.Lister(); } catch (Exception e) { Programme.Trace("Écrans : " + e.Message); ecrans = new List<Ecran>(); }
                if (ok) foreach (var e in ecrans) { try { e.IdNvidia = Nv.IdEcran(e.NomGdi); } catch { } }
            }, delegate
            {
                zone.Children.Clear();
                if (!ok)
                {
                    var c = U.Carte(new Thickness(0, 0, 0, 8), new Thickness(18, 16, 18, 16));
                    var sp = new StackPanel();
                    sp.Children.Add(U.Gras("Pas de lien avec un pilote Nvidia", Coul.Texte, Police.Nom));
                    sp.Children.Add(U.Texte(Nv.Raison ?? "", Coul.Sous, Police.Corps, new Thickness(0, 4, 0, 0)));
                    sp.Children.Add(U.Texte("Installe le pilote depuis la page Pilotes, puis rouvre cette page.", Coul.Discret, Police.Petit, new Thickness(0, 6, 0, 0)));
                    c.Child = sp;
                    zone.Children.Add(c);
                    Barre.Visibility = Visibility.Collapsed;
                    return;
                }
                Construire(ecrans);
                pret = true;
            });
        }

        // Compare le pilote installé au dernier pilote publié par Nvidia (Game Ready, ou Studio si c'est le choix de la page Pilotes).
        static void EtatPilote(TextBlock etat, Button bMaj)
        {
            bool studio = PiloteNvidia.Studio;
            string type = studio ? "Studio" : "Game Ready";
            string installe = Nv.VersionPilote;
            Action<string[], string> montrer = delegate (string[] res, string erreur)
            {
                etat.Inlines.Clear();
                if (res == null)
                {
                    etat.Inlines.Add(new Run(L.T("Impossible de vérifier si le pilote est à jour : Nvidia n'a pas répondu.")) { Foreground = Coul.P(Coul.Discret) });
                    bMaj.Visibility = Visibility.Collapsed;
                    return;
                }
                string date = "";
                DateTime d;
                if (res[1].Length > 0 && (DateTime.TryParseExact(res[1], new[] { "ddd MMM d, yyyy", "ddd MMM dd, yyyy", "yyyy-MM-dd" }, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out d)
                    || DateTime.TryParse(res[1], CultureInfo.InvariantCulture, DateTimeStyles.None, out d))) date = " du " + d.ToString("dd/MM/yyyy");
                if (PiloteNvidia.Comparer(installe, res[0]) >= 0)
                {
                    etat.Inlines.Add(new Run(L.T("Pilote à jour")) { Foreground = Coul.P(Coul.Vert), FontWeight = FontWeights.SemiBold });
                    etat.Inlines.Add(new Run("  " + L.T("·  dernier " + type + " : " + res[0] + date)) { Foreground = Coul.P(Coul.Sous) });
                    bMaj.Visibility = Visibility.Collapsed;
                }
                else
                {
                    etat.Inlines.Add(new Run(L.T("Pilote pas à jour")) { Foreground = Coul.P(Coul.Orange), FontWeight = FontWeights.SemiBold });
                    etat.Inlines.Add(new Run("  " + L.T("·  le dernier " + type + " est le " + res[0] + date + ".")) { Foreground = Coul.P(Coul.Sous) });
                    bMaj.Visibility = Visibility.Visible;
                }
            };
            etat.Inlines.Clear();
            etat.Inlines.Add(new Run(L.T("Recherche de la dernière version chez Nvidia…")) { Foreground = Coul.P(Coul.Discret) });
            string[] resultat = null;
            string err = null;
            U.Fond(delegate
            {
                string dev = PiloteNvidia.Dev();
                if (dev == null) { err = "carte introuvable"; return; }
                resultat = PiloteNvidia.Recent(dev, studio) ?? PiloteNvidia.Demander(dev, studio, null, out err);
            }, delegate { montrer(resultat, err); });
        }

        // Réglages que la carte ou les écrans ne permettent pas : montrés grisés, avec la raison.
        readonly Dictionary<NvLigne, string> indispo = new Dictionary<NvLigne, string>();
        static string ecranChoisi;   // écran montré dans « Écrans » (comme le choix d'écran du panneau Nvidia)

        void Construire(List<Ecran> ecrans)
        {
            // Ce que la carte et les écrans permettent.
            bool rtx = Nv.NomCarte.IndexOf("RTX", StringComparison.OrdinalIgnoreCase) >= 0;
            bool? vrr = null;
            foreach (var e in ecrans)
            {
                if (e.IdNvidia == 0) continue;
                bool[] v = null;
                try { v = Nv.Vrr(e.IdNvidia); } catch { }
                if (v == null) continue;
                if (v[0]) vrr = true; else if (vrr == null) vrr = false;
            }
            indispo.Clear();
            foreach (var l in NvPanneau.Lignes)
            {
                if (vrr == false && l.Rubrique == NvPanneau.Lignes.First(x => x.Ids[0] == 0x1094F157).Rubrique && l.Ids[0] != 0x00A879CF)
                    indispo[l] = "aucun de tes écrans (ou de leurs câbles) ne permet G-SYNC. Il faut un écran « G-SYNC » ou « G-SYNC Compatible », branché en DisplayPort.";
                if (l.Ids[0] == 0x00DE429A && !rtx)
                    indispo[l] = "le lancer de rayons demande une carte GeForce RTX. Ta carte : " + Nv.NomCarte + ".";
            }
            // Limite d'images : le bon chiffre pour l'écran principal.
            var principal = ecrans.FirstOrDefault(e => e.Principal) ?? ecrans.FirstOrDefault();
            int fmax = 0;
            if (principal != null)
            {
                try { fmax = Ecrans.Modes(principal.NomGdi).Where(m => m[0] == principal.Largeur && m[1] == principal.Hauteur).Select(m => m[2]).DefaultIfEmpty(principal.Frequence).Max(); }
                catch { fmax = principal.Frequence; }
            }
            var frl = NvPanneau.Lignes.FirstOrDefault(x => x.Ids[0] == 0x10835002);
            if (frl != null && fmax > 30)
                frl.Avis = "Avec G-SYNC : " + (fmax - 3) + " i/s (ton écran principal monte à " + fmax + " Hz). Sans G-SYNC : Désactivée";

            // En-tête : la carte, le pilote, et s'il est à jour.
            var c = U.Carte(new Thickness(0, 0, 0, 8), new Thickness(18, 14, 16, 14));
            var gh = new Grid();
            gh.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            gh.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var hc = new StackPanel();
            hc.VerticalAlignment = VerticalAlignment.Center;
            hc.Children.Add(U.Gras((Nv.NomCarte.Length > 0 ? Nv.NomCarte : "Carte Nvidia") + "  ·  pilote " + Nv.VersionPilote, Coul.Texte, Police.Nom));
            var etat = new TextBlock();
            etat.FontSize = Police.Corps;
            etat.Margin = new Thickness(0, 4, 0, 0);
            etat.TextWrapping = TextWrapping.Wrap;
            hc.Children.Add(etat);
            gh.Children.Add(hc);
            var bMaj = U.Bouton("Mettre à jour le pilote", delegate { U.Fenetre.Dispatcher.BeginInvoke(new Action(delegate { Aller("Pilotes"); })); }, "BoutonAccent", "E896");
            bMaj.VerticalAlignment = VerticalAlignment.Center;
            bMaj.Margin = new Thickness(12, 0, 0, 0);
            bMaj.Visibility = Visibility.Collapsed;
            Grid.SetColumn(bMaj, 1);
            gh.Children.Add(bMaj);
            c.Child = gh;
            zone.Children.Add(c);
            EtatPilote(etat, bMaj);

            // 1. Écrans : un seul bloc, et le choix de l'écran comme dans le panneau Nvidia.
            var sEcrans = Section("Écrans", zone, 18);
            zoneEcrans = new StackPanel();
            var cartes = new List<UIElement>();
            foreach (var e in ecrans) cartes.Add(CarteEcran(e));
            int choisi = Math.Max(0, ecrans.FindIndex(e => e.NomGdi == ecranChoisi));
            if (ecranChoisi == null && principal != null) choisi = ecrans.IndexOf(principal);
            if (ecrans.Count > 1)
            {
                var choix = new WrapPanel();
                choix.Margin = new Thickness(0, 0, 0, 10);
                var tc = U.Texte("Choisis l'écran :", Coul.Sous, Police.Corps, new Thickness(2, 0, 6, 0));
                tc.VerticalAlignment = VerticalAlignment.Center;
                choix.Children.Add(tc);
                string gr = "EcranNv" + Guid.NewGuid().ToString("N");
                for (int i = 0; i < ecrans.Count; i++)
                {
                    var e = ecrans[i];
                    var rb = Segment((i + 1) + ". " + e.Nom + (e.Principal ? " (principal)" : "") + "  ·  " + e.Frequence + " Hz", gr);
                    rb.IsChecked = i == choisi;
                    int k = i;
                    rb.Checked += delegate
                    {
                        ecranChoisi = ecrans[k].NomGdi;
                        for (int j = 0; j < cartes.Count; j++) cartes[j].Visibility = j == k ? Visibility.Visible : Visibility.Collapsed;
                    };
                    choix.Children.Add(rb);
                }
                sEcrans.Children.Add(choix);
            }
            for (int j = 0; j < cartes.Count; j++)
            {
                cartes[j].Visibility = j == choisi ? Visibility.Visible : Visibility.Collapsed;
                zoneEcrans.Children.Add(cartes[j]);
            }
            sEcrans.Children.Add(zoneEcrans);

            // 2. Paramètres 3D : pour qui ils s'appliquent, puis les réglages rangés par thème (chaque thème se replie).
            var s3d = Section("Paramètres 3D", zone, 18);
            var cc = U.Carte(new Thickness(0, 0, 0, 8), new Thickness(18, 14, 16, 14));
            var g = U.Grille("*", "Auto");
            var gauche = new StackPanel();
            gauche.Children.Add(U.Gras("Pour qui ?", Coul.Texte, Police.Nom));
            texteCible = U.Texte("", Coul.Sous, Police.Corps, new Thickness(0, 4, 0, 0));
            gauche.Children.Add(texteCible);
            var droite = U.Pile(Orientation.Horizontal);
            droite.VerticalAlignment = VerticalAlignment.Center;
            string groupe = "CibleNv" + Guid.NewGuid().ToString("N");
            rbTous = Segment("Tous les jeux", groupe);
            rbJeu = Segment("Un jeu précis…", groupe);
            rbTous.IsChecked = Profil == null;
            rbJeu.IsChecked = Profil != null;
            rbTous.Click += delegate { if (Profil != null) { Profil = null; Actualiser(); } };
            rbJeu.Click += delegate { ChoisirJeu(); };
            droite.Children.Add(rbTous); droite.Children.Add(rbJeu);
            U.Cellule(g, gauche, 0); U.Cellule(g, droite, 1);
            cc.Child = g;
            s3d.Children.Add(cc);
            string rubrique = null;
            StackPanel corps = null;
            foreach (var l in NvPanneau.Lignes)
            {
                if (l.Rubrique != rubrique || corps == null)
                {
                    rubrique = l.Rubrique;
                    corps = Section(rubrique, s3d, 16);
                }
                corps.Children.Add(Ligne(l));
            }
            var sp = Section("Surround et PhysX", s3d, 16);
            sp.Children.Add(AvecConseil(LigneInfo("Surround (un jeu sur 3 écrans)", ecrans.Count >= 3
                ? "Tes 3 écrans peuvent former un seul grand écran pour les jeux."
                : "Il faut 3 écrans branchés sur la carte Nvidia. Tu en as " + ecrans.Count + ".", ecrans.Count < 3),
                ecrans.Count >= 3 ? "seulement pour les jeux de course ou de simulation" : "rien à régler", ecrans.Count >= 3 ? "Les autres jeux s'affichent mal (étirés) sur 3 écrans." : null));
            sp.Children.Add(AvecConseil(LigneInfo("PhysX", "Les effets physiques (débris, fumée, tissus) de certains jeux. Sur « Auto », c'est ta carte Nvidia qui les calcule.", false),
                "Auto (déjà le cas)", "La carte graphique les calcule bien plus vite que le processeur."));

            // 3. Vidéo : améliorations RTX des vidéos (navigateur, lecteurs), réglées dans le registre du pilote.
            var video = Section("Vidéo", zone, 18);
            string cleNv = CleNvidiaAffichage();
            string manqueVideo = cleNv == null ? "réglages du pilote introuvables."
                : !rtx ? "il faut une carte GeForce RTX (série 20 ou plus récente). Ta carte : " + Nv.NomCarte + "." : null;
            video.Children.Add(AvecConseil(LigneVideo("Super résolution vidéo RTX", "Les vidéos en basse définition (YouTube, Twitch, films en 720p ou 1080p) sont agrandies et affinées par la carte : image plus nette. Rouvre le navigateur ou le lecteur après un changement.",
                cleNv, "SuperResolution", new[] { "Désactivée", "Auto", "Qualité 1 (légère)", "Qualité 2", "Qualité 3", "Qualité 4 (maximale)" }, new[] { 0, 5, 1, 2, 3, 4 }, manqueVideo),
                "Auto si tu regardes souvent des vidéos ; Désactivée sinon", "La carte travaille pendant les vidéos (elle consomme et chauffe un peu plus). « Auto » choisit la force selon la vidéo, sans rien à régler."));
            video.Children.Add(AvecConseil(LigneVideo("HDR vidéo RTX", "Les vidéos ordinaires passent en HDR : plus lumineuses et plus contrastées. Il faut un écran HDR avec le HDR activé dans Windows. Rouvre le navigateur ou le lecteur après un changement.",
                cleNv, "TrueHDR", new[] { "Désactivé", "Activé" }, new[] { 0, 5 }, manqueVideo),
                "Activé seulement si ton écran est HDR et le HDR activé dans Windows", "Sans écran HDR, ça ne fait rien."));
            video.Children.Add(AvecConseil(LigneVideo("Indicateur RTX Video", "Petit texte en haut à gauche de la vidéo qui dit si la super résolution ou le HDR sont en marche.",
                cleNv, "RTXVideoFlags", new[] { "Désactivé", "Activé" }, new[] { 0, 0x101 }, manqueVideo),
                "Désactivé", "Il sert juste à vérifier que ça marche."));

            // 4. Bureau et système (le menu « Bureau » du panneau Nvidia).
            var bureau = Section("Bureau et système", zone, 18);
            bureau.Children.Add(AvecConseil(LigneRegistre("Icône Nvidia dans la zone de notification", "L'icône Nvidia près de l'horloge, en bas à droite.", "S",
                @"HKCU:\Software\NVIDIA Corporation\NvTray", "StartOnLogin", 1, 0), "Désactivé", "Elle ne sert qu'à ouvrir le panneau Nvidia : tout est ici."));
            bureau.Children.Add(AvecConseil(LigneCompteurs(), "Désactivé", "Seuls quelques outils de développeur s'en servent. Ouvert à tous, n'importe quel programme peut lire ce que fait la carte."));
            Actualiser();
            JeuxInstalles.Chercher(null);   // prêt pour « Un jeu précis… »
        }

        // ----- Format court, comme les autres pages : une phrase sous le nom, le reste dans « Détails » -----
        class InfoDetails { public string Desc, Avis, Pourquoi, Retour; }

        // Première phrase du texte (déjà traduit), sur une ligne.
        static TextBlock Court(string desc)
        {
            string t = L.T(desc ?? "");
            int i = t.IndexOf(". ", StringComparison.Ordinal);
            if (i > 0) t = t.Substring(0, i + 1);
            var tb = new TextBlock();
            tb.Text = t;
            tb.Foreground = Coul.P(Coul.Sous);
            tb.FontSize = Police.Corps;
            tb.Margin = new Thickness(0, 4, 0, 0);
            tb.TextWrapping = TextWrapping.NoWrap;
            tb.TextTrimming = TextTrimming.CharacterEllipsis;
            tb.ToolTip = L.T(desc ?? "");
            return tb;
        }

        // Bouton « Détails » avant les contrôles de droite, et l'encadré sous la ligne (texte complet, conseil, revenir en arrière).
        UIElement AvecDetails(Border carte, Grid g, Panel droite, InfoDetails info)
        {
            carte.Tag = info;
            var pile = new StackPanel();
            var panneau = new Border();
            panneau.Visibility = Visibility.Collapsed;
            panneau.Background = Coul.P(Coul.Barre);
            panneau.BorderBrush = Coul.P(Coul.Bord);
            panneau.BorderThickness = new Thickness(1);
            panneau.CornerRadius = new CornerRadius(8);
            panneau.Margin = new Thickness(0, 10, 0, 2);
            panneau.Padding = new Thickness(14, 12, 14, 12);
            Button details = null;
            details = U.Bouton("Détails", delegate
            {
                bool ouvrir = panneau.Visibility != Visibility.Visible;
                if (ouvrir) panneau.Child = ContenuDetails(info);
                panneau.Visibility = ouvrir ? Visibility.Visible : Visibility.Collapsed;
                details.Content = L.T(ouvrir ? "Moins" : "Détails");
            }, null, null);
            details.Padding = new Thickness(12, 6, 12, 6);
            details.Margin = new Thickness(0, 0, 14, 0);
            details.VerticalAlignment = VerticalAlignment.Center;
            droite.Children.Insert(0, details);
            pile.Children.Add(g);
            pile.Children.Add(panneau);
            return pile;
        }

        static UIElement ContenuDetails(InfoDetails i)
        {
            var sp = new StackPanel();
            var complet = U.Texte(i.Desc, Coul.Texte, Police.Nom, new Thickness(2, 0, 0, 14));
            complet.LineHeight = 21;
            complet.MaxWidth = 900;
            complet.HorizontalAlignment = HorizontalAlignment.Left;
            sp.Children.Add(complet);
            var cases = new List<Func<int, Border>>();
            if (!string.IsNullOrEmpty(i.Avis)) cases.Add(p => Infos.Tuile("E82F", Infos.CoulConseil, "Conseil", Infos.TexteConseil(i.Avis, i.Pourquoi), p));
            if (!string.IsNullOrEmpty(i.Retour)) cases.Add(p => Infos.Tuile("E7A7", Infos.CoulRetour, "Revenir en arrière", i.Retour, p));
            if (cases.Count > 0)
            {
                var g = cases.Count == 1 ? U.Grille("*") : U.Grille("*", "*");
                for (int k = 0; k < cases.Count; k++) U.Cellule(g, cases[k](cases.Count == 1 ? -1 : (k == 0 ? 0 : 2)), k);
                sp.Children.Add(g);
            }
            return sp;
        }

        // « Conseil : … Pourquoi : … » sous le texte d'un réglage (lignes des écrans).
        static TextBlock BlocConseil(string avis, string pourquoi)
        {
            var tb = new TextBlock();
            tb.TextWrapping = TextWrapping.Wrap;
            tb.FontSize = Police.Corps;
            tb.LineHeight = 19;
            tb.Margin = new Thickness(0, 6, 0, 0);
            var r1 = new Run(L.T("Conseil : "));
            r1.FontWeight = FontWeights.SemiBold;
            r1.Foreground = Coul.P(Coul.Vert);
            tb.Inlines.Add(r1);
            var r2 = new Run(L.T(avis ?? "").TrimEnd('.'));
            r2.FontWeight = FontWeights.SemiBold;
            r2.Foreground = Coul.P(Coul.Texte);
            tb.Inlines.Add(r2);
            if (!string.IsNullOrEmpty(pourquoi))
            {
                var r3 = new Run(".  " + L.T("Pourquoi : "));
                r3.Foreground = Coul.P(Coul.Sous);
                r3.FontWeight = FontWeights.SemiBold;
                tb.Inlines.Add(r3);
                var r4 = new Run(L.T(pourquoi));
                r4.Foreground = Coul.P(Coul.Sous);
                tb.Inlines.Add(r4);
            }
            else tb.Inlines.Add(new Run("."));
            return tb;
        }

        // Ajoute le conseil sous les textes d'une carte ou d'une rangée.
        static UIElement AvecConseil(UIElement e, string avis, string pourquoi)
        {
            if (string.IsNullOrEmpty(avis)) return e;
            var b = e as Border;
            var info = b != null ? b.Tag as InfoDetails : null;
            if (info != null) { info.Avis = avis; info.Pourquoi = pourquoi; return e; }   // ligne au format court : le conseil va dans « Détails »
            var g = (b != null ? b.Child : e) as Grid;
            StackPanel t = g != null ? g.Children.OfType<StackPanel>().FirstOrDefault() : (b != null ? b.Child as StackPanel : null);
            if (t != null) t.Children.Add(BlocConseil(avis, pourquoi));
            return e;
        }

        static RadioButton Segment(string texte, string groupe)
        {
            var rb = new RadioButton();
            var st = U.Style("Segment");
            if (st != null) rb.Style = st;
            rb.GroupName = groupe;
            rb.Content = texte;
            rb.FontSize = Police.Corps;
            rb.Margin = new Thickness(4, 0, 0, 0);
            return rb;
        }

        // Section de la page : un titre qu'on replie d'un clic (état retenu), puis son contenu.
        readonly Dictionary<string, FrameworkElement> sections = new Dictionary<string, FrameworkElement>();
        StackPanel Section(string t, StackPanel parent, double taille)
        {
            var corps = new StackPanel();
            string cle = Repli.Cle(Cle, t);
            var titre = U.Titre(t, taille);
            titre.Margin = new Thickness(2, 0, 0, 0);
            var entete = new TitreRepliable(cle, t, titre, delegate { corps.Visibility = Repli.Est(cle) ? Visibility.Collapsed : Visibility.Visible; });
            entete.Margin = taille >= 18 ? new Thickness(0, 18, 0, 4) : new Thickness(0, 6, 0, 2);
            corps.Visibility = Repli.Est(cle) ? Visibility.Collapsed : Visibility.Visible;
            sections[t] = entete;
            parent.Children.Add(entete);
            parent.Children.Add(corps);
            return corps;
        }

        // Position d'une section dans la page (pour les captures d'écran) ; -1 si elle n'existe pas.
        public double PositionSection(string t)
        {
            FrameworkElement e;
            if (Liste == null || !sections.TryGetValue(t, out e)) return -1;
            try { return Math.Max(0, e.TranslatePoint(new Point(0, 0), Liste).Y - 10); } catch { return -1; }
        }

        // ----- Une ligne de réglage 3D -----
        UIElement Ligne(NvLigne l)
        {
            var carte = U.Carte(new Thickness(0, 0, 0, 8), new Thickness(18, 14, 16, 14));
            var g = U.Grille("*", "Auto", "Auto");
            var textes = new StackPanel();
            textes.VerticalAlignment = VerticalAlignment.Center;
            textes.Margin = new Thickness(0, 0, 16, 0);
            var haut = new WrapPanel();
            var nom = U.Gras(l.Nom, Coul.Texte, Police.Nom);
            nom.Margin = new Thickness(0, 0, 12, 2);
            haut.Children.Add(nom);
            var rq = U.Risque(l.Niveau);
            rq.Margin = new Thickness(0, 0, 0, 2);
            haut.Children.Add(rq);
            textes.Children.Add(haut);
            var desc = Court(l.Desc);
            textes.Children.Add(desc);
            string avis = l.Conseil != null ? "« " + l.Conseil + " »" + (l.Avis != null ? " " + l.Avis : "") : l.Avis;
            var rangNote = new WrapPanel();
            rangNote.Margin = new Thickness(0, 6, 0, 0);
            var note = U.Texte("", Coul.Discret, Police.Petit, new Thickness(0, 0, 10, 0));
            note.VerticalAlignment = VerticalAlignment.Center;
            rangNote.Children.Add(note);
            Button mettre = null;
            if (l.Conseil != null)
            {
                mettre = U.Bouton("Mettre « " + l.Conseil + " »", null, "BoutonLien", "E73E");
                mettre.Padding = new Thickness(8, 2, 8, 2);
                mettre.Visibility = Visibility.Collapsed;
                rangNote.Children.Add(mettre);
            }
            textes.Children.Add(rangNote);

            var remettre = U.BoutonIcone("E777", "Remettre par défaut", null);
            remettre.Margin = new Thickness(0, 0, 10, 0);
            remettre.VerticalAlignment = VerticalAlignment.Center;

            var droite = U.Pile(Orientation.Horizontal);
            droite.VerticalAlignment = VerticalAlignment.Center;
            NvEtat etat = null;
            CheckBox bascule = null;
            TextBlock texteEtat = null;
            Deroulant liste = null;
            if (l.Interrupteur)
            {
                texteEtat = U.Gras("", Coul.Discret, Police.Corps);
                texteEtat.Width = 120;
                texteEtat.TextAlignment = TextAlignment.Right;
                texteEtat.VerticalAlignment = VerticalAlignment.Center;
                texteEtat.Margin = new Thickness(0, 0, 12, 0);
                bascule = new CheckBox();
                bascule.Background = Coul.P(Couleur);
                bascule.Margin = new Thickness(0, 0, -10, 0);
                System.Windows.Automation.AutomationProperties.SetName(bascule, l.Nom);
                var b = bascule;
                b.Click += delegate
                {
                    bool voulu = b.IsChecked == true;
                    b.IsChecked = !voulu;
                    Choisir(l, etat, voulu ? 1 : 0);
                };
                droite.Children.Add(texteEtat);
                droite.Children.Add(bascule);
            }
            else
            {
                liste = new Deroulant(250);
                var noms = l.Options.Select(o => o.Nom).ToList();
                if (l.Saisie) noms.Add("Autre valeur…");
                liste.Options(noms, -1);
                liste.Choisi = delegate (int k)
                {
                    if (l.Saisie && k == l.Options.Count)
                    {
                        string s = U.Saisie(l.Nom, "Nombre d'images par seconde (0 = pas de limite) :", etat != null ? etat.Valeurs[0].ToString() : "");
                        uint v;
                        if (s == null || !uint.TryParse(s.Trim(), out v) || v > 1000) return;
                        var o = new NvOption(v == 0 ? "Désactivée" : v + " i/s", v);
                        Appliquer(l, etat, o);
                        return;
                    }
                    Choisir(l, etat, k);
                };
                droite.Children.Add(liste.Bouton);
            }
            remettre.Click += delegate
            {
                if (etat == null) return;
                var avant = etat;
                Ecrire(l, delegate { Nv.EffacerLot(Profil, l.Ids, "« " + l.Nom + " » remis par défaut (" + NomCible + ")"); },
                    "« " + l.Nom + " » : remis par défaut.", NvPanneau.Retour(l, avant, Profil));
            };

            rafraichir[l] = delegate
            {
                string profil = Profil;
                NvEtat e = null;
                U.Fond(delegate { try { e = NvPanneau.Lire(l, profil); } catch (Exception x) { Programme.Trace("Nvidia : " + l.Nom + " : " + x.Message); } }, delegate
                {
                    if (e == null) { note.Text = L.T("Pas lu par le pilote."); return; }
                    etat = e;
                    string actuel = e.Option >= 0 ? l.Options[e.Option].Nom : l.NomOption(e.Valeurs[0]);
                    if (bascule != null)
                    {
                        bascule.IsChecked = e.Option == 1;
                        texteEtat.Text = L.T(actuel);
                        texteEtat.Foreground = Coul.P(e.Option == 1 ? Couleur : Coul.Discret);
                    }
                    if (liste != null) liste.Poser(e.Option, actuel);
                    var morceaux = new List<string>();
                    if (e.Change) morceaux.Add(Profil == null ? "Changé par toi" : "Changé pour ce jeu");
                    else if (e.DansProfil.Any(x => x)) morceaux.Add("Réglé par Nvidia pour ce jeu");
                    else morceaux.Add(Profil == null ? "Valeur du pilote" : "Comme pour tous les jeux");
                    if (l.Conseil != null) morceaux.Add(actuel == l.Conseil ? "déjà comme conseillé" : "pas comme conseillé");
                    note.Text = L.T(string.Join("  ·  ", morceaux.ToArray()));
                    note.Foreground = Coul.P(e.Change ? Couleur : Coul.Discret);
                    if (mettre != null) mettre.Visibility = actuel != l.Conseil && !indispo.ContainsKey(l) ? Visibility.Visible : Visibility.Collapsed;
                    remettre.Visibility = e.Change ? Visibility.Visible : Visibility.Hidden;
                });
            };

            if (mettre != null)
                mettre.Click += delegate { int k = l.Options.FindIndex(o => o.Nom == l.Conseil); if (k >= 0) Choisir(l, etat, k); };
            string manque;
            if (indispo.TryGetValue(l, out manque))
            {
                droite.IsEnabled = false;
                remettre.IsEnabled = false;
                Griser(carte, textes, manque);
            }

            U.Cellule(g, textes, 0); U.Cellule(g, remettre, 1); U.Cellule(g, droite, 2);
            carte.Child = AvecDetails(carte, g, droite, new InfoDetails { Desc = l.Desc, Avis = avis, Pourquoi = l.Pourquoi, Retour = "Le bouton ↺, à côté du choix, remet la valeur de Nvidia. Tes réglages Nvidia sont sauvegardés avant le premier changement." });
            return carte;
        }

        void Choisir(NvLigne l, NvEtat etat, int k)
        {
            if (k < 0 || k >= l.Options.Count) return;
            Appliquer(l, etat, l.Options[k]);
        }

        void Appliquer(NvLigne l, NvEtat etat, NvOption o)
        {
            if (l.Niveau != "S" && !Confirmer(l.Nom + " : " + o.Nom + " ?", l.Desc, l.Niveau, "Appliquer")) return;
            var valeurs = NvPanneau.Valeurs(l, o);
            Action retour = etat == null ? null : NvPanneau.Retour(l, etat, Profil);
            string profil = Profil;
            Ecrire(l, delegate { Nv.EcrireLot(profil, valeurs, "« " + l.Nom + " » = " + o.Nom + " (" + (profil == null ? "tous les jeux" : profil) + ")"); },
                l.Nom + " : " + o.Nom + (Profil == null ? "" : " (" + Profil + ")") + ".", retour);
        }

        // Écrit en arrière-plan (sauvegarde automatique avant le premier changement), puis relit la ligne.
        void Ecrire(NvLigne l, Action ecriture, string message, Action annuler)
        {
            string erreur = null;
            U.Fond(delegate
            {
                try { if (!Programme.Simulation) Nv.SauvegardeAuto(); ecriture(); }
                catch (Exception e) { erreur = e.Message; }
            }, delegate
            {
                Action r;
                if (erreur != null) { Toast.Montrer(erreur, null, Couleur, false); Journal.Ecrire("Nvidia : " + erreur, "Erreur"); }
                else Toast.Montrer(message + (Programme.Simulation ? " (simulation)" : ""), annuler == null ? null : (Action)delegate
                {
                    U.Fond(delegate { try { annuler(); } catch (Exception e) { Programme.Trace(e.Message); } }, delegate { Action r2; if (rafraichir.TryGetValue(l, out r2)) r2(); });
                }, Couleur, true);
                if (rafraichir.TryGetValue(l, out r)) r();
            });
        }

        public static bool Confirmer(string titre, string texte, string niveau, string bouton)
        {
            var c = new ContenuBoite();
            c.Titre = titre; c.Intro = texte; c.Niveau = niveau;
            c.Glyphe = Boite.GlypheNiveau(niveau); c.Couleur = Coul.Niveau(niveau); c.CouleurPrincipal = Coul.Niveau(niveau);
            c.Choix.Add(new Choix("Annuler", MessageBoxResult.No));
            c.Choix.Add(new Choix(bouton, MessageBoxResult.Yes) { Principal = true });
            c.SiFerme = MessageBoxResult.No;
            return Boite.Montrer(c) == MessageBoxResult.Yes;
        }

        // « Garder ce réglage ? » avec compte à rebours : sans réponse en 15 s, rend false (on revient comme avant).
        public static bool Garder(string quoi)
        {
            if (Programme.Simulation) return true;
            var c = new ContenuBoite();
            c.Titre = "Garder ce réglage ?";
            c.Intro = quoi + "\n\nSi l'écran est noir ou illisible, ne touche à rien : tout revient comme avant tout seul.";
            c.Glyphe = "E7F4"; c.Couleur = Coul.Texte;
            var compte = U.Gras("Retour automatique dans 15 s.", Coul.Orange, Police.Nom);
            compte.Margin = new Thickness(0, 4, 0, 0);
            c.Extra = compte;
            c.Choix.Add(new Choix("Revenir comme avant", MessageBoxResult.No));
            c.Choix.Add(new Choix("Garder", MessageBoxResult.Yes) { Principal = true });
            c.SiFerme = MessageBoxResult.No;
            MessageBoxResult res = MessageBoxResult.No;
            var w = Boite.Construire(c, delegate (MessageBoxResult r) { res = r; });
            int reste = 15;
            var t = new DispatcherTimer();
            t.Interval = TimeSpan.FromSeconds(1);
            t.Tick += delegate
            {
                reste--;
                compte.Text = L.T("Retour automatique dans " + reste + " s.");
                if (reste <= 0) { t.Stop(); try { w.Close(); } catch { } }
            };
            t.Start();
            try { w.ShowDialog(); } catch (Exception e) { Programme.Trace("Garder : " + e.Message); }
            t.Stop();
            return res == MessageBoxResult.Yes;
        }

        public override void Actualiser()
        {
            if (texteCible == null) return;
            texteCible.Text = L.T(Profil == null
                ? "Les réglages 3D ci-dessous valent pour tous les jeux (profil global du pilote)."
                : "Les réglages 3D ci-dessous valent seulement pour le profil « " + Profil + " ». Le reste suit « tous les jeux ».");
            if (rbTous != null) { rbTous.IsChecked = Profil == null; rbJeu.IsChecked = Profil != null; rbJeu.Content = L.T(Profil == null ? "Un jeu précis…" : Profil); }
            foreach (var a in rafraichir.Values) a();
        }

        // ----- Choix d'un jeu (profil du pilote) -----
        void ChoisirJeu()
        {
            string choix = ChoisirProfil("Réglages pour un jeu précis", "Cherche le jeu par son nom ou celui de son .exe. Nvidia a déjà un profil pour la plupart des jeux.");
            if (choix != null) Profil = choix;
            Actualiser();
        }

        // Fenêtre de choix d'un profil : recherche, liste, et « Ajouter un jeu (.exe) ». Rend le nom du profil, ou null.
        // avance (Nvidia avancé) : les profils techniques de Nvidia (« 0x0C41:0x0097 »…) sont trouvés par la recherche.
        public static string ChoisirProfil(string titre, string aide, bool avance = false)
        {
            string resultat = null;
            var w = FenetreProfil(titre, aide, avance, delegate (string nom) { resultat = nom; });
            if (w == null) return null;
            return w.ShowDialog() == true ? resultat : null;
        }

        static void Fermer(Window w, bool ok)
        {
            try { w.DialogResult = ok; }
            catch (InvalidOperationException) { w.Close(); }   // fenêtre ouverte sans attendre (captures d'écran)
        }

        // Profil technique du pilote, sans nom de jeu : « 0x0C41:0x0097 ».
        public static bool Technique(string nom)
        {
            string n = (nom ?? "").Trim();
            return n.Length == 0 || System.Text.RegularExpressions.Regex.IsMatch(n, @"^(0x[0-9A-Fa-f]+[\s:_\-/.,]*)+$");
        }

        // Nom affiché et clé de tri : sans espaces ni signes devant (« [Remix] Painkiller » se range à « R »).
        static string Affiche(string nom) { return (nom ?? "").Trim(); }
        static string CleTri(string nom)
        {
            string n = Affiche(nom);
            int i = 0;
            while (i < n.Length && !char.IsLetterOrDigit(n[i])) i++;
            return i < n.Length ? n.Substring(i) : n;
        }

        public static Window FenetreProfil(string titre, string aide, bool avance, Action<string> choisi)
        {
            List<NvProfil> tous = null;
            string erreur = null;
            try { tous = Nv.Profils().Where(p => !p.Global).OrderBy(p => CleTri(p.Nom), StringComparer.CurrentCultureIgnoreCase).ToList(); }
            catch (Exception e) { erreur = e.Message; }
            if (tous == null) { U.Question(erreur ?? "Profils illisibles.", "Nvidia", MessageBoxButton.OK, MessageBoxImage.Warning); return null; }
            var profils = tous.Where(p => !Technique(p.Nom)).ToList();
            var techniques = tous.Where(p => Technique(p.Nom)).ToList();
            var parNom = new Dictionary<string, NvProfil>();
            foreach (var p in tous) parNom[p.Nom] = p;
            var w = U.NouvelleFenetre(titre, 620);
            w.MaxHeight = Math.Max(520, (U.Fenetre != null ? U.Fenetre.ActualHeight : 800) - 40);
            var racine = new Grid();
            U.Lignes(racine, "Auto", "*", "Auto");
            var haut = new StackPanel();
            haut.Margin = new Thickness(24, 20, 24, 10);
            haut.Children.Add(U.Gras(titre, Coul.Texte, Police.Section));
            haut.Children.Add(U.Texte(aide + " " + U.Pluriel(profils.Count, "profil de jeu", "profils de jeux") + " dans le pilote.", Coul.Sous, Police.Petit, new Thickness(0, 6, 0, 10)));
            var recherche = new TextBox();
            var st = U.Style("Recherche");
            if (st != null) recherche.Style = st;
            recherche.Tag = "Nom du jeu ou du .exe…";
            recherche.Height = 38;
            haut.Children.Add(recherche);
            U.Rang(racine, haut, 0);
            var defile = new ScrollViewer();
            defile.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            defile.Padding = new Thickness(24, 0, 18, 0);
            defile.MinHeight = 320;
            var liste = new StackPanel();
            defile.Content = liste;
            U.Rang(racine, defile, 1);

            Action<string> titreListe = delegate (string t)
            {
                var tb = U.Gras(t, Coul.Sous, Police.Petit);
                tb.Margin = new Thickness(2, liste.Children.Count == 0 ? 0 : 12, 0, 6);
                liste.Children.Add(tb);
            };
            Action<NvProfil> ligne = delegate (NvProfil p)
            {
                var b = U.Carte();
                b.Cursor = Cursors.Hand;
                // Le nom du jeu sur sa ligne, ce qu'on sait de lui en dessous (un long nom de .exe n'écrase plus le nom).
                var g = new StackPanel();
                var nomTb = U.Gras(Affiche(p.Nom), Coul.Texte, Police.Nom);
                nomTb.TextTrimming = TextTrimming.CharacterEllipsis;
                g.Children.Add(nomTb);
                var jeux = JeuxInstalles.Resultat;
                List<string> exes = null;
                bool installe = jeux != null && jeux.TryGetValue(p.Nom, out exes);
                string quoi = installe ? "Installé sur ton PC (" + string.Join(", ", exes.Take(2).ToArray()) + ")"
                    : Technique(p.Nom) ? "Profil technique de Nvidia" + PremierExe(p.Nom)
                    : p.Predefini ? "Profil Nvidia" : "Profil créé par toi";
                var info = U.Texte(quoi + "  ·  " + U.Pluriel(p.NbApplis, "programme", "programmes"), installe ? Coul.Vert : Coul.Discret, Police.Petit, new Thickness(0, 2, 0, 0));
                info.TextWrapping = TextWrapping.NoWrap;
                info.TextTrimming = TextTrimming.CharacterEllipsis;
                g.Children.Add(info);
                b.Child = g;
                U.Survol(b);
                string nom = p.Nom;
                b.MouseLeftButtonUp += delegate { choisi(nom); Fermer(w, true); };
                liste.Children.Add(b);
            };

            Action remplir = null;
            remplir = delegate
            {
                liste.Children.Clear();
                string q = recherche.Text.Trim();
                var jeux = JeuxInstalles.Resultat;
                Func<NvProfil, bool> estInstalle = p => jeux != null && jeux.ContainsKey(p.Nom);
                if (q.Length == 0)
                {
                    // Sans recherche : tes profils, puis les jeux installés sur ce PC.
                    var miens = profils.Where(p => !p.Predefini).ToList();
                    if (miens.Count > 0) { titreListe("Tes profils"); foreach (var p in miens) ligne(p); }
                    if (jeux == null)
                    {
                        titreListe("Jeux installés sur ton PC");
                        liste.Children.Add(U.Texte("Recherche des jeux installés (Steam, Epic, GOG, Xbox, Ubisoft…)…", Coul.Discret, Police.Petit, new Thickness(2, 0, 0, 0)));
                    }
                    else
                    {
                        var inst = profils.Where(p => p.Predefini && estInstalle(p)).ToList();
                        titreListe("Jeux installés sur ton PC" + (inst.Count > 0 ? "  (" + inst.Count + ")" : ""));
                        if (inst.Count == 0) liste.Children.Add(U.Texte("Aucun jeu installé n'a de profil Nvidia. Cherche-le par son nom ou ajoute son .exe.", Coul.Discret, Police.Petit, new Thickness(2, 0, 0, 0)));
                        foreach (var p in inst) ligne(p);
                    }
                    var fin = U.Texte("Tape le nom d'un jeu pour chercher parmi les " + profils.Count.ToString("N0", CultureInfo.CurrentCulture) + " profils de jeux de Nvidia."
                        + (avance && techniques.Count > 0 ? " Les " + techniques.Count + " profils techniques (« 0x… ») se trouvent en tapant 0x." : ""), Coul.Discret, Police.Petit, new Thickness(2, 14, 0, 4));
                    liste.Children.Add(fin);
                    return;
                }
                var vus = new List<NvProfil>();
                // Le nom d'un .exe (avec ou sans « .exe ») : le profil où Nvidia le range.
                foreach (string exe in new[] { q, q + ".exe" })
                {
                    if (!exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || exe.IndexOf(' ') >= 0) continue;
                    string pr = null;
                    try { pr = Nv.ProfilDe(exe); } catch { }
                    NvProfil trouve;
                    if (pr != null && parNom.TryGetValue(pr, out trouve) && !vus.Contains(trouve) && (avance || !Technique(pr))) vus.Add(trouve);
                }
                var source = avance ? profils.Concat(techniques) : profils;
                var corres = source.Where(p => p.Nom.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0)
                                   .OrderBy(p => estInstalle(p) ? 0 : !p.Predefini ? 1 : Technique(p.Nom) ? 3 : 2).ToList();
                foreach (var p in corres) { if (vus.Count >= 200) break; if (!vus.Contains(p)) vus.Add(p); }
                foreach (var p in vus) ligne(p);
                if (vus.Count == 0) liste.Children.Add(U.Texte("Aucun profil ne correspond. Ajoute le .exe du jeu avec le bouton en bas.", Coul.Discret, Police.Petit));
            };
            var minuteur = new DispatcherTimer();
            minuteur.Interval = TimeSpan.FromMilliseconds(150);
            minuteur.Tick += delegate { minuteur.Stop(); remplir(); };
            recherche.TextChanged += delegate { minuteur.Stop(); minuteur.Start(); };
            var bas = U.Pile(Orientation.Horizontal);
            bas.HorizontalAlignment = HorizontalAlignment.Right;
            bas.Margin = new Thickness(24, 12, 24, 20);
            bas.Children.Add(U.Bouton("Annuler", delegate { Fermer(w, false); }, null, "E711"));
            var ajout = U.Bouton("Ajouter un jeu (.exe)…", delegate
            {
                string p = AjouterJeu();
                if (p != null) { choisi(p); Fermer(w, true); }
            }, "BoutonAccent", "E710");
            ajout.Margin = new Thickness(8, 0, 0, 0);
            bas.Children.Add(ajout);
            U.Rang(racine, bas, 2);
            w.Content = racine;
            w.Loaded += delegate
            {
                remplir();
                recherche.Focus();
                // Jeux installés : cherchés une fois (en arrière-plan), la liste se met à jour à la fin.
                JeuxInstalles.Chercher(delegate { if (w.IsVisible && recherche.Text.Trim().Length == 0) remplir(); });
            };
            return w;
        }

        // Premier programme d'un profil technique (pour savoir à quoi il sert).
        static string PremierExe(string profil)
        {
            try
            {
                var a = Nv.Applis(profil).FirstOrDefault();
                return a == null || string.IsNullOrEmpty(a.Exe) ? "" : " (" + a.Exe + ")";
            }
            catch { return ""; }
        }

        // Choisit un .exe : s'il est déjà dans un profil, rend ce profil ; sinon crée un profil à son nom.
        public static string AjouterJeu()
        {
            var d = new Microsoft.Win32.OpenFileDialog();
            d.Title = "Choisis le .exe du jeu";
            d.Filter = "Programmes (*.exe)|*.exe";
            if (d.ShowDialog() != true) return null;
            string exe = Path.GetFileName(d.FileName);
            try
            {
                string deja = Nv.ProfilDe(exe);
                if (deja != null) { Toast.Montrer(exe + " est déjà dans le profil « " + deja + " ».", null, Coul.Rubrique("Nvidia"), true); return deja; }
                string nom = Path.GetFileNameWithoutExtension(d.FileName);
                try { var fv = System.Diagnostics.FileVersionInfo.GetVersionInfo(d.FileName); if (!string.IsNullOrEmpty(fv.ProductName) && fv.ProductName.Trim().Length > 2) nom = fv.ProductName.Trim(); }
                catch { }
                string final = nom;
                for (int i = 2; Nv.ProfilExiste(final); i++) final = nom + " (" + i + ")";
                if (!Programme.Simulation) Nv.SauvegardeAuto();
                Nv.CreerProfil(final);
                Nv.AjouterAppli(final, exe);
                Toast.Montrer("Profil « " + final + " » créé pour " + exe + (Programme.Simulation ? " (simulation)." : "."), null, Coul.Rubrique("Nvidia"), true);
                return final;
            }
            catch (Exception e) { U.Question(e.Message, "Nvidia", MessageBoxButton.OK, MessageBoxImage.Warning); return null; }
        }

        // ----- Réglages conseillés et remise à zéro -----
        void Conseilles()
        {
            var choix = new List<KeyValuePair<NvLigne, NvOption>>();
            foreach (var l in NvPanneau.Lignes)
                if (l.Conseil != null) choix.Add(new KeyValuePair<NvLigne, NvOption>(l, l.Options.First(o => o.Nom == l.Conseil)));
            var c = new ContenuBoite();
            c.Titre = "Réglages conseillés pour jouer";
            c.Intro = "Pour " + NomCible + ". Rien qui abîme l'image : seulement moins d'attente et une carte qui reste à pleine vitesse.";
            foreach (var kv in choix) c.Blocs.Add(new[] { kv.Key.Nom, kv.Value.Nom });
            c.Glyphe = "E945"; c.Niveau = "S"; c.Couleur = Coul.Vert;
            c.Choix.Add(new Choix("Annuler", MessageBoxResult.No));
            c.Choix.Add(new Choix("Appliquer", MessageBoxResult.Yes) { Principal = true });
            c.SiFerme = MessageBoxResult.No;
            if (Boite.Montrer(c) != MessageBoxResult.Yes) return;
            string profil = Profil, erreur = null;
            U.Fond(delegate
            {
                try
                {
                    if (!Programme.Simulation) Nv.SauvegardeAuto();
                    var tout = new List<KeyValuePair<uint, uint>>();
                    foreach (var kv in choix) tout.AddRange(NvPanneau.Valeurs(kv.Key, kv.Value));
                    Nv.EcrireLot(profil, tout, "réglages conseillés pour jouer (" + (profil ?? "tous les jeux") + ")");
                }
                catch (Exception e) { erreur = e.Message; }
            }, delegate
            {
                Toast.Montrer(erreur ?? ("Réglages conseillés appliqués pour " + NomCible + (Programme.Simulation ? " (simulation)." : ".")), null, Couleur, erreur == null);
                Actualiser();
            });
        }

        void RemettreTout()
        {
            if (!Confirmer("Tout remettre par défaut pour " + NomCible + " ?", "Les réglages 3D que tu as changés reviennent à ceux de Nvidia. Une sauvegarde complète des profils est faite avant, dans C:\\ProgramData\\Tweakium\\Nvidia.", "A", "Tout remettre")) return;
            string profil = Profil, erreur = null;
            U.Fond(delegate
            {
                try { if (!Programme.Simulation) Nv.SauvegardeAuto(); Nv.RemettreProfil(profil); }
                catch (Exception e) { erreur = e.Message; }
            }, delegate
            {
                Toast.Montrer(erreur ?? ("Réglages 3D remis par défaut pour " + NomCible + "."), null, Couleur, erreur == null);
                Actualiser();
            });
        }

        // ----- Bureau et système -----
        UIElement LigneRegistre(string nom, string desc, string niveau, string cle, string valeur, int oui, int non)
        {
            var carte = U.Carte(new Thickness(0, 0, 0, 8), new Thickness(18, 14, 16, 14));
            var g = U.Grille("*", "Auto");
            var textes = new StackPanel();
            textes.Margin = new Thickness(0, 0, 16, 0);
            var haut = new WrapPanel();
            var n = U.Gras(nom, Coul.Texte, Police.Nom); n.Margin = new Thickness(0, 0, 12, 2);
            haut.Children.Add(n); haut.Children.Add(U.Risque(niveau));
            textes.Children.Add(haut);
            textes.Children.Add(Court(desc));
            var droite = U.Pile(Orientation.Horizontal);
            droite.VerticalAlignment = VerticalAlignment.Center;
            var etat = U.Gras("", Coul.Discret, Police.Corps);
            etat.Width = 120; etat.TextAlignment = TextAlignment.Right; etat.Margin = new Thickness(0, 0, 12, 0); etat.VerticalAlignment = VerticalAlignment.Center;
            var cb = new CheckBox();
            cb.Background = Coul.P(Couleur);
            cb.Margin = new Thickness(0, 0, -10, 0);
            Action lire = delegate
            {
                int? v = Reg.Entier(cle, valeur);
                bool on = (v ?? oui) == oui;
                cb.IsChecked = on;
                etat.Text = L.T(on ? "Activé" : "Désactivé");
                etat.Foreground = Coul.P(on ? Couleur : Coul.Discret);
            };
            cb.Click += delegate
            {
                bool voulu = cb.IsChecked == true;
                if (Programme.Simulation) Journal.Ecrire("Simulation : " + nom + " " + (voulu ? "activé" : "désactivé") + " (rien n'est changé).");
                else
                {
                    try { using (var k = Reg.Creer(cle)) k.SetValue(valeur, voulu ? oui : non, Microsoft.Win32.RegistryValueKind.DWord); }
                    catch (Exception e) { Toast.Montrer(e.Message, null, Couleur, false); }
                }
                lire();
                if (Programme.Simulation) { cb.IsChecked = voulu; etat.Text = L.T(voulu ? "Simulé" : "Désactivé"); }
                Toast.Montrer(nom + " : " + (voulu ? "activé." : "désactivé.") + " Pris en compte à la prochaine ouverture de session.", null, Couleur, true);
            };
            lire();
            droite.Children.Add(etat); droite.Children.Add(cb);
            U.Cellule(g, textes, 0); U.Cellule(g, droite, 1);
            carte.Child = AvecDetails(carte, g, droite, new InfoDetails { Desc = desc, Retour = "Éteins l'interrupteur : pris en compte à la prochaine ouverture de session." });
            return carte;
        }

        // Compteurs de performance du GPU : par défaut, réservés aux administrateurs (protection de Nvidia).
        static string CleNvidiaAffichage()
        {
            const string cle = @"HKLM:\SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";
            foreach (string s in Reg.SousCles(cle))
                if ((Reg.Chaine(cle + "\\" + s, "ProviderName") ?? "").IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0) return cle + "\\" + s;
            return null;
        }

        UIElement LigneCompteurs()
        {
            string cle = CleNvidiaAffichage();
            if (cle == null) return LigneInfo("Compteurs de performance du GPU", "Clé du pilote introuvable.", false);
            return LigneRegistre("Compteurs de performance du GPU pour tous les programmes",
                "Laisse les outils de mesure (profileurs) lire les compteurs de la carte sans être administrateur. Nvidia les réserve aux administrateurs par sécurité. Demande un redémarrage.",
                "A", cle, "RmProfilingAdminOnly", 0, 1);
        }

        // Réglage vidéo RTX : « _User_Global_VAL_<nom> » dans la clé du pilote, et « _User_Global_XEN_<nom> » = 0x80000001
        // pour dire au pilote que la valeur a été choisie (c'est ce qu'écrit l'appli Nvidia).
        UIElement LigneVideo(string nom, string desc, string cle, string reglage, string[] libelles, int[] valeurs, string manque)
        {
            string val = "_User_Global_VAL_" + reglage, xen = "_User_Global_XEN_" + reglage;
            var carte = U.Carte(new Thickness(0, 0, 0, 8), new Thickness(18, 14, 16, 14));
            var g = U.Grille("*", "Auto");
            var textes = new StackPanel();
            textes.Margin = new Thickness(0, 0, 16, 0);
            var haut = new WrapPanel();
            var n = U.Gras(nom, Coul.Texte, Police.Nom); n.Margin = new Thickness(0, 0, 12, 2);
            haut.Children.Add(n); haut.Children.Add(U.Risque("S"));
            textes.Children.Add(haut);
            textes.Children.Add(Court(desc));
            var d = new Deroulant(220);
            d.Bouton.VerticalAlignment = VerticalAlignment.Center;
            int simule = -1;
            Action lire = delegate
            {
                int v = simule >= 0 ? simule : (Reg.Entier(cle, val) ?? 0);
                int i = Array.IndexOf(valeurs, v);
                d.Options(libelles, i);
                if (i < 0) d.Poser(-1, "Valeur " + v);
            };
            d.Choisi = delegate (int k)
            {
                int avant = simule >= 0 ? simule : (Reg.Entier(cle, val) ?? 0);
                Action<int> poser = delegate (int v)
                {
                    if (Programme.Simulation) { simule = v; Journal.Ecrire("Simulation : " + nom + " = " + v + " (rien n'est changé)."); return; }
                    using (var rk = Reg.Creer(cle))
                    {
                        rk.SetValue(val, v, Microsoft.Win32.RegistryValueKind.DWord);
                        rk.SetValue(xen, unchecked((int)0x80000001), Microsoft.Win32.RegistryValueKind.DWord);
                    }
                    Journal.Ecrire("Nvidia : " + nom + " = " + v + ".");
                };
                try { poser(valeurs[k]); }
                catch (Exception e) { Toast.Montrer(e.Message, null, Couleur, false); lire(); return; }
                lire();
                Toast.Montrer(nom + " : " + libelles[k] + (Programme.Simulation ? " (simulation)." : ". Rouvre le navigateur ou le lecteur vidéo."),
                    delegate { try { poser(avant); } catch (Exception e) { Programme.Trace(e.Message); } lire(); }, Couleur, true);
            };
            if (manque == null) lire();
            else
            {
                // Pas possible avec cette carte : montré grisé, avec la raison.
                d.Options(libelles, 0);
                d.Poser(-1, "Indisponible");
                d.Bouton.IsEnabled = false;
                Griser(carte, textes, manque);
            }
            var droiteV = U.Pile(Orientation.Horizontal);
            droiteV.VerticalAlignment = VerticalAlignment.Center;
            droiteV.Children.Add(d.Bouton);
            U.Cellule(g, textes, 0); U.Cellule(g, droiteV, 1);
            carte.Child = AvecDetails(carte, g, droiteV, new InfoDetails { Desc = desc, Retour = "Choisis l'ancienne valeur dans la liste." });
            return carte;
        }

        // Réglage impossible avec cette carte ou ces écrans : carte grisée et raison en clair.
        static void Griser(Border carte, StackPanel textes, string raison)
        {
            carte.Opacity = 0.55;
            var t = new TextBlock();
            t.TextWrapping = TextWrapping.Wrap;
            t.FontSize = Police.Corps;
            t.Margin = new Thickness(0, 6, 0, 0);
            var r1 = new Run(L.T("Pas disponible : "));
            r1.FontWeight = FontWeights.SemiBold;
            r1.Foreground = Coul.P(Coul.Texte);
            t.Inlines.Add(r1);
            var r2 = new Run(L.T(raison));
            r2.Foreground = Coul.P(Coul.Sous);
            t.Inlines.Add(r2);
            textes.Children.Add(t);
        }

        UIElement LigneInfo(string nom, string texte, bool grise)
        {
            var carte = U.Carte(new Thickness(0, 0, 0, 8), new Thickness(18, 14, 16, 14));
            var sp = new StackPanel();
            sp.Children.Add(U.Gras(nom, grise ? Coul.Discret : Coul.Texte, Police.Nom));
            sp.Children.Add(U.Texte(texte, Coul.Sous, Police.Corps, new Thickness(0, 4, 0, 0)));
            carte.Child = sp;
            return carte;
        }

        // ----- Un écran : définition, fréquence, couleurs, mise à l'échelle, vibrance, teinte, bureau, G-SYNC -----
        static readonly string[] NomsFormat = { "RGB", "YCbCr 4:2:2", "YCbCr 4:4:4", "YCbCr 4:2:0" };
        static readonly string[] NomsBpc = { "", "6 bits", "8 bits", "10 bits", "12 bits", "16 bits" };

        UIElement CarteEcran(Ecran e)
        {
            var carte = U.Carte(new Thickness(0, 0, 0, 10), new Thickness(18, 16, 16, 16));
            var pile = new StackPanel();
            var titre = U.Gras(e.Nom + (e.Principal ? "  ·  écran principal" : ""), Coul.Texte, Police.Carte);
            pile.Children.Add(titre);
            var resume = U.Texte("", Coul.Sous, Police.Corps, new Thickness(0, 4, 0, 8));
            pile.Children.Add(resume);
            Action majResume = null;

            // Définition et fréquence.
            var modes = Ecrans.Modes(e.NomGdi);
            var defs = modes.Select(m => m[0] + " × " + m[1]).Distinct().ToList();
            var dDef = new Deroulant(220);
            var dFreq = new Deroulant(160);
            Action majFreq = delegate
            {
                var fr = modes.Where(m => m[0] == e.Largeur && m[1] == e.Hauteur).Select(m => m[2]).Distinct().OrderByDescending(x => x).ToList();
                dFreq.Options(fr.Select(x => x + " Hz").ToList(), fr.IndexOf(e.Frequence));
                dFreq.Choisi = delegate (int k) { ChangerMode(e, e.Largeur, e.Hauteur, fr[k], majResume); };
            };
            dDef.Options(defs, defs.IndexOf(e.Largeur + " × " + e.Hauteur));
            dDef.Choisi = delegate (int k)
            {
                var p = defs[k].Split('×');
                int w = int.Parse(p[0].Trim()), h = int.Parse(p[1].Trim());
                int f = modes.Where(m => m[0] == w && m[1] == h).Select(m => m[2]).DefaultIfEmpty(60).Max();
                ChangerMode(e, w, h, f, delegate { if (majResume != null) majResume(); dDef.Poser(defs.IndexOf(e.Largeur + " × " + e.Hauteur), null); majFreq(); });
            };
            majFreq();
            int fMaxEcran = modes.Where(m => m[0] == e.Largeur && m[1] == e.Hauteur).Select(m => m[2]).DefaultIfEmpty(e.Frequence).Max();
            var rDef = Rang("Définition et fréquence", "Revient tout seul après 15 s si tu ne confirmes pas.", dDef.Bouton, dFreq.Bouton);
            // Conseil seulement s'il y a quelque chose à gagner : l'écran n'est pas à sa fréquence la plus haute.
            if (fMaxEcran > 0 && e.Frequence < fMaxEcran)
                AvecConseil(rDef, "monte à " + fMaxEcran + " Hz", "Il est en ce moment à " + e.Frequence + " Hz. Plus haut, la souris, les fenêtres et les jeux sont plus fluides.");

            // Couleurs de sortie.
            var dFormat = new Deroulant(150); var dBpc = new Deroulant(110); var dPlage = new Deroulant(130);
            var bNvidia = new CheckBox(); bNvidia.Background = Coul.P(Couleur); bNvidia.Margin = new Thickness(0, 0, -10, 0);
            var etatCouleur = U.Texte("", Coul.Discret, Police.Petit, new Thickness(0, 4, 0, 0));
            NvCouleur actuelle = null;
            Action lireCouleur = delegate
            {
                NvCouleur c = null;
                U.Fond(delegate { try { if (e.IdNvidia != 0) c = Nv.LireCouleur(e.IdNvidia); } catch { } }, delegate
                {
                    actuelle = c;
                    bool ok = c != null;
                    dFormat.Bouton.IsEnabled = dBpc.Bouton.IsEnabled = dPlage.Bouton.IsEnabled = ok && c.Politique == 0;
                    bNvidia.IsEnabled = ok;
                    if (!ok) { etatCouleur.Text = L.T("Couleurs de sortie non lisibles pour cet écran."); return; }
                    bNvidia.IsChecked = c.Politique != 0;
                    dFormat.Options(NomsFormat, c.Format < NomsFormat.Length ? c.Format : -1);
                    dBpc.Options(new[] { "6 bits", "8 bits", "10 bits", "12 bits" }, (int)c.Bpc - 1);
                    dPlage.Options(new[] { "Complète", "Limitée" }, c.Plage <= 1 ? c.Plage : -1);
                    etatCouleur.Text = L.T((c.Politique != 0 ? "Choisi par Nvidia : " : "Choisi par toi : ") + (c.Format < NomsFormat.Length ? NomsFormat[c.Format] : "?") + ", "
                        + (c.Bpc < NomsBpc.Length ? NomsBpc[c.Bpc] : "?") + ", plage " + (c.Plage == 0 ? "complète (0-255)" : c.Plage == 1 ? "limitée (16-235)" : "auto") + ".");
                });
            };
            Action<Action<NvCouleur>> changerCouleur = delegate (Action<NvCouleur> modif)
            {
                if (actuelle == null) return;
                var avant = new NvCouleur { Format = actuelle.Format, Colorimetrie = actuelle.Colorimetrie, Plage = actuelle.Plage, Bpc = actuelle.Bpc, Politique = actuelle.Politique, Profondeur = actuelle.Profondeur };
                var apres = new NvCouleur { Format = actuelle.Format, Colorimetrie = actuelle.Colorimetrie, Plage = actuelle.Plage, Bpc = actuelle.Bpc, Politique = 0, Profondeur = actuelle.Profondeur };
                modif(apres);
                apres.Colorimetrie = (byte)(apres.Format == 0 ? 0 : 0xFF);
                try
                {
                    if (apres.Politique == 0 && !Nv.CouleurPossible(e.IdNvidia, apres)) { Toast.Montrer("Cet écran n'accepte pas ce mélange de couleurs.", null, Couleur, false); lireCouleur(); return; }
                    Nv.EcrireCouleur(e.IdNvidia, apres);
                    if (!Garder("Couleurs de sortie de « " + e.Nom + " » changées.")) { Nv.EcrireCouleur(e.IdNvidia, avant); Toast.Montrer("Couleurs remises comme avant.", null, Couleur, true); }
                    else Toast.Montrer("Couleurs de sortie changées" + (Programme.Simulation ? " (simulation)." : "."), null, Couleur, true);
                }
                catch (Exception x) { Toast.Montrer(x.Message, null, Couleur, false); }
                lireCouleur();
            };
            bNvidia.Click += delegate
            {
                bool voulu = bNvidia.IsChecked == true;
                bNvidia.IsChecked = !voulu;
                if (voulu) changerCouleur(delegate (NvCouleur c) { c.Politique = 1; });
                else changerCouleur(delegate (NvCouleur c) { c.Politique = 0; });
            };
            dFormat.Choisi = delegate (int k) { changerCouleur(delegate (NvCouleur c) { c.Format = (byte)k; }); };
            dBpc.Choisi = delegate (int k) { changerCouleur(delegate (NvCouleur c) { c.Bpc = (uint)(k + 1); }); };
            dPlage.Choisi = delegate (int k) { changerCouleur(delegate (NvCouleur c) { c.Plage = (byte)k; }); };
            var pc = new StackPanel();
            var lc = U.Pile(Orientation.Horizontal);
            lc.Children.Add(U.Texte("Laisser Nvidia choisir", Coul.Sous, Police.Corps, new Thickness(0, 0, 8, 0)));
            lc.Children.Add(bNvidia);
            lc.Margin = new Thickness(0, 0, 0, 6);
            lc.HorizontalAlignment = HorizontalAlignment.Right;
            pc.Children.Add(lc);
            var lc2 = U.Pile(Orientation.Horizontal);
            dFormat.Bouton.Margin = dBpc.Bouton.Margin = new Thickness(0, 0, 6, 0);
            lc2.Children.Add(dFormat.Bouton); lc2.Children.Add(dBpc.Bouton); lc2.Children.Add(dPlage.Bouton);
            pc.Children.Add(lc2);
            var rc = Rang("Couleurs de sortie", "Format, profondeur et plage envoyés à l'écran.", pc);
            ((StackPanel)((Grid)rc).Children[0]).Children.Add(etatCouleur);
            AvecConseil(rc, "RGB en plage Complète (ou « Laisser Nvidia choisir »)", "En « Limitée » sur un écran de PC, les noirs deviennent gris.");
            lireCouleur();

            // Mise à l'échelle.
            var dMode = new Deroulant(200); var dPar = new Deroulant(170);
            var nomsMode = new[] { "Plein écran", "Format", "Pas de mise à l'échelle", "Mise à l'échelle par nombre entier" };
            Func<int, int[]> decoder = delegate (int s)
            {
                switch (s) { case 1: return new[] { 0, 0 }; case 6: return new[] { 1, 0 }; case 7: return new[] { 2, 0 }; case 2: return new[] { 0, 1 }; case 5: return new[] { 1, 1 }; case 3: return new[] { 2, 1 }; case 8: return new[] { 3, 1 }; }
                return new[] { -1, -1 };
            };
            Func<int, int, int> coder = delegate (int mode, int par)
            {
                if (mode == 3) return 8;
                if (par == 0) return mode == 0 ? 1 : mode == 1 ? 6 : 7;
                return mode == 0 ? 2 : mode == 1 ? 5 : 3;
            };
            int echelle = -1;
            Action lireEchelle = delegate
            {
                int s = -1;
                U.Fond(delegate { try { if (e.IdNvidia != 0) s = Nv.LireMiseAEchelle(e.IdNvidia); } catch { } }, delegate
                {
                    echelle = s;
                    var dp = decoder(s);
                    dMode.Options(nomsMode, dp[0]);
                    dPar.Options(new[] { "Écran", "Processeur graphique" }, dp[1]);
                    if (dp[0] < 0) { dMode.Poser(-1, s < 0 ? "Inconnu" : "Par défaut"); dPar.Poser(-1, s < 0 ? "Inconnu" : "Par défaut"); }
                    dMode.Bouton.IsEnabled = dPar.Bouton.IsEnabled = s >= 0;
                });
            };
            Action<int> changerEchelle = delegate (int s)
            {
                string err = null;
                U.Fond(delegate { try { Nv.EcrireMiseAEchelle(e.IdNvidia, s); } catch (Exception x) { err = x.Message; } }, delegate
                {
                    Toast.Montrer(err ?? ("Mise à l'échelle changée pour « " + e.Nom + " »" + (Programme.Simulation ? " (simulation)." : ".")), null, Couleur, err == null);
                    lireEchelle();
                });
            };
            dMode.Choisi = delegate (int k) { var dp = decoder(echelle); changerEchelle(coder(k, k == 3 ? 1 : Math.Max(0, dp[1]))); };
            dPar.Choisi = delegate (int k) { var dp = decoder(echelle); int m = Math.Max(0, dp[0]); if (k == 0 && m == 3) m = 1; changerEchelle(coder(m, k)); };
            dMode.Bouton.Margin = new Thickness(0, 0, 6, 0);
            var rEchelle = AvecConseil(Rang("Mise à l'échelle", "Pour un jeu dans une définition plus petite que l'écran.", dMode.Bouton, dPar.Bouton),
                "« Format » par « Processeur graphique »", "Le jeu garde ses proportions au lieu d'être déformé.");
            lireEchelle();

            // Couleurs : les mêmes curseurs que la page « Régler les paramètres de couleur du bureau » du panneau Nvidia.
            var reglage = CouleursEcrans.De(e.NomGdi);
            var couleurs = new StackPanel();
            var culture = CultureInfo.GetCultureInfo("fr-FR");
            Action garder = delegate { CouleursEcrans.Garder(reglage); };

            // Luminosité, contraste, gamma (rampe gamma de Windows).
            var cl = new Curseur(0, 100, 1, delegate (int p) { return p + " %"; });
            var cc = new Curseur(0, 100, 1, delegate (int p) { return p + " %"; });
            var cg = new Curseur(30, 280, 5, delegate (int p) { return (p / 100.0).ToString("0.00", culture); });
            cl.Poser(reglage.Luminosite); cc.Poser(reglage.Contraste); cg.Poser(reglage.Gamma);
            Func<bool> appliquerBureau = delegate
            {
                reglage.Luminosite = cl.Actuel; reglage.Contraste = cc.Actuel; reglage.Gamma = cg.Actuel;
                return Ecrans.Gamma(e.NomGdi, cl.Actuel, cc.Actuel, cg.Actuel / 100.0);
            };
            cl.Change = cc.Change = cg.Change = delegate (int v) { appliquerBureau(); };
            cl.Fin = cc.Fin = cg.Fin = delegate (int v)
            {
                if (!appliquerBureau()) Toast.Montrer("Windows refuse un réglage aussi fort.", null, Couleur, false);
                garder();
            };
            couleurs.Children.Add(RangCurseur("Luminosité", null, cl));
            couleurs.Children.Add(RangCurseur("Contraste", null, cc));
            couleurs.Children.Add(RangCurseur("Gamma", null, cg));

            // Vibrance numérique et teinte : fonctions du pilote que Nvidia ne documente pas (orange).
            int[] vib = null, tei = null;
            try { vib = Nv.LireVibrance(e.NomGdi); tei = Nv.LireTeinte(e.NomGdi); } catch { }
            Curseur cv = null, ct = null;
            Func<int, int> versPct = null;
            if (vib != null)
            {
                int mn = vib[1], mx = vib[2];
                cv = new Curseur(50, 100, 1, delegate (int p) { return p + " %"; });
                // Le panneau montre 50 % pour le niveau minimum du pilote, 100 % pour le maximum.
                versPct = delegate (int niv) { return 50 + (int)Math.Round((niv - mn) * 50.0 / (mx - mn)); };
                Func<int, int> versNiv = delegate (int p) { return mn + (int)Math.Round(Math.Max(0, p - 50) * (mx - mn) / 50.0); };
                cv.Poser(versPct(vib[0]));
                cv.Change = delegate (int p)
                {
                    try { int niv = versNiv(p); Nv.EcrireVibrance(e.NomGdi, niv); reglage.Vibrance = niv == mn ? -1 : niv; }
                    catch (Exception x) { Toast.Montrer(x.Message, null, Couleur, false); }
                };
                cv.Fin = delegate (int p) { garder(); };
                couleurs.Children.Add(RangCurseur("Vibrance numérique", "A", cv));
            }
            if (tei != null)
            {
                ct = new Curseur(0, 359, 1, delegate (int d) { return d + "°"; });
                ct.Poser(tei[0]);
                ct.Change = delegate (int d)
                {
                    try { Nv.EcrireTeinte(e.NomGdi, d); reglage.Teinte = d == tei[1] ? -1 : d; }
                    catch (Exception x) { Toast.Montrer(x.Message, null, Couleur, false); }
                };
                ct.Fin = delegate (int d) { garder(); };
                couleurs.Children.Add(RangCurseur("Teinte", "A", ct));
            }

            // Une seule ligne de texte, et le retour à la normale.
            var pied = U.Grille("*", "Auto");
            pied.Margin = new Thickness(0, 10, 0, 0);
            var tp = U.Texte("50 % et 1,00 = normal. Tweakium remet ces couleurs à chaque ouverture de session." + (vib == null && tei == null ? " Vibrance et teinte : pas proposées par le pilote pour cet écran." : ""), Coul.Discret, Police.Petit);
            tp.VerticalAlignment = VerticalAlignment.Center;
            U.Cellule(pied, tp, 0);
            var remettreCouleurs = U.Bouton("Normal", delegate
            {
                cl.Poser(50); cc.Poser(50); cg.Poser(100);
                appliquerBureau();
                try
                {
                    if (cv != null) { Nv.EcrireVibrance(e.NomGdi, vib[1]); reglage.Vibrance = -1; cv.Poser(50); }
                    if (ct != null) { Nv.EcrireTeinte(e.NomGdi, tei[1]); reglage.Teinte = -1; ct.Poser(tei[1]); }
                }
                catch (Exception x) { Toast.Montrer(x.Message, null, Couleur, false); }
                garder();
            }, null, "E777");
            remettreCouleurs.Margin = new Thickness(12, 0, 0, 0);
            U.Cellule(pied, remettreCouleurs, 1);
            couleurs.Children.Add(pied);

            // Résolutions personnalisées.
            var bPerso = U.Bouton("Résolutions personnalisées…", delegate { ResolutionsPerso(e, majResume); }, null, "E7F4");
            var rPerso = Rang("Résolutions personnalisées", "Une définition ou une fréquence que l'écran n'annonce pas (essai de 15 s).", "C", bPerso);

            // G-SYNC.
            var vrr = e.IdNvidia == 0 ? null : Nv.Vrr(e.IdNvidia);
            var rGsync = Rang("G-SYNC sur cet écran", vrr == null ? "État inconnu."
                : !vrr[0] ? "Cet écran (ou son câble) ne permet pas G-SYNC."
                : (vrr[1] ? "Compatible et activé" : "Compatible, mais pas activé") + (vrr[2] ? ", en marche en ce moment." : ".") + " Le réglage G-SYNC de la section « Synchronisation » vaut pour tous les écrans compatibles.", (UIElement)null);
            if (vrr != null && vrr[0] && !vrr[1]) AvecConseil(rGsync, "active-le (« G-SYNC » dans Paramètres 3D, Synchronisation)", "Plus de déchirure ni de saccade dans les jeux.");

            // Rangées dans l'ordre du panneau Nvidia : Modifier la résolution, couleurs du bureau, taille et position, G-SYNC.
            Intertitre(pile, "Modifier la résolution");
            pile.Children.Add(rDef);
            pile.Children.Add(rPerso);
            pile.Children.Add(rc);
            Intertitre(pile, "Régler les paramètres de couleur du bureau");
            pile.Children.Add(couleurs);
            Intertitre(pile, "Régler la taille et la position du bureau");
            pile.Children.Add(rEchelle);
            Intertitre(pile, "Configurer G-SYNC");
            pile.Children.Add(rGsync);

            majResume = delegate { resume.Text = L.T(e.Largeur + " × " + e.Hauteur + " à " + e.Frequence + " Hz" + (e.IdNvidia == 0 ? "  ·  pas branché sur la carte Nvidia" : "")); };
            majResume();
            carte.Child = pile;
            return carte;
        }

        // Petit titre dans la carte d'un écran : les pages du panneau Nvidia (« Modifier la résolution »…).
        static void Intertitre(StackPanel pile, string texte)
        {
            var t = U.Gras(texte.ToUpperInvariant(), Coul.Discret, Police.Petit);
            t.Margin = new Thickness(0, pile.Children.Count > 2 ? 22 : 10, 0, 0);
            pile.Children.Add(t);
        }

        // Une rangée courte avec un curseur : le nom à gauche, le curseur et sa valeur à droite.
        static UIElement RangCurseur(string nom, string niveau, Curseur c)
        {
            var g = U.Grille("*", "Auto");
            g.Margin = new Thickness(0, 6, 0, 0);
            var haut = U.Pile(Orientation.Horizontal);
            haut.VerticalAlignment = VerticalAlignment.Center;
            var n = U.Texte(nom, Coul.Texte, Police.Nom);
            n.Margin = new Thickness(0, 0, 10, 0);
            haut.Children.Add(n);
            if (niveau != null && niveau != "S") haut.Children.Add(U.Risque(niveau));
            U.Cellule(g, haut, 0);
            U.Cellule(g, c.Visuel, 1);
            return g;
        }

        // Une rangée dans la carte d'un écran : titre et texte à gauche, contrôles à droite.
        UIElement Rang(string nom, string desc, params UIElement[] controles) { return Rang(nom, desc, null, controles); }
        UIElement Rang(string nom, string desc, string niveau, params UIElement[] controles)
        {
            var g = U.Grille("*", "Auto");
            g.Margin = new Thickness(0, 10, 0, 0);
            var t = new StackPanel();
            t.Margin = new Thickness(0, 0, 16, 0);
            t.VerticalAlignment = VerticalAlignment.Center;
            var haut = new WrapPanel();
            var n = U.Gras(nom, Coul.Texte, Police.Nom);
            n.Margin = new Thickness(0, 0, 10, 0);
            haut.Children.Add(n);
            if (niveau != null && niveau != "S") haut.Children.Add(U.Risque(niveau));
            t.Children.Add(haut);
            var d = U.Texte(desc, Coul.Sous, Police.Petit, new Thickness(0, 2, 0, 0));
            d.LineHeight = 18;
            t.Children.Add(d);
            U.Cellule(g, t, 0);
            var droite = U.Pile(Orientation.Horizontal);
            droite.VerticalAlignment = VerticalAlignment.Center;
            if (controles != null) foreach (var c in controles) if (c != null) droite.Children.Add(c);
            U.Cellule(g, droite, 1);
            return g;
        }

        void ChangerMode(Ecran e, int w, int h, int f, Action apres)
        {
            int aw = e.Largeur, ah = e.Hauteur, af = e.Frequence;
            string err = Ecrans.Changer(e.NomGdi, w, h, f);
            if (err != null) { Toast.Montrer(err, null, Couleur, false); return; }
            if (!Garder("« " + e.Nom + " » est maintenant en " + w + " × " + h + " à " + f + " Hz."))
            {
                Ecrans.Changer(e.NomGdi, aw, ah, af);
                Toast.Montrer("Écran remis en " + aw + " × " + ah + " à " + af + " Hz.", null, Couleur, true);
            }
            else
            {
                e.Largeur = w; e.Hauteur = h; e.Frequence = f;
                Toast.Montrer("« " + e.Nom + " » : " + w + " × " + h + " à " + f + " Hz" + (Programme.Simulation ? " (simulation)." : "."), null, Couleur, true);
            }
            if (apres != null) apres();
        }

        // Fenêtre des résolutions personnalisées : celles déjà créées, et en créer une.
        void ResolutionsPerso(Ecran e, Action apres)
        {
            if (e.IdNvidia == 0) { Toast.Montrer("Cet écran n'est pas branché sur la carte Nvidia.", null, Couleur, false); return; }
            var w = U.NouvelleFenetre("Résolutions personnalisées", 560);
            var sp = new StackPanel();
            sp.Margin = new Thickness(24, 20, 24, 20);
            sp.Children.Add(U.Gras("Résolutions personnalisées de « " + e.Nom + " »", Coul.Texte, Police.Section));
            sp.Children.Add(U.Texte("Une définition ou une fréquence que l'écran n'annonce pas peut l'abîmer à la longue ou rester noire : Tweakium l'essaie 15 s, puis la garde seulement si tu confirmes.", Coul.Orange, Police.Petit, new Thickness(0, 6, 0, 12)));
            var existantes = new StackPanel();
            sp.Children.Add(existantes);
            Action lister = null;
            lister = delegate
            {
                existantes.Children.Clear();
                List<int[]> l = new List<int[]>();
                try { l = Nv.ResolutionsPerso(e.IdNvidia); } catch { }
                if (l.Count == 0) existantes.Children.Add(U.Texte("Aucune pour l'instant.", Coul.Discret, Police.Petit, new Thickness(0, 0, 0, 10)));
                for (int i = 0; i < l.Count; i++)
                {
                    int k = i;
                    var g = U.Grille("*", "Auto");
                    g.Margin = new Thickness(0, 0, 0, 6);
                    g.Children.Add(U.Texte(l[i][0] + " × " + l[i][1] + " à " + (l[i][2] / 1000.0).ToString("0.##", CultureInfo.GetCultureInfo("fr-FR")) + " Hz", Coul.Texte, Police.Corps));
                    var b = U.Bouton("Supprimer", delegate
                    {
                        try { Nv.SupprimerResolution(e.IdNvidia, k); } catch (Exception x) { Toast.Montrer(x.Message, null, Couleur, false); }
                        lister();
                    }, null, "E74D");
                    U.Cellule(g, b, 1);
                    existantes.Children.Add(g);
                }
            };
            lister();
            var ligne = U.Pile(Orientation.Horizontal);
            ligne.Margin = new Thickness(0, 6, 0, 0);
            Func<string, double, TextBox> champ = delegate (string defaut, double largeur)
            {
                var tb = new TextBox();
                tb.Text = defaut; tb.Width = largeur; tb.Padding = new Thickness(8, 6, 8, 6);
                tb.Background = Coul.P(Coul.Surface); tb.Foreground = Coul.P(Coul.Texte); tb.BorderBrush = Coul.P(Coul.Bord); tb.CaretBrush = Coul.P(Coul.Texte);
                return tb;
            };
            var tl = champ(e.Largeur.ToString(), 80); var th = champ(e.Hauteur.ToString(), 80); var tf = champ(e.Frequence.ToString(), 70);
            ligne.Children.Add(tl); ligne.Children.Add(U.Texte("  ×  ", Coul.Sous, Police.Nom)); ligne.Children.Add(th);
            ligne.Children.Add(U.Texte("  à  ", Coul.Sous, Police.Nom)); ligne.Children.Add(tf); ligne.Children.Add(U.Texte("  Hz", Coul.Sous, Police.Nom));
            foreach (UIElement x in ligne.Children) { var t = x as TextBlock; if (t != null) t.VerticalAlignment = VerticalAlignment.Center; }
            sp.Children.Add(ligne);
            var bas = U.Pile(Orientation.Horizontal);
            bas.HorizontalAlignment = HorizontalAlignment.Right;
            bas.Margin = new Thickness(0, 16, 0, 0);
            bas.Children.Add(U.Bouton("Fermer", delegate { w.DialogResult = false; }, null, "E711"));
            var essayer = U.Bouton("Essayer", delegate
            {
                int lw, lh; double lf;
                if (!int.TryParse(tl.Text.Trim(), out lw) || !int.TryParse(th.Text.Trim(), out lh) || !double.TryParse(tf.Text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out lf)
                    || lw < 320 || lh < 200 || lw > 16384 || lh > 16384 || lf < 23 || lf > 600)
                { Toast.Montrer("Définition ou fréquence impossible.", null, Couleur, false); return; }
                if (!Confirmer("Essayer " + lw + " × " + lh + " à " + lf + " Hz ?", "L'écran peut rester noir quelques secondes. Sans confirmation, tout revient comme avant après 15 s.", "C", "Essayer")) return;
                string err = Nv.EssayerResolution(e.IdNvidia, lw, lh, lf);
                if (err != null) { Toast.Montrer(err, null, Couleur, false); return; }
                if (Garder("Résolution personnalisée " + lw + " × " + lh + " à " + lf + " Hz en essai."))
                {
                    try { Nv.GarderResolution(e.IdNvidia); Toast.Montrer("Résolution personnalisée gardée" + (Programme.Simulation ? " (simulation)." : "."), null, Couleur, true); }
                    catch (Exception x) { Toast.Montrer(x.Message, null, Couleur, false); }
                }
                else { Nv.AnnulerResolution(e.IdNvidia); Toast.Montrer("Essai annulé : écran comme avant.", null, Couleur, true); }
                lister();
            }, "BoutonAccent", "E768");
            essayer.Margin = new Thickness(8, 0, 0, 0);
            bas.Children.Add(essayer);
            sp.Children.Add(bas);
            w.Content = sp;
            w.ShowDialog();
            if (apres != null) apres();
        }
    }

    // ----- Jeux installés sur ce PC : dossiers de Steam, Epic, GOG, Xbox, Ubisoft, EA, Battle.net, Riot… -----
    // Chaque .exe trouvé est donné au pilote, qui dit dans quel profil il le range (le même calcul qu'au lancement
    // du jeu). Lecture seule, une fois par lancement de Tweakium, en arrière-plan.
    public static class JeuxInstalles
    {
        static Dictionary<string, List<string>> resultat;    // profil -> .exe trouvés
        static bool enCours;
        static readonly List<Action> attente = new List<Action>();
        public static int NbExe, NbDossiers;

        public static Dictionary<string, List<string>> Resultat { get { return resultat; } }

        public static void Chercher(Action fini)
        {
            if (resultat != null) { if (fini != null) fini(); return; }
            if (fini != null) attente.Add(fini);
            if (enCours) return;
            enCours = true;
            Dictionary<string, List<string>> r = null;
            U.Fond(delegate
            {
                try { r = Calculer(); }
                catch (Exception e) { Programme.Trace("Jeux installés : " + e.Message); }
            }, delegate
            {
                resultat = r ?? new Dictionary<string, List<string>>();
                enCours = false;
                var l = attente.ToList();
                attente.Clear();
                foreach (var a in l) { try { a(); } catch (Exception e) { Programme.Trace("Jeux installés : " + e.Message); } }
            });
        }

        public static Dictionary<string, List<string>> Calculer()
        {
            var res = new Dictionary<string, List<string>>();
            if (!Nv.Pret && !Nv.Demarrer()) return res;
            var debut = DateTime.Now;
            var dossiers = Dossiers();
            NbDossiers = dossiers.Count;
            int n = 0;
            foreach (string d in dossiers)
            {
                foreach (string exe in Exes(d))
                {
                    if (++n > 8000 || (DateTime.Now - debut).TotalSeconds > 25) break;
                    string nom = Path.GetFileName(exe);
                    if (Ignorer(nom)) continue;
                    string p = null;
                    try { p = Nv.ProfilDe(exe); } catch { }
                    if (p == null || PageNvidia.Technique(p)) continue;
                    List<string> l;
                    if (!res.TryGetValue(p, out l)) { l = new List<string>(); res[p] = l; }
                    if (!l.Any(x => string.Equals(x, nom, StringComparison.OrdinalIgnoreCase))) l.Add(nom);
                }
            }
            NbExe = n;
            Programme.Trace("Jeux installés : " + res.Count + " profils, " + n + " .exe dans " + dossiers.Count + " dossiers (" + (int)(DateTime.Now - debut).TotalMilliseconds + " ms)");
            return res;
        }

        // .exe qui ne sont pas des jeux : installateurs, rapports de plantage, et les lanceurs (Epic, Riot, Steam, EA, Ubisoft, Battle.net…).
        static readonly string[] Bruit = { "unins", "crash", "setup", "redist", "install", "updat", "helper", "report", "dxsetup", "vcredist", "vc_redist", "dotnet", "cefsharp", "qtwebengine", "easyanticheat", "battleye", "uninst",
            "launcher", "overlay", "leagueclient", "riotclient", "epicgames", "steam.exe", "steamwebhelper", "eadesktop", "origin.exe", "upc.exe", "uplay", "battle.net", "galaxyclient", "socialclub", "rockstarservice" };
        static bool Ignorer(string nom)
        {
            string n = nom.ToLowerInvariant();
            return Bruit.Any(b => n.Contains(b));
        }

        // .exe d'un dossier de jeux, sur quelques niveaux (les jeux rangent leur .exe près du haut).
        static IEnumerable<string> Exes(string racine)
        {
            var pile = new Stack<KeyValuePair<string, int>>();
            pile.Push(new KeyValuePair<string, int>(racine, 0));
            int vus = 0;
            while (pile.Count > 0 && vus < 4000)
            {
                var kv = pile.Pop();
                vus++;
                string[] fichiers = null, sous = null;
                try { fichiers = Directory.GetFiles(kv.Key, "*.exe"); } catch { }
                if (fichiers != null) foreach (string f in fichiers) yield return f;
                if (kv.Value >= 5) continue;
                try { sous = Directory.GetDirectories(kv.Key); } catch { }
                if (sous == null) continue;
                foreach (string s in sous)
                {
                    try { if ((File.GetAttributes(s) & FileAttributes.ReparsePoint) != 0) continue; } catch { continue; }
                    string nom = Path.GetFileName(s).ToLowerInvariant();
                    if (nom.StartsWith("_") || nom.StartsWith(".") || nom == "redist" || nom == "directx" || nom == "support" || nom.Contains("commonredist")) continue;
                    pile.Push(new KeyValuePair<string, int>(s, kv.Value + 1));
                }
            }
        }

        static void Ajouter(List<string> l, string d)
        {
            if (string.IsNullOrEmpty(d)) return;
            try
            {
                d = d.Trim().Trim('"').Replace('/', '\\').TrimEnd('\\');
                if (d.Length < 4 || !Directory.Exists(d)) return;
                if (!l.Any(x => string.Equals(x, d, StringComparison.OrdinalIgnoreCase))) l.Add(d);
            }
            catch { }
        }

        static string Lire(Microsoft.Win32.RegistryKey k, string nom) { try { return k == null ? null : k.GetValue(nom) as string; } catch { return null; } }

        static List<string> Dossiers()
        {
            var l = new List<string>();
            // Steam : toutes les bibliothèques (libraryfolders.vdf).
            try
            {
                string steam = null;
                using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam")) steam = Lire(k, "SteamPath");
                if (steam == null) using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam")) steam = Lire(k, "InstallPath");
                if (steam != null)
                {
                    steam = steam.Replace('/', '\\');
                    var libs = new List<string> { steam };
                    string vdf = Path.Combine(steam, @"steamapps\libraryfolders.vdf");
                    if (File.Exists(vdf))
                        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\""))
                            libs.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
                    foreach (string lib in libs) Ajouter(l, Path.Combine(lib, @"steamapps\common"));
                }
            }
            catch (Exception e) { Programme.Trace("Jeux Steam : " + e.Message); }
            // Epic : un manifeste par jeu.
            try
            {
                string man = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Epic\EpicGamesLauncher\Data\Manifests");
                if (Directory.Exists(man))
                    foreach (string f in Directory.GetFiles(man, "*.item"))
                    {
                        var m = System.Text.RegularExpressions.Regex.Match(File.ReadAllText(f), "\"InstallLocation\"\\s*:\\s*\"([^\"]+)\"");
                        if (m.Success) Ajouter(l, m.Groups[1].Value.Replace(@"\\", @"\"));
                    }
            }
            catch (Exception e) { Programme.Trace("Jeux Epic : " + e.Message); }
            // GOG, Ubisoft : registre.
            foreach (var cle in new[] { new[] { @"SOFTWARE\WOW6432Node\GOG.com\Games", "path" }, new[] { @"SOFTWARE\WOW6432Node\Ubisoft\Launcher\Installs", "InstallDir" } })
            {
                try
                {
                    using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(cle[0]))
                        if (k != null) foreach (string s in k.GetSubKeyNames()) using (var sk = k.OpenSubKey(s)) Ajouter(l, Lire(sk, cle[1]));
                }
                catch { }
            }
            // Programmes installés des éditeurs de jeux (EA, Battle.net, Riot, Rockstar…).
            string[] editeurs = { "electronic arts", "blizzard", "riot games", "rockstar", "ubisoft", "bethesda", "cd projekt", "activision", "mojang", "square enix", "bandai namco", "sega", "capcom", "2k", "wargaming", "gaijin", "hoyoverse", "cognosphere", "krafton", "battlestate", "paradox" };
            foreach (var vue in new[] { Microsoft.Win32.Registry.LocalMachine, Microsoft.Win32.Registry.CurrentUser })
                foreach (string chemin in new[] { @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall" })
                {
                    try
                    {
                        using (var k = vue.OpenSubKey(chemin))
                            if (k != null) foreach (string s in k.GetSubKeyNames())
                                using (var sk = k.OpenSubKey(s))
                                {
                                    string ed = (Lire(sk, "Publisher") ?? "").ToLowerInvariant();
                                    string lieu = Lire(sk, "InstallLocation");
                                    if (string.IsNullOrEmpty(lieu)) continue;
                                    if (s.StartsWith("Steam App", StringComparison.OrdinalIgnoreCase) || editeurs.Any(e => ed.Contains(e))) Ajouter(l, lieu);
                                }
                    }
                    catch { }
                }
            // Dossiers de jeux habituels, sur chaque disque.
            foreach (var di in DriveInfo.GetDrives())
            {
                try
                {
                    if (di.DriveType != DriveType.Fixed || !di.IsReady) continue;
                    string r = di.RootDirectory.FullName;
                    foreach (string s in new[] { "XboxGames", "Games", "Jeux", @"SteamLibrary\steamapps\common", "Epic Games", @"Program Files\Epic Games", "GOG Games", @"Program Files (x86)\GOG Galaxy\Games", "Riot Games", @"Program Files\EA Games", @"Program Files (x86)\Origin Games", @"Program Files\Rockstar Games", @"Program Files (x86)\Ubisoft\Ubisoft Game Launcher\games", @"Program Files (x86)\Steam\steamapps\common" })
                        Ajouter(l, Path.Combine(r, s));
                }
                catch { }
            }
            // Un dossier déjà compris dans un autre n'est parcouru qu'une fois.
            var garde = new List<string>();
            foreach (string d in l.OrderBy(x => x.Length))
                if (!garde.Any(g => d.StartsWith(g + "\\", StringComparison.OrdinalIgnoreCase))) garde.Add(d);
            return garde;
        }
    }
}
