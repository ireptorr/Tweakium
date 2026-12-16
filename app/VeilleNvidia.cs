// Tweakium : te prévenir quand il y a quelque chose à installer, même quand tu ne regardes pas Tweakium.
// - VeilleNvidia : une fois par jour, Tweakium demande à Nvidia son dernier pilote pour ta carte (le même service que la
//   page Pilotes et que le logiciel de Nvidia : l'identifiant de la carte et la version de Windows, rien d'autre) et le
//   compare au tien. Plus récent : une notification de Windows, une seule fois par version, quand Tweakium n'est pas devant
//   toi (Notifications.cs), et la pastille ci-dessous. Seulement sur un PC avec une carte Nvidia, et tant que Tweakium est
//   ouvert ou en fond (À propos > Notifications > « Lancer Tweakium avec Windows » pour qu'il le soit toujours).
// - PastilleBarre : un petit chiffre sur l'icône de Tweakium, sur son bouton de la barre des tâches et près de l'horloge :
//   le nombre de choses à installer (nouvelle version de Tweakium, nouveau pilote Nvidia). Il part tout seul une fois
//   installées.
using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;
using Microsoft.Win32;
using SD = System.Drawing;

namespace Tweakium
{
    public static class VeilleNvidia
    {
        const int HeuresEntreDemandes = 24;                              // Nvidia est interrogé une fois par jour au plus
        static readonly TimeSpan Tour = TimeSpan.FromMinutes(30);        // est-ce l'heure ? et ton pilote, installé entre-temps ?
        static readonly TimeSpan PremierTour = TimeSpan.FromSeconds(20); // après le démarrage, pour qu'il reste fluide

        public static string Carte, Installe, Dernier, Type;   // nom de la carte ; versions « 566.36 » ; « GameReady » ou « Studio »
        public static string[] Reponse;                         // dernière réponse complète de Nvidia depuis le lancement { version, date, lien }
        public static bool? AvecNvidia;                         // null : carte pas encore lue
        public static event Action Change;
        static DispatcherTimer minuteur;
        static bool enCours, exemple;

        static bool Essais { get { return Captures.Dossier != null || AutoTest.Fichier != null || CapturesPages.Dossier != null; } }
        public static bool Voulue { get { return Notifications.Voulue(Notifications.Pilote); } }
        static string TypeChoisi { get { return PiloteNvidia.Studio ? "Studio" : "GameReady"; } }

        // Un pilote plus récent que le tien est sorti, du type choisi dans la page Pilotes (Game Ready ou Studio).
        public static bool Disponible
        {
            get
            {
                if (exemple) return true;
                if (!Voulue || string.IsNullOrEmpty(Installe) || string.IsNullOrEmpty(Dernier) || Type != TypeChoisi) return false;
                return PiloteNvidia.Comparer(Installe, Dernier) < 0;
            }
        }

        public static void Init()
        {
            // La dernière réponse de Nvidia est gardée : la pastille revient dès le lancement, même sans Internet.
            Dernier = Notifications.Valeur("PiloteDernier");
            Type = Notifications.Valeur("PiloteType");
            // Une réponse demandée ailleurs (pages Pilotes et Nvidia) compte aussi : la pastille suit ce que tu vois.
            PiloteNvidia.Repondu += delegate (bool studio, string[] res)
            {
                if (Essais || res == null || res.Length < 3) return;
                U.SurUI(delegate { Retenir(res, studio); Annoncer(); });
            };
            if (Essais) return;
            Progression.Terminee += delegate (Operation o) { if (o != null && !Progression.Exemple) Verifier(false); };   // un pilote vient peut-être d'être installé
            minuteur = new DispatcherTimer();
            minuteur.Interval = PremierTour;
            minuteur.Tick += delegate { minuteur.Interval = Tour; Verifier(false); };
            minuteur.Start();
        }

