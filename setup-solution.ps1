$ErrorActionPreference = "Stop"

dotnet new sln -n FFT.PhaseScrambling

dotnet new classlib -n FFT.Core -f net8.0 -o FFT.Core --force
dotnet new classlib -n FFT.Imaging -f net8.0-windows -o FFT.Imaging --force
dotnet new winforms -n FFT.UI -f net8.0-windows -o FFT.UI --force
if (-not (Test-Path "FFT.Tests\FFT.Tests.csproj")) {
    dotnet new console -n FFT.Tests -f net8.0 -o FFT.Tests
}

Remove-Item -Force -ErrorAction SilentlyContinue "FFT.Core\Class1.cs"
Remove-Item -Force -ErrorAction SilentlyContinue "FFT.Imaging\Class1.cs"
Remove-Item -Force -ErrorAction SilentlyContinue "FFT.UI\Form1.cs"
Remove-Item -Force -ErrorAction SilentlyContinue "FFT.UI\Form1.Designer.cs"
Remove-Item -Force -ErrorAction SilentlyContinue "FFT.UI\Form1.resx"

dotnet sln FFT.PhaseScrambling.sln add FFT.Core\FFT.Core.csproj
dotnet sln FFT.PhaseScrambling.sln add FFT.Imaging\FFT.Imaging.csproj
dotnet sln FFT.PhaseScrambling.sln add FFT.UI\FFT.UI.csproj
dotnet sln FFT.PhaseScrambling.sln add FFT.Tests\FFT.Tests.csproj

dotnet add FFT.Imaging\FFT.Imaging.csproj reference FFT.Core\FFT.Core.csproj
dotnet add FFT.UI\FFT.UI.csproj reference FFT.Core\FFT.Core.csproj
dotnet add FFT.UI\FFT.UI.csproj reference FFT.Imaging\FFT.Imaging.csproj
dotnet add FFT.Tests\FFT.Tests.csproj reference FFT.Core\FFT.Core.csproj

$imagingProj = "FFT.Imaging\FFT.Imaging.csproj"
$xml = [xml](Get-Content $imagingProj)
$propertyGroup = $xml.Project.PropertyGroup | Select-Object -First 1
if (-not $propertyGroup.AllowUnsafeBlocks) {
    $node = $xml.CreateElement("AllowUnsafeBlocks")
    $node.InnerText = "true"
    $propertyGroup.AppendChild($node) | Out-Null
}
if (-not $propertyGroup.UseWindowsForms) {
    $node = $xml.CreateElement("UseWindowsForms")
    $node.InnerText = "true"
    $propertyGroup.AppendChild($node) | Out-Null
}
$xml.Save((Resolve-Path $imagingProj))

dotnet add FFT.Imaging\FFT.Imaging.csproj package System.Drawing.Common

dotnet build FFT.PhaseScrambling.sln -c Debug
