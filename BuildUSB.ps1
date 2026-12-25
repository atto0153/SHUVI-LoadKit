# Run only on the owner's Windows x64 build PC, never on the customer's PC.
param([string]$OutputDirectory=(Join-Path $PSScriptRoot 'FieldKit'),[string]$PresentMonPath,[string]$ExpectedSha256,[string]$LocalNoticesDirectory,[switch]$WithSensors,[string]$PawnIOInstallerPath,[string]$PawnIOExpectedSha256)
$ErrorActionPreference='Stop'
[Console]::OutputEncoding=New-Object System.Text.UTF8Encoding($false)
if(-not [Environment]::Is64BitOperatingSystem){throw 'Windows x64 required.'}
$dest=[IO.Path]::GetFullPath($OutputDirectory)
if(Test-Path -LiteralPath $dest){throw "Destination already exists; choose a new folder: $dest"}
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if(!(Test-Path -LiteralPath $csc)){throw 'Windows .NET Framework C# compiler unavailable on build PC. No installation will be attempted.'}
$parent=Split-Path -Parent $dest
if(!(Test-Path -LiteralPath $parent)){throw 'Output parent does not exist.'}
$stage=Join-Path $parent ('.SHUVI-build-'+[Guid]::NewGuid().ToString('N'))
$toolDir=Join-Path $stage 'tools'
New-Item -ItemType Directory -Path $toolDir -Force | Out-Null
# Use the original Process object and keep its handle alive until ExitCode
# is read. Start-Process -PassThru can lose the exit code of fast processes.
$buildDiagnostic=New-Object System.Text.StringBuilder
function Invoke-BuildProbe([string]$Path,[string]$Arguments,[int]$TimeoutMs){
 $p=New-Object System.Diagnostics.Process
 try{
  $p.StartInfo.FileName=$Path
  $p.StartInfo.Arguments=$Arguments
  $p.StartInfo.WorkingDirectory=[IO.Path]::GetDirectoryName($Path)
  $p.StartInfo.UseShellExecute=$false
  $p.StartInfo.CreateNoWindow=$true
  $p.StartInfo.RedirectStandardOutput=$true
  $p.StartInfo.RedirectStandardError=$true
  if(!$p.Start()){throw "Could not start probe: $Path"}
  # Process.Start opens a native handle which is retained by this object.
  $stdoutTask=$p.StandardOutput.ReadToEndAsync()
  $stderrTask=$p.StandardError.ReadToEndAsync()
  $finished=$p.WaitForExit($TimeoutMs)
  if(!$finished){
   try{$p.Kill();$p.WaitForExit(3000)|Out-Null}catch{}
  }
  $stdout='';$stderr=''
  if($stdoutTask.Wait(3000)){$stdout=$stdoutTask.Result}else{$stdout='[stdout read timed out]'}
  if($stderrTask.Wait(3000)){$stderr=$stderrTask.Result}else{$stderr='[stderr read timed out]'}
  $exit=$null
  if($p.HasExited){$exit=$p.ExitCode}
  [void]$buildDiagnostic.AppendLine("Probe: $Path $Arguments")
  [void]$buildDiagnostic.AppendLine("Completed: $finished; Exit code: $exit")
  [void]$buildDiagnostic.AppendLine("STDOUT: $stdout")
  [void]$buildDiagnostic.AppendLine("STDERR: $stderr")
  Write-Host "Probe: $([IO.Path]::GetFileName($Path)); completed=$finished; exit=$exit"
  if($stdout){Write-Host ($stdout.TrimEnd())}
  if($stderr){Write-Host ($stderr.TrimEnd())}
  if(!$finished){throw "Probe timed out: $Path"}
  if($null -eq $exit){throw "Probe did not report an exit code: $Path"}
  [PSCustomObject]@{ExitCode=[int]$exit;StdOut=$stdout;StdErr=$stderr}
 }finally{$p.Dispose()}
}
$tag='v2.3.1';$assetName='PresentMon-2.3.1-x64.exe'
$assetUrl="https://github.com/GameTechDev/PresentMon/releases/download/$tag/$assetName"
$pm=Join-Path $toolDir 'PresentMon.exe'
try {
 if($PresentMonPath){
  if($ExpectedSha256 -notmatch '^[0-9A-Fa-f]{64}$'){throw 'Local executable requires a trusted expected SHA256.'}
  if(!$LocalNoticesDirectory){throw 'Local executable requires the corresponding upstream LICENSE.txt and THIRD_PARTY.txt directory.'}
  Copy-Item -LiteralPath $PresentMonPath -Destination $pm
  foreach($n in @('LICENSE.txt','THIRD_PARTY.txt')){Copy-Item -LiteralPath (Join-Path $LocalNoticesDirectory $n) -Destination (Join-Path $toolDir $n)}
 }else{
  [Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12
  $release=Invoke-RestMethod -Uri "https://api.github.com/repos/GameTechDev/PresentMon/releases/tags/$tag" -Headers @{'User-Agent'='SHUVI-LoadKit'}
  $assets=@($release.assets|Where-Object {$_.name -eq $assetName})
  if($assets.Count -ne 1 -or $assets[0].browser_download_url -ne $assetUrl){throw 'Pinned official asset not found.'}
  if($assets[0].digest -match '^sha256:([0-9A-Fa-f]{64})$'){
   $upstream=$Matches[1]
   if($ExpectedSha256 -and $ExpectedSha256 -ne $upstream){throw 'Supplied hash conflicts with release digest.'}
   $ExpectedSha256=$upstream
  }
  Invoke-WebRequest -UseBasicParsing -Uri $assetUrl -OutFile $pm
  foreach($n in @('LICENSE.txt','THIRD_PARTY.txt')){Invoke-WebRequest -UseBasicParsing -Uri "https://raw.githubusercontent.com/GameTechDev/PresentMon/$tag/$n" -OutFile (Join-Path $toolDir $n)}
 }
 $hash=(Get-FileHash -Algorithm SHA256 -LiteralPath $pm).Hash
 if($ExpectedSha256){
  if($ExpectedSha256 -notmatch '^[0-9A-Fa-f]{64}$' -or $hash -ne $ExpectedSha256){throw 'PresentMon SHA256 mismatch.'}
 }else{
  $sig=Get-AuthenticodeSignature -LiteralPath $pm
  if($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Subject -notmatch '(?i)(Intel Corporation|Intel Corp\.)'){throw 'No upstream digest or valid Intel signature. Obtain the trusted release SHA256 and rerun with -ExpectedSha256.'}
 }
 foreach($n in @('LICENSE.txt','THIRD_PARTY.txt')){if((Get-Item -LiteralPath (Join-Path $toolDir $n)).Length -lt 1){throw "Missing notice: $n"}}
 Set-Content -LiteralPath (Join-Path $toolDir 'PresentMon.sha256') -Value $hash -Encoding ASCII
 $exe=Join-Path $stage 'SHUVI_LoadKit.exe'
 $src=Join-Path $PSScriptRoot 'LoadKit.cs'
 $appIcon=Join-Path $PSScriptRoot 'assets\SHUVI.ico'
 if(!(Test-Path -LiteralPath $appIcon -PathType Leaf)){throw 'Missing SHUVI application icon.'}
 & $csc /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /main:Shuvi.PortableEntry "/out:$exe" "/win32icon:$appIcon" "/resource:$appIcon,Shuvi.App.ico" /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Management.dll "$src"
 if($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $exe)){throw 'C# compilation failed.'}
 if($WithSensors){
  $dotnet=Get-Command dotnet.exe -ErrorAction SilentlyContinue
  if(!$dotnet){throw 'Optional sensor mode requires .NET 10 SDK on the OWNER build PC only.'}
  $sdk=@(& $dotnet.Source --list-sdks)
  if(!($sdk -match '^10\.')){throw 'Install .NET 10 SDK on the OWNER build PC, then retry.'}
  $sensorDir=Join-Path $stage 'sensors'
  $project=Join-Path $PSScriptRoot 'SensorHost\SensorHost.csproj'
  & $dotnet.Source restore $project -r win-x64 -p:SelfContained=true --source 'https://api.nuget.org/v3/index.json' --verbosity normal
  if($LASTEXITCODE -ne 0){throw 'Optional sensor host restore failed.'}
  & $dotnet.Source publish $project -c Release -r win-x64 --self-contained true --no-restore -p:PublishSingleFile=false -p:PublishTrimmed=false -o $sensorDir
  if($LASTEXITCODE -ne 0){throw 'Optional sensor host publish failed.'}
  $hostExe=Join-Path $sensorDir 'SHUVI_SensorHost.exe'
  if(!(Test-Path -LiteralPath $hostExe)){throw 'Missing sensor host executable.'}
  $hostTest=Join-Path $stage 'SensorHost-selftest.txt'
  $sensorProbe=Invoke-BuildProbe $hostExe '--self-test' 20000
  Set-Content -LiteralPath $hostTest -Value $sensorProbe.StdOut -Encoding UTF8
  if($sensorProbe.ExitCode -ne 0 -or $sensorProbe.StdOut -notmatch '(?m)^PASS: sensor host runtime and library\s*$'){
   throw 'Sensor host runtime self-test failed; see the probe output and build failure log.'
  }
  Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'SENSOR-NOTICES.txt') -Destination (Join-Path $sensorDir 'SENSOR-NOTICES.txt')
  # Preserve canonical upstream license and third-party licensing material.
  $lhmBase='https://raw.githubusercontent.com/LibreHardwareMonitor/LibreHardwareMonitor/v0.9.6/'
  try{Invoke-WebRequest -UseBasicParsing -Uri ($lhmBase+'LICENSE') -OutFile (Join-Path $sensorDir 'LibreHardwareMonitor-LICENSE.txt')}catch{Invoke-WebRequest -UseBasicParsing -Uri ($lhmBase+'LICENSE.txt') -OutFile (Join-Path $sensorDir 'LibreHardwareMonitor-LICENSE.txt')}
  $noticeFound=$false
  foreach($name in @('THIRD-PARTY-LICENSES','THIRD-PARTY-NOTICES.txt','THIRD-PARTY-LICENSES.txt')){
   try{Invoke-WebRequest -UseBasicParsing -Uri ($lhmBase+$name) -OutFile (Join-Path $sensorDir 'LibreHardwareMonitor-THIRD-PARTY.txt');$noticeFound=$true;break}catch{}
  }
  if(!$noticeFound){throw 'Could not retrieve tagged LibreHardwareMonitor third-party notices.'}
  $hostFiles=@(Get-ChildItem -LiteralPath $sensorDir -Recurse -File)
  $hostFiles|ForEach-Object {
   "{0}  {1}" -f (Get-FileHash -Algorithm SHA256 -LiteralPath $_.FullName).Hash,$_.FullName.Substring($sensorDir.Length+1)
  }|Set-Content -LiteralPath (Join-Path $sensorDir 'SensorHost.sha256') -Encoding UTF8
  if($PawnIOInstallerPath){
   if($PawnIOExpectedSha256 -notmatch '^[0-9A-Fa-f]{64}$'){throw 'Supply a trusted official PawnIO setup SHA256.'}
   $driverDir=Join-Path $stage 'driver'
   New-Item -ItemType Directory -Path $driverDir | Out-Null
   $setup=Join-Path $driverDir 'PawnIO_setup.exe'
   Copy-Item -LiteralPath $PawnIOInstallerPath -Destination $setup
   $driverHash=(Get-FileHash -Algorithm SHA256 -LiteralPath $setup).Hash
   if($driverHash -ne $PawnIOExpectedSha256){throw 'PawnIO setup hash mismatch.'}
   $sig=Get-AuthenticodeSignature -LiteralPath $setup
   if($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Subject -notmatch '(?i)namazso'){throw 'PawnIO installer must have a valid official namazso signature.'}
   Set-Content -LiteralPath (Join-Path $driverDir 'PawnIO.sha256') -Value $driverHash -Encoding ASCII
  }
 }elseif($PawnIOInstallerPath){throw 'Use -WithSensors when preparing a driver installer.'}
 # Self-test uses only synthetic fixtures, no load or ETW.
 $mainProbe=Invoke-BuildProbe $exe '--self-test' 120000
 $test=Join-Path $stage 'SelfTest-result.txt'
 $testText=''
 if(Test-Path -LiteralPath $test){$testText=[string](Get-Content -LiteralPath $test -Raw -Encoding UTF8)}
 [void]$buildDiagnostic.AppendLine("LoadKit self-test result file: $testText")
 if($testText){Write-Host ($testText.TrimEnd())}
 if($mainProbe.ExitCode -ne 0 -or !$testText.StartsWith('PASS:')){throw 'LoadKit self-test failed; see build failure log.'}
 # Run the anonymized real-world regression from source; the fixture is not shipped in FieldKit.
 $fixture=Join-Path $PSScriptRoot 'tests\fixtures\field-case-01'
 if(!(Test-Path -LiteralPath ($fixture+'-frames.csv')) -or !(Test-Path -LiteralPath ($fixture+'-nvidia.csv'))){throw 'Missing field regression fixture.'}
 $fieldProbe=Invoke-BuildProbe $exe ('--field-regression "'+$fixture+'"') 120000
 $fieldTest=Join-Path $stage 'FieldRegression-result.txt'
 $fieldText=''
 if(Test-Path -LiteralPath $fieldTest){$fieldText=[string](Get-Content -LiteralPath $fieldTest -Raw -Encoding UTF8)}
 [void]$buildDiagnostic.AppendLine("Field regression: $fieldText")
 if($fieldText){Write-Host ($fieldText.TrimEnd())}
 if($fieldProbe.ExitCode -ne 0 -or !$fieldText.StartsWith('PASS:')){throw 'Field regression failed; see build failure log.'}
 Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'LICENSE') -Destination (Join-Path $stage 'LICENSE')
 Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'BRAND-NOTICE.txt') -Destination (Join-Path $stage 'BRAND-NOTICE.txt')
 # PresentMon 2.3.1 --help can return 1; inspect usage rather than exit code.
 $pmProbe=Invoke-BuildProbe $pm '--help' 15000
 $combined=$pmProbe.StdOut+[Environment]::NewLine+$pmProbe.StdErr
 if($combined -notmatch '(?i)process_id'){throw 'Unexpected PresentMon help output.'}
 Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'FIELD-README.txt') -Destination (Join-Path $stage 'README.txt')
 # No downloader or source in field folder. An installer is present only if explicitly supplied and verified.
 $manifest=Join-Path $stage 'SHA256SUMS.txt'
 $files=@(Get-ChildItem -LiteralPath $stage -Recurse -File)
 $files | ForEach-Object {
  $relative=$_.FullName.Substring($stage.Length+1)
  "{0}  {1}" -f (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash,$relative
 } | Set-Content -LiteralPath $manifest -Encoding UTF8
 Move-Item -LiteralPath $stage -Destination $dest
 Write-Host "Build + fixture self-test passed. Copy only this folder to USB: $dest"
 Write-Host 'Real clean-Windows runtime, live game ETW and hardware load tests are still required.'
}catch{
 $failure=Join-Path $parent ('BuildFailure-'+[DateTime]::Now.ToString('yyyyMMdd-HHmmss-fff')+'.txt')
 [void]$buildDiagnostic.AppendLine("Build failure: $($_ | Out-String)")
 try{
  [IO.File]::WriteAllText($failure,$buildDiagnostic.ToString(),(New-Object System.Text.UTF8Encoding($true)))
  Write-Host "Build failure diagnostics saved: $failure"
 }catch{Write-Warning "Could not save build failure diagnostics: $_"}
 throw
}finally{
 if(Test-Path -LiteralPath $stage){Remove-Item -LiteralPath $stage -Recurse -Force}
}
