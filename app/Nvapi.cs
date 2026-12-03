// Tweakium : lien direct avec le pilote Nvidia, sans le panneau de configuration Nvidia ni aucun programme en plus.
// Passe par nvapi64.dll, la bibliothèque officielle installée avec le pilote (SDK NVAPI de Nvidia, licence MIT).
// Les profils du pilote (DRS) se lisent et s'écrivent comme le fait Nvidia Profile Inspector (Orbmu2k, licence MIT) :
// mêmes fonctions, identifiants privés de Get/SetSetting avec repli sur les publics, mêmes fichiers .nip.
// Une seule session DRS est gardée ouverte. Un changement n'atteint le pilote qu'avec DRS_SaveSettings :
// en simulation, il reste dans la session en mémoire et rien n'est enregistré sur le PC.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Xml;
using Microsoft.Win32;

namespace Tweakium
{
    public class NvProfil
    {
        public string Nom;
        public bool Predefini, Global;
        public int NbApplis, NbReglages;
    }

    public class NvAppli
    {
        public string Exe, NomAffiche, Lanceur, Dossier, LigneCommande;
        public bool Predefinie, Metro;
    }

    // Un réglage tel que le pilote le donne pour un profil.
    public class NvValeur
    {
        public uint Id, Type, Lieu;            // Lieu : 0 ce profil, 1 profil global, 2 profil de base, 3 valeur par défaut du pilote
        public string NomPilote;
        public bool ActuellePredefinie, PredefinieValide;
        public object Valeur, Predefinie;      // uint, ulong, float, string ou byte[]
        public bool DansLeProfil { get { return Lieu == 0; } }
        public bool ModifieParToi { get { return Lieu == 0 && !ActuellePredefinie; } }
        public uint Dword { get { return Valeur is uint ? (uint)Valeur : 0; } }
    }

    public class NvException : Exception
    {
        public int Code;
        public NvException(string fonction, int code) : base(Nv.Message(fonction, code)) { Code = code; }
    }

    // Couleurs de sortie d'un écran (comme « Utiliser les paramètres de couleur NVIDIA » du panneau).
    public class NvCouleur
    {
        public byte Format, Colorimetrie, Plage;   // Format : 0 RGB, 1 YCbCr 4:2:2, 2 YCbCr 4:4:4, 3 YCbCr 4:2:0 ; Plage : 0 complète, 1 limitée
        public uint Bpc, Politique, Profondeur;    // Bpc : 1 = 6, 2 = 8, 3 = 10, 4 = 12, 5 = 16 bits ; Politique : 0 = toi, 1 = Nvidia choisit
    }

    // Résultat d'un passage sur tous les profils.
    public class NvScan
    {
        public int Total;
        public List<string> Modifies = new List<string>();                         // profils changés ou créés par toi
        public Dictionary<uint, HashSet<uint>> Vues = new Dictionary<uint, HashSet<uint>>();   // valeurs posées par Nvidia
        public Dictionary<uint, int> Profils = new Dictionary<uint, int>();       // nombre de profils qui posent chaque réglage
    }

    public static class Nv
    {
        public const uint DWORD = 0, BINAIRE = 1, CHAINE = 2, WCHAINE = 3, QWORD = 4, FLOTTANT = 5;
        public const int OK = 0, FIN = -7, VERSION_STRUCT = -9, PAS_ADMIN = -137, REGLAGE_ABSENT = -160, PROFIL_ABSENT = -163, NOM_PRIS = -164, EXE_ABSENT = -166, EXE_PRIS = -167;

        const int TAILLE_REGLAGE = 12320, TAILLE_PROFIL = 4116, TAILLE_APPLI4 = 20492, TAILLE_APPLI3 = 16396, TAILLE_VALEURS = 414112, TAILLE_TEXTE = 4096;
        static readonly uint VER_REGLAGE = 12320 | (1u << 16), VER_PROFIL = 4116 | (1u << 16), VER_APPLI4 = 20492 | (4u << 16), VER_APPLI3 = 16396 | (3u << 16);
        static readonly uint VER_VALEURS = 414112 | (1u << 16), VER_COULEUR = 24 | (5u << 16), VER_VRR = 24 | (1u << 16);

        // ----- Fonctions de nvapi64.dll (appelées par leur numéro, comme le fait le SDK) -----
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate IntPtr DQuery(uint id);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int D0();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DS(IntPtr s);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DSP(IntPtr s, IntPtr p);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DSPP(IntPtr s, IntPtr p, IntPtr q);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DSPPP(IntPtr s, IntPtr p, IntPtr q, IntPtr r);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DRefH(ref IntPtr h);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DSRefH(IntPtr s, ref IntPtr h);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DSPRefH(IntPtr s, IntPtr p, ref IntPtr h);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DSURefH(IntPtr s, uint i, ref IntPtr h);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DSRefU(IntPtr s, ref uint n);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DSPU(IntPtr s, IntPtr p, uint id);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DGet(IntPtr s, IntPtr p, uint id, IntPtr reglage, ref uint x);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DSet(IntPtr s, IntPtr p, IntPtr reglage, uint x, uint y);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DEnum(IntPtr s, IntPtr p, uint debut, ref uint nombre, IntPtr tampon);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DFindApp(IntPtr s, IntPtr nom, ref IntPtr p, IntPtr appli);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DPRefU(IntPtr tampon, ref uint n);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DURefUP(uint id, ref uint n, IntPtr tampon);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DUP(uint id, IntPtr tampon);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DRefUP(ref uint v, IntPtr tampon);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DRefU(ref uint v);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DIP(int code, IntPtr tampon);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DHP(IntPtr h, IntPtr tampon);

