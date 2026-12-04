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
                case "Correctif": return "corrige un problème précis ; sans ce problème, rien à gagner.";
                case "Confort": return "du confort au quotidien, rien sur les images par seconde.";
                case "Propreté (0 FPS)": return "un Windows plus propre et plus discret, rien sur les images par seconde.";
            }
            if (t.EstService) return "un service de moins : un peu de mémoire libérée, rien de visible sur les images par seconde.";
            if (!string.IsNullOrEmpty(t.Appx)) return "une appli en moins : de la place sur le disque et moins de choses au démarrage, rien sur les images par seconde.";
            switch (t.Theme ?? "")
            {
                case "Confidentialité": return "moins de données envoyées et moins de pubs, rien sur les images par seconde.";
                case "Interface":
                case "Explorateur": return "du confort au quotidien, rien sur les images par seconde.";
                case "Applis Windows": return "une appli ou une fonction en moins, rien sur les images par seconde.";
                case "Mises à jour": return "tu décides quand Windows se met à jour, rien sur les images par seconde.";
                case "Réseau": return "dépend de ta connexion et de ta box ; rarement mesurable.";
                case "Jeu et performances":
                case "Graphismes":
                case "Alimentation et démarrage": return "pas mesuré : il varie d'un PC à l'autre. Mesure-le toi-même avec la page Mesures (avant et après).";
            }
            return null;
        }

        // Ligne ajoutée sous les trois colonnes de « Détails ».
        public static void Ajouter(StackPanel sp, Reglage t)
        {
            string e = De(t);
            if (e == null) return;
            var tb = U.Texte("", Coul.Sous, 12, new Thickness(0, 10, 0, 0));
            tb.TextWrapping = TextWrapping.Wrap;
            tb.Inlines.Add(new System.Windows.Documents.Run(L.T("Effet réel : ")) { FontWeight = FontWeights.SemiBold, Foreground = Coul.P(Coul.Texte) });
            tb.Inlines.Add(new System.Windows.Documents.Run(L.T(e)));
            sp.Children.Add(tb);
        }
    }
}
