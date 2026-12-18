// Tweakium : les minuteries du démarrage (bcdedit) que Windows ne règle jamais lui-même. Des scripts et des tweakers les
// posent (horloge HPET forcée, « tick » dynamique coupé, synchronisation des horloges des cœurs…) sans gain mesuré par
// des tests indépendants, et l'horloge HPET forcée rend la lecture du temps bien plus lente : saccades dans certains jeux.
// La page Diagnostic les signale (« Ce qui freine ton PC ») et les remet comme Windows d'origine, au prochain démarrage.
// Idée reprise de Windows-11-Fix-Tweaks (kubaam, licence MIT), qui a un menu pour les remettre.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Tweakium
{
    public class Minuterie
    {
        public string Nom;      // nom pour bcdedit (useplatformclock…)
        public string Valeur;   // valeur telle que bcdedit l'écrit (yes, no, Enhanced…)
    }

    public static class MinuteriesDemarrage
    {
        // Nom pour bcdedit, élément du magasin BCD (BcdOSLoader…), et les valeurs possibles d'un nombre (null = oui/non).
        static readonly object[][] Connues =
        {
            new object[] { "useplatformclock", "260000a2", null },
            new object[] { "useplatformtick", "260000a4", null },
            new object[] { "disabledynamictick", "260000a5", null },
            new object[] { "tscsyncpolicy", "250000a6", new[] { "Default", "Legacy", "Enhanced" } },
        };
        // Le magasin BCD, que Windows charge dans le registre : l'entrée démarrée par défaut est l'élément 23000003 de {bootmgr}.
        const string Racine = @"HKLM:\BCD00000000\Objects\";
        const string Gestionnaire = "{9dea862c-5cdd-4e70-acc1-f32b344d4795}";

        static string Entree()
        {
            string e = Reg.Chaine(Racine + Gestionnaire + @"\Elements\23000003", "Element");
            return string.IsNullOrEmpty(e) ? null : e.Trim();
        }

        // Les minuteries réglées sur l'entrée de Windows (liste vide : comme Windows d'origine, ou magasin illisible).
        public static List<Minuterie> Lire()
        {
            var l = new List<Minuterie>();
            string e = Entree();
            if (e == null) return l;
            foreach (var c in Connues)
            {
                object v = Reg.Valeur(Racine + e + @"\Elements\" + (string)c[1], "Element");
                if (v == null) continue;
                long n = 0;
                var b = v as byte[];
                if (b != null) { for (int i = Math.Min(b.Length, 8) - 1; i >= 0; i--) n = (n << 8) | b[i]; }
                else { long? x = Reg.Nombre(Reg.EnTexte(v)); n = x ?? 0; }
                var noms = c[2] as string[];
                l.Add(new Minuterie { Nom = (string)c[0], Valeur = noms == null ? (n != 0 ? "yes" : "no") : (n >= 0 && n < noms.Length ? noms[(int)n] : n.ToString()) });
            }
            return l;
        }

        // « useplatformclock = yes, disabledynamictick = yes » : ce qui est réglé, tel que bcdedit l'écrit.
        public static string EnTexte(List<Minuterie> l) { return string.Join(", ", l.Select(m => m.Nom + " = " + m.Valeur).ToArray()); }

        // Le conseil de la page Diagnostic, ou null quand tout est comme Windows d'origine.
        public static Conseil ConseilDiagnostic()
        {
            var l = Lire();
            if (l.Count == 0) return null;
            return new Conseil
            {
                Couleur = Coul.Orange, Glyphe = "E916",
                Titre = "Minuteries du démarrage changées par un autre outil",
                Texte = "Réglé ici : " + EnTexte(l) + ". Windows ne règle jamais ces valeurs lui-même : un script ou un outil d'optimisation l'a fait. Aucune mesure indépendante n'y trouve de gain, et l'horloge HPET forcée (useplatformclock) peut faire saccader les jeux.",
                TexteBouton = "Remettre celles de Windows",
                Corriger = delegate { return Remettre(!Programme.Simulation); },
                TitreFait = "Minuteries du démarrage remises comme Windows d'origine",
                TexteFait = "C'est pris en compte au prochain redémarrage du PC. Les anciennes valeurs sont notées dans le journal.",
            };
        }

        // Retire chaque minuterie réglée (bcdedit /deletevalue) : Windows reprend son propre choix au démarrage suivant.
        // Le journal garde l'ancienne valeur et la commande pour la remettre. Hors du fil de la fenêtre (bcdedit).
        public static bool Remettre(bool reel)
        {
            var l = Lire();
            string e = Entree();
            if (l.Count == 0 || e == null) return true;
            if (!reel)
            {
                Journal.Ecrire("(simulation) Minuteries du démarrage laissées telles quelles : " + EnTexte(l) + ".", "Attention");
                return true;
            }
            bool ok = true;
            foreach (var m in l)
            {
                int code;
                string sortie = DemarrageCle.Bcdedit("/deletevalue " + e + " " + m.Nom, out code);
                if (code == 0)
                    Journal.Ecrire("Minuterie du démarrage remise comme Windows d'origine : " + m.Nom + " (avant : " + m.Valeur + "). Pour la remettre : bcdedit /set " + e + " " + m.Nom + " " + m.Valeur, "OK");
                else
                {
                    ok = false;
                    Journal.Ecrire("Minuterie du démarrage " + m.Nom + " : bcdedit a refusé (code " + code + ").", "Erreur");
                    Programme.Trace("bcdedit /deletevalue " + m.Nom + " : " + (sortie ?? "").Trim());
                }
            }
            return ok && Lire().Count == 0;
        }

        // ----- Essai (auto-test) -----
        // Toujours : la lecture du magasin BCD marche et « simulation » ne change rien. Sur la machine de test de GitHub,
        // avec TWEAKIUM_ESSAI_MINUTERIES (minuteries posées avant le lancement) : elles sont vues, vraiment retirées par
        // Tweakium, puis remises telles qu'elles étaient (pour les captures qui suivent).
        public static void Essai(Action<bool, string> verifier, Action<string> l)
        {
            try
            {
                var avant = Lire();
                l("INFO    Minuteries du démarrage : " + (Entree() == null ? "magasin BCD illisible" : avant.Count == 0 ? "comme Windows d'origine" : EnTexte(avant)));
                verifier(Entree() != null, "Minuteries du démarrage : entrée de Windows lue dans le magasin BCD");
                Remettre(false);
                verifier(EnTexte(Lire()) == EnTexte(avant), "Minuteries du démarrage : la simulation ne change rien");
                verifier((ConseilDiagnostic() != null) == (avant.Count > 0), "Minuteries du démarrage : conseil de la page Diagnostic seulement si une minuterie est réglée");
                if (Environment.GetEnvironmentVariable("TWEAKIUM_ESSAI_MINUTERIES") != "yes") return;
                verifier(avant.Any(m => m.Nom == "useplatformclock" && m.Valeur == "yes") && avant.Any(m => m.Nom == "disabledynamictick" && m.Valeur == "yes"),
                    "Minuteries du démarrage : useplatformclock et disabledynamictick posés avant le lancement sont vus (" + EnTexte(avant) + ")");
                bool ok = Remettre(true);
                var apres = Lire();
                verifier(ok && apres.Count == 0, "Minuteries du démarrage : vraiment remises comme Windows d'origine (reste : " + (apres.Count == 0 ? "rien" : EnTexte(apres)) + ")");
                // Remises telles qu'elles étaient, avec la commande que le journal donne.
                string e = Entree();
                foreach (var m in avant) { int code; DemarrageCle.Bcdedit("/set " + e + " " + m.Nom + " " + m.Valeur, out code); }
                verifier(EnTexte(Lire()) == EnTexte(avant), "Minuteries du démarrage : la commande notée dans le journal les remet (" + EnTexte(Lire()) + ")");
            }
            catch (Exception e) { verifier(false, "Minuteries du démarrage : " + e.Message); }
        }
    }
}