        [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr LoadLibraryEx(string fichier, IntPtr h, uint drapeaux);
        [DllImport("kernel32", CharSet = CharSet.Ansi, ExactSpelling = true)] static extern IntPtr GetProcAddress(IntPtr h, string nom);
        [DllImport("kernel32")] static extern bool FreeLibrary(IntPtr h);

        static readonly object verrou = new object();
        static bool essaye;
        static IntPtr dll, session;
        static DQuery query;
        static DS fDetruire, fCharger, fEnregistrer, fToutRemettre;
        static DSP fChargerFichier, fSauverFichier, fSupprimerProfil, fRemettreProfil;
        static DSPP fInfoProfil, fCreerAppli, fSupprimerAppliEx, fSupprimerAppli;
        static DRefH fCreerSession;
        static DSRefH fProfilGlobal, fProfilBase;
        static DSPRefH fCreerProfil, fTrouverProfil;
        static DSURefH fEnumProfils;
        static DSRefU fNbProfils;
        static DSPU fEffacerReglage, fRemettreReglage;
        static DGet fLire;
        static DSet fEcrire;
        static DEnum fEnumReglages, fEnumApplis;
        static DFindApp fTrouverAppli;
        static DPRefU fIdsDisponibles, fGpus;
        static DURefUP fValeursPossibles;
        static DUP fNomDeId, fCouleur, fVrr;
        static DRefUP fVersion;
        static DRefU fEcranPrincipal;
        static DPRefU fIdEcranParNom;      // (const char* nom, NvU32* id)
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DGetConfig(ref uint n, IntPtr chemins);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DSetConfig(uint n, IntPtr chemins, uint drapeaux);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DTiming(uint ecran, IntPtr entree, IntPtr timing);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DIdsP(IntPtr ids, uint n, IntPtr cd);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DIdsUU(IntPtr ids, uint n, uint a, uint b);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DIds(IntPtr ids, uint n);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DUUP(uint ecran, uint i, IntPtr cd);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DNomH(IntPtr nom, ref IntPtr h);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DHUP(IntPtr h, uint sortie, IntPtr info);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DHUU(IntPtr h, uint sortie, uint niveau);
        static DGetConfig fLireConfig;
        static DSetConfig fEcrireConfig;
        static DTiming fTiming;
        static DIdsP fEssayerPerso, fSupprimerPerso;
        static DIdsUU fGarderPerso;
        static DIds fAnnulerPerso;
        static DUUP fEnumPerso;
        static DNomH fPoignee;
        static DHUP fInfoVibrance, fInfoTeinte;
        static DHUU fVibrance, fTeinte;
        static DIP fMessage;
        static DHP fNomGpu;
        static bool modifieEnSimulation;

        public static bool Pret { get; private set; }
        public static string Raison = "Le lien avec le pilote Nvidia n'est pas encore ouvert.";
        public static string VersionPilote = "", Branche = "", NomCarte = "", CheminDll = "";

        // ----- Ouverture -----
        public static bool Demarrer()
        {
            lock (verrou)
            {
                if (essaye) return Pret;
                essaye = true;
                var chemins = new List<string>();
                string magasin = DllDuMagasin();
                if (magasin != null) chemins.Add(magasin);
                chemins.Add("nvapi64.dll");
                foreach (string c in chemins)
                {
                    try
                    {
                        IntPtr h = LoadLibraryEx(c, IntPtr.Zero, c.Contains("\\") ? 8u : 0u);   // 8 = LOAD_WITH_ALTERED_SEARCH_PATH
                        if (h == IntPtr.Zero) { Raison = "nvapi64.dll introuvable : le pilote Nvidia n'est pas installé."; continue; }
                        IntPtr q = GetProcAddress(h, "nvapi_QueryInterface");
                        if (q == IntPtr.Zero) { FreeLibrary(h); Raison = "nvapi64.dll ne répond pas comme prévu."; continue; }
                        query = (DQuery)Marshal.GetDelegateForFunctionPointer(q, typeof(DQuery));
                        var init = F<D0>(0x0150E828, 0);
                        int r = init == null ? -1 : init();
                        if (r != OK)
                        {
                            Raison = r == -6 ? "Aucune carte graphique Nvidia en marche sur ce PC." : "Le pilote Nvidia n'a pas répondu (code " + r + ").";
                            query = null; FreeLibrary(h); continue;
                        }
                        dll = h; CheminDll = c;
                        break;
                    }
                    catch (Exception e) { Raison = "Lien avec le pilote impossible : " + e.Message; }
                }
                if (dll == IntPtr.Zero) { Programme.Trace("Nvidia : " + Raison); return false; }

                fMessage = F<DIP>(0x6C2D048C, 0);
                fVersion = F<DRefUP>(0x2926AAAD, 0);
                fCreerSession = F<DRefH>(0x0694D52E, 0);
                fDetruire = F<DS>(0xDAD9CFF8, 0);
                fCharger = F<DS>(0x375DBD6B, 0);
                fEnregistrer = F<DS>(0xFCBC7E14, 0);
                fChargerFichier = F<DSP>(0xD3EDE889, 0);
                fSauverFichier = F<DSP>(0x2BE25DF8, 0);
                fCreerProfil = F<DSPRefH>(0xCC176068, 0);
                fSupprimerProfil = F<DSP>(0x17093206, 0);
                fProfilGlobal = F<DSRefH>(0x617BFF9F, 0);
                fInfoProfil = F<DSPP>(0x61CD6FD6, 0);
                fTrouverProfil = F<DSPRefH>(0x7E4A9A0B, 0);
                fEnumProfils = F<DSURefH>(0xBC371EE0, 0);
                fNbProfils = F<DSRefU>(0x1DAE4FBC, 0);
                fCreerAppli = F<DSPP>(0x4347A9DE, 0);
                fSupprimerAppliEx = F<DSPP>(0xC5EA85A1, 0);
                fSupprimerAppli = F<DSPP>(0x2C694BC6, 0);
                fEnumApplis = F<DEnum>(0x7FA2173A, 0);
                fTrouverAppli = F<DFindApp>(0xEEE566B2, 0);
                fEcrire = F<DSet>(0x8A2CF5F5, 0x577DD202);
                fLire = F<DGet>(0xEA99498D, 0x73BF8338);
                fEnumReglages = F<DEnum>(0xCFD6983E, 0xAE3039DA);
                fIdsDisponibles = F<DPRefU>(0xE5DE48E5, 0xF020614A);
                fValeursPossibles = F<DURefUP>(0x2EC39F90, 0);
                fNomDeId = F<DUP>(0x1EB13791, 0xD61CBE6E);
                fEffacerReglage = F<DSPU>(0xD20D29DF, 0xE4A26362);
                fToutRemettre = F<DS>(0x5927B094, 0);
                fRemettreProfil = F<DSP>(0xFA5F6134, 0);
                fRemettreReglage = F<DSPU>(0x7DD5B261, 0x53F0381E);
                fProfilBase = F<DSRefH>(0xDA8466A0, 0);
                fGpus = F<DPRefU>(0xE5AC921F, 0);
                fNomGpu = F<DHP>(0xCEEE8E9F, 0);
                fCouleur = F<DUP>(0x92F9D80D, 0);
                fIdEcranParNom = F<DPRefU>(0xAE457190, 0);
                fEcranPrincipal = F<DRefU>(0x1E9D8A31, 0);
                fVrr = F<DUP>(0xDF8FDA57, 0);
                fLireConfig = F<DGetConfig>(0x11ABCCF8, 0);
                fEcrireConfig = F<DSetConfig>(0x5D8CF8DE, 0);
                fTiming = F<DTiming>(0x175167E9, 0);
                fEssayerPerso = F<DIdsP>(0x1F7DB630, 0);
                fSupprimerPerso = F<DIdsP>(0x552E5B9B, 0);
                fGarderPerso = F<DIdsUU>(0x49882876, 0);
                fAnnulerPerso = F<DIds>(0xCBBD40F0, 0);
                fEnumPerso = F<DUUP>(0xA2072D59, 0);
                fPoignee = F<DNomH>(0x35C29134, 0);
                // Vibrance numérique et teinte : fonctions que Nvidia ne documente pas (celles du panneau). Absentes = ligne grisée.
                fInfoVibrance = F<DHUP>(0x4085DE45, 0);
                fVibrance = F<DHUU>(0x172409B4, 0);
                fInfoTeinte = F<DHUP>(0x95B64341, 0);
                fTeinte = F<DHUU>(0xF5A0F22C, 0);

                // Version du pilote et nom de la carte (pour l'en-tête de la page).
                try
                {
                    IntPtr t = Marshal.AllocHGlobal(64);
                    try
                    {
                        uint v = 0;
                        if (fVersion != null && fVersion(ref v, t) == OK)
                        {
                            VersionPilote = (v / 100) + "." + (v % 100).ToString("00");
                            Branche = Marshal.PtrToStringAnsi(t) ?? "";
                        }
                        if (fGpus != null && fNomGpu != null)
                        {
                            IntPtr gpus = Marshal.AllocHGlobal(64 * IntPtr.Size);
                            try
                            {
                                uint n = 0;
                                if (fGpus(gpus, ref n) == OK && n > 0)
                                {
                                    Zero(t, 64);
                                    if (fNomGpu(Marshal.ReadIntPtr(gpus), t) == OK) NomCarte = (Marshal.PtrToStringAnsi(t) ?? "").Trim();
                                }
                            }
                            finally { Marshal.FreeHGlobal(gpus); }
                        }
                    }
                    finally { Marshal.FreeHGlobal(t); }
                }
                catch (Exception e) { Programme.Trace("Nvidia : version : " + e.Message); }
                if (fCreerSession == null || fLire == null || fEcrire == null) { Raison = "Ce pilote Nvidia ne donne pas accès aux profils."; return false; }
                Pret = true;
                Raison = null;
                Programme.Trace("Nvidia : pilote " + VersionPilote + " (" + Branche + "), " + NomCarte + ", " + CheminDll);
                return true;
            }
        }

        // nvapi64.dll du pilote en service (dossier du magasin de pilotes) : celle de System32 peut dater d'un ancien pilote.
        static string DllDuMagasin()
        {
            try
            {
                const string cle = @"HKLM:\SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";
                foreach (string s in Reg.SousCles(cle))
                {
                    string c = cle + "\\" + s;
                    if ((Reg.Chaine(c, "ProviderName") ?? "").IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    var um = Reg.Valeur(c, "UserModeDriverName") as string[];
                    if (um == null || um.Length == 0 || string.IsNullOrEmpty(um[0])) continue;
                    string dossier = Path.GetDirectoryName(Environment.ExpandEnvironmentVariables(um[0]));
                    if (string.IsNullOrEmpty(dossier)) continue;
                    string f = Path.Combine(dossier, "nvapi64.dll");
                    if (File.Exists(f)) return f;
                }
            }
            catch (Exception e) { Programme.Trace("Nvidia : magasin de pilotes : " + e.Message); }
            return null;
        }

        static T F<T>(uint id, uint repli) where T : class
        {
            IntPtr p = query(id);
            if (p == IntPtr.Zero && repli != 0) p = query(repli);
            return p == IntPtr.Zero ? null : Marshal.GetDelegateForFunctionPointer(p, typeof(T)) as T;
        }

        public static string Message(string fonction, int code)
        {
            switch (code)
            {
                case PAS_ADMIN: return "Il faut lancer Tweakium en administrateur pour changer ce réglage.";
                case PROFIL_ABSENT: return "Ce profil n'existe pas (ou plus).";
                case NOM_PRIS: return "Un profil porte déjà ce nom.";
                case EXE_PRIS: return "Ce programme est déjà rangé dans un autre profil.";
                case EXE_ABSENT: return "Ce programme n'est pas dans ce profil.";
                case REGLAGE_ABSENT: return "Ce réglage n'existe pas dans ce profil.";
            }
            string texte = "";
            try
            {
                if (fMessage != null)
                {
                    IntPtr t = Marshal.AllocHGlobal(64);
                    try { Zero(t, 64); if (fMessage(code, t) == OK) texte = Marshal.PtrToStringAnsi(t) ?? ""; }
                    finally { Marshal.FreeHGlobal(t); }
                }
            }
            catch { }
            return "Le pilote Nvidia a refusé (" + fonction + ", code " + code + (texte.Length > 0 ? " : " + texte : "") + ").";
        }

        static void V(int r, string fonction) { if (r != OK) throw new NvException(fonction, r); }

        static void Exiger()
        {
            if (!Demarrer()) throw new InvalidOperationException(Raison ?? "Pilote Nvidia absent.");
        }

        // ----- Mémoire non gérée -----
        static void Zero(IntPtr p, int n)
        {
            var z = new byte[Math.Min(n, 65536)];
            for (int i = 0; i < n; i += z.Length) Marshal.Copy(z, 0, p + i, Math.Min(z.Length, n - i));
        }
        static IntPtr Alloue(int n) { IntPtr p = Marshal.AllocHGlobal(n); Zero(p, n); return p; }
        static void EcrireTexte(IntPtr p, string s, int max)
        {
            s = s ?? "";
            if (s.Length > max - 1) s = s.Substring(0, max - 1);
            var b = Encoding.Unicode.GetBytes(s + "\0");
            Marshal.Copy(b, 0, p, b.Length);
        }
        static IntPtr Texte(string s) { IntPtr p = Alloue(TAILLE_TEXTE); EcrireTexte(p, s, 2048); return p; }
        static string LireTexte(IntPtr p) { return Marshal.PtrToStringUni(p) ?? ""; }

        // ----- Session -----
        static IntPtr S()
        {
            Exiger();
            if (session != IntPtr.Zero) return session;
            IntPtr h = IntPtr.Zero;
            V(fCreerSession(ref h), "DRS_CreateSession");
            int r = fCharger(h);
            if (r != OK) { fDetruire(h); V(r, "DRS_LoadSettings"); }
            session = h;
            return h;
        }

        // Relit les profils du pilote (changements faits ailleurs). En simulation, garde les changements simulés.
        public static void Recharger()
        {
            lock (verrou)
            {
                if (session == IntPtr.Zero || (Programme.Simulation && modifieEnSimulation)) return;
                try { fDetruire(session); } catch { }
                session = IntPtr.Zero;
            }
        }

        // Enregistre la session dans le pilote (sauf en simulation).
        static void Enregistrer(string quoi)
        {
            if (Programme.Simulation)
            {
                modifieEnSimulation = true;
                Journal.Ecrire("Simulation : Nvidia, " + quoi + " (rien n'est enregistré dans le pilote).");
                return;
            }
            V(fEnregistrer(session), "DRS_SaveSettings");
            Journal.Ecrire("Nvidia : " + quoi + ".");
        }

        // Profil par son nom ; null ou vide = profil global (celui de « Tous les jeux »).
        static IntPtr P(string nom)
        {
            IntPtr s = S(), h = IntPtr.Zero;
            if (string.IsNullOrEmpty(nom)) { V(fProfilGlobal(s, ref h), "DRS_GetCurrentGlobalProfile"); return h; }
            IntPtr t = Texte(nom);
            try { V(fTrouverProfil(s, t, ref h), "DRS_FindProfileByName"); }
            finally { Marshal.FreeHGlobal(t); }
            return h;
        }

        static NvProfil LireProfil(IntPtr s, IntPtr h, IntPtr tampon)
        {
            Zero(tampon, TAILLE_PROFIL);
            Marshal.WriteInt32(tampon, 0, (int)VER_PROFIL);
            V(fInfoProfil(s, h, tampon), "DRS_GetProfileInfo");
            return new NvProfil
            {
                Nom = LireTexte(tampon + 4),
                Predefini = Marshal.ReadInt32(tampon, 4104) != 0,
                NbApplis = Marshal.ReadInt32(tampon, 4108),
                NbReglages = Marshal.ReadInt32(tampon, 4112)
            };
        }

        // ----- Profils -----
        public static string NomProfilGlobal()
        {
            lock (verrou)
            {
                IntPtr s = S(), h = P(null), t = Alloue(TAILLE_PROFIL);
                try { return LireProfil(s, h, t).Nom; }
                finally { Marshal.FreeHGlobal(t); }
            }
        }

        public static List<NvProfil> Profils()
        {
            lock (verrou)
            {
                var l = new List<NvProfil>();
                IntPtr s = S(), t = Alloue(TAILLE_PROFIL);
                try
                {
                    string global = "";
                    IntPtr hg = IntPtr.Zero;
                    if (fProfilGlobal(s, ref hg) == OK) global = LireProfil(s, hg, t).Nom;
                    for (uint i = 0; ; i++)
                    {
                        IntPtr h = IntPtr.Zero;
                        int r = fEnumProfils(s, i, ref h);
                        if (r == FIN) break;
                        V(r, "DRS_EnumProfiles");
                        var p = LireProfil(s, h, t);
                        p.Global = p.Nom == global;
                        l.Add(p);
                    }
                }
                finally { Marshal.FreeHGlobal(t); }
                return l;
            }
        }

        public static NvProfil InfoProfil(string nom)
        {
            lock (verrou)
            {
                IntPtr t = Alloue(TAILLE_PROFIL);
                try
                {
                    var p = LireProfil(S(), P(nom), t);
                    p.Global = string.IsNullOrEmpty(nom);
                    return p;
                }
                finally { Marshal.FreeHGlobal(t); }
            }
        }

        public static bool ProfilExiste(string nom)
        {
            lock (verrou)
            {
                IntPtr s = S(), h = IntPtr.Zero, t = Texte(nom);
                try { return fTrouverProfil(s, t, ref h) == OK; }
                finally { Marshal.FreeHGlobal(t); }
            }
        }

        public static void CreerProfil(string nom)
        {
            lock (verrou)
            {
                IntPtr s = S(), h = IntPtr.Zero, t = Alloue(TAILLE_PROFIL);
                try
                {
                    Marshal.WriteInt32(t, 0, (int)VER_PROFIL);
                    EcrireTexte(t + 4, nom, 2048);
                    V(fCreerProfil(s, t, ref h), "DRS_CreateProfile");
                }
                finally { Marshal.FreeHGlobal(t); }
                Enregistrer("profil « " + nom + " » créé");
            }
        }

        public static void SupprimerProfil(string nom)
        {
            lock (verrou)
            {
                IntPtr s = S();
                V(fSupprimerProfil(s, P(nom)), "DRS_DeleteProfile");
                Enregistrer("profil « " + nom + " » supprimé");
            }
        }

        // Remet un profil comme le pilote l'a livré (ses réglages à toi sont effacés).
        public static void RemettreProfil(string nom)
        {
            lock (verrou)
            {
                IntPtr s = S();
                V(fRemettreProfil(s, P(nom)), "DRS_RestoreProfileDefault");
                Enregistrer("profil « " + (nom ?? "global") + " » remis par défaut");
            }
        }

        // Remet tous les profils du pilote comme à l'installation.
        public static void ToutRemettre()
        {
            lock (verrou)
            {
                IntPtr s = S();
                V(fToutRemettre(s), "DRS_RestoreAllDefaults");
                Enregistrer("tous les profils remis par défaut");
            }
        }

        // ----- Programmes d'un profil -----
        static NvAppli LireAppli(IntPtr a)
        {
            return new NvAppli
            {
                Predefinie = Marshal.ReadInt32(a, 4) != 0,
                Exe = LireTexte(a + 8),
                NomAffiche = LireTexte(a + 4104),
                Lanceur = LireTexte(a + 8200),
                Dossier = LireTexte(a + 12296),
                Metro = (Marshal.ReadInt32(a, 16392) & 1) != 0,
                LigneCommande = LireTexte(a + 16396)
            };
        }

        public static List<NvAppli> Applis(string profil)
        {
            lock (verrou)
            {
                var l = new List<NvAppli>();
                IntPtr s = S(), h = P(profil);
                const int lot = 64;
                IntPtr t = Marshal.AllocHGlobal(lot * TAILLE_APPLI4);
                try
                {
                    uint debut = 0;
                    while (true)
                    {
                        Zero(t, lot * TAILLE_APPLI4);
                        for (int i = 0; i < lot; i++) Marshal.WriteInt32(t, i * TAILLE_APPLI4, (int)VER_APPLI4);
                        uint n = lot;
                        int r = fEnumApplis(s, h, debut, ref n, t);
                        if (r == FIN) break;
                        V(r, "DRS_EnumApplications");
                        for (int i = 0; i < n; i++) l.Add(LireAppli(t + i * TAILLE_APPLI4));
                        if (n < lot) break;
                        debut += n;
                    }
                }
                finally { Marshal.FreeHGlobal(t); }
                return l;
            }
        }

        // Profil où le pilote range un programme (null = aucun, il suit le profil global).
        public static string ProfilDe(string exe)
        {
            lock (verrou)
            {
                IntPtr s = S(), h = IntPtr.Zero, n = Texte(exe), a = Alloue(TAILLE_APPLI4);
                try
                {
                    Marshal.WriteInt32(a, 0, (int)VER_APPLI4);
                    int r = fTrouverAppli(s, n, ref h, a);
                    if (r == EXE_ABSENT || r == PROFIL_ABSENT || h == IntPtr.Zero) return null;
                    V(r, "DRS_FindApplicationByName");
                    IntPtr t = Alloue(TAILLE_PROFIL);
                    try { return LireProfil(s, h, t).Nom; }
                    finally { Marshal.FreeHGlobal(t); }
                }
                finally { Marshal.FreeHGlobal(n); Marshal.FreeHGlobal(a); }
            }
        }

        public static void AjouterAppli(string profil, string exe)
        {
            lock (verrou)
            {
                IntPtr s = S(), h = P(profil);
                int r;
                IntPtr a = Alloue(TAILLE_APPLI4);
                try
                {
                    Marshal.WriteInt32(a, 0, (int)VER_APPLI4);
                    EcrireTexte(a + 8, exe, 2048);
                    r = fCreerAppli(s, h, a);
                    if (r == VERSION_STRUCT)
                    {
                        // Ancien pilote : même chose avec la structure version 3.
                        Zero(a, TAILLE_APPLI4);
                        Marshal.WriteInt32(a, 0, (int)VER_APPLI3);
                        EcrireTexte(a + 8, exe, 2048);
                        r = fCreerAppli(s, h, a);
                    }
                }
                finally { Marshal.FreeHGlobal(a); }
                V(r, "DRS_CreateApplication");
                Enregistrer(exe + " ajouté au profil « " + (profil ?? "global") + " »");
            }
        }

        public static void RetirerAppli(string profil, NvAppli app)
        {
            lock (verrou)
            {
                IntPtr s = S(), h = P(profil);
                int r = -1;
                if (fSupprimerAppliEx != null)
                {
                    IntPtr a = Alloue(TAILLE_APPLI4);
                    try
                    {
                        Marshal.WriteInt32(a, 0, (int)VER_APPLI4);
                        Marshal.WriteInt32(a, 4, app.Predefinie ? 1 : 0);
                        EcrireTexte(a + 8, app.Exe, 2048);
                        EcrireTexte(a + 4104, app.NomAffiche, 2048);
                        EcrireTexte(a + 8200, app.Lanceur, 2048);
                        EcrireTexte(a + 12296, app.Dossier, 2048);
                        Marshal.WriteInt32(a, 16392, app.Metro ? 1 : 0);
                        EcrireTexte(a + 16396, app.LigneCommande, 2048);
                        r = fSupprimerAppliEx(s, h, a);
                    }
                    finally { Marshal.FreeHGlobal(a); }
                }
                if (r != OK)
                {
                    IntPtr n = Texte(app.Exe);
                    try { r = fSupprimerAppli(s, h, n); }
                    finally { Marshal.FreeHGlobal(n); }
                }
                V(r, "DRS_DeleteApplication");
                Enregistrer(app.Exe + " retiré du profil « " + (profil ?? "global") + " »");
            }
        }

        // ----- Réglages -----
        static object LireUnion(IntPtr u, uint type)
        {
            switch (type)
            {
                case DWORD: return (uint)Marshal.ReadInt32(u);
                case QWORD: return (ulong)Marshal.ReadInt64(u);
                case FLOTTANT: return BitConverter.ToSingle(BitConverter.GetBytes(Marshal.ReadInt32(u)), 0);
                case WCHAINE: return LireTexte(u);
                case CHAINE: return Marshal.PtrToStringAnsi(u) ?? "";
                case BINAIRE:
                    {
                        int n = Math.Max(0, Math.Min(4096, Marshal.ReadInt32(u)));
                        var b = new byte[n];
                        Marshal.Copy(u + 4, b, 0, n);
                        return b;
                    }
            }
            return null;
        }

        static void EcrireUnion(IntPtr u, uint type, object v)
        {
            switch (type)
            {
                case DWORD: Marshal.WriteInt32(u, unchecked((int)Convert.ToUInt32(v, CultureInfo.InvariantCulture))); break;
                case QWORD: Marshal.WriteInt64(u, unchecked((long)Convert.ToUInt64(v, CultureInfo.InvariantCulture))); break;
                case FLOTTANT: Marshal.WriteInt32(u, BitConverter.ToInt32(BitConverter.GetBytes(Convert.ToSingle(v, CultureInfo.InvariantCulture)), 0)); break;
                case WCHAINE: EcrireTexte(u, Convert.ToString(v, CultureInfo.InvariantCulture), 2048); break;
                case CHAINE:
                    {
                        var b = Encoding.Default.GetBytes((Convert.ToString(v, CultureInfo.InvariantCulture) ?? "") + "\0");
                        Marshal.Copy(b, 0, u, Math.Min(b.Length, 4096));
                        break;
                    }
                case BINAIRE:
                    {
                        var b = v as byte[] ?? new byte[0];
                        int n = Math.Min(4096, b.Length);
                        Marshal.WriteInt32(u, n);
                        Marshal.Copy(b, 0, u + 4, n);
                        break;
                    }
            }
        }

        static NvValeur LireReglage(IntPtr t)
        {
            var v = new NvValeur();
            v.NomPilote = LireTexte(t + 4);
            v.Id = (uint)Marshal.ReadInt32(t, 4100);
            v.Type = (uint)Marshal.ReadInt32(t, 4104);
            v.Lieu = (uint)Marshal.ReadInt32(t, 4108);
            v.ActuellePredefinie = Marshal.ReadInt32(t, 4112) != 0;
            v.PredefinieValide = Marshal.ReadInt32(t, 4116) != 0;
            if (v.PredefinieValide) v.Predefinie = LireUnion(t + 4120, v.Type);
            v.Valeur = LireUnion(t + 8220, v.Type);
            return v;
        }

        // Réglages posés dans ce profil (par toi ou par Nvidia).
        public static List<NvValeur> Reglages(string profil)
        {
            lock (verrou) { IntPtr s = S(); return ReglagesDe(s, P(profil)); }
        }

        // Le tampon est taillé sur le nombre de réglages du profil (un réglage pèse 12 Ko côté pilote).
        static List<NvValeur> ReglagesDe(IntPtr s, IntPtr h)
        {
            var l = new List<NvValeur>();
            int nb;
            IntPtr ti = Alloue(TAILLE_PROFIL);
            try { nb = LireProfil(s, h, ti).NbReglages; }
            finally { Marshal.FreeHGlobal(ti); }
            if (nb <= 0) return l;
            int lot = Math.Min(nb, 128);
            IntPtr t = Marshal.AllocHGlobal(lot * TAILLE_REGLAGE);
            try
            {
                uint debut = 0;
                while (true)
                {
                    Zero(t, lot * TAILLE_REGLAGE);
                    for (int i = 0; i < lot; i++) Marshal.WriteInt32(t, i * TAILLE_REGLAGE, (int)VER_REGLAGE);
                    uint n = (uint)lot;
                    int r = fEnumReglages(s, h, debut, ref n, t);
                    if (r == FIN) break;
                    V(r, "DRS_EnumSettings");
                    for (int i = 0; i < n; i++) l.Add(LireReglage(t + i * TAILLE_REGLAGE));
                    if (n < lot) break;
                    debut += n;
                }
            }
            finally { Marshal.FreeHGlobal(t); }
            return l;
        }

        // Passe sur tous les profils (comme « Scan » de Profile Inspector) : ceux que tu as changés ou créés,
        // et les valeurs que Nvidia pose dans ses profils (proposées ensuite dans les listes).
        public static NvScan Scanner(Action<int, int> progres)
        {
            var res = new NvScan();
            var profils = Profils();
            res.Total = profils.Count;
            int i = 0;
            foreach (var p in profils)
            {
                i++;
                if (progres != null && (i % 150 == 0 || i == profils.Count)) progres(i, profils.Count);
                if (p.NbReglages == 0) { if (!p.Predefini && !p.Global) res.Modifies.Add(p.Nom); continue; }
                List<NvValeur> rs;
                lock (verrou)
                {
                    try { IntPtr s = S(); rs = ReglagesDe(s, P(p.Nom)); }
                    catch (Exception e) { Programme.Trace("Nvidia, scan de " + p.Nom + " : " + e.Message); continue; }
                }
                bool change = !p.Predefini && !p.Global;
                foreach (var r in rs)
                {
                    if (r.ModifieParToi) change = true;
                    if (r.Type != DWORD) continue;
                    HashSet<uint> vues;
                    if (!res.Vues.TryGetValue(r.Id, out vues)) { vues = new HashSet<uint>(); res.Vues[r.Id] = vues; }
                    if (r.PredefinieValide && r.Predefinie is uint) vues.Add((uint)r.Predefinie);
                    else if (r.ActuellePredefinie && r.Valeur is uint) vues.Add((uint)r.Valeur);
                    if (r.Lieu == 0) { int nbp; res.Profils.TryGetValue(r.Id, out nbp); res.Profils[r.Id] = nbp + 1; }
                }
                if (change) res.Modifies.Add(p.Nom);
            }
            return res;
        }

        // Valeur d'un réglage pour un profil (héritée du profil global si le profil ne la fixe pas) ; null si aucune.
        public static NvValeur Lire(string profil, uint id)
        {
            lock (verrou)
            {
                IntPtr s = S(), h = P(profil), t = Alloue(TAILLE_REGLAGE);
                try
                {
                    Marshal.WriteInt32(t, 0, (int)VER_REGLAGE);
                    uint x = 0;
                    int r = fLire(s, h, id, t, ref x);
                    if (r == REGLAGE_ABSENT) return null;
                    V(r, "DRS_GetSetting");
                    return LireReglage(t);
                }
                finally { Marshal.FreeHGlobal(t); }
            }
        }

        public static void Ecrire(string profil, uint id, uint valeur) { Ecrire(profil, id, DWORD, valeur, true); }

        public static void Ecrire(string profil, uint id, uint type, object valeur, bool enregistrer)
        {
            lock (verrou)
            {
                IntPtr s = S(), h = P(profil), t = Alloue(TAILLE_REGLAGE);
                try
                {
                    Marshal.WriteInt32(t, 0, (int)VER_REGLAGE);
                    Marshal.WriteInt32(t, 4100, unchecked((int)id));
                    Marshal.WriteInt32(t, 4104, (int)type);
                    Marshal.WriteInt32(t, 4108, 0);
                    EcrireUnion(t + 8220, type, valeur);
                    V(fEcrire(s, h, t, 0, 0), "DRS_SetSetting");
                }
                finally { Marshal.FreeHGlobal(t); }
                if (enregistrer) Enregistrer("réglage 0x" + id.ToString("X8") + " = " + Afficher(type, valeur) + " (profil « " + (profil ?? "global") + " »)");
            }
        }

        // Plusieurs réglages DWORD d'un coup, enregistrés une seule fois.
        public static void EcrireLot(string profil, IList<KeyValuePair<uint, uint>> valeurs, string quoi)
        {
            lock (verrou)
            {
                foreach (var kv in valeurs) Ecrire(profil, kv.Key, DWORD, kv.Value, false);
                Enregistrer(quoi);
            }
        }

        // Remet un réglage comme Nvidia l'a prévu pour ce profil (ta valeur est effacée).
        public static void Effacer(string profil, uint id) { Effacer(profil, id, true); }
        static void Effacer(string profil, uint id, bool enregistrer)
        {
            lock (verrou)
            {
                IntPtr s = S(), h = P(profil);
                int r = fRemettreReglage(s, h, id);
                if (r != OK && r != REGLAGE_ABSENT && fEffacerReglage != null) r = fEffacerReglage(s, h, id);
                if (r != OK && r != REGLAGE_ABSENT) V(r, "DRS_RestoreProfileDefaultSetting");
                if (enregistrer) Enregistrer("réglage 0x" + id.ToString("X8") + " remis par défaut (profil « " + (profil ?? "global") + " »)");
            }
        }

        public static void EffacerLot(string profil, IEnumerable<uint> ids, string quoi)
        {
            lock (verrou)
            {
                foreach (uint id in ids) Effacer(profil, id, false);
                Enregistrer(quoi);
            }
        }

        public static string Afficher(uint type, object v)
        {
            if (v == null) return "";
            if (type == DWORD) return "0x" + Convert.ToUInt32(v, CultureInfo.InvariantCulture).ToString("X8");
            if (type == QWORD) return "0x" + Convert.ToUInt64(v, CultureInfo.InvariantCulture).ToString("X16");
            if (type == BINAIRE) { var b = v as byte[]; return b == null ? "" : BitConverter.ToString(b).Replace("-", " "); }
            if (type == FLOTTANT) return Convert.ToSingle(v, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
            return "« " + v + " »";
        }

        // ----- Ce que le pilote connaît -----
        public static uint[] IdsConnus()
        {
            lock (verrou)
            {
                Exiger();
                if (fIdsDisponibles == null) return new uint[0];
                uint n = 8192;
                IntPtr t = Alloue((int)n * 4);
                try
                {
                    int r = fIdsDisponibles(t, ref n);
                    if (r != OK) return new uint[0];
                    var ids = new uint[n];
                    for (int i = 0; i < n; i++) ids[i] = (uint)Marshal.ReadInt32(t, i * 4);
                    return ids;
                }
                finally { Marshal.FreeHGlobal(t); }
            }
        }

        public static string NomDuPilote(uint id)
        {
            lock (verrou)
            {
                Exiger();
                if (fNomDeId == null) return null;
                IntPtr t = Alloue(TAILLE_TEXTE);
                try { return fNomDeId(id, t) == OK ? LireTexte(t) : null; }
                finally { Marshal.FreeHGlobal(t); }
            }
        }

        // Valeurs que le pilote propose pour un réglage (sans leur nom), sa valeur par défaut et son type.
        public static List<object> ValeursPossibles(uint id, out object defaut, out uint type)
        {
            defaut = null; type = DWORD;
            var l = new List<object>();
            lock (verrou)
            {
                Exiger();
                if (fValeursPossibles == null) return l;
                IntPtr t = Alloue(TAILLE_VALEURS);
                try
                {
                    Marshal.WriteInt32(t, 0, (int)VER_VALEURS);
                    uint n = 100;
                    if (fValeursPossibles(id, ref n, t) != OK) return l;
                    type = (uint)Marshal.ReadInt32(t, 8);
                    defaut = LireUnion(t + 12, type);
                    for (int i = 0; i < Math.Min(n, 100u); i++) l.Add(LireUnion(t + 4112 + i * 4100, type));
                }
                finally { Marshal.FreeHGlobal(t); }
            }
            return l;
        }

        // ----- Sauvegarde complète des profils (fichier du pilote) -----
        public static void SauverDans(string fichier)
        {
            lock (verrou)
            {
                IntPtr s = S(), t = Texte(fichier);
                try { V(fSauverFichier(s, t), "DRS_SaveSettingsToFile"); }
                finally { Marshal.FreeHGlobal(t); }
                Journal.Ecrire("Nvidia : profils sauvegardés dans " + fichier + ".");
            }
        }

        public static void ChargerDepuis(string fichier)
        {
            lock (verrou)
            {
                IntPtr s = S(), t = Texte(fichier);
                try { V(fChargerFichier(s, t), "DRS_LoadSettingsFromFile"); }
                finally { Marshal.FreeHGlobal(t); }
                Enregistrer("profils remis depuis " + fichier);
            }
        }

        // Sauvegarde automatique avant le premier changement de la session (C:\ProgramData\Tweakium\Nvidia).
        static bool sauve;
        public static string SauvegardeAuto()
        {
            if (sauve) return null;
            try
            {
                string d = Path.Combine(Programme.Dossier, "Nvidia");
                Directory.CreateDirectory(d);
                string f = Path.Combine(d, "profils-" + DateTime.Now.ToString("yyyy-MM-dd-HHmmss") + ".nvidiaProfileBackup");
                SauverDans(f);
                sauve = true;
                return f;
            }
            catch (Exception e) { Programme.Trace("Nvidia : sauvegarde automatique : " + e.Message); return null; }
        }

        // ----- Écrans : couleurs de sortie et G-SYNC -----
        public static uint IdEcran(string nomGdi)
        {
            lock (verrou)
            {
                Exiger();
                if (fIdEcranParNom == null) return 0;
                IntPtr n = Marshal.StringToHGlobalAnsi(nomGdi);
                try { uint v = 0; return fIdEcranParNom(n, ref v) == OK ? v : 0; }
                finally { Marshal.FreeHGlobal(n); }
            }
        }

        static NvCouleur Couleur(uint ecran, byte cmd, NvCouleur entree, out int code)
        {
            code = -1;
            if (fCouleur == null) return null;
            IntPtr t = Alloue(24);
            try
            {
                Marshal.WriteInt32(t, 0, (int)VER_COULEUR);
                Marshal.WriteInt16(t, 4, 24);
                Marshal.WriteByte(t, 6, cmd);
                if (entree != null)
                {
                    Marshal.WriteByte(t, 8, entree.Format);
                    Marshal.WriteByte(t, 9, entree.Colorimetrie);
                    Marshal.WriteByte(t, 10, entree.Plage);
                    Marshal.WriteInt32(t, 12, (int)entree.Bpc);
                    Marshal.WriteInt32(t, 16, (int)entree.Politique);
                    Marshal.WriteInt32(t, 20, (int)entree.Profondeur);
                }
                code = fCouleur(ecran, t);
                if (code != OK) return null;
                return new NvCouleur
                {
                    Format = Marshal.ReadByte(t, 8), Colorimetrie = Marshal.ReadByte(t, 9), Plage = Marshal.ReadByte(t, 10),
                    Bpc = (uint)Marshal.ReadInt32(t, 12), Politique = (uint)Marshal.ReadInt32(t, 16), Profondeur = (uint)Marshal.ReadInt32(t, 20)
                };
            }
            finally { Marshal.FreeHGlobal(t); }
        }

        public static NvCouleur LireCouleur(uint ecran)
        {
            lock (verrou) { Exiger(); int c; return Couleur(ecran, 1, null, out c); }
        }

        public static bool CouleurPossible(uint ecran, NvCouleur c)
        {
            lock (verrou) { Exiger(); int r; Couleur(ecran, 3, c, out r); return r == OK; }
        }

        // Applique des couleurs de sortie (politique 1 = laisser Nvidia choisir). Rien en simulation.
        public static void EcrireCouleur(uint ecran, NvCouleur c)
        {
            lock (verrou)
            {
                Exiger();
                if (Programme.Simulation) { Journal.Ecrire("Simulation : Nvidia, couleurs de l'écran changées (rien n'est appliqué)."); return; }
                int r;
                Couleur(ecran, 2, c, out r);
                V(r, "Disp_ColorControl");
                Journal.Ecrire("Nvidia : couleurs de sortie changées (format " + c.Format + ", plage " + c.Plage + ", bpc " + c.Bpc + ").");
            }
        }

        // G-SYNC d'un écran : { possible, activé, en ce moment }. null si inconnu.
        public static bool[] Vrr(uint ecran)
        {
            lock (verrou)
            {
                Exiger();
                if (fVrr == null || ecran == 0) return null;
                IntPtr t = Alloue(24);
                try
                {
                    Marshal.WriteInt32(t, 0, (int)VER_VRR);
                    if (fVrr(ecran, t) != OK) return null;
                    int b = Marshal.ReadInt32(t, 4);
                    return new[] { (b & 2) != 0, (b & 1) != 0, (b & 16) != 0 };
                }
                finally { Marshal.FreeHGlobal(t); }
            }
        }


        // ----- Mise à l'échelle (NvAPI_DISP_Get/SetDisplayConfig) -----
        // Valeurs NV_SCALING : 1 écran plein écran, 6 écran proportions, 7 écran sans mise à l'échelle,
        // 2 carte plein écran, 5 carte proportions, 3 carte sans mise à l'échelle, 8 carte nombre entier.
        const int TAILLE_CHEMIN = 48, TAILLE_CIBLE = 24, TAILLE_DETAILS = 128, TAILLE_SOURCE = 32;

        // Lit la configuration des écrans : rend le tampon des chemins (à libérer avec LibererConfig) et leur nombre.
        static IntPtr LireConfig(out uint n, List<IntPtr> aLiberer)
        {
            n = 0;
            if (fLireConfig == null) return IntPtr.Zero;
            V(fLireConfig(ref n, IntPtr.Zero), "DISP_GetDisplayConfig");
            if (n == 0) return IntPtr.Zero;
            IntPtr chemins = Alloue((int)n * TAILLE_CHEMIN);
            aLiberer.Add(chemins);
            for (int i = 0; i < n; i++) Marshal.WriteInt32(chemins, i * TAILLE_CHEMIN, (int)(TAILLE_CHEMIN | (2u << 16)));
            V(fLireConfig(ref n, chemins), "DISP_GetDisplayConfig");
            for (int i = 0; i < n; i++)
            {
                IntPtr c = chemins + i * TAILLE_CHEMIN;
                int nc = Marshal.ReadInt32(c, 8);
                IntPtr cibles = Alloue(Math.Max(1, nc) * TAILLE_CIBLE);
                aLiberer.Add(cibles);
                for (int k = 0; k < nc; k++)
                {
                    IntPtr d = Alloue(TAILLE_DETAILS);
                    aLiberer.Add(d);
                    Marshal.WriteInt32(d, 0, (int)(TAILLE_DETAILS | (1u << 16)));
                    Marshal.WriteIntPtr(cibles, k * TAILLE_CIBLE + 8, d);
                }
                IntPtr src = Alloue(TAILLE_SOURCE);
                aLiberer.Add(src);
                Marshal.WriteIntPtr(c, 16, cibles);
                Marshal.WriteIntPtr(c, 24, src);
            }
            V(fLireConfig(ref n, chemins), "DISP_GetDisplayConfig");
            return chemins;
        }

        static IntPtr DetailsDe(IntPtr chemins, uint n, uint ecran)
        {
            for (int i = 0; i < n; i++)
            {
                IntPtr c = chemins + i * TAILLE_CHEMIN;
                int nc = Marshal.ReadInt32(c, 8);
                IntPtr cibles = Marshal.ReadIntPtr(c, 16);
                for (int k = 0; k < nc; k++)
                    if ((uint)Marshal.ReadInt32(cibles, k * TAILLE_CIBLE) == ecran) return Marshal.ReadIntPtr(cibles, k * TAILLE_CIBLE + 8);
            }
            return IntPtr.Zero;
        }

        public static int LireMiseAEchelle(uint ecran)
        {
            lock (verrou)
            {
                Exiger();
                var l = new List<IntPtr>();
                try
                {
                    uint n;
                    IntPtr chemins = LireConfig(out n, l);
                    IntPtr d = chemins == IntPtr.Zero ? IntPtr.Zero : DetailsDe(chemins, n, ecran);
                    return d == IntPtr.Zero ? -1 : Marshal.ReadInt32(d, 8);
                }
                catch (Exception e) { Programme.Trace("Nvidia : mise à l'échelle : " + e.Message); return -1; }
                finally { foreach (var p in l) Marshal.FreeHGlobal(p); }
            }
        }

        public static void EcrireMiseAEchelle(uint ecran, int valeur)
        {
            lock (verrou)
            {
                Exiger();
                if (fEcrireConfig == null) throw new InvalidOperationException("Ce pilote ne permet pas de changer la mise à l'échelle.");
                var l = new List<IntPtr>();
                try
                {
                    uint n;
                    IntPtr chemins = LireConfig(out n, l);
                    IntPtr d = chemins == IntPtr.Zero ? IntPtr.Zero : DetailsDe(chemins, n, ecran);
                    if (d == IntPtr.Zero) throw new InvalidOperationException("Écran introuvable dans la configuration Nvidia.");
                    if (Programme.Simulation) { Journal.Ecrire("Simulation : Nvidia, mise à l'échelle " + valeur + " (rien n'est appliqué)."); return; }
                    Marshal.WriteInt32(d, 8, valeur);
                    V(fEcrireConfig(n, chemins, 2), "DISP_SetDisplayConfig");   // 2 = garder après redémarrage
                    Journal.Ecrire("Nvidia : mise à l'échelle changée (" + valeur + ").");
                }
                finally { foreach (var p in l) Marshal.FreeHGlobal(p); }
            }
        }

        // ----- Résolutions personnalisées (NvAPI_DISP_TryCustomDisplay, comme le panneau) -----
        const int TAILLE_PERSO = 144;

        static IntPtr Ids(uint ecran) { IntPtr p = Alloue(4); Marshal.WriteInt32(p, 0, unchecked((int)ecran)); return p; }

        // Essaie une définition personnalisée sur l'écran (elle s'affiche tout de suite). Rend null si c'est en cours d'essai.
        public static string EssayerResolution(uint ecran, int largeur, int hauteur, double frequence)
        {
            lock (verrou)
            {
                Exiger();
                if (fTiming == null || fEssayerPerso == null) return "Ce pilote ne permet pas les résolutions personnalisées.";
                IntPtr entree = Alloue(32), cd = Alloue(TAILLE_PERSO), ids = Ids(ecran);
                try
                {
                    Marshal.WriteInt32(entree, 0, (int)(32 | (1u << 16)));
                    Marshal.WriteInt32(entree, 4, largeur);
                    Marshal.WriteInt32(entree, 8, hauteur);
                    Marshal.WriteInt32(entree, 12, BitConverter.ToInt32(BitConverter.GetBytes((float)frequence), 0));
                    Marshal.WriteInt32(entree, 24, 1);    // flag.scaling = 1, comme l'exemple de Nvidia
                    Marshal.WriteInt32(entree, 28, 6);    // NV_TIMING_OVERRIDE_CVT_RB (blanking réduit)
                    int r = fTiming(ecran, entree, cd + 44);
                    if (r != OK) return Message("DISP_GetTiming", r);
                    Marshal.WriteInt32(cd, 0, (int)(TAILLE_PERSO | (1u << 16)));
                    Marshal.WriteInt32(cd, 4, largeur);
                    Marshal.WriteInt32(cd, 8, hauteur);
                    Marshal.WriteInt32(cd, 12, 32);
                    Marshal.WriteInt32(cd, 16, 21);       // NV_FORMAT_A8R8G8B8
                    Marshal.WriteInt32(cd, 28, BitConverter.ToInt32(BitConverter.GetBytes(1f), 0));   // srcPartition w = 1
                    Marshal.WriteInt32(cd, 32, BitConverter.ToInt32(BitConverter.GetBytes(1f), 0));   // srcPartition h = 1
                    Marshal.WriteInt32(cd, 36, BitConverter.ToInt32(BitConverter.GetBytes(1f), 0));   // xRatio
                    Marshal.WriteInt32(cd, 40, BitConverter.ToInt32(BitConverter.GetBytes(1f), 0));   // yRatio
                    if (Programme.Simulation) { Journal.Ecrire("Simulation : Nvidia, essai de " + largeur + " × " + hauteur + " à " + frequence + " Hz (rien n'est appliqué)."); return null; }
                    r = fEssayerPerso(ids, 1, cd);
                    return r == OK ? null : Message("DISP_TryCustomDisplay", r);
                }
                finally { Marshal.FreeHGlobal(entree); Marshal.FreeHGlobal(cd); Marshal.FreeHGlobal(ids); }
            }
        }

        public static void GarderResolution(uint ecran)
        {
            lock (verrou)
            {
                if (Programme.Simulation) return;
                IntPtr ids = Ids(ecran);
                try { V(fGarderPerso(ids, 1, 1, 1), "DISP_SaveCustomDisplay"); }
                finally { Marshal.FreeHGlobal(ids); }
                Journal.Ecrire("Nvidia : résolution personnalisée gardée.");
            }
        }

        public static void AnnulerResolution(uint ecran)
        {
            lock (verrou)
            {
                if (Programme.Simulation || fAnnulerPerso == null) return;
                IntPtr ids = Ids(ecran);
                try { fAnnulerPerso(ids, 1); }
                finally { Marshal.FreeHGlobal(ids); }
            }
        }

        // Résolutions personnalisées déjà créées : { largeur, hauteur, fréquence × 1000 }.
        public static List<int[]> ResolutionsPerso(uint ecran)
        {
            var l = new List<int[]>();
            lock (verrou)
            {
                Exiger();
                if (fEnumPerso == null) return l;
                IntPtr cd = Alloue(TAILLE_PERSO);
                try
                {
                    for (uint i = 0; i < 64; i++)
                    {
                        Zero(cd, TAILLE_PERSO);
                        Marshal.WriteInt32(cd, 0, (int)(TAILLE_PERSO | (1u << 16)));
                        if (fEnumPerso(ecran, i, cd) != OK) break;
                        l.Add(new[] { Marshal.ReadInt32(cd, 4), Marshal.ReadInt32(cd, 8), Marshal.ReadInt32(cd, 44 + 40) });
                    }
                }
                finally { Marshal.FreeHGlobal(cd); }
            }
            return l;
        }

        public static void SupprimerResolution(uint ecran, int index)
        {
            lock (verrou)
            {
                Exiger();
                IntPtr cd = Alloue(TAILLE_PERSO), ids = Ids(ecran);
                try
                {
                    Marshal.WriteInt32(cd, 0, (int)(TAILLE_PERSO | (1u << 16)));
                    V(fEnumPerso(ecran, (uint)index, cd), "DISP_EnumCustomDisplay");
                    if (Programme.Simulation) { Journal.Ecrire("Simulation : Nvidia, résolution personnalisée supprimée (rien n'est changé)."); return; }
                    V(fSupprimerPerso(ids, 1, cd), "DISP_DeleteCustomDisplay");
                    Journal.Ecrire("Nvidia : résolution personnalisée supprimée.");
                }
                finally { Marshal.FreeHGlobal(cd); Marshal.FreeHGlobal(ids); }
            }
        }

        // ----- Vibrance numérique et teinte (fonctions non documentées du panneau) -----
        static IntPtr Poignee(string nomGdi)
        {
            if (fPoignee == null) return IntPtr.Zero;
            IntPtr n = Marshal.StringToHGlobalAnsi(nomGdi), h = IntPtr.Zero;
            try { return fPoignee(n, ref h) == OK ? h : IntPtr.Zero; }
            finally { Marshal.FreeHGlobal(n); }
        }

        // { actuel, min, max } de la vibrance ; null si le pilote ne la donne pas.
        public static int[] LireVibrance(string nomGdi)
        {
            lock (verrou)
            {
                Exiger();
                if (fInfoVibrance == null || fVibrance == null) return null;
                IntPtr h = Poignee(nomGdi);
                if (h == IntPtr.Zero) return null;
                IntPtr t = Alloue(16);
                try
                {
                    Marshal.WriteInt32(t, 0, (int)(16 | (1u << 16)));
                    if (fInfoVibrance(h, 0, t) != OK) return null;
                    int a = Marshal.ReadInt32(t, 4), mn = Marshal.ReadInt32(t, 8), mx = Marshal.ReadInt32(t, 12);
                    if (mx <= mn || mx > 1000 || a < mn || a > mx) return null;   // réponse qui ne ressemble pas à une vibrance
                    return new[] { a, mn, mx };
                }
                finally { Marshal.FreeHGlobal(t); }
            }
        }

        public static void EcrireVibrance(string nomGdi, int niveau)
        {
            lock (verrou)
            {
                Exiger();
                if (Programme.Simulation) { Journal.Ecrire("Simulation : Nvidia, vibrance " + niveau + " (rien n'est appliqué)."); return; }
                IntPtr h = Poignee(nomGdi);
                if (h == IntPtr.Zero || fVibrance == null) throw new InvalidOperationException("Vibrance indisponible pour cet écran.");
                V(fVibrance(h, 0, (uint)niveau), "SetDVCLevel");
            }
        }

        // { actuelle, par défaut } de la teinte (degrés) ; null si indisponible.
        public static int[] LireTeinte(string nomGdi)
        {
            lock (verrou)
            {
                Exiger();
                if (fInfoTeinte == null || fTeinte == null) return null;
                IntPtr h = Poignee(nomGdi);
                if (h == IntPtr.Zero) return null;
                IntPtr t = Alloue(12);
                try
                {
                    Marshal.WriteInt32(t, 0, (int)(12 | (1u << 16)));
                    if (fInfoTeinte(h, 0, t) != OK) return null;
                    int a = Marshal.ReadInt32(t, 4), d = Marshal.ReadInt32(t, 8);
                    if (a < 0 || a > 359) return null;
                    return new[] { a, d };
                }
                finally { Marshal.FreeHGlobal(t); }
            }
        }

        public static void EcrireTeinte(string nomGdi, int degres)
        {
            lock (verrou)
            {
                Exiger();
                if (Programme.Simulation) { Journal.Ecrire("Simulation : Nvidia, teinte " + degres + "° (rien n'est appliqué)."); return; }
                IntPtr h = Poignee(nomGdi);
                if (h == IntPtr.Zero || fTeinte == null) throw new InvalidOperationException("Teinte indisponible pour cet écran.");
                V(fTeinte(h, 0, (uint)((degres % 360 + 360) % 360)), "SetHUEAngle");
            }
        }

        // ----- Fichiers .nip (format de Nvidia Profile Inspector) -----
        static string TypeNip(uint t) { return t == BINAIRE ? "Binary" : t == QWORD ? "Qword" : t == CHAINE ? "AnsiString" : t == WCHAINE ? "String" : "Dword"; }
        static uint TypeDeNip(string t)
        {
            switch ((t ?? "").Trim())
            {
                case "Binary": return BINAIRE;
                case "Qword": return QWORD;
                case "AnsiString": return CHAINE;
                case "String": return WCHAINE;
            }
            return DWORD;
        }

        // Exporte les réglages que tu as changés (et, si demandé, ceux de Nvidia) des profils donnés.
        public static int ExporterNip(IList<string> profils, string fichier, bool avecPredefinis)
        {
            var reglages = new XmlWriterSettings { Indent = true, Encoding = Encoding.Unicode };
            int nb = 0;
            using (var w = XmlWriter.Create(fichier, reglages))
            {
                w.WriteStartDocument();
                w.WriteStartElement("ArrayOfProfile");
                w.WriteAttributeString("xmlns", "xsi", null, "http://www.w3.org/2001/XMLSchema-instance");
                w.WriteAttributeString("xmlns", "xsd", null, "http://www.w3.org/2001/XMLSchema");
                foreach (string p in profils)
                {
                    string nom = string.IsNullOrEmpty(p) ? NomProfilGlobal() : p;
                    w.WriteStartElement("Profile");
                    w.WriteElementString("ProfileName", nom);
                    w.WriteStartElement("Executeables");
                    foreach (var a in Applis(nom)) w.WriteElementString("string", a.Exe);
                    w.WriteEndElement();
                    w.WriteStartElement("Settings");
                    foreach (var r in Reglages(nom))
                    {
                        if (!r.DansLeProfil || (r.ActuellePredefinie && !avecPredefinis)) continue;
                        object v = r.ActuellePredefinie && r.PredefinieValide ? r.Predefinie : r.Valeur;
                        string texte = r.Type == BINAIRE ? Convert.ToBase64String(v as byte[] ?? new byte[0]) : Convert.ToString(v, CultureInfo.InvariantCulture);
                        w.WriteStartElement("ProfileSetting");
                        w.WriteElementString("SettingNameInfo", r.NomPilote ?? "");
                        w.WriteElementString("SettingID", r.Id.ToString(CultureInfo.InvariantCulture));
                        w.WriteElementString("SettingValue", texte ?? "");
                        w.WriteElementString("ValueType", TypeNip(r.Type));
                        w.WriteEndElement();
                        nb++;
                    }
                    w.WriteEndElement();
                    w.WriteEndElement();
                }
                w.WriteEndElement();
                w.WriteEndDocument();
            }
            Journal.Ecrire("Nvidia : " + U.Pluriel(profils.Count, "profil exporté", "profils exportés") + " dans " + fichier + ".");
            return nb;
        }

        // Importe un .nip : crée les profils absents, ajoute leurs programmes et pose leurs réglages. Rend un résumé.
        public static string ImporterNip(string fichier)
        {
            var doc = new XmlDocument();
            doc.Load(fichier);
            int profils = 0, reglages = 0;
            var soucis = new List<string>();
            lock (verrou)
            {
                foreach (XmlNode p in doc.SelectNodes("/ArrayOfProfile/Profile"))
                {
                    var n = p.SelectSingleNode("ProfileName");
                    string nom = n == null ? "" : n.InnerText;
                    if (string.IsNullOrEmpty(nom)) continue;
                    try
                    {
                        if (!ProfilExiste(nom))
                        {
                            IntPtr s = S(), h = IntPtr.Zero, t = Alloue(TAILLE_PROFIL);
                            try
                            {
                                Marshal.WriteInt32(t, 0, (int)VER_PROFIL);
                                EcrireTexte(t + 4, nom, 2048);
                                V(fCreerProfil(s, t, ref h), "DRS_CreateProfile");
                            }
                            finally { Marshal.FreeHGlobal(t); }
                        }
                        var deja = new HashSet<string>(Applis(nom).Select(a => a.Exe), StringComparer.OrdinalIgnoreCase);
                        foreach (XmlNode e in p.SelectNodes("Executeables/string"))
                        {
                            string exe = e.InnerText;
                            if (string.IsNullOrEmpty(exe) || deja.Contains(exe)) continue;
                            IntPtr s = S(), h = P(nom), a = Alloue(TAILLE_APPLI4);
                            try
                            {
                                Marshal.WriteInt32(a, 0, (int)VER_APPLI4);
                                EcrireTexte(a + 8, exe, 2048);
                                int r = fCreerAppli(s, h, a);
                                if (r != OK) soucis.Add(exe + " : " + Message("DRS_CreateApplication", r));
                            }
                            finally { Marshal.FreeHGlobal(a); }
                        }
                        foreach (XmlNode r in p.SelectNodes("Settings/ProfileSetting"))
                        {
                            var ni = r.SelectSingleNode("SettingID"); var nv = r.SelectSingleNode("SettingValue"); var nt = r.SelectSingleNode("ValueType");
                            if (ni == null || nv == null) continue;
                            uint id;
                            if (!uint.TryParse(ni.InnerText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out id)) continue;
                            uint type = TypeDeNip(nt == null ? null : nt.InnerText);
                            object v;
                            string tx = nv.InnerText;
                            if (type == BINAIRE) v = Convert.FromBase64String(tx);
                            else if (type == QWORD) v = ulong.Parse(tx, CultureInfo.InvariantCulture);
                            else if (type == DWORD) v = uint.Parse(tx, CultureInfo.InvariantCulture);
                            else v = tx;
                            try { Ecrire(nom, id, type, v, false); reglages++; }
                            catch (Exception x) { soucis.Add(nom + ", 0x" + id.ToString("X8") + " : " + x.Message); }
                        }
                        profils++;
                    }
                    catch (Exception x) { soucis.Add(nom + " : " + x.Message); }
                }
                Enregistrer(U.Pluriel(profils, "profil importé", "profils importés") + " depuis " + Path.GetFileName(fichier));
            }
            return U.Pluriel(profils, "profil importé", "profils importés") + ", " + U.Pluriel(reglages, "réglage posé", "réglages posés")
                   + (soucis.Count > 0 ? ". À vérifier : " + string.Join(" ; ", soucis.Take(6).ToArray()) : ".");
        }
    }

    // ----- Écrans branchés, définition et fréquence (API de Windows : rien de Nvidia ici) -----
    public class Ecran
    {
        public string NomGdi, Nom;       // « \\.\DISPLAY1 », « OV-KR24VF16 »
        public bool Principal;
        public int Largeur, Hauteur, Frequence, Bits;
        public uint IdNvidia;
        public override string ToString() { return Nom; }
    }

    public static class Ecrans
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
            public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
            public int dmFields, dmPositionX, dmPositionY, dmDisplayOrientation, dmDisplayFixedOutput;
            public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
            public short dmLogPixels;
            public int dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
            public int dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct DISPLAY_DEVICE
        {
            public int cb;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
            public int StateFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
        }

        [DllImport("user32", CharSet = CharSet.Unicode)] static extern bool EnumDisplayDevices(string device, uint num, ref DISPLAY_DEVICE dd, uint flags);
        [DllImport("user32", CharSet = CharSet.Unicode)] static extern bool EnumDisplaySettings(string device, int mode, ref DEVMODE dm);
        [DllImport("user32", CharSet = CharSet.Unicode)] static extern int ChangeDisplaySettingsEx(string device, ref DEVMODE dm, IntPtr hwnd, uint flags, IntPtr param);
        [DllImport("user32")] static extern int GetDisplayConfigBufferSizes(uint flags, out uint nbChemins, out uint nbModes);
        [DllImport("user32")] static extern int QueryDisplayConfig(uint flags, ref uint nbChemins, IntPtr chemins, ref uint nbModes, IntPtr modes, IntPtr topologie);
        [DllImport("user32")] static extern int DisplayConfigGetDeviceInfo(IntPtr paquet);

        const int ENUM_CURRENT_SETTINGS = -1;
        const int DM_BITSPERPEL = 0x40000, DM_PELSWIDTH = 0x80000, DM_PELSHEIGHT = 0x100000, DM_DISPLAYFREQUENCY = 0x400000;

        static DEVMODE Neuf()
        {
            var dm = new DEVMODE();
            dm.dmDeviceName = ""; dm.dmFormName = "";
            dm.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
            return dm;
        }

        public static List<Ecran> Lister()
        {
            var noms = NomsDesEcrans();
            var l = new List<Ecran>();
            for (uint i = 0; i < 16; i++)
            {
                var dd = new DISPLAY_DEVICE();
                dd.cb = Marshal.SizeOf(typeof(DISPLAY_DEVICE));
                if (!EnumDisplayDevices(null, i, ref dd, 0)) break;
                if ((dd.StateFlags & 1) == 0) continue;   // pas sur le bureau
                var dm = Neuf();
                if (!EnumDisplaySettings(dd.DeviceName, ENUM_CURRENT_SETTINGS, ref dm)) continue;
                string nom;
                if (!noms.TryGetValue(dd.DeviceName, out nom) || string.IsNullOrEmpty(nom)) nom = "Écran " + (l.Count + 1);
                l.Add(new Ecran { NomGdi = dd.DeviceName, Nom = nom, Principal = (dd.StateFlags & 4) != 0, Largeur = dm.dmPelsWidth, Hauteur = dm.dmPelsHeight, Frequence = dm.dmDisplayFrequency, Bits = dm.dmBitsPerPel });
            }
            return l.OrderByDescending(e => e.Principal).ThenBy(e => e.NomGdi).ToList();
        }

        // Nom de chaque écran (« \\.\DISPLAY1 » -> « OV-KR24VF16 ») par QueryDisplayConfig.
        static Dictionary<string, string> NomsDesEcrans()
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                uint nc, nm;
                if (GetDisplayConfigBufferSizes(2, out nc, out nm) != 0 || nc == 0) return d;   // 2 = QDC_ONLY_ACTIVE_PATHS
                IntPtr chemins = Marshal.AllocHGlobal((int)nc * 72), modes = Marshal.AllocHGlobal((int)Math.Max(1, nm) * 64);
                IntPtr source = Marshal.AllocHGlobal(84), cible = Marshal.AllocHGlobal(420);
                try
                {
                    if (QueryDisplayConfig(2, ref nc, chemins, ref nm, modes, IntPtr.Zero) != 0) return d;
                    for (int i = 0; i < nc; i++)
                    {
                        IntPtr c = chemins + i * 72;
                        // Source : nom GDI.
                        for (int k = 0; k < 84; k += 4) Marshal.WriteInt32(source, k, 0);
                        Marshal.WriteInt32(source, 0, 1); Marshal.WriteInt32(source, 4, 84);
                        Marshal.WriteInt64(source, 8, Marshal.ReadInt64(c, 0)); Marshal.WriteInt32(source, 16, Marshal.ReadInt32(c, 8));
                        if (DisplayConfigGetDeviceInfo(source) != 0) continue;
                        string gdi = Marshal.PtrToStringUni(source + 20);
                        // Cible : nom de l'écran.
                        for (int k = 0; k < 420; k += 4) Marshal.WriteInt32(cible, k, 0);
                        Marshal.WriteInt32(cible, 0, 2); Marshal.WriteInt32(cible, 4, 420);
                        Marshal.WriteInt64(cible, 8, Marshal.ReadInt64(c, 20)); Marshal.WriteInt32(cible, 16, Marshal.ReadInt32(c, 28));
                        if (DisplayConfigGetDeviceInfo(cible) != 0) continue;
                        string nom = Marshal.PtrToStringUni(cible + 36);
                        if (!string.IsNullOrEmpty(gdi) && !d.ContainsKey(gdi)) d[gdi] = (nom ?? "").Trim();
                    }
                }
                finally { Marshal.FreeHGlobal(chemins); Marshal.FreeHGlobal(modes); Marshal.FreeHGlobal(source); Marshal.FreeHGlobal(cible); }
            }
            catch (Exception e) { Programme.Trace("Écrans : noms : " + e.Message); }
            return d;
        }

