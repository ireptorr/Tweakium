// Tweakium : page « Nvidia Profile Inspector », tout ce que fait Nvidia Profile Inspector (Orbmu2k, licence MIT), sans lancer son .exe.
// Chaque profil de jeu du pilote, chaque réglage (même ceux que le panneau Nvidia cache), les programmes d'un profil,
// créer / supprimer / remettre un profil, import et export de fichiers .nip, sauvegarde complète des profils.
// Les noms des réglages viennent de nvidia\CustomSettingNames.xml et Reference.xml (Profile Inspector), de
// nvidia\NvApiDriverSettings.h (SDK NVAPI de Nvidia) et du pilote lui-même. En simulation, rien n'est enregistré.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Xml;

namespace Tweakium
{
    // ----- Ce qu'on sait d'un réglage du pilote -----
    public class NvMeta
    {
        public uint Id;
        public string Nom, Anglais, Groupe, NumGroupe, Description, NomPilote;
        public bool Cache, Csn, Reference, Sdk, Pilote;
        public readonly List<KeyValuePair<uint, string>> Valeurs = new List<KeyValuePair<uint, string>>();   // valeurs nommées
        // Ce que le pilote propose (lu à la première ouverture de la ligne).
        public bool PiloteLu;
        public uint Type = Nv.DWORD;
        public object Defaut;
        public List<object> ValeursPilote = new List<object>();
        public string Recherche;   // texte où chercher (nom, nom anglais, id, nom interne)

        public string IdHex { get { return "0x" + Id.ToString("X8"); } }
        // Affiché par défaut : comme Profile Inspector (sa liste, le SDK et le pilote), sans les réglages cachés.
        public bool Visible(bool tout) { return tout || (!Cache && (Csn || Sdk || Pilote)); }
    }

    public static class NvCatalogue
    {
        static Dictionary<uint, NvMeta> tout;
        static readonly object verrou = new object();
        public static Dictionary<uint, HashSet<uint>> Vues;   // valeurs vues dans les profils Nvidia (scan)

        public static Dictionary<uint, NvMeta> Tout { get { Charger(); return tout; } }

        public static void Charger()
        {
            lock (verrou)
            {
                if (tout != null) return;
                var d = new Dictionary<uint, NvMeta>();
                try { LireXml(d, "nvidia\\CustomSettingNames.xml", true); } catch (Exception e) { Programme.Trace("Nvidia, CustomSettingNames : " + e.Message); }
                try { LireEntete(d); } catch (Exception e) { Programme.Trace("Nvidia, SDK : " + e.Message); }
                try { LireXml(d, "nvidia\\Reference.xml", false); } catch (Exception e) { Programme.Trace("Nvidia, Reference : " + e.Message); }
                if (Nv.Pret)
                {
                    try
                    {
                        foreach (uint id in Nv.IdsConnus())
                        {
                            var m = Obtenir(d, id);
                            m.Pilote = true;
                        }
                    }
                    catch (Exception e) { Programme.Trace("Nvidia, réglages du pilote : " + e.Message); }
                }
                foreach (var m in d.Values) Finir(m);
                tout = d;
                Programme.Trace("Nvidia : " + d.Count + " réglages connus (" + d.Values.Count(x => x.Csn) + " Profile Inspector, " + d.Values.Count(x => x.Sdk) + " SDK, " + d.Values.Count(x => x.Pilote) + " pilote).");
            }
        }

        static NvMeta Obtenir(Dictionary<uint, NvMeta> d, uint id)
        {
            NvMeta m;
            if (!d.TryGetValue(id, out m)) { m = new NvMeta { Id = id }; d[id] = m; }
            return m;
        }

        // Réglage inconnu de toutes les listes (posé par un autre outil, par exemple).
        public static NvMeta De(uint id)
        {
            var d = Tout;
            NvMeta m;
            lock (verrou)
            {
                if (d.TryGetValue(id, out m)) return m;
                m = new NvMeta { Id = id };
                Finir(m);
                d[id] = m;
                return m;
            }
        }

        static uint? Hex(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            s = s.Trim();
            ulong v;
            bool ok = s.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                ? ulong.TryParse(s.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v)
                : ulong.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v);
            if (!ok || v > uint.MaxValue) return null;
            return (uint)v;
        }

        static void AjouterValeur(NvMeta m, uint v, string nom)
        {
            if (string.IsNullOrEmpty(nom)) return;
            foreach (var kv in m.Valeurs) if (kv.Key == v) return;
            m.Valeurs.Add(new KeyValuePair<uint, string>(v, nom));
        }

        static void LireXml(Dictionary<uint, NvMeta> d, string fichier, bool csn)
        {
            string texte = Programme.TexteInterne(fichier);
            if (string.IsNullOrEmpty(texte)) return;
            var doc = new XmlDocument();
            doc.LoadXml(texte);
            foreach (XmlNode n in doc.SelectNodes("/CustomSettingNames/Settings/CustomSetting"))
            {
                var hid = n.SelectSingleNode("HexSettingID");
                uint? id = hid == null ? null : Hex(hid.InnerText);
                if (id == null) continue;
                var m = Obtenir(d, id.Value);
                if (csn) m.Csn = true; else m.Reference = true;
                var nom = n.SelectSingleNode("UserfriendlyName");
                if (nom != null && string.IsNullOrEmpty(m.Anglais)) m.Anglais = nom.InnerText.Trim();
                var gr = n.SelectSingleNode("GroupName");
                if (gr != null && string.IsNullOrEmpty(m.NumGroupe)) m.NumGroupe = gr.InnerText.Trim();
                var desc = n.SelectSingleNode("Description");
                if (desc != null && string.IsNullOrEmpty(m.Description)) m.Description = desc.InnerText.Replace("\\r\\n", "\n").Replace("\\n", "\n").Trim();
                var cache = n.SelectSingleNode("Hidden");
                if (cache != null && cache.InnerText.Trim().Equals("true", StringComparison.OrdinalIgnoreCase)) m.Cache = true;
                foreach (XmlNode v in n.SelectNodes("SettingValues/CustomSettingValue"))
                {
                    var hv = v.SelectSingleNode("HexValue");
                    var nv = v.SelectSingleNode("UserfriendlyName");
                    uint? x = hv == null ? null : Hex(hv.InnerText);
                    if (x == null || nv == null) continue;
                    AjouterValeur(m, x.Value, nv.InnerText.Trim());
                }
            }
        }

        // NvApiDriverSettings.h : « #define X_STRING L"nom" », « X_ID = 0x… », « enum EValues_X { X_VALEUR = 0x… } ».
        static void LireEntete(Dictionary<uint, NvMeta> d)
        {
            string h = Programme.TexteInterne("nvidia\\NvApiDriverSettings.h");
            if (string.IsNullOrEmpty(h)) return;
            var noms = new Dictionary<string, string>();
            foreach (Match x in Regex.Matches(h, "#define\\s+(\\w+)_STRING\\s+L\"([^\"]*)\"")) noms[x.Groups[1].Value] = x.Groups[2].Value;
            var ids = new Dictionary<string, uint>();
            foreach (Match x in Regex.Matches(h, "^\\s*(\\w+)_ID\\s*=\\s*(0x[0-9A-Fa-f]+)", RegexOptions.Multiline))
            {
                uint? v = Hex(x.Groups[2].Value);
                if (v != null) ids[x.Groups[1].Value] = v.Value;
            }
            foreach (var kv in ids)
            {
                var m = Obtenir(d, kv.Value);
                m.Sdk = true;
                string n;
                if (string.IsNullOrEmpty(m.Anglais) && noms.TryGetValue(kv.Key, out n)) m.Anglais = n;
                if (string.IsNullOrEmpty(m.NomPilote)) m.NomPilote = kv.Key;
            }
            foreach (Match x in Regex.Matches(h, "enum\\s+EValues_(\\w+)\\s*\\{([^}]*)\\}"))
            {
                string prefixe = x.Groups[1].Value;
                uint id;
                if (!ids.TryGetValue(prefixe, out id)) continue;
                var m = Obtenir(d, id);
                foreach (Match e in Regex.Matches(x.Groups[2].Value, "(\\w+)\\s*=\\s*(0x[0-9A-Fa-f]+|\\d+)\\s*,?"))
                {
                    string nom = e.Groups[1].Value;
                    if (nom.StartsWith(prefixe + "_")) nom = nom.Substring(prefixe.Length + 1);
                    if (nom == "MIN" || nom == "MAX" || nom == "DEFAULT" || nom.Contains("NUM_VALUES")) continue;
                    uint? v = Hex(e.Groups[2].Value);
                    if (v == null) continue;
                    AjouterValeur(m, v.Value, Humain(nom));
                }
            }
        }

