<#
Builds a signed release APK of the Quiz app that classmates can install directly
(send the .apk in Telegram, open it on the phone, allow "install unknown apps").

First run creates signing\quiz-release.keystore and asks you to choose a password.
KEEP THAT FILE AND PASSWORD SAFE (copy them somewhere else too). Every update must be
signed with the same key, otherwise phones refuse to install it over the old version.

Before sharing an update, raise <ApplicationVersion> (and <ApplicationDisplayVersion>)
in Quiz\Quiz\Quiz.csproj.

Usage:   .\build-apk.ps1
Output:  publish\Quiz-<version>.apk
#>
param(
    [string]$KeystorePath = (Join-Path $PSScriptRoot 'signing\quiz-release.keystore'),
    [string]$OutputDir = (Join-Path $PSScriptRoot 'publish')
)

# 'Continue': keytool and dotnet write progress to stderr, which Windows PowerShell
# would otherwise treat as a failure. Real failures are caught via $LASTEXITCODE.
$ErrorActionPreference = 'Continue'
$project = Join-Path $PSScriptRoot 'Quiz\Quiz\Quiz.csproj'
$alias = 'quiz'

if (-not (Get-Command keytool -ErrorAction SilentlyContinue)) {
    throw "keytool not found. Install a Java JDK (it comes with Android Studio / Visual Studio)."
}

function Read-Password([string]$prompt) {
    $secure = Read-Host $prompt -AsSecureString
    $bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
    try { return [Runtime.InteropServices.Marshal]::PtrToStringAuto($bstr) }
    finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr) }
}

# The password can also come from the QUIZ_KEY_PASS environment variable.
$password = $env:QUIZ_KEY_PASS
$newKey = -not (Test-Path $KeystorePath)

if (-not $password) {
    $password = Read-Password 'Keystore password (min 6 characters)'
    if ($newKey) {
        $again = Read-Password 'Repeat the password'
        if ($again -ne $password) { throw 'Passwords do not match.' }
    }
}
if ($password.Length -lt 6) { throw 'Password must be at least 6 characters.' }

$env:QUIZ_KEY_PASS = $password
try {
    if ($newKey) {
        New-Item -ItemType Directory -Force (Split-Path $KeystorePath) | Out-Null
        Write-Host "Creating signing key: $KeystorePath" -ForegroundColor Cyan
        & keytool -genkeypair -keystore $KeystorePath -alias $alias -keyalg RSA -keysize 2048 `
            -validity 10000 -storepass:env QUIZ_KEY_PASS -keypass:env QUIZ_KEY_PASS `
            -dname 'CN=Quiz App, OU=Students, O=Quiz, C=UZ'
        if ($LASTEXITCODE -ne 0) { throw 'keytool failed.' }
        Write-Host 'Back up this keystore file and its password now!' -ForegroundColor Yellow
    }

    $buildOut = Join-Path ([IO.Path]::GetTempPath()) ('quiz-apk-' + [guid]::NewGuid())
    Write-Host 'Building release APK (takes a few minutes)...' -ForegroundColor Cyan
    & dotnet publish $project -f net10.0-android -c Release -o $buildOut `
        -p:AndroidKeyStore=true `
        "-p:AndroidSigningKeyStore=$KeystorePath" `
        "-p:AndroidSigningKeyAlias=$alias" `
        -p:AndroidSigningStorePass=env:QUIZ_KEY_PASS `
        -p:AndroidSigningKeyPass=env:QUIZ_KEY_PASS
    if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }

    $apk = Get-ChildItem $buildOut -Filter '*-Signed.apk' | Select-Object -First 1
    if (-not $apk) { throw "No signed APK found in $buildOut" }

    [xml]$csproj = Get-Content $project
    $version = ($csproj.Project.PropertyGroup | ForEach-Object { $_.ApplicationDisplayVersion } | Where-Object { $_ } | Select-Object -First 1)

    New-Item -ItemType Directory -Force $OutputDir | Out-Null
    $target = Join-Path $OutputDir "Quiz-$version.apk"
    Copy-Item $apk.FullName $target -Force
    Remove-Item $buildOut -Recurse -Force -ErrorAction SilentlyContinue

    $sizeMb = [math]::Round((Get-Item $target).Length / 1MB, 1)
    Write-Host "Done: $target ($sizeMb MB)" -ForegroundColor Green
}
finally {
    Remove-Item Env:QUIZ_KEY_PASS -ErrorAction SilentlyContinue
}
