param(
    [ValidateSet('c', 'd', 'both')][string]$Take = 'both',
    [string]$EnvironmentDirectory = 'E:\4122Game\tmp\qwen-voice-trial',
    [string]$OutputDirectory
)

$ErrorActionPreference = 'Stop'
$voicePython = Join-Path $EnvironmentDirectory '.venv/Scripts/python.exe'
$voiceModel = Join-Path $EnvironmentDirectory 'models/Qwen3-TTS-12Hz-1.7B-VoiceDesign'
if (-not (Test-Path -LiteralPath $voicePython)) {
    throw 'The isolated Qwen voice environment is missing.'
}
if (-not $OutputDirectory) {
    $OutputDirectory = Join-Path (Split-Path $PSScriptRoot -Parent) ('outputs/' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
}
$voiceArguments = @(
    (Join-Path $PSScriptRoot 'generate_abyss_samples.py'),
    '--model', $voiceModel,
    '--output', $OutputDirectory
)
if ($Take -ne 'both') { $voiceArguments += @('--take', $Take) }
& $voicePython @voiceArguments
if ($LASTEXITCODE -ne 0) { throw 'Qwen generation failed; inspect the diagnostic above.' }

$voiceTakes = if ($Take -eq 'both') { @('c', 'd') } else { @($Take) }
foreach ($voiceTake in $voiceTakes) {
    & $voicePython (Join-Path $PSScriptRoot 'postprocess_deity.py') `
        (Join-Path $OutputDirectory ('maw-qwen-' + $voiceTake + '-dry.wav')) `
        (Join-Path $OutputDirectory ('maw-qwen-' + $voiceTake + '-space.wav')) `
        --wet 0.15 --rt60 1.0
    if ($LASTEXITCODE -ne 0) { throw 'Space processing failed; dry recording is preserved.' }
}
& $voicePython (Join-Path $PSScriptRoot 'prepare_listening.py') $OutputDirectory
if ($LASTEXITCODE -ne 0) { throw 'Preparing listening copies failed; raw recordings are preserved.' }
Write-Output ('New candidates saved to: ' + $OutputDirectory)