        // Relit ta carte et ton pilote ; demande à Nvidia si la dernière réponse a plus d'un jour (ou forcer).
        public static void Verifier(bool forcer)
        {
            if (Essais || enCours || exemple || !Voulue) return;
            bool studio = PiloteNvidia.Studio;
            bool demander = forcer || string.IsNullOrEmpty(Dernier) || Type != TypeChoisi || AuMoinsUnJour();
            enCours = true;
            string[] carte = null, res = null;
            string erreur = null;
            U.Fond(delegate
            {
                carte = PiloteNvidia.Installe();
                if (carte != null && demander) res = PiloteNvidia.Demander(carte[0], studio, null, out erreur);
            }, delegate
            {
                enCours = false;
                AvecNvidia = carte != null;
                if (carte == null) { Installe = null; Annoncer(); return; }   // pas (ou plus) de carte Nvidia : rien à signaler
                Carte = carte[2];
                Installe = carte[1];
                // La réponse est déjà retenue (PiloteNvidia.Repondu, juste avant) ; sans réponse, nouvel essai au prochain tour.
                if (demander && res == null) Programme.Trace("Pilote Nvidia : Nvidia n'a pas répondu (" + (erreur ?? "?") + "), nouvel essai dans " + (int)Tour.TotalMinutes + " min.");
                else if (res != null) Programme.Trace("Pilote Nvidia : installé " + Installe + ", dernier " + (studio ? "Studio" : "Game Ready") + " " + res[0] + ".");
                Annoncer();
            });
        }

        static bool AuMoinsUnJour()
        {
            DateTime d;
            if (!DateTime.TryParse(Notifications.Valeur("PiloteVerifieLe"), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out d)) return true;
            var ecart = DateTime.UtcNow - d.ToUniversalTime();
            return ecart.TotalHours >= HeuresEntreDemandes || ecart.TotalMinutes < -5;   // horloge du PC remise en arrière : on redemande
        }

        // Garde la réponse de Nvidia et son heure (notifications.json).
        static void Retenir(string[] res, bool studio)
        {
            if (res == null || string.IsNullOrEmpty(res[0])) return;
            Reponse = res;
            Dernier = res[0];
            Type = studio ? "Studio" : "GameReady";
            Notifications.Garder("PiloteDernier", Dernier);
            Notifications.Garder("PiloteType", Type);
            Notifications.Garder("PiloteVerifieLe", DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture));
        }

        static void Annoncer()
        {
            if (Disponible && !exemple) Notifications.NouveauPilote(Dernier, Installe);
            if (Change != null) Change();
        }

        // Interrupteur « Nouveau pilote Nvidia » (À propos) : rallumé, on regarde tout de suite.
        public static void Rallumer() { if (Voulue) Verifier(false); else Annoncer(); }

        // ----- Captures (avant / après) : un pilote d'exemple plus récent que le tien, rien n'est demandé à Nvidia -----
        public static void Exemple(bool oui)
        {
            if (exemple == oui) return;
            exemple = oui;
            if (oui) { Carte = "NVIDIA GeForce RTX 4070"; Installe = "621.47"; Dernier = "625.10"; Type = TypeChoisi; AvecNvidia = true; }
            else { Carte = Installe = Dernier = Type = null; }
            if (Change != null) Change();
        }

