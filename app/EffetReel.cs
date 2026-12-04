// Tweakium : « Effet réel » de chaque réglage, en une ligne, dans « Détails ».
// Pour ne jamais promettre des images par seconde là où il n'y en a pas : beaucoup de réglages apportent
// du confort ou un Windows plus propre, pas de FPS. Ce qui peut jouer sur les performances renvoie à la page Mesures.
using System;
using System.Windows;
using System.Windows.Controls;

namespace Tweakium
{
    public static class EffetReel
    {
        public static string De(Reglage t)
        {
            if (t == null) return null;
            switch (t.Impact ?? "")
            {
                case "Gain réel": return "des images par seconde ou de la latence en plus, mesurables. Vérifie-le sur ton PC avec la page Mesures (avant et après).";
                case "Petit gain": return "un petit gain, surtout moins de saccades ou de latence ; rarement visible en images par seconde.";
                case "Correctif": return "corrige un problème précis ; sinon, rien à gagner.";
                case "Confort": return "du confort au quotidien, rien sur les images par seconde.";
                case "Propreté (0 FPS)": return "un Windows plus propre et plus discret, rien sur les images par seconde.";
            }
            if (t.EstService) return "un service de moins : un peu de mémoire libérée, rien de visible sur les images par seconde.";
            if (!string.IsNullOrEmpty(t.Appx)) return "une appli en moins : de la place sur le disque et moins de choses au démarrage, rien sur les images par seconde.";
            switch (t.Theme ?? "")
            {
                case "Confidentialité": return "moins de données envoyées et moins de pubs, rien sur les images par seconde.";
                case "Interface":
                case "Explorateur Windows": return "du confort au quotidien, rien sur les images par seconde.";
                case "Applis Windows": return "une appli ou une fonction en moins, rien sur les images par seconde.";
                case "Mises à jour": return "tu décides quand Windows se met à jour, rien sur les images par seconde.";
                case "Réseau": return "dépend de ta connexion et de ta box ; rarement mesurable.";
                case "Jeu et performances":
                case "Graphismes":
                case "Alimentation et démarrage": return "pas mesuré : il varie d'un PC à l'autre. Mesure-le toi-même avec la page Mesures (avant et après).";
            }
            return null;
        }

        // Bandeau ajouté sous les trois cases de « Détails » : une icône et une ligne, sur un fond teinté de la couleur de la page.
        public static void Ajouter(StackPanel sp, Reglage t) { Ajouter(sp, t, null); }
        public static void Ajouter(StackPanel sp, Reglage t, string couleur)
        {
            string e = De(t);
            if (e == null) return;
            string c = string.IsNullOrEmpty(couleur) ? Coul.Accent : couleur;
            var b = new Border();
            b.Background = Coul.PA(c, 0x14);
            b.BorderBrush = Coul.PA(c, 0x33);
            b.BorderThickness = new Thickness(1);
            b.CornerRadius = new CornerRadius(8);
            b.Padding = new Thickness(10, 8, 12, 8);
            b.Margin = new Thickness(0, 10, 0, 0);
            var g = U.Grille("Auto", "*");
            var ic = U.Icone("EC4A", c, 24, 6, 12);
            ic.Margin = new Thickness(0, 0, 10, 0);
            ic.VerticalAlignment = VerticalAlignment.Center;
            var tb = U.Texte("", Coul.Neutre, 13, new Thickness(0));
            tb.TextWrapping = TextWrapping.Wrap;
            tb.VerticalAlignment = VerticalAlignment.Center;
            tb.Inlines.Add(new System.Windows.Documents.Run(L.T("Effet réel : ")) { FontWeight = FontWeights.SemiBold, Foreground = Coul.P(Coul.Texte) });
            tb.Inlines.Add(new System.Windows.Documents.Run(L.T(e)));
            U.Cellule(g, ic, 0); U.Cellule(g, tb, 1);
            b.Child = g;
            sp.Children.Add(b);
        }
    }
}
