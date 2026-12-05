<#
Fake GitHub release for the "Test the update" workflow (.github/workflows/update-test.yml).

Why: GitHub counts every download of a release file, and the README badge shows that count. CI runs used to download
the public Tweakium.exe once or twice each, so the badge counted our own tests. With this script they download nothing
from the public release.

How: the script builds the code of the latest release (git tag), then makes every .NET Framework program of this
machine (Tweakium.exe and Windows PowerShell 5.1) reach github.com through a small local proxy:
  - api.github.com/repos/<repo>/releases/latest  -> GitHub's real answer, fetched once through the API (API calls are
                                                    not downloads), with only the size and SHA-256 of the .exe changed
                                                    to those of the local build
  - github.com/<repo>/releases/download/<tag>/Tweakium.exe -> redirect to release-assets.githubusercontent.com, like
                                                    GitHub does
  - release-assets.githubusercontent.com/...      -> the local build
  - any other real release file of <repo>         -> blocked (404), never forwarded
  - anything else                                 -> forwarded to the real site, untouched
So Tweakium runs its real update code: same API answer, same github.com link and redirect, HTTPS checked against a
certificate that is trusted on this machine only (made here, never leaves the runner), same size/SHA-256/name checks.
The machine is a throwaway GitHub runner: nothing is restored afterwards.

Fails closed: the script throws (and the job stops before any test) if a new PowerShell process does not get the
fake GitHub's answer, so a test can never fall back to the public file. The workflow's check "the exe on disk is the
release file" also compares with the local build's SHA-256, which is never the public file's.
#>
param(
    [string] $Repo,                                                  # owner/name
    [string] $Work = $(Join-Path $env:RUNNER_TEMP 'fake-release'),
    [int] $Port = 8899,
    [switch] $Serve                                                  # internal: run the proxy (started by this script)
)
$ErrorActionPreference = 'Stop'

$code = @'
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

public static class FakeGitHub
{
    public const string Sentinel = "/__tweakium-fake-release__";
    const string AssetHost = "release-assets.githubusercontent.com";
    static readonly string[] Intercepted = { "github.com", "api.github.com", AssetHost, "objects.githubusercontent.com" };
    static readonly object Lock = new object();
    static X509Certificate2 cert;
    static string repo, apiPath, downloadPath, latestPath, assetPath, fileName, jsonFile, exeFile, logFile;

    public static void Run(int port, string thumbprint, string repoName, string tag, string download, string json, string exe, string log)
    {
        logFile = log; repo = repoName; jsonFile = json; exeFile = exe;
        fileName = download.Substring(download.LastIndexOf('/') + 1);
        apiPath = "/repos/" + repo + "/releases/latest";
        downloadPath = download;
        latestPath = "/" + repo + "/releases/latest/download/" + fileName;
        assetPath = "/tweakium-update-test/" + tag + "/" + fileName;
        var store = new X509Store(StoreName.My, StoreLocation.LocalMachine);
        store.Open(OpenFlags.ReadOnly);
        var found = store.Certificates.Find(X509FindType.FindByThumbprint, thumbprint, false);
        store.Close();
        if (found.Count == 0 || !found[0].HasPrivateKey) throw new Exception("Certificate " + thumbprint + " (with its private key) not found.");
        cert = found[0];
        var listener = new TcpListener(IPAddress.Loopback, port);
        listener.Start();
        Log("Listening on 127.0.0.1:" + port + " for " + repo + " (fake release " + tag + ")");
        while (true)
        {
            TcpClient client = listener.AcceptTcpClient();
            ThreadPool.QueueUserWorkItem(delegate { Handle(client); });
        }
    }

    static void Handle(TcpClient client)
    {
        try
        {
            using (client)
            {
                Stream net = client.GetStream();
                string head = ReadHead(net);
                if (head == null) return;
                string[] first = head.Split(new[] { "\r\n" }, StringSplitOptions.None)[0].Split(' ');
                if (first.Length < 3) return;
                if (first[0] != "CONNECT")
                {
                    Log("REFUSED (plain HTTP): " + first[0] + " " + first[1]);
                    Send(net, "HTTP/1.1 502 Bad Gateway\r\nContent-Length: 0\r\nConnection: close\r\n\r\n", null);
                    return;
                }
                string host = first[1].Split(':')[0].ToLowerInvariant();
                int port = first[1].Contains(":") ? int.Parse(first[1].Split(':')[1]) : 443;
                if (Array.IndexOf(Intercepted, host) < 0) { Tunnel(net, host, port); return; }
                Send(net, "HTTP/1.1 200 Connection established\r\n\r\n", null);
                using (var ssl = new SslStream(net, false))
                {
                    ssl.AuthenticateAsServer(cert, false, SslProtocols.Tls12, false);
                    string inner = ReadHead(ssl);
                    if (inner != null) Answer(ssl, host, inner);
                }
            }
        }
        catch (Exception e) { Log("ERROR: " + e.GetType().Name + ": " + e.Message); }
    }

