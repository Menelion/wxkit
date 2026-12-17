# What test-aot.ps1 and test-package.ps1 share, dot-sourced.

function Add-VisualStudioInstaller {
	# vcvarsall.bat in the Visual Studio 2026 Build Tools runs vswhere.exe by name.
	if (-not $IsWindows) { return }
	$installer = Join-Path ${env:ProgramFiles(x86)} "Microsoft Visual Studio/Installer"
	if ((Test-Path $installer) -and -not ($env:PATH -split ";" -contains $installer)) { $env:PATH = "$installer;$env:PATH" }
}

function Get-PublishedExecutable([string]$directory, [string]$name, [string]$what) {
	$extras = Get-ChildItem $directory -File | Where-Object { $_.Name -like "*wxkitnative*" }
	if ($extras) { throw "$what still ships $($extras.Name -join ', ') beside it." }
	if (-not $IsMacOS) { return Join-Path $directory ($IsWindows ? "$name.exe" : $name) }
	$bundle = Join-Path $directory "$name.app"
	plutil -lint (Join-Path $bundle "Contents/Info.plist") | Out-Null
	if ($LASTEXITCODE -ne 0) { throw "$what has no valid Info.plist." }
	codesign --verify --strict $bundle
	if ($LASTEXITCODE -ne 0) { throw "$what isn't validly signed." }
	return Join-Path $bundle "Contents/MacOS/$name"
}

function Test-Smoke([string]$executable, [string]$what) {
	$process = Start-Process $executable -ArgumentList "--smoke" -PassThru
	if (-not $process.WaitForExit(30000)) {
		Stop-Process -Id $process.Id
		throw "$what did not exit within 30 seconds."
	}
	if ($process.ExitCode -ne 0) { throw "$what exited with $($process.ExitCode)." }
}
