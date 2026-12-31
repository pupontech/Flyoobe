namespace Flyby11
{
    /// <summary>
    /// The PowerShell script that runs Fido while DNS points at the Lancache server. Fido only
    /// supplies the link; the script downloads it over plain HTTP, which is what a Lancache caches.
    /// Every value is passed in as a parameter.
    /// </summary>
    public static class LancacheFidoScript
    {
        public const string FileName = "Flyby11-LancacheFido.ps1";

        public static string GetText()
        {
            return Text;
        }

        private const string Text = @"param(
    [Parameter(Mandatory = $true)][string]$FidoPath,
    [Parameter(Mandatory = $true)][string]$Language,
    [Parameter(Mandatory = $true)][string]$DownloadDir,
    [Parameter(Mandatory = $true)][string]$LancacheIp,
    [Parameter(Mandatory = $true)][string]$DoneEvent
)

$script:signalled = $false

# Asks Flyby11's helper to put the DNS settings back.
function Send-Done {
    if ($script:signalled) { return }
    $script:signalled = $true
    try {
        $done = [System.Threading.EventWaitHandle]::OpenExisting($DoneEvent)
        [void]$done.Set()
        $done.Dispose()
        Write-Host 'Told Flyby11 to restore your DNS settings. The Flyby11 window shows whether that worked.'
    } catch {
        Write-Host 'Could not signal Flyby11. It restores DNS when it closes; check your DNS settings if in doubt.'
    }
}

try {
    Write-Host ""Asking Fido for the Windows 11 $Language download link...""
    $output = @(& $FidoPath -Win 'Windows 11' -Lang ""^$Language`$"" -GetUrl *>&1)

    $url = $null
    foreach ($line in $output) {
        $text = ""$line"".Trim()
        $uri = $null
        if ([Uri]::TryCreate($text, [UriKind]::Absolute, [ref]$uri) -and ($uri.Scheme -eq 'http' -or $uri.Scheme -eq 'https')) {
            $url = $text
        }
    }
    if (-not $url) {
        $output | ForEach-Object { Write-Host ""$_"" }
        throw 'Fido did not return a download link.'
    }

    $file = [regex]::Match($url, '.*\/(.*\.iso).*').Groups[1].Value
    if (-not $file) { throw ""No ISO file name in the download link: $url"" }
    $destination = Join-Path $DownloadDir $file
    $hostName = ([Uri]$url).Host

    # A Lancache answers DNS for the hosts it caches with its own address (private, CGNAT/VPN, or the server itself).
    $intercepted = $false
    try {
        foreach ($address in [System.Net.Dns]::GetHostAddresses($hostName)) {
            if ($address.AddressFamily -ne 'InterNetwork') { continue }
            $b = $address.GetAddressBytes()
            if ($address.ToString() -eq $LancacheIp -or $b[0] -eq 10 -or ($b[0] -eq 172 -and $b[1] -ge 16 -and $b[1] -le 31) -or ($b[0] -eq 192 -and $b[1] -eq 168) -or ($b[0] -eq 100 -and $b[1] -ge 64 -and $b[1] -le 127)) {
                $intercepted = $true
            }
        }
    } catch {
        Write-Host ""Could not look up ${hostName}: $($_.Exception.Message)""
    }

    if ($intercepted) {
        Write-Host ""Downloading '$file' through the Lancache at $LancacheIp...""
        try {
            Start-BitsTransfer -Source ($url -replace '^https://', 'http://') -Destination $destination -RetryInterval 60 -RetryTimeout 120 -ErrorAction Stop
        } catch {
            Write-Host ""The download through the Lancache failed: $($_.Exception.Message)""
            Send-Done
            Start-Sleep -Seconds 5
            try { Clear-DnsClientCache -ErrorAction Stop } catch {}
            Write-Host ""Downloading '$file' directly from Microsoft instead...""
            Start-BitsTransfer -Source $url -Destination $destination -ErrorAction Stop
        }
    } else {
        Write-Host ""The Lancache at $LancacheIp does not list $hostName, so this download is NOT cached.""
        Write-Host ""Add $hostName to the Lancache's cache domains to fix that.""
        Write-Host ""Downloading '$file' directly from Microsoft...""
        Start-BitsTransfer -Source $url -Destination $destination -ErrorAction Stop
    }

    Write-Host ""Saved to $destination""
} catch {
    Write-Host ""Download failed: $($_.Exception.Message)"" -ForegroundColor Red
} finally {
    Send-Done
}

[void](Read-Host 'Press Enter to close')
";
    }
}
