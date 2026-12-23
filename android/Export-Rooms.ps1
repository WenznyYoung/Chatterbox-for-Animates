# Run locally with PowerShell 7 in the Windows account that runs Chatterbox.
param([string]$Destination = "$PSScriptRoot/../dist/Chatterbox-rooms.json")
$ErrorActionPreference = 'Stop'
$path = Join-Path $HOME '.chatterbox/v1/account.bin'
$raw = [Security.Cryptography.ProtectedData]::Unprotect(
    [IO.File]::ReadAllBytes($path), $null, [Security.Cryptography.DataProtectionScope]::CurrentUser)
try {
    $profile = [Text.Encoding]::UTF8.GetString($raw) | ConvertFrom-Json -AsHashtable
    if (!$profile.Manager.Id -or !$profile.Owner -or !$profile.Groups.Count) { throw 'No bound group' }
    $bots = @{}
    $groups = foreach ($room in $profile.Groups) {
        foreach ($name in $room.Roles) {
            if (!$profile.Bots[$name].Id) { throw 'Missing bot' }
            $bots[$name] = $profile.Bots[$name].Id
        }
        @{ Id=$room.Id; Alias=$room.Alias; Listener=$room.Listener; Roles=$room.Roles
           Muted=$room.Muted; RandomOrder=$room.RandomOrder; SharePhotos=$room.SharePhotos }
    }
    # Allowlist only routing fields. Never serialize the account object or any credentials.
    $data = @{ Manager=$profile.Manager.Id; Owner=$profile.Owner; Groups=@($groups); Bots=$bots } |
        ConvertTo-Json -Depth 6 -Compress
    if ($data -match 'token|secret|password|\d{5,}:[A-Za-z0-9_-]{20,}') { throw 'Unexpected credential field' }
    $out = [IO.Path]::GetFullPath($Destination)
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($out)) | Out-Null
    $file = [IO.File]::Open($out,[IO.FileMode]::CreateNew)
    try { $file.Write([Text.Encoding]::UTF8.GetBytes($data)) } finally { $file.Dispose() }
    "Wrote $($profile.Groups.Count) rooms, $($bots.Count) bots. Keep the file private."
} finally {
    [Array]::Clear($raw,0,$raw.Length)
    Remove-Variable profile -ErrorAction SilentlyContinue
}
