param(
    [Parameter(Mandatory=$true)][string]$CompilerPath,
    [Parameter(Mandatory=$true)][string]$NUnitPath,
    [string]$OutputDirectory = (Join-Path ([IO.Path]::GetTempPath()) ('WhisperRole6-' + [Guid]::NewGuid().ToString('N')))
)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$sources = @(
    'Assets/_Project/Runtime/Core/SanState.cs',
    'Assets/_Project/Runtime/Blessings/BlessingCatalog.cs',
    'Assets/_Project/Runtime/Blessings/BlessingService.cs',
    'Assets/_Project/Runtime/Presentation/BlessingUiBinding.cs',
    'Assets/_Project/Runtime/Presentation/PresentationSettings.cs',
    'Assets/_Project/Runtime/Presentation/SanFeedbackModel.cs',
    'Assets/_Project/Tests/EditMode/BlessingServiceTests.cs',
    'Assets/_Project/Tests/EditMode/BlessingUiBindingTests.cs',
    'Assets/_Project/Tests/EditMode/BlessingPoolExhaustionTests.cs',
    'Assets/_Project/Tests/EditMode/SanFeedbackTests.cs'
)
$shim = Join-Path $OutputDirectory 'UnityDomainShim.cs'
$probe = Join-Path $OutputDirectory 'DomainProbe.cs'
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'role6-verification/UnityDomainShim.cs.txt') -Destination $shim
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'role6-verification/DomainProbe.cs.txt') -Destination $probe
$executable = Join-Path $OutputDirectory 'Role6Domain.exe'
$arguments = @('/nologo', '/target:exe', '/langversion:latest', '/nowarn:0649',
    ('/out:"' + $executable + '"'), ('/r:"' + $NUnitPath + '"'),
    '/r:System.dll', '/r:System.Core.dll', '/r:System.Web.Extensions.dll')
$arguments += $sources | ForEach-Object { '"' + (Join-Path $projectRoot $_) + '"' }
$arguments += @(('"' + $shim + '"'), ('"' + $probe + '"'))
$responseFile = Join-Path $OutputDirectory 'domain.rsp'
[IO.File]::WriteAllLines($responseFile, [string[]]$arguments)
& $CompilerPath /noconfig ('@' + $responseFile)
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Copy-Item -LiteralPath $NUnitPath -Destination (Join-Path $OutputDirectory 'nunit.framework.dll')
& $executable
exit $LASTEXITCODE
