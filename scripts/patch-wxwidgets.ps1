$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$wxWidgets = Join-Path $root "native/wxWidgets"
$patches = Get-ChildItem (Join-Path $root "native/patches/wxWidgets") -Filter *.patch | Sort-Object Name
# Copies of the patches applied, as a patch may not reverse on its own once a later one changes the lines next to it.
$applied = git -C $wxWidgets rev-parse --path-format=absolute --git-path wxkit-patches
if ($LASTEXITCODE -ne 0) { throw "native/wxWidgets is not a git checkout." }
if (Test-Path $applied) {
	$copies = Get-ChildItem $applied -Filter *.patch | Sort-Object Name
	$want = $patches | ForEach-Object { "$($_.Name) $((Get-FileHash $_.FullName).Hash)" }
	$have = $copies | ForEach-Object { "$($_.Name) $((Get-FileHash $_.FullName).Hash)" }
	if ("$want" -eq "$have") { return }
	foreach ($copy in ($copies | Sort-Object Name -Descending)) {
		git -C $wxWidgets apply --reverse $copy.FullName
		if ($LASTEXITCODE -ne 0) { throw "Taking $($copy.Name) out of wxWidgets failed, as native/wxWidgets has changes of its own there." }
		Remove-Item $copy.FullName
	}
}
foreach ($patch in $patches) {
	# Against the commit's own files, which a patch WxKit applied doesn't change.
	git -C $wxWidgets apply --cached --reverse --check $patch.FullName 2>$null
	if ($LASTEXITCODE -eq 0) { throw "The wxWidgets WxKit pins has $($patch.Name) already. Delete the patch, and its line in native/patches/wxWidgets/README.md." }
	git -C $wxWidgets apply --reverse --check $patch.FullName 2>$null
	if ($LASTEXITCODE -eq 0) { continue }
	git -C $wxWidgets apply --check $patch.FullName
	if ($LASTEXITCODE -ne 0) { throw "$($patch.Name) no longer applies to wxWidgets. If the wxWidgets WxKit pins has it now, delete the patch, and its line in native/patches/wxWidgets/README.md." }
	git -C $wxWidgets apply $patch.FullName
	if ($LASTEXITCODE -ne 0) { throw "Applying $($patch.Name) failed." }
	Write-Host "Applied $($patch.Name) to wxWidgets."
}
New-Item -ItemType Directory -Force $applied | Out-Null
$patches | Copy-Item -Destination $applied
