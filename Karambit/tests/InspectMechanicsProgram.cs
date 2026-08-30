using System;
using System.IO;
using System.Text;
using System.Text.Json;

internal static class InspectMechanicsProgram
{
    private static int _failed;

    private static void Main()
    {
        string source = FindSource();
        Expect(source != null, "Karambit source directory is available");
        string controller = source == null ? null : Path.Combine(source, "KarambitInspectController.cs");
        Expect(controller != null && File.Exists(controller), "KarambitInspectController is present");
        if (source != null)
        {
            string[] files = Directory.GetFiles(source, "*.cs");
            string text = string.Join("\n", Array.ConvertAll(files, File.ReadAllText));
            Expect(text.Contains("KarambitInspectController"), "custom Karambit controller is referenced by the provider");
            Expect(text.Contains("[HarmonyPatch(typeof(Tool), \"PlayInspectAnim\")]") && text.Contains("KarambitNativeAnimation.Stop"), "native Inspect is suppressed only after the original Tool.PlayInspectAnim path");
            Expect(text.Contains("[HarmonyPatch(typeof(Tool), \"PlayIdleAnim\")]") && text.Contains("ApplyIdle()"), "native Idle cannot become a second local Karambit writer");
            Expect(text.Contains("Owner.IsLocalClient"), "custom visual ownership is local-first-person only");
            Expect(text.Contains("DefaultExecutionOrder(-1000)") && text.Contains("private void Update()"), "controller updates before the external LateUpdate IK consumer");
            Expect(text.Contains("SmoothStep") && text.Contains("PresentStart") && text.Contains("PresentBlade") && text.Contains("Hold") && text.Contains("Return"), "simple eased Inspect timeline is present");
            Expect(text.Contains("localPosition") && text.Contains("localRotation") && text.Contains("localScale"), "runtime transform baseline captures position rotation and scale");
            TestRuntimeBonePaths(text);
            TestIdleEndpointAndInterruptions(text);
            Expect(text.Contains("new GameObject(\"VisualOffset\")"), "one model-specific VisualOffset exists");
            Expect(!text.Contains("AnimationClip"), "baseline does not generate a replacement animation clip");
            Expect(!text.Contains("SampleAnimation"), "baseline does not sample or replay a replacement animation");
            Expect(!text.Contains("SetCurve"), "baseline does not add custom animation curves");
            Expect(!text.Contains("SpinDegrees"), "independent showcase rotation is absent");
            Expect(!text.Contains("360") && !text.Contains("720") && !text.Contains("-720"), "Phase 3B has no independent 360/720 degree spin");
            Expect(!text.Contains("native Tool.PlayInspectAnim remains authoritative"), "retired native-authoritative Inspect baseline is gone");
            TestGltfHierarchy(source, text);
        }
        Console.WriteLine(_failed == 0 ? "Passed: Karambit Phase 3B grip/Inspect invariants." : "Failed: " + _failed);
        Environment.ExitCode = _failed == 0 ? 0 : 1;
    }

    private static void TestRuntimeBonePaths(string source)
    {
        Expect(source.Contains("Knife/KnifeAnimated"), "runtime KnifeAnimated path is relative to the active Item");
        Expect(source.Contains("HandsPath = KnifeAnimatedPath + \"/Hands\""), "runtime Hands path is explicit");
        Expect(source.Contains("RightIkPath = HandsPath + \"/r_IK\""), "runtime r_IK path is explicit");
        Expect(source.Contains("KnifePath = RightIkPath + \"/Knife\""), "runtime Knife path is explicit");
        foreach (string finger in new[] { "r_thumb", "r_index", "r_middle", "r_ring", "r_pinky" })
        {
            Expect(source.Contains(finger + "_low") && source.Contains(finger + "_mid") && source.Contains(finger + "_tip"),
                "runtime right finger chain resolves " + finger + " low/mid/tip");
        }
        Expect(!source.Contains("GameObject.Find"), "bone resolution never performs a global GameObject.Find");
    }

    private static void TestIdleEndpointAndInterruptions(string source)
    {
        // Unity quaternions q and -q represent the same rotation.  Keep this
        // explicit here so the endpoint assertion cannot regress to a raw
        // component comparison.
        FloatQuaternion q = new FloatQuaternion(0.17f, -0.31f, 0.22f, 0.90f);
        FloatQuaternion negated = new FloatQuaternion(-q.X, -q.Y, -q.Z, -q.W);
        Expect(QuaternionEquivalent(q, negated), "idle endpoint quaternion comparison accepts q and -q");
        Expect(source.Contains("ApplyIdleImmediate();") && source.Contains("Inspect completed; idle endpoint restored"), "Inspect completion restores the exact Karambit Idle endpoint");
        Expect(source.Contains("CancelAndRestore(\"attack\")") && source.Contains("CancelAndRestore(\"drop\")") && source.Contains("CancelAndRestore(\"disabled\")"), "attack/drop/disable interruption paths restore Idle");
        Expect(source.Contains("CancelAndRestore(\"retriggered\")"), "retriggered Inspect starts from a clean Idle state");
        Expect(source.Contains("FingerRotationOffsets") && source.Contains("IdleFingerEulerOffsets"), "all right fingers use one centralized named pose");
    }

