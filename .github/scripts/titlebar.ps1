# Drives a real Tweakium window on a GitHub Windows machine with the real mouse and keyboard, and takes real screen
# images: the startup screen, the window and its title bar, the maximize button hovered (Snap layouts on Windows 11),
# the right-click menu of the title bar. Then checks what Windows does: what is under the mouse (WM_NCHITTEST),
# maximize by the button, double-click on the bar, drag to move, resize by the edges, Win+Up / Win+Down, minimize.
# Used by test.yml (input "titlebar") with the exe of main (before) and of the branch (after).
param([string]$Exe, [string]$Out, [string]$Nom)
$ErrorActionPreference = 'Continue'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Windows.Forms, System.Drawing
if (-not ('Ecran' -as [type])) {
Add-Type -ReferencedAssemblies System.Drawing, System.Windows.Forms -TypeDefinition @'
using System; using System.Collections.Generic; using System.Runtime.InteropServices; using System.Text; using System.Drawing;
public static class Ecran {
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int cx, int cy, uint f);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int n);
  [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);
  [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll", EntryPoint = "SendMessage")] static extern IntPtr SendTbi(IntPtr h, int m, IntPtr w, ref TBI l);
  [StructLayout(LayoutKind.Sequential)] struct TBI { public int cb; public RECT bar; public int s0, s1, s2, s3, s4, s5; public RECT r0, r1, r2, r3, r4, r5; }
  // Windows' own caption buttons (WM_GETTITLEBARINFOEX): minimize, maximize, close
  public static RECT[] Natifs(IntPtr h) { var t = new TBI(); t.cb = Marshal.SizeOf(typeof(TBI)); SendTbi(h, 0x33F, IntPtr.Zero, ref t); return new RECT[] { t.r2, t.r3, t.r5 }; }
  [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern void mouse_event(uint f, int dx, int dy, uint d, IntPtr e);
  [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint f, IntPtr e);
  [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p, IntPtr l);
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT r, int n);
  [DllImport("user32.dll")] static extern bool EnumDisplaySettings(string d, int m, ref DEVMODE dm);
  [DllImport("user32.dll")] static extern int ChangeDisplaySettings(ref DEVMODE dm, int f);
  delegate bool EnumProc(IntPtr h, IntPtr l);
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom;
    public int W { get { return Right - Left; } } public int H { get { return Bottom - Top; } }
    public override string ToString() { return Left + "," + Top + " " + W + "x" + H; } }
  [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)] struct DEVMODE {
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
    public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra; public int dmFields, dmPositionX, dmPositionY, dmDisplayOrientation, dmDisplayFixedOutput;
    public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
    public short dmLogPixels; public int dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency, dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight; }
  public static string Resolution(int l, int h) {
    var d = new DEVMODE(); d.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
    if (!EnumDisplaySettings(null, -1, ref d)) return "unknown";
    string avant = d.dmPelsWidth + "x" + d.dmPelsHeight;
    if (d.dmPelsWidth >= l) return avant + " (kept)";
    d.dmPelsWidth = l; d.dmPelsHeight = h; d.dmFields = 0x80000 | 0x100000;
    return avant + " -> " + l + "x" + h + ": code " + ChangeDisplaySettings(ref d, 0);
  }
  public static List<IntPtr> Fenetres(uint pid) {
    var l = new List<IntPtr>();
    EnumWindows(delegate (IntPtr h, IntPtr x) { uint p; GetWindowThreadProcessId(h, out p); if (p == pid && IsWindowVisible(h)) l.Add(h); return true; }, IntPtr.Zero);
    return l;
  }
  public static string Classe(IntPtr h) { var s = new StringBuilder(256); GetClassName(h, s, 256); return s.ToString(); }
  public static string Titre(IntPtr h) { var s = new StringBuilder(256); GetWindowText(h, s, 256); return s.ToString(); }
  public static RECT Visible(IntPtr h) { RECT r; if (DwmGetWindowAttribute(h, 9, out r, 16) != 0) GetWindowRect(h, out r); return r; }
  public static RECT Cadre(IntPtr h) { RECT r; GetWindowRect(h, out r); return r; }
  public static int Sous(IntPtr h, int x, int y) { return (int)SendMessage(h, 0x84, IntPtr.Zero, (IntPtr)((y << 16) | (x & 0xFFFF))).ToInt64(); }
  public static void Image(int x, int y, int l, int h, string f) {
    var e = System.Windows.Forms.Screen.PrimaryScreen.Bounds;
    if (x < e.Left) { l -= e.Left - x; x = e.Left; } if (y < e.Top) { h -= e.Top - y; y = e.Top; }
    l = Math.Min(l, e.Right - x); h = Math.Min(h, e.Bottom - y);
    if (l <= 0 || h <= 0) return;
    using (var b = new Bitmap(l, h)) { using (var g = Graphics.FromImage(b)) g.CopyFromScreen(x, y, 0, 0, b.Size); b.Save(f, System.Drawing.Imaging.ImageFormat.Png); } }
  static void P(int ms) { System.Threading.Thread.Sleep(ms); }
  public static void Aller(int x, int y) { SetCursorPos(x, y); P(60); }
  public static void Clic(int x, int y, bool droit) { Aller(x, y); mouse_event(droit ? 8u : 2u, 0, 0, 0, IntPtr.Zero); P(50); mouse_event(droit ? 16u : 4u, 0, 0, 0, IntPtr.Zero); P(80); }
  public static void DoubleClic(int x, int y) { Aller(x, y); for (int i = 0; i < 2; i++) { mouse_event(2, 0, 0, 0, IntPtr.Zero); P(30); mouse_event(4, 0, 0, 0, IntPtr.Zero); P(60); } }
  public static void Glisser(int x, int y, int dx, int dy) {
    Aller(x, y); mouse_event(2, 0, 0, 0, IntPtr.Zero); P(150);
    for (int i = 1; i <= 25; i++) { SetCursorPos(x + dx * i / 25, y + dy * i / 25); P(20); }
    P(150); mouse_event(4, 0, 0, 0, IntPtr.Zero); P(300); }
  public static void Touches(params byte[] vk) { foreach (var k in vk) { keybd_event(k, 0, 0, IntPtr.Zero); P(40); } for (int i = vk.Length - 1; i >= 0; i--) { keybd_event(vk[i], 0, 2, IntPtr.Zero); P(40); } }
  public static void Devant(IntPtr h) { keybd_event(0x12, 0, 0, IntPtr.Zero); keybd_event(0x12, 0, 2, IntPtr.Zero); SetForegroundWindow(h); P(300); }
}
'@
}

