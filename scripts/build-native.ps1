param(
	[string[]]$Runtimes = @($IsLinux ? "linux-x64" : $IsMacOS ? "osx-arm64" : "win-x64")
)
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$source = Join-Path $root "native/shim"
$wxWidgets = Join-Path $root "native/wxWidgets"
$windowsArchitectures = @{ "win-x64" = "x64"; "win-arm64" = "ARM64"; "win-x86" = "Win32" }
$linuxArchitectures = @{ "linux-x64" = "x86_64"; "linux-arm64" = "aarch64" }
$macArchitectures = @{ "osx-arm64" = "arm64"; "osx-x64" = "x86_64" }
$webView2Architectures = @{ "win-x64" = "x64"; "win-arm64" = "arm64"; "win-x86" = "x86" }
# No newer than .NET itself requires.
$macDeploymentTarget = "12.0"
# GNU ld reads each static library once, in order, so each comes before the ones it uses.
$linuxLinkOrder = @("wxkitnative", "webview", "xrc", "html", "stc", "scintilla", "lexilla", "core", "xml", "base", "tiff", "jpeg", "png", "webpdemux", "webp", "sharpyuv", "regex", "expat", "zlib")
$windowsLibraries = @("kernel32.lib", "user32.lib", "gdi32.lib", "gdiplus.lib", "msimg32.lib", "comdlg32.lib", "winspool.lib", "winmm.lib", "shell32.lib", "shlwapi.lib", "comctl32.lib", "ole32.lib", "oleaut32.lib", "uuid.lib", "rpcrt4.lib", "advapi32.lib", "version.lib", "ws2_32.lib", "wininet.lib", "oleacc.lib", "uxtheme.lib", "imm32.lib", "dwmapi.lib", "usp10.lib")

function Invoke-Checked([string]$description) {
	if ($LASTEXITCODE -ne 0) { throw "$description failed." }
}

function Build-Catalogs([string]$output) {
	$catalogs = Join-Path $output "locale"
	Remove-Item -Recurse -Force $catalogs -ErrorAction SilentlyContinue
	$msgfmt = Get-Command msgfmt -ErrorAction SilentlyContinue
	if (-not $msgfmt) {
		if ($env:CI) { throw "msgfmt, from GNU gettext, is not installed, so wxWidgets' catalogs cannot be compiled." }
		Write-Warning "msgfmt, from GNU gettext, is not installed, so wxWidgets' catalogs are not compiled, and its own text, such as stock button labels, stays in English. Install gettext and run this script again to compile them."
		return
	}
	foreach ($catalog in Get-ChildItem (Join-Path $wxWidgets "locale") -Filter *.po) {
		$directory = Join-Path $catalogs $catalog.BaseName
		New-Item -ItemType Directory -Force $directory | Out-Null
		& $msgfmt.Source --output-file (Join-Path $directory "wxstd.mo") $catalog.FullName
		Invoke-Checked "Compiling $($catalog.Name)"
	}
}

function Get-VisualStudio {
	$vswhere = Join-Path ${env:ProgramFiles(x86)} "Microsoft Visual Studio/Installer/vswhere.exe"
	$studio = & $vswhere -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -format json | ConvertFrom-Json | Select-Object -First 1
	if (-not $studio) { throw "No Visual Studio with the C++ tools was found." }
	return $studio
}

function Get-WindowsCMake($studio) {
	$command = Get-Command cmake -ErrorAction SilentlyContinue
	if ($command) { return $command.Source }
	$bundled = Join-Path $studio.installationPath "Common7/IDE/CommonExtensions/Microsoft/CMake/CMake/bin/cmake.exe"
	if (-not (Test-Path $bundled)) { throw "CMake is not on PATH, and Visual Studio has none of its own. Install CMake, or Visual Studio's C++ CMake tools." }
	return $bundled
}

