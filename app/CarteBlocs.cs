// Tweakium : la « carte » d'un disque (page Espace disque). Chaque fichier est un bloc, plus il est grand plus il prend de
// place ; les blocs d'un même dossier sont ensemble, dans un cadre à son nom. La couleur est le type de fichier.
// Tout est dessiné d'un coup (pas un contrôle par bloc) : des milliers de blocs restent fluides.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Tweakium
{
    public class CarteBlocs : FrameworkElement
    {
        public struct Bloc
        {
            public int I;               // élément de l'arbre
            public Rect R;
            public bool Cadre;          // dossier dont on voit le contenu (sinon : un bloc plein)
            public bool Titre;          // assez grand pour écrire son nom en haut
            public bool Reste;          // les petits éléments d'un dossier, trop petits pour un bloc chacun
            public int Debut;           // Reste : à partir duquel (dossier rangé du plus gros au plus petit)
            public byte Type, Niveau;
        }

        const double HautTitre = 22, AireMin = 20;
        const int MaxBlocs = 9000, MaxTextes = 400;

        ArbreDisque arbre;
        int dossier = -1, choisi = -1, survole = -1, type = -1, extension = -1;
        List<Bloc> blocs = new List<Bloc>();
        readonly DrawingVisual fond = new DrawingVisual(), marque = new DrawingVisual();
        readonly DispatcherTimer attente;
        readonly ToolTip bulle;
        int textes;
        public long DureeDessin;        // millisecondes du dernier dessin (auto-test)

        public Action<int> SurChoix, SurOuvrir;
        public Action<int> SurMenu;
        public Func<int, UIElement> Bulle;

        public CarteBlocs()
        {
            AddVisualChild(fond);
            AddVisualChild(marque);
            ClipToBounds = true;
            Cursor = Cursors.Hand;
            attente = new DispatcherTimer(DispatcherPriority.Background);
            attente.Interval = TimeSpan.FromMilliseconds(60);
            attente.Tick += delegate { attente.Stop(); U.Proteger(Dessiner); };
            bulle = new ToolTip();
            bulle.PlacementTarget = this;
            bulle.Placement = PlacementMode.Relative;
            MouseMove += delegate (object s, MouseEventArgs e) { Survoler(e.GetPosition(this)); };
            MouseLeave += delegate { Survoler(new Point(-1, -1)); };
            MouseLeftButtonDown += delegate (object s, MouseButtonEventArgs e)
            {
                int b = Sous(e.GetPosition(this));
                if (b < 0) return;
                e.Handled = true;
                int i = blocs[b].I;
                if (e.ClickCount == 2) { FermerBulle(); if (SurOuvrir != null) U.Proteger(delegate { SurOuvrir(i); }); }
                else if (SurChoix != null) U.Proteger(delegate { SurChoix(i); });
            };
            MouseRightButtonUp += delegate (object s, MouseButtonEventArgs e)
            {
                int b = Sous(e.GetPosition(this));
                if (b < 0) return;
                e.Handled = true;
                FermerBulle();
                int i = blocs[b].I;
                if (SurChoix != null) U.Proteger(delegate { SurChoix(i); });
                if (SurMenu != null) U.Proteger(delegate { SurMenu(i); });
            };
            IsVisibleChanged += delegate { if (!IsVisible) FermerBulle(); };
        }

        protected override int VisualChildrenCount { get { return 2; } }
        protected override Visual GetVisualChild(int i) { return i == 0 ? fond : marque; }
        protected override Size MeasureOverride(Size s) { return new Size(double.IsInfinity(s.Width) ? 400 : s.Width, double.IsInfinity(s.Height) ? 300 : s.Height); }
        protected override HitTestResult HitTestCore(PointHitTestParameters p) { return new PointHitTestResult(this, p.HitPoint); }
        protected override void OnRenderSizeChanged(SizeChangedInfo i)
        {
            base.OnRenderSizeChanged(i);
            if (arbre == null) return;
            // Pendant qu'on étire la fenêtre, un seul dessin quand ça s'arrête.
            if (blocs.Count == 0) Dessiner(); else { attente.Stop(); attente.Start(); }
        }

        public void Montrer(ArbreDisque a, int d)
        {
            arbre = a;
            dossier = d;
            survole = -1;
            FermerBulle();
            Dessiner();
        }
        // Ce qui reste allumé : un type de fichier, ou une seule extension (-1 : tout). Le reste est éteint.
        public void Allumer(int t, int ext)
        {
            if (type == t && extension == ext) return;
            type = t; extension = ext;
            Dessiner();
        }
        public int Choisi { get { return choisi; } set { choisi = value; Marquer(); } }
        public List<Bloc> Blocs { get { return blocs; } }

        // ===================== Rangement des blocs =====================
        // « Squarified treemap » (Bruls, Huizing, van Wijk) : les blocs, du plus gros au plus petit, rangée par rangée, en les
        // gardant le plus carrés possible (plus faciles à comparer que de longues bandes).
        public static List<Bloc> Ranger(ArbreDisque a, int d, double largeur, double hauteur)
        {
            var l = new List<Bloc>();
            if (a != null && a.Vivant(d) && largeur > 8 && hauteur > 8) Remplir(a, d, new Rect(0, 0, largeur, hauteur), 0, l);
            return l;
        }

        static void Remplir(ArbreDisque a, int d, Rect zone, int niveau, List<Bloc> l)
        {
            if (niveau > 60 || l.Count >= MaxBlocs) return;
            var enfants = a.Enfants(d);
            double total = 0;
            foreach (int e in enfants) total += a.Octets(e);
            if (total <= 0) return;
            double parOctet = zone.Width * zone.Height / total;
            double x = zone.X, y = zone.Y, w = zone.Width, h = zone.Height;
            int k = 0;
            while (k < enfants.Count && w >= 2 && h >= 2)
            {
                double premiere = a.Octets(enfants[k]) * parOctet;
                if (premiere < AireMin || l.Count >= MaxBlocs)
                {
                    // Trop petits pour se voir un par un : un seul bloc pâle, de la couleur du type qui y prend le plus de place, et qui
                    // montre leur dossier.
                    if (premiere > 0 && w >= 3 && h >= 3) l.Add(new Bloc { I = d, R = Aligner(new Rect(x, y, w, h), niveau), Reste = true, Debut = k, Type = (byte)TypeDuReste(a, enfants, k), Niveau = (byte)niveau });
                    break;
                }
                double cote = Math.Min(w, h), somme = 0, pire = double.MaxValue;
                int j = k;
                while (j < enfants.Count)
                {
                    double s = a.Octets(enfants[j]) * parOctet;
                    if (s < AireMin && j > k) break;
                    double ns = somme + s, p = Math.Max(cote * cote * premiere / (ns * ns), ns * ns / (cote * cote * s));
                    if (j > k && p > pire) break;
                    somme = ns; pire = p; j++;
                }
                double epais = somme / cote, pos = 0;
                for (; k < j; k++)
                {
                    double long_ = a.Octets(enfants[k]) * parOctet / epais;
                    Poser(a, enfants[k], w >= h ? new Rect(x, y + pos, epais, long_) : new Rect(x + pos, y, long_, epais), niveau, l);
                    pos += long_;
                }
                if (w >= h) { x += epais; w = Math.Max(0, w - epais); } else { y += epais; h = Math.Max(0, h - epais); }
            }
        }

        // Les 200 plus gros suffisent : ils sont rangés du plus gros au plus petit.
        static int TypeDuReste(ArbreDisque a, List<int> enfants, int debut)
        {
            var place = new long[TypesFichiers.Nombre];
            for (int k = debut; k < enfants.Count && k < debut + 200; k++) place[a.TypeDominant(enfants[k])] += a.Octets(enfants[k]);
            int t = 0;
            for (int k = 1; k < place.Length; k++) if (place[k] > place[t]) t = k;
            return t;
        }

        // Un bloc de l'extension voulue. Les petits éléments d'un dossier : si elle y prend au moins un tiers de la place.
        bool EstVoulu(Bloc b)
        {
            if (extension < 0) return type < 0 || b.Type == type;
            if (!b.Reste) { int f = arbre.FichierDominant(b.I); return f >= 0 && arbre.Extension(f) == extension; }
            if (b.Type != arbre.Extensions[extension].Type) return false;
            var enfants = arbre.Enfants(b.I);
            long tout = 0, voulu = 0;
            for (int k = b.Debut; k < enfants.Count && k < b.Debut + 200; k++)
            {
                int f = arbre.FichierDominant(enfants[k]);
                long o = arbre.Octets(enfants[k]);
                tout += o;
                if (f >= 0 && arbre.Extension(f) == extension) voulu += o;
            }
            return voulu > 0 && voulu >= tout / 3;
        }

        // Bords posés sur des pixels entiers, avec un espace entre deux blocs (plus large entre deux grands dossiers).
        static Rect Aligner(Rect r, int niveau)
        {
            double espace = niveau == 0 ? 3 : niveau == 1 ? 2 : 1;
            double x0 = Math.Round(r.Left), y0 = Math.Round(r.Top), x1 = Math.Round(r.Right) - espace, y1 = Math.Round(r.Bottom) - espace;
            return new Rect(x0, y0, Math.Max(1, x1 - x0), Math.Max(1, y1 - y0));
        }

        static void Poser(ArbreDisque a, int i, Rect brut, int niveau, List<Bloc> l)
        {
            var r = Aligner(brut, niveau);
            var b = new Bloc { I = i, R = r, Niveau = (byte)Math.Min(255, niveau) };
            if (a.EstDossier(i) && r.Width >= 12 && r.Height >= 12)
            {
                b.Cadre = true;
                b.Titre = r.Width >= 64 && r.Height >= 54;
                l.Add(b);
                Rect dedans = b.Titre ? new Rect(r.X + 4, r.Y + HautTitre, r.Width - 7, r.Height - HautTitre - 3) : new Rect(r.X + 1, r.Y + 1, r.Width - 1, r.Height - 1);
                int avant = l.Count;
                Remplir(a, i, dedans, niveau + 1, l);
                if (l.Count > avant) return;
                l.RemoveAt(l.Count - 1);      // rien à montrer dedans : un bloc plein
                b.Cadre = b.Titre = false;
            }
            b.Type = (byte)a.TypeDominant(i);
            l.Add(b);
        }

        // ===================== Dessin =====================
        static readonly Typeface normal = new Typeface(new FontFamily("Segoe UI Variable Text, Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        static readonly Typeface gras = new Typeface(new FontFamily("Segoe UI Variable Text, Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);

        void Dessiner()
        {
            var t = Stopwatch.StartNew();
            blocs = Ranger(arbre, dossier, ActualWidth, ActualHeight);
            textes = 0;
            using (var dc = fond.RenderOpen())
            {
                foreach (var b in blocs)
                {
                    if (b.Cadre)
                    {
                        double c = b.Titre ? 6 : 2;
                        dc.DrawRoundedRectangle(Coul.P(b.Niveau % 2 == 0 ? Coul.Survol : Coul.BordMoyen), null, b.R, c, c);
                        if (b.Titre && textes < MaxTextes) TitreDossier(dc, b);
                        continue;
                    }
                    double rc = b.R.Width > 10 && b.R.Height > 10 ? 2 : 0;
                    bool eteint = !EstVoulu(b);
                    Brush f = eteint ? Coul.PA("=" + TypesFichiers.Couleurs[b.Type], b.Reste ? (byte)0x1F : (byte)0x2E)
                                     : b.Reste ? Coul.PA("=" + TypesFichiers.Couleurs[b.Type], 0x80) : (Brush)Coul.Fixe(TypesFichiers.Couleurs[b.Type]);
                    dc.DrawRoundedRectangle(f, null, b.R, rc, rc);
                    if (!b.Reste && b.R.Width >= 54 && b.R.Height >= 20 && textes < MaxTextes) TitreFichier(dc, b, eteint);
                }
            }
            Marquer();
            DureeDessin = t.ElapsedMilliseconds;
        }

        FormattedText Mots(string s, Typeface tf, Brush b, double largeur)
        {
            textes++;
            var ft = new FormattedText(s, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, tf, Police.Petit, b, null, TextFormattingMode.Display);
            ft.MaxLineCount = 1;
            ft.MaxTextWidth = Math.Max(1, largeur);
            ft.Trimming = TextTrimming.CharacterEllipsis;
            return ft;
        }
        void TitreDossier(DrawingContext dc, Bloc b)
        {
            double place = b.R.Width - 14;
            string taille = U.Taille(arbre.Octets(b.I));
            var ft = Mots(taille, normal, Coul.P(Coul.Sous), 200);
            double lt = ft.WidthIncludingTrailingWhitespace;
            bool avec = place > lt + 60;
            dc.DrawText(Mots(arbre.Nom(b.I), gras, Coul.P(Coul.Texte), avec ? place - lt - 10 : place), new Point(b.R.X + 7, b.R.Y + 3));
            if (avec) dc.DrawText(ft, new Point(b.R.Right - 7 - lt, b.R.Y + 3));
        }
        void TitreFichier(DrawingContext dc, Bloc b, bool eteint)
        {
            Brush encre = eteint ? (Brush)Coul.P(Coul.Discret) : Coul.Fixe(Coul.Encre);
            dc.DrawText(Mots(arbre.Nom(b.I), gras, encre, b.R.Width - 10), new Point(b.R.X + 5, b.R.Y + 2));
            if (b.R.Height >= 38) dc.DrawText(Mots(U.Taille(arbre.Octets(b.I)), normal, encre, b.R.Width - 10), new Point(b.R.X + 5, b.R.Y + 18));
        }

        // Le bloc choisi (contour épais) et celui sous la souris (contour fin), sur un calque à part : la carte n'est pas redessinée.
        void Marquer()
        {
            using (var dc = marque.RenderOpen())
            {
                int s = survole >= 0 && survole < blocs.Count ? survole : -1;
                if (s >= 0)
                {
                    var r = blocs[s].R;
                    dc.DrawRoundedRectangle(Coul.PA(Coul.Texte, 0x24), new Pen(Coul.P(Coul.Texte), 1), new Rect(r.X + 0.5, r.Y + 0.5, Math.Max(0, r.Width - 1), Math.Max(0, r.Height - 1)), 2, 2);
                }
                int c = BlocDe(choisi);
                if (c >= 0)
                {
                    // Trait clair doublé d'un trait foncé : visible sur toutes les couleurs, dans tous les thèmes.
                    var r = blocs[c].R;
                    dc.DrawRoundedRectangle(null, new Pen(Coul.P(Coul.Fond), 4), new Rect(r.X + 2, r.Y + 2, Math.Max(0, r.Width - 4), Math.Max(0, r.Height - 4)), 2, 2);
                    dc.DrawRoundedRectangle(null, new Pen(Coul.P(Coul.Texte), 2), new Rect(r.X + 1, r.Y + 1, Math.Max(0, r.Width - 2), Math.Max(0, r.Height - 2)), 2, 2);
                }
            }
        }
        // Le bloc d'un élément, ou du plus proche dossier au-dessus qui se voit. Le dossier montré en entier n'est pas marqué.
        int BlocDe(int i)
        {
            if (arbre == null || !arbre.Vivant(i)) return -1;
            var par = new Dictionary<int, int>();
            for (int b = 0; b < blocs.Count; b++) if (!blocs[b].Reste) par[blocs[b].I] = b;
            for (int k = i; k >= 0 && k != dossier; k = arbre.Parent(k)) { int b; if (par.TryGetValue(k, out b)) return arbre.Dans(i, dossier) ? b : -1; }
            return -1;
        }

        // ===================== Souris =====================
        // Le bloc le plus petit sous ce point (le contenu d'un dossier vient après lui dans la liste).
        int Sous(Point p)
        {
            for (int b = blocs.Count - 1; b >= 0; b--) if (blocs[b].R.Contains(p)) return b;
            return -1;
        }
        void Survoler(Point p)
        {
            int b = Sous(p);
            if (b != survole)
            {
                survole = b;
                Marquer();
                bulle.Content = b >= 0 && Bulle != null ? Bulle(blocs[b].I) : null;
            }
            if (b < 0 || bulle.Content == null) { FermerBulle(); return; }
            bulle.HorizontalOffset = p.X + 16;
            bulle.VerticalOffset = p.Y + 18;
            if (!bulle.IsOpen) bulle.IsOpen = true;
        }
        void FermerBulle() { if (bulle.IsOpen) bulle.IsOpen = false; }
    }
}
