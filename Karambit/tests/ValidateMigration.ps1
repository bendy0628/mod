$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$outputs = Split-Path -Parent $root
$workspace = Split-Path -Parent $outputs
$candidatePath = Join-Path $root 'bin\Release\netstandard2.1\HowToFish.Karambit.dll'
$frameworkPath = Join-Path $outputs 'KnifeFramework\bin\Release\netstandard2.1\HowToFish.KnifeFramework.dll'
$butterflyPath = Join-Path $outputs 'ButterflyKnifeOnShop.Migrated\bin\Release\netstandard2.1\HowToFish.MoreKnives.dll'
$referenceGlb = Join-Path $workspace 'work\reference\karambit\KarambitOnShop\assets\karambit__rubi.glb'
$candidateGlb = Join-Path $root 'assets\karambit__rubi.glb'
$iconPath = Join-Path $root 'assets\icon.png'
$sourceFiles = Get-ChildItem -LiteralPath (Join-Path $root 'src') -Filter '*.cs'
$source = (($sourceFiles | ForEach-Object { Get-Content -LiteralPath $_.FullName -Raw }) -join [Environment]::NewLine)

function Assert-True([bool]$condition, [string]$message) { if (!$condition) { throw $message } }
function Assert-Contains([string]$token, [string]$message) { Assert-True ($source.Contains($token)) $message }
function Assert-NotContains([string]$token, [string]$message) { Assert-True (-not ($source.Contains($token))) $message }

foreach ($required in @($candidatePath, $frameworkPath, $butterflyPath, $referenceGlb, $candidateGlb, $iconPath))
{ Assert-True (Test-Path -LiteralPath $required) "Required file is missing: $required" }

Assert-True ((Get-FileHash -LiteralPath $frameworkPath -Algorithm SHA256).Hash -eq 'AB6F982F216441F609B340719BE8EBF1B100585EDF00E9357637ABB2AB914C32') 'KnifeFramework binary differs from its frozen reference.'
Assert-True ((Get-FileHash -LiteralPath $butterflyPath -Algorithm SHA256).Hash -eq 'AE2A30EA293CF0EE32D6522C060C2F50D565AC566EF1CB8FA2782F749C265DB8') 'Butterfly binary differs from its frozen reference.'
Assert-True ((Get-FileHash -LiteralPath $candidateGlb -Algorithm SHA256).Hash -eq (Get-FileHash -LiteralPath $referenceGlb -Algorithm SHA256).Hash) 'Canonical Karambit GLB differs from the supplied source asset.'

Add-Type -Path 'C:\Program Files (x86)\Steam\steamapps\common\How to Fish\How to Fish\BepInEx\core\Mono.Cecil.dll'
$candidate = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($candidatePath)
$refs = @($candidate.MainModule.AssemblyReferences | ForEach-Object Name)
Assert-True ($refs -contains 'HowToFish.KnifeFramework') 'Karambit does not reference KnifeFramework.'
Assert-True (-not ($refs -contains 'HowToFish.MoreKnives')) 'Karambit references Butterfly.'
Assert-True ($refs -contains '0Harmony') 'Karambit runtime patches do not reference Harmony.'
Assert-True ($candidate.Name.Version.ToString() -eq '0.2.0.0') 'AssemblyVersion is not 0.2.0.0.'
$pluginType = $candidate.MainModule.Types | Where-Object FullName -eq 'HowToFish.Karambit.KarambitPlugin'
$pluginAttribute = $pluginType.CustomAttributes | Where-Object { $_.AttributeType.FullName -eq 'BepInEx.BepInPlugin' }
Assert-True ($null -ne $pluginAttribute) 'BepInPlugin metadata is missing.'
Assert-True ($pluginAttribute.ConstructorArguments[0].Value -eq 'local.howtofish.karambit') 'BepInPlugin GUID changed.'
Assert-True ($pluginAttribute.ConstructorArguments[2].Value -eq '0.2.0') 'BepInPlugin version is not numeric 0.2.0.'