        // « PREFER_MAX » -> « Prefer max »
        static string Humain(string s)
        {
            s = s.Replace('_', ' ').Trim().ToLowerInvariant();
            if (s.Length == 0) return s;
            return char.ToUpperInvariant(s[0]) + s.Substring(1);
        }

        static void Finir(NvMeta m)
        {
            if (m.Pilote && string.IsNullOrEmpty(m.NomPilote)) { try { m.NomPilote = Nv.NomDuPilote(m.Id); } catch { } }
            if (string.IsNullOrEmpty(m.Anglais)) m.Anglais = !string.IsNullOrEmpty(m.NomPilote) ? m.NomPilote : "Réglage " + m.IdHex;
            string[] fr;
            if (NvNoms.Reglages.TryGetValue(m.Id, out fr) && fr != null && fr.Length > 0 && !string.IsNullOrEmpty(fr[0]))
            {
                m.Nom = fr[0];
                if (fr.Length > 1 && !string.IsNullOrEmpty(fr[1])) m.Description = fr[1];
            }
            else
            {
                string sdk;
                m.Nom = NvNoms.Sdk.TryGetValue(m.Id, out sdk) ? sdk : m.Anglais;
            }
            if (string.IsNullOrEmpty(m.NumGroupe)) m.NumGroupe = m.Sdk ? "06" : "11";
            m.Groupe = NvNoms.Groupe(m.NumGroupe);
            m.Recherche = (m.Nom + " " + m.Anglais + " " + m.IdHex + " " + m.Id.ToString("X") + " " + (m.NomPilote ?? "") + " " + m.Groupe).ToLowerInvariant();
        }

