param([switch]$FocusBuild)
$outputName = if ($FocusBuild) { "DeskRest.Focus.exe" } else { "DeskRest.Pet.exe" }
$compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
& "$compiler\csc.exe" /nologo /target:winexe /codepage:65001 /lib:"$compiler\WPF" /r:System.Xaml.dll,WindowsBase.dll,PresentationCore.dll,PresentationFramework.dll /out:$outputName DeskRest.cs Cat.cs RestSession.cs
if ($LASTEXITCODE) { throw "Build failed" }
