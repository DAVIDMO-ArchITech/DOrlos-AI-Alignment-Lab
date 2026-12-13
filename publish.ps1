$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$build=Join-Path $PSScriptRoot "publish\$([guid]::NewGuid().ToString('N'))"
dotnet publish .\src\AlignmentLab.csproj -r win-x64 -c Release --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:IncludeAllContentForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o $build
if($LASTEXITCODE -ne 0){throw 'Build failed'}
if(!(Test-Path "$build\engine\scratch.py")){throw 'Missing Python engine'}
foreach($name in 'README.md','INSTRUCTIONS.md','THEORY.md','VERIFICATION.md','REFERENCES.md','HOLY_DATA_PROTOCOL.md','LICENSE','NOTICE','THIRD-PARTY-LICENSE.txt','docs'){
 Copy-Item -LiteralPath (Join-Path $PSScriptRoot $name) -Destination $build -Recurse
}
New-Item -ItemType Directory dist -Force | Out-Null
$zip='dist\DOrlos-Alignment-Lab-v1.0.0-win-x64.zip'
Compress-Archive -Path "$build\*" -DestinationPath $zip -Force
Get-FileHash $zip
Write-Output $build