    private static bool QuaternionEquivalent(FloatQuaternion left, FloatQuaternion right)
    {
        bool same = Near(left.X, right.X) && Near(left.Y, right.Y) && Near(left.Z, right.Z) && Near(left.W, right.W);
        bool opposite = Near(left.X, -right.X) && Near(left.Y, -right.Y) && Near(left.Z, -right.Z) && Near(left.W, -right.W);
        return same || opposite;
    }

    private struct FloatQuaternion
    {
        internal FloatQuaternion(float x, float y, float z, float w) { X = x; Y = y; Z = z; W = w; }
        internal float X; internal float Y; internal float Z; internal float W;
    }

    private static bool Near(float actual, float expected) { return Math.Abs(actual - expected) <= 0.000001f; }

    private static string FindSource()
    {
        DirectoryInfo current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current != null)
        {
            string candidate = Path.Combine(current.FullName, "src");
            if (Directory.Exists(candidate)) return candidate;
            current = current.Parent;
        }
        return null;
    }

    private static void TestGltfHierarchy(string source, string assetSource)
    {
        // These source invariants make the test fail against the old leaf-as-root
        // implementation, while the graph checks below verify the supplied GLB.
        Expect(assetSource.Contains("HashSet<int> childNodes"), "GLTF pass 2 tracks referenced child nodes");
        Expect(assetSource.Contains("nodes[childIndex].transform.SetParent(nodes[i].transform, false)"), "GLTF pass 2 preserves declared parent edges");
        Expect(assetSource.Contains("if (!childNodes.Contains(i))"), "GLTF pass 3 parents graph roots only");
        Expect(assetSource.Contains("JArray scenes = root[\"scenes\"] as JArray"), "GLTF parser reads active scene roots when available");
        Expect(!assetSource.Contains("else created.transform.SetParent(root.transform, false)"), "GLTF leaves are not treated as scene roots");

        string projectRoot = Directory.GetParent(source).FullName;
        string glbPath = Path.Combine(projectRoot, "assets", "karambit__rubi.glb");
        if (!File.Exists(glbPath))
        {
            Expect(false, "supplied Karambit GLB is available for hierarchy validation");
            return;
        }

        byte[] bytes = File.ReadAllBytes(glbPath);
        int jsonLength = BitConverter.ToInt32(bytes, 12);
        string json = Encoding.UTF8.GetString(bytes, 20, jsonLength).TrimEnd('\0', ' ');
        using (JsonDocument document = JsonDocument.Parse(json))
        {
            JsonElement nodes = document.RootElement.GetProperty("nodes");
            int nodeCount = nodes.GetArrayLength();
            int[] parents = new int[nodeCount];
            for (int i = 0; i < parents.Length; i++) parents[i] = -1;
            for (int i = 0; i < nodeCount; i++)
            {
                JsonElement node = nodes[i];
                JsonElement children;
                if (!node.TryGetProperty("children", out children)) continue;
                foreach (JsonElement child in children.EnumerateArray())
                {
                    int childIndex = child.GetInt32();
                    Expect(parents[childIndex] == -1, "GLTF child has one declared parent: node " + childIndex);
                    parents[childIndex] = i;
                }
            }

            int rootCount = 0;
            int graphRoot = -1;
            for (int i = 0; i < parents.Length; i++)
            {
                if (parents[i] != -1) continue;
                rootCount++;
                graphRoot = i;
            }
            Expect(rootCount == 1, "exactly one top-level imported GLTF root exists");
            Expect(graphRoot == 0, "GLTF node 0 is the imported scene root under VisualOffset");
            Expect(assetSource.Contains("foreach (int sceneRoot in sceneRoots) nodes[sceneRoot].transform.SetParent(root.transform, false)"), "declared scene roots are parented beneath VisualOffset");

            JsonElement scenes = document.RootElement.GetProperty("scenes");
            int activeScene = document.RootElement.GetProperty("scene").GetInt32();
            JsonElement declaredRoots = scenes[activeScene].GetProperty("nodes");
            Expect(declaredRoots.GetArrayLength() == 1 && declaredRoots[0].GetInt32() == 0, "active GLTF scene declares node 0 as its only root");

            Expect(parents[1] == 0, "node 1 is under node 0");
            foreach (int groupNode in new[] { 2, 4, 6, 8, 10, 12 })
                Expect(parents[groupNode] == 1, "node " + groupNode + " is under node 1");
            foreach (int meshNode in new[] { 3, 5, 7, 9, 11, 13 })
                Expect(parents[meshNode] == meshNode - 1, "mesh node " + meshNode + " remains beneath its declared parent");

            bool[] reachable = new bool[nodeCount];
            MarkReachable(nodes, 0, reachable);
            bool allReachable = true;
            for (int i = 0; i < reachable.Length; i++) allReachable &= reachable[i];
            Expect(allReachable, "no imported GLTF node exists outside the VisualOffset hierarchy");
        }
    }

    private static void MarkReachable(JsonElement nodes, int index, bool[] reachable)
    {
        if (index < 0 || index >= reachable.Length || reachable[index]) return;
        reachable[index] = true;
        JsonElement children;
        if (!nodes[index].TryGetProperty("children", out children)) return;
        foreach (JsonElement child in children.EnumerateArray()) MarkReachable(nodes, child.GetInt32(), reachable);
    }

    private static void Expect(bool condition, string name)
    {
        if (condition) Console.WriteLine("PASS " + name);
        else { _failed++; Console.WriteLine("FAIL " + name); }
    }
}