        // ----- Essai (auto-test) : la vraie demande à Nvidia, pour une carte connue, et la logique de la pastille -----
        public static void Essai(Action<bool, string> verifier, Action<string> l)
        {
            try
            {
                verifier(PiloteNvidia.Lisible("32.0.15.6636") == "566.36" && PiloteNvidia.Lisible("31.0.15.2147") == "521.47",
                    "Pilote Nvidia : version de Windows lue en version Nvidia (32.0.15.6636 = 566.36)");
                var carte = PiloteNvidia.Installe();
                l("INFO    Pilote Nvidia : " + (carte == null ? "pas de carte Nvidia sur ce PC" : carte[2] + " (" + carte[0] + "), pilote " + carte[1]));
                // GeForce RTX 3060 Ti (DEV_2489) : la même demande que celle de chaque jour, à défaut de carte Nvidia ici.
                string err;
                var res = PiloteNvidia.Demander(carte != null ? carte[0] : "2489", false, null, out err);
                Version v;
                verifier(res != null && Version.TryParse(res[0], out v) && v.Major >= 500 && res[2].StartsWith("https://", StringComparison.OrdinalIgnoreCase),
                    "Pilote Nvidia : Nvidia répond à la vérification de chaque jour (" + (res == null ? "pas de réponse : " + err : "dernier Game Ready " + res[0] + " du " + res[1]) + ")");
                string avant = Installe, dernier = Dernier, type = Type;
                Installe = "561.09"; Dernier = "566.36"; Type = TypeChoisi;
                bool plusRecent = Disponible || !Voulue;
                Installe = "566.36";
                bool aJour = !Disponible;
                Installe = avant; Dernier = dernier; Type = type;
                verifier(plusRecent && aJour, "Pilote Nvidia : 566.36 signalé à qui a le 561.09, rien à qui l'a déjà");
            }
            catch (Exception e) { verifier(false, "Pilote Nvidia, vérification de chaque jour : " + e.Message); }
        }
    }

    // ----- Le petit chiffre sur l'icône de Tweakium -----
    public static class PastilleBarre
    {
        static int nombre = -1;
        static bool piloteSignale;

        public static void Init()
        {
            MiseAJour.Change += Rafraichir;
            BandeauMaj.Change += Rafraichir;
            VeilleNvidia.Change += Rafraichir;
            Rafraichir();
        }

        // Une nouvelle version de Tweakium à installer (pas ignorée, pas déjà en place, et sa notification pas coupée).
        public static bool MajDisponible
        {
            get
            {
                string v = MiseAJour.Version;
                return v != null && !BandeauMaj.Installee && !BandeauMaj.Ignoree(v) && Notifications.Voulue(Notifications.Maj);
            }
        }

        public static int Compter() { return (MajDisponible ? 1 : 0) + (VeilleNvidia.Disponible ? 1 : 0); }

        public static void Rafraichir()
        {
            int n = Compter();
            bool pilote = VeilleNvidia.Disponible;
            // Menu de gauche : « Nouveau » à côté de Pilotes, comme à côté d'À propos pour une nouvelle version.
            if (pilote != piloteSignale && FenetrePrincipale.Instance != null)
            {
                piloteSignale = pilote;
                FenetrePrincipale.Instance.Pastille("Pilotes", pilote ? "Nouveau" : null);
            }
            if (n == nombre) return;
            nombre = n;
            BoutonBarre(n);
            Notifications.Pastille(n);
        }

        // Le bouton de la fenêtre dans la barre des tâches (« icône de superposition » de Windows, en bas à droite du logo).
        static void BoutonBarre(int n)
        {
            var f = FenetrePrincipale.Instance;
            if (f == null || f.Fenetre == null) return;
            try
            {
                if (f.Fenetre.TaskbarItemInfo == null)
                {
                    if (n == 0) return;
                    f.Fenetre.TaskbarItemInfo = new TaskbarItemInfo();
                }
                f.Fenetre.TaskbarItemInfo.Overlay = n > 0 ? Chiffre(n, 32) : null;   // Windows la réduit à la taille d'une petite icône
            }
            catch (Exception e) { Programme.Trace("Pastille de la barre des tâches : " + e.Message); }
        }

        // Le chiffre dans un carré aux coins arrondis (jamais un rond, DESIGN.md), dans la couleur des mises à jour
        // (Teinte.Azur, comme le bandeau « nouvelle version »), chiffre en encre foncée et liseré foncé qui le détache du logo.
        // Les tailles sont des parts du carré : il est dessiné en 32 px pour la barre des tâches et en 10 px près de l'horloge.
        static void Dessiner(DrawingContext dc, double t, int n)
        {
            var fond = Coul.Fixe(Teinte.Azur);
            var encre = Coul.Fixe(Coul.Encre);
            double bord = Math.Max(1, Math.Round(t / 16));
            var carre = new Rect(bord / 2, bord / 2, t - bord, t - bord);
            dc.DrawRoundedRectangle(fond, new Pen(encre, bord), carre, t * 0.22, t * 0.22);
            string texte = n > 9 ? "9+" : n.ToString(CultureInfo.InvariantCulture);
            var ft = new FormattedText(texte, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface(U.Titres, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal), t * (n > 9 ? 0.5 : 0.7), encre, 1.0);
            var g = ft.BuildGeometry(new Point(0, 0));
            var b = g.Bounds;
            if (b.IsEmpty) return;
            dc.PushTransform(new TranslateTransform((t - b.Width) / 2 - b.X, (t - b.Height) / 2 - b.Y));
            dc.DrawGeometry(encre, null, g);
            dc.Pop();
        }

        public static BitmapSource Chiffre(int n, int taille)
        {
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen()) Dessiner(dc, taille, n);
            var rtb = new RenderTargetBitmap(taille, taille, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(dv);
            rtb.Freeze();
            return rtb;
        }

        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);

        // L'icône près de l'horloge avec le chiffre en bas à droite. La nouvelle icône est à toi : Dispose quand elle est remplacée.
        // L'icône de départ est lue par son HICON, celui que Windows montre déjà (Icon.ToBitmap lit mal les icônes en PNG).
        public static SD.Icon IconeAvec(SD.Icon icone, int n)
        {
            int s = icone.Width, t = (int)Math.Round(s * 0.65);
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                dc.DrawImage(DepuisIcone(icone), new Rect(0, 0, s, s));
                dc.PushTransform(new TranslateTransform(s - t, s - t));
                Dessiner(dc, t, n);
                dc.Pop();
            }
            var rtb = new RenderTargetBitmap(s, s, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(dv);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(rtb));
            using (var flux = new MemoryStream())
            {
                png.Save(flux);
                flux.Position = 0;
                using (var bmp = new SD.Bitmap(flux))
                {
                    IntPtr h = bmp.GetHicon();
                    try { using (var tmp = SD.Icon.FromHandle(h)) return (SD.Icon)tmp.Clone(); }
                    finally { DestroyIcon(h); }
                }
            }
        }

        static BitmapSource DepuisIcone(SD.Icon icone)
        {
            return System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(icone.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
        }

        // Windows peut cacher toutes les pastilles de la barre des tâches (Paramètres > Personnalisation > Barre des tâches >
        // Comportements de la barre des tâches > « Afficher les badges sur les applications de la barre des tâches »).
        public static bool CacheesDansWindows
        {
            get
            {
                try
                {
                    using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced"))
                    {
                        object v = k != null ? k.GetValue("TaskbarBadges") : null;
                        return v is int && (int)v == 0;
                    }
                }
                catch { return false; }
            }
        }

        // Essai (auto-test) : le chiffre dessiné (des pixels de la couleur des mises à jour), l'icône près de l'horloge
        // composée, et la pastille posée puis retirée sur le vrai bouton de la fenêtre.
        public static void Essai(Action<bool, string> verifier)
        {
            try
            {
                var img = Chiffre(1, 32);
                var px = new byte[32 * 32 * 4];
                img.CopyPixels(px, 32 * 4, 0);
                int bleus = 0, fonces = 0;
                for (int i = 0; i < px.Length; i += 4)
                {
                    if (px[i + 3] < 250) continue;
                    if (px[i] > 200 && px[i + 2] < 120) bleus++;              // Teinte.Azur : beaucoup de bleu, peu de rouge (BGRA)
                    else if (px[i] < 60 && px[i + 1] < 60 && px[i + 2] < 60) fonces++;   // Coul.Encre : le chiffre et le liseré
                }
                // Icône près de l'horloge : en dehors du coin du chiffre, les mêmes pixels que l'icône de départ.
                SD.Icon ic = null, avec = null;
                bool horloge = false;
                int differents = -1;
                try
                {
                    ic = new SD.Icon(SD.SystemIcons.Application, 16, 16);
                    avec = IconeAvec(ic, 2);
                    if (avec != null && avec.Width == ic.Width && avec.Handle != IntPtr.Zero)
                    {
                        int s = ic.Width, t = (int)Math.Round(s * 0.65);
                        var a = DepuisIcone(ic); var b = DepuisIcone(avec);
                        var pa = new byte[s * s * 4]; var pb = new byte[s * s * 4];
                        a.CopyPixels(pa, s * 4, 0); b.CopyPixels(pb, s * 4, 0);
                        // Transparence à 8 près ; couleur seulement sur les pixels presque opaques (sur les bords à demi
                        // transparents, l'arrondi de l'alpha prémultiplié change la couleur sans que ça se voie).
                        differents = 0;
                        for (int y = 0; y < s - t; y++)
                            for (int x = 0; x < s; x++)
                            {
                                int i = (y * s + x) * 4;
                                bool opaque = pa[i + 3] >= 200 && pb[i + 3] >= 200;
                                bool pareil = Math.Abs(pa[i + 3] - pb[i + 3]) <= 8;
                                for (int c = 0; c < 3 && pareil && opaque; c++) pareil = Math.Abs(pa[i + c] - pb[i + c]) <= 8;
                                if (!pareil) differents++;
                            }
                        horloge = differents == 0;
                    }
                }
                finally { if (avec != null) avec.Dispose(); if (ic != null) ic.Dispose(); }
                bool pose = false, retire = false;
                var f = FenetrePrincipale.Instance;
                if (f != null && f.Fenetre != null)
                {
                    BoutonBarre(1);
                    pose = f.Fenetre.TaskbarItemInfo != null && f.Fenetre.TaskbarItemInfo.Overlay != null;
                    BoutonBarre(0);
                    retire = f.Fenetre.TaskbarItemInfo == null || f.Fenetre.TaskbarItemInfo.Overlay == null;
                    nombre = -1;
                    Rafraichir();
                }
                verifier(bleus > 300 && fonces > 40 && horloge && pose && retire,
                    "Pastille : chiffre dessiné (" + bleus + " px bleus, " + fonces + " px foncés), icône près de l'horloge avec le chiffre (" + differents + " px changés hors du coin), posée puis retirée sur le bouton de la barre des tâches");
            }
            catch (Exception e) { verifier(false, "Pastille de la barre des tâches : " + e.Message); }
        }
    }
}
