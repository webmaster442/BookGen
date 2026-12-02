$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

# PowerShell 7+ only: treat non-zero native exit codes as terminating errors
if ($PSVersionTable.PSVersion.Major -ge 7) {
    $PSNativeCommandUseErrorActionPreference = $true
}

function Publish-Windows {

    param(
        [bool] $SelfContained,
        [string] $ArchiveName
    )


    if (Test-Path "bin\publish\windows") {
        Remove-Item "bin\publish\windows*" -Recurse -Force
    }

    if (Test-Path "bin\Release") {
        Remove-Item "bin\Release" -Recurse -Force
    }

    New-Item -Path "bin\publish\windows" -ItemType Directory -Force

    dotnet build .\Source\BookGen.SamplePlugin\ -c Release

    dotnet publish -c release -o "bin\publish\windows\bin" --self-contained $SelfContained -r win-x64 -p:PublishReadyToRun=$SelfContained -p:PublishSingleFile=true Source\BookGen\BookGen.csproj
    dotnet publish -c release -o "bin\publish\windows\bin" --self-contained $SelfContained -r win-x64 -p:PublishReadyToRun=$SelfContained -p:PublishSingleFile=true Source\BookGen.Shellprog\BookGen.Shellprog.csproj

    Copy-Item "PublishFiles\install.cmd" "bin\publish\windows\install.cmd"
    Copy-Item "PublishFiles\start_bookgen_shell.cmd" "bin\publish\windows\start_bookgen_shell.cmd"
    Copy-Item "bin\Release\assets.zip" "bin\publish\windows\bin\assets.zip"
    
    Copy-Item "bin\Release\plugins\BookGen.SamplePlugin.plugin" "bin\publish\windows\bin\plugins\BookGen.SamplePlugin.plugin"
    
    New-Item -Path "bin\publish\windows\docs" -ItemType Directory -Force
    Copy-Item ".\LICENCE" "bin\publish\windows\docs\LICENCE.txt"

    .\bin\publish\windows\bin\BookGen.exe build plugin BookGen.SamplePlugin.plugin -d .\Docs -o "bin\publish\windows\docs"
    Compress-Archive -Path "bin\publish\windows\*" -DestinationPath "bin\publish\$ArchiveName" -Force -ErrorAction Stop
}

function Publish-Linux {

    param(
        [bool] $SelfContained,
        [string] $ArchiveName
    )


    if (Test-Path "bin\publish\linux") {
        Remove-Item "bin\publish\linux*" -Recurse -Force
    }

    if (Test-Path "bin\Release") {
        Remove-Item "bin\Release" -Recurse -Force
    }

    New-Item -Path "bin\publish\linux" -ItemType Directory -Force

    dotnet build .\Source\BookGen.SamplePlugin\ -c Release

    dotnet publish -c release -o "bin\publish\linux\bin" --self-contained $SelfContained -r linux-x64 -p:PublishReadyToRun=$SelfContained -p:PublishSingleFile=true Source\BookGen\BookGen.csproj
    dotnet publish -c release -o "bin\publish\linux\bin" --self-contained $SelfContained -r linux-x64 -p:PublishReadyToRun=$SelfContained -p:PublishSingleFile=true Source\BookGen.Shellprog\BookGen.Shellprog.csproj

    Copy-Item "bin\Release\assets.zip" "bin\publish\linux\bin\assets.zip"

    Copy-Item "bin\Release\plugins\BookGen.SamplePlugin.plugin" "bin\publish\linux\bin\plugins\BookGen.SamplePlugin.plugin"
    New-Item -Path "bin\publish\linux\docs" -ItemType Directory -Force
    Copy-Item ".\LICENCE" "bin\publish\linux\docs\LICENCE.txt"
   
    .\bin\publish\windows\bin\BookGen.exe build plugin BookGen.SamplePlugin.plugin -d .\Docs -o "bin\publish\linux\docs"
    
    tar -czvf "bin\publish\$ArchiveName" -C "bin\publish\linux" .
}


Publish-Windows -SelfContained $true -ArchiveName "BookGen-windows-selfcontained.zip"
.\PublishFiles\mkisofs.exe -V BookGen -o .\bin\publish\bookgen-windows.iso -udf .\bin\publish\windows
Publish-Windows -SelfContained $false -ArchiveName "BookGen-windows-net11.zip"

Publish-Linux -SelfContained $true -ArchiveName "BookGen-linux-selfcontained.tar.gz"
Publish-Linux -SelfContained $false -ArchiveName "BookGen-linux-net11.tar.gz"
