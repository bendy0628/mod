$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$dll = Join-Path $root 'bin\Release\netstandard2.1\HowToFish.MoreKnives.dll'
$framework = Join-Path $root '..\KnifeFramework\bin\Release\netstandard2.1\HowToFish.KnifeFramework.dll'
if (!(Test-Path $dll) -or !(Test-Path $framework)) { throw 'Required release DLL is missing.' }
Add-Type -Path 'C:\Program Files (x86)\Steam\steamapps\common\How to Fish\How to Fish\BepInEx\core\Mono.Cecil.dll'
$candidate = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($dll)
$frameworkAssembly = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($framework)
function Assert-True([bool]$condition, [string]$message) { if (!$condition) { throw $message } }
$refs = @($candidate.MainModule.AssemblyReferences | ForEach-Object Name)
Assert-True ($refs -contains 'HowToFish.KnifeFramework') 'Candidate does not reference KnifeFramework.'
Assert-True (-not (@($frameworkAssembly.MainModule.AssemblyReferences | ForEach-Object Name) -contains 'HowToFish.MoreKnives')) 'Framework incorrectly references Butterfly.'
Assert-True (-not ($refs -contains 'KarambitOnShop')) 'Candidate references Karambit.'
Assert-True (-not ($refs -contains 'HowToFish.KnifeFramework.TestContent')) 'Candidate references TestContent.'
$types = @($candidate.MainModule.Types | ForEach-Object Name)
foreach ($removed in @('KnifeSelectionMenu','ItemPurchasableInteractPatch','PlayerHandsPurchasePatch','ServerBuyItemPatch','ItemNamePatch','ItemCurSkinPatch','ItemStartClientPatch','ToolLoadFromSavePatch','ShopSwap')) { Assert-True (-not ($types -contains $removed)) "Removed generic type remains in candidate: $removed" }
Assert-True ($types -contains 'ButterflyInspectPatch') 'Butterfly-specific inspect patch is missing.'
$source = Get-Content -Raw (Join-Path $root 'src\migrated\MoreKnivesPlugin.cs')
$provider = Get-Content -Raw (Join-Path $root 'src\migrated\ButterflyVisualProvider.cs')
$mechanics = Get-Content -Raw (Join-Path $root 'src\migrated\ButterflyInspectMechanics.cs')
$content = Get-Content -Raw (Join-Path $root 'src\migrated\ButterflyContent.cs')
foreach ($token in @('local.howtofish.moreknives','"butterfly"','PurchaseProxyId = ButterflyContent.PurchaseProxyId','SkinCode = ButterflyContent.SkinCode','Price = ButterflyContent.Price','BepInDependency')) { Assert-True ($source.Contains($token)) "Registration/dependency token missing: $token" }
foreach ($token in @('InventoryPresentation = new KnifeInventoryPresentation','Mesh = KnifeAssets.Get(ButterflyContent.Definition).InventoryMesh','Material = KnifeAssets.Get(ButterflyContent.Definition).BladeMaterial','MeshScale = 0.58f')) { Assert-True ($source.Contains($token)) "Inventory presentation registration token missing: $token" }
foreach ($token in @('PurchaseProxyId = 206','SkinCode = 134','1.991585f','0.502631f','0f, 90f, 0f','IntendedModelScale = 9.43f')) { Assert-True ($content.Contains($token)) "Parity token missing: $token" }
foreach ($token in @('context.PresentationKind != KnifePresentationKind.FirstPersonHeld','context.PresentationRoot','public GameObject Root { get { return _root; } }','UnityEngine.Object.Destroy(_root)','BladePivot','SafeHandlePivot','BiteHandlePivot')) { Assert-True ($provider.Contains($token)) "Provider contract/mechanical token missing: $token" }
foreach ($token in @('ButterflyInspectMechanics.Evaluate','Quaternion.AngleAxis')) { Assert-True ($provider.Contains($token)) "Corrected mechanical token missing: $token" }
foreach ($token in @('SafeHandlePhysicalOpenAngle = 175f','GoldenTimes','Smooth01')) { Assert-True ($mechanics.Contains($token)) "Corrected mechanical source token missing: $token" }
foreach ($token in @('_blade.localRotation = _bladeStart','_safeHandle.localRotation = _safeStart','_biteHandle.localRotation = _biteStart','CancelInspect();')) { Assert-True ($provider.Contains($token)) "Mechanical reset token missing: $token" }
$inspectPatch = Get-Content -Raw (Join-Path $root 'src\migrated\ButterflyInspectPatch.cs')
Assert-True (-not $inspectPatch.Contains('AudioSequenceManager.PlayPlayerSequence')) 'Butterfly Inspect must not dispatch client-side Inspect audio.'
Write-Output 'PASS: migration binary boundary, Framework dependency, registered inventory presentation, removed generic patch ownership, retained inspect patch, registration values, pose/model constants, and provider contract validated.'
