$ErrorActionPreference = "Stop"
$Host.UI.RawUI.WindowTitle = "Optical Phase Scrambling — Bootstrap"

function Write-Step($msg) {
    Write-Host ""
    Write-Host "[==] $msg" -ForegroundColor Cyan
}

function Write-Ok($msg) {
    Write-Host "[ok] $msg" -ForegroundColor Green
}

function Write-Warn($msg) {
    Write-Host "[!!] $msg" -ForegroundColor Yellow
}

function Write-Fail($msg) {
    Write-Host "[xx] $msg" -ForegroundColor Red
}

Write-Host ""
Write-Host "================================================================" -ForegroundColor Magenta
Write-Host "  OPTICAL PHASE SCRAMBLING — Cryptographic FFT Lab" -ForegroundColor Magenta
Write-Host "  Bootstrap automatico de dependencias" -ForegroundColor Magenta
Write-Host "================================================================" -ForegroundColor Magenta

Write-Step "Verificando plataforma"
if (-not $IsWindows -and $PSVersionTable.Platform -ne $null -and $PSVersionTable.Platform -ne "Win32NT") {
    Write-Fail "Este projeto foi desenhado para Windows (WinForms + System.Drawing.Common)."
    exit 1
}
Write-Ok "Sistema operacional: Windows"

Write-Step "Verificando .NET SDK"
$dotnetOk = $false
try {
    $sdks = dotnet --list-sdks 2>$null
    if ($sdks) {
        $has8 = $sdks | Where-Object { $_ -match "^8\." }
        if ($has8) {
            Write-Ok ".NET 8 SDK encontrado: $($has8 | Select-Object -First 1)"
            $dotnetOk = $true
        } else {
            Write-Warn "Foi encontrado dotnet, mas nao o SDK 8.x:"
            $sdks | ForEach-Object { Write-Host "       $_" }
        }
    }
} catch {
    Write-Warn "Comando 'dotnet' nao encontrado no PATH."
}

if (-not $dotnetOk) {
    Write-Host ""
    Write-Fail "O .NET 8 SDK e obrigatorio para executar este projeto."
    Write-Host ""
    Write-Host "  Baixe e instale em:" -ForegroundColor Yellow
    Write-Host "  https://dotnet.microsoft.com/en-us/download/dotnet/8.0" -ForegroundColor White
    Write-Host ""
    Write-Host "  Apos a instalacao, FECHE este terminal, abra um NOVO" -ForegroundColor Yellow
    Write-Host "  e rode este script novamente." -ForegroundColor Yellow
    Write-Host ""
    $resp = Read-Host "Deseja abrir a pagina de download agora? (s/n)"
    if ($resp -eq "s" -or $resp -eq "S") {
        Start-Process "https://dotnet.microsoft.com/en-us/download/dotnet/8.0"
    }
    exit 1
}

Write-Step "Verificando estrutura do projeto"
$required = @(
    "FFT.Core/FFT.Core.csproj",
    "FFT.Imaging/FFT.Imaging.csproj",
    "FFT.UI/FFT.UI.csproj",
    "FFT.Tests/FFT.Tests.csproj",
    "FFT.PhaseScrambling.sln"
)
$missing = $required | Where-Object { -not (Test-Path $_) }
if ($missing) {
    Write-Fail "Arquivos obrigatorios faltando:"
    $missing | ForEach-Object { Write-Host "       $_" -ForegroundColor Red }
    Write-Host ""
    Write-Host "Voce esta executando este script na raiz do projeto?" -ForegroundColor Yellow
    exit 1
}
Write-Ok "Estrutura do projeto valida (4 projetos + solucao)"

Write-Step "Restaurando dependencias NuGet"
dotnet restore FFT.PhaseScrambling.sln 2>&1 | Out-Host
if ($LASTEXITCODE -ne 0) {
    Write-Fail "Falha ao restaurar pacotes NuGet."
    exit 1
}
Write-Ok "Pacotes NuGet restaurados"

Write-Step "Compilando solucao (Debug)"
dotnet build FFT.PhaseScrambling.sln -c Debug --nologo 2>&1 | Out-Host
if ($LASTEXITCODE -ne 0) {
    Write-Fail "Falha na compilacao."
    exit 1
}
Write-Ok "Compilacao bem-sucedida"

Write-Step "Executando suite de testes matematicos"
dotnet run --project FFT.Tests -c Debug --no-build 2>&1 | Out-Host
if ($LASTEXITCODE -ne 0) {
    Write-Warn "Alguns testes falharam. Verifique a saida acima."
} else {
    Write-Ok "Todos os testes matematicos passaram"
}

Write-Step "Iniciando interface grafica"
Write-Host "  Janela do programa abrindo em segundos..." -ForegroundColor Gray
Write-Host "  Para encerrar, feche a janela ou pressione Ctrl+C neste terminal." -ForegroundColor Gray
Write-Host ""
dotnet run --project FFT.UI -c Debug --no-build
