using namespace TaleWorlds.Core
using namespace BannerlordDataLibrary

param(
    [string]$GameBin = $env:BannerlordGameBin
)

$ErrorActionPreference = 'Stop'
$helper = Join-Path $PSScriptRoot '..\scripts\Bannerlord.Workspace.ps1'
if (!$PSBoundParameters.ContainsKey('GameBin') -and (Test-Path -LiteralPath $helper)) {
    . $helper
    $configuredBin = (Get-BannerlordPaths).BannerlordGameBin
    if ($configuredBin) { $GameBin = $configuredBin }
}
if (!$GameBin -and $env:BannerlordGameRoot) { $GameBin = Join-Path $env:BannerlordGameRoot 'bin\Win64_Shipping_Client' }
if (!$GameBin) { throw 'Configure the workspace, set BannerlordGameRoot or pass -GameBin.' }
foreach ($assembly in 'Library', 'ObjectSystem', 'Core', 'DotNet', 'MountAndBlade', 'CampaignSystem') {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $GameBin "TaleWorlds.$assembly.dll"))
}

$moduleDir = Join-Path $PSScriptRoot 'bin/Release/BannerlordDataLibrary'
$manifest = [xml](Get-Content -Raw (Join-Path $moduleDir 'SubModule.xml'))
$entry = $manifest.Module.SubModules.SubModule
$dll = Join-Path $moduleDir "bin/Win64_Shipping_Client/$($entry.DLLName.value)"
$library = [Reflection.Assembly]::LoadFrom($dll)
$null = $library.GetType($entry.SubModuleClassType.value, $true)
if ("v$($library.GetName().Version.ToString(3))" -ne $manifest.Module.Version.value) {
    throw 'Manifest and assembly versions differ'
}

function Assert-Result([bool]$Condition, [string]$Description) {
    if (!$Condition) { throw $Description }
    Write-Output "PASS $Description"
}

function Add-Usage([ItemObject]$Item, [WeaponClass]$Class, [WeaponFlags]$Flags, [hashtable]$Values) {
    $usage = [WeaponComponentData]::new($Item, $Class, $Flags)
    # Set individual game data fields without booting the game's XML loader.
    foreach ($key in $Values.Keys) {
        $property = $usage.GetType().GetProperty($key)
        $property.SetValue($usage, ($Values[$key] -as $property.PropertyType))
    }
    $Item.AddWeapon($usage, $null)
}

function Get-Kit([ItemObject[]]$Items) {
    $equipment = [Equipment]::new()
    for ($i = 0; $i -lt $Items.Length; $i++) {
        $equipment[$i] = [EquipmentElement]::new($Items[$i], $null, $null, $false)
    }
    return [EquipmentInfo]::From($equipment)
}

$sword = [ItemObject]::new('sword')
Add-Usage $sword OneHandedSword MeleeWeapon @{
    SwingDamage = 55
    SwingDamageType = 'Cut'
    ThrustDamage = 23
    ThrustDamageType = 'Pierce'
}
$kit = Get-Kit @($sword)
Assert-Result ($kit.MeleeDamageTypes.Types -eq [DamageKinds]'Cut, Pierce') 'Sword swing and thrust'
Assert-Result (!$kit.RangedDamageTypes.IsOnly('Blunt')) 'Empty set fails exclusive query'
Assert-Result ($kit.Weapons[0].Weapon.PrimaryUsage.Class -eq 'OneHandedSword') 'Primary usage'

$mace = [ItemObject]::new('mace')
Add-Usage $mace Mace MeleeWeapon @{ SwingDamage = 38; SwingDamageType = 'Blunt' }
$kit = Get-Kit @($mace)
Assert-Result ($kit.AllDamageTypes.IsOnly('Blunt')) 'Mace alone is exclusively blunt'
$unknown = [ItemObject]::new('unidentified')
$kit = Get-Kit @($mace, $unknown)
Assert-Result ($kit.MeleeDamageTypes.HasAny('Blunt') -and !$kit.AllDamageTypes.IsOnly('Blunt')) 'Incomplete kit keeps positive evidence only'

$sling = [ItemObject]::new('sling')
Add-Usage $sling Sling RangedWeapon @{ AmmoClass = 'SlingStone' }
$stones = [ItemObject]::new('stones')
Add-Usage $stones SlingStone Consumable @{ ThrustDamage = 4; ThrustDamageType = 'Blunt' }
$arrows = [ItemObject]::new('arrows')
Add-Usage $arrows Arrow Consumable @{ ThrustDamage = 2; ThrustDamageType = 'Pierce' }
$kit = Get-Kit @($sling, $arrows)
Assert-Result ($kit.HasSling -and !$kit.HasCompatibleAmmo -and $kit.RangedDamageTypes.Types -eq 'None') 'Sling cannot use arrows'
$kit = Get-Kit @($sling, $arrows, $stones, $sword)
Assert-Result ($kit.HasCompatibleAmmo -and $kit.RangedDamageTypes.IsOnly('Blunt')) 'Only compatible ammunition contributes'
Assert-Result ($kit.AllDamageTypes.Types -eq [DamageKinds]'Cut, Pierce, Blunt') 'Combined damage'

$javelin = [ItemObject]::new('generated_javelin')
Add-Usage $javelin Javelin 'RangedWeapon, Consumable' @{ ThrustDamage = 60; ThrustDamageType = 'Pierce' }
Add-Usage $javelin OneHandedPolearm MeleeWeapon @{ ThrustDamage = 20; ThrustDamageType = 'Pierce' }
$kit = Get-Kit @($javelin)
Assert-Result ($kit.HasThrowingWeapon -and $kit.JavelinStacks -eq 1 -and $kit.Weapons[0].Weapon.JavelinSource -eq 'ItemId') 'One stack across alternate usages'
Assert-Result ($kit.MeleeDamageTypes.IsOnly('Pierce') -and $kit.RangedDamageTypes.IsOnly('Pierce')) 'Throwing and melee usages'
Assert-Result ((Get-Kit @($javelin, $javelin)).JavelinStacks -eq 2) 'Two distinct stacks'

$stone = [ItemObject]::new('stone')
Add-Usage $stone Stone 'RangedWeapon, Consumable' @{ AmmoClass = 'Stone'; ThrustDamageType = 'Blunt'; ThrustDamage = 10 }
$kit = Get-Kit @($stone)
Assert-Result ($kit.HasThrowingWeapon -and $kit.RangedDamageTypes.IsOnly('Blunt')) 'Self-supplied thrown stones'

$unknownAmmo = [ItemObject]::new('unknown_stones')
Add-Usage $unknownAmmo SlingStone Consumable @{ ThrustDamageType = 'Invalid' }
$kit = Get-Kit @($sling, $unknownAmmo, $stones)
Assert-Result ($kit.HasCompatibleAmmo -and !$kit.RangedDamageTypes.IsComplete -and !$kit.RangedDamageTypes.IsOnly('Blunt')) 'Unknown projectile prevents exclusive matches'
