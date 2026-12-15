param(
	[string]$Runtime = "win-x64",
	[string[]]$Samples = @(),
	[int]$TimeoutSeconds = 30
)
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent

# vcvarsall.bat in the Visual Studio 2026 Build Tools runs vswhere.exe by name.
if ($IsWindows) {
	$installer = Join-Path ${env:ProgramFiles(x86)} "Microsoft Visual Studio/Installer"
	if ((Test-Path $installer) -and -not ($env:PATH -split ";" -contains $installer)) {
		$env:PATH = "$installer;$env:PATH"
	}
}

$Samples = @($Samples -split "," | ForEach-Object { $_.Trim() } | Where-Object { $_ })
if ($Samples.Count -eq 0) {
	$Samples = @(Get-ChildItem (Join-Path $root "samples/*/*/*.*proj") | ForEach-Object { "$($_.Directory.Parent.Name)/$($_.Directory.Name)" })
}
foreach ($sample in $Samples) {
	$name = Split-Path $sample -Leaf
	$output = Join-Path $root "artifacts/aot/$Runtime/$sample"
	Remove-Item -Recurse -Force $output -ErrorAction SilentlyContinue
	$log = dotnet publish (Join-Path $root "samples/$sample") -c Release -r $Runtime -o $output -nologo 2>&1
	$log | Write-Host
	if ($LASTEXITCODE -ne 0) { throw "Publishing the $sample sample failed." }
	$warnings = @($log | Select-String "warning IL\d+" | Select-Object -ExpandProperty Line -Unique)
	if ($warnings.Count -gt 0) { throw "Publishing the $sample sample gave trim or AOT warnings:`n$($warnings -join "`n")" }
	if ($IsMacOS) {
		$bundle = Join-Path $output "$name.app"
		plutil -lint (Join-Path $bundle "Contents/Info.plist") | Out-Null
		if ($LASTEXITCODE -ne 0) { throw "The $sample sample's Info.plist is not valid." }
		codesign --verify --strict $bundle
		if ($LASTEXITCODE -ne 0) { throw "The $sample sample's bundle is not validly signed." }
		$executable = Join-Path $bundle "Contents/MacOS/$name"
	} else {
		$executable = Join-Path $output ($IsWindows ? "$name.exe" : $name)
	}
	$extras = Get-ChildItem $output -File | Where-Object { $_.Name -like "*wxkitnative*" }
	if ($extras) { throw "The published $sample sample still ships $($extras.Name -join ', ') beside it." }
	$process = Start-Process $executable -ArgumentList "--smoke" -PassThru
	if (-not $process.WaitForExit($TimeoutSeconds * 1000)) {
		Stop-Process -Id $process.Id
		throw "The published $sample sample did not exit within $TimeoutSeconds seconds."
	}
	if ($process.ExitCode -ne 0) { throw "The published $sample sample exited with $($process.ExitCode)." }
	$size = [math]::Round((Get-Item $executable).Length / 1MB, 1)
	Write-Host "The Native AOT $sample sample for $Runtime started and exited cleanly. It is $size MB."
}