New-Item -ItemType Directory -Force $Out | Out-Null
$journal = Join-Path $Out "$Nom.txt"
function Note([string]$t) { Write-Host "[$Nom] $t"; Add-Content -LiteralPath $journal -Value $t -Encoding UTF8 }
$codes = @{ 1 = 'HTCLIENT (page)'; 2 = 'HTCAPTION (bar: move)'; 8 = 'HTMINBUTTON'; 9 = 'HTMAXBUTTON (Snap layouts)'; 20 = 'HTCLOSE'; 10 = 'HTLEFT (resize)'; 11 = 'HTRIGHT (resize)'; 12 = 'HTTOP (resize)'; 13 = 'HTTOPLEFT'; 14 = 'HTTOPRIGHT'; 15 = 'HTBOTTOM'; 16 = 'HTBOTTOMLEFT'; 17 = 'HTBOTTOMRIGHT (resize)' }
function Code([int]$c) { if ($codes.ContainsKey($c)) { "$c $($codes[$c])" } else { "$c" } }

$d = 'C:\ProgramData\Tweakium'
New-Item -ItemType Directory -Force $d | Out-Null
Note ("Screen: " + [Ecran]::Resolution(1920, 1080))
Start-Sleep 2
$ecran = [System.Windows.Forms.Screen]::PrimaryScreen
Note "Primary screen: $($ecran.Bounds), work area $($ecran.WorkingArea)"
$zone = $ecran.WorkingArea
$Larg = [Math]::Min(1280, $zone.Width - 40); $Haut = [Math]::Min(800, $zone.Height - 60)
$PosX = $zone.Left + [int](($zone.Width - $Larg) / 2); $PosY = $zone.Top + 30
Set-Content -LiteralPath "$d\langue.txt" -Value 'fr' -Encoding ASCII
Set-Content -LiteralPath "$d\theme.txt" -Value 'Noir' -Encoding ASCII
Set-Content -LiteralPath "$d\fenetre.txt" -Value @("X=$PosX", "Y=$PosY", "Largeur=$Larg", "Hauteur=$Haut", 'Agrandie=0', 'Page=Accueil', 'MenuReduit=0') -Encoding ASCII
Set-Content -LiteralPath "$d\derniere-version.txt" -Value '99.0' -Encoding ASCII   # no "What's new" window
Remove-Item -LiteralPath "$d\dernier-lancement.txt" -Force -ErrorAction SilentlyContinue
[Ecran]::Aller($zone.Left + 5, $zone.Bottom - 5)

