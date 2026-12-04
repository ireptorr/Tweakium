// Tweakium : la molette fait défiler la page même quand la souris est dans les marges autour d'elle
// (entre le menu de gauche et la page, au-dessus, à droite, en dessous), sur toutes les pages.
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Tweakium
{
    public static class DefilementMarges
    {
        static bool relais;

        // zonePages : la grille des pages ; courante : la page affichée.
        public static void Brancher(Grid zonePages, Func<Page> courante)
        {
            var zone = zonePages == null ? null : zonePages.Parent as Panel;
            if (zone == null) return;
            // Sans fond, les marges ne reçoivent pas la souris.
            if (zone.Background == null) zone.Background = Brushes.Transparent;
            zone.MouseWheel += delegate (object s, MouseWheelEventArgs e)
            {
                // Déjà pris par une liste qui défile (la page elle-même, le journal…) : rien à faire.
                if (e.Handled || relais) return;
                // Seulement à hauteur des pages, pas sur le journal en bas.
                Point pt = e.GetPosition(zonePages);
                if (pt.Y < -zonePages.Margin.Top || pt.Y > zonePages.ActualHeight + zonePages.Margin.Bottom) return;
                var p = courante();
                if (p == null) return;
                ScrollViewer sv = p.Defile ?? ListeVirtuelle.Defilement(p.ListeV);
                if (sv == null || !sv.IsVisible) return;
                relais = true;
                try
                {
                    // La même molette, donnée à la page : elle défile comme si la souris était dessus.
                    var a = new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta);
                    a.RoutedEvent = UIElement.MouseWheelEvent;
                    a.Source = sv;
                    sv.RaiseEvent(a);
                    e.Handled = true;
                }
                catch (Exception x) { Programme.Trace("Molette dans la marge : " + x.Message); }
                finally { relais = false; }
            };
        }
    }
}