        // Ce que le pilote dit de ce réglage : son type, sa valeur par défaut et ses valeurs possibles.
        public static void LirePilote(NvMeta m)
        {
            if (m.PiloteLu) return;
            m.PiloteLu = true;
            if (!m.Pilote || !Nv.Pret) return;
            try
            {
                object def; uint type;
                var l = Nv.ValeursPossibles(m.Id, out def, out type);
                m.Type = type; m.Defaut = def; m.ValeursPilote = l;
            }
            catch (Exception e) { Programme.Trace("Nvidia, valeurs de " + m.IdHex + " : " + e.Message); }
        }
    }

    // ----- Une option de la liste d'un réglage -----
    public class NvChoix
    {
        public object Valeur;
        public string Libelle;
        public int Special;   // 0 valeur, 1 autre valeur, 2 bit à bit
    }

    // ----- Une ligne de réglage -----
    public class ElemNvReglage : Element
    {
        public readonly NvMeta M;
        readonly PageNvidiaAvance page;
        Deroulant d;
        TextBlock nom, etat;
        Border cache;
        Button remettre;
        public List<NvChoix> Choix = new List<NvChoix>();
        public NvValeur V;
        public uint Type;

        public ElemNvReglage(NvMeta m, PageNvidiaAvance p) { M = m; page = p; }

        protected override UIElement Construire()
        {
            NvCatalogue.LirePilote(M);
            var carte = U.Carte(new Thickness(0, 0, 0, 6), new Thickness(16, 9, 10, 9));
            var g = U.Grille("*", "Auto", "Auto");
            var gauche = new StackPanel();
            gauche.Margin = new Thickness(0, 0, 14, 0);
            gauche.VerticalAlignment = VerticalAlignment.Center;
            var haut = new WrapPanel();
            nom = U.Gras(M.Nom, Coul.Texte, Police.Nom);
            nom.TextTrimming = TextTrimming.CharacterEllipsis;
            nom.Margin = new Thickness(0, 0, 8, 0);
            haut.Children.Add(nom);
            if (M.Cache || (!M.Csn && !M.Sdk && !M.Pilote))
            {
                cache = U.Pastille(M.Cache ? "Caché" : "Inconnu du pilote", Coul.Orange);
                cache.Margin = new Thickness(0, 1, 0, 0);
                haut.Children.Add(cache);
            }
            gauche.Children.Add(haut);
            etat = U.Texte("", Coul.Discret, Police.Petit, new Thickness(0, 2, 0, 0));
            etat.TextTrimming = TextTrimming.CharacterEllipsis;
            gauche.Children.Add(etat);
            Detail.InfoBulle(gauche, M.Nom, delegate
            {
                var tech = M.Anglais + "\n" + M.IdHex + (string.IsNullOrEmpty(M.NomPilote) ? "" : "  ·  " + M.NomPilote)
                           + "\nType : " + NomType(Type) + (M.Defaut != null ? "  ·  par défaut : " + Nv.Afficher(M.Type, M.Defaut) : "");
                var src = new List<string>();
                if (M.Csn) src.Add("Profile Inspector"); if (M.Sdk) src.Add("SDK Nvidia"); if (M.Reference) src.Add("liste de référence"); if (M.Pilote) src.Add("pilote");
                return Detail.Carte(M.Nom, new[] { Detail.P(M.Groupe, Coul.Sous) }, M.Description, M.Cache ? "Réglage caché : Nvidia ne le montre nulle part. À ne changer qu'en sachant ce qu'il fait." : null,
                    tech + "\nConnu par : " + (src.Count > 0 ? string.Join(", ", src.ToArray()) : "personne"));
            });
            U.Cellule(g, gauche, 0);
            d = new Deroulant(300);
            d.Bouton.VerticalAlignment = VerticalAlignment.Center;
            d.Choisi = delegate (int i) { page.Choisir(this, i); };
            U.Cellule(g, d.Bouton, 1);
            remettre = U.BoutonIcone("E777", "Remettre comme Nvidia l'a prévu", delegate { page.Remettre(this); });
            remettre.Margin = new Thickness(6, 0, 0, 0);
            remettre.VerticalAlignment = VerticalAlignment.Center;
            U.Cellule(g, remettre, 2);
            carte.Child = g;
            return carte;
        }

        static string NomType(uint t)
        {
            switch (t)
            {
                case Nv.DWORD: return "nombre (DWORD)";
                case Nv.QWORD: return "grand nombre (QWORD)";
                case Nv.BINAIRE: return "binaire";
                case Nv.WCHAINE: case Nv.CHAINE: return "texte";
                case Nv.FLOTTANT: return "décimal";
            }
            return t.ToString();
        }

        public override void Actualiser()
        {
            V = page.Valeur(M.Id);
            Type = V != null ? V.Type : M.Type;
            Choix = page.Options(M, Type);
            var libelles = Choix.Select(c => c.Libelle).ToList();
            int idx = -1;
            object actuelle = V != null ? V.Valeur : M.Defaut;
            if (actuelle != null)
                for (int i = 0; i < Choix.Count; i++)
                    if (Choix[i].Special == 0 && Pareil(Choix[i].Valeur, actuelle)) { idx = i; break; }
            d.Options(libelles, idx);
            if (idx < 0) d.Poser(-1, actuelle == null ? "Non défini" : Nv.Afficher(Type, actuelle));
            bool toi = V != null && V.ModifieParToi;
            nom.Foreground = Coul.P(toi ? page.Couleur : Coul.Texte);
            string ou;
            if (V == null || V.Lieu == 3) ou = "Par défaut";
            else if (V.Lieu == 0)
                ou = toi ? (M.Defaut != null && Pareil(V.Valeur, M.Defaut) ? "Posé par toi ou par un autre outil, même valeur que Nvidia" : "Changé par toi")
                         : (page.EstGlobal ? "Prévu par Nvidia pour tous les jeux" : "Prévu par Nvidia pour ce jeu");
            else if (V.Lieu == 1) ou = page.EstGlobal ? "Tous les jeux" : "Comme pour tous les jeux";
            else ou = "Profil de base";
            etat.Text = L.T(M.IdHex + "  ·  " + ou);
            etat.Foreground = Coul.P(toi ? page.Couleur : Coul.Discret);
            remettre.Visibility = V != null && V.Lieu == 0 && (toi || !V.ActuellePredefinie) ? Visibility.Visible : Visibility.Hidden;
        }

        public static bool Pareil(object a, object b)
        {
            if (a == null || b == null) return false;
            if (a is byte[] && b is byte[]) return ((byte[])a).SequenceEqual((byte[])b);
            if (a is string || b is string) return string.Equals(Convert.ToString(a, CultureInfo.InvariantCulture), Convert.ToString(b, CultureInfo.InvariantCulture));
            try { return Convert.ToUInt64(a, CultureInfo.InvariantCulture) == Convert.ToUInt64(b, CultureInfo.InvariantCulture); }
            catch { return a.Equals(b); }
        }
    }

    public class PageNvidiaAvance : Page
    {
        string profil;                     // null = tous les jeux (profil global)
        string nomGlobal = "";
        public bool EstGlobal { get { return profil == null; } }
        bool pret, enCharge, toutVoir, averti;
        string vue = "tous";               // tous, profil, toi
        Dictionary<uint, NvValeur> dansProfil = new Dictionary<uint, NvValeur>();
        readonly Dictionary<uint, NvValeur> lus = new Dictionary<uint, NvValeur>();
        readonly Dictionary<uint, ElemNvReglage> lignes = new Dictionary<uint, ElemNvReglage>();
        readonly Dictionary<uint, List<NvChoix>> options = new Dictionary<uint, List<NvChoix>>();
        static NvScan scan;
        static bool scanEnCours;

        // En-tête (profil choisi)
        Element entete;
        TextBlock titreProfil, infoProfil;
        WrapPanel programmes;
        StackPanel actionsProfil;
        RadioButton rbTous, rbProfil;
        Button bModifies;

        public PageNvidiaAvance()
        {
            Cle = "Nvidia avancé"; Titre = "Nvidia Profile Inspector"; Glyphe = "E9E9";
            HorsMenu = true;   // ouverte par le bouton « Nvidia Profile Inspector » de la page Nvidia
            SousTitre = "Tout Profile Inspector : chaque profil de jeu et chaque réglage du pilote, même ceux que Nvidia cache. Import et export de fichiers .nip, sauvegarde complète. Pour jouer, la page Nvidia suffit.";
            Virtuelle = true; AvecRecherche = true;
        }

        protected override void Remplir()
        {
            Elements.Add(new ElemVisuel(delegate { return U.Texte("Lecture des profils du pilote Nvidia…", Coul.Sous, Police.Corps); }));
            AjouterBouton(U.Bouton("Retour à Nvidia", delegate { var fp = FenetrePrincipale.Instance; if (fp != null) fp.Montrer("Nvidia"); }, "BoutonLien", "E72B"));
            AjouterBouton(U.Bouton("Importer un fichier .nip…", Importer, "BoutonAccent", "E8B5"));
            AjouterBouton(U.Bouton("Exporter…", Exporter, null, "EDE1"));
            AjouterBouton(U.Bouton("Sauvegarde complète…", Sauvegarder, null, "E74E"));
            AjouterBouton(U.Bouton("Restaurer une sauvegarde…", Restaurer, null, "E777"));
            AjouterBouton(U.Bouton("Tout remettre comme Nvidia", ToutRemettre, "BoutonDanger", "E7BA"));
            Barre.Visibility = Visibility.Collapsed;
            // Filtres à côté de la recherche.
            var outils = Recherche == null ? null : Recherche.Parent as DockPanel;
            if (outils != null)
            {
                var sp = U.Pile(Orientation.Horizontal);
                sp.Margin = new Thickness(14, 0, 0, 0);
                sp.VerticalAlignment = VerticalAlignment.Center;
                string groupe = "VueNv" + Guid.NewGuid().ToString("N");
                foreach (var v in new[] { new[] { "tous", "Tous" }, new[] { "profil", "Posés dans ce profil" }, new[] { "toi", "Changés par toi" } })
                {
                    var rb = Segment(v[1], groupe);
                    rb.IsChecked = v[0] == vue;
                    string k = v[0];
                    rb.Checked += delegate { vue = k; Filtrer(); };
                    sp.Children.Add(rb);
                }
                var cb = new CheckBox();
                var st = U.Style("Case");
                if (st != null) cb.Style = st;
                cb.Content = L.T("Réglages cachés");
                cb.ToolTip = L.T("Montre aussi les réglages que Nvidia cache et ceux de la liste de référence (le « mode développeur » de Profile Inspector).");
                cb.Margin = new Thickness(16, 0, 0, 0);
                cb.Click += delegate { toutVoir = cb.IsChecked == true; Filtrer(); };
                sp.Children.Add(cb);
                boutonRepli = U.Bouton("Tout replier", delegate { ToutReplier(!ToutReplie); }, "BoutonLien", "E70E");
                boutonRepli.Margin = new Thickness(14, 0, 0, 0);
                boutonRepli.VerticalAlignment = VerticalAlignment.Center;
                sp.Children.Add(boutonRepli);
                DockPanel.SetDock(sp, Dock.Left);
                outils.Children.Insert(Math.Min(1, outils.Children.Count), sp);
            }
            Charger();
        }

        static RadioButton Segment(string texte, string groupe)
        {
            var rb = new RadioButton();
            var st = U.Style("Segment");
            if (st != null) rb.Style = st;
            rb.GroupName = groupe;
            rb.Content = texte;
            rb.FontSize = Police.Corps;
            rb.Margin = new Thickness(4, 0, 0, 0);
            return rb;
        }

        void Charger()
        {
            if (enCharge) return;
            enCharge = true;
            bool ok = false;
            U.Fond(delegate
            {
                ok = Nv.Demarrer();
                NvCatalogue.Charger();
                if (ok) { try { nomGlobal = Nv.NomProfilGlobal(); } catch { } }
                if (ok) LireProfil();
            }, delegate
            {
                enCharge = false;
                if (!ok)
                {
                    Elements.Clear();
                    Elements.Add(new ElemVisuel(delegate
                    {
                        var c = U.Carte(new Thickness(0, 0, 0, 8), new Thickness(18, 16, 18, 16));
                        var sp = new StackPanel();
                        sp.Children.Add(U.Gras("Pas de lien avec un pilote Nvidia", Coul.Texte, Police.Nom));
                        sp.Children.Add(U.Texte(Nv.Raison ?? "", Coul.Sous, Police.Corps, new Thickness(0, 4, 0, 0)));
                        c.Child = sp;
                        return c;
                    }));
                    return;
                }
                entete = new ElemVisuel(Entete);
                pret = true;
                Barre.Visibility = Visibility.Visible;
                Filtrer();
                MajEntete();
                LancerScan();
            });
        }

        // Valeurs posées dans le profil (lu en arrière-plan) ; le reste est lu ligne par ligne, à l'affichage.
        void LireProfil()
        {
            var d = new Dictionary<uint, NvValeur>();
            try { foreach (var v in Nv.Reglages(profil)) d[v.Id] = v; }
            catch (Exception e) { Programme.Trace("Nvidia avancé : " + e.Message); }
            dansProfil = d;
            lock (lus) lus.Clear();
        }

        public NvValeur Valeur(uint id)
        {
            NvValeur v;
            if (dansProfil.TryGetValue(id, out v)) return v;
            lock (lus)
            {
                if (lus.TryGetValue(id, out v)) return v;
                try { v = Nv.Lire(profil, id); } catch (Exception e) { Programme.Trace("Nvidia, lecture " + id.ToString("X8") + " : " + e.Message); v = null; }
                lus[id] = v;
                return v;
            }
        }

        public List<NvChoix> Options(NvMeta m, uint type)
        {
            List<NvChoix> l;
            if (options.TryGetValue(m.Id, out l)) return l;
            NvCatalogue.LirePilote(m);
            l = new List<NvChoix>();
            Func<object, bool> deja = delegate (object v) { return l.Any(c => ElemNvReglage.Pareil(c.Valeur, v)); };
            if (type == Nv.DWORD)
            {
                foreach (var kv in m.Valeurs) if (!deja(kv.Key)) l.Add(new NvChoix { Valeur = kv.Key, Libelle = NvNoms.Valeur(kv.Value) });
                var reste = new List<uint>();
                foreach (var o in m.ValeursPilote) if (o is uint && !deja(o)) reste.Add((uint)o);
                HashSet<uint> vues;
                if (scan != null && scan.Vues.TryGetValue(m.Id, out vues)) foreach (uint v in vues) if (!deja(v) && !reste.Contains(v)) reste.Add(v);
                if (m.Defaut is uint && !deja(m.Defaut) && !reste.Contains((uint)m.Defaut)) reste.Add((uint)m.Defaut);
                foreach (uint v in reste.OrderBy(x => x)) l.Add(new NvChoix { Valeur = v, Libelle = "0x" + v.ToString("X8") });
            }
            else
            {
                foreach (var o in m.ValeursPilote) if (o != null && !deja(o)) l.Add(new NvChoix { Valeur = o, Libelle = Nv.Afficher(type, o) });
                if (m.Defaut != null && !deja(m.Defaut)) l.Add(new NvChoix { Valeur = m.Defaut, Libelle = Nv.Afficher(type, m.Defaut) });
            }
            foreach (var c in l) if (m.Defaut != null && ElemNvReglage.Pareil(c.Valeur, m.Defaut)) c.Libelle += "  (par défaut)";
            l.Add(new NvChoix { Special = 1, Libelle = "Autre valeur…" });
            if (type == Nv.DWORD) l.Add(new NvChoix { Special = 2, Libelle = "Bit à bit…" });
            options[m.Id] = l;
            return l;
        }

        // Sections repliables (« Compatibilité », « Synchro et fréquence »…) : un clic sur le titre.
        readonly Dictionary<string, ElemSection> sections = new Dictionary<string, ElemSection>();
        readonly List<ElemSection> sectionsVues = new List<ElemSection>();
        Button boutonRepli;

        ElemSection Section(string nom)
        {
            ElemSection s;
            if (!sections.TryGetValue(nom, out s))
            {
                s = new ElemSection(nom, null) { Nom = nom, Cle = Repli.Cle(Cle, nom), QuandBascule = Filtrer };
                sections[nom] = s;
            }
            return s;
        }

        // Toutes les sections affichées sont-elles repliées ?
        bool ToutReplie { get { return sectionsVues.Count > 0 && sectionsVues.All(x => Repli.Est(x.Cle)); } }

        void MajBoutonRepli()
        {
            if (boutonRepli == null) return;
            bool tout = ToutReplie;
            Repli.Libelle(boutonRepli, tout ? "Tout déplier" : "Tout replier", tout ? "E70D" : "E70E");
            boutonRepli.ToolTip = L.T(tout ? "Ouvre toutes les sections." : "Ne garde que le titre de chaque section : un clic sur un titre l'ouvre.");
            boutonRepli.IsEnabled = TexteRecherche.Length == 0 && sectionsVues.Count > 0;
        }

        public void ToutReplier(bool replier)
        {
            foreach (var s in sections.Values) Repli.Mettre(s.Cle, replier);
            Filtrer();
            foreach (var s in sections.Values) s.ActualiserSiConstruit();
            var sv = ListeVirtuelle.Defilement(ListeV);
            if (sv != null && replier) sv.ScrollToTop();
        }

        ElemNvReglage Ligne(NvMeta m)
        {
            ElemNvReglage e;
            if (!lignes.TryGetValue(m.Id, out e)) { e = new ElemNvReglage(m, this); lignes[m.Id] = e; }
            return e;
        }

        public override void QuandFiltre() { Filtrer(); }

        void Filtrer()
        {
            if (!pret) return;
            string q = TexteRecherche.ToLowerInvariant();
            var metas = new List<NvMeta>();
            var tout = NvCatalogue.Tout;
            var ids = new HashSet<uint>(tout.Values.Where(m => m.Visible(toutVoir)).Select(m => m.Id));
            foreach (uint id in dansProfil.Keys) ids.Add(id);
            foreach (uint id in ids)
            {
                var m = NvCatalogue.De(id);
                NvValeur v;
                bool pose = dansProfil.TryGetValue(id, out v);
                if (vue == "profil" && !pose) continue;
                if (vue == "toi" && !(pose && v.ModifieParToi)) continue;
                if (q.Length > 0 && !Correspond(m, q)) continue;
                metas.Add(m);
            }
            var l = new List<Element>();
            l.Add(entete);
            sectionsVues.Clear();
            foreach (var g in metas.GroupBy(m => m.NumGroupe.Length >= 2 ? m.NumGroupe.Substring(0, 2) : m.NumGroupe).OrderBy(g => g.Key, StringComparer.Ordinal))
            {
                var liste = g.OrderBy(m => m.Nom, StringComparer.CurrentCultureIgnoreCase).ToList();
                var s = Section(liste[0].Groupe);
                s.Texte = s.Nom + "  (" + liste.Count + ")";
                s.Fige = q.Length > 0;   // une recherche déplie tout
                s.ActualiserSiConstruit();
                l.Add(s);
                sectionsVues.Add(s);
                if (s.Replie) continue;   // section repliée : seulement son titre
                foreach (var m in liste) l.Add(Ligne(m));
            }
            MajBoutonRepli();
            if (metas.Count == 0)
                l.Add(new ElemVisuel(delegate
                {
                    return U.Texte(vue == "toi" ? "Tu n'as changé aucun réglage dans ce profil." : vue == "profil" ? "Aucun réglage n'est posé dans ce profil : il suit « tous les jeux »." : "Aucun réglage ne correspond à ta recherche.",
                        Coul.Discret, Police.Corps, new Thickness(2, 16, 0, 0));
                }));
            Elements.Remplacer(l);
            MajCompteur();
        }

        static bool Correspond(NvMeta m, string q)
        {
            foreach (string mot in q.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                if (m.Recherche.IndexOf(mot, StringComparison.Ordinal) < 0) return false;
            return true;
        }

        public override void MajCompteur()
        {
            if (!pret || Compteur == null) return;
            int toi = dansProfil.Values.Count(v => v.ModifieParToi);
            Compteur.Text = L.T(U.Pluriel(dansProfil.Count, "réglage posé", "réglages posés") + " ici, " + toi + " par toi");
        }

        public override void Affichee()
        {
            if (!pret || enCharge) return;
            Recharger(false);
        }

        // Relit le profil (après un changement ici ou dans la page Nvidia).
        void Recharger(bool aussiLeScan)
        {
            enCharge = true;
            U.Fond(delegate { try { Nv.Recharger(); } catch { } LireProfil(); }, delegate
            {
                enCharge = false;
                options.Clear();
                Filtrer();
                MajEntete();
                foreach (var e in lignes.Values) e.ActualiserSiConstruit();
                if (aussiLeScan) { scan = null; LancerScan(); }
            });
        }

        void ChangerProfil(string nouveau)
        {
            profil = string.IsNullOrEmpty(nouveau) || nouveau == nomGlobal ? null : nouveau;
            Recharger(false);
        }

        // ----- Scan de tous les profils (en arrière-plan) -----
        void LancerScan()
        {
            if (scan != null || scanEnCours) { MajModifies(); return; }
            scanEnCours = true;
            NvScan r = null;
            MajModifies();
            U.Fond(delegate
            {
                try
                {
                    r = Nv.Scanner(delegate (int i, int n)
                    {
                        if (bModifies != null) bModifies.Dispatcher.BeginInvoke(new Action(delegate { TexteBouton(bModifies, "Recherche… " + (i * 100 / Math.Max(1, n)) + " %"); }));
                    });
                }
                catch (Exception e) { Programme.Trace("Nvidia, scan : " + e.Message); }
            }, delegate
            {
                scanEnCours = false;
                scan = r;
                if (r != null) { NvCatalogue.Vues = r.Vues; options.Clear(); foreach (var e in lignes.Values) e.ActualiserSiConstruit(); }
                MajModifies();
            });
        }

        void MajModifies()
        {
            if (bModifies == null) return;
            if (scanEnCours) { bModifies.IsEnabled = false; return; }
            bModifies.IsEnabled = scan != null;
            TexteBouton(bModifies, scan == null ? "Profils changés" : "Profils changés (" + scan.Modifies.Count + ")");
        }

        static void TexteBouton(Button b, string texte)
        {
            var sp = b.Content as StackPanel;
            if (sp != null && sp.Children.Count >= 2 && sp.Children[1] is TextBlock) ((TextBlock)sp.Children[1]).Text = L.T(texte);
            else b.Content = texte;
        }

        // ----- En-tête : le profil choisi, ses programmes et ce qu'on peut en faire -----
        UIElement Entete()
        {
            var c = U.Carte(new Thickness(0, 0, 0, 4), new Thickness(18, 14, 16, 14));
            var sp = new StackPanel();
            var g = U.Grille("*", "Auto");
            var gauche = new StackPanel();
            titreProfil = U.Gras("", Coul.Texte, Police.Carte);
            titreProfil.TextTrimming = TextTrimming.CharacterEllipsis;
            infoProfil = U.Texte("", Coul.Sous, Police.Corps, new Thickness(0, 3, 0, 0));
            infoProfil.TextWrapping = TextWrapping.Wrap;
            gauche.Children.Add(titreProfil);
            gauche.Children.Add(infoProfil);
            U.Cellule(g, gauche, 0);
            var droite = U.Pile(Orientation.Horizontal);
            droite.VerticalAlignment = VerticalAlignment.Top;
            string groupe = "ProfilNv" + Guid.NewGuid().ToString("N");
            rbTous = Segment("Tous les jeux", groupe);
            rbProfil = Segment("Un profil…", groupe);
            rbTous.Click += delegate { if (profil != null) ChangerProfil(null); else MajEntete(); };
            rbProfil.Click += delegate
            {
                string p = PageNvidia.ChoisirProfil("Choisir un profil", "Cherche un jeu par son nom ou celui de son .exe.", true);
                if (p != null) ChangerProfil(p); else MajEntete();
            };
            droite.Children.Add(rbTous); droite.Children.Add(rbProfil);
            U.Cellule(g, droite, 1);
            sp.Children.Add(g);
            programmes = new WrapPanel();
            programmes.Margin = new Thickness(0, 10, 0, 0);
            sp.Children.Add(programmes);
            actionsProfil = U.Pile(Orientation.Horizontal);
            actionsProfil.Margin = new Thickness(0, 12, 0, 0);
            sp.Children.Add(actionsProfil);
            c.Child = sp;
            MajEntete();
            return c;
        }

        void MajEntete()
        {
            if (titreProfil == null) return;
            NvProfil info = null;
            List<NvAppli> applis = new List<NvAppli>();
            try { info = Nv.InfoProfil(profil); if (!EstGlobal) applis = Nv.Applis(profil); }
            catch (Exception e) { Programme.Trace("Nvidia avancé, profil : " + e.Message); }
            titreProfil.Text = L.T(EstGlobal ? "Tous les jeux" : profil);
            infoProfil.Text = L.T(EstGlobal
                ? "Profil global du pilote (« " + nomGlobal + " »). Ce qui est posé ici vaut pour tous les jeux, sauf si leur profil dit autre chose."
                : (info != null && info.Predefini ? "Profil prévu par Nvidia" : "Profil créé par toi") + "  ·  " + U.Pluriel(applis.Count, "programme", "programmes")
                  + ". Le reste suit « tous les jeux ».");
            rbTous.IsChecked = EstGlobal; rbProfil.IsChecked = !EstGlobal;
            rbProfil.Content = L.T(EstGlobal ? "Un profil…" : "Changer de profil…");

            programmes.Children.Clear();
            programmes.Visibility = EstGlobal ? Visibility.Collapsed : Visibility.Visible;
            foreach (var a in applis.Take(40))
            {
                var app = a;
                var b = new Border();
                b.CornerRadius = new CornerRadius(6);
                b.Background = Coul.P(Coul.Surface);
                b.BorderBrush = Coul.P(Coul.Bord);
                b.BorderThickness = new Thickness(1);
                b.Padding = new Thickness(10, 2, 2, 2);
                b.Margin = new Thickness(0, 0, 6, 6);
                var ligne = U.Pile(Orientation.Horizontal);
                var t = U.Texte(a.Exe + (string.IsNullOrEmpty(a.NomAffiche) || a.NomAffiche == a.Exe ? "" : "  (" + a.NomAffiche + ")"), Coul.Texte, Police.Petit);
                t.VerticalAlignment = VerticalAlignment.Center;
                ligne.Children.Add(t);
                var x = U.BoutonIcone("E711", "Retirer " + a.Exe + " de ce profil", delegate { RetirerProgramme(app); });
                x.Width = 28; x.Height = 28; x.FontSize = 10; x.Margin = new Thickness(4, 0, 0, 0);
                ligne.Children.Add(x);
                b.Child = ligne;
                b.ToolTip = (a.Predefinie ? "Ajouté par Nvidia" : "Ajouté par toi") + (string.IsNullOrEmpty(a.Dossier) ? "" : "\nSeulement dans le dossier : " + a.Dossier)
                            + (string.IsNullOrEmpty(a.LigneCommande) ? "" : "\nLigne de commande : " + a.LigneCommande) + (string.IsNullOrEmpty(a.Lanceur) ? "" : "\nLanceur : " + a.Lanceur);
                programmes.Children.Add(b);
            }
            if (applis.Count > 40) programmes.Children.Add(U.Texte("… et " + (applis.Count - 40) + " autres", Coul.Discret, Police.Petit, new Thickness(4, 6, 0, 0)));

            actionsProfil.Children.Clear();
            if (!EstGlobal) actionsProfil.Children.Add(BoutonAction("Ajouter un programme…", "E710", AjouterProgramme));
            actionsProfil.Children.Add(BoutonAction("Nouveau profil…", "E8F4", NouveauProfil));
            bModifies = BoutonAction("Profils changés", "E81C", VoirModifies);
            actionsProfil.Children.Add(bModifies);
            actionsProfil.Children.Add(BoutonAction(EstGlobal ? "Remettre tous les jeux comme Nvidia" : "Remettre ce profil comme Nvidia", "E777", RemettreProfil));
            if (!EstGlobal && info != null && !info.Predefini)
            {
                var sup = U.Bouton("Supprimer ce profil", SupprimerProfil, "BoutonDanger", "E74D");
                sup.Margin = new Thickness(0, 0, 8, 0);
                actionsProfil.Children.Add(sup);
            }
            MajModifies();
            MajCompteur();
        }

        static Button BoutonAction(string texte, string glyphe, Action clic)
        {
            var b = U.Bouton(texte, clic, null, glyphe);
            b.Margin = new Thickness(0, 0, 8, 0);
            return b;
        }

        // ----- Changer, remettre un réglage -----
        bool Avertir()
        {
            if (averti) return true;
            if (!PageNvidia.Confirmer("Changer un réglage du pilote ?",
                "Ces réglages viennent tout droit du pilote Nvidia, comme dans Profile Inspector. Certains peuvent faire planter un jeu ou abîmer l'image.\n\n"
                + "Avant ton premier changement, Tweakium fait une sauvegarde complète de tes profils dans C:\\ProgramData\\Tweakium\\Nvidia : le bouton « Restaurer une sauvegarde » remet tout comme avant.",
                "A", "Continuer")) return false;
            averti = true;
            return true;
        }

        public void Choisir(ElemNvReglage e, int i)
        {
            if (i < 0 || i >= e.Choix.Count) return;
            var c = e.Choix[i];
            if (!Avertir()) { e.Actualiser(); return; }
            object v = c.Valeur;
            if (c.Special == 1) { v = Demander(e); if (v == null) { e.Actualiser(); return; } }
            else if (c.Special == 2)
            {
                uint depart = e.V != null && e.V.Valeur is uint ? (uint)e.V.Valeur : (e.M.Defaut is uint ? (uint)e.M.Defaut : 0);
                uint? b = BitABit(e.M.Nom, depart);
                if (b == null) { e.Actualiser(); return; }
                v = b.Value;
            }
            string libelle = c.Special == 0 ? c.Libelle : Nv.Afficher(e.Type, v);
            Ecrire(e, e.Type, v, libelle);
        }

        void Ecrire(ElemNvReglage e, uint type, object v, string libelle)
        {
            var avant = e.V;
            uint id = e.M.Id;
            try
            {
                if (!Programme.Simulation) Nv.SauvegardeAuto();
                Nv.Ecrire(profil, id, type, v, true);
            }
            catch (Exception x) { Toast.Montrer(e.M.Nom + " : " + x.Message, null, Couleur, false); e.Actualiser(); return; }
            Relire(id);
            NoterChangement();
            Toast.Montrer(e.M.Nom + " : " + libelle + (Programme.Simulation ? " (simulation)." : "."), delegate
            {
                try
                {
                    if (avant != null && avant.Lieu == 0 && !avant.ActuellePredefinie) Nv.Ecrire(profil, id, avant.Type, avant.Valeur, true);
                    else Nv.Effacer(profil, id);
                }
                catch (Exception x) { Programme.Trace("Annuler : " + x.Message); }
                Relire(id);
            }, Couleur, true);
        }

        public void Remettre(ElemNvReglage e)
        {
            uint id = e.M.Id;
            try { if (!Programme.Simulation) Nv.SauvegardeAuto(); Nv.Effacer(profil, id); }
            catch (Exception x) { Toast.Montrer(e.M.Nom + " : " + x.Message, null, Couleur, false); return; }
            Relire(id);
            Toast.Montrer(e.M.Nom + " : remis comme Nvidia l'a prévu" + (Programme.Simulation ? " (simulation)." : "."), null, Couleur, true);
        }

        void Relire(uint id)
        {
            NvValeur v = null;
            try { v = Nv.Lire(profil, id); } catch { }
            var d = new Dictionary<uint, NvValeur>(dansProfil);
            if (v != null && v.Lieu == 0) d[id] = v; else d.Remove(id);
            dansProfil = d;
            lock (lus) lus.Remove(id);
            ElemNvReglage e;
            if (lignes.TryGetValue(id, out e)) e.ActualiserSiConstruit();
            MajCompteur();
        }

        void NoterChangement()
        {
            if (scan == null) return;
            string nom = EstGlobal ? nomGlobal : profil;
            if (!scan.Modifies.Contains(nom)) { scan.Modifies.Add(nom); MajModifies(); }
        }

        // Valeur tapée à la main : nombre (0x… ou décimal), texte, ou octets en hexadécimal.
        object Demander(ElemNvReglage e)
        {
            uint t = e.Type;
            object actuelle = e.V != null ? e.V.Valeur : e.M.Defaut;
            string defaut = actuelle == null ? "" : t == Nv.DWORD ? "0x" + Convert.ToUInt32(actuelle).ToString("X8") : t == Nv.QWORD ? "0x" + Convert.ToUInt64(actuelle).ToString("X16")
                : t == Nv.BINAIRE ? BitConverter.ToString(actuelle as byte[] ?? new byte[0]).Replace("-", " ") : Convert.ToString(actuelle, CultureInfo.InvariantCulture);
            string question = t == Nv.DWORD || t == Nv.QWORD ? "Nouvelle valeur, en hexadécimal (0x…) ou en décimal :"
                : t == Nv.BINAIRE ? "Nouvelle valeur, en octets hexadécimaux séparés par des espaces (ex. 01 00 FF) :" : "Nouveau texte :";
            string s = U.Saisie(e.M.Nom, question, defaut);
            if (s == null) return null;
            s = s.Trim();
            try
            {
                if (t == Nv.DWORD || t == Nv.QWORD)
                {
                    ulong v = s.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                        ? ulong.Parse(s.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture)
                        : ulong.Parse(s, NumberStyles.Integer, CultureInfo.InvariantCulture);
                    if (t == Nv.DWORD) { if (v > uint.MaxValue) throw new FormatException(); return (uint)v; }
                    return v;
                }
                if (t == Nv.BINAIRE)
                    return s.Split(new[] { ' ', '-', ',' }, StringSplitOptions.RemoveEmptyEntries).Select(x => byte.Parse(x, NumberStyles.HexNumber, CultureInfo.InvariantCulture)).ToArray();
                if (t == Nv.FLOTTANT) return float.Parse(s.Replace(',', '.'), CultureInfo.InvariantCulture);
                return s;
            }
            catch
            {
                Toast.Montrer("« " + s + " » n'est pas une valeur valable pour ce réglage.", null, Couleur, false);
                return null;
            }
        }

        // Fenêtre « bit à bit » : 32 cases, la valeur suit.
        static uint? BitABit(string titre, uint depart)
        {
            var w = U.NouvelleFenetre(titre, 600);
            uint valeur = depart;
            var sp = new StackPanel();
            sp.Margin = new Thickness(22, 18, 22, 18);
            sp.Children.Add(U.Gras(titre, Coul.Texte, Police.Carte));
            sp.Children.Add(U.Texte("Coche les bits à mettre à 1. Le bit 0 est à droite.", Coul.Sous, Police.Corps, new Thickness(0, 6, 0, 12)));
            var cases = new CheckBox[32];
            var tb = new TextBox();
            bool maj = false;
            Action versTexte = delegate { maj = true; tb.Text = "0x" + valeur.ToString("X8"); maj = false; };
            var grille = new UniformGrid();
            grille.Columns = 8;
            for (int b = 31; b >= 0; b--)
            {
                int bit = b;
                var cb = new CheckBox();
                var st = U.Style("Case");
                if (st != null) cb.Style = st;
                cb.Content = bit.ToString();
                cb.Margin = new Thickness(0, 3, 0, 3);
                cb.IsChecked = (valeur & (1u << bit)) != 0;
                cb.Click += delegate
                {
                    if (cb.IsChecked == true) valeur |= 1u << bit; else valeur &= ~(1u << bit);
                    versTexte();
                };
                cases[bit] = cb;
                grille.Children.Add(cb);
            }
            sp.Children.Add(grille);
            tb.Margin = new Thickness(0, 14, 0, 0);
            tb.Padding = new Thickness(8, 6, 8, 6);
            tb.Background = Coul.P(Coul.Surface);
            tb.Foreground = Coul.P(Coul.Texte);
            tb.BorderBrush = Coul.P(Coul.Bord);
            tb.CaretBrush = Coul.P(Coul.Texte);
            tb.FontFamily = new FontFamily("Consolas");
            tb.TextChanged += delegate
            {
                if (maj) return;
                string s = tb.Text.Trim();
                uint v;
                bool ok = s.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                    ? uint.TryParse(s.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v)
                    : uint.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v);
                if (!ok) return;
                valeur = v;
                for (int b = 0; b < 32; b++) cases[b].IsChecked = (valeur & (1u << b)) != 0;
            };
            versTexte();
            sp.Children.Add(tb);
            var bas = U.Pile(Orientation.Horizontal);
            bas.HorizontalAlignment = HorizontalAlignment.Right;
            bas.Margin = new Thickness(0, 16, 0, 0);
            bas.Children.Add(U.Bouton("Annuler", delegate { w.DialogResult = false; }, null, "E711"));
            var ok2 = U.Bouton("Appliquer", delegate { w.DialogResult = true; }, "BoutonAccent", "E73E");
            ok2.IsDefault = true;
            ok2.Margin = new Thickness(8, 0, 0, 0);
            bas.Children.Add(ok2);
            sp.Children.Add(bas);
            w.Content = sp;
            return w.ShowDialog() == true ? (uint?)valeur : null;
        }

        // ----- Programmes du profil -----
        void AjouterProgramme()
        {
            var d = new Microsoft.Win32.OpenFileDialog();
            d.Title = "Choisis le .exe à ajouter au profil « " + profil + " »";
            d.Filter = "Programmes (*.exe)|*.exe";
            if (d.ShowDialog() != true) return;
            string exe = Path.GetFileName(d.FileName);
            try
            {
                string deja = Nv.ProfilDe(exe);
                if (deja == profil) { Toast.Montrer(exe + " est déjà dans ce profil.", null, Couleur, true); return; }
                if (deja != null)
                {
                    if (!PageNvidia.Confirmer("Déplacer " + exe + " ?", exe + " est dans le profil « " + deja + " ». Un programme ne peut être que dans un seul profil : il sera retiré de « " + deja + " » et ajouté à « " + profil + " ».", "A", "Déplacer")) return;
                    var ancien = Nv.Applis(deja).FirstOrDefault(a => string.Equals(a.Exe, exe, StringComparison.OrdinalIgnoreCase));
                    if (!Programme.Simulation) Nv.SauvegardeAuto();
                    if (ancien != null) Nv.RetirerAppli(deja, ancien);
                }
                else if (!Programme.Simulation) Nv.SauvegardeAuto();
                Nv.AjouterAppli(profil, exe);
                NoterChangement();
                Toast.Montrer(exe + " ajouté au profil « " + profil + " »" + (Programme.Simulation ? " (simulation)." : "."), null, Couleur, true);
            }
            catch (Exception x) { Toast.Montrer(x.Message, null, Couleur, false); }
            MajEntete();
        }

        void RetirerProgramme(NvAppli a)
        {
            if (a.Predefinie && !PageNvidia.Confirmer("Retirer " + a.Exe + " ?", "C'est Nvidia qui l'a mis dans ce profil. Sans lui, le jeu perd les réglages que Nvidia a prévus pour lui.", "A", "Retirer")) return;
            try
            {
                if (!Programme.Simulation) Nv.SauvegardeAuto();
                Nv.RetirerAppli(profil, a);
                NoterChangement();
                Toast.Montrer(a.Exe + " retiré du profil" + (Programme.Simulation ? " (simulation)." : "."), null, Couleur, true);
            }
            catch (Exception x) { Toast.Montrer(x.Message, null, Couleur, false); }
            MajEntete();
        }

        // ----- Profils -----
        void NouveauProfil()
        {
            string nom = U.Saisie("Nouveau profil", "Nom du profil (le nom du jeu, par exemple) :", "");
            if (nom == null) return;
            nom = nom.Trim();
            if (nom.Length == 0) return;
            try
            {
                if (Nv.ProfilExiste(nom)) { Toast.Montrer("Le profil « " + nom + " » existe déjà : je l'ouvre.", null, Couleur, true); ChangerProfil(nom); return; }
                if (!Programme.Simulation) Nv.SauvegardeAuto();
                Nv.CreerProfil(nom);
                if (scan != null && !scan.Modifies.Contains(nom)) scan.Modifies.Add(nom);
                Toast.Montrer("Profil « " + nom + " » créé. Ajoute-lui le .exe du jeu." + (Programme.Simulation ? " (simulation)" : ""), null, Couleur, true);
                ChangerProfil(nom);
            }
            catch (Exception x) { Toast.Montrer(x.Message, null, Couleur, false); }
        }

        void SupprimerProfil()
        {
            if (EstGlobal) return;
            if (!PageNvidia.Confirmer("Supprimer le profil « " + profil + " » ?", "Le profil, ses programmes et ses réglages disparaissent. Une sauvegarde complète est faite avant.", "C", "Supprimer")) return;
            try
            {
                if (!Programme.Simulation) Nv.SauvegardeAuto();
                Nv.SupprimerProfil(profil);
                if (scan != null) scan.Modifies.Remove(profil);
                Toast.Montrer("Profil « " + profil + " » supprimé" + (Programme.Simulation ? " (simulation)." : "."), null, Couleur, true);
                ChangerProfil(null);
            }
            catch (Exception x) { Toast.Montrer(x.Message, null, Couleur, false); }
        }

        void RemettreProfil()
        {
            string qui = EstGlobal ? "tous les jeux" : "« " + profil + " »";
            if (!PageNvidia.Confirmer("Remettre " + qui + " comme Nvidia ?", "Tous les réglages que tu as changés dans ce profil reviennent à ceux de Nvidia. Une sauvegarde complète est faite avant.", "A", "Remettre")) return;
            string p = profil, erreur = null;
            U.Fond(delegate
            {
                try { if (!Programme.Simulation) Nv.SauvegardeAuto(); Nv.RemettreProfil(p); }
                catch (Exception x) { erreur = x.Message; }
            }, delegate
            {
                Toast.Montrer(erreur ?? (qui.Substring(0, 1).ToUpper() + qui.Substring(1) + " : remis comme Nvidia" + (Programme.Simulation ? " (simulation)." : ".")), null, Couleur, erreur == null);
                Recharger(true);
            });
        }

        void VoirModifies()
        {
            if (scan == null) return;
            var noms = scan.Modifies.OrderBy(n => n == nomGlobal ? "" : n, StringComparer.CurrentCultureIgnoreCase).ToList();
            var w = U.NouvelleFenetre("Profils changés", 560);
            w.MaxHeight = Math.Max(480, (U.Fenetre != null ? U.Fenetre.ActualHeight : 800) - 40);
            string choix = null;
            var racine = new Grid();
            U.Lignes(racine, "Auto", "*", "Auto");
            var haut = new StackPanel();
            haut.Margin = new Thickness(24, 20, 24, 12);
            haut.Children.Add(U.Gras("Profils changés", Coul.Texte, Police.Section));
            haut.Children.Add(U.Texte(noms.Count == 0 ? "Aucun profil n'a été changé ou créé : tout est comme Nvidia l'a prévu."
                : "Ceux où tu as changé un réglage, et ceux que tu as créés (" + U.Pluriel(scan.Total, "profil passé", "profils passés") + " en revue).", Coul.Sous, Police.Petit, new Thickness(0, 6, 0, 0)));
            U.Rang(racine, haut, 0);
            var defile = new ScrollViewer();
            defile.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            defile.Padding = new Thickness(24, 0, 18, 0);
            var liste = new StackPanel();
            foreach (string n in noms)
            {
                string nom = n;
                var b = U.Carte(new Thickness(0, 0, 0, 6), new Thickness(14, 9, 14, 9));
                b.Cursor = Cursors.Hand;
                b.Child = U.Gras(nom == nomGlobal ? "Tous les jeux  (« " + nom + " »)" : nom, Coul.Texte, Police.Nom);
                U.Survol(b);
                b.MouseLeftButtonUp += delegate { choix = nom; w.DialogResult = true; };
                liste.Children.Add(b);
            }
            defile.Content = liste;
            U.Rang(racine, defile, 1);
            var bas = U.Pile(Orientation.Horizontal);
            bas.HorizontalAlignment = HorizontalAlignment.Right;
            bas.Margin = new Thickness(24, 12, 24, 20);
            bas.Children.Add(U.Bouton("Fermer", delegate { w.DialogResult = false; }, null, "E711"));
            U.Rang(racine, bas, 2);
            w.Content = racine;
            if (w.ShowDialog() == true && choix != null) ChangerProfil(choix);
        }

        // ----- Fichiers : import / export .nip, sauvegarde complète -----
        void Importer()
        {
            var d = new Microsoft.Win32.OpenFileDialog();
            d.Title = "Fichier de profils Nvidia à importer";
            d.Filter = "Profils Nvidia Profile Inspector (*.nip)|*.nip|Tous les fichiers|*.*";
            if (d.ShowDialog() != true) return;
            string f = d.FileName;
            var noms = new List<string>();
            int nbReglages = 0;
            try
            {
                var doc = new XmlDocument();
                doc.Load(f);
                foreach (XmlNode p in doc.SelectNodes("/ArrayOfProfile/Profile"))
                {
                    var n = p.SelectSingleNode("ProfileName");
                    if (n != null && n.InnerText.Length > 0) noms.Add(n.InnerText);
                    nbReglages += p.SelectNodes("Settings/ProfileSetting").Count;
                }
            }
            catch (Exception x) { Toast.Montrer("Fichier illisible : " + x.Message, null, Couleur, false); return; }
            if (noms.Count == 0) { Toast.Montrer("Ce fichier ne contient aucun profil.", null, Couleur, false); return; }
            var c = new ContenuBoite();
            c.Titre = "Importer « " + Path.GetFileName(f) + " » ?";
            c.Intro = U.Pluriel(noms.Count, "profil", "profils") + ", " + U.Pluriel(nbReglages, "réglage", "réglages") + ". Les profils absents sont créés, leurs programmes ajoutés et leurs réglages posés. Une sauvegarde complète est faite avant.";
            c.Blocs.Add(new[] { "Profils", string.Join(", ", noms.Take(12).ToArray()) + (noms.Count > 12 ? "…" : "") });
            c.Niveau = "A"; c.Glyphe = Boite.GlypheNiveau("A"); c.Couleur = Coul.Niveau("A"); c.CouleurPrincipal = Coul.Niveau("A");
            c.Choix.Add(new Choix("Annuler", MessageBoxResult.No));
            c.Choix.Add(new Choix("Importer", MessageBoxResult.Yes) { Principal = true });
            c.SiFerme = MessageBoxResult.No;
            if (Boite.Montrer(c) != MessageBoxResult.Yes) return;
            string resume = null, erreur = null;
            U.Fond(delegate
            {
                try { if (!Programme.Simulation) Nv.SauvegardeAuto(); resume = Nv.ImporterNip(f); }
                catch (Exception x) { erreur = x.Message; }
            }, delegate
            {
                Toast.Montrer(erreur ?? (resume + (Programme.Simulation ? " (simulation)" : "")), null, Couleur, erreur == null);
                if (erreur == null && noms.Count == 1) ChangerProfil(noms[0] == nomGlobal ? null : noms[0]);
                Recharger(true);
            });
        }

        void Exporter()
        {
            var c = new ContenuBoite();
            c.Titre = "Exporter des profils";
            c.Intro = "Un fichier .nip, lisible par Profile Inspector et par Tweakium sur un autre PC.";
            c.Glyphe = "EDE1"; c.Couleur = Couleur;
            var sp = new StackPanel();
            string groupe = "ExportNv" + Guid.NewGuid().ToString("N");
            var r1 = Radio("Ce profil, seulement ce que tu as changé", groupe, true);
            var r2 = Radio("Ce profil, avec les réglages prévus par Nvidia", groupe, false);
            var r3 = Radio(scan == null ? "Tous les profils que tu as changés (recherche en cours…)" : "Tous les profils que tu as changés (" + scan.Modifies.Count + ")", groupe, false);
            r3.IsEnabled = scan != null && scan.Modifies.Count > 0;
            sp.Children.Add(r1); sp.Children.Add(r2); sp.Children.Add(r3);
            c.Extra = sp;
            c.Choix.Add(new Choix("Annuler", MessageBoxResult.No));
            c.Choix.Add(new Choix("Exporter…", MessageBoxResult.Yes) { Principal = true });
            c.CouleurPrincipal = Couleur;
            c.SiFerme = MessageBoxResult.No;
            if (Boite.Montrer(c) != MessageBoxResult.Yes) return;
            List<string> profils;
            bool predef = r2.IsChecked == true;
            string nomFichier;
            if (r3.IsChecked == true) { profils = scan.Modifies.ToList(); nomFichier = "profils-changes"; }
            else { profils = new List<string> { EstGlobal ? nomGlobal : profil }; nomFichier = EstGlobal ? "tous-les-jeux" : profil; }
            foreach (char x in Path.GetInvalidFileNameChars()) nomFichier = nomFichier.Replace(x, '_');
            var d = new Microsoft.Win32.SaveFileDialog();
            d.Title = "Enregistrer les profils";
            d.Filter = "Profils Nvidia (*.nip)|*.nip";
            d.FileName = nomFichier + ".nip";
            if (d.ShowDialog() != true) return;
            string f = d.FileName;
            int nb = 0; string erreur = null;
            U.Fond(delegate
            {
                try { nb = Nv.ExporterNip(profils, f, predef); }
                catch (Exception x) { erreur = x.Message; }
            }, delegate
            {
                Toast.Montrer(erreur ?? (U.Pluriel(profils.Count, "profil exporté", "profils exportés") + " (" + U.Pluriel(nb, "réglage", "réglages") + ") dans " + Path.GetFileName(f) + "."), null, Couleur, erreur == null);
            });
        }

        static RadioButton Radio(string texte, string groupe, bool coche)
        {
            var rb = new RadioButton();
            rb.GroupName = groupe;
            rb.Content = U.Texte(texte, Coul.Texte, Police.Corps);
            rb.IsChecked = coche;
            rb.Margin = new Thickness(0, 6, 0, 0);
            rb.Foreground = Coul.P(Coul.Texte);
            rb.VerticalContentAlignment = VerticalAlignment.Center;
            return rb;
        }

        void Sauvegarder()
        {
            var d = new Microsoft.Win32.SaveFileDialog();
            d.Title = "Sauvegarde complète des profils Nvidia";
            d.Filter = "Sauvegarde des profils Nvidia (*.nvidiaProfileBackup)|*.nvidiaProfileBackup";
            d.FileName = "profils-nvidia-" + DateTime.Now.ToString("yyyy-MM-dd") + ".nvidiaProfileBackup";
            if (d.ShowDialog() != true) return;
            string f = d.FileName, erreur = null;
            U.Fond(delegate { try { Nv.SauverDans(f); } catch (Exception x) { erreur = x.Message; } },
                delegate { Toast.Montrer(erreur ?? ("Tous les profils sont sauvegardés dans " + Path.GetFileName(f) + "."), null, Couleur, erreur == null); });
        }

        void Restaurer()
        {
            var d = new Microsoft.Win32.OpenFileDialog();
            d.Title = "Sauvegarde des profils Nvidia à remettre";
            d.Filter = "Sauvegarde des profils Nvidia (*.nvidiaProfileBackup)|*.nvidiaProfileBackup|Tous les fichiers|*.*";
            try { string dos = Path.Combine(Programme.Dossier, "Nvidia"); if (Directory.Exists(dos)) d.InitialDirectory = dos; } catch { }
            if (d.ShowDialog() != true) return;
            string f = d.FileName;
            if (!PageNvidia.Confirmer("Remettre cette sauvegarde ?", "Tous les profils Nvidia redeviennent comme dans « " + Path.GetFileName(f) + " ». Ce que tu as changé depuis est perdu (une sauvegarde de l'état actuel est faite avant).", "C", "Remettre")) return;
            string erreur = null;
            U.Fond(delegate
            {
                try { if (!Programme.Simulation) Nv.SauvegardeAuto(); Nv.ChargerDepuis(f); }
                catch (Exception x) { erreur = x.Message; }
            }, delegate
            {
                Toast.Montrer(erreur ?? ("Profils remis depuis " + Path.GetFileName(f) + (Programme.Simulation ? " (simulation)." : ".")), null, Couleur, erreur == null);
                Recharger(true);
            });
        }

        void ToutRemettre()
        {
            if (!PageNvidia.Confirmer("Tout remettre comme Nvidia ?", "Tous les profils redeviennent ceux du pilote : tes réglages, tes programmes ajoutés et tes profils créés disparaissent. Une sauvegarde complète est faite avant.", "C", "Tout remettre")) return;
            string erreur = null;
            U.Fond(delegate
            {
                try { if (!Programme.Simulation) Nv.SauvegardeAuto(); Nv.ToutRemettre(); }
                catch (Exception x) { erreur = x.Message; }
            }, delegate
            {
                Toast.Montrer(erreur ?? ("Tous les profils sont comme Nvidia les a prévus" + (Programme.Simulation ? " (simulation)." : ".")), null, Couleur, erreur == null);
                profil = null;
                Recharger(true);
            });
        }
    }
}
