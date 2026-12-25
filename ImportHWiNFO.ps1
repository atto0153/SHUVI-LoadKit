# Optional offline import. Does not launch HWiNFO or install a driver.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
function Select-Csv([string]$title) {
 $d = New-Object System.Windows.Forms.OpenFileDialog
 try { $d.Title=$title; $d.Filter='CSV files (*.csv)|*.csv'; $d.InitialDirectory=$PSScriptRoot
       if($d.ShowDialog() -ne [System.Windows.Forms.DialogResult]::OK){return $null}; return $d.FileName
 } finally { $d.Dispose() }
}
$session = Select-Csv 'Select LoadKit system CSV (load-YYYY...csv)'
if(!$session){exit}
$external = Select-Csv 'Select completed HWiNFO sensor CSV'
if(!$external){exit}
if($session -eq $external){throw 'Choose different files.'}
$anchor = Import-Csv -LiteralPath $session | Select-Object -First 1
if(!$anchor.qpc_ticks -or !$anchor.qpc_frequency -or !$anchor.timestamp){throw 'Not a LoadKit system CSV'}
$anchorTime = [DateTimeOffset]::Parse($anchor.timestamp,[Globalization.CultureInfo]::InvariantCulture)
$anchorQpc = [long]$anchor.qpc_ticks; $frequency=[long]$anchor.qpc_frequency
if($frequency -le 0){throw 'Invalid QPC frequency'}
$base = Join-Path (Split-Path $session -Parent) ([IO.Path]::GetFileNameWithoutExtension($session))
$first = Get-Content -LiteralPath $external -TotalCount 1
$delimiter = if (($first.ToCharArray() | Where-Object {$_ -eq ';'}).Count -gt ($first.ToCharArray() | Where-Object {$_ -eq ','}).Count){';'}else{','}
$rows=Import-Csv -LiteralPath $external -Delimiter $delimiter
if(!$rows){throw 'External CSV has no rows'}
$names=@($rows[0].PSObject.Properties.Name)
$dateName = $names | Where-Object { $_ -match '^Date$' } | Select-Object -First 1
$timeName = $names | Where-Object { $_ -match '^Time$' } | Select-Object -First 1
if(!$dateName -or !$timeName){throw 'Expected Date and Time columns; localized headers require renaming to Date, Time.'}
$metrics=@($names | Where-Object { $_ -match 'Effective Clock|Thermal Throttl|Power Limit|Current Limit|EDP|Performance Limit|PCIe|Memory Clock|XMP' })
if(!$metrics){throw 'No recognized sensor headers. No values inferred.'}
$out=New-Object 'System.Collections.Generic.List[object]'
[long]$skipped=0
foreach($r in $rows){
 $str=([string]$r.$dateName)+' '+([string]$r.$timeName)
 $ts=[datetime]::MinValue
 $ok=[datetime]::TryParse($str,[Globalization.CultureInfo]::CurrentCulture,[Globalization.DateTimeStyles]::AllowWhiteSpaces,[ref]$ts)
 if(!$ok){$ok=[datetime]::TryParse($str,[Globalization.CultureInfo]::InvariantCulture,[Globalization.DateTimeStyles]::AllowWhiteSpaces,[ref]$ts)}
 if(!$ok){$skipped++;continue}
 $instant = [DateTimeOffset]::new([DateTime]::SpecifyKind($ts,[DateTimeKind]::Local))
 $qpc=$anchorQpc+[long](($instant-$anchorTime).TotalSeconds*$frequency)
 foreach($k in $metrics){$out.Add([pscustomobject]@{timestamp=$instant.ToString('o');approx_qpc_ticks=$qpc;sensor=$k;value=$r.$k})}
}
if($out.Count -eq 0){throw "No parsable sensor rows. Date format or locale mismatch."}
$target=$base+'-external-sensors.csv'
if(Test-Path -LiteralPath $target){throw "Output already exists: $target"}
$out | Export-Csv -LiteralPath $target -NoTypeInformation -Encoding UTF8
$index=Join-Path ($base+'-incidents') 'index.csv'
if(Test-Path -LiteralPath $index){
 foreach($incident in (Import-Csv -LiteralPath $index)){
  $dir=Join-Path ($base+'-incidents') ('incident-'+([int]$incident.incident).ToString('D2'))
  $dest=Join-Path $dir 'external-sensors.csv'
  $start=[double]$incident.qpc_ticks
  $end=$start
  if($incident.PSObject.Properties['end_qpc'] -and $incident.end_qpc){$end=[math]::Max($start,[double]$incident.end_qpc)}
  $out | Where-Object { [double]$_.approx_qpc_ticks -ge ($start-10*$frequency) -and [double]$_.approx_qpc_ticks -le ($end+10*$frequency) } | Export-Csv -LiteralPath $dest -NoTypeInformation -Encoding UTF8
 }
}
Write-Host "Saved $($out.Count) values; skipped timestamp rows: $skipped"
Write-Host 'Wall-clock-derived synchronization is approximate; system time changes/DST may invalidate alignment.'
