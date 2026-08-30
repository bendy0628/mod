using System;
using System.Collections.Generic;
using HowToFish.Karambit;
using HowToFish.KnifeFramework;
using UnityEngine;

internal static class Program
{
    private static int _failed;

    private static void Main()
    {
        KnifeTransportSafety.CatalogProbeForTests = () => new[]
        {
            new Item { ID = 63, SkinPreset = new SkinPreset { Skins = new List<ItemSkin> { new ItemSkin(), new ItemSkin(), new ItemSkin(), new ItemSkin() }.AsReadOnly() } },
            new Item { ID = 5 }
        };

        KnifeRegistry registry = new KnifeRegistry();
        KnifeRegistration butterfly = Registration("local.howtofish.moreknives", "butterfly", 206, 134, 10);
        KnifeRegistration karambit = Registration("local.howtofish.karambit", "karambit", 247, 194, 20);
        Expect(registry.Register(butterfly).Status == KnifeRegistrationStatus.Registered, "Butterfly registration accepts its frozen transport pair");
        Expect(registry.Register(karambit).Status == KnifeRegistrationStatus.Registered, "Karambit registration accepts proxy 247 and skin 194");
        Expect(KnifeFrameworkApi.VanillaKnifeItemId == 63 && KarambitContent.Price == 45, "gameplay item remains 63 and native purchase price remains $45");
        Expect(KarambitContent.InventoryMeshScale == 0.058f, "existing Karambit inventory presentation remains unchanged");

        KnifeRegistrationSnapshot registration;
        Expect(registry.TryGetByPurchaseProxyId(206, out registration) && registration.ContentId.CanonicalString == "local.howtofish.moreknives/butterfly", "proxy 206 resolves only Butterfly");
        Expect(registry.TryGetByPurchaseProxyId(247, out registration) && registration.ContentId.CanonicalString == "local.howtofish.karambit/karambit", "proxy 247 resolves only Karambit");
        Expect(registry.TryGetBySkinCode(134, out registration) && registration.ContentId.CanonicalString == "local.howtofish.moreknives/butterfly", "skin 134 resolves only Butterfly");
        Expect(registry.TryGetBySkinCode(194, out registration) && registration.ContentId.CanonicalString == "local.howtofish.karambit/karambit", "skin 194 resolves only Karambit");
        Expect(!registry.TryGetBySkinCode(200, out registration), "unknown skin retains native fallback path");
        Expect(registry.Register(Registration("local.test", "proxy-collision", 247, 195, 30)).Status == KnifeRegistrationStatus.PurchaseProxyIdConflict, "proxy collisions reject atomically");
        Expect(registry.Register(Registration("local.test", "skin-collision", 248, 194, 30)).Status == KnifeRegistrationStatus.SkinCodeConflict, "skin collisions reject atomically");

        KnifeContentId karambitId = new KnifeContentId("local.howtofish.karambit", "karambit");
        Expect(registry.Unregister(karambitId).Succeeded, "Karambit unregister succeeds");
        Expect(registry.TryGetBySkinCode(134, out registration) && registration.ContentId.CanonicalString == "local.howtofish.moreknives/butterfly", "Karambit unregister cannot remove Butterfly");
        Expect(!registry.TryGetBySkinCode(194, out registration), "Karambit unregister restores missing-content fallback");
        TestApprovedGripPose();
        KnifeTransportSafety.CatalogProbeForTests = null;

        Console.WriteLine(_failed == 0 ? "Passed: Karambit migration registry coexistence." : "Failed: " + _failed);
        Environment.ExitCode = _failed == 0 ? 0 : 1;
    }

    private static void TestApprovedGripPose()
    {
        Expect(Near(KarambitContent.GripPosition.x, 0.4500001f) && Near(KarambitContent.GripPosition.y, -1.70841372f) && Near(KarambitContent.GripPosition.z, 2.50262976f), "user-approved live Karambit GripPose position is registered");
        Quaternion grip = KarambitContent.GripRotation;
        FloatQuaternion actual = new FloatQuaternion(grip.x, grip.y, grip.z, grip.w);
        Expect(Near(actual.X, 0.020556379f) && Near(actual.Y, 0.539887548f) && Near(actual.Z, -0.835549559f) && Near(actual.W, 0.099778776f) && Near(KarambitContent.GripScale, 1f), "user-approved live Karambit GripPose quaternion and scale are registered");
        Expect(Near(actual.LengthSquared, 1f), "registered grip quaternion is normalized");
    }

    // Unity Transform Euler angles use the Z-X-Y application order; matrix/quaternion
    // composition for that order is qY * qX * qZ.
    private static FloatQuaternion UnityEulerZxy(Vector3 euler)
    {
        const double DegreesToRadians = Math.PI / 180.0;
        FloatQuaternion qx = AxisAngle(1f, 0f, 0f, euler.x * DegreesToRadians);
        FloatQuaternion qy = AxisAngle(0f, 1f, 0f, euler.y * DegreesToRadians);
        FloatQuaternion qz = AxisAngle(0f, 0f, 1f, euler.z * DegreesToRadians);
        return Multiply(Multiply(qy, qx), qz);
    }

    private static FloatQuaternion AxisAngle(float x, float y, float z, double radians)
    {
        double half = radians * 0.5;
        float sine = (float)Math.Sin(half);
        return new FloatQuaternion(x * sine, y * sine, z * sine, (float)Math.Cos(half));
    }

    private static FloatQuaternion Multiply(FloatQuaternion left, FloatQuaternion right)
    {
        return new FloatQuaternion(
            left.W * right.X + left.X * right.W + left.Y * right.Z - left.Z * right.Y,
            left.W * right.Y - left.X * right.Z + left.Y * right.W + left.Z * right.X,
            left.W * right.Z + left.X * right.Y - left.Y * right.X + left.Z * right.W,
            left.W * right.W - left.X * right.X - left.Y * right.Y - left.Z * right.Z);
    }

    private static bool Near(float actual, float expected) { return Math.Abs(actual - expected) <= 0.000001f; }

    private struct FloatQuaternion
    {
        internal FloatQuaternion(float x, float y, float z, float w) { X = x; Y = y; Z = z; W = w; }
        internal float X; internal float Y; internal float Z; internal float W;
        internal float LengthSquared { get { return X * X + Y * Y + Z * Z + W * W; } }
    }

    private static KnifeRegistration Registration(string owner, string key, byte proxy, byte skin, int sortOrder)
    {
        return new KnifeRegistration
        {
            ContentId = new KnifeContentId(owner, key),
            DisplayName = key,
            PurchaseProxyId = proxy,
            SkinCode = skin,
            Price = 45,
            SortOrder = sortOrder,
            GripPose = new KnifeGripPose(Vector3.zero, Quaternion.identity, 1f),
            InventoryPresentation = new KnifeInventoryPresentation { Mesh = new Mesh(), Material = new Material(), MeshScale = 0.058f },
            VisualProvider = new TestProvider()
        };
    }

    private static void Expect(bool condition, string name)
    {
        if (condition) Console.WriteLine("PASS " + name);
        else { _failed++; Console.WriteLine("FAIL " + name); }
    }

    private sealed class TestProvider : IKnifeVisualProvider
    {
        public IKnifeVisualInstance Create(KnifeVisualContext context) { return null; }
    }
}
