param([string]$Configuration = "Release")
$ErrorActionPreference = "Stop"
dotnet build "$PSScriptRoot\KnifeFramework.csproj" -c $Configuration
Copy-Item "$PSScriptRoot\bin\$Configuration\netstandard2.1\HowToFish.KnifeFramework.dll" "$PSScriptRoot\package\BepInEx\plugins\KnifeFramework\HowToFish.KnifeFramework.dll" -Force