$gamePath = 'C:\Program Files (x86)\Steam\steamapps\common\How to Fish\How to Fish\How to Fish_Data\Managed\Assembly-CSharp.dll'
$game = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($gamePath)
$meleeType = $game.MainModule.Types | Where-Object FullName -eq 'Melee'
$inspectInput = $meleeType.Methods | Where-Object { $_.Name -eq 'InspectInput' -and $_.Parameters.Count -eq 1 } | Select-Object -First 1
Assert-True ($null -ne $inspectInput -and $inspectInput.HasBody) 'Installed game has no Melee.InspectInput callback body.'
$nativeInspectCall = $inspectInput.Body.Instructions | Where-Object {
    $_.Operand -is [Mono.Cecil.MethodReference] -and $_.Operand.DeclaringType.Name -eq 'Tool' -and $_.Operand.Name -eq 'PlayInspectAnim'
} | Select-Object -First 1
Assert-True ($null -ne $nativeInspectCall) 'Melee.InspectInput no longer reaches Tool.PlayInspectAnim.'
$toolType = $game.MainModule.Types | Where-Object FullName -eq 'Tool'
$toolInspect = $toolType.Methods | Where-Object { $_.Name -eq 'PlayInspectAnim' -and $_.Parameters.Count -eq 1 -and $_.Parameters[0].ParameterType.FullName -eq 'System.Boolean' } | Select-Object -First 1
Assert-True ($null -ne $toolInspect -and -not $toolInspect.IsStatic -and $toolInspect.ReturnType.FullName -eq 'System.Void') 'Installed game Tool.PlayInspectAnim(System.Boolean) target differs from the required instance void signature.'
$pluginAwake = $pluginType.Methods | Where-Object Name -eq 'Awake' | Select-Object -First 1
Assert-True (($candidate.MainModule.Types | Where-Object FullName -eq 'HowToFish.Karambit.KarambitInspectHook').Count -eq 0) 'Retired custom Tool.PlayInspectAnim hook is still present.'
Assert-True (($pluginAwake.Body.Instructions | Where-Object { $_.Operand -is [Mono.Cecil.MethodReference] -and $_.Operand.Name -eq 'PatchAll' }).Count -eq 1) 'Plugin startup no longer installs its trace-only Harmony patch set.'

foreach ($token in @(
    'OwnerGuid = "local.howtofish.karambit"','ContentKey = "karambit"','PluginVersion = "0.2.0"',
    'PurchaseProxyId = 247','SkinCode = 194','Price = 45',
    'GripPosition = new Vector3(0.4500001f, -1.70841372f, 2.50262976f)',
    'GripRotation = new Quaternion(0.020556379f, 0.539887548f, -0.835549559f, 0.099778776f)',
    'GripScale = 1f','CanonicalScale = 0.48f'))
{ Assert-Contains $token "Frozen identity/pose metadata is missing: $token" }

foreach ($token in @(
    'KarambitVisualRoot','new GameObject("VisualOffset")',
    'KarambitInspectController','KarambitPoseLibrary','RequiredRightFingerPaths',
    '[HarmonyPatch(typeof(Tool), "PlayInspectAnim")]',
    '[HarmonyPatch(typeof(Tool), "PlayIdleAnim")]',
    'KarambitNativeAnimation.Stop','Owner.IsLocalClient',
    'Karambit presentation loaded: local custom Idle/Inspect owns Karambit bones; native networking/audio remain active.',
    'GripPosition = new Vector3(0.4500001f, -1.70841372f, 2.50262976f)',
    'GripRotation = new Quaternion(0.020556379f, 0.539887548f, -0.835549559f, 0.099778776f)',
    'root.transform.localPosition = -KarambitContent.GripSocket * KarambitContent.CanonicalScale',
    'root.transform.localRotation = Quaternion.Euler(KarambitContent.CanonicalBasisEuler)',
    'root.transform.localScale = Vector3.one * KarambitContent.CanonicalScale',
    'HashSet<int> childNodes',
    'nodes[childIndex].transform.SetParent(nodes[i].transform, false)',
    'foreach (int sceneRoot in sceneRoots) nodes[sceneRoot].transform.SetParent(root.transform, false)',
    'SceneRoots = sceneRoots'))
{ Assert-Contains $token "Production Inspect invariant is missing: $token" }