# 1. Startup screen
$chrono = [Diagnostics.Stopwatch]::StartNew()
$p = Start-Process -FilePath $Exe -ArgumentList '-Simulation' -PassThru
$vu = $false
while ($chrono.ElapsedMilliseconds -lt 20000 -and -not $vu) {
  foreach ($w1 in [Ecran]::Fenetres($p.Id)) {
    $r = [Ecran]::Visible($w1)
    if ([Ecran]::Classe($w1) -like 'WindowsForms10*' -and $r.W -gt 100 -and $r.W -lt 900) {
      Start-Sleep -Milliseconds 250
      [Ecran]::Image($r.Left - 40, $r.Top - 40, $r.W + 80, $r.H + 80, (Join-Path $Out "$Nom-1-startup.png"))
      Note "Startup screen: $r, seen after $($chrono.ElapsedMilliseconds) ms"
      $vu = $true
      break
    }
  }
  Start-Sleep -Milliseconds 25
}
if (-not $vu) { Note 'Startup screen: not seen' }

# 2. The window
$fen = [IntPtr]::Zero
while ($chrono.Elapsed.TotalSeconds -lt 120 -and $fen -eq [IntPtr]::Zero) {
  foreach ($w in [Ecran]::Fenetres($p.Id)) { if ([Ecran]::Classe($w) -like 'HwndWrapper*' -and [Ecran]::Titre($w) -eq 'Tweakium' -and [Ecran]::Visible($w).W -gt 700) { $fen = $w } }
  Start-Sleep -Milliseconds 200
}
if ($fen -eq [IntPtr]::Zero) { Note 'Window: not found'; Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue; return }
function Trace { try { $s = [IO.File]::Open("$d\dernier-lancement.txt", 'Open', 'Read', 'ReadWrite'); $r = New-Object IO.StreamReader($s, [Text.Encoding]::UTF8); $t = $r.ReadToEnd(); $r.Close(); $t } catch { '' } }
for ($i = 0; $i -lt 120; $i++) { if ((Trace) -match 'pages pr') { break }; Start-Sleep 1 }
Start-Sleep 3
[Ecran]::ShowWindow($fen, 9) | Out-Null
[Ecran]::SetWindowPos($fen, [IntPtr]::Zero, $PosX, $PosY, $Larg, $Haut, 0x4) | Out-Null
[Ecran]::Devant($fen)
Start-Sleep 2
$v = [Ecran]::Visible($fen); $c = [Ecran]::Cadre($fen)
Note "Window: visible $v, with the invisible borders $c, $(((Trace) -split "`n" | Select-String 'barre de titre') -join ' ')"
[Ecran]::Image($v.Left - 40, $v.Top - 40, $v.W + 80, $v.H + 80, (Join-Path $Out "$Nom-2-window.png"))

# Buttons of the title bar, found by their names (Windows' own in English, Tweakium's in French)
function Boutons {
  $v = [Ecran]::Visible($fen)
  $ae = [Windows.Automation.AutomationElement]::FromHandle($fen)
  $cond = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::Button)
  $noms = @{ min = @('Réduire', 'Minimize'); max = @('Agrandir', 'Niveau inférieur', 'Maximize', 'Restore'); close = @('Fermer', 'Close') }
  $r = @{}
  foreach ($b in $ae.FindAll([Windows.Automation.TreeScope]::Descendants, $cond)) {
    $n = $b.Current.Name; $br = $b.Current.BoundingRectangle
    if ($br.IsEmpty -or $br.Top -gt $v.Top + 70 -or $br.Right -lt $v.Right - 320) { continue }
    foreach ($k in $noms.Keys) { if ($noms[$k] -contains $n) { $r[$k] = @{ X = [int]($br.Left + $br.Width / 2); Y = [int]($br.Top + $br.Height / 2); Nom = $n; R = $br } } }
  }
  if ($r.Count -eq 0) {
    $i = 0
    foreach ($nr in [Ecran]::Natifs($fen)) {
      $k = @('min', 'max', 'close')[$i]; $i++
      if ($nr.W -gt 0) { $r[$k] = @{ X = [int](($nr.Left + $nr.Right) / 2); Y = [int](($nr.Top + $nr.Bottom) / 2); Nom = "Windows' own $k"; R = "$nr" } }
    }
  }
  $r
}
$b = Boutons
foreach ($k in 'min', 'max', 'close') { if ($b[$k]) { Note "Button $k : '$($b[$k].Nom)' at $($b[$k].R)" } else { Note "Button $k : not found" } }

# 3. What Windows sees under the mouse
$cx = [int](($v.Left + $v.Right) / 2)
$points = [ordered]@{
  'title bar, middle' = @($cx, ($v.Top + 20))
  'title bar, above the menu logo' = @(($v.Left + 150), ($v.Top + 20))
  'top edge (2 px)' = @($cx, ($v.Top + 2))
  'left edge (invisible border)' = @(($c.Left + 3), [int](($v.Top + $v.Bottom) / 2))
  'bottom-right corner' = @(($c.Right - 3), ($c.Bottom - 3))
  'page content' = @($cx, ($v.Top + 320))
}
foreach ($k in 'min', 'max', 'close') { if ($b[$k]) { $points["button $k"] = @($b[$k].X, $b[$k].Y) } }
foreach ($k in $points.Keys) { Note ("Under the mouse, $k : " + (Code ([Ecran]::Sous($fen, $points[$k][0], $points[$k][1])))) }

# 4. Maximize button hovered (Windows 11 shows its Snap layouts), then clicked
if ($b['max']) {
  [Ecran]::Aller($b['max'].X, $b['max'].Y)
  Start-Sleep -Milliseconds 2600
  [Ecran]::Image($v.Right - 760, $v.Top - 20, 800, 520, (Join-Path $Out "$Nom-3-maximize-hover.png"))
  [Ecran]::Clic($b['max'].X, $b['max'].Y, $false)
  Start-Sleep 2
  Note "Click on maximize: maximized = $([Ecran]::IsZoomed($fen)), visible $([Ecran]::Visible($fen))"
  [Ecran]::Aller($zone.Left + 5, $zone.Bottom - 5)
  Start-Sleep 1
  [Ecran]::Image($ecran.Bounds.Left, $ecran.Bounds.Top, $ecran.Bounds.Width, $ecran.Bounds.Height, (Join-Path $Out "$Nom-4-maximized.png"))
  $vm = [Ecran]::Visible($fen)
  # Mouse thrown into the top-right corner of the screen: it must land on Close
  [Ecran]::Aller($zone.Right - 1, $zone.Top)
  Start-Sleep -Milliseconds 600
  $sous = [Windows.Automation.AutomationElement]::FromPoint((New-Object Windows.Point(($zone.Right - 1), $zone.Top)))
  Note "Maximized, mouse in the top-right corner of the screen: on '$($sous.Current.Name)' ($($sous.Current.ControlType.ProgrammaticName))"
  [Ecran]::Image($zone.Right - 520, $zone.Top, 520, 160, (Join-Path $Out "$Nom-4b-corner-close-hover.png"))
  [Ecran]::Aller($zone.Left + 5, $zone.Bottom - 5)
  Start-Sleep -Milliseconds 400
  Note ("Maximized, under the mouse: top-right corner of the screen = " + (Code ([Ecran]::Sous($fen, $zone.Right - 1, $zone.Top))) + ", bar = " + (Code ([Ecran]::Sous($fen, [int](($vm.Left + $vm.Right) / 2), $zone.Top + 20))) + ", top edge = " + (Code ([Ecran]::Sous($fen, [int](($vm.Left + $vm.Right) / 2), $zone.Top + 1))))
  # 5. Double-click on the bar: back to normal size
  [Ecran]::DoubleClic([int](($vm.Left + $vm.Right) / 2), $zone.Top + 20)
  Start-Sleep 2
  Note "Double-click on the bar: maximized = $([Ecran]::IsZoomed($fen))"
}
if ([Ecran]::IsZoomed($fen)) { [Ecran]::ShowWindow($fen, 9) | Out-Null; Start-Sleep 1 }
[Ecran]::SetWindowPos($fen, [IntPtr]::Zero, $PosX, $PosY, $Larg, $Haut, 0x4) | Out-Null
Start-Sleep 1

# 6. Drag the bar, resize by the corner and by the top edge
$a = [Ecran]::Visible($fen)
[Ecran]::Glisser([int](($a.Left + $a.Right) / 2), $a.Top + 20, 150, 90)
$n = [Ecran]::Visible($fen)
Note "Drag the bar by +150,+90: moved by $($n.Left - $a.Left),$($n.Top - $a.Top), size $($n.W)x$($n.H) (before $($a.W)x$($a.H))"
$a = [Ecran]::Visible($fen); $ac = [Ecran]::Cadre($fen)
[Ecran]::Glisser($ac.Right - 3, $ac.Bottom - 3, -120, -70)
$n = [Ecran]::Visible($fen)
Note "Drag the bottom-right corner by -120,-70: size $($a.W)x$($a.H) -> $($n.W)x$($n.H)"
$a = [Ecran]::Visible($fen)
[Ecran]::Glisser([int](($a.Left + $a.Right) / 2), $a.Top + 2, 0, -40)
$n = [Ecran]::Visible($fen)
Note "Drag the top edge by -40: top $($a.Top) -> $($n.Top), height $($a.H) -> $($n.H)"

# 7. Windows keys
function Devant([string]$quoi) { [Ecran]::Devant($fen); $g = [Ecran]::GetForegroundWindow(); Note "$quoi : Tweakium in front = $($g -eq $fen) ($([Ecran]::Classe($g)) '$([Ecran]::Titre($g))')" }
Devant 'Before Win+Up'
[Ecran]::Touches([byte[]](0x5B, 0x26))
Start-Sleep 2
Note "Win+Up: maximized = $([Ecran]::IsZoomed($fen))"
if (-not [Ecran]::IsZoomed($fen)) {
  [Ecran]::Image($ecran.Bounds.Left, $ecran.Bounds.Top, $ecran.Bounds.Width, $ecran.Bounds.Height, (Join-Path $Out "$Nom-7-win-up.png"))
  $a = [Ecran]::Visible($fen)
  [Ecran]::Clic([int](($a.Left + $a.Right) / 2), ($a.Top + 20), $false)
  Start-Sleep 1
  $g = [Ecran]::GetForegroundWindow(); Note "Click on the bar: Tweakium in front = $($g -eq $fen) ($([Ecran]::Classe($g)))"
  [Ecran]::Touches([byte[]](0x5B, 0x26))
  Start-Sleep 2
  Note "Win+Up after a click on the bar: maximized = $([Ecran]::IsZoomed($fen))"
}
[Ecran]::Touches([byte[]](0x5B, 0x28))
Start-Sleep 2
Note "Win+Down: maximized = $([Ecran]::IsZoomed($fen)), minimized = $([Ecran]::IsIconic($fen))"
if ([Ecran]::IsIconic($fen) -or [Ecran]::IsZoomed($fen)) { [Ecran]::ShowWindow($fen, 9) | Out-Null; Start-Sleep 1 }
[Ecran]::SetWindowPos($fen, [IntPtr]::Zero, $PosX, $PosY, $Larg, $Haut, 0x4) | Out-Null
Devant 'Before Win+Left'
Start-Sleep 1
[Ecran]::Touches([byte[]](0x5B, 0x25))
Start-Sleep 2
$s = [Ecran]::Visible($fen)
Note "Win+Left: snapped to $s (work area $zone)"
if ($s.Left -ne $zone.Left) {
  [Ecran]::Clic([int](($s.Left + $s.Right) / 2), ($s.Top + 20), $false)
  Start-Sleep 1
  [Ecran]::Touches([byte[]](0x5B, 0x25))
  Start-Sleep 2
  Note "Win+Left after a click on the bar: snapped to $([Ecran]::Visible($fen))"
}
[Ecran]::ShowWindow($fen, 9) | Out-Null
[Ecran]::SetWindowPos($fen, [IntPtr]::Zero, $PosX, $PosY, $Larg, $Haut, 0x4) | Out-Null
Start-Sleep 1

# 8. Right-click on the bar: the window menu
$v = [Ecran]::Visible($fen)
[Ecran]::Devant($fen)
[Ecran]::Clic([int](($v.Left + $v.Right) / 2), $v.Top + 20, $true)
Start-Sleep -Milliseconds 1200
[Ecran]::Image([int](($v.Left + $v.Right) / 2) - 60, $v.Top - 20, 520, 420, (Join-Path $Out "$Nom-5-bar-right-click.png"))
[Ecran]::Touches([byte[]](0x1B))
Start-Sleep 1

# 9. Minimize button
$b = Boutons
if ($b['min']) {
  [Ecran]::Clic($b['min'].X, $b['min'].Y, $false)
  Start-Sleep 2
  Note "Click on minimize: minimized = $([Ecran]::IsIconic($fen))"
  [Ecran]::ShowWindow($fen, 9) | Out-Null
}
Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue
Start-Sleep 2

# 10. Menu of the icon near the clock and a Tweakium dialog (the app's own screenshot mode)
$q = Start-Process -FilePath $Exe -ArgumentList '-Simulation', '-Captures', (Join-Path $Out "cap-$Nom"), '-Seulement', 'notifications-ecran-menu,boite-prudence-noir' -PassThru
if (-not $q.WaitForExit(600000)) { $q.Kill() }
Get-ChildItem (Join-Path $Out "cap-$Nom") -Filter '*.png' -ErrorAction SilentlyContinue | ForEach-Object { Copy-Item $_.FullName (Join-Path $Out "$Nom-6-$($_.Name)") }