    static void Answer(Stream s, string host, string head)
    {
        string[] lines = head.Split(new[] { "\r\n" }, StringSplitOptions.None);
        string[] first = lines[0].Split(' ');
        string path = first[1];
        int q = path.IndexOf('?');
        if (q >= 0) path = path.Substring(0, q);
        bool noBody = first[0] == "HEAD";
        string where = host + path;

        if (path == Sentinel)
        {
            Reply(s, "200 OK", "text/plain", Encoding.ASCII.GetBytes("fake-github-release"), noBody, null);
            Log("CHECK " + where);
        }
        else if (host == "api.github.com" && Same(path, apiPath))
        {
            Reply(s, "200 OK", "application/json; charset=utf-8", File.ReadAllBytes(jsonFile), noBody, null);
            Log("SERVED the fake release information: " + where);
        }
        else if (host == "github.com" && (Same(path, downloadPath) || Same(path, latestPath)))
        {
            Send(s, "HTTP/1.1 302 Found\r\nLocation: https://" + AssetHost + assetPath + "\r\nContent-Length: 0\r\nConnection: close\r\n\r\n", null);
            Log("REDIRECTED " + where + " -> " + AssetHost + assetPath);
        }
        else if (host == AssetHost && path == assetPath)
        {
            byte[] file = File.ReadAllBytes(exeFile);
            Reply(s, "200 OK", "application/octet-stream", file, noBody, "Content-Disposition: attachment; filename=" + fileName + "\r\n");
            Log("SERVED the local build as " + fileName + " (" + file.Length + " bytes): " + where);
        }
        else if (Regex.IsMatch(path, "^/" + Regex.Escape(repo) + "/releases/(download|latest/download)/", RegexOptions.IgnoreCase)
              || Regex.IsMatch(path, "^/repos/" + Regex.Escape(repo) + "/releases/assets/", RegexOptions.IgnoreCase))
        {
            Reply(s, "404 Not Found", "text/plain", Encoding.ASCII.GetBytes("Blocked by the update test: CI never downloads a real release file."), noBody, null);
            Log("BLOCKED (a real release file of " + repo + "): " + where);
        }
        else Forward(s, host, lines);
    }

    // Anything else on GitHub: the same request, sent to the real site, and its answer sent back as it is.
    static void Forward(Stream client, string host, string[] lines)
    {
        var sb = new StringBuilder(lines[0] + "\r\n");
        long length = 0;
        for (int i = 1; i < lines.Length; i++)
        {
            string l = lines[i];
            int c = l.IndexOf(':');
            if (c <= 0) continue;
            string name = l.Substring(0, c).Trim().ToLowerInvariant();
            if (name == "connection" || name == "proxy-connection" || name == "keep-alive") continue;
            if (name == "content-length") long.TryParse(l.Substring(c + 1).Trim(), out length);
            sb.Append(l + "\r\n");
        }
        sb.Append("Connection: close\r\n\r\n");
        using (var tcp = new TcpClient(host, 443))
        using (var ssl = new SslStream(tcp.GetStream(), false))
        {
            ssl.AuthenticateAsClient(host, null, SslProtocols.Tls12, true);
            byte[] h = Encoding.ASCII.GetBytes(sb.ToString());
            ssl.Write(h, 0, h.Length);
            var buffer = new byte[81920];
            while (length > 0)
            {
                int n = client.Read(buffer, 0, (int)Math.Min(buffer.Length, length));
                if (n <= 0) break;
                ssl.Write(buffer, 0, n);
                length -= n;
            }
            ssl.Flush();
            ssl.CopyTo(client);
            client.Flush();
        }
        Log("FORWARDED to the real " + host + ": " + lines[0]);
    }

    // Not GitHub: a plain tunnel, nothing read or changed.
    static void Tunnel(Stream client, string host, int port)
    {
        using (var tcp = new TcpClient(host, port))
        {
            Stream server = tcp.GetStream();
            Send(client, "HTTP/1.1 200 Connection established\r\n\r\n", null);
            Log("TUNNEL (not GitHub, untouched): " + host + ":" + port);
            var back = new Thread(delegate () { try { server.CopyTo(client); } catch { } try { client.Close(); } catch { } });
            back.IsBackground = true;
            back.Start();
            try { client.CopyTo(server); } catch { }
            try { tcp.Close(); } catch { }
            back.Join(5000);
        }
    }

    static bool Same(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }

