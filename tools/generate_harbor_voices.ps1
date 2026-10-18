# Rebuild the source performances using locally installed Windows Chinese voices.
# These are synthesized performances, not human recordings or CC0 assets.
param([string]$OutputDirectory = (Join-Path $PSScriptRoot '../docs/evidence/current/harbor-audio-2026-10-18/source-voices'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Speech
$null = New-Item -ItemType Directory -Path $OutputDirectory -Force
$performances = @(
    @{ File = 'whisper_sun'; Voice = 'Microsoft Huihui'; Rate = -1; Text = '余火未熄，向光而行。' },
    @{ File = 'whisper_night'; Voice = 'Microsoft Yaoyao'; Rate = -1; Text = '别出声，它在听。' },
    @{ File = 'whisper_maw'; Voice = 'Microsoft Kangkang'; Rate = -1; Text = '献出理智，换取力量。' }
)

foreach ($performance in $performances) {
    $synth = New-Object System.Speech.Synthesis.SpeechSynthesizer
    try {
        $synth.SelectVoice($performance.Voice)
        $synth.Rate = $performance.Rate
        $synth.Volume = 90
        $target = Join-Path $OutputDirectory ($performance.File + '.wav')
        $synth.SetOutputToWaveFile($target)
        $synth.Speak($performance.Text)
        $synth.SetOutputToNull()
        Write-Output ($performance.File + ' | ' + $performance.Voice + ' | ' + $performance.Text)
    }
    finally {
        $synth.Dispose()
    }
}
