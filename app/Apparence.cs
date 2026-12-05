// Tweakium : thèmes de couleurs (Système, Noir, Blanc, Bleu nuit), changés à chaud depuis la barre du haut.
// Toute l'interface est écrite avec les couleurs du thème Noir ; ce fichier les convertit pour les autres thèmes.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace Tweakium
{
    public static class Apparence
    {
        public static readonly string[] Choix = { "Système", "Noir", "Blanc", "Bleu nuit" };
        public static string Choisi = "Système";   // ce que tu as choisi
        public static string Actuel = "Noir";      // palette affichée (Système = Noir ou Blanc selon Windows)
        public static bool Clair { get { return Actuel == "Blanc"; } }
        public static event Action Change;          // la palette affichée a changé
        static bool surveille;

        static string Fichier { get { return Path.Combine(Programme.Dossier, "theme.txt"); } }

        public static void Charger()
        {
            try
            {
                if (File.Exists(Fichier))
                {
                    string t = File.ReadAllText(Fichier, Encoding.UTF8).Trim().TrimStart('﻿');
                    if (Array.IndexOf(Choix, t) >= 0) Choisi = t;
                }
            }
            catch { }
            Actuel = Resoudre(Choisi);
        }

        static string Resoudre(string c) { return c == "Système" ? (SystemeClair() ? "Blanc" : "Noir") : c; }

        // Mode des applications dans Paramètres > Personnalisation > Couleurs (clair ou sombre).
        public static bool SystemeClair()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (k != null)
                    {
                        object v = k.GetValue("AppsUseLightTheme");
                        if (v is int) return (int)v != 0;
                    }
                }
            }
            catch { }
            return false;
        }

        public static void Choisir(string c)
        {
            if (Array.IndexOf(Choix, c) < 0) return;
            Choisi = c;
            try { Directory.CreateDirectory(Programme.Dossier); File.WriteAllText(Fichier, c, new UTF8Encoding(false)); } catch { }
            Appliquer();
        }

        static void Appliquer()
        {
            string a = Resoudre(Choisi);
            if (a == Actuel) return;
            Actuel = a;
            Coul.Rafraichir();
            try
            {
                var app = System.Windows.Application.Current;
                if (app != null) foreach (System.Windows.Window w in app.Windows) U.BarreSombre(w);
            }
            catch { }
            if (Change != null) { try { Change(); } catch (Exception e) { Programme.Trace("Thème : " + e); } }
        }

        // « Système » : suit Windows quand tu passes de clair à sombre, sans relancer Tweakium.
        public static void Surveiller()
        {
            if (surveille) return;
            surveille = true;
            try
            {
                SystemEvents.UserPreferenceChanged += delegate (object s, UserPreferenceChangedEventArgs e)
                {
                    if (e.Category != UserPreferenceCategory.General && e.Category != UserPreferenceCategory.Color) return;
                    U.SurUI(delegate { if (Choisi == "Système") Appliquer(); });
                };
            }
            catch (Exception e) { Programme.Trace("Thème du système non suivi : " + e.Message); }
        }

        // Couleur du thème Noir -> couleur du thème affiché.
        public static void Convertir(ref byte r, ref byte g, ref byte b)
        {
            if (Actuel != "Blanc" && Actuel != "Bleu nuit") return;
            bool blanc = Actuel == "Blanc";
            int cle = (r << 16) | (g << 8) | b, v;
            if ((blanc ? TableBlanc : TableNuit).TryGetValue(cle, out v)) { r = (byte)(v >> 16); g = (byte)(v >> 8); b = (byte)v; return; }
            if (r == g && g == b) { v = Rampe(blanc ? RampeBlanc : RampeNuit, r); r = (byte)(v >> 16); g = (byte)(v >> 8); b = (byte)v; return; }
            if (blanc) InverserLumiere(ref r, ref g, ref b);
        }

        // Gris du thème Noir (0 à 255) -> couleur, par points de repère (interpolés entre deux).
        static readonly int[,] RampeBlanc =
        {
            { 0x00, 0xEFEFEF }, { 0x05, 0xF4F4F4 }, { 0x0A, 0xFAFAFA }, { 0x0E, 0xFCFCFC }, { 0x11, 0xFFFFFF },
            { 0x1A, 0xF0F0F0 }, { 0x1F, 0xE3E3E3 }, { 0x2E, 0xD1D1D1 }, { 0x4A, 0xB3B3B3 }, { 0x5C, 0x9E9E9E }, { 0x62, 0x939393 },
            { 0x8F, 0x6B6B6B }, { 0xA3, 0x525252 }, { 0xBD, 0x3D3D3D }, { 0xD4, 0x262626 }, { 0xFA, 0x0A0A0A }, { 0xFF, 0x000000 }
        };
        static readonly int[,] RampeNuit =
        {
            { 0x00, 0x050A15 }, { 0x05, 0x0A1121 }, { 0x0A, 0x0D1528 }, { 0x0E, 0x10192E }, { 0x11, 0x131D34 },
            { 0x1A, 0x1B2744 }, { 0x1F, 0x22304F }, { 0x2E, 0x2F3F64 }, { 0x4A, 0x485A80 }, { 0x5C, 0x5A6B91 },
            { 0x8F, 0x8C99B5 }, { 0xA3, 0xA4B0C8 }, { 0xBD, 0xBCC6D8 }, { 0xD4, 0xD0D8E7 }, { 0xFA, 0xF1F5FA }, { 0xFF, 0xFFFFFF }
        };

        static int Rampe(int[,] t, int x)
        {
            int n = t.GetLength(0);
            if (x <= t[0, 0]) return t[0, 1];
            for (int i = 1; i < n; i++)
            {
                if (x > t[i, 0]) continue;
                int x0 = t[i - 1, 0], x1 = t[i, 0], a = t[i - 1, 1], b = t[i, 1];
                double k = x1 == x0 ? 1 : (x - x0) / (double)(x1 - x0);
                int r = (int)Math.Round(((a >> 16) & 255) + (((b >> 16) & 255) - ((a >> 16) & 255)) * k);
                int g = (int)Math.Round(((a >> 8) & 255) + (((b >> 8) & 255) - ((a >> 8) & 255)) * k);
                int bl = (int)Math.Round((a & 255) + ((b & 255) - (a & 255)) * k);
                return (r << 16) | (g << 8) | bl;
            }
            return t[n - 1, 1];
        }

        // Couleurs d'état (vert, orange, rouge) et teintes de fond : version lisible sur fond blanc.
        static readonly Dictionary<int, int> TableBlanc = new Dictionary<int, int>
        {
            { 0x3DDC97, 0x01784A }, { 0xFFB547, 0x955400 }, { 0xFF6B6B, 0xB91C1C }, { 0xFF8A8A, 0xC21F1F },
            { 0x1F0F10, 0xFDEDED }, { 0x4A2326, 0xF2C4C4 }, { 0x241B0B, 0xFFF4DF }, { 0x1F1708, 0xFFF8EA },
            { 0x4D3A16, 0xEACB8C }, { 0xF3D9A6, 0x7A4703 }, { 0x8A93A6, 0x5D6678 },
            // Aperçu du menu clic droit : menu clair de Windows.
            { 0x2C2C2D, 0xFAFAFA }, { 0x4A4A4B, 0xE3E3E3 }, { 0xF2F2F3, 0x1A1A1A }, { 0xBDBDBE, 0x5C5C5C },
            { 0xE0E0E1, 0x333333 }, { 0x9E9E9F, 0x8A8A8A }, { 0x7D8495, 0x9AA0AC }, { 0xC9CDD7, 0x444A55 }
        };
        static readonly Dictionary<int, int> TableNuit = new Dictionary<int, int>
        {
            { 0x8A93A6, 0x8C99B5 },
            // Aperçu du menu clic droit : teinté bleu nuit.
            { 0x2C2C2D, 0x1B2744 }, { 0x4A4A4B, 0x33456B }, { 0xF2F2F3, 0xF1F5FA }, { 0xBDBDBE, 0xA4B0C8 },
            { 0xE0E0E1, 0xD0D8E7 }, { 0x9E9E9F, 0x8C99B5 }, { 0x7D8495, 0x6B7A9C }, { 0xC9CDD7, 0xBCC6D8 }
        };

        // Couleur inconnue sur fond blanc : même teinte, lumière inversée.
        static void InverserLumiere(ref byte r, ref byte g, ref byte b)
        {
            double R = r / 255.0, G = g / 255.0, B = b / 255.0;
            double max = Math.Max(R, Math.Max(G, B)), min = Math.Min(R, Math.Min(G, B));
            double l = (max + min) / 2, h = 0, s = 0;
            if (max != min)
            {
                double d = max - min;
                s = l > 0.5 ? d / (2 - max - min) : d / (max + min);
                if (max == R) h = (G - B) / d + (G < B ? 6 : 0);
                else if (max == G) h = (B - R) / d + 2;
                else h = (R - G) / d + 4;
                h /= 6;
            }
            l = Math.Max(0.28, Math.Min(0.96, 1 - l));
            if (s == 0) { r = g = b = (byte)Math.Round(l * 255); return; }
            double q = l < 0.5 ? l * (1 + s) : l + s - l * s, p = 2 * l - q;
            r = (byte)Math.Round(Teinte(p, q, h + 1.0 / 3) * 255);
            g = (byte)Math.Round(Teinte(p, q, h) * 255);
            b = (byte)Math.Round(Teinte(p, q, h - 1.0 / 3) * 255);
        }
        static double Teinte(double p, double q, double t)
        {
            if (t < 0) t += 1;
            if (t > 1) t -= 1;
            if (t < 1.0 / 6) return p + (q - p) * 6 * t;
            if (t < 0.5) return q;
            if (t < 2.0 / 3) return p + (q - p) * (2.0 / 3 - t) * 6;
            return p;
        }

        // Couleur du thème affiché pour l'écran de démarrage (Windows Forms).
        public static System.Drawing.Color Forms(string hex)
        {
            try
            {
                int v = Convert.ToInt32(hex.TrimStart('#'), 16);
                byte r = (byte)(v >> 16), g = (byte)(v >> 8), b = (byte)v;
                Convertir(ref r, ref g, ref b);
                return System.Drawing.Color.FromArgb(r, g, b);
            }
            catch { return System.Drawing.Color.Black; }
        }
    }
}