    static string ReadHead(Stream s)
    {
        var buf = new List<byte>();
        int b;
        while ((b = s.ReadByte()) != -1)
        {
            buf.Add((byte)b);
            int c = buf.Count;
            if (c > 65536) return null;
            if (c >= 4 && buf[c - 4] == 13 && buf[c - 3] == 10 && buf[c - 2] == 13 && buf[c - 1] == 10)
                return Encoding.ASCII.GetString(buf.ToArray(), 0, c - 4);
        }
        return null;
    }

    static void Reply(Stream s, string status, string type, byte[] body, bool noBody, string extra)
    {
        Send(s, "HTTP/1.1 " + status + "\r\nContent-Type: " + type + "\r\nContent-Length: " + body.Length + "\r\n" + (extra ?? "") + "Connection: close\r\n\r\n", noBody ? null : body);
    }

    static void Send(Stream s, string head, byte[] body)
    {
        byte[] h = Encoding.ASCII.GetBytes(head);
        s.Write(h, 0, h.Length);
        if (body != null) s.Write(body, 0, body.Length);
        s.Flush();
    }

    static void Log(string m)
    {
        lock (Lock) File.AppendAllText(logFile, DateTime.UtcNow.ToString("HH:mm:ss.fff") + "  " + m + "\r\n");
    }
}
'@

# ----- The proxy itself (a hidden PowerShell process started below; it lives until the job ends) -----
if ($Serve) {
    $s = Get-Content -LiteralPath (Join-Path $Work 'settings.json') -Raw | ConvertFrom-Json
    try {
        Add-Type -TypeDefinition $code -Language CSharp -IgnoreWarnings
        [FakeGitHub]::Run([int]$s.Port, $s.Thumbprint, $s.Repo, $s.Tag, $s.DownloadPath, $s.Json, $s.Exe, $s.Log)
    }
    catch { Add-Content -LiteralPath $s.Log -Value "PROXY STOPPED: $_" -Encoding UTF8 }
    return
}

if ($Repo -notmatch '^[\w.-]+/[\w.-]+$') { throw "-Repo must be owner/name, not '$Repo'." }
New-Item -ItemType Directory -Force $Work | Out-Null
$log = Join-Path $Work 'proxy.log'

# 1. GitHub's real answer for the latest release (an API call, not a download).
$headers = @{ 'User-Agent' = 'Tweakium-CI' }
if ($env:GH_TOKEN) { $headers.Authorization = "Bearer $env:GH_TOKEN" }
$raw = (Invoke-WebRequest -UseBasicParsing -Headers $headers "https://api.github.com/repos/$Repo/releases/latest").Content
$release = $raw | ConvertFrom-Json
$asset = @($release.assets | Where-Object { $_.name -like '*.exe' }) | Select-Object -First 1
if (-not $asset) { throw "The latest release ($($release.tag_name)) has no .exe file." }
if ("$($asset.digest)" -notmatch '^sha256:[0-9a-f]{64}$') { throw "GitHub gives no SHA-256 for $($asset.name): '$($asset.digest)'." }
$tag = "$($release.tag_name)"
if ($tag -notmatch '^[\w.-]+$') { throw "Unexpected tag name: '$tag'." }
$url = [uri]$asset.browser_download_url
if ($url.Host -ne 'github.com') { throw "Unexpected download link: $url" }
Write-Host "Latest release: $tag, $($asset.name), $($asset.size) bytes, $($asset.digest) (not downloaded)"

# 2. The release's code, built here: the file the fake release serves.
git fetch --quiet --depth 1 origin "+refs/tags/${tag}:refs/tags/${tag}"
if ($LASTEXITCODE) { throw "git fetch of tag $tag failed." }
$src = Join-Path $Work 'src'
git worktree add --quiet --detach $src "refs/tags/$tag"
if ($LASTEXITCODE) { throw "git worktree add of tag $tag failed." }
$exe = Join-Path $Work $asset.name
& (Join-Path $src 'build\Build-Exe.ps1') -Sortie $exe
if (-not (Test-Path -LiteralPath $exe)) { throw "The code of $tag did not build." }
$size = (Get-Item -LiteralPath $exe).Length
$sha = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash.ToLower()
if ("sha256:$sha" -eq $asset.digest) { throw 'The local build is byte for byte the public file: the test could not tell them apart.' }

