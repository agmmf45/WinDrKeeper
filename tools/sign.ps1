# Signs WinDrKeeper-Setup.exe for a release: the tool updates itself only to a file with this signature. Upload both files.
# The key stays outside this folder and is never published. -New makes it once; without it no installed copy takes an update any more, so keep a copy of it.
param([string]$File = "$(Split-Path $PSScriptRoot)\WinDrKeeper-Setup.exe", [string]$Key = "$env:USERPROFILE\git\WinDrKeeper-signing-key.xml", [switch]$New)
$ErrorActionPreference = 'Stop'
$how = New-Object Security.Cryptography.CspParameters 24
if ($New) {
    if (Test-Path -LiteralPath $Key) { throw "There is a key already: $Key" }
    $rsa = New-Object Security.Cryptography.RSACryptoServiceProvider 3072, $how
    $rsa.PersistKeyInCsp = $false
    [IO.File]::WriteAllText($Key, $rsa.ToXmlString($true))
    'For Key in Update.cs: ' + [Convert]::ToBase64String($rsa.ExportParameters($false).Modulus)
    return
}
$rsa = New-Object Security.Cryptography.RSACryptoServiceProvider $how
$rsa.PersistKeyInCsp = $false
$rsa.FromXmlString([IO.File]::ReadAllText($Key))
$own = [Convert]::ToBase64String($rsa.ExportParameters($false).Modulus)
if (-not (Select-String -LiteralPath "$(Split-Path $PSScriptRoot)\Update.cs" -SimpleMatch $own -Quiet)) { throw 'Update.cs has another key.' }
$path = (Resolve-Path -LiteralPath $File).Path
[IO.File]::WriteAllBytes("$path.sig", $rsa.SignData([IO.File]::ReadAllBytes($path), 'SHA256'))
"$path.sig"