Assert-Contains 'private void Update()' 'Karambit controller update loop is missing.'
Assert-Contains 'DefaultExecutionOrder(-1000)' 'Karambit controller execution order is not explicit.'
Assert-Contains 'PresentStartEnd = 0.25f' 'Phase 3B PresentStart timing is missing.'
Assert-Contains 'PresentBladeEnd = 0.70f' 'Phase 3B PresentBlade timing is missing.'
Assert-Contains 'HoldEnd = 1.05f' 'Phase 3B Hold timing is missing.'
Assert-Contains 'InspectDuration = 1.45f' 'Phase 3B duration is missing.'
Assert-Contains 'ApplyIdleImmediate();' 'Karambit Idle endpoint restore is missing.'
Assert-Contains 'AnimationField' 'Native Animation reflection field is missing.'
Assert-NotContains 'KarambitInspectHook' 'Retired custom Tool.PlayInspectAnim hook remains in source.'
Assert-NotContains 'AnimationClip' 'Baseline must not generate a replacement animation clip.'
Assert-NotContains 'SampleAnimation' 'Baseline must not sample or replay a replacement animation.'
Assert-NotContains 'SetCurve' 'Baseline must not add custom animation curves.'
Assert-NotContains 'SpinDegrees' 'Independent showcase rotation remains in source.'
Assert-NotContains 'KarambitRingPresentationRoot' 'Retired spin presentation root remains in source.'
Assert-NotContains 'else created.transform.SetParent(root.transform, false)' 'GLTF leaves are still being treated as scene roots.'
Assert-NotContains 'PlayVisibleInspectOrSuppress' 'Native Animation.Play is still intercepted.'
Assert-NotContains '_suppressVisibleInspectForTool' 'Native Inspect is still suppressed for Karambit.'
Assert-NotContains 'native Tool.PlayInspectAnim remains authoritative' 'Retired native-authoritative Inspect baseline remains in source.'
Assert-NotContains '360' 'Phase 3B must not add a 360 degree spin.'
Assert-NotContains '720' 'Phase 3B must not add a 720 degree spin.'
Assert-NotContains '-720' 'Phase 3B must not add a -720 degree spin.'

Assert-Contains 'InventoryMeshScale = 0.058f' 'Existing inventory presentation scale changed during the grip/Inspect pass.'

foreach ($forbidden in @(
    'KarambitAnatomicalGripSolver','KarambitGripSolverCore','KarambitGripProfile','RingInsertionCoordinate',
    'SearchCoarse','SearchRefined','SolveFingerCurl','-karambit-gripsolverdebug','-karambit-inspectcalibration',
    '-karambit-gripcalibration','KeyCode.F','KnifeAccent','RingSpinPivot','KarambitInspectTranslation',
    'AddComponent<Rigidbody>','AddForce','AudioSequenceManager','HandBoneRight','WeaponPositionInHand',
    'WeaponRotationInHand','CaptureRigidGrip','EnforceRigidGrip','_karambitRoot.position =',
    '_karambitRoot.rotation =','_karambitRoot.localPosition =','_karambitRoot.localRotation ='))
{ Assert-NotContains $forbidden "Retired solver/manual/independent choreography remains: $forbidden" }

Assert-True (-not (Test-Path -LiteralPath (Join-Path $root 'src\KarambitAnatomicalGripSolver.cs'))) 'Anatomical runtime solver source was not retired.'
Assert-True (-not (Test-Path -LiteralPath (Join-Path $root 'src\KarambitGripSolverCore.cs'))) 'Anatomical solver core source was not retired.'
Assert-True (-not (Test-Path -LiteralPath (Join-Path $root 'src\KarambitGripProfile.cs'))) 'Generated grip-profile source was not retired.'

$glbBytes = [IO.File]::ReadAllBytes($candidateGlb)
$jsonLength = [BitConverter]::ToUInt32($glbBytes, 12)
$glbJson = [Text.Encoding]::UTF8.GetString($glbBytes, 20, [int]$jsonLength).Trim([char]0,[char]32) | ConvertFrom-Json
Assert-True ($glbJson.nodes.Count -eq 14 -and $glbJson.meshes.Count -eq 6 -and $glbJson.materials.Count -eq 6 -and $glbJson.textures.Count -eq 18) 'Karambit GLB topology changed.'

Write-Output 'PASS: Phase 3B uses a local Karambit controller with native networking/audio retained, preserves the GLTF hierarchy under one VisualOffset, has no spin/custom clip, and preserves frozen Framework/Butterfly hashes.'
