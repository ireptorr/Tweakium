// Tweakium : page « Carte réseau ». Les réglages de l'onglet « Avancé » de la carte réseau (Gestionnaire de périphériques),
// lus et écrits directement dans le registre du pilote, puis la carte est relancée pour qu'elle les prenne.
// Remplace les scripts « Network Adapter Power Savings & Wake » et « Network IPv4 Only » d'Ultimate (une ligne par chose).
// Seuls les réglages que le pilote propose vraiment sont touchés. En simulation, rien n'est écrit ni relancé.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Tweakium
{
    // ----- Une carte réseau physique (Ethernet ou Wi-Fi), branchée et activée -----
    public class CarteReseau
    {
        public string Nom, Modele, Guid, Cle, Pilote;
        public bool Wifi, Connectee;
        public long Vitesse;   // bits par seconde (0 = inconnue)

        public string TexteVitesse
        {
            get
            {
                if (!Connectee || Vitesse <= 0) return "pas connectée";
                if (Vitesse >= 1000000000L) return "connectée à " + (Vitesse / 1000000000.0).ToString("0.#", CultureInfo.GetCultureInfo("fr-FR")) + " Gbit/s";
                return "connectée à " + (Vitesse / 1000000L) + " Mbit/s";
            }
        }
    }

    // ----- Un réglage du pilote (Ndi\params\<mot-clé>) : son nom, sa valeur d'origine, ses choix -----
    public class ParamPilote
    {
        public string Mot, Nom, Type, Defaut;
        public long Min = long.MinValue, Max = long.MaxValue, Pas = 1;
        public List<KeyValuePair<string, string>> Choix = new List<KeyValuePair<string, string>>();
        public bool EstNombre { get { return Choix.Count == 0; } }

        public bool Accepte(string v)
        {
            if (v == null) return false;
            if (Choix.Count > 0) return Choix.Any(c => c.Key == v);
            long n;
            return long.TryParse(v, out n) && n >= Min && n <= Max;
        }

        public string Libelle(string v)
        {
            if (v == null) return "?";
            foreach (var c in Choix) if (c.Key == v) return c.Value;
            return v;
        }
    }

    public enum GenreReseau { Pilote, Tampons, Nagle, Liaisons }

    // ----- Une ligne de la page -----
    public class LigneReseau
    {
        public string Nom, Desc, Niveau = "S", Section, Conseil, Pourquoi;
        public string Court;                    // une phrase courte sous le nom ; le texte complet est dans « Détails »
        public GenreReseau Genre;
        public string[] Mots = new string[0];   // mots-clés du pilote ; composants de la carte pour « Liaisons »
        public string Valeur = "0";             // valeur posée quand l'interrupteur est allumé (« min » : le plus petit choix)
        public bool Veille;                     // en plus : Windows n'a plus le droit d'éteindre la carte (PnPCapabilities = 24)
        public bool Recommande;                 // pris par « Réglages conseillés pour jouer »
        public bool WifiSeul;

        public LigneReseau(string section, GenreReseau genre, string nom, string desc) { Section = section; Genre = genre; Nom = nom; Desc = desc; }
        public LigneReseau M(params string[] mots) { Mots = mots; return this; }
        public LigneReseau C(string conseil, string pourquoi) { Conseil = conseil; Pourquoi = pourquoi; return this; }
        public LigneReseau K(string court) { Court = court; return this; }
    }

    // État lu d'une ligne sur une carte.
    public class EtatReseau
    {
        public bool Possible, Actif;
        public string Raison;                                   // pourquoi la ligne n'est pas disponible
        public List<string> Details = new List<string>();       // « Nom du pilote : valeur », pour « Sur ta carte : … »
    }

    public static class Reseau
    {
        public const string Classe = @"HKLM:\SYSTEM\CurrentControlSet\Control\Class\{4d36e972-e325-11ce-bfc1-08002be10318}";
        const string Interfaces = @"HKLM:\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\";
        const long TamponsVoulus = 4096;   // plafond des mémoires de réception et d'envoi (le pilote donne souvent 2048 au plus)

        public const string SecEnergie = "Économies d'énergie", SecLatence = "Latence en jeu", SecWifi = "Wi-Fi", SecComposants = "Composants de la carte";

        static List<LigneReseau> lignes;
        public static List<LigneReseau> Lignes { get { if (lignes == null) lignes = Creer(); return lignes; } }

        static List<LigneReseau> Creer()
        {
            var l = new List<LigneReseau>();
            // Économies d'énergie : ce que faisait « Network Adapter Power Savings & Wake » d'Ultimate, mot-clé par mot-clé,
            // seulement ceux que ton pilote connaît (les noms changent d'une marque à l'autre : Intel, Realtek, Killer…).
            l.Add(new LigneReseau(SecEnergie, GenreReseau.Pilote, "Couper les économies d'énergie de la carte",
                "Quand le réseau est calme, la carte baisse sa consommation et Windows peut même l'éteindre. Au paquet suivant, elle doit se réveiller : de petits retards, et chez certaines box ou certains switchs, des micro-coupures.")
                .M("*EEE", "EEELinkAdvertisement", "AdvancedEEE", "EnableGreenEthernet", "PowerSavingMode", "GigaLite", "ULPMode", "SipsEnabled", "AutoPowerSaveModeEnabled", "*SelectiveSuspend")
                .K("Moins de micro-coupures et de pics de ping.")
                .C("Activé sur un PC fixe", "Ça n'économise presque rien, et « Ethernet économe en énergie » (EEE) est connu pour faire sauter le ping avec certaines box. Sur un portable qui joue souvent sur batterie, laisse-le éteint.")
                .Avec(x => { x.Veille = true; x.Recommande = true; }));
            l.Add(new LigneReseau(SecEnergie, GenreReseau.Pilote, "Empêcher le réseau d'allumer le PC",
                "Un paquet reçu par la carte peut sortir le PC de la veille, ou l'allumer quand il est éteint (Wake-on-LAN). C'est souvent pour ça qu'un PC se réveille tout seul la nuit.")
                .M("*WakeOnMagicPacket", "*WakeOnPattern", "WakeOnLink", "S5WakeOnLan", "*ModernStandbyWoLMagicPacket", "EnablePME")
                .K("Le PC ne se réveille plus tout seul la nuit.")
                .C("Activé, sauf si tu allumes ton PC à distance", "Le PC ne se réveille plus pour rien. Si tu utilises le démarrage à distance, laisse-le éteint.")
                .Avec(x => x.Recommande = true));

            // Latence : les réglages des guides de jeu qui ont un vrai effet (petit), et pas les placebos.
            l.Add(new LigneReseau(SecLatence, GenreReseau.Pilote, "Couper le contrôle de flux",
                "Quand elle est débordée, la box (ou la carte) peut demander à l'autre de faire une pause dans ses envois. Ces pauses retardent aussi les paquets du jeu.")
                .M("*FlowControl")
                .K("Les pauses de la box ne retardent plus le jeu.")
                .C("Activé", "Chez soi, ces pauses font plus de mal que de bien. Le gain est petit mais sans risque.")
                .Avec(x => x.Recommande = true));
            l.Add(new LigneReseau(SecLatence, GenreReseau.Tampons, "Agrandir les mémoires de réception et d'envoi",
                "La carte range les paquets dans de petites cases en attendant que Windows les lise. Quand il n'y en a pas assez (pendant un téléchargement, par exemple), des paquets sont perdus et doivent être renvoyés.")
                .M("*ReceiveBuffers", "*TransmitBuffers")
                .K("Moins de paquets perdus quand la connexion est chargée.")
                .C("Activé", "Moins de paquets perdus quand la connexion est chargée. Ça ne coûte que quelques mégaoctets de mémoire.")
                .Avec(x => x.Recommande = true));
            l.Add(new LigneReseau(SecLatence, GenreReseau.Pilote, "Couper le découpage des gros envois par la carte",
                "Pour envoyer un fichier, Windows passe de gros blocs à la carte, qui les découpe elle-même (Large Send Offload). Ça part en rafales qui peuvent doubler les petits paquets du jeu, et certains pilotes le gèrent mal.")
                .M("*LsoV2IPv4", "*LsoV2IPv6", "*LsoV1IPv4")
                .K("Les gros envois ne bousculent plus les paquets du jeu.")
                .C("Activé", "Utile surtout si tu envoies des fichiers ou si tu streames en jouant. Le processeur fait le découpage à la place de la carte : rien de visible sur un PC récent.")
                .Avec(x => x.Recommande = true));
            l.Add(new LigneReseau(SecLatence, GenreReseau.Pilote, "Couper la modération des interruptions",
                "Pour ménager le processeur, la carte attend d'avoir reçu quelques paquets avant de le prévenir. Coupée, chaque paquet est traité tout de suite.")
                .M("*InterruptModeration")
                .K("Chaque paquet traité tout de suite, au prix d'un peu de processeur.")
                .C("À essayer si ton processeur a de la marge", "Le gain est réel mais minuscule (moins d'un millième de seconde par paquet). Pendant un gros téléchargement, le processeur est beaucoup plus sollicité.")
                .Avec(x => x.Niveau = "A"));
            l.Add(new LigneReseau(SecLatence, GenreReseau.Nagle, "Répondre sans attendre (Nagle)",
                "Windows regroupe les petits envois et attend un peu avant de confirmer ce qu'il reçoit, pour économiser des paquets. Ici, il envoie et répond tout de suite. Pris en compte au prochain démarrage du PC.")
                .K("N'aide que les vieux jeux en ligne (TCP).")
                .C("Facultatif", "Ça n'aide que les jeux qui passent par TCP (de vieux jeux en ligne, certains MMO). Les jeux récents utilisent UDP et le règlent déjà eux-mêmes."));

            // Wi-Fi : seulement pour une carte Wi-Fi, et seulement si son pilote propose le réglage.
            l.Add(new LigneReseau(SecWifi, GenreReseau.Pilote, "Wi-Fi : chercher moins souvent une autre borne",
                "La carte cherche régulièrement une borne Wi-Fi plus forte. Pendant chaque recherche, le ping fait un pic.")
                .M("RoamAggressiveness", "RoamingAggressiveness")
                .K("Moins de pics de ping sur un PC qui ne bouge pas.")
                .C("Activé sur un PC qui ne bouge pas", "Le PC ne change jamais de pièce : il n'a pas besoin de chercher une autre borne.")
                .Avec(x => { x.Valeur = "min"; x.WifiSeul = true; x.Recommande = true; }));
            l.Add(new LigneReseau(SecWifi, GenreReseau.Pilote, "Wi-Fi : livrer les paquets sans les regrouper",
                "Pour économiser la batterie, la carte peut retenir certains paquets et les livrer par lots.")
                .M("*PacketCoalescing")
                .K("Les paquets arrivent tout de suite, pour un peu de batterie.")
                .C("Activé", "Les paquets arrivent dès qu'ils sont là. Ça ne coûte qu'un peu de batterie sur un portable.")
                .Avec(x => { x.WifiSeul = true; x.Recommande = true; }));

            // Composants de la carte : ce que faisait « Network IPv4 Only » d'Ultimate (IPv6 a sa ligne dans Confidentialité et réseau).
            l.Add(new LigneReseau(SecComposants, GenreReseau.Liaisons, "Couper la découverte d'appareils (LLDP, LLTD)",
                "Ces protocoles servent à dessiner le plan du réseau et à repérer les appareils voisins. Le partage de fichiers et Internet marchent sans eux.")
                .M("ms_lldp", "ms_lltdio", "ms_rspndr")
                .K("Ménage seulement : aucun effet sur les jeux.")
                .C("Facultatif", "Ménage seulement : aucun effet sur les jeux."));
            l.Add(new LigneReseau(SecComposants, GenreReseau.Liaisons, "Couper le planificateur de paquets QoS",
                "Il applique les règles de priorité réseau de Windows, presque jamais utilisées chez soi.")
                .M("ms_pacer")
                .K("Aucun gain mesuré : mieux vaut le laisser.")
                .C("Laisse-le", "Aucun gain mesuré, et certains logiciels qui donnent la priorité au jeu ont besoin de lui.")
                .Avec(x => x.Niveau = "A"));
            l.Add(new LigneReseau(SecComposants, GenreReseau.Liaisons, "Couper le partage des dossiers de ce PC",
                "Les autres appareils de la maison ne peuvent plus ouvrir les dossiers ni l'imprimante partagés par ce PC.")
                .M("ms_server")
                .K("Seulement si ce PC ne partage rien.")
                .C("Seulement si tu ne partages rien", "Aucun gain en jeu.")
                .Avec(x => x.Niveau = "A"));
            l.Add(new LigneReseau(SecComposants, GenreReseau.Liaisons, "Couper l'accès aux dossiers partagés",
                "Ce PC ne peut plus ouvrir un NAS (disque dur réseau) ni le dossier partagé d'un autre PC.")
                .M("ms_msclient")
                .K("Seulement sans NAS ni dossier partagé.")
                .C("Seulement sans NAS ni dossier partagé", "Aucun gain en jeu.")
                .Avec(x => x.Niveau = "A"));
            return l;
        }

        static LigneReseau Avec(this LigneReseau l, Action<LigneReseau> a) { a(l); return l; }

        // ----- Lecture -----
        static string Texte(object o)
        {
            if (o == null) return null;
            string s = (o is string[]) ? string.Join(",", (string[])o) : Convert.ToString(o, CultureInfo.InvariantCulture);
            if (s == null) return null;
            s = s.Trim();
            // Texte indirect d'un .inf (« @oem19.inf,%nom%;Texte ») : on garde le texte.
            if (s.StartsWith("@") && s.IndexOf(';') > 0) s = s.Substring(s.LastIndexOf(';') + 1).Trim();
            return s;
        }
        static long Nombre(object o, long defaut)
        {
            if (o is int) return (int)o;
            if (o is long) return (long)o;
            long n;
            return long.TryParse(Texte(o) ?? "", NumberStyles.Integer, CultureInfo.InvariantCulture, out n) ? n : defaut;
        }

        // Cartes Ethernet et Wi-Fi physiques, branchées et activées (pas les cartes virtuelles, VPN ou Bluetooth).
        public static List<CarteReseau> Lister()
        {
            var res = new List<CarteReseau>();
            var presentes = new Dictionary<string, NetworkInterface>(StringComparer.OrdinalIgnoreCase);
            try { foreach (var ni in NetworkInterface.GetAllNetworkInterfaces()) presentes[ni.Id] = ni; } catch (Exception e) { Programme.Trace("Cartes réseau : " + e.Message); }
            using (var k = Reg.Ouvrir(Classe))
            {
                if (k == null) return res;
                foreach (string sous in k.GetSubKeyNames())
                {
                    if (sous.Length != 4 || !sous.All(char.IsDigit)) continue;
                    try
                    {
                        using (var c = k.OpenSubKey(sous))
                        {
                            if (c == null) continue;
                            string guid = Texte(c.GetValue("NetCfgInstanceId"));
                            if (string.IsNullOrEmpty(guid)) continue;
                            if ((Nombre(c.GetValue("Characteristics"), 0) & 0x4) == 0) continue;   // NCF_PHYSICAL : une vraie carte
                            long media = Nombre(c.GetValue("*PhysicalMediaType"), -1), type = Nombre(c.GetValue("*IfType"), -1);
                            bool wifi = media == 9 || media == 1 || type == 71;
                            bool ethernet = media == 14 || (media <= 0 && type == 6);
                            if (!wifi && !ethernet) continue;   // Bluetooth, modem…
                            NetworkInterface ni;
                            if (!presentes.TryGetValue(guid, out ni)) continue;   // débranchée ou désactivée
                            var carte = new CarteReseau();
                            carte.Guid = guid;
                            carte.Cle = Classe + "\\" + sous;
                            carte.Nom = ni.Name;
                            carte.Modele = Texte(c.GetValue("DriverDesc")) ?? ni.Description;
                            string fab = Texte(c.GetValue("ProviderName")), ver = Texte(c.GetValue("DriverVersion"));
                            carte.Pilote = ((fab ?? "") + " " + (ver ?? "")).Trim();
                            carte.Wifi = wifi;
                            carte.Connectee = ni.OperationalStatus == OperationalStatus.Up;
                            try { carte.Vitesse = ni.Speed; } catch { }
                            res.Add(carte);
                        }
                    }
                    catch (Exception e) { Programme.Trace("Carte réseau " + sous + " : " + e.Message); }
                }
            }
            // Connectées d'abord, Ethernet avant Wi-Fi.
            return res.OrderBy(c => c.Connectee ? 0 : 1).ThenBy(c => c.Wifi ? 1 : 0).ThenBy(c => c.Nom).ToList();
        }

        // Les réglages que le pilote propose (onglet « Avancé »).
        public static Dictionary<string, ParamPilote> Params(CarteReseau c)
        {
            var d = new Dictionary<string, ParamPilote>(StringComparer.OrdinalIgnoreCase);
            using (var k = Reg.Ouvrir(c.Cle + @"\Ndi\params"))
            {
                if (k == null) return d;
                foreach (string mot in k.GetSubKeyNames())
                {
                    try
                    {
                        using (var p = k.OpenSubKey(mot))
                        {
                            if (p == null) continue;
                            var pp = new ParamPilote();
                            pp.Mot = mot;
                            pp.Nom = Texte(p.GetValue("ParamDesc")) ?? mot;
                            pp.Type = (Texte(p.GetValue("type")) ?? "").ToLowerInvariant();
                            pp.Defaut = Texte(p.GetValue("default"));
                            pp.Min = Nombre(p.GetValue("min"), long.MinValue);
                            pp.Max = Nombre(p.GetValue("max"), long.MaxValue);
                            pp.Pas = Math.Max(1, Nombre(p.GetValue("step"), 1));
                            using (var en = p.OpenSubKey("enum"))
                                if (en != null)
                                    foreach (string v in en.GetValueNames())
                                        if (v.Length > 0) pp.Choix.Add(new KeyValuePair<string, string>(v, Texte(en.GetValue(v)) ?? v));
                            d[mot] = pp;
                        }
                    }
                    catch { }
                }
            }
            return d;
        }

        // Valeur actuelle d'un mot-clé (celle d'origine du pilote si rien n'est écrit).
        public static string Actuelle(CarteReseau c, ParamPilote p)
        {
            string v = Texte(Reg.Valeur(c.Cle, p.Mot));
            return string.IsNullOrEmpty(v) ? p.Defaut : v;
        }

        static string Voulue(LigneReseau l, ParamPilote p)
        {
            if (l.Genre == GenreReseau.Tampons)
            {
                if (!p.EstNombre || p.Max == long.MaxValue) return null;
                long v = Math.Min(p.Max, TamponsVoulus);
                if (p.Min != long.MinValue && p.Pas > 1) v = p.Min + (v - p.Min) / p.Pas * p.Pas;
                return v.ToString(CultureInfo.InvariantCulture);
            }
            if (l.Valeur == "min")
            {
                long mini = long.MaxValue; string cle = null;
                foreach (var ch in p.Choix) { long n; if (long.TryParse(ch.Key, out n) && n < mini) { mini = n; cle = ch.Key; } }
                return cle;
            }
            return p.Accepte(l.Valeur) ? l.Valeur : null;
        }

        static bool Egal(string a, string b)
        {
            long x, y;
            if (long.TryParse(a, out x) && long.TryParse(b, out y)) return x == y;
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        // Mots-clés de la ligne que le pilote propose vraiment, avec la valeur à poser.
        static List<KeyValuePair<ParamPilote, string>> Concernes(LigneReseau l, Dictionary<string, ParamPilote> ps)
        {
            var r = new List<KeyValuePair<ParamPilote, string>>();
            foreach (string m in l.Mots)
            {
                ParamPilote p;
                if (!ps.TryGetValue(m, out p)) continue;
                string v = Voulue(l, p);
                if (v != null) r.Add(new KeyValuePair<ParamPilote, string>(p, v));
            }
            return r;
        }

        public static bool VeilleCoupee(CarteReseau c)
        {
            long v = Nombre(Reg.Valeur(c.Cle, "PnPCapabilities"), 0);
            return (v & 0x18) == 0x18;
        }

        // liaisons : composant -> { « True »/« False », nom affiché } (null tant que pas lu).
        public static EtatReseau Lire(LigneReseau l, CarteReseau c, Dictionary<string, ParamPilote> ps, Dictionary<string, string[]> liaisons)
        {
            var e = new EtatReseau();
            if (l.WifiSeul && !c.Wifi) { e.Raison = "c'est un réglage des cartes Wi-Fi."; return e; }
            switch (l.Genre)
            {
                case GenreReseau.Pilote:
                case GenreReseau.Tampons:
                {
                    var cs = Concernes(l, ps);
                    bool tous = true;
                    foreach (var kv in cs)
                    {
                        string a = Actuelle(c, kv.Key);
                        if (!Egal(a, kv.Value)) tous = false;
                        string txt = kv.Key.Nom + " : " + kv.Key.Libelle(a);
                        if (l.Genre == GenreReseau.Tampons) txt += " (" + kv.Value + " au plus)";
                        e.Details.Add(txt);
                    }
                    if (l.Veille)
                    {
                        bool coupee = VeilleCoupee(c);
                        if (!coupee) tous = false;
                        e.Details.Add(L.T(coupee ? "Windows peut éteindre la carte : non" : "Windows peut éteindre la carte : oui"));
                    }
                    e.Possible = cs.Count > 0 || l.Veille;
                    if (!e.Possible) { e.Raison = "le pilote de ta carte (" + c.Modele + ") ne propose pas ce réglage."; return e; }
                    e.Actif = tous;
                    return e;
                }
                case GenreReseau.Nagle:
                {
                    string cle = Interfaces + c.Guid;
                    bool ack = Nombre(Reg.Valeur(cle, "TcpAckFrequency"), 0) == 1, nd = Nombre(Reg.Valeur(cle, "TCPNoDelay"), 0) == 1;
                    e.Possible = true;
                    e.Actif = ack && nd;
                    e.Details.Add(e.Actif ? "Windows répond tout de suite" : (ack || nd ? "à moitié réglé" : "Windows attend avant de répondre (réglage d'origine)"));
                    return e;
                }
                case GenreReseau.Liaisons:
                {
                    if (liaisons == null) { e.Possible = true; e.Raison = null; e.Details.Add("Lecture…"); return e; }
                    bool tous = true; int n = 0;
                    foreach (string m in l.Mots)
                    {
                        string[] b;
                        if (!liaisons.TryGetValue(m, out b)) continue;
                        n++;
                        bool active = string.Equals(b[0], "True", StringComparison.OrdinalIgnoreCase);
                        if (active) tous = false;
                        e.Details.Add(b[1] + " : " + (active ? "activé" : "désactivé"));
                    }
                    e.Possible = n > 0;
                    if (!e.Possible) { e.Raison = "ce composant n'est pas installé sur ta carte."; return e; }
                    e.Actif = tous;
                    return e;
                }
            }
            return e;
        }

        // ----- Écriture -----
        static void Poser(string cle, string nom, string valeur)
        {
            if (Programme.Simulation) { Journal.Ecrire("  (simulation) " + nom + " = " + valeur); return; }
            using (var k = Reg.Ouvrir(cle, true))
            {
                if (k == null) throw new Exception("Clé du pilote illisible (droits administrateur ?) : " + cle);
                RegistryValueKind sorte = RegistryValueKind.String;
                try { if (k.GetValue(nom) != null) sorte = k.GetValueKind(nom); } catch { }
                if (sorte == RegistryValueKind.DWord) k.SetValue(nom, (int)Nombre(valeur, 0), RegistryValueKind.DWord);
                else k.SetValue(nom, valeur, RegistryValueKind.String);
            }
        }

        static void PoserDword(string cle, string nom, int? valeur)
        {
            if (Programme.Simulation) { Journal.Ecrire("  (simulation) " + nom + " = " + (valeur.HasValue ? valeur.Value.ToString() : "retiré")); return; }
            using (var k = valeur.HasValue ? Reg.Creer(cle) : Reg.Ouvrir(cle, true))
            {
                if (k == null) { if (valeur.HasValue) throw new Exception("Clé illisible : " + cle); return; }
                if (valeur.HasValue) k.SetValue(nom, valeur.Value, RegistryValueKind.DWord);
                else k.DeleteValue(nom, false);
            }
        }

        // Allume (actif) ou éteint une ligne. Éteindre = remettre la valeur d'origine du pilote.
        // Renvoie true si la carte doit être relancée pour prendre le changement.
        public static bool Ecrire(LigneReseau l, CarteReseau c, Dictionary<string, ParamPilote> ps, bool actif)
        {
            Journal.Ecrire("Carte réseau (" + c.Nom + ") : « " + l.Nom + " » " + (actif ? "activé" : "remis comme à l'origine"));
            switch (l.Genre)
            {
                case GenreReseau.Pilote:
                case GenreReseau.Tampons:
                    foreach (var kv in Concernes(l, ps))
                    {
                        string v = actif ? kv.Value : kv.Key.Defaut;
                        if (v == null) continue;
                        Poser(c.Cle, kv.Key.Mot, v);
                    }
                    if (l.Veille) PoserDword(c.Cle, "PnPCapabilities", actif ? (int?)24 : null);
                    return true;
                case GenreReseau.Nagle:
                    PoserDword(Interfaces + c.Guid, "TcpAckFrequency", actif ? (int?)1 : null);
                    PoserDword(Interfaces + c.Guid, "TCPNoDelay", actif ? (int?)1 : null);
                    return false;
                case GenreReseau.Liaisons:
                {
                    string ids = string.Join(",", l.Mots);
                    if (Programme.Simulation) { Journal.Ecrire("  (simulation) " + (actif ? "Disable" : "Enable") + "-NetAdapterBinding " + ids); return false; }
                    Ps((actif ? "Disable" : "Enable") + "-NetAdapterBinding -Name " + Guillemets(c.Nom) + " -ComponentID " + ids + " -ErrorAction Stop");
                    return false;
                }
            }
            return false;
        }

        // Relance la carte pour qu'elle relise ses réglages (Internet coupe quelques secondes).
        public static void Relancer(CarteReseau c)
        {
            if (Programme.Simulation) { Journal.Ecrire("  (simulation) carte « " + c.Nom + " » relancée"); return; }
            Journal.Ecrire("Carte réseau : relance de « " + c.Nom + " » (Internet coupe quelques secondes)…");
            Ps("Get-NetAdapter -IncludeHidden | Where-Object { $_.InterfaceGuid -eq '" + c.Guid.Replace("'", "") + "' } | Restart-NetAdapter -Confirm:$false -ErrorAction Stop");
        }

        public static Dictionary<string, string[]> LireLiaisons(CarteReseau c)
        {
            var ids = Lignes.Where(l => l.Genre == GenreReseau.Liaisons).SelectMany(l => l.Mots).Distinct().ToArray();
            var d = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
            foreach (string s in Ps("Get-NetAdapterBinding -Name " + Guillemets(c.Nom) + " -ComponentID " + string.Join(",", ids)
                                    + " -ErrorAction SilentlyContinue | ForEach-Object { $_.ComponentID + '|' + $_.Enabled + '|' + $_.DisplayName }"))
            {
                var p = s.Split(new[] { '|' }, 3);
                if (p.Length == 3) d[p[0]] = new[] { p[1], p[2] };
            }
            return d;
        }

        static string Guillemets(string s) { return "'" + (s ?? "").Replace("'", "''") + "'"; }

        // Petit PowerShell sans fenêtre (module NetAdapter), dans le fil d'arrière-plan qui l'appelle.
        static List<string> Ps(string script)
        {
            var res = new List<string>();
            var iss = System.Management.Automation.Runspaces.InitialSessionState.CreateDefault2();
            iss.ExecutionPolicy = Microsoft.PowerShell.ExecutionPolicy.Bypass;
            using (var rs = System.Management.Automation.Runspaces.RunspaceFactory.CreateRunspace(iss))
            {
                rs.Open();
                using (var ps = System.Management.Automation.PowerShell.Create())
                {
                    ps.Runspace = rs;
                    ps.AddScript(script);
                    foreach (var r in ps.Invoke()) if (r != null) res.Add(r.ToString());
                    if (ps.HadErrors && ps.Streams.Error.Count > 0 && script.Contains("-ErrorAction Stop"))
                        throw new Exception(ps.Streams.Error[0].ToString());
                }
            }
            return res;
        }
    }

    // ----- La page -----
    public class PageReseau : Page
    {
        static string carteChoisie;   // Guid de la carte montrée
        StackPanel zone;
        List<CarteReseau> cartes = new List<CarteReseau>();
        CarteReseau carte;
        Dictionary<string, ParamPilote> ps = new Dictionary<string, ParamPilote>(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, string[]> liaisons;
        readonly Dictionary<LigneReseau, Action> rafraichir = new Dictionary<LigneReseau, Action>();
        readonly Dictionary<string, FrameworkElement> sections = new Dictionary<string, FrameworkElement>();
        TextBlock texteCarte;   // « Câble Ethernet « Ethernet » · connectée à 1 Gbit/s · pilote … »
        static readonly HashSet<string> aRelancer = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        static DispatcherTimer minuteurRelance;
        bool pret;

        public PageReseau()
        {
            Cle = "Carte réseau"; Titre = "Carte réseau"; Glyphe = "E839";
            SousTitre = L.T("Les réglages cachés de ta carte, pour un ping plus stable. Chaque changement coupe Internet quelques secondes.");
        }

        public CarteReseau CarteMontree { get { return carte; } }
        public int NbCartes { get { return cartes.Count; } }

        protected override void Remplir()
        {
            zone = new StackPanel();
            zone.Children.Add(U.Texte("Lecture des cartes réseau…", Coul.Discret, 13));
            Liste.Children.Add(zone);
            AjouterBouton(U.Bouton("Réglages conseillés pour jouer", Conseilles, "BoutonAccent", "E945"));
            AjouterBouton(U.Bouton("Tout remettre comme à l'origine", ToutRemettre, null, "E777"));
            Charger();
        }

        public override void Affichee() { if (pret) Relire(); }

        void Charger()
        {
            List<CarteReseau> l = null;
            U.Fond(delegate
            {
                try { l = Reseau.Lister(); } catch (Exception e) { Programme.Trace("Cartes réseau : " + e.Message); l = new List<CarteReseau>(); }
            }, delegate
            {
                cartes = l;
                carte = cartes.FirstOrDefault(c => c.Guid == carteChoisie) ?? cartes.FirstOrDefault();
                Construire();
                pret = true;
            });
        }

        // Relit les cartes (vitesse, réglages changés ailleurs) sans tout reconstruire si rien n'a bougé.
        void Relire()
        {
            if (carte == null) { Charger(); return; }
            var c = carte;
            Dictionary<string, ParamPilote> p = null;
            Dictionary<string, string[]> b = null;
            U.Fond(delegate
            {
                try { p = Reseau.Params(c); } catch { }
                try { b = Reseau.LireLiaisons(c); } catch (Exception e) { Programme.Trace("Liaisons : " + e.Message); }
            }, delegate
            {
                if (c != carte) return;
                if (p != null) ps = p;
                if (b != null) liaisons = b;
                Actualiser();
            });
        }

        void Construire()
        {
            zone.Children.Clear();
            rafraichir.Clear();
            premierDetails = null;
            sections.Clear();
            if (carte == null)
            {
                var vide = U.Carte(new Thickness(0, 0, 0, 8), new Thickness(18, 16, 18, 16));
                var sp = new StackPanel();
                sp.Children.Add(U.Gras("Aucune carte réseau trouvée", Coul.Texte, 15));
                sp.Children.Add(U.Texte("Branche le câble ou active le Wi-Fi, puis rouvre cette page.", Coul.Sous, 13.5, new Thickness(0, 4, 0, 0)));
                vide.Child = sp;
                zone.Children.Add(vide);
                Barre.Visibility = Visibility.Collapsed;
                return;
            }
            Barre.Visibility = Visibility.Visible;
            ps = new Dictionary<string, ParamPilote>(StringComparer.OrdinalIgnoreCase);
            try { ps = Reseau.Params(carte); } catch (Exception e) { Programme.Trace("Réglages du pilote : " + e.Message); }
            liaisons = null;

            // En-tête : la carte, sa vitesse, son pilote ; le choix de la carte s'il y en a plusieurs.
            var tete = U.Carte(new Thickness(0, 0, 0, 8), new Thickness(18, 14, 16, 14));
            var ht = new StackPanel();
            ht.Children.Add(U.Gras(carte.Modele, Coul.Texte, 15));
            texteCarte = U.Texte("", Coul.Sous, 13.5, new Thickness(0, 4, 0, 0));
            ht.Children.Add(texteCarte);
            MajTexteCarte();
            if (cartes.Count > 1)
            {
                var choix = new WrapPanel();
                choix.Margin = new Thickness(0, 10, 0, 0);
                var tc = U.Texte("Choisis la carte :", Coul.Sous, 13.5, new Thickness(0, 0, 6, 0));
                tc.VerticalAlignment = VerticalAlignment.Center;
                choix.Children.Add(tc);
                string gr = "CarteRx" + System.Guid.NewGuid().ToString("N");
                foreach (var c in cartes)
                {
                    var rb = new RadioButton();
                    var st = U.Style("Segment");
                    if (st != null) rb.Style = st;
                    rb.GroupName = gr;
                    rb.Content = L.T((c.Wifi ? "Wi-Fi" : "Ethernet") + " · " + c.Nom);
                    rb.FontSize = 13;
                    rb.Margin = new Thickness(4, 0, 0, 0);
                    rb.IsChecked = c == carte;
                    var cc = c;
                    rb.Checked += delegate { if (carte == cc) return; carte = cc; carteChoisie = cc.Guid; Construire(); };
                    choix.Children.Add(rb);
                }
                ht.Children.Add(choix);
            }
            tete.Child = ht;
            zone.Children.Add(tete);

            string rubrique = null;
            StackPanel corps = null;
            foreach (var l in Reseau.Lignes)
            {
                if (l.WifiSeul && !carte.Wifi) continue;   // pas de section Wi-Fi pour une carte Ethernet
                if (l.Section != rubrique || corps == null)
                {
                    rubrique = l.Section;
                    corps = Section(rubrique, zone);
                    if (rubrique == Reseau.SecComposants)
                        corps.Children.Add(U.Texte("Le nouveau format d'adresse Internet (IPv6) se règle dans « Confidentialité et réseau », pour tout le PC.", Coul.Discret, 12.5, new Thickness(2, 0, 0, 8)));
                }
                corps.Children.Add(Ligne(l));
            }
            Actualiser();
            Relire();   // composants de la carte : lus par PowerShell, en arrière-plan
        }

        void MajTexteCarte()
        {
            if (texteCarte == null || carte == null) return;
            texteCarte.Text = L.F(carte.Wifi ? "Wi-Fi « {0} »" : "Câble Ethernet « {0} »", carte.Nom) + "  ·  " + L.T(carte.TexteVitesse) + (carte.Pilote.Length > 0 ? "  ·  " + L.F("pilote {0}", carte.Pilote) : "");
        }

        // Section repliable (état retenu comme dans les autres pages).
        StackPanel Section(string t, StackPanel parent)
        {
            var corps = new StackPanel();
            string cle = Repli.Cle(Cle, t);
            var titre = U.Titre(t, 18);
            titre.Margin = new Thickness(2, 0, 0, 0);
            var entete = new TitreRepliable(cle, t, titre, delegate { corps.Visibility = Repli.Est(cle) ? Visibility.Collapsed : Visibility.Visible; });
            entete.Margin = new Thickness(0, 18, 0, 4);
            corps.Visibility = Repli.Est(cle) ? Visibility.Collapsed : Visibility.Visible;
            sections[t] = entete;
            parent.Children.Add(entete);
            parent.Children.Add(corps);
            return corps;
        }

        // Position d'une section dans la page (captures d'écran) ; -1 si elle n'existe pas.
        public double PositionSection(string t)
        {
            FrameworkElement e;
            if (Liste == null || !sections.TryGetValue(t, out e)) return -1;
            try { return Math.Max(0, e.TranslatePoint(new Point(0, 0), Liste).Y - 10); } catch { return -1; }
        }

        // « Conseil » de Détails : l'avis en gras, puis pourquoi.
        static TextBlock TexteConseil(string avis, string pourquoi)
        {
            var tb = new TextBlock();
            tb.TextWrapping = TextWrapping.Wrap;
            tb.FontSize = 13.5;
            tb.LineHeight = 19.5;
            var r1 = new Run(L.T(avis ?? "").TrimEnd('.') + ".");
            r1.FontWeight = FontWeights.SemiBold;
            r1.Foreground = Coul.P(Coul.Texte);
            tb.Inlines.Add(r1);
            if (!string.IsNullOrEmpty(pourquoi))
            {
                tb.Inlines.Add(new LineBreak());
                var r2 = new Run(L.T(pourquoi));
                r2.Foreground = Coul.P(Coul.Neutre);
                tb.Inlines.Add(r2);
            }
            return tb;
        }

        static string Retour(LigneReseau l)
        {
            if (l.Genre == GenreReseau.Nagle) return "Éteins l'interrupteur : Windows reprend ses valeurs d'origine, au prochain démarrage du PC.";
            if (l.Genre == GenreReseau.Liaisons) return "Éteins l'interrupteur : le composant est rallumé sur la carte.";
            return "Éteins l'interrupteur : la carte reprend ses valeurs d'origine. Internet coupe quelques secondes.";
        }

        // Contenu de « Détails » : le texte complet, puis trois cases (conseil, ce qu'il y a sur ta carte, revenir en arrière).
        UIElement DetailsLigne(LigneReseau l, EtatReseau e)
        {
            var sp = new StackPanel();
            var complet = U.Texte(l.Desc, Coul.Texte, 14, new Thickness(2, 0, 0, 14));
            complet.LineHeight = 21;
            complet.MaxWidth = 900;
            complet.HorizontalAlignment = HorizontalAlignment.Left;
            sp.Children.Add(complet);
            var g = U.Grille("*", "*", "*");
            var conseil = l.Conseil != null ? (UIElement)TexteConseil(l.Conseil, l.Pourquoi) : U.Texte("Rien de particulier.", Coul.Neutre, 13.5);
            U.Cellule(g, Infos.Tuile("E82F", l.Recommande ? Infos.CoulConseil : Coul.Orange, "Conseil", conseil, 0), 0);
            bool lecture = l.Genre == GenreReseau.Liaisons && liaisons == null;
            string titre = l.Genre == GenreReseau.Nagle || lecture ? "Maintenant" : "Sur ta carte";
            string valeurs;
            if (e == null || lecture) valeurs = "Lecture…";
            else if (!e.Possible) valeurs = "Pas disponible : " + (e.Raison ?? "");
            else if (e.Details.Count == 0) valeurs = "Rien à lire sur cette carte.";
            else valeurs = string.Join("\n", e.Details.ToArray());
            var tv = U.Texte(valeurs, Coul.Neutre, 13);
            tv.LineHeight = 19;
            U.Cellule(g, Infos.Tuile("E839", Couleur, titre, tv, 1), 1);
            U.Cellule(g, Infos.Tuile("E7A7", Infos.CoulRetour, "Revenir en arrière", Retour(l), 2), 2);
            sp.Children.Add(g);
            return sp;
        }

        // Ouvre « Détails » de la première ligne (captures d'écran).
        public void OuvrirPremierDetails() { if (premierDetails != null) premierDetails(); }
        Action premierDetails;

        // ----- Une ligne : le carré du risque, le nom, une phrase courte, « Détails » et l'interrupteur -----
        UIElement Ligne(LigneReseau l)
        {
            var c = carte;
            var boite = U.Carte(new Thickness(0, 0, 0, 8), new Thickness(16, 12, 14, 12));
            var pile = new StackPanel();
            var g = U.Grille("*", "Auto", "Auto");
            var textes = new StackPanel();
            textes.VerticalAlignment = VerticalAlignment.Center;
            textes.Margin = new Thickness(0, 0, 16, 0);
            var tete = U.Grille("Auto", "*");
            var carre = new Border();
            carre.Width = 8; carre.Height = 8;
            carre.CornerRadius = new CornerRadius(2);
            carre.Background = Coul.P(Coul.Niveau(l.Niveau));
            carre.Margin = new Thickness(0, 7, 9, 0);
            carre.VerticalAlignment = VerticalAlignment.Top;
            carre.ToolTip = L.T(Coul.NomNiveau(l.Niveau));
            var haut = new WrapPanel();
            var nom = U.Gras(l.Nom, Coul.Texte, 15);
            nom.Margin = new Thickness(0, 0, 10, 0);
            nom.VerticalAlignment = VerticalAlignment.Center;
            haut.Children.Add(nom);
            if (l.Niveau == "A" || l.Niveau == "C")
            {
                var risque = U.Gras(Coul.NomNiveau(l.Niveau), Coul.Niveau(l.Niveau), 12.5);
                risque.TextWrapping = TextWrapping.NoWrap;
                risque.Margin = new Thickness(0, 1, 10, 0);
                risque.VerticalAlignment = VerticalAlignment.Center;
                risque.ToolTip = L.T(l.Niveau == "C" ? "Risqué : je te demande avant, jamais activé d'office" : "Prudence : je te demande avant");
                haut.Children.Add(risque);
            }
            U.Cellule(tete, carre, 0); U.Cellule(tete, haut, 1);
            textes.Children.Add(tete);
            var desc = U.Texte(l.Court ?? l.Desc, Coul.Sous, 13.5, new Thickness(17, 2, 0, 0));
            desc.TextWrapping = TextWrapping.NoWrap;
            desc.TextTrimming = TextTrimming.CharacterEllipsis;
            textes.Children.Add(desc);
            var raison = new TextBlock();
            raison.TextWrapping = TextWrapping.Wrap;
            raison.FontSize = 12.5;
            raison.Margin = new Thickness(17, 4, 0, 0);
            raison.Visibility = Visibility.Collapsed;
            textes.Children.Add(raison);

            var panneau = new Border();
            panneau.Visibility = Visibility.Collapsed;
            panneau.Background = Coul.P(Coul.Barre);
            panneau.BorderBrush = Coul.P(Coul.Bord);
            panneau.BorderThickness = new Thickness(1);
            panneau.CornerRadius = new CornerRadius(8);
            panneau.Margin = new Thickness(17, 10, 0, 2);
            panneau.Padding = new Thickness(14, 12, 14, 12);
            EtatReseau etat = null;
            Button details = null;
            Action basculerDetails = delegate
            {
                bool ouvrir = panneau.Visibility != Visibility.Visible;
                if (ouvrir) panneau.Child = DetailsLigne(l, etat);
                panneau.Visibility = ouvrir ? Visibility.Visible : Visibility.Collapsed;
                details.Content = L.T(ouvrir ? "Moins" : "Détails");
            };
            details = U.Bouton("Détails", basculerDetails, null, null);
            details.Padding = new Thickness(12, 5, 12, 5);
            details.Margin = new Thickness(0, 0, 14, 0);
            details.VerticalAlignment = VerticalAlignment.Center;
            System.Windows.Automation.AutomationProperties.SetName(details, "Détails : " + l.Nom);
            if (premierDetails == null) premierDetails = delegate { if (panneau.Visibility != Visibility.Visible) basculerDetails(); };

            var droite = U.Pile(Orientation.Horizontal);
            droite.VerticalAlignment = VerticalAlignment.Center;
            var texteEtat = U.Gras("", Coul.Discret, 13);
            texteEtat.Width = 112;
            texteEtat.TextAlignment = TextAlignment.Right;
            texteEtat.TextWrapping = TextWrapping.NoWrap;
            texteEtat.TextTrimming = TextTrimming.CharacterEllipsis;
            texteEtat.VerticalAlignment = VerticalAlignment.Center;
            texteEtat.Margin = new Thickness(0, 0, 12, 0);
            var bascule = new CheckBox();
            bascule.Background = Coul.P(Couleur);
            bascule.Margin = new Thickness(0, 0, -10, 0);
            System.Windows.Automation.AutomationProperties.SetName(bascule, l.Nom);
            droite.Children.Add(texteEtat);
            droite.Children.Add(bascule);
            bascule.Click += delegate
            {
                bool voulu = bascule.IsChecked == true;
                bascule.IsChecked = !voulu;   // l'interrupteur suit le vrai état, relu après l'écriture
                if (etat == null || !etat.Possible) return;
                Basculer(l, voulu);
            };

            rafraichir[l] = delegate
            {
                if (carte != c) return;
                EtatReseau e;
                try { e = Reseau.Lire(l, c, ps, liaisons); }
                catch (Exception x) { Programme.Trace("Carte réseau : " + l.Nom + " : " + x.Message); return; }
                etat = e;
                bool lecture = l.Genre == GenreReseau.Liaisons && liaisons == null;
                if (panneau.Visibility == Visibility.Visible) panneau.Child = DetailsLigne(l, e);
                if (!e.Possible)
                {
                    boite.Opacity = 0.55;
                    bascule.IsEnabled = false;
                    raison.Inlines.Clear();
                    var r1 = new Run(L.T("Pas disponible : "));
                    r1.FontWeight = FontWeights.SemiBold;
                    r1.Foreground = Coul.P(Coul.Texte);
                    raison.Inlines.Add(r1);
                    var r2 = new Run(L.T(e.Raison ?? ""));
                    r2.Foreground = Coul.P(Coul.Sous);
                    raison.Inlines.Add(r2);
                    raison.Visibility = Visibility.Visible;
                    bascule.IsChecked = false;
                    texteEtat.Text = "";
                    return;
                }
                boite.Opacity = 1;
                bascule.IsEnabled = !lecture;
                raison.Visibility = Visibility.Collapsed;
                bascule.IsChecked = e.Actif;
                // À droite, seulement ce qui compte : rien quand le réglage n'est pas fait (l'interrupteur le dit déjà).
                texteEtat.Text = L.T(lecture || !e.Actif ? "" : "Activé");
                texteEtat.Foreground = Coul.P(Couleur);
            };

            U.Cellule(g, textes, 0); U.Cellule(g, details, 1); U.Cellule(g, droite, 2);
            pile.Children.Add(g);
            pile.Children.Add(panneau);
            boite.Child = pile;
            return boite;
        }

        public override void Actualiser() { foreach (var a in rafraichir.Values) a(); }

        static bool Confirmer(string titre, string texte, string niveau, string bouton)
        {
            var c = new ContenuBoite();
            c.Titre = titre; c.Intro = texte; c.Niveau = niveau;
            c.Glyphe = Boite.GlypheNiveau(niveau); c.Couleur = Coul.Niveau(niveau); c.CouleurPrincipal = Coul.Niveau(niveau);
            c.Choix.Add(new Choix("Annuler", MessageBoxResult.No));
            c.Choix.Add(new Choix(bouton, MessageBoxResult.Yes) { Principal = true });
            c.SiFerme = MessageBoxResult.No;
            return Boite.Montrer(c) == MessageBoxResult.Yes;
        }

        // Un interrupteur : orange = confirmation avant d'allumer ; puis écriture, relance de la carte, « Annuler ».
        void Basculer(LigneReseau l, bool voulu)
        {
            if (voulu && l.Niveau != "S" && !Confirmer(l.Nom + " ?", l.Desc + (l.Pourquoi != null ? "\n\n" + l.Pourquoi : ""), l.Niveau, "Activer")) return;
            Appliquer(new List<LigneReseau> { l }, voulu, (voulu ? "« " + l.Nom + " » : activé" : "« " + l.Nom + " » : remis comme à l'origine"), true);
        }

        // Écrit en arrière-plan, relit, et relance la carte une seule fois après la dernière écriture.
        void Appliquer(List<LigneReseau> liste, bool voulu, string message, bool annulable)
        {
            var c = carte;
            var p = ps;
            string erreur = null;
            bool relancer = false, redemarrer = false;
            U.Fond(delegate
            {
                foreach (var l in liste)
                {
                    try
                    {
                        if (Reseau.Ecrire(l, c, p, voulu)) relancer = true;
                        if (l.Genre == GenreReseau.Nagle) redemarrer = true;
                    }
                    catch (Exception e) { erreur = l.Nom + " : " + e.Message; }
                }
                if (liste.Any(l => l.Genre == GenreReseau.Liaisons))
                {
                    try { var b = Reseau.LireLiaisons(c); if (b != null) liaisons = b; } catch { }
                }
            }, delegate
            {
                if (erreur != null) { Toast.Montrer(erreur, null, Couleur, false); Journal.Ecrire("Carte réseau : " + erreur, "Erreur"); }
                else
                {
                    string fin = relancer ? " La carte redémarre : Internet coupe quelques secondes." : (redemarrer ? " Pris en compte au prochain démarrage du PC." : "");
                    Action annuler = null;
                    if (annulable) annuler = delegate { Appliquer(liste, !voulu, "Annulé", false); };
                    Toast.Montrer(message + "." + fin + (Programme.Simulation ? " (simulation)" : ""), annuler, Couleur, true);
                }
                if (relancer) RelancerBientot(c);
                Actualiser();
            });
        }

        // Plusieurs interrupteurs de suite : une seule relance, 2 secondes après le dernier.
        void RelancerBientot(CarteReseau c)
        {
            lock (aRelancer) aRelancer.Add(c.Guid);
            if (minuteurRelance == null)
            {
                minuteurRelance = new DispatcherTimer();
                minuteurRelance.Interval = TimeSpan.FromSeconds(2);
                minuteurRelance.Tick += delegate
                {
                    minuteurRelance.Stop();
                    List<string> ids;
                    lock (aRelancer) { ids = aRelancer.ToList(); aRelancer.Clear(); }
                    var aFaire = cartes.Where(x => ids.Contains(x.Guid)).ToList();
                    string err = null;
                    U.Fond(delegate
                    {
                        foreach (var x in aFaire) { try { Reseau.Relancer(x); } catch (Exception e) { err = e.Message; } }
                    }, delegate
                    {
                        if (err != null) { Journal.Ecrire("Carte réseau : relance impossible (" + err + "). Redémarre le PC pour appliquer.", "Attention"); Toast.Montrer("La carte n'a pas pu être relancée : redémarre le PC pour appliquer.", null, Couleur, false); }
                        else if (!Programme.Simulation) Journal.Ecrire("Carte réseau : relancée, réglages pris en compte.");
                        MajVitesse(0);   // la carte revient en quelques secondes : on relit sa vitesse
                    });
                };
            }
            minuteurRelance.Stop();
            minuteurRelance.Start();
        }

        // Relit la vitesse de la carte après sa relance (jusqu'à 4 fois, toutes les 5 s, tant qu'elle n'est pas revenue).
        void MajVitesse(int essai)
        {
            var t = new DispatcherTimer();
            t.Interval = TimeSpan.FromSeconds(5);
            t.Tick += delegate
            {
                t.Stop();
                List<CarteReseau> l = null;
                U.Fond(delegate { try { l = Reseau.Lister(); } catch { } }, delegate
                {
                    if (l == null || carte == null) return;
                    var n = l.FirstOrDefault(x => x.Guid == carte.Guid);
                    if (n != null) { carte.Connectee = n.Connectee; carte.Vitesse = n.Vitesse; MajTexteCarte(); }
                    if ((n == null || !n.Connectee) && essai < 3) MajVitesse(essai + 1);
                });
            };
            t.Start();
        }

        // Ce que « Réglages conseillés pour jouer » allumerait sur cette carte.
        public List<LigneReseau> AConseiller()
        {
            var r = new List<LigneReseau>();
            if (carte == null) return r;
            foreach (var l in Reseau.Lignes)
            {
                if (!l.Recommande) continue;
                var e = Reseau.Lire(l, carte, ps, liaisons);
                if (e.Possible && !e.Actif) r.Add(l);
            }
            return r;
        }

        void Conseilles()
        {
            if (carte == null) return;
            var l = AConseiller();
            if (l.Count == 0) { Toast.Montrer("Tout est déjà comme conseillé sur « " + carte.Nom + " ».", null, Couleur, true); return; }
            string liste = string.Join("\n", l.Select(x => "•  " + x.Nom).ToArray());
            if (!Confirmer("Réglages conseillés pour jouer", "Sur « " + carte.Nom + " », j'active :\n\n" + liste + "\n\nLa carte redémarre ensuite : Internet coupe quelques secondes.", "S", "Activer")) return;
            Appliquer(l, true, U.Pluriel(l.Count, "réglage conseillé activé", "réglages conseillés activés"), true);
        }

        void ToutRemettre()
        {
            if (carte == null) return;
            var l = new List<LigneReseau>();
            foreach (var x in Reseau.Lignes)
            {
                var e = Reseau.Lire(x, carte, ps, liaisons);
                if (e.Possible && e.Actif) l.Add(x);
            }
            if (l.Count == 0) { Toast.Montrer("Rien à remettre : « " + carte.Nom + " » est déjà comme à l'origine.", null, Couleur, true); return; }
            string liste = string.Join("\n", l.Select(x => "•  " + x.Nom).ToArray());
            if (!Confirmer("Tout remettre comme à l'origine ?", "Sur « " + carte.Nom + " », je remets les valeurs d'origine du pilote pour :\n\n" + liste + "\n\nLa carte redémarre ensuite : Internet coupe quelques secondes.", "A", "Tout remettre")) return;
            Appliquer(l, false, U.Pluriel(l.Count, "réglage remis comme à l'origine", "réglages remis comme à l'origine"), true);
        }
    }
}