        // Définitions et fréquences proposées par l'écran (32 bits).
        public static List<int[]> Modes(string nomGdi)
        {
            var l = new List<int[]>();
            var dm = Neuf();
            for (int i = 0; EnumDisplaySettings(nomGdi, i, ref dm); i++)
            {
                if (dm.dmBitsPerPel < 32) continue;
                var m = new[] { dm.dmPelsWidth, dm.dmPelsHeight, dm.dmDisplayFrequency };
                if (!l.Any(x => x[0] == m[0] && x[1] == m[1] && x[2] == m[2])) l.Add(m);
                dm = Neuf();
            }
            return l.OrderByDescending(m => m[0] * m[1]).ThenByDescending(m => m[2]).ToList();
        }

        // Change la définition ou la fréquence d'un écran (0 = garder). Rend null si c'est fait, sinon la raison.
        public static string Changer(string nomGdi, int largeur, int hauteur, int frequence)
        {
            var dm = Neuf();
            if (!EnumDisplaySettings(nomGdi, ENUM_CURRENT_SETTINGS, ref dm)) return "Écran introuvable.";
            dm.dmFields = 0;
            if (largeur > 0) { dm.dmPelsWidth = largeur; dm.dmPelsHeight = hauteur; dm.dmFields |= DM_PELSWIDTH | DM_PELSHEIGHT; }
            if (frequence > 0) { dm.dmDisplayFrequency = frequence; dm.dmFields |= DM_DISPLAYFREQUENCY; }
            dm.dmBitsPerPel = 32; dm.dmFields |= DM_BITSPERPEL;
            int r = ChangeDisplaySettingsEx(nomGdi, ref dm, IntPtr.Zero, 2, IntPtr.Zero);   // 2 = CDS_TEST
            if (r != 0) return "L'écran n'accepte pas ce réglage (code " + r + ").";
            if (Programme.Simulation) { Journal.Ecrire("Simulation : écran " + nomGdi + " en " + largeur + " × " + hauteur + " à " + frequence + " Hz (rien n'est changé)."); return null; }
            r = ChangeDisplaySettingsEx(nomGdi, ref dm, IntPtr.Zero, 1, IntPtr.Zero);       // 1 = CDS_UPDATEREGISTRY
            if (r != 0) return "Windows a refusé le changement (code " + r + ").";
            Journal.Ecrire("Écran " + nomGdi + " : " + dm.dmPelsWidth + " × " + dm.dmPelsHeight + " à " + dm.dmDisplayFrequency + " Hz.");
            return null;
        }

