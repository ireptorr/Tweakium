// Tweakium : données affichées (catalogue exporté par le moteur), état de ce que l'outil a fait,
// détection du matériel et état actuel des réglages, lus directement (registre, services, WMI) en arrière-plan.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.ServiceProcess;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace Tweakium
{
    // ----- Lecture du JSON (JavaScriptSerializer : objets = dictionnaires, listes = tableaux) -----
    public static class J
    {
        public static object Lire(string json)
        {
            var js = new JavaScriptSerializer();
            js.MaxJsonLength = int.MaxValue;
            js.RecursionLimit = 200;
            return js.DeserializeObject(json);
        }
        public static string Ecrire(object o)
        {
            var js = new JavaScriptSerializer();
            js.MaxJsonLength = int.MaxValue;
            return js.Serialize(o);
        }
        public static Dictionary<string, object> D(object o) { return o as Dictionary<string, object>; }
        public static object V(object d, string cle)
        {
            var x = d as IDictionary<string, object>;
            object v;
            if (x != null && x.TryGetValue(cle, out v)) return v;
            return null;
        }
        public static string S(object d, string cle)
        {
            object v = V(d, cle);
            if (v == null) return "";
            if (v is string) return (string)v;
            if (v is bool) return (bool)v ? "True" : "False";
            return Convert.ToString(v, CultureInfo.InvariantCulture);
        }
        public static bool B(object d, string cle)
        {
            object v = V(d, cle);
            if (v is bool) return (bool)v;
            if (v is string) return string.Equals((string)v, "true", StringComparison.OrdinalIgnoreCase);
            if (v is int) return (int)v != 0;
            return false;
        }
        public static double N(object d, string cle)
        {
            object v = V(d, cle);
            if (v == null) return 0;
            try { return Convert.ToDouble(v, CultureInfo.InvariantCulture); } catch { return 0; }
        }
        public static IList A(object d, string cle)
        {
            object v = V(d, cle);
            var l = v as IList;
            if (l != null && !(v is string)) return l;
            if (v == null) return new object[0];
            return new object[] { v };
        }
        public static List<string> L(object d, string cle)
        {
            var r = new List<string>();
            foreach (object x in A(d, cle)) if (x != null) { string s = Convert.ToString(x, CultureInfo.InvariantCulture); if (s.Length > 0) r.Add(s); }
            return r;
        }
        public static string LireFichier(string chemin)
        {
            string t = File.ReadAllText(chemin, Encoding.UTF8);
            return (t.Length > 0 && t[0] == '﻿') ? t.Substring(1) : t;
        }
    }

    // ----- Modèles -----
    public class OpRegistre { public string Chemin, Nom, Type; public object Valeur; }
    public class OpService { public string Nom; public int Start; }

    public class Reglage
    {
        public string Id, Nom, Description, Risque, Niveau, Theme, Section, Categorie, Impact, Appx, Casse, Source;
        public string NomOrigine, Ligne, Pour, Perds;     // textes simples (catalogue\Textes.ps1)
        public string Court;                              // phrase d'une ligne sous le nom (catalogue\TextesCourts.ps1)
        public string Programme;                          // appli : son programme de bureau qui remplace la version du Store (entrée de désinstallation)
        public string NomFr;                              // nom en français (le verbe du bouton de confirmation en dépend)
        public List<string> Presets, Sources, Usages;
        public bool Masque, Irreversible, Redemarrage, Explorateur, Console, Script;
        public bool AltTab;   // peut casser l'Alt+Tab ou les overlays en jeu : jamais conseillé (rouge, hors préréglages et profils)
        public bool AuChoix;  // goût ou choix personnel (catalogue\Themes.ps1) : jamais allumé par « Activer les réglages sans risque »
        public string Protection;   // affaiblit une protection de Windows : ce que le PC perd, en une phrase (catalogue\Themes.ps1)
        public List<OpRegistre> Registre = new List<OpRegistre>();
        public List<OpService> Services = new List<OpService>();
        // Ce qu'il faut lire sur le PC pour savoir s'il est déjà fait (app\Detection.cs) ; NonVerifiable : rien à lire
        // (action ponctuelle) ; PasDeDefaut : pas de réglage de base de Windows à remettre avec l'interrupteur.
        public IList Verifier = new object[0];
        public bool NonVerifiable, PasDeDefaut;
        public bool DefautScript;   // le réglage de base de Windows est remis par un script du moteur (pas par des valeurs du registre)
        public bool Performances;   // effets visuels : fait partie de « Tout couper » (comme « meilleures performances » dans Windows)
        public bool Eclate;         // lot éclaté en plusieurs lignes ($Script:Eclates) : masqué, et jamais surveillé lui-même
        public bool EstService { get { return Id.StartsWith("SVC_", StringComparison.OrdinalIgnoreCase); } }
        public bool Recommande { get { return Presets.Contains("Recommande"); } }
        // Lot d'applis : plusieurs motifs séparés par des virgules dans Appx.
        public bool LotApplis { get { return !string.IsNullOrEmpty(Appx) && Appx.IndexOf(',') >= 0; } }
        public string CleSection { get { return Theme + "|" + Section; } }
        public string TexteRecherche;
        // Ce réglage concerne-t-il ce PC ? (null = oui, sinon la raison)
        public string Incompatible { get { return Materiel.Incompatibilite(this); } }
    }

    public class ScriptU
    {
        public string Fichier, Nom, Description, Niveau, Theme, Section, Options, Annulation, Bloques, SiteUrl, SiteNom, Ligne, Pour;
        public bool SiteSeul;
    }
    public class SectionT { public string Nom, Glyphe, Phrase; }   // Phrase : une ligne sous le titre de la catégorie
    public class ThemeT { public string Nom, Glyphe, Intro; public bool Repliable; public List<SectionT> Sections = new List<SectionT>(); }   // Repliable : un menu repliable par section
    public class ServiceGarde { public string Nom, Affiche, Description, Casse, Court; }
    public class Profil { public string Nom, Glyphe, Description, Preset; public List<string> Reglages, CouperUsages; }
    public class Question { public string Cle, Texte, Aide; public List<string> Usages, Exclure; }
    public class Logiciel { public string Nom, Categorie, Winget, Lien, Description; }
    public class OutilSite { public string Nom, Glyphe, Info, Url; }
    public class ActionP { public string Nom, Niveau, Info; }
    public class PanneauW { public string Nom; }
    public class ElementSauvegarde { public string Cle, Nom, Chemin; public bool Defaut; }
    public class InutileT { public List<string> Si; public string Note; }   // réglage rendu inutile quand un de Si est fait
    public class ProduitMg { public string Cle, Page, Nom; }

    // ----- Catalogue (exporté une fois par version par le moteur, puis relu en un instant) -----
    public static class Cat
    {
        public static string Version = "";
        public static List<Reglage> Reglages = new List<Reglage>();
        public static Dictionary<string, Reglage> ParId = new Dictionary<string, Reglage>(StringComparer.OrdinalIgnoreCase);
        public static List<ThemeT> Themes = new List<ThemeT>();
        public static List<SectionT> SectionsOutils = new List<SectionT>();
        public static List<ScriptU> Ultimate = new List<ScriptU>();
        public static Dictionary<string, ScriptU> ParFichier = new Dictionary<string, ScriptU>(StringComparer.OrdinalIgnoreCase);
        public static List<ServiceGarde> AGarder = new List<ServiceGarde>();
        public static List<Profil> Profils = new List<Profil>();
        public static List<Question> Questions = new List<Question>();
        public static Dictionary<string, string> Doublons = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public static Dictionary<string, object> Apercus = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        public static List<Logiciel> Logiciels = new List<Logiciel>();
        public static List<OutilSite> Outils = new List<OutilSite>();
        public static List<ActionP> Actions = new List<ActionP>();
        public static List<PanneauW> Panneaux = new List<PanneauW>();
        public static List<string> WinaeroNonApplicables = new List<string>();
        public static Dictionary<string, InutileT> Inutiles = new Dictionary<string, InutileT>(StringComparer.OrdinalIgnoreCase);
        public static List<ElementSauvegarde> ElementsSauvegarde = new List<ElementSauvegarde>();
        public static List<ProduitMg> Massgrave = new List<ProduitMg>();
        public static string AideReglages = "", AideServices = "";
        // Réglages affichés, par page (thème) ; « Services » = les services au choix.
        public static Dictionary<string, List<Reglage>> ParTheme = new Dictionary<string, List<Reglage>>(StringComparer.OrdinalIgnoreCase);
        public static List<Reglage> Services = new List<Reglage>();
        static Dictionary<string, bool> idsAvecApercu;

        public static string FichierCache { get { return Path.Combine(Path.Combine(Programme.Dossier, "cache"), "catalogue-" + Programme.Empreinte + ".json"); } }

        // Textes affichés du catalogue : traduits une fois au chargement (les clés, thèmes et sections restent en français).
        static string D(string s) { return L.Fr || string.IsNullOrEmpty(s) ? s : L.T(s); }

        public static bool Charger(string json)
        {
            object racine = J.Lire(json);
            if (J.V(racine, "Reglages") == null) return false;
            Version = J.S(racine, "Version");
            foreach (object o in J.A(racine, "Reglages"))
            {
                var t = new Reglage();
                t.Id = J.S(o, "Id"); if (t.Id.Length == 0) continue;
                t.Nom = J.S(o, "Nom"); t.Description = J.S(o, "Description"); t.Risque = J.S(o, "Risque"); t.NomFr = t.Nom;
                t.Niveau = J.S(o, "Niveau"); if (t.Niveau != "S" && t.Niveau != "A" && t.Niveau != "C") t.Niveau = "A";
                t.Theme = J.S(o, "Theme"); t.Section = J.S(o, "Section"); t.Categorie = J.S(o, "Categorie");
                t.Impact = J.S(o, "Impact"); t.Appx = J.S(o, "Appx"); t.Programme = J.S(o, "Programme"); t.Casse = J.S(o, "Casse"); t.Source = J.S(o, "Source");
                t.NomOrigine = J.S(o, "NomOrigine"); t.Ligne = J.S(o, "Ligne"); t.Pour = J.S(o, "Pour"); t.Perds = J.S(o, "Perds"); t.Court = J.S(o, "Court");
                t.Presets = J.L(o, "Presets"); t.Sources = J.L(o, "Sources"); t.Usages = J.L(o, "Usages");
                t.Masque = J.B(o, "Masque"); t.Irreversible = J.B(o, "Irreversible"); t.Redemarrage = J.B(o, "Redemarrage");
                t.Explorateur = J.B(o, "Explorateur"); t.Console = J.B(o, "Console"); t.Script = J.B(o, "Script");
                t.AltTab = J.B(o, "AltTab"); t.AuChoix = J.B(o, "AuChoix");
                t.Protection = J.S(o, "Protection"); if (t.Protection.Length == 0) t.Protection = null;
                if (t.Protection != null && t.Niveau == "S") t.Niveau = "A";   // jamais vert (le moteur fait déjà pareil)
                if (t.AltTab) { t.Niveau = "C"; t.Presets.Clear(); }   // règle pour les joueurs (le moteur fait déjà pareil)
                foreach (object r in J.A(o, "Registre"))
                {
                    object v = J.V(r, "Valeur");
                    t.Registre.Add(new OpRegistre { Chemin = J.S(r, "Chemin"), Nom = J.S(r, "Nom"), Type = J.S(r, "Type"), Valeur = v });
                }
                foreach (object s in J.A(o, "Services")) t.Services.Add(new OpService { Nom = J.S(s, "Nom"), Start = (int)J.N(s, "Start") });
                t.Verifier = J.A(o, "Verifier"); t.NonVerifiable = J.B(o, "NonVerifiable"); t.PasDeDefaut = J.B(o, "PasDeDefaut");
                t.DefautScript = J.B(o, "DefautScript"); t.Performances = J.B(o, "Performances"); t.Eclate = J.B(o, "Eclate");
                t.TexteRecherche = t.Nom + " " + t.NomOrigine + " " + t.Court + " " + t.Ligne + " " + t.Description + " " + t.Categorie + " " + t.Id;
                if (!L.Fr)
                {
                    t.Nom = D(t.Nom); t.Description = D(t.Description); t.Risque = D(t.Risque); t.Ligne = D(t.Ligne);
                    t.Pour = D(t.Pour); t.Perds = D(t.Perds); t.Casse = D(t.Casse); t.Court = D(t.Court);
                    t.TexteRecherche = t.Nom + " " + t.Court + " " + t.Ligne + " " + t.Description + " " + t.TexteRecherche;   // dans les deux langues
                }
                Reglages.Add(t);
                ParId[t.Id] = t;
            }
            foreach (object o in J.A(racine, "Themes"))
            {
                var th = new ThemeT { Nom = J.S(o, "Nom"), Glyphe = J.S(o, "Glyphe"), Intro = D(J.S(o, "Intro")), Repliable = J.B(o, "Repliable") };
                foreach (object s in J.A(o, "Sections")) th.Sections.Add(new SectionT { Nom = J.S(s, "Nom"), Glyphe = J.S(s, "Glyphe"), Phrase = D(J.S(s, "Phrase")) });
                Themes.Add(th);
            }
            foreach (object s in J.A(racine, "SectionsOutils")) SectionsOutils.Add(new SectionT { Nom = J.S(s, "Nom"), Glyphe = J.S(s, "Glyphe") });
            foreach (object o in J.A(racine, "Ultimate"))
            {
                var u = new ScriptU
                {
                    Fichier = J.S(o, "Fichier"), Nom = D(J.S(o, "Nom")), Description = D(J.S(o, "Description")), Niveau = J.S(o, "Niveau"),
                    Theme = J.S(o, "Theme"), Section = J.S(o, "Section"), Options = D(J.S(o, "Options")), Annulation = D(J.S(o, "Annulation")),
                    Bloques = J.S(o, "Bloques"), SiteUrl = J.S(o, "SiteUrl"), SiteNom = J.S(o, "SiteNom"), SiteSeul = J.B(o, "SiteSeul"),
                    Ligne = D(J.S(o, "Ligne")), Pour = D(J.S(o, "Pour"))
                };
                if (u.Niveau != "S" && u.Niveau != "A" && u.Niveau != "C") u.Niveau = "A";
                if (u.Fichier.Length == 0) continue;
                Ultimate.Add(u);
                ParFichier[u.Fichier] = u;
            }
            foreach (object o in J.A(racine, "ServicesAGarder"))
                AGarder.Add(new ServiceGarde { Nom = J.S(o, "Nom"), Affiche = D(J.S(o, "Affiche")), Description = D(J.S(o, "Description")), Casse = D(J.S(o, "Casse")), Court = D(J.S(o, "Court")) });
            foreach (object o in J.A(racine, "Profils"))
                Profils.Add(new Profil { Nom = J.S(o, "Nom"), Glyphe = J.S(o, "Glyphe"), Description = D(J.S(o, "Description")), Preset = J.S(o, "Preset"), Reglages = J.L(o, "Reglages"), CouperUsages = J.L(o, "CouperUsages") });
            foreach (object o in J.A(racine, "QuestionsProfil"))
                Questions.Add(new Question { Cle = J.S(o, "Cle"), Texte = D(J.S(o, "Texte")), Aide = D(J.S(o, "Aide")), Usages = J.L(o, "Usages"), Exclure = J.L(o, "Exclure") });
            var dbl = J.D(J.V(racine, "Doublons"));
            if (dbl != null) foreach (var kv in dbl) Doublons[kv.Key] = Convert.ToString(kv.Value, CultureInfo.InvariantCulture);
            var ap = J.D(J.V(racine, "Apercus"));
            if (ap != null) foreach (var kv in ap) Apercus[kv.Key] = kv.Value;
            foreach (object o in J.A(racine, "Logiciels"))
                Logiciels.Add(new Logiciel { Nom = J.S(o, "Nom"), Categorie = J.S(o, "Categorie"), Winget = J.S(o, "Winget"), Lien = J.S(o, "Lien"), Description = D(J.S(o, "Description")) });
            foreach (object o in J.A(racine, "Outils"))
                Outils.Add(new OutilSite { Nom = J.S(o, "Nom"), Glyphe = J.S(o, "Glyphe"), Info = D(J.S(o, "Info")), Url = J.S(o, "Url") });
            foreach (object o in J.A(racine, "Actions"))
                Actions.Add(new ActionP { Nom = J.S(o, "Nom"), Niveau = J.S(o, "Niveau"), Info = D(J.S(o, "Info")) });
            foreach (object o in J.A(racine, "Panneaux")) Panneaux.Add(new PanneauW { Nom = J.S(o, "Nom") });
            WinaeroNonApplicables = J.L(racine, "WinaeroNonApplicables").Select(x => D(x)).ToList();
            foreach (object o in J.A(racine, "Inutiles"))
            {
                string id = J.S(o, "Id");
                if (id.Length > 0) Inutiles[id] = new InutileT { Si = J.L(o, "Si"), Note = J.S(o, "Note") };
            }
            foreach (object o in J.A(racine, "ElementsSauvegarde"))
                ElementsSauvegarde.Add(new ElementSauvegarde { Cle = J.S(o, "Cle"), Nom = D(J.S(o, "Nom")), Chemin = J.S(o, "Chemin"), Defaut = J.B(o, "Defaut") });
            foreach (object o in J.A(racine, "Massgrave")) Massgrave.Add(new ProduitMg { Cle = J.S(o, "Cle"), Page = J.S(o, "Page"), Nom = D(J.S(o, "Nom")) });
            AideReglages = D(J.S(racine, "AideReglages"));
            AideServices = D(J.S(racine, "AideServices"));

            foreach (var th in Themes) ParTheme[th.Nom] = new List<Reglage>();
            foreach (var t in Reglages)
            {
                if (t.EstService) { Services.Add(t); continue; }
                if (t.Masque) continue;
                List<Reglage> l;
                if (!ParTheme.TryGetValue(t.Theme, out l)) { l = new List<Reglage>(); ParTheme[t.Theme] = l; }
                l.Add(t);
            }
            ParTheme["Services"] = Services;
            return true;
        }

        // Réglages d'une page, ou de toutes (« * »).
        public static IEnumerable<Reglage> DePage(string cle)
        {
            if (cle == "*") return Reglages.Where(t => !t.Masque);
            if (cle == "Services") return ServicesAffiches();
            List<Reglage> l;
            return ParTheme.TryGetValue(cle, out l) ? (IEnumerable<Reglage>)l : new Reglage[0];
        }
        public static ThemeT Theme(string nom) { return Themes.FirstOrDefault(t => t.Nom == nom); }

        // Services de la page Services : sans ceux déjà gérés par un réglage d'une autre page (une seule ligne par chose),
        // sauf s'ils ont été coupés par Tweakium (ils restent alors visibles pour pouvoir les remettre).
        public static IEnumerable<Reglage> ServicesAffiches() { return Services.Where(t => !t.Masque || Etat.Contient(t.Id)); }

        public static string GlypheSection(Reglage t)
        {
            if (string.IsNullOrEmpty(t.Theme)) return t.EstService ? "E912" : "E713";
            var th = Theme(t.Theme);
            if (th != null) { var s = th.Sections.FirstOrDefault(x => x.Nom == t.Section); if (s != null) return s.Glyphe; }
            if (t.Theme == "Outils") { var s = SectionsOutils.FirstOrDefault(x => x.Nom == t.Section); if (s != null) return s.Glyphe; }
            if (th != null) return th.Glyphe;
            return "E713";
        }

        // Aperçu « sans / avec » d'un réglage (ou d'un de ses doublons masqués).
        public static object Apercu(string id)
        {
            object a;
            if (Apercus.TryGetValue(id, out a)) return a;
            foreach (var kv in Doublons) if (string.Equals(kv.Value, id, StringComparison.OrdinalIgnoreCase) && Apercus.TryGetValue(kv.Key, out a)) return a;
            return null;
        }
        public static bool AApercu(string id)
        {
            if (Apercus.ContainsKey(id)) return true;
            if (idsAvecApercu == null)
            {
                idsAvecApercu = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
                foreach (var kv in Doublons) if (Apercus.ContainsKey(kv.Key)) idsAvecApercu[kv.Value] = true;
            }
            return idsAvecApercu.ContainsKey(id);
        }
    }

    // ----- Ce que l'outil a appliqué (etat.json, écrit par le moteur) -----
    public static class Etat
    {
        public static HashSet<string> Ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public static string Fichier { get { return Path.Combine(Programme.Dossier, "etat.json"); } }
        public static void LireFichier()
        {
            var r = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (File.Exists(Fichier))
                {
                    var d = J.D(J.Lire(J.LireFichier(Fichier)));
                    if (d != null) foreach (string k in d.Keys) r.Add(k);
                }
            }
            catch (Exception e) { Programme.Trace("etat.json illisible : " + e.Message); }
            Ids = r;
        }
        public static bool Contient(string id) { return Ids.Contains(id); }
        public static void Definir(IEnumerable<string> ids) { Ids = new HashSet<string>(ids, StringComparer.OrdinalIgnoreCase); }
    }

    // ----- Matériel de ce PC (lu une fois, en arrière-plan) -----
    public static class Materiel
    {
        public static volatile bool Pret;
        public static bool Inconnu = true;
        public static bool Nvidia = true, AmdGpu = true, IntelGpu = true, IntelCpu = true, AmdCpu = true, Portable = true, Bluetooth = true, Wifi = true, Imprimante = true, Hdd = true;
        public static string Processeur = "", Edition = "", Memoire = "";
        public static List<string> CartesGraphiques = new List<string>(), Disques = new List<string>(), Applis = new List<string>();
        static readonly Dictionary<string, string> cacheCompat = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public static bool ToutAfficher;

        static List<ManagementBaseObject> Wmi(string espace, string requete)
        {
            var r = new List<ManagementBaseObject>();
            using (var s = new ManagementObjectSearcher(espace, requete))
            using (var res = s.Get())
                foreach (ManagementBaseObject o in res) r.Add(o);
            return r;
        }
        static string Prop(ManagementBaseObject o, string nom)
        {
            try { object v = o[nom]; return v == null ? "" : Convert.ToString(v, CultureInfo.InvariantCulture); } catch { return ""; }
        }

        public static void Detecter()
        {
            try
            {
                try { CartesGraphiques = Wmi(@"root\cimv2", "SELECT Name FROM Win32_VideoController").Select(o => Prop(o, "Name")).Where(n => n.Length > 0).ToList(); } catch { }
                string g = string.Join(" ", CartesGraphiques.ToArray());
                Nvidia = Regex.IsMatch(g, "NVIDIA", RegexOptions.IgnoreCase);
                AmdGpu = Regex.IsMatch(g, "AMD|Radeon", RegexOptions.IgnoreCase);
                IntelGpu = Regex.IsMatch(g, "Intel", RegexOptions.IgnoreCase);
                try { var p = Wmi(@"root\cimv2", "SELECT Name FROM Win32_Processor").FirstOrDefault(); Processeur = p == null ? "" : Prop(p, "Name").Trim(); } catch { }
                IntelCpu = Regex.IsMatch(Processeur, "Intel", RegexOptions.IgnoreCase);
                AmdCpu = Regex.IsMatch(Processeur, "AMD|Ryzen", RegexOptions.IgnoreCase);
                Portable = false;
                try { if (Wmi(@"root\cimv2", "SELECT Name FROM Win32_Battery").Count > 0) Portable = true; } catch { }
                try
                {
                    foreach (var o in Wmi(@"root\cimv2", "SELECT ChassisTypes FROM Win32_SystemEnclosure"))
                    {
                        var types = o["ChassisTypes"] as Array;
                        if (types != null) foreach (object t in types) { int v = Convert.ToInt32(t); if (v == 8 || v == 9 || v == 10 || v == 14 || v == 30 || v == 31 || v == 32) Portable = true; }
                    }
                }
                catch { }
                try { Bluetooth = Wmi(@"root\cimv2", "SELECT Name FROM Win32_PnPEntity WHERE PNPClass='Bluetooth'").Count > 0; } catch { Bluetooth = true; }
                try
                {
                    bool w = false;
                    foreach (var o in Wmi(@"root\StandardCimv2", "SELECT InterfaceDescription, PhysicalMediaType, HardwareInterface FROM MSFT_NetAdapter"))
                    {
                        string desc = Prop(o, "InterfaceDescription");
                        string media = Prop(o, "PhysicalMediaType");
                        if (media == "9" || media == "1" || Regex.IsMatch(desc, "Wi-?Fi|Wireless|WLAN|802\\.11", RegexOptions.IgnoreCase)) w = true;
                    }
                    Wifi = w;
                }
                catch { Wifi = true; }
                try { Imprimante = Wmi(@"root\cimv2", "SELECT Name FROM Win32_Printer").Any(o => !Regex.IsMatch(Prop(o, "Name"), "PDF|XPS|OneNote|Fax", RegexOptions.IgnoreCase)); } catch { Imprimante = true; }
                try
                {
                    var d = new List<string>(); bool hdd = false;
                    foreach (var o in Wmi(@"root\Microsoft\Windows\Storage", "SELECT FriendlyName, MediaType, Size FROM MSFT_PhysicalDisk"))
                    {
                        string mt = Prop(o, "MediaType");
                        string nomType = mt == "3" ? "HDD" : mt == "4" ? "SSD" : mt == "5" ? "SCM" : "Unspecified";
                        if (mt == "3") hdd = true;
                        double taille = 0; double.TryParse(Prop(o, "Size"), NumberStyles.Any, CultureInfo.InvariantCulture, out taille);
                        d.Add(string.Format("{0} ({1}, {2} Go)", Prop(o, "FriendlyName"), nomType, Math.Round(taille / 1073741824.0)));
                    }
                    Disques = d; Hdd = hdd;
                }
                catch { Hdd = true; }
                try
                {
                    var os = Wmi(@"root\cimv2", "SELECT Caption, TotalVisibleMemorySize FROM Win32_OperatingSystem").FirstOrDefault();
                    Edition = os == null ? "" : Prop(os, "Caption");
                    double ko;
                    if (os != null && double.TryParse(Prop(os, "TotalVisibleMemorySize"), NumberStyles.Any, CultureInfo.InvariantCulture, out ko) && ko > 0)
                        Memoire = Math.Round(ko / 1048576.0) + " Go de mémoire";
                }
                catch { }
                Applis = AppliInstallees();
                Inconnu = false;
            }
            catch (Exception e) { Programme.Trace("Détection du matériel : " + e.Message); Inconnu = true; }
            lock (cacheCompat) cacheCompat.Clear();
            Pret = true;
        }

        public static List<string> AppliInstallees()
        {
            var noms = new List<string>();
            foreach (string k in new[] { @"HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", @"HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall", @"HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall" })
            {
                try
                {
                    using (var cle = Reg.Ouvrir(k))
                    {
                        if (cle == null) continue;
                        foreach (string s in cle.GetSubKeyNames())
                        {
                            try { using (var sk = cle.OpenSubKey(s)) { var n = sk == null ? null : sk.GetValue("DisplayName") as string; if (!string.IsNullOrEmpty(n)) noms.Add(n); } } catch { }
                        }
                    }
                }
                catch { }
            }
            return noms;
        }

        static bool Appli(string motif)
        {
            var rx = new Regex(motif, RegexOptions.IgnoreCase);
            return Applis.Any(a => rx.IsMatch(a));
        }

        // Un réglage qui ne concerne pas ce PC renvoie la raison ; sinon null. Les services ne sont jamais masqués.
        public static string Incompatibilite(Reglage t)
        {
            if (t == null || t.EstService || !Pret || Inconnu) return null;
            string r;
            lock (cacheCompat) { if (cacheCompat.TryGetValue(t.Id, out r)) return r; }
            r = null;
            string txt = t.Id + " " + t.Nom;
            Func<string, bool> m = x => Regex.IsMatch(txt, x, RegexOptions.IgnoreCase);
            if (m("nvidia|nvcpl|geforce") && !Nvidia) r = "Pas de carte graphique Nvidia sur ce PC.";
            else if (m("radeon|adrenalin|\\bAMD GPU\\b") && !AmdGpu) r = "Pas de carte graphique AMD sur ce PC.";
            else if (m("ryzen") && !AmdCpu) r = "Pas de processeur AMD Ryzen sur ce PC.";
            else if (m("batterie|battery") && !Portable) r = "Ce PC n'est pas un portable (pas de batterie).";
            else if (m("bluetooth") && !Bluetooth) r = "Pas de Bluetooth sur ce PC.";
            else if (m("wi-?fi|wlan") && !Wifi) r = "Pas de Wi-Fi sur ce PC.";
            else if (m("chrome") && !Appli("Google Chrome")) r = "Google Chrome n'est pas installé.";
            else if (m("firefox") && !Appli("Firefox")) r = "Firefox n'est pas installé.";
            else if (t.Id.StartsWith("NAV_Brave_", StringComparison.OrdinalIgnoreCase) && !Appli("^Brave")) r = "Brave n'est pas installé.";
            else if (t.Id.StartsWith("NAV_Edge_", StringComparison.OrdinalIgnoreCase) && !Appli("^Microsoft Edge$")) r = "Microsoft Edge n'est pas installé.";
            else if (m("\\bOffice\\b|Microsoft 365") && !m("OfficeHub") && t.Theme != "Explorateur Windows" && !Appli("Microsoft (Office|365)")) r = "Microsoft Office n'est pas installé.";   // les pubs et fichiers Microsoft 365 de l'Explorateur viennent aussi sans Office
            else if (m("Logi") && m("Logi(tech|Block)") && !Appli("Logi")) r = "Aucun logiciel Logitech installé.";
            if (r == null) r = Conseils.Incompatibilite(t);   // réglages qui feraient du tort sur ce matériel (ConseilsPC.cs)
            lock (cacheCompat) cacheCompat[t.Id] = r;
            return r;
        }
        // Visible avec le réglage « ce qui ne concerne pas ce PC » ?
        public static bool Visible(Reglage t) { return ToutAfficher || Incompatibilite(t) == null; }
    }

    // ----- État actuel de chaque réglage (registre, services, applis), calculé en arrière-plan -----
    public class InfoService { public string Etat, Couleur, Aide; }

    public static class Statuts
    {
        // Id -> « Appliqué », « Déjà en place », « Installée », « Absente », « Absent », « Non appliqué » ou ""
        public static Dictionary<string, string> ParId = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public static Dictionary<string, InfoService> ServicesActuels = new Dictionary<string, InfoService>(StringComparer.OrdinalIgnoreCase);
        public static HashSet<string> Appx;          // noms des applis installées (null tant que pas lu)
        public static volatile bool Calcul;
        static volatile bool aRefaire, aPrevenir;
        public static event Action Changes;
        public static DateTime DernierCalcul = DateTime.MinValue;
        public static List<string> Erreurs = new List<string>();   // lectures impossibles du dernier calcul (journal de trace)

        public static string De(string id) { string s; return ParId.TryGetValue(id, out s) ? s : null; }

        // Ce que Tweakium vient d'écrire sur le PC (« Déjà fait » remis comme Windows de base, appli réinstallée) :
        // le nouvel état est posé tout de suite, pour que l'interrupteur suive le clic au lieu de revenir à l'ancien
        // état le temps d'un calcul (une à deux secondes sur certains PC). Un calcul commencé avant l'écriture, ou fait
        // avec une lecture lente encore ancienne, ne peut plus le défaire ; le calcul suivant le confirme en relisant le PC.
        static long ecritures;                                  // compteur d'écritures (fil de la fenêtre)
        static long ecrituresAppx;                              // écritures connues quand la liste des applis a commencé à être lue
        static readonly Dictionary<string, long> poses = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        public static void Poser(IEnumerable<string> ids, string valeur)
        {
            ecritures++;
            var d = new Dictionary<string, string>(ParId, StringComparer.OrdinalIgnoreCase);
            foreach (string id in ids) { d[id] = valeur; poses[id] = ecritures; }
            ParId = d;
        }

        // Relance le calcul (si un calcul tourne déjà, il sera refait juste après). Tout est relu sur le PC à chaque
        // fois : un réglage fait ou défait hors de Tweakium (Paramètres, autre outil) est vu sans relancer l'appli.
        // siChange : ne prévenir les pages que si un état a changé (retour de la fenêtre au premier plan).
        public static void Rafraichir() { Rafraichir(false); }
        public static void Rafraichir(bool siChange)
        {
            if (!siChange) aPrevenir = true;
            if (Calcul) { aRefaire = true; return; }
            Calcul = true; aRefaire = false;
            bool prevenir = aPrevenir; aPrevenir = false;
            var etat = new HashSet<string>(Etat.Ids, StringComparer.OrdinalIgnoreCase);
            var liste = Cat.Reglages.ToList();
            var appx = Appx;
            long debut = ecritures, debutAppx = Math.Min(ecritures, ecrituresAppx);
            Dictionary<string, string> res = null;
            Dictionary<string, InfoService> svc = null;
            Detection.Contexte ctx = null;
            U.Fond(delegate
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var services = LireServices();
                long msServices = sw.ElapsedMilliseconds;
                svc = new Dictionary<string, InfoService>(StringComparer.OrdinalIgnoreCase);
                res = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                ctx = new Detection.Contexte { Appx = appx };
                var longs = new List<KeyValuePair<string, long>>();   // lectures les plus longues (journal de trace, pour accélérer le calcul)
                long avant = sw.ElapsedMilliseconds;
                foreach (var t in liste)
                {
                    try
                    {
                        res[t.Id] = Calculer(t, etat, ctx);
                        if (t.EstService && t.Services.Count > 0) svc[t.Services[0].Nom] = EtatService(services, t.Services[0].Nom);
                    }
                    catch (Exception e) { res[t.Id] = ""; if (ctx.Erreurs.Count < 200) ctx.Erreurs.Add(t.Id + " — " + e.Message); }
                    long ms = sw.ElapsedMilliseconds - avant;
                    avant = sw.ElapsedMilliseconds;
                    if (ms >= 10) longs.Add(new KeyValuePair<string, long>(t.Id, ms));
                }
                Programme.Trace("états calculés en " + sw.ElapsedMilliseconds + " ms" + (ctx.Erreurs.Count > 0 ? " (" + ctx.Erreurs.Count + " lectures impossibles : " + string.Join(" | ", ctx.Erreurs.Take(5).ToArray()) + ")" : "")
                                + " ; services " + msServices + " ms"
                                + (longs.Count > 0 ? " ; " + longs.Count + " lectures de 10 ms ou plus (" + longs.Sum(kv => kv.Value) + " ms), les plus longues : " + string.Join(", ", longs.OrderByDescending(kv => kv.Value).Take(6).Select(kv => kv.Key + " " + kv.Value + " ms").ToArray()) : ""));
            }, delegate
            {
                bool change = true;
                if (res != null)
                {
                    // États posés par Tweakium après le début de ce calcul (ou lus avec une liste d'applis ou une lecture
                    // lente plus anciennes que l'écriture) : on les garde, le calcul suivant les confirmera.
                    foreach (var pose in poses.ToList())
                    {
                        Reglage r;
                        bool appli = Cat.ParId.TryGetValue(pose.Key, out r) && !string.IsNullOrEmpty(r.Appx);
                        string ancien;
                        if (pose.Value > (appli ? debutAppx : debut) || (ctx != null && ctx.Perimes.Contains(pose.Key)))
                        {
                            if (ParId.TryGetValue(pose.Key, out ancien)) res[pose.Key] = ancien;
                        }
                        else poses.Remove(pose.Key);
                    }
                    change = res.Count != ParId.Count || res.Any(kv => De(kv.Key) != kv.Value) || svc.Any(kv => { InfoService a; return !ServicesActuels.TryGetValue(kv.Key, out a) || a.Etat != kv.Value.Etat; });
                    ParId = res; ServicesActuels = svc; Erreurs = ctx.Erreurs;
                }
                DernierCalcul = DateTime.Now;
                Calcul = false;
                if ((prevenir || change) && Changes != null) Changes();
                if (aRefaire) Rafraichir(!aPrevenir);
            });
        }

        static Dictionary<string, ServiceController> LireServices()
        {
            var d = new Dictionary<string, ServiceController>(StringComparer.OrdinalIgnoreCase);
            try { foreach (var sc in ServiceController.GetServices()) d[sc.ServiceName] = sc; } catch { }
            return d;
        }

        public static InfoService EtatService(Dictionary<string, ServiceController> services, string nom)
        {
            ServiceController sc;
            if (!services.TryGetValue(nom, out sc))
            {
                // Services « par utilisateur » (ex. CDPUserSvc_1a2b3) : on cherche par préfixe.
                string cle = services.Keys.FirstOrDefault(k => k.StartsWith(nom + "_", StringComparison.OrdinalIgnoreCase));
                if (cle != null) sc = services[cle];
            }
            if (sc == null) return new InfoService { Etat = "Maintenant : absent", Couleur = Coul.Discret, Aide = "Ce service n'existe pas sur ton Windows." };
            string demarrage = "";
            try { demarrage = sc.StartType.ToString(); } catch { }
            if (demarrage == "Disabled") return new InfoService { Etat = "Maintenant : désactivé", Couleur = Coul.Discret, Aide = "Le service est désactivé : il ne démarre jamais." };
            string statut = "";
            try { statut = sc.Status.ToString(); } catch { }
            if (statut == "Running")
                return new InfoService { Etat = "Maintenant : en marche", Couleur = Coul.Vert, Aide = "Le service tourne en ce moment." + (demarrage == "Manual" ? " Il est en Manuel : une appli l'a démarré." : " Il démarre avec Windows.") };
            if (demarrage == "Manual") return new InfoService { Etat = "Maintenant : arrêté (manuel)", Couleur = Coul.Sous, Aide = "Arrêté, mais une appli peut le démarrer si elle en a besoin." };
            return new InfoService { Etat = "Maintenant : arrêté", Couleur = Coul.Sous, Aide = "Le service est arrêté en ce moment." };
        }

        // -like de PowerShell : * et ? jokers, sans tenir compte de la casse. Plusieurs motifs séparés par des
        // virgules (lot d'applis) : il suffit qu'un seul corresponde. Une expression par motif, gardée en cache.
        static readonly Dictionary<string, Regex> motifsAppx = new Dictionary<string, Regex>();
        static bool Comme(string texte, string motif)
        {
            Regex rx;
            lock (motifsAppx)
            {
                if (!motifsAppx.TryGetValue(motif, out rx))
                {
                    var parties = motif.Split(',').Select(m => m.Trim()).Where(m => m.Length > 0)
                                       .Select(m => Regex.Escape(m).Replace("\\*", ".*").Replace("\\?", "."));
                    rx = new Regex("^(?:" + string.Join("|", parties.ToArray()) + ")$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
                    motifsAppx[motif] = rx;
                }
            }
            return rx.IsMatch(texte);
        }

        // État d'un réglage, lu sur le PC (Detection) : « Déjà en place » dès que le PC est réglé ainsi, quel que soit
        // celui qui l'a fait (Windows de base, Paramètres, un autre outil, un script, le profil de l'ISO).
        public static string Calculer(Reglage t, HashSet<string> etat, HashSet<string> appx) { return Calculer(t, etat, new Detection.Contexte { Appx = appx }); }
        public static string Calculer(Reglage t, HashSet<string> etat, Detection.Contexte c)
        {
            if (etat.Contains(t.Id)) return "Appliqué";
            if (!string.IsNullOrEmpty(t.Appx))
            {
                if (c.Appx == null) return null;   // pas encore lu
                return c.Appx.Any(a => Comme(a, t.Appx)) || ProgrammePresent(t, c) ? "Installée" : "Absente";
            }
            // Service(s) absent(s) de ce Windows : rien à faire.
            if (t.Services.Count > 0 && t.Registre.Count == 0 && t.Services.All(s => !c.Registre.CleExiste(Detection.CleServices + s.Nom))) return "Absent";
            bool? fait = Detection.Evaluer(t, c);
            if (fait == true) return "Déjà en place";
            if (t.Irreversible) return "";
            return "Non appliqué";   // pas fait, ou impossible à lire : jamais « Déjà fait » au hasard
        }

        // Programme de bureau qui remplace l'appli du Store (ex. la nouvelle version de Copilot) : son entrée de désinstallation,
        // pour tout le PC (64 ou 32 bits), comme la cherche le moteur (Get-EntreeProgramme).
        public static bool ProgrammePresent(Reglage t, Detection.Contexte c)
        {
            if (string.IsNullOrEmpty(t.Programme)) return false;
            try
            {
                foreach (string racine in new[] { @"HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\", @"HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\" })
                    if (c.Registre.CleExiste(racine + t.Programme)) return true;
            }
            catch { }
            return false;
        }

        // Liste des applis installées (Get-AppxPackage, dans un fil à part : quelques secondes au premier lancement).
        public static void LireAppx()
        {
            long debut = ecritures;
            HashSet<string> lus = null;
            U.Fond(delegate
            {
                var noms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                try
                {
                    var iss = System.Management.Automation.Runspaces.InitialSessionState.CreateDefault2();
                    iss.ExecutionPolicy = Microsoft.PowerShell.ExecutionPolicy.Bypass;
                    using (var rs = System.Management.Automation.Runspaces.RunspaceFactory.CreateRunspace(iss))
                    {
                        rs.Open();
                        using (var ps = System.Management.Automation.PowerShell.Create())
                        {
                            ps.Runspace = rs;
                            // -AllUsers peut échouer (service d'applis lent au démarrage, droits) : on relit alors pour cette session.
                            ps.AddScript("$n = @(); try { $n = @(Get-AppxPackage -AllUsers -ErrorAction Stop | ForEach-Object { $_.Name }) } catch { }; if ($n.Count -eq 0) { try { $n = @(Get-AppxPackage -ErrorAction Stop | ForEach-Object { $_.Name }) } catch { } }; $n");
                            foreach (var r in ps.Invoke()) if (r != null) noms.Add(r.ToString());
                        }
                    }
                }
                catch (Exception e) { Programme.Trace("Liste des applis : " + e.Message); }
                Programme.Trace("applis lues : " + noms.Count);
                // Aucune appli lue = lecture ratée (Windows en a toujours) : on garde la liste du registre plutôt que
                // d'afficher « Déjà supprimée » partout.
                if (noms.Count == 0) { noms = Surveillance.AppxDuRegistre(); Programme.Trace("applis lues dans le registre : " + noms.Count); }
                if (noms.Count > 0) lus = noms;
            }, delegate
            {
                // Liste posée sur le fil de la fenêtre, avec le moment où sa lecture a commencé (voir Poser).
                if (lus != null) { Appx = lus; ecrituresAppx = Math.Max(ecrituresAppx, debut); }
                Rafraichir();
            });
        }
    }
}
