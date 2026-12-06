// Tweakium : l'icône près de l'horloge, qui doit toujours se voir quand Tweakium reste en fond (sinon il tourne sans
// qu'on puisse le rouvrir). Trois pièges de Windows, réglés ici :
// 1. Windows 11 range toute nouvelle icône derrière la flèche ^ (et sans flèche du tout si le « menu des icônes cachées »
//    est coupé). Tweakium met la sienne à côté de l'horloge, une seule fois : si tu la remets derrière la flèche
//    (Paramètres > Personnalisation > Barre des tâches > Autres icônes), il ne la ressort plus.
// 2. Quand l'Explorateur redémarre (un réglage, un plantage), la barre des tâches renaît vide et prévient les programmes
//    (message « TaskbarCreated »). Tweakium tourne en administrateur : Windows bloque ce message venu de l'Explorateur,
//    qui n'est pas administrateur. Il est autorisé ici, et l'icône est de toute façon vérifiée toutes les 15 secondes.
// 3. Windows peut refuser l'icône sans le dire (Explorateur pas encore prêt à l'ouverture de session, ou occupé) :
//    la vérification la remet.
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Automation;
using Microsoft.Win32;
using WF = System.Windows.Forms;

namespace Tweakium
{
    public static class IconeHorloge
    {
        const int NIM_MODIFY = 1, NIF_TIP = 4, MSGFLT_ADD = 1, MSGFLT_ALLOW = 1;
        const string CleReglages = @"Control Panel\NotifyIconSettings";   // Windows 11 : une sous-clé par icône connue

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct DonneesIcone   // NOTIFYICONDATAW
        {
            public int cbSize;
            public IntPtr hWnd;
            public int uID;
            public int uFlags;
            public int uCallbackMessage;
            public IntPtr hIcon;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szTip;
            public int dwState;
            public int dwStateMask;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string szInfo;
            public int uVersion;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string szInfoTitle;
            public int dwInfoFlags;
            public Guid guidItem;
            public IntPtr hBalloonIcon;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern bool Shell_NotifyIcon(int message, ref DonneesIcone donnees);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int RegisterWindowMessage(string nom);
        [DllImport("user32.dll")] static extern bool ChangeWindowMessageFilterEx(IntPtr hwnd, int message, int action, IntPtr infos);
        [DllImport("user32.dll")] static extern bool ChangeWindowMessageFilter(int message, int action);
        [DllImport("shell32.dll")] static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid dossier, uint options, IntPtr jeton, out IntPtr chemin);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr processus, int options, System.Text.StringBuilder chemin, ref int taille);
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();