        [DllImport("gdi32", CharSet = CharSet.Unicode)] static extern IntPtr CreateDC(string pilote, string ecran, string sortie, IntPtr init);
        [DllImport("gdi32")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32")] static extern bool SetDeviceGammaRamp(IntPtr dc, ushort[] rampe);

        // Couleurs du bureau (comme le panneau Nvidia) : luminosité et contraste de 0 à 100 (50 = normal), gamma de 0,3 à 2,8 (1 = normal).
        public static bool Gamma(string nomGdi, int luminosite, int contraste, double gamma)
        {
            if (gamma < 0.3) gamma = 0.3; if (gamma > 2.8) gamma = 2.8;
            var rampe = new ushort[3 * 256];
            for (int i = 0; i < 256; i++)
            {
                double v = i / 255.0;
                v = Math.Pow(v, 1.0 / gamma);
                v = (v - 0.5) * (contraste / 50.0) + 0.5 + (luminosite - 50) / 100.0;
                if (v < 0) v = 0; if (v > 1) v = 1;
                ushort x = (ushort)Math.Round(v * 65535);
                rampe[i] = x; rampe[256 + i] = x; rampe[512 + i] = x;
            }
            if (Programme.Simulation) { Journal.Ecrire("Simulation : couleurs du bureau de " + nomGdi + " (rien n'est changé)."); return true; }
            IntPtr dc = CreateDC("DISPLAY", nomGdi, null, IntPtr.Zero);
            if (dc == IntPtr.Zero) return false;
            try
            {
                if (SetDeviceGammaRamp(dc, rampe)) return true;
                // Windows bride les rampes trop fortes : on lève la bride (comme le panneau Nvidia) et on réessaie une fois.
                try
                {
                    using (var k = Microsoft.Win32.Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\ICM"))
                        if (k != null && !(k.GetValue("GdiIcmGammaRange") is int && (int)k.GetValue("GdiIcmGammaRange") == 256))
                            k.SetValue("GdiIcmGammaRange", 256, Microsoft.Win32.RegistryValueKind.DWord);
                }
                catch { }
                return SetDeviceGammaRamp(dc, rampe);
            }
            finally { DeleteDC(dc); }
        }
    }
}
