// Tweakium : effets visuels de Windows appliqués tout de suite, comme la fenêtre « Options de performances » de Windows.
// Appelé par le moteur (catalogue\EffetsVisuels.ps1) : sans ça, il faudrait fermer la session pour voir le changement.
using System;
using System.Runtime.InteropServices;

namespace Tweakium
{
    public static class EffetsNatifs
    {
        const uint SPIF = 0x01 | 0x02;   // SPIF_UPDATEINIFILE | SPIF_SENDCHANGE : Windows écrit le registre et prévient les fenêtres

        [StructLayout(LayoutKind.Sequential)]
        struct ANIMATIONINFO { public uint cbSize; public int iMinAnimate; }

        [DllImport("user32.dll", SetLastError = true)] static extern bool SystemParametersInfo(uint action, uint ui, IntPtr pv, uint ini);
        [DllImport("user32.dll", SetLastError = true)] static extern bool SystemParametersInfo(uint action, uint ui, ref int pv, uint ini);
        [DllImport("user32.dll", SetLastError = true)] static extern bool SystemParametersInfo(uint action, uint ui, ref ANIMATIONINFO pv, uint ini);
        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessageTimeout(IntPtr fenetre, uint message, UIntPtr w, string l, uint options, uint delai, out UIntPtr resultat);

        // Effet rangé dans UserPreferencesMask, lu par son SPI_GET… : 1 = actif, 0 = coupé, -1 = illisible.
        public static int Lire(int spiGet)
        {
            int v = 0;
            return SystemParametersInfo((uint)spiGet, 0, ref v, 0) ? (v != 0 ? 1 : 0) : -1;
        }

        // Même effet, changé par son SPI_SET… (la valeur passe dans pvParam).
        public static bool Mettre(int spiSet, bool actif)
        {
            return SystemParametersInfo((uint)spiSet, 0, new IntPtr(actif ? 1 : 0), SPIF);
        }

        // Effets rangés dans des valeurs du registre, que le moteur vient d'écrire ou de remettre : Windows les reprend.
        // Vide = valeur absente, on n'y touche pas.
        public static void Appliquer(string contenuDeplacement, string lissage, string animation)
        {
            bool oui;
            if (Booleen(contenuDeplacement, out oui)) SystemParametersInfo(0x0025, oui ? 1u : 0u, IntPtr.Zero, SPIF);   // SPI_SETDRAGFULLWINDOWS
            if (Booleen(lissage, out oui)) SystemParametersInfo(0x004B, oui ? 1u : 0u, IntPtr.Zero, SPIF);              // SPI_SETFONTSMOOTHING
            if (Booleen(animation, out oui))
            {
                var ai = new ANIMATIONINFO { cbSize = 8, iMinAnimate = oui ? 1 : 0 };
                SystemParametersInfo(0x0049, 8, ref ai, SPIF);                                                           // SPI_SETANIMATION
            }
            // Barre des tâches, Peek, sélection, ombre des noms d'icônes : l'explorateur relit ses valeurs.
            UIntPtr r;
            SendMessageTimeout(new IntPtr(0xFFFF), 0x001A, UIntPtr.Zero, "VisualEffects", 0x0002, 1000, out r);         // WM_SETTINGCHANGE, SMTO_ABORTIFHUNG
        }

        static bool Booleen(string v, out bool oui)
        {
            int n;
            oui = false;
            if (string.IsNullOrEmpty(v) || !int.TryParse(v.Trim(), out n)) return false;
            oui = n != 0;
            return true;
        }
    }
}