        [StructLayout(LayoutKind.Sequential)]
        struct IdentiteIcone { public int cbSize; public IntPtr hWnd; public int uID; public Guid guidItem; }   // NOTIFYICONIDENTIFIER
        [StructLayout(LayoutKind.Sequential)]
        public struct Rect { public int Left, Top, Right, Bottom; }
        [DllImport("shell32.dll")] static extern int Shell_NotifyIconGetRect(ref IdentiteIcone icone, out Rect rect);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string classe, string titre);

        static readonly int TaskbarCreated = RegisterWindowMessage("TaskbarCreated");

        // Toute la fenêtre de Tweakium (dès le lancement) : le message de l'Explorateur qui renaît passe le filtre de Windows.
        public static void AutoriserBarreRecreee()
        {
            try { if (TaskbarCreated != 0) ChangeWindowMessageFilter(TaskbarCreated, MSGFLT_ADD); }
            catch (Exception e) { Programme.Trace("Icône près de l'horloge : filtre TaskbarCreated : " + e.Message); }
        }

        // La fenêtre invisible de l'icône (créée par Windows Forms au premier affichage) et son numéro.
        // Champs privés de NotifyIcon, les mêmes depuis .NET 2 : si un jour ils manquent, on fait sans vérifier.
        static bool Identite(WF.NotifyIcon icone, out IntPtr fenetre, out int numero)
        {
            fenetre = IntPtr.Zero; numero = 0;
            if (icone == null) return false;
            try
            {
                var t = typeof(WF.NotifyIcon);
                var fw = t.GetField("window", BindingFlags.Instance | BindingFlags.NonPublic);
                var fi = t.GetField("id", BindingFlags.Instance | BindingFlags.NonPublic);
                var w = fw != null ? fw.GetValue(icone) as WF.NativeWindow : null;
                if (w == null || fi == null) return false;
                fenetre = w.Handle;
                numero = (int)fi.GetValue(icone);
                return fenetre != IntPtr.Zero;
            }
            catch { return false; }
        }

        // Appelé après chaque affichage : la fenêtre de l'icône accepte le message de l'Explorateur qui renaît.
        public static void Brancher(WF.NotifyIcon icone)
        {
            IntPtr h; int n;
            if (!Identite(icone, out h, out n) || TaskbarCreated == 0) return;
            try { ChangeWindowMessageFilterEx(h, TaskbarCreated, MSGFLT_ALLOW, IntPtr.Zero); } catch { }
        }

        // true = Windows a bien l'icône (visible, ou rangée derrière la flèche). On lui demande de la modifier sans rien
        // changer : il répond non si elle n'existe pas. Sans moyen de vérifier, on répond oui (rien n'est retiré à tort).
        public static bool Presente(WF.NotifyIcon icone)
        {
            IntPtr h; int n;
            if (!Identite(icone, out h, out n)) return true;
            return Presente(h, n, icone.Text);
        }

        // Même chose depuis un autre fil (fenêtre et numéro lus avant, sur le fil de l'interface).
        public static bool Presente(IntPtr fenetre, int numero, string texte)
        {
            try
            {
                var d = new DonneesIcone();
                d.cbSize = Marshal.SizeOf(typeof(DonneesIcone));
                d.hWnd = fenetre;
                d.uID = numero;
                d.uFlags = NIF_TIP;
                d.szTip = texte ?? "";
                return Shell_NotifyIcon(NIM_MODIFY, ref d);
            }
            catch { return true; }
        }

        public static bool Lire(WF.NotifyIcon icone, out IntPtr fenetre, out int numero) { return Identite(icone, out fenetre, out numero); }

        // Où Windows dessine l'icône (HRESULT, 0 = S_OK). Sert à savoir si elle se voit vraiment près de l'horloge.
        public static int Emplacement(WF.NotifyIcon icone, out Rect r)
        {
            r = new Rect();
            IntPtr h; int n;
            if (!Identite(icone, out h, out n)) return -1;
            try
            {
                var id = new IdentiteIcone();
                id.cbSize = Marshal.SizeOf(typeof(IdentiteIcone));
                id.hWnd = h;
                id.uID = n;
                return Shell_NotifyIconGetRect(ref id, out r);
            }
            catch { return -1; }
        }

        public static string DecrireEmplacement(WF.NotifyIcon icone)
        {
            Rect r;
            int hr = Emplacement(icone, out r);
            var b = WF.Screen.PrimaryScreen.Bounds;
            return string.Format("GetRect hr=0x{0:X8} rect=({1},{2})-({3},{4}) screen={5}x{6}", hr, r.Left, r.Top, r.Right, r.Bottom, b.Width, b.Height);
        }

        // Retirée puis reposée : Windows la reprend comme une nouvelle icône (et relit son réglage « à côté de l'horloge »).
        public static void Reposer(WF.NotifyIcon icone)
        {
            icone.Visible = false;
            icone.Visible = true;
            Brancher(icone);
        }

        // Essai (-EssaiIcone) : l'icône retirée dans le dos de Windows Forms, comme quand l'Explorateur la perd.
        public static bool RetirerEnDouce(WF.NotifyIcon icone)
        {
            IntPtr h; int n;
            if (!Identite(icone, out h, out n)) return false;
            var d = new DonneesIcone();
            d.cbSize = Marshal.SizeOf(typeof(DonneesIcone));
            d.hWnd = h;
            d.uID = n;
            return Shell_NotifyIcon(2, ref d);   // NIM_DELETE
        }

        // Essai : ce que Windows 11 a noté pour l'icône de Tweakium (chemin, mise en avant).
        public static string Decrire()
        {
            var r = new List<string>();
            try
            {
                using (var racine = Registry.CurrentUser.OpenSubKey(CleReglages))
                {
                    if (racine == null) return "No NotifyIconSettings key (Windows 10 tray).";
                    foreach (string nom in racine.GetSubKeyNames())
                        using (var k = racine.OpenSubKey(nom))
                        {
                            string chemin = k != null ? k.GetValue("ExecutablePath") as string : null;
                            if (!EstTweakium(chemin)) continue;
                            r.Add(nom + " | ExecutablePath=" + chemin + " | IsPromoted=" + Convert.ToString(k.GetValue("IsPromoted") ?? "(none)") + " | UID=" + Convert.ToString(k.GetValue("UID") ?? "(none)"));
                        }
                }
            }
            catch (Exception e) { r.Add("Read: " + e.Message); }
            return r.Count == 0 ? "No entry for this Tweakium.exe." : string.Join(Environment.NewLine, r.ToArray());
        }

        // ----- Se voit-elle vraiment ? -----
        // Windows peut poser l'icône sans la montrer : rangée derrière la flèche ^, ou nulle part si la flèche est coupée.
        // Rien ne le dit (Shell_NotifyIconGetRect répond même pour une icône cachée) : on regarde la barre des tâches comme
        // un lecteur d'écran (UI Automation). Une icône visible y est un bouton nommé comme son info-bulle, dans la zone de
        // notification (Windows 11 : AutomationId « NotifyItemIcon » ; Windows 10 : sous « TrayNotifyWnd »). Les boutons
        // des fenêtres ouvertes (« Tweakium - 1 fenêtre… ») ne comptent pas. true / false, null : impossible à savoir.
        // À appeler hors du fil de l'interface (l'Explorateur peut tarder à répondre).
        public static bool? Visible(string texte)
        {
            try
            {
                IntPtr h = FindWindow("Shell_TrayWnd", null);
                if (h == IntPtr.Zero) return false;
                var barre = AutomationElement.FromHandle(h);
                var boutons = barre.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button));
                foreach (AutomationElement e in boutons)
                {
                    var c = e.Current;
                    string nom = c.Name ?? "", ida = c.AutomationId ?? "", classe = c.ClassName ?? "";
                    if (!(nom == texte || nom.StartsWith(texte + " ") || nom.StartsWith(texte + "\n"))) continue;
                    if (classe == "Taskbar.TaskListButtonAutomationPeer" || ida.StartsWith("Appid:")) continue;
                    if (ida == "NotifyItemIcon" || classe == "SystemTray.NormalButton") return true;
                    var marche = TreeWalker.ControlViewWalker;
                    for (var p = marche.GetParent(e); p != null; p = marche.GetParent(p))
                    {
                        string cp = p.Current.ClassName ?? "";
                        if (cp == "TrayNotifyWnd") return true;
                        if (cp == "Shell_TrayWnd") break;
                    }
                }
                return false;
            }
            catch (Exception e) { Programme.Trace("Icône près de l'horloge : lecture de la barre des tâches impossible : " + e.Message); return null; }
        }

        // La flèche ^ des icônes cachées est-elle là ? (Paramètres > Barre des tâches > « Menu des icônes cachées »)
        public static bool FlecheIconesCachees
        {
            get
            {
                try
                {
                    using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\TrayNotify"))
                    {
                        object v = k != null ? k.GetValue("SystemTrayChevronVisibility") : null;
                        return !(v is int && (int)v == 0);
                    }
                }
                catch { return true; }
            }
        }

        // ----- Windows 11 : l'icône à côté de l'horloge plutôt que derrière la flèche ^ -----
        // Écrit comme le fait Paramètres > Barre des tâches > Autres icônes. Selon la version de Windows, l'Explorateur
        // le prend tout de suite, ou seulement à son prochain démarrage (il garde ces réglages en mémoire) : Tweakium vérifie
        // donc ensuite si l'icône se voit vraiment (Visible).
        // deja : les sous-clés déjà mises en avant par Tweakium (on n'y retouche jamais : ton choix dans les Paramètres
        // reste le tien). Renvoie les sous-clés de Tweakium nouvellement mises en avant (vide : rien à faire), null si
        // Windows ne connaît pas encore l'icône (il crée sa sous-clé juste après l'avoir reçue), ou si ce Windows n'a pas
        // ces réglages (Windows 10 : flèche ^ seulement).
        public static List<string> MettreEnAvant(ICollection<string> deja)
        {
            try
            {
                using (var racine = Registry.CurrentUser.OpenSubKey(CleReglages, true))
                {
                    if (racine == null) return null;
                    var nouvelles = new List<string>();
                    bool trouvee = false;
                    foreach (string nom in racine.GetSubKeyNames())
                    {
                        using (var k = racine.OpenSubKey(nom, true))
                        {
                            if (k == null || !EstTweakium(k.GetValue("ExecutablePath") as string)) continue;
                            trouvee = true;
                            if (deja.Contains(nom)) continue;
                            object v = k.GetValue("IsPromoted");
                            if (!(v is int && (int)v == 1)) k.SetValue("IsPromoted", 1, RegistryValueKind.DWord);
                            nouvelles.Add(nom);
                        }
                    }
                    return trouvee ? nouvelles : null;
                }
            }
            catch (Exception e) { Programme.Trace("Icône près de l'horloge : mise en avant impossible : " + e.Message); return null; }
        }

        // Ce Windows range-t-il les icônes une par une (Windows 11) ?
        public static bool ReglagesParIcone
        {
            get
            {
                try { using (var k = Registry.CurrentUser.OpenSubKey(CleReglages)) return k != null; }
                catch { return false; }
            }
        }

        // Le chemin vu par Windows est-il celui de ce Tweakium.exe ? Windows l'écrit parfois avec un dossier connu au début :
        // « {6D809377-6AF0-444B-8957-A3773F02200E}\Tweakium\Tweakium.exe » pour Program Files.
        // Windows prend le chemin ACTUEL du .exe : s'il a été renommé ou déplacé pendant que Tweakium tourne (remplacé par
        // une nouvelle version, par exemple), c'est une autre icône pour lui, cachée d'office. Les deux chemins comptent.
        static bool EstTweakium(string chemin)
        {
            if (string.IsNullOrEmpty(chemin)) return false;
            var m = Regex.Match(chemin, @"^\{([0-9A-Fa-f\-]{36})\}\\(.*)$");
            if (m.Success)
            {
                string dossier = DossierConnu(new Guid(m.Groups[1].Value));
                if (dossier == null) return false;
                chemin = System.IO.Path.Combine(dossier, m.Groups[2].Value);
            }
            try { chemin = System.IO.Path.GetFullPath(chemin); } catch { }
            return string.Equals(chemin, Programme.Exe, StringComparison.OrdinalIgnoreCase) || string.Equals(chemin, CheminActuel(), StringComparison.OrdinalIgnoreCase);
        }

        // Où est le .exe de ce Tweakium maintenant (Assembly.Location garde le chemin du lancement).
        static string CheminActuel()
        {
            try
            {
                var sb = new System.Text.StringBuilder(1024);
                int n = sb.Capacity;
                return QueryFullProcessImageName(GetCurrentProcess(), 0, sb, ref n) ? sb.ToString(0, n) : null;
            }
            catch { return null; }
        }

        static string DossierConnu(Guid g)
        {
            IntPtr p = IntPtr.Zero;
            try
            {
                if (SHGetKnownFolderPath(g, 0, IntPtr.Zero, out p) != 0) return null;
                return Marshal.PtrToStringUni(p);
            }
            catch { return null; }
            finally { if (p != IntPtr.Zero) Marshal.FreeCoTaskMem(p); }
        }
    }
}