# 3. The fake answer: GitHub's real JSON text with only this file's size and SHA-256 changed.
$fake = $raw.Replace("`"$($asset.digest)`"", "`"sha256:$sha`"")
$fake = [regex]::Replace($fake, '("size"\s*:\s*)' + $asset.size + '(?=\s*[,}])', '${1}' + $size)
$check = $fake | ConvertFrom-Json
$fakeAsset = @($check.assets | Where-Object { $_.name -eq $asset.name })[0]
if ($fakeAsset.digest -ne "sha256:$sha" -or [long]$fakeAsset.size -ne $size -or $fakeAsset.browser_download_url -ne $asset.browser_download_url) {
    throw 'Could not write the fake release information.'
}
$json = Join-Path $Work 'release.json'
[IO.File]::WriteAllText($json, $fake, (New-Object Text.UTF8Encoding $false))

# 4. A certificate for github.com and its download hosts, trusted on this machine only.
$cert = New-SelfSignedCertificate -DnsName 'github.com', 'api.github.com', 'release-assets.githubusercontent.com', 'objects.githubusercontent.com' `
    -CertStoreLocation Cert:\LocalMachine\My -NotAfter (Get-Date).AddDays(1) -FriendlyName 'Tweakium update test (fake GitHub, CI only)'
$root = New-Object Security.Cryptography.X509Certificates.X509Store 'Root', 'LocalMachine'
$root.Open('ReadWrite')
$root.Add((New-Object Security.Cryptography.X509Certificates.X509Certificate2 (, $cert.RawData)))
$root.Close()

# 5. The proxy, in its own hidden process.
@{ Port = $Port; Thumbprint = $cert.Thumbprint; Repo = $Repo; Tag = $tag; DownloadPath = $url.AbsolutePath; Json = $json; Exe = $exe; Log = $log } |
    ConvertTo-Json | Set-Content -LiteralPath (Join-Path $Work 'settings.json') -Encoding UTF8
Start-Process powershell.exe -WindowStyle Hidden -ArgumentList '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$PSCommandPath`"", '-Serve', '-Work', "`"$Work`"" | Out-Null
$ready = $false
for ($i = 0; $i -lt 60 -and -not $ready; $i++) {
    Start-Sleep -Milliseconds 500
    try { $t = New-Object Net.Sockets.TcpClient; $t.Connect('127.0.0.1', $Port); $t.Close(); $ready = $true } catch { }
}
if (-not $ready) { Get-Content -LiteralPath $log -ErrorAction SilentlyContinue; throw 'The fake GitHub did not start.' }

# 6. Every .NET Framework program started from now on goes through the proxy (machine.config, 64 and 32 bits).
foreach ($fw in 'Framework64', 'Framework') {
    $file = Join-Path $env:WINDIR "Microsoft.NET\$fw\v4.0.30319\Config\machine.config"
    if (-not (Test-Path -LiteralPath $file)) { continue }
    $xml = New-Object Xml.XmlDocument
    $xml.PreserveWhitespace = $true
    $xml.Load($file)
    $net = $xml.DocumentElement.SelectSingleNode('system.net')
    if (-not $net) { $net = $xml.DocumentElement.AppendChild($xml.CreateElement('system.net')) }
    foreach ($old in @($net.SelectNodes('defaultProxy'))) { [void]$net.RemoveChild($old) }
    $dp = $xml.CreateElement('defaultProxy')
    $dp.SetAttribute('enabled', 'true')
    $dp.SetAttribute('useDefaultCredentials', 'false')
    $p = $xml.CreateElement('proxy')
    $p.SetAttribute('usesystemdefault', 'False')
    $p.SetAttribute('proxyaddress', "http://127.0.0.1:$Port")
    $p.SetAttribute('bypassonlocal', 'True')
    [void]$dp.AppendChild($p)
    [void]$net.AppendChild($dp)
    $xml.Save($file)
}

# 7. Fail closed: a new PowerShell process must get the fake GitHub's answer from both hosts.
$probe = Join-Path $Work 'probe.ps1'
@"
`$ErrorActionPreference = 'Stop'
'PROXY=' + [Net.WebRequest]::DefaultWebProxy.GetProxy([uri]'https://github.com/')
foreach (`$h in 'github.com', 'api.github.com') {
    try { `$h + '=' + (Invoke-WebRequest -UseBasicParsing "https://`$h/__tweakium-fake-release__").Content } catch { `$h + '=ERROR ' + `$_ }
}
"@ | Set-Content -LiteralPath $probe -Encoding UTF8
$answers = @(powershell.exe -NoProfile -ExecutionPolicy Bypass -File $probe)
$answers | ForEach-Object { Write-Host "  $_" }
if (-not ($answers -contains "PROXY=http://127.0.0.1:$Port/") -or -not ($answers -contains 'github.com=fake-github-release') -or -not ($answers -contains 'api.github.com=fake-github-release')) {
    Get-Content -LiteralPath $log -ErrorAction SilentlyContinue
    throw 'The fake GitHub is not in place: stopping before any test, so the public release file is not downloaded.'
}
Write-Host ''
Write-Host "Fake release ready: $tag served as $($asset.name) = the code of $tag built here, $size bytes, sha256:$sha."
Write-Host "The public $($asset.name) is never downloaded by this job (its download count stays the same). Proxy log: $log"
