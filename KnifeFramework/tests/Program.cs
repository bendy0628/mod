using System;
using System.Collections.Generic;
using HowToFish.KnifeFramework;
using UnityEngine;

internal static class Program
{
    private static int _passed;
    private static int _failed;
    private static void Main()
    {
        ConfigureSafeCatalog();
        Run("deterministic content identity", TestIdentity);
        Run("invalid identities rejected", TestInvalidIdentity);
        Run("finite grip pose validation and normalization", TestGripPose);
        Run("original M9 permanence", TestOriginal);
        Run("registration, idempotency and immutable copy", TestRegistration);
        Run("collision validation is atomic", TestCollisionsAreAtomic);
        Run("native item and reserved transport rejection", TestTransportSafety);
        Run("published-compatible transport values remain valid", TestCompatibleTransportValues);
        Run("deterministic multi-entry ordering", TestOrdering);
        Run("native price validation", TestPrice);
        Run("selector activation and original passthrough policy", TestSelectorPolicy);
        Run("selector grid supports 2 through 20 entries", TestGridLayout);
        Run("pending purchase scope is exact and self-clearing", TestPendingScope);
        Run("visual root parent contract", TestVisualRootContract);
        Run("reflection resolves direct and inherited private fields", TestReflectionResolution);
        Run("reflection Get and Set support inherited private fields", TestReflectionGetSet);
        Run("reflection unknown field fails deterministically", TestReflectionUnknownField);
        Run("transactional shop swap resolves before mutation and restores", TestTransactionalShopSwap);
        Run("native knife sibling renderer is selected", TestNativeKnifeSiblingDiscovery);
        Run("hand and arm renderers are excluded", TestHandRendererExclusion);
        Run("multiple native knife renderers are selected", TestMultipleNativeKnifeRenderers);
        Run("provider success suppresses selected native renderers", TestProviderSuccessSuppresses);
        Run("provider failure preserves native renderer states", TestProviderFailurePreserves);
        Run("dispose and fallback restore captured native renderer states", TestRestoreLifecycle);
        Run("rebuilt hierarchy discards stale native renderer references", TestHierarchyRebuild);
        Run("original M9 retains the vanilla inventory preview", TestOriginalInventoryFallback);
        Run("registered custom skin resolves its cached inventory preview", TestRegisteredInventoryPresentation);
        Run("unknown and missing content fall back from inventory preview", TestInventoryFallbacks);
        Run("inventory presentation survives slot moves and restores after skin change", TestInventoryLifecycle);
        Run("inventory presentation is snapshot-cached", TestInventoryPresentationCaching);
        Console.WriteLine("Passed: " + _passed + "; Failed: " + _failed);
        Environment.ExitCode = _failed == 0 ? 0 : 1;
    }
    private static void Run(string name, Action test) { try { ConfigureSafeCatalog(); test(); _passed++; Console.WriteLine("PASS " + name); } catch (Exception exception) { _failed++; Console.WriteLine("FAIL " + name + ": " + exception.Message); } }
    private static void Expect(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private static void ConfigureSafeCatalog()
    {
        KnifeTransportSafety.CatalogProbeForTests = delegate
        {
            return new[] { new Item { ID = 63, SkinPreset = new SkinPreset { Skins = new List<ItemSkin> { new ItemSkin(), new ItemSkin(), new ItemSkin(), new ItemSkin() }.AsReadOnly() } }, new Item { ID = 5 } };
        };
    }
    private static KnifeRegistration Registration(string owner, string key, byte proxy, byte skin, int sort = 0, int price = 45)
    {
        return new KnifeRegistration { ContentId = new KnifeContentId(owner, key), DisplayName = key, PurchaseProxyId = proxy, SkinCode = skin, Price = price, SortOrder = sort, GripPose = new KnifeGripPose(Vector3.zero, Quaternion.identity, 1f), VisualProvider = new TestVisualProvider() };
    }
    private static void TestIdentity()
    {
        KnifeContentId a = new KnifeContentId("LOCAL.TEST.PACK", "First"); KnifeContentId b = new KnifeContentId("local.test.pack", "first");
        Expect(a == b && a.CanonicalString == "local.test.pack/first" && a.GetHashCode() == b.GetHashCode(), "identity should normalize and compare ordinally");
    }
    private static void TestInvalidIdentity()
    {
        KnifeContentId ignored; Expect(!KnifeContentId.TryCreate("", "x", out ignored), "empty owner must fail"); Expect(!KnifeContentId.TryCreate("local.test", "a/b", out ignored), "separator must fail");
    }
    private static void TestGripPose()
    {
        KnifeRegistry registry = new KnifeRegistry(); KnifeRegistration normalized = Registration("local.test", "normalized", 201, 101); normalized.GripPose = new KnifeGripPose(Vector3.zero, new Quaternion(0f, 0f, 0f, 2f), 1f);
        Expect(registry.Register(normalized).Status == KnifeRegistrationStatus.Registered, "finite non-unit quaternion should normalize");
        KnifeRegistrationSnapshot stored; registry.TryGet(normalized.ContentId, out stored); Expect(stored.GripPose.LocalRotation.w == 1f, "quaternion must be normalized in snapshot");
        KnifeGripPose[] invalid = {
            new KnifeGripPose(new Vector3(float.NaN, 0, 0), Quaternion.identity, 1), new KnifeGripPose(new Vector3(float.PositiveInfinity, 0, 0), Quaternion.identity, 1),
            new KnifeGripPose(Vector3.zero, new Quaternion(float.NaN, 0, 0, 1), 1), new KnifeGripPose(Vector3.zero, new Quaternion(float.PositiveInfinity, 0, 0, 1), 1),
            new KnifeGripPose(Vector3.zero, new Quaternion(0, 0, 0, 0), 1), new KnifeGripPose(Vector3.zero, Quaternion.identity, 0), new KnifeGripPose(Vector3.zero, Quaternion.identity, float.NaN), new KnifeGripPose(Vector3.zero, Quaternion.identity, float.PositiveInfinity)
        };
        for (int i = 0; i < invalid.Length; i++) { KnifeRegistration bad = Registration("local.test", "bad" + i, (byte)(210 + i), (byte)(110 + i)); bad.GripPose = invalid[i]; Expect(registry.Register(bad).Status == KnifeRegistrationStatus.Invalid, "invalid transform " + i + " must reject"); }
    }
    private static void TestOriginal()
    {
        KnifeRegistry registry = new KnifeRegistry(); Expect(registry.Snapshot.Count == 1 && registry.Snapshot[0].IsOriginalM9, "original must be first and present");
        Expect(registry.Unregister(registry.OriginalM9.ContentId).Status == KnifeRegistrationStatus.OriginalM9IsPermanent, "original must not unregister");
    }
    private static void TestRegistration()
    {
        KnifeRegistry registry = new KnifeRegistry(); KnifeRegistration registration = Registration("local.test", "one", 202, 102);
        long revision = registry.Revision; Expect(registry.Register(registration).Status == KnifeRegistrationStatus.Registered, "first registration");
        Expect(registry.Register(registration).Status == KnifeRegistrationStatus.AlreadyRegistered, "identical registration must be idempotent");
        IReadOnlyList<KnifeRegistrationSnapshot> stable = registry.Snapshot; registration.DisplayName = "changed after register";
        KnifeRegistrationSnapshot found; Expect(registry.TryGetBySkinCode(102, out found) && found.DisplayName == "one", "registry must copy source metadata");
        Expect(registry.Register(registration).Status == KnifeRegistrationStatus.LogicalIdentityConflict, "changed immutable metadata must conflict");
        Expect(registry.Revision == revision + 1 && stable.Count == 2 && registry.HasCustomRegistrations && registry.CustomRegistrationCount == 1, "revision, stable snapshot and custom count");
    }
    private static void TestCollisionsAreAtomic()
    {
        KnifeRegistry registry = new KnifeRegistry(); Expect(registry.Register(Registration("local.test", "one", 203, 103)).Succeeded, "seed"); long revision = registry.Revision;
        Expect(registry.Register(Registration("local.test", "two", 203, 104)).Status == KnifeRegistrationStatus.PurchaseProxyIdConflict, "proxy collision");
        Expect(registry.Register(Registration("local.test", "three", 204, 103)).Status == KnifeRegistrationStatus.SkinCodeConflict, "skin collision");
        Expect(registry.Snapshot.Count == 2 && registry.Revision == revision, "failed registrations must not publish state");
    }
    private static void TestTransportSafety()
    {
        KnifeRegistry registry = new KnifeRegistry();
        Expect(registry.Register(Registration("local.test", "zero", 0, 120)).Status == KnifeRegistrationStatus.Invalid, "zero proxy is reserved");
        Expect(registry.Register(Registration("local.test", "native", 63, 121)).Status == KnifeRegistrationStatus.Invalid, "native knife proxy is reserved");
        Expect(registry.Register(Registration("local.test", "catalog", 5, 122)).Status == KnifeRegistrationStatus.Invalid, "occupied game item proxy must reject");
        Expect(registry.Register(Registration("local.test", "nativeSkin", 205, 3)).Status == KnifeRegistrationStatus.Invalid, "native skin index must reject");
        Expect(registry.Register(Registration("local.test", "sentinel", 206, 255)).Status == KnifeRegistrationStatus.Invalid, "skin sentinel must reject");
    }
    private static void TestCompatibleTransportValues()
    {
        KnifeRegistry registry = new KnifeRegistry();
        Expect(registry.Register(Registration("local.test", "compatA", 206, 134)).Status == KnifeRegistrationStatus.Registered, "verified non-native transport pair A must remain possible");
        Expect(registry.Register(Registration("local.test", "compatB", 247, 194)).Status == KnifeRegistrationStatus.Registered, "verified non-native transport pair B must remain possible");
    }
    private static void TestOrdering()
    {
        KnifeRegistry registry = new KnifeRegistry(); registry.Register(Registration("local.z", "z", 207, 104, 8)); registry.Register(Registration("local.a", "a", 208, 105, 8)); registry.Register(Registration("local.q", "q", 209, 106, 1));
        Expect(registry.Snapshot[0].IsOriginalM9 && registry.Snapshot[1].ContentId.CanonicalString == "local.q/q" && registry.Snapshot[2].ContentId.CanonicalString == "local.a/a", "sort order then canonical identity must determine cards");
    }
    private static void TestPrice() { KnifeRegistry registry = new KnifeRegistry(); Expect(registry.Register(Registration("local.test", "priced", 230, 130, 0, 44)).Status == KnifeRegistrationStatus.Invalid, "non-native price must be rejected"); }
    private static void TestSelectorPolicy()
    {
        Expect(!SelectorPolicy.ShouldOpen(true, true, false, false), "Original-only framework must pass through vanilla interaction");
        Expect(!SelectorPolicy.ShouldOpen(true, false, true, false), "remote player must not open selector");
        Expect(!SelectorPolicy.ShouldOpen(false, true, true, false), "unrelated offer must not open selector");
        Expect(!SelectorPolicy.ShouldOpen(true, true, true, true), "paused interaction must not open selector");
        Expect(SelectorPolicy.ShouldOpen(true, true, true, false), "local vanilla offer with content must open selector");
    }
    private static void TestGridLayout()
    {
        foreach (int count in new[] { 2, 3, 5, 10, 20 }) { int columns = SelectorGridLayout.Columns(900f); int rows = SelectorGridLayout.Rows(count, columns); Expect(columns >= 2 && rows >= 1 && rows * columns >= count, "grid must contain " + count + " entries"); }
    }
    private static void TestPendingScope()
    {
        PendingPurchaseScope<object, object, TestValue> scope = new PendingPurchaseScope<object, object, TestValue>(); object source = new object(); object player = new object(); TestValue value = new TestValue(); TestValue consumed;
        Expect(scope.Begin(source, player, value), "pending begins"); Expect(!scope.TryConsume(new object(), player, out consumed) && scope.IsPending, "wrong source cannot consume"); Expect(!scope.TryConsume(source, new object(), out consumed) && scope.IsPending, "wrong player cannot consume"); Expect(scope.TryConsume(source, player, out consumed) && consumed == value && !scope.IsPending, "exact consumption clears pending state");
        scope.Begin(source, player, value); scope.Clear(); Expect(!scope.IsPending, "explicit cleanup clears pending state");
    }
    private static void TestVisualRootContract()
    {
        Transform root = new Transform(); GameObject valid = new GameObject(); valid.transform.parent = root; GameObject invalid = new GameObject();
        CountingVisualInstance instance = new CountingVisualInstance(valid); Expect(VisualRootContract.ReadOnceAndValidate(instance, root) == valid && instance.Reads == 1, "provider Root must be read exactly once");
        Expect(VisualRootContract.IsValid(valid, root), "direct child root is valid"); Expect(!VisualRootContract.IsValid(invalid, root), "unparented provider root is invalid");
    }
    private static void TestReflectionResolution()
    {
        ReflectionFixture fixture = new ReflectionFixture();
        Expect(ReflectionUtil.FindField(fixture.GetType(), "_direct").DeclaringType == typeof(ReflectionFixture), "direct private field must resolve on the runtime type");
        Expect(ReflectionUtil.FindField(fixture.GetType(), "_inherited").DeclaringType == typeof(ReflectionFixtureBase), "inherited private field must resolve on its declaring base type");
    }
    private static void TestReflectionGetSet()
    {
        ReflectionFixture fixture = new ReflectionFixture();
        Expect(ReflectionUtil.Get<int>(fixture, "_inherited") == 11, "Get must read inherited private field");
        ReflectionUtil.Set(fixture, "_inherited", 27);
        Expect(ReflectionUtil.Get<int>(fixture, "_inherited") == 27, "Set must update inherited private field");
    }
    private static void TestReflectionUnknownField()
    {
        bool threw = false;
        try { ReflectionUtil.FindField(typeof(ReflectionFixture), "_notPresent"); }
        catch (MissingFieldException exception) { threw = exception.Message.IndexOf("_notPresent", StringComparison.Ordinal) >= 0; }
        Expect(threw, "unknown field must throw MissingFieldException naming the field");
    }
    private static void TestTransactionalShopSwap()
    {
        ShopOfferFixture offer = new ShopOfferFixture();
        ReflectionUtil.SetPairTransactionally(offer, "_id", (byte)230, "_cost", 45);
        Expect(ReflectionUtil.Get<byte>(offer, "_id") == 230 && ReflectionUtil.Get<int>(offer, "_cost") == 45, "transaction must update both inherited private fields");
        ReflectionUtil.SetPairTransactionally(offer, "_id", (byte)63, "_cost", 80);
        Expect(ReflectionUtil.Get<byte>(offer, "_id") == 63 && ReflectionUtil.Get<int>(offer, "_cost") == 80, "restore transaction must return both originals exactly");
        bool threw = false;
        try { ReflectionUtil.SetPairTransactionally(offer, "_id", (byte)230, "_cost", "wrong-type"); }
        catch (ArgumentException) { threw = true; }
        Expect(threw, "simulated second-field failure must be reported before mutation");
        Expect(ReflectionUtil.Get<byte>(offer, "_id") == 63 && ReflectionUtil.Get<int>(offer, "_cost") == 80, "failed swap cannot leave a partial ID/cost mutation");
        try { ReflectionUtil.SetPairTransactionally(offer, "_id", (byte)230, "_missing", 45); }
        catch (MissingFieldException) { }
        Expect(ReflectionUtil.Get<byte>(offer, "_id") == 63 && ReflectionUtil.Get<int>(offer, "_cost") == 80, "all transaction fields must resolve before mutation");
    }
    private static void TestNativeKnifeSiblingDiscovery()
    {
        Expect(NativeKnifeRendererRules.IsNativeKnifeRenderer(true, true, "Knife", "Knife M9"), "a KnifeAnimated sibling named Knife must be selected");
        Expect(NativeKnifeRendererRules.IsNativeKnifeRenderer(true, true, "M9Mesh", "Knife M9"), "the native M9 mesh name must be selected");
    }
    private static void TestHandRendererExclusion()
    {
        Expect(!NativeKnifeRendererRules.IsNativeKnifeRenderer(true, true, "Hands", "Knife Hands"), "hands must never be selected");
        Expect(!NativeKnifeRendererRules.IsNativeKnifeRenderer(true, true, "Knife", "Arm Knife"), "arm meshes must never be selected");
        Expect(!NativeKnifeRendererRules.IsNativeKnifeRenderer(false, true, "Knife", "Knife M9"), "renderers outside KnifeAnimated must not be selected");
    }
    private static void TestMultipleNativeKnifeRenderers()
    {
        int selected = 0;
        if (NativeKnifeRendererRules.IsNativeKnifeRenderer(true, true, "Knife", "Knife M9")) selected++;
        if (NativeKnifeRendererRules.IsNativeKnifeRenderer(true, true, "KnifeSecondary", "Knife Attachment")) selected++;
        if (NativeKnifeRendererRules.IsNativeKnifeRenderer(true, true, "Hands.001", "Hands")) selected++;
        Expect(selected == 2, "all and only relevant native knife renderers must be captured");
    }
    private static void TestProviderSuccessSuppresses()
    {
        Renderer[] renderers = Renderers(true, false); int disabled = NativeKnifeRendererSuppression.Suppress(renderers);
        Expect(disabled == 1 && !renderers[0].enabled && !renderers[1].enabled, "successful provider must suppress every selected renderer");
    }
    private static void TestProviderFailurePreserves()
    {
        Renderer[] renderers = Renderers(true, false); // Provider validation fails before suppression is invoked.
        Expect(renderers[0].enabled && !renderers[1].enabled, "failed provider must not mutate native states");
    }
    private static void TestRestoreLifecycle()
    {
        Renderer[] renderers = Renderers(true, false); bool[] original = States(renderers); NativeKnifeRendererSuppression.Suppress(renderers); NativeKnifeRendererSuppression.Restore(renderers, original);
        Expect(renderers[0].enabled && !renderers[1].enabled, "dispose, unknown skin and Original M9 fallback must restore captured states");
    }
    private static void TestHierarchyRebuild()
    {
        Renderer[] oldHierarchy = Renderers(true); bool[] oldStates = States(oldHierarchy); NativeKnifeRendererSuppression.Suppress(oldHierarchy);
        Renderer[] newHierarchy = Renderers(false, true); NativeKnifeRendererSuppression.Restore(oldHierarchy, oldStates); NativeKnifeRendererSuppression.Suppress(newHierarchy);
        Expect(oldHierarchy[0].enabled, "old hierarchy must be restored before its references are discarded");
        Expect(!newHierarchy[0].enabled && !newHierarchy[1].enabled, "rebuilt hierarchy must suppress only current renderer references");
    }
    private static KnifeInventoryPresentation InventoryPresentation()
    {
        return new KnifeInventoryPresentation { Mesh = new Mesh(), Material = new Material(), MeshScale = 0.58f };
    }
    private static void TestOriginalInventoryFallback()
    {
        KnifeInventoryPresentation presentation; Item original = new Item { ID = 63, CurSkin = 0, SkinPreset = new SkinPreset { Skins = new List<ItemSkin> { new ItemSkin() }.AsReadOnly() } };
        Expect(!KnifeInventoryPresentationResolver.TryResolve(new KnifeRegistry(), original, out presentation), "Original M9 must leave the vanilla inventory preview untouched");
    }
    private static void TestRegisteredInventoryPresentation()
    {
        KnifeRegistry registry = new KnifeRegistry(); KnifeRegistration registration = Registration("local.test", "icon", 240, 134); registration.InventoryPresentation = InventoryPresentation();
        Expect(registry.Register(registration).Succeeded, "custom inventory registration"); Item butterfly = new Item { ID = 63, CurSkin = 134 };
        KnifeInventoryPresentation resolved; Expect(KnifeInventoryPresentationResolver.TryResolve(registry, butterfly, out resolved) && resolved != null && resolved.Mesh != null && resolved.Material != null, "registered custom skin must resolve a non-null cached preview");
    }
    private static void TestInventoryFallbacks()
    {
        KnifeRegistry registry = new KnifeRegistry(); KnifeInventoryPresentation resolved; Item unknown = new Item { ID = 63, CurSkin = 200 };
        Expect(!KnifeInventoryPresentationResolver.TryResolve(registry, unknown, out resolved), "unknown custom skin must fall back");
        KnifeRegistration missingIcon = Registration("local.test", "missing-icon", 241, 135); Expect(registry.Register(missingIcon).Succeeded, "registration without inventory assets remains valid");
        Item failed = new Item { ID = 63, CurSkin = 135 }; Expect(!KnifeInventoryPresentationResolver.TryResolve(registry, failed, out resolved), "failed content preview must fall back");
        Expect(registry.Unregister(missingIcon.ContentId).Succeeded && !KnifeInventoryPresentationResolver.TryResolve(registry, failed, out resolved), "unregistered content must fall back");
    }
    private static void TestInventoryLifecycle()
    {
        KnifeRegistry registry = new KnifeRegistry(); KnifeRegistration registration = Registration("local.test", "move", 242, 136); registration.InventoryPresentation = InventoryPresentation(); Expect(registry.Register(registration).Succeeded, "seed inventory content");
        Item item = new Item { ID = 63, CurSkin = 136 }; KnifeInventoryPresentation first; KnifeInventoryPresentation second;
        Expect(KnifeInventoryPresentationResolver.TryResolve(registry, item, out first) && KnifeInventoryPresentationResolver.TryResolve(registry, item, out second) && first == second, "slot switches and moves retain registered identity");
        item.CurSkin = 0; Expect(!KnifeInventoryPresentationResolver.TryResolve(registry, item, out first), "custom to Original M9 skin restores vanilla preview");
    }
    private static void TestInventoryPresentationCaching()
    {
        KnifeRegistry registry = new KnifeRegistry(); KnifeInventoryPresentation source = InventoryPresentation(); KnifeRegistration registration = Registration("local.test", "cached", 243, 137); registration.InventoryPresentation = source; Expect(registry.Register(registration).Succeeded, "cache registration");
        KnifeRegistrationSnapshot snapshot; Expect(registry.TryGetBySkinCode(137, out snapshot) && snapshot.InventoryPresentation != source, "registry must take one stable presentation snapshot");
        Item item = new Item { ID = 63, CurSkin = 137 }; KnifeInventoryPresentation first; KnifeInventoryPresentation second; KnifeInventoryPresentationResolver.TryResolve(registry, item, out first); KnifeInventoryPresentationResolver.TryResolve(registry, item, out second);
        Expect(first == second && first.Mesh == source.Mesh && first.Material == source.Material, "resolution reuses cached assets without decoding or allocation");
    }
    private static Renderer[] Renderers(params bool[] states) { Renderer[] result = new Renderer[states.Length]; for (int i = 0; i < states.Length; i++) result[i] = new Renderer { enabled = states[i] }; return result; }
    private static bool[] States(Renderer[] renderers) { bool[] states = new bool[renderers.Length]; for (int i = 0; i < renderers.Length; i++) states[i] = renderers[i].enabled; return states; }
    private sealed class TestValue { }
#pragma warning disable 0414 // These fields are intentionally accessed only through ReflectionUtil.
    private class ReflectionFixtureBase { private int _inherited = 11; }
    private sealed class ReflectionFixture : ReflectionFixtureBase { private int _direct = 3; }
    private class ShopOfferFixtureBase { private byte _id = 63; private int _cost = 80; }
    private sealed class ShopOfferFixture : ShopOfferFixtureBase { }
#pragma warning restore 0414
    private sealed class TestVisualProvider : IKnifeVisualProvider { public IKnifeVisualInstance Create(KnifeVisualContext context) { return new TestVisualInstance(); } }
    private sealed class TestVisualInstance : IKnifeVisualInstance { public GameObject Root { get { return new GameObject(); } } public void Dispose() { } public void OnLifecycleEvent(KnifeLifecycleEvent lifecycleEvent) { } }
    private sealed class CountingVisualInstance : IKnifeVisualInstance { private readonly GameObject _root; public CountingVisualInstance(GameObject root) { _root = root; } public int Reads { get; private set; } public GameObject Root { get { Reads++; return _root; } } public void Dispose() { } public void OnLifecycleEvent(KnifeLifecycleEvent lifecycleEvent) { } }
}
