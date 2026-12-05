// Tweakium : aperçus « sans / avec » (mini-maquettes dessinées d'après catalogue\Apercus.ps1, pas des captures).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace Tweakium
{
    public static class Apercus
    {
        // Valeur « vraie » au sens de PowerShell.
        static bool V(object d, string k)
        {
            object v = J.V(d, k);
            if (v == null) return false;
            if (v is bool) return (bool)v;
            if (v is string) return ((string)v).Length > 0;
            var l = v as IList;
            if (l != null) return l.Count > 0;
            try { return Convert.ToDouble(v, CultureInfo.InvariantCulture) != 0; } catch { return true; }
        }
        static string S(object d, string k) { return J.S(d, k); }
        static double N(object d, string k, double defaut) { return J.V(d, k) == null ? defaut : J.N(d, k); }
        static List<string> L(object d, string k) { return J.L(d, k); }

        static Rectangle Rect(Canvas cv, double x, double y, double w, double h, string fond, double rayon, string trait, double opacite)
        {
            var r = new Rectangle();
            r.Width = Math.Max(0, w); r.Height = Math.Max(0, h); r.RadiusX = rayon; r.RadiusY = rayon;
            if (!string.IsNullOrEmpty(fond)) r.Fill = Coul.Fixe(fond);
            if (!string.IsNullOrEmpty(trait)) { r.Stroke = Coul.Fixe(trait); r.StrokeThickness = 1; }
            r.Opacity = opacite;
            Canvas.SetLeft(r, x); Canvas.SetTop(r, y);
            cv.Children.Add(r);
            return r;
        }
        static Rectangle Rect(Canvas cv, double x, double y, double w, double h, string fond) { return Rect(cv, x, y, w, h, fond, 0, null, 1); }
        static Rectangle Rect(Canvas cv, double x, double y, double w, double h, string fond, double rayon) { return Rect(cv, x, y, w, h, fond, rayon, null, 1); }

        static TextBlock Txt(Canvas cv, double x, double y, string texte, double taille, string couleur, bool gras, double largeur)
        {
            var t = new TextBlock();
            t.Text = Tweakium.L.T(texte ?? ""); t.FontSize = taille; t.Foreground = Coul.Fixe(couleur);
            if (gras) t.FontWeight = FontWeights.SemiBold;
            if (largeur > 0) { t.Width = largeur; t.TextTrimming = TextTrimming.CharacterEllipsis; }
            Canvas.SetLeft(t, x); Canvas.SetTop(t, y);
            cv.Children.Add(t);
            return t;
        }
        static TextBlock Txt(Canvas cv, double x, double y, string texte, double taille, string couleur) { return Txt(cv, x, y, texte, taille, couleur, false, 0); }

        static TextBlock Gly(Canvas cv, double x, double y, string code, double taille, string couleur)
        {
            var g = U.Glyphe(code, taille, "=" + couleur);
            Canvas.SetLeft(g, x); Canvas.SetTop(g, y);
            cv.Children.Add(g);
            return g;
        }

        static void Photo(Canvas cv, bool flou)
        {
            var groupe = new Canvas();
            groupe.Width = 280; groupe.Height = 110;
            var grad = new LinearGradientBrush();
            grad.StartPoint = new Point(0, 0); grad.EndPoint = new Point(0, 1);
            grad.GradientStops.Add(new GradientStop(Coul.C("#3B6FB6"), 0));
            grad.GradientStops.Add(new GradientStop(Coul.C("#F2B36B"), 1));
            var ciel = new Rectangle();
            ciel.Width = 280; ciel.Height = 110; ciel.Fill = grad;
            groupe.Children.Add(ciel);
            foreach (var m in new[] { new[] { "#2E3B55", "0,110 70,40 130,110" }, new[] { "#24304A", "90,110 170,30 250,110" }, new[] { "#1B2438", "180,110 240,55 300,110" } })
            {
                var p = new Polygon();
                p.Fill = Coul.Fixe(m[0]);
                p.Points = PointCollection.Parse(m[1]);
                groupe.Children.Add(p);
            }
            if (flou) { var e = new BlurEffect(); e.Radius = 12; groupe.Effect = e; }
            cv.Children.Add(groupe);
        }

        static void Fichiers(Canvas cv, object p, object a, bool apres)
        {
            Rect(cv, 0, 0, 280, 110, "#1B1F27");
            double pas = apres && V(a, "EspaceApres") ? J.N(a, "EspaceApres") : 72;
            double x = 14;
            var liste = p as IList;
            if (liste == null) return;
            foreach (object f in liste)
            {
                double op = V(f, "Pale") ? 0.45 : 1;
                Rect(cv, x + 12, 14, 36, 40, "#2A3140", 6, "#3A4252", op);
                var g = Gly(cv, x + 20, 24, S(f, "Glyphe"), 20, "#A99DFF"); g.Opacity = op;
                if (V(f, "Fleche")) { Rect(cv, x + 10, 42, 15, 15, "#FFFFFF", 2, "#8A93A6", 1); Gly(cv, x + 12, 43, "E8AD", 10, "#1F6FD1"); }
                if (V(f, "Zip")) { Gly(cv, x + 38, 10, "E96D", 11, "#4A9BFF"); Gly(cv, x + 38, 6, "E96D", 11, "#4A9BFF"); }
                string coul = V(f, "Rouge") ? "#FF6B6B" : "#E9EBF1";
                var t = Txt(cv, x - 4, 62, S(f, "Nom"), 9, coul, false, pas + 4);
                t.TextAlignment = TextAlignment.Center; t.Opacity = op;
                if (V(f, "Rouge")) t.FontWeight = FontWeights.SemiBold;
                x += pas;
            }
        }

        static void Volet(Canvas cv, object p)
        {
            Rect(cv, 0, 0, 280, 110, "#1B1F27");
            Rect(cv, 0, 0, 120, 110, "#161A21");
            double y = 6;
            var nouveau = L(p, "Nouveau");
            string sel = S(p, "Selection");
            foreach (object e in J.A(p, "Liste"))
            {
                var paire = e as IList;
                if (paire == null || paire.Count < 2) continue;
                string gl = Convert.ToString(paire[0]), nom = Convert.ToString(paire[1]);
                bool nv = nouveau.Contains(nom);
                if (sel == nom) Rect(cv, 4, y - 1, 112, 15, "#2D2A55", 4);
                string c = nv ? "#B9AFFF" : "#C9CED8";
                Gly(cv, 8, y + 1, gl, 9, c);
                var t = Txt(cv, 22, y, nom.Trim(), 9, c, false, 94);
                if (nom.StartsWith(" ")) Canvas.SetLeft(t, 30);
                if (nv) t.FontWeight = FontWeights.SemiBold;
                y += 15;
                if (y > 100) break;
            }
            if (V(p, "Contenu")) Txt(cv, 130, 12, S(p, "Contenu"), 9, "#A4ACBB", false, 145);
            else for (int i = 0; i < 4; i++) Rect(cv, 132, 10 + i * 18, 90 + (i % 2) * 30, 8, "#2A3140", 3);
        }

        static void Menu(Canvas cv, object p)
        {
            Rect(cv, 0, 0, 280, 110, "#20242C");
            var liste = L(p, "Liste");
            var nouveau = L(p, "Nouveau");
            double h = Math.Min(104, 6 + liste.Count * 11);
            Rect(cv, 50, 3, 180, h, "#2B2F38", 6, "#3A4050", 1);
            double y = 6;
            foreach (string e in liste)
            {
                bool nv = nouveau.Contains(e);
                if (nv) Rect(cv, 54, y, 172, 11, "#3B3570", 3);
                string c = nv ? "#D9D3FF" : (e.StartsWith("Afficher plus", StringComparison.OrdinalIgnoreCase) ? "#9AA3B5" : "#E9EBF1");
                var t = Txt(cv, 62, y - 1, e, 8.5, c, false, 160);
                if (nv) t.FontWeight = FontWeights.SemiBold;
                y += 11;
                if (y > 100) break;
            }
        }

        static void Barre(Canvas cv, object p, object a)
        {
            if (V(a, "Fond")) Photo(cv, false);
            else { Rect(cv, 0, 0, 280, 110, "#2A3B5C"); Rect(cv, 30, 18, 120, 54, "#1B1F27", 4); }
            Rect(cv, 0, 86, 280, 24, "#1C1F26", 0, null, N(p, "Opacite", 1));
            var icones = new List<string[]>();
            icones.Add(new[] { "E782", "#4CC2FF" });
            if (V(p, "Recherche")) icones.Add(new[] { "RECH", "" });
            if (V(p, "VueTaches")) icones.Add(new[] { "E7C4", "#C9CED8" });
            if (V(p, "Chat")) icones.Add(new[] { "E8BD", "#8C8CFF" });
            icones.Add(new[] { "E8B7", "#FFCC4D" }); icones.Add(new[] { "E774", "#3DDC97" }); icones.Add(new[] { "E7FC", "#C9CED8" });
            double largeurs = icones.Sum(ic => ic[0] == "RECH" ? 58 : 18);
            bool gauche = S(p, "Align") == "G";
            double x = gauche ? 8 : Math.Round((280 - largeurs) / 2);
            bool widgets = V(p, "Widgets");
            if (widgets && !gauche) { Gly(cv, 6, 92, "E706", 10, "#FFB547"); Txt(cv, 19, 92, "12°C", 8, "#C9CED8"); }
            foreach (var ic in icones)
            {
                if (ic[0] == "RECH")
                {
                    Rect(cv, x, 91, 54, 14, "#2B2F38", 7); Gly(cv, x + 5, 93, "E721", 8, "#9AA3B5"); Txt(cv, x + 16, 92, "Rechercher", 7.5, "#9AA3B5");
                    x += 58;
                }
                else { Gly(cv, x, 92, ic[0], 11, ic[1]); x += 18; }
            }
            if (widgets && gauche) Gly(cv, x + 2, 92, "E706", 10, "#FFB547");
            double xd = 268;
            var th = Txt(cv, 0, 88, V(p, "Secondes") ? "14:32:07" : "14:32", 8, "#E9EBF1");
            th.Width = 42; th.TextAlignment = TextAlignment.Right; Canvas.SetLeft(th, xd - 42);
            var td = Txt(cv, 0, 98, "02/12/2026", 7, "#C9CED8");
            td.Width = 42; td.TextAlignment = TextAlignment.Right; Canvas.SetLeft(td, xd - 42);
            double xi = xd - 58;
            if (V(p, "Batterie")) { Txt(cv, xi - 14, 93, "76 %", 7.5, "#E9EBF1"); Gly(cv, xi, 93, "E859", 9, "#E9EBF1"); xi -= 30; }
            Gly(cv, xi, 93, "E767", 9, "#E9EBF1"); xi -= 13;
            Gly(cv, xi, 93, "E839", 9, "#E9EBF1"); xi -= 13;
            if (V(p, "Bouclier")) Gly(cv, xi, 93, "EA18", 9, "#3DDC97");
        }

        static void Ecran(Canvas cv, object p)
        {
            if (V(p, "Photo")) Photo(cv, V(p, "Flou"));
            else Rect(cv, 0, 0, 280, 110, V(p, "Fond") ? S(p, "Fond") : "#0B2A4A");
            if (V(p, "Heure"))
            {
                var t = Txt(cv, 0, 22, "14:32", 30, "#FFFFFF", true, 0); t.Width = 280; t.TextAlignment = TextAlignment.Center;
                var t2 = Txt(cv, 0, 62, "mercredi 2 décembre", 9, "#FFFFFF"); t2.Width = 280; t2.TextAlignment = TextAlignment.Center;
            }
            if (V(p, "Connexion"))
            {
                var rond = new Ellipse();
                rond.Width = 30; rond.Height = 30; rond.Fill = Coul.Fixe("#D5D9E3");
                Canvas.SetLeft(rond, 125); Canvas.SetTop(rond, 14); cv.Children.Add(rond);
                Gly(cv, 133, 21, "E77B", 14, "#6C7487");
                bool anonyme = V(p, "Anonyme");
                if (!anonyme) { var t = Txt(cv, 0, 47, "Ton compte", 9, "#FFFFFF", true, 0); t.Width = 280; t.TextAlignment = TextAlignment.Center; }
                double yChamp = anonyme ? 50 : 62;
                if (anonyme) { Rect(cv, 95, yChamp - 2, 90, 14, "#FFFFFF", 3, null, 0.85); Txt(cv, 99, yChamp - 1, "Nom d'utilisateur", 7.5, "#6C7487"); yChamp += 16; }
                Rect(cv, 95, yChamp, 90, 14, "#FFFFFF", 3, null, 0.85);
                Txt(cv, 99, yChamp + 1, "••••••", 7.5, "#3A4252");
                if (V(p, "Oeil")) Gly(cv, 172, yChamp + 2, "E7B3", 8, "#3A4252");
            }
            if (V(p, "Reseau")) Gly(cv, 236, 94, "E839", 10, "#FFFFFF");
            if (V(p, "Arret")) Gly(cv, 256, 94, "E7E8", 10, "#FFFFFF");
            if (V(p, "Rond")) Gly(cv, 133, 30, "E895", 14, "#FFFFFF");
            if (V(p, "Lignes"))
            {
                bool grand = V(p, "Grand"), rondP = V(p, "Rond"), photo = V(p, "Photo");
                double y = grand ? 10 : 22;
                bool premier = true;
                foreach (string l in L(p, "Lignes"))
                {
                    double taille = grand && premier ? 26 : (premier && !rondP ? 10 : 9);
                    var t = Txt(cv, 16, y, l, taille, "#FFFFFF", false, 250);
                    if (rondP || photo) { t.Width = 280; Canvas.SetLeft(t, 0); t.TextAlignment = TextAlignment.Center; }
                    if (premier && !rondP) t.FontWeight = FontWeights.SemiBold;
                    y += grand && premier ? 36 : 15;
                    premier = false;
                }
            }
        }

        static void Fenetre(Canvas cv, object p)
        {
            Rect(cv, 0, 0, 280, 110, "#2A3B5C");
            bool sombre = V(p, "Sombre");
            string fond = sombre ? "#20242C" : "#F3F3F3";
            string texte = sombre ? "#E9EBF1" : "#1B1B1B";
            string titre = V(p, "Titre") ? S(p, "Titre") : fond;
            double ray = V(p, "Arrondi") ? 6 : 0;
            bool inactive = V(p, "Inactive");
            if (inactive)
            {
                string ci = S(p, "Inactive");
                Rect(cv, 12, 8, 150, 70, fond, 0, "#555B66", 1);
                Rect(cv, 12, 8, 150, 14, ci, 0);
                Txt(cv, 18, 9, "Fenêtre inactive", 8, ci == "#E8E8E8" ? "#6B6B6B" : "#A4ACBB");
            }
            double x = inactive ? 90 : 40, y = inactive ? 34 : 12;
            if (V(p, "Ombre")) { var o = Rect(cv, x + 4, y + 5, 180, 86, "#000000", ray, null, 0.45); var b = new BlurEffect(); b.Radius = 8; o.Effect = b; }
            double bord = V(p, "Bordure") ? J.N(p, "Bordure") : 1;
            Rect(cv, x - bord, y - bord, 180 + 2 * bord, 86 + 2 * bord, "#7A8296", ray);
            Rect(cv, x, y, 180, 86, fond, ray);
            Rect(cv, x, y, 180, 16, titre, ray);
            string ct = V(p, "Titre") ? "#FFFFFF" : texte;
            Txt(cv, x + 7, y + 2, "Explorateur de fichiers", 8.5, ct);
            Txt(cv, x + 140, y + 1, "—  ▢  ✕", 8.5, ct);
            for (int i = 0; i < 4; i++) Rect(cv, x + 8, y + 24 + i * 14, 100 + (i % 2) * 40, 7, sombre ? "#323845" : "#D9D9D9", 3);
            double ld = V(p, "Defilement") ? J.N(p, "Defilement") : 8;
            Rect(cv, x + 180 - ld - 1, y + 17, ld, 68, sombre ? "#2A2F3A" : "#E6E6E6");
            Rect(cv, x + 180 - ld, y + 22, ld - 2, 24, sombre ? "#5A6275" : "#A0A0A0", 2);
        }

        static void Demarrer(Canvas cv, object p)
        {
            Rect(cv, 0, 0, 280, 110, "#2A3B5C");
            Rect(cv, 60, 4, 160, 102, "#22262E", 8, "#363C49", 1);
            Rect(cv, 70, 10, 140, 10, "#2E333D", 5);
            Txt(cv, 72, 23, "Épinglé", 7.5, "#E9EBF1", true, 0);
            var cs = new[] { "#4CC2FF", "#3DDC97", "#FFB547", "#FF6BA8", "#A99DFF", "#6CB4FF" };
            bool reco = V(p, "Recommandes");
            int lignes = reco ? 1 : 3;
            for (int r = 0; r < lignes; r++) for (int i = 0; i < 6; i++) Rect(cv, 74 + i * 22, 36 + r * 20, 12, 12, cs[(i + r) % 6], 3);
            if (reco)
            {
                Txt(cv, 72, 54, "Recommandé", 7.5, "#E9EBF1", true, 0);
                var noms = new[] { "Appli récemment ajoutée", "Essayez Microsoft 365", "rapport.docx" };
                for (int k = 0; k < 3; k++) { Rect(cv, 74, 67 + k * 11, 8, 8, "#5A6275", 2); Txt(cv, 86, 65 + k * 11, noms[k], 7, "#C9CED8"); }
            }
        }

        static void Recherche(Canvas cv, object p)
        {
            Rect(cv, 0, 0, 280, 110, "#22262E");
            Rect(cv, 10, 6, 260, 14, "#2E333D", 7);
            Gly(cv, 16, 8, "E721", 8, "#9AA3B5");
            Txt(cv, 28, 7, "bloc", 8, "#E9EBF1");
            Txt(cv, 12, 26, "Meilleur résultat", 7.5, "#9AA3B5");
            Gly(cv, 14, 39, "E70B", 12, "#6CB4FF"); Txt(cv, 32, 40, "Bloc-notes (application)", 8.5, "#E9EBF1");
            if (V(p, "Web"))
            {
                Txt(cv, 12, 60, "Rechercher sur le web", 7.5, "#9AA3B5");
                var r = new[] { "bloc - Voir les résultats web", "bloc notes en ligne", "bloc de béton prix" };
                for (int k = 0; k < 3; k++) { Gly(cv, 14, 72 + k * 12, "E721", 8, "#9AA3B5"); Txt(cv, 28, 71 + k * 12, r[k], 8, "#C9CED8"); }
            }
            else { Txt(cv, 12, 60, "Documents", 7.5, "#9AA3B5"); Gly(cv, 14, 72, "E8A5", 9, "#C9CED8"); Txt(cv, 28, 71, "bloc-config.txt", 8, "#C9CED8"); }
        }

        static void AltTab(Canvas cv, object p)
        {
            Rect(cv, 0, 0, 280, 110, "#2A3B5C");
            if (V(p, "Classique"))
            {
                Rect(cv, 80, 30, 120, 50, "#1E2229", 4, "#3A4252", 1);
                var gs = new[] { "E8B7", "E774", "E7FC", "E8BD" };
                for (int i = 0; i < 4; i++) { if (i == 1) Rect(cv, 88 + i * 27, 38, 22, 22, "#3B3570", 3); Gly(cv, 92 + i * 27, 42, gs[i], 13, "#E9EBF1"); }
                Txt(cv, 88, 64, "Microsoft Edge", 8, "#E9EBF1");
            }
            else
            {
                Rect(cv, 0, 0, 280, 110, "#000000", 0, null, 0.35);
                var noms = new[] { "Explorateur", "Edge", "Steam" };
                var fonds = new[] { "#F3F3F3", "#20242C", "#1B2838" };
                for (int i = 0; i < 3; i++)
                {
                    double x = 18 + i * 86;
                    if (i == 1) Rect(cv, x - 3, 22, 82, 64, null, 6, "#FFFFFF", 1);
                    Txt(cv, x, 25, noms[i], 7.5, "#FFFFFF");
                    Rect(cv, x, 36, 76, 46, fonds[i], 4);
                }
            }
        }

        static void Bureau(Canvas cv, object p)
        {
            Photo(cv, false);
            if (V(p, "Version"))
            {
                var t = Txt(cv, 0, 70, "Windows 11 IoT Entreprise LTSC", 7.5, "#FFFFFF"); t.Width = 274; t.TextAlignment = TextAlignment.Right;
                var t2 = Txt(cv, 0, 80, "Build 26100.ge_release.240331-1435", 7.5, "#FFFFFF"); t2.Width = 274; t2.TextAlignment = TextAlignment.Right;
            }
            Rect(cv, 0, 94, 280, 16, "#1C1F26", 0, null, 0.9);
        }

        static Border Vue(object a, object p, bool apres)
        {
            var cv = new Canvas();
            cv.Width = 280; cv.Height = 110; cv.ClipToBounds = true;
            switch (S(a, "Type"))
            {
                case "Fichiers": Fichiers(cv, p, a, apres); break;
                case "Volet": Volet(cv, p); break;
                case "Menu": Menu(cv, p); break;
                case "Barre": Barre(cv, p, a); break;
                case "Ecran": Ecran(cv, p); break;
                case "Fenetre": Fenetre(cv, p); break;
                case "Demarrer": Demarrer(cv, p); break;
                case "Recherche": Recherche(cv, p); break;
                case "AltTab": AltTab(cv, p); break;
                case "Bureau": Bureau(cv, p); break;
            }
            var cadre = new Border();
            cadre.CornerRadius = new CornerRadius(8);
            cadre.BorderThickness = new Thickness(1);
            cadre.BorderBrush = Coul.P(apres ? Coul.Accent : Coul.Bord);
            cadre.ClipToBounds = true;
            var vb = new Viewbox();
            vb.Stretch = Stretch.Uniform;
            vb.Child = cv;
            cadre.Child = vb;
            return cadre;
        }

        // Bloc « Sans ce réglage / Avec ce réglage », ou null s'il n'y a pas d'aperçu pour ce réglage.
        public static UIElement Creer(string id, double largeur)
        {
            object a = Cat.Apercu(id);
            if (a == null) return null;
            try
            {
                var sp = new StackPanel();
                if (largeur > 0) sp.Width = largeur;
                // Avant à gauche, après à droite : les deux se voient d'un coup, sans défiler.
                var cote = U.Grille("*", "12", "*");
                foreach (bool apres in new[] { false, true })
                {
                    var colonne = new StackPanel();
                    var lib = U.Texte(apres ? "Avec ce réglage" : "Sans ce réglage", apres ? Coul.Lilas : Coul.Discret, Police.Petit, new Thickness(0, 8, 0, 4));
                    lib.FontWeight = FontWeights.SemiBold;
                    colonne.Children.Add(lib);
                    colonne.Children.Add(Vue(a, J.V(a, apres ? "Apres" : "Avant"), apres));
                    U.Cellule(cote, colonne, apres ? 2 : 0);
                }
                sp.Children.Add(cote);
                if (V(a, "Note")) sp.Children.Add(U.Texte(S(a, "Note"), Coul.Sous, Police.Petit, new Thickness(0, 8, 0, 0)));
                sp.Children.Add(U.Texte("Dessin simplifié pour montrer la différence, pas une capture de ton écran.", Coul.Discret, Police.Petit, new Thickness(0, 6, 0, 0)));
                return sp;
            }
            catch (Exception e) { Programme.Trace("Aperçu " + id + " : " + e.Message); return null; }
        }
    }
}
