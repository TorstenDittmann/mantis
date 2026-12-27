# Install or update the `mantis` command from the newest GitHub release, on Windows.
#
#   irm https://raw.githubusercontent.com/TorstenDittmann/mantis/main/install.ps1 | iex
#
# $env:MANTIS_VERSION = '0.4.0-beta.13'  installs that version, also an older one.
# $env:MANTIS_NO_PATH = '1'              leaves your PATH alone.
# $env:GITHUB_TOKEN                      is sent to api.github.com only, if it is set, for a higher rate limit.
#
# macOS and Linux have install.sh beside this file. Keep the two in step. tests/install.cs runs both.
# This runs in Windows PowerShell 5.1 and in PowerShell 7. It throws instead of exiting, because `iex` runs it in the
# person's own window, and it keeps to ASCII, because 5.1 reads a file without a byte order mark as ANSI.

function Install-Mantis {
    $ErrorActionPreference = 'Stop'
    $ProgressPreference = 'SilentlyContinue' # The progress bar of 5.1 makes downloads many times slower.
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
    $repo = 'TorstenDittmann/mantis'

    $version = "$env:MANTIS_VERSION" -replace '^v', ''
    if (-not $version) {
        $headers = @{}
        if ($env:GITHUB_TOKEN) { $headers.Authorization = "Bearer $env:GITHUB_TOKEN" }
        try { $releases = Invoke-RestMethod -UseBasicParsing -Headers $headers "https://api.github.com/repos/$repo/releases?per_page=100" }
        catch { throw "GitHub did not list the releases. Try again later, or name a version with `$env:MANTIS_VERSION = '0.4.0-beta.13'. $_" }
        # The newest stable release that has a kit, or the newest beta while there is no stable one. GitHub's own order
        # and its "latest" link do not say this for prereleases.
        $version = $releases | ForEach-Object {
            $name = $_.tag_name -replace '^v', ''
            if ($name -match '^(\d+)\.(\d+)\.(\d+)(?:-(beta|rc)\.(\d+))?$' -and $_.assets.name -contains "Mantis-$name.zip") {
                $rank = switch ($Matches[4]) { 'beta' { 1 } 'rc' { 2 } default { 3 } }
                [pscustomobject]@{
                    Name = $name; Stable = $rank -eq 3; Number = [version]"$($Matches[1]).$($Matches[2]).$($Matches[3])"
                    Rank = $rank; Build = [int]$Matches[5]
                }
            }
        } | Sort-Object Stable, Number, Rank, Build | Select-Object -Last 1 -ExpandProperty Name
        if (-not $version) { throw "No release with a download was found at https://github.com/$repo/releases" }
    }

    $work = Join-Path ([IO.Path]::GetTempPath()) "mantis-$([guid]::NewGuid().ToString('N'))"
    New-Item -ItemType Directory $work | Out-Null
    # A global.json in the current folder must not choose the SDK for this.
    Push-Location $work
    try {
        Write-Host "Downloading Mantis $version"
        $zip = "Mantis-$version.zip"
        foreach ($file in $zip, "$zip.sha256") {
            try { Invoke-WebRequest -UseBasicParsing -OutFile (Join-Path $work $file) "https://github.com/$repo/releases/download/v$version/$file" }
            catch { throw "Could not download $file. See https://github.com/$repo/releases. $_" }
        }
        $expected = (Get-Content (Join-Path $work "$zip.sha256") -Raw).Split(' ')[0]
        # Get-FileHash and Expand-Archive are missing when someone starts 5.1 from PowerShell 7, so use .NET itself.
        $sha = [Security.Cryptography.SHA256]::Create()
        $stream = [IO.File]::OpenRead((Join-Path $work $zip))
        try { $actual = [BitConverter]::ToString($sha.ComputeHash($stream)) -replace '-', '' }
        finally { $stream.Dispose(); $sha.Dispose() }
        if ($actual -ne $expected) {
            throw 'The download does not match its checksum. Nothing was installed.'
        }
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        [IO.Compression.ZipFile]::ExtractToDirectory((Join-Path $work $zip), $work)
        $kit = Join-Path $work "Mantis-$version"

        $major = ((Get-Content (Join-Path $kit 'global.json') -Raw | ConvertFrom-Json).sdk.version).Split('.')[0]
        if (-not (Get-Command dotnet -ErrorAction Ignore) -or -not (dotnet --list-sdks | Where-Object { $_ -like "$major.*" })) {
            throw "Mantis needs the .NET $major SDK. Install it, open a new terminal and run this again: " +
                "https://dotnet.microsoft.com/download/dotnet/$major.0 or, with mise: mise use -g dotnet@$major"
        }

        # The kit holds the tool as a package. This configuration makes its folder the only source, so nothing is looked
        # up on NuGet and the person's own NuGet settings do not matter.
        Move-Item (Join-Path $kit 'packages') (Join-Path $work 'packages')
        $config = Join-Path $work 'nuget.config'
        Set-Content $config -Encoding Ascii @'
<configuration>
  <packageSources><clear /><add key="mantis" value="packages" /></packageSources>
  <packageSourceMapping><clear /></packageSourceMapping>
</configuration>
'@
        # 5.1 turns what a program writes to standard error into an error of its own, so look at the exit code alone.
        $ErrorActionPreference = 'Continue'
        $log = dotnet tool update Mantis.Cli.Local --global --version $version --allow-downgrade --configfile $config 2>&1
        $code = $LASTEXITCODE
        $ErrorActionPreference = 'Stop'
        if ($code -ne 0) {
            throw "dotnet could not install the tool. If a game or a coding agent is using mantis, close it first.`n$($log -join "`n")"
        }

        $user = if ($env:DOTNET_CLI_HOME) { $env:DOTNET_CLI_HOME } else { $env:USERPROFILE }
        $tools = Join-Path $user '.dotnet\tools'
        $exe = Join-Path $tools 'mantis.exe'
        $ErrorActionPreference = 'Continue'
        & $exe --version 2>&1 | Out-Null
        if ($LASTEXITCODE -ne 0) {
            # The command looks for .NET in its usual places. mise and others put it elsewhere.
            $runtime = dotnet --list-runtimes | Where-Object { $_ -like "Microsoft.NETCore.App $major.*" } | Select-Object -Last 1
            $root = $runtime -replace '^[^\[]*\[(.*)[\\/]shared[\\/]Microsoft\.NETCore\.App\]$', '$1'
            $env:DOTNET_ROOT = $root
            & $exe --version 2>&1 | Out-Null
            if ($LASTEXITCODE -ne 0) { throw "mantis was installed in $tools but does not start." }
            if ($env:MANTIS_NO_PATH) { Write-Host "Set DOTNET_ROOT to $root, or mantis will not find .NET." }
            else {
                [Environment]::SetEnvironmentVariable('DOTNET_ROOT', $root, 'User')
                Write-Host "Set DOTNET_ROOT to $root for your account, so that mantis finds .NET."
            }
        }
        $ErrorActionPreference = 'Stop'
        Write-Host "Installed Mantis $version in $tools"
    }
    finally {
        Pop-Location
        Remove-Item -Recurse -Force $work -ErrorAction Ignore
    }

    $found = (Get-Command mantis -CommandType Application -ErrorAction Ignore | Select-Object -First 1).Source
    if ($found -and $found -ne $exe) { Write-Host "`nAnother mantis comes first on your PATH: $found" }
    if (($env:Path -split ';').TrimEnd('\') -notcontains $tools) {
        if ($env:MANTIS_NO_PATH) { Write-Host "`nAdd $tools to your PATH." }
        else {
            $env:Path = "$env:Path;$tools"
            # Read and write the raw value, so that entries such as %USERPROFILE%\bin keep their variables.
            $key = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey('Environment', $true)
            $raw = [string]$key.GetValue('Path', '', 'DoNotExpandEnvironmentNames')
            $known = $raw -split ';' | ForEach-Object { [Environment]::ExpandEnvironmentVariables($_).TrimEnd('\') }
            if ($known -notcontains $tools) {
                $key.SetValue('Path', (@($raw.TrimEnd(';'), $tools) -ne '' -join ';'), 'ExpandString')
                # Setting any variable this way tells running programs that the environment changed.
                [Environment]::SetEnvironmentVariable('MANTIS_INSTALLED', '1', 'User')
                [Environment]::SetEnvironmentVariable('MANTIS_INSTALLED', $null, 'User')
            }
            $key.Dispose()
            Write-Host "`nAdded $tools to your PATH. Terminals that were already open need a restart."
        }
    }
    Write-Host "`nMake a game and play it:`n`nmantis new MyGame`nmantis play --project MyGame --watch"
}

Install-Mantis