function Get-WindowsGenerator($studio) {
	# Named explicitly: CMake can fall back to Ninja, which can't take -A.
	$years = @{ "16" = "2019"; "17" = "2022"; "18" = "2026" }
	$major = $studio.installationVersion.Split(".")[0]
	if (-not $years.ContainsKey($major)) { throw "Visual Studio $major is not one this script knows the CMake generator for." }
	return "Visual Studio $major $($years[$major])"
}

function Write-Targets([string]$directory, [string[]]$items, [string[]]$webViewItems = @()) {
	# WxKit's targets and the native package's can both import this, so it marks itself imported.
	$lines = @("<Project>", "", "`t<PropertyGroup>", "`t`t<_WxKitLinkTargetsImported>true</_WxKitLinkTargetsImported>", "`t</PropertyGroup>", "", "`t<ItemGroup>") + ($items | ForEach-Object { "`t`t$_" }) + @("`t</ItemGroup>")
	if ($webViewItems.Count -gt 0) {
		$lines += @("", "`t<ItemGroup Condition=`"'`$(WxKitWebView)' == 'true'`">") + ($webViewItems | ForEach-Object { "`t`t$_" }) + @("`t</ItemGroup>")
	}
	$lines += @("", "</Project>")
	Set-Content -Path (Join-Path $directory "WxKit.Native.targets") -Value $lines -Encoding utf8NoBOM
}

if (git -C $wxWidgets submodule status --recursive | Where-Object { $_ -match "^[-+]" }) {
	git -C $wxWidgets submodule update --init --recursive --depth 1
	Invoke-Checked "Fetching the wxWidgets submodules"
}

function Get-LinkRank([string]$name) {
	for ($index = 0; $index -lt $linuxLinkOrder.Count; $index++) {
		if ($name -like "*$($linuxLinkOrder[$index])*") { return $index }
	}
	throw "$name is a library the link order does not place."
}

function Get-Needed([string]$library) {
	readelf -d $library | Select-String "\(NEEDED\)\s+Shared library: \[(.+)\]" | ForEach-Object { $_.Matches[0].Groups[1].Value } | Where-Object { $_ -notlike "ld-linux*" }
}

function Build-Linux([string]$runtime) {
	if (-not $IsLinux) { throw "$runtime builds on Linux." }
	$machine = (uname -m)
	if ($machine -ne $linuxArchitectures[$runtime]) { throw "$runtime builds on a $($linuxArchitectures[$runtime]) machine, and this one is $machine." }
	$build = Join-Path $root "artifacts/native-build/$runtime"
	$output = Join-Path $root "artifacts/native/$runtime"
	# The compile commands are what scripts/check-tidy.ps1 reads.
	cmake -S $source -B $build -G Ninja "-DCMAKE_BUILD_TYPE=Release" "-DCMAKE_EXPORT_COMPILE_COMMANDS=ON"
	Invoke-Checked "Configuring $runtime"
	cmake --build $build --target wxkitnative_static wxkitnative wxkitnative_webview
	Invoke-Checked "Building $runtime"
	$static = Join-Path $output "static"
	$shared = Join-Path $output "shared"
	Remove-Item -Recurse -Force $static, $shared -ErrorAction SilentlyContinue
	New-Item -ItemType Directory -Force $static, $shared, (Join-Path $shared "webview") | Out-Null
	$libraries = @(Get-ChildItem (Join-Path $build "wx/lib") -Filter *.a)
	if ($libraries.Count -eq 0) { throw "The build did not produce any wxWidgets libraries." }
	$libraries += Get-Item (Join-Path $build "static/libwxkitnative.a")
	foreach ($library in $libraries) { Copy-Item $library.FullName $static }
	$library = Join-Path $build "shared/libwxkitnative.so"
	Copy-Item $library $shared
	$webView = Join-Path $build "shared/webview/libwxkitnative.so"
	Copy-Item $webView (Join-Path $shared "webview")
	# By soname, so build machines need GTK but not its development packages.
	$needed = @(Get-Needed $library)
	if ($needed.Count -eq 0) { throw "readelf found no libraries the shared library needs." }
	$webViewNeeded = @(Get-Needed $webView | Where-Object { $_ -notin $needed })
	if (-not ($webViewNeeded | Where-Object { $_ -like "libwebkit2gtk*" })) { throw "readelf found no WebKitGTK among the libraries the web view's shared library needs." }
	$items = @($libraries | Sort-Object { Get-LinkRank $_.Name } | ForEach-Object { "<NativeLibrary Include=`"`$(MSBuildThisFileDirectory)$($_.Name)`" />" })
	$items += $needed | ForEach-Object { "<NativeLibrary Include=`"-l:$_`" />" }
	Write-Targets $static $items ($webViewNeeded | ForEach-Object { "<NativeLibrary Include=`"-l:$_`" />" })
	Build-Catalogs $output
	Write-Host "Built $runtime into $output"
}

function Build-Mac([string]$runtime) {
	if (-not $IsMacOS) { throw "$runtime builds on macOS." }
	$build = Join-Path $root "artifacts/native-build/$runtime"
	$output = Join-Path $root "artifacts/native/$runtime"
	cmake -S $source -B $build -G Ninja "-DCMAKE_BUILD_TYPE=Release" "-DCMAKE_OSX_ARCHITECTURES=$($macArchitectures[$runtime])" "-DCMAKE_OSX_DEPLOYMENT_TARGET=$macDeploymentTarget"
	Invoke-Checked "Configuring $runtime"
	cmake --build $build --target wxkitnative_static wxkitnative
	Invoke-Checked "Building $runtime"
	$static = Join-Path $output "static"
	$shared = Join-Path $output "shared"
	Remove-Item -Recurse -Force $static, $shared -ErrorAction SilentlyContinue
	New-Item -ItemType Directory -Force $static, $shared | Out-Null
	$libraries = @(Get-ChildItem (Join-Path $build "wx/lib") -Filter *.a)
	if ($libraries.Count -eq 0) { throw "The build did not produce any wxWidgets libraries." }
	$libraries += Get-Item (Join-Path $build "static/libwxkitnative.a")
	foreach ($library in $libraries) { Copy-Item $library.FullName $static }
	$library = Join-Path $build "shared/libwxkitnative.dylib"
	Copy-Item $library $shared
	$loads = @(otool -L $library | Select-Object -Skip 1 | ForEach-Object { ($_.Trim() -split " ")[0] })
	$system = foreach ($load in $loads) {
		if ($load -match "^/System/Library/Frameworks/([^/]+)\.framework/") { "-Wl,-framework,$($Matches[1])" }
		# libSystem is always linked, and .NET links libobjc itself.
		elseif ($load -match "^/usr/lib/lib(.+?)(\.[0-9A-Z]+)*\.dylib$" -and $Matches[1] -notin @("System", "objc")) { "-l$($Matches[1])" }
	}
	if (-not ($system -contains "-Wl,-framework,Cocoa" -or $system -contains "-Wl,-framework,AppKit")) { throw "otool found no Cocoa or AppKit among the libraries the shared library loads." }
	$webKit = "-Wl,-framework,WebKit"
	if (-not ($system -contains $webKit)) { throw "otool found no WebKit among the libraries the shared library loads." }
	$items = @($libraries | Sort-Object { Get-LinkRank $_.Name } | ForEach-Object { "<NativeLibrary Include=`"`$(MSBuildThisFileDirectory)$($_.Name)`" />" })
	$items += $system | Select-Object -Unique | Where-Object { $_ -ne $webKit } | ForEach-Object { "<NativeLibrary Include=`"$_`" />" }
	Write-Targets $static $items @("<NativeLibrary Include=`"$webKit`" />")
	Build-Catalogs $output
	Write-Host "Built $runtime into $output"
}

& (Join-Path $PSScriptRoot "patch-wxwidgets.ps1")

$studio = $null
foreach ($runtime in $Runtimes) {
	if ($linuxArchitectures.ContainsKey($runtime)) {
		Build-Linux $runtime
		continue
	}
	if ($macArchitectures.ContainsKey($runtime)) {
		Build-Mac $runtime
		continue
	}
	if (-not $windowsArchitectures.ContainsKey($runtime)) { throw "$runtime is not a runtime this script can build yet." }
	if (-not $studio) {
		$studio = Get-VisualStudio
		$generator = Get-WindowsGenerator $studio
		$cmake = Get-WindowsCMake $studio
	}
	$build = Join-Path $root "artifacts/native-build/$runtime"
	$output = Join-Path $root "artifacts/native/$runtime"
	& $cmake -S $source -B $build -G $generator -A $windowsArchitectures[$runtime] "-DCMAKE_MSVC_RUNTIME_LIBRARY=MultiThreaded"
	Invoke-Checked "Configuring $runtime"
	& $cmake --build $build --config Release --parallel --target wxkitnative_static wxkitnative wxkit_resources
	Invoke-Checked "Building $runtime"
	$static = Join-Path $output "static"
	$shared = Join-Path $output "shared"
	Remove-Item -Recurse -Force $static, $shared -ErrorAction SilentlyContinue
	New-Item -ItemType Directory -Force $static, $shared | Out-Null
	$libraries = @(Get-ChildItem (Join-Path $build "wx/lib") -Recurse -Filter *.lib | Where-Object { $_.Directory.Name -like "vc*_lib" })
	if ($libraries.Count -eq 0) { throw "The build did not produce any wxWidgets libraries." }
	$libraries += Get-Item (Join-Path $build "static/wxkitnative.lib")
	$resources = Get-ChildItem (Join-Path $build "wxkit_resources.dir") -Recurse -Filter wxkit.res | Select-Object -First 1
	if (-not $resources) { throw "The build did not produce wxkit.res." }
	$loader = Get-ChildItem (Join-Path $build "wx") -Recurse -Filter WebView2LoaderStatic.lib | Where-Object { $_.Directory.Name -eq $webView2Architectures[$runtime] } | Select-Object -First 1
	if (-not $loader) { throw "The build has no WebView2LoaderStatic.lib for $runtime." }
	$libraries += $loader
	$sdk = $loader.Directory.Parent.Parent.Parent.FullName
	$licenses = Join-Path $output "licenses/webview2"
	New-Item -ItemType Directory -Force $licenses | Out-Null
	foreach ($file in "LICENSE.txt", "NOTICE.txt") { Copy-Item (Join-Path $sdk $file) $licenses }
	foreach ($library in $libraries) { Copy-Item $library.FullName $static }
	Copy-Item $resources.FullName $static
	# wxWidgets' CMake build doesn't name the Windows libraries in its objects. The web view's
	# loader is named, and found through /LIBPATH.
	$items = @($libraries | Sort-Object Name | ForEach-Object { "<NativeLibrary Include=`"`$(MSBuildThisFileDirectory)$($_.Name)`" />" })
	$items += '<NativeLibrary Include="' + ($windowsLibraries -join ";") + '" />'
	$items += '<LinkerArg Include="/LIBPATH:&quot;$(MSBuildThisFileDirectory.TrimEnd(''\''))&quot;" />'
	$items += '<WxKitResource Include="$(MSBuildThisFileDirectory)wxkit.res" />'
	Write-Targets $static $items
	Copy-Item (Join-Path $build "shared/wxkitnative.dll") $shared
	$symbols = Join-Path $build "shared/wxkitnative.pdb"
	if (Test-Path $symbols) { Copy-Item $symbols $shared }
	Build-Catalogs $output
	Write-Host "Built $runtime into $output"
}
