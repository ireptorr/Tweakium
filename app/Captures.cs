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

        class Etape { public string Theme, Page, Fichier; public bool Bas, Details, Fait; public int Attente = 1600; }

        public static void Lancer(FenetrePrincipale f)
        {
            if (string.IsNullOrEmpty(Dossier)) return;
            try { Directory.CreateDirectory(Dossier); }
            catch (Exception e) { Programme.Trace("Captures : dossier impossible à créer : " + e.Message); return; }
            var plan = new List<Etape>();
            foreach (var th in new[] { new[] { "Noir", "noir" }, new[] { "Blanc", "blanc" }, new[] { "Bleu nuit", "bleu-nuit" } })
            {
                plan.Add(new Etape { Theme = th[0], Page = "Accueil", Fichier = "accueil-" + th[1] });
                plan.Add(new Etape { Theme = th[0], Page = "Jeu et performances", Fichier = "jeu-" + th[1] });
                plan.Add(new Etape { Theme = th[0], Page = "Jeu et performances", Fichier = "jeu-details-" + th[1], Details = true });
                plan.Add(new Etape { Theme = th[0], Page = "Désinstaller", Fichier = "desinstaller-" + th[1], Attente = 2600 });
                plan.Add(new Etape { Theme = th[0], Page = "Logiciels", Fichier = "logiciels-" + th[1], Attente = 3000 });
                plan.Add(new Etape { Theme = th[0], Page = "Menu clic droit", Fichier = "menu-" + th[1], Attente = 2200 });
                plan.Add(new Etape { Theme = th[0], Page = "Réinstallation", Fichier = "reinstallation-" + th[1] });
                plan.Add(new Etape { Theme = th[0], Page = "Services", Fichier = "services-" + th[1] });
                plan.Add(new Etape { Theme = th[0], Page = "Confidentialité et réseau", Fichier = "confidentialite-" + th[1] });
            }
            string themeAvant = Apparence.Choisi;
            string pageAvant = f.Courante != null ? f.Courante.Cle : "Accueil";
            var w = f.Fenetre;
            var etatAvant = w.WindowState;
            double gauche = w.Left, haut = w.Top, largeur = w.Width, hauteur = w.Height;
            w.WindowState = WindowState.Normal;
            w.Left = 20; w.Top = 10; w.Width = 1720; w.Height = 1000;
            Programme.Trace("Captures : " + plan.Count + " image(s) vers " + Dossier);

            int i = -1;
            var minuteur = new DispatcherTimer(DispatcherPriority.ApplicationIdle);
            Action suivante = null;
            suivante = delegate
            {
                i++;
                if (i >= plan.Count)
                {
                    minuteur.Stop();
                    f.ChoisirTheme(themeAvant);
                    f.Montrer(pageAvant);
                    w.Left = gauche; w.Top = haut; w.Width = largeur; w.Height = hauteur;
                    w.WindowState = etatAvant;
                    try { File.WriteAllText(Path.Combine(Dossier, "fini.txt"), DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss")); } catch { }
                    Programme.Trace("Captures : terminé");
                    U.Plus_tard(delegate { w.Close(); });
                    return;
                }
                var e = plan[i];
                Toast.Cacher();
                f.ChoisirTheme(e.Theme);
                f.Montrer(e.Page);
                var p = f.PageDe(e.Page);
                if (p != null && p.Defile != null)
                {
                    if (e.Bas) p.Defile.ScrollToEnd(); else p.Defile.ScrollToHome();
                }
                minuteur.Interval = TimeSpan.FromMilliseconds(e.Attente);
                minuteur.Tag = e;
                minuteur.Start();
            };
            minuteur.Tick += delegate
            {
                minuteur.Stop();
                var e = (Etape)minuteur.Tag;
                if (e.Details && !e.Fait)
                {
                    // Une ligne avec « Détails » ouvert, et le message du bas tel qu'il s'affiche après un clic sur un interrupteur.
                    e.Fait = true;
                    try
                    {
                        var pr = f.PageDe(e.Page) as PageReglages;
                        var r = pr != null ? pr.PremierReglage() : null;
                        if (r != null)
                        {
                            r.OuvrirDetails();
                            Toast.Montrer(r.T.Nom + (Direct.Allume(r.T) ? " : activé sur ton PC." : " : annulé, ton PC est comme avant."), delegate { }, r.Couleur, true);
                        }
                    }
                    catch (Exception x) { Programme.Trace("Capture détails : " + x.Message); }
                    minuteur.Interval = TimeSpan.FromMilliseconds(900);
                    minuteur.Start();
                    return;
                }
                try { Enregistrer(w, Path.Combine(Dossier, e.Fichier + ".png")); }
                catch (Exception x) { Programme.Trace("Capture " + e.Fichier + " : " + x.Message); }
                suivante();
            };
            U.Plus_tard(delegate { suivante(); });
        }

        // Image de la fenêtre (sans la barre de titre), deux fois plus fine que l'écran.
        static void Enregistrer(Window w, string fichier)
        {
            var racine = w.Content as FrameworkElement;
            if (racine == null) return;
            double l = racine.ActualWidth, h = racine.ActualHeight;
            if (l <= 0 || h <= 0) return;
            var rtb = new RenderTargetBitmap((int)Math.Ceiling(l * 2), (int)Math.Ceiling(h * 2), 192, 192, PixelFormats.Pbgra32);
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
            }
            rtb.Render(dv);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            using (var s = File.Create(fichier)) enc.Save(s);
        }
    }
}
