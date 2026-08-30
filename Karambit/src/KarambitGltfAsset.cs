using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HowToFish.Karambit
{
    /// <summary>
    /// Small, read-only GLB 2.0 loader for the supplied rigid Karambit. It keeps
    /// source node/mesh/material relationships intact and performs no mesh baking.
    /// </summary>
    internal static class KarambitGltfAsset
    {
        private const string ResourceName = "HowToFish.Karambit.Assets.KarambitRubi";
        private static ParsedAsset _asset;
        private static Mesh _inventoryMesh;
        private static Material _inventoryMaterial;

        public static void WarmUp()
        {
            if (_asset == null) _asset = Parse(ReadResource());
        }

        public static bool Validate(out string diagnostic)
        {
            try
            {
                WarmUp();
                bool finite = _asset != null && _asset.MeshCount == 6 && _asset.MaterialCount == 6 && _asset.TextureCount == 18;
                diagnostic = "nodes=" + _asset.NodeCount + " meshes=" + _asset.MeshCount + " materials=" + _asset.MaterialCount +
                    " textures=" + _asset.TextureCount + " finite=" + finite;
                return finite;
            }
            catch (Exception exception)
            {
                diagnostic = exception.GetType().Name + ": " + exception.Message;
                return false;
            }
        }

        /// <summary>Creates the original model beneath the single model-specific VisualOffset calibration layer.</summary>
        public static GameObject CreateFirstPersonRoot(Transform parent)
        {
            WarmUp();
            GameObject root = new GameObject("VisualOffset");
            root.hideFlags = HideFlags.DontSave;
            root.transform.SetParent(parent, false);
            root.transform.localPosition = -KarambitContent.GripSocket * KarambitContent.CanonicalScale;
            root.transform.localRotation = Quaternion.Euler(KarambitContent.CanonicalBasisEuler);
            root.transform.localScale = Vector3.one * KarambitContent.CanonicalScale;

            // Pass 1: create every node and apply its GLTF-local transform while the
            // objects are still unparented. Mesh components are node-owned and are
            // attached here as well; they do not affect hierarchy construction.
            Dictionary<int, GameObject> nodes = new Dictionary<int, GameObject>();
            for (int i = 0; i < _asset.Nodes.Count; i++)
            {
                JObject node = (JObject)_asset.Nodes[i];
                GameObject created = new GameObject("KarambitNode_" + i + "_" + (string)node["name"]);
                created.hideFlags = HideFlags.DontSave;
                ApplyNodeTransform(created.transform, node);
                JToken meshIndex = node["mesh"];
                if (meshIndex != null) AddMesh(created, (int)meshIndex);
                nodes.Add(i, created);
            }

            // Pass 2: apply only declared GLTF parent -> child edges and remember
            // every node that was referenced as a child.
            HashSet<int> childNodes = new HashSet<int>();
            for (int i = 0; i < _asset.Nodes.Count; i++)
            {
                JObject node = (JObject)_asset.Nodes[i];
                JArray children = node["children"] as JArray;
                if (children != null)
                {
                    foreach (JToken child in children)
                    {
                        int childIndex = (int)child;
                        nodes[childIndex].transform.SetParent(nodes[i].transform, false);
                        childNodes.Add(childIndex);
                    }
                }
            }

            // Pass 3: parent only true scene roots. Prefer the active scene's
            // declared roots; if the source has no scene metadata, graph roots are
            // the nodes that were never referenced by a parent.
            HashSet<int> sceneRoots = new HashSet<int>();
            if (_asset.SceneRoots != null)
            {
                foreach (JToken sceneRoot in _asset.SceneRoots)
                {
                    int rootIndex = (int)sceneRoot;
                    if (!childNodes.Contains(rootIndex)) sceneRoots.Add(rootIndex);
                }
            }
            if (sceneRoots.Count == 0)
            {
                for (int i = 0; i < _asset.Nodes.Count; i++)
                    if (!childNodes.Contains(i)) sceneRoots.Add(i);
            }
            foreach (int sceneRoot in sceneRoots) nodes[sceneRoot].transform.SetParent(root.transform, false);
            return root;
        }

        /// <summary>Builds the unchanged content-owned preview mesh used by the existing Framework inventory path.</summary>
        public static Mesh GetInventoryMesh()
        {
            EnsureInventoryPreview();
            return _inventoryMesh;
        }

        /// <summary>Uses the blade material as the existing representative inventory material.</summary>
        public static Material GetInventoryMaterial()
        {
            EnsureInventoryPreview();
            return _inventoryMaterial;
        }

        private static void EnsureInventoryPreview()
        {
            if (_inventoryMesh && _inventoryMaterial) return;
            WarmUp();
            List<CombineInstance> parts = new List<CombineInstance>();
            List<Mesh> temporaryMeshes = new List<Mesh>();
            Matrix4x4 transform = Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f)) *
                Matrix4x4.TRS(-KarambitContent.GripSocket, Quaternion.Euler(KarambitContent.CanonicalBasisEuler), Vector3.one * KarambitContent.CanonicalScale);
            try
            {
                for (int nodeIndex = 0; nodeIndex < _asset.Nodes.Count; nodeIndex++)
                {
                    JObject node = (JObject)_asset.Nodes[nodeIndex];
                    JToken meshIndex = node["mesh"];
                    if (meshIndex == null) continue;
                    JObject mesh = (JObject)_asset.Meshes[(int)meshIndex];
                    foreach (JObject primitive in (JArray)mesh["primitives"])
                    {
                        Mesh part = BuildMesh(primitive, (string)mesh["name"]);
                        temporaryMeshes.Add(part);
                        parts.Add(new CombineInstance { mesh = part, transform = transform });
                    }
                }
                if (parts.Count == 0) throw new InvalidDataException("Karambit GLB contains no inventory-preview geometry.");
                Mesh combined = new Mesh();
                combined.name = "Karambit | Rubi | Inventory Preview";
                combined.hideFlags = HideFlags.DontSave;
                combined.CombineMeshes(parts.ToArray(), true, true, false);
                _inventoryMesh = combined;
                _inventoryMaterial = BuildMaterial(2);
            }
            finally
            {
                foreach (Mesh part in temporaryMeshes) if (part) UnityEngine.Object.Destroy(part);
            }
        }

        private static void ApplyNodeTransform(Transform transform, JObject node)
        {
            transform.localPosition = Vector(node["translation"] as JArray, Vector3.zero);
            JArray rotation = node["rotation"] as JArray;
            transform.localRotation = rotation == null ? Quaternion.identity : new Quaternion(
                (float)rotation[0], (float)rotation[1], (float)rotation[2], (float)rotation[3]);
            transform.localScale = Vector(node["scale"] as JArray, Vector3.one);
        }

        private static void AddMesh(GameObject target, int meshIndex)
        {
            JObject mesh = (JObject)_asset.Meshes[meshIndex];
            JArray primitives = (JArray)mesh["primitives"];
            foreach (JObject primitive in primitives)
            {
                MeshFilter filter = target.AddComponent<MeshFilter>();
                filter.sharedMesh = BuildMesh(primitive, (string)mesh["name"]);
                MeshRenderer renderer = target.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = BuildMaterial((int)primitive["material"]);
            }
        }

        private static Mesh BuildMesh(JObject primitive, string meshName)
        {
            JObject attributes = (JObject)primitive["attributes"];
            Mesh mesh = new Mesh();
            mesh.name = "Karambit | Rubi | " + meshName;
            mesh.vertices = ReadVector3((int)attributes["POSITION"]);
            JToken normal = attributes["NORMAL"];
            if (normal != null) mesh.normals = ReadVector3((int)normal);
            JToken uv = attributes["TEXCOORD_0"];
            if (uv != null) mesh.uv = ReadVector2((int)uv);
            JToken tangent = attributes["TANGENT"];
            if (tangent != null) mesh.tangents = ReadVector4((int)tangent);
            mesh.triangles = ReadIndices((int)primitive["indices"]);
            if (normal == null) mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Material BuildMaterial(int materialIndex)
        {
            JObject source = (JObject)_asset.Materials[materialIndex];
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Sprites/Default");
            Material material = new Material(shader);
            material.name = "Karambit | Rubi | " + (string)source["name"];
            material.hideFlags = HideFlags.DontSave;
            JObject pbr = source["pbrMetallicRoughness"] as JObject;
            if (pbr != null)
            {
                JObject baseColor = pbr["baseColorTexture"] as JObject;
                if (baseColor != null) material.SetTexture("_BaseMap", Texture((int)baseColor["index"]));
                if (baseColor != null) material.SetTexture("_MainTex", Texture((int)baseColor["index"]));
                JObject metal = pbr["metallicRoughnessTexture"] as JObject;
                if (metal != null) material.SetTexture("_MetallicGlossMap", Texture((int)metal["index"]));
            }
            JObject normal = source["normalTexture"] as JObject;
            if (normal != null)
            {
                material.SetTexture("_BumpMap", Texture((int)normal["index"]));
                material.EnableKeyword("_NORMALMAP");
            }
            if ((bool?)source["doubleSided"] == true) material.SetInt("_Cull", 0);
            return material;
        }

        private static Texture2D Texture(int textureIndex)
        {
            Texture2D existing;
            if (_asset.Textures.TryGetValue(textureIndex, out existing)) return existing;
            JObject texture = (JObject)_asset.TextureDefinitions[textureIndex];
            JObject image = (JObject)_asset.Images[(int)texture["source"]];
            JObject view = (JObject)_asset.BufferViews[(int)image["bufferView"]];
            int offset = _asset.BinaryOffset + (int?)view["byteOffset"] ?? _asset.BinaryOffset;
            int length = (int)view["byteLength"];
            byte[] bytes = new byte[length];
            Buffer.BlockCopy(_asset.Bytes, offset, bytes, 0, length);
            Texture2D loaded = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            loaded.name = "Karambit | Rubi | Texture " + textureIndex;
            loaded.hideFlags = HideFlags.DontSave;
            ImageConversion.LoadImage(loaded, bytes, false);
            loaded.wrapMode = TextureWrapMode.Repeat;
            _asset.Textures.Add(textureIndex, loaded);
            return loaded;
        }

        private static Vector3[] ReadVector3(int accessor) { return ReadVectors(accessor, 3, (v, i) => new Vector3(v[i], v[i + 1], v[i + 2])); }
        private static Vector2[] ReadVector2(int accessor) { return ReadVectors(accessor, 2, (v, i) => new Vector2(v[i], v[i + 1])); }
        private static Vector4[] ReadVector4(int accessor) { return ReadVectors(accessor, 4, (v, i) => new Vector4(v[i], v[i + 1], v[i + 2], v[i + 3])); }

        private delegate T VectorFactory<T>(float[] values, int index);
        private static T[] ReadVectors<T>(int accessorIndex, int dimensions, VectorFactory<T> factory)
        {
            JObject accessor = (JObject)_asset.Accessors[accessorIndex];
            if ((int)accessor["componentType"] != 5126) throw new InvalidDataException("Karambit GLB uses an unsupported vector component type.");
            int count = (int)accessor["count"];
            int stride;
            int start = AccessorOffset(accessor, out stride);
            T[] values = new T[count];
            float[] components = new float[count * dimensions];
            for (int i = 0; i < count; i++)
                for (int c = 0; c < dimensions; c++) components[i * dimensions + c] = BitConverter.ToSingle(_asset.Bytes, start + i * stride + c * 4);
            for (int i = 0; i < count; i++) values[i] = factory(components, i * dimensions);
            return values;
        }

        private static int[] ReadIndices(int accessorIndex)
        {
            JObject accessor = (JObject)_asset.Accessors[accessorIndex];
            int componentType = (int)accessor["componentType"];
            int size = componentType == 5125 ? 4 : componentType == 5123 ? 2 : 1;
            int count = (int)accessor["count"];
            int stride;
            int start = AccessorOffset(accessor, out stride);
            int[] indices = new int[count];
            for (int i = 0; i < count; i++)
            {
                int offset = start + i * stride;
                indices[i] = componentType == 5125 ? (int)BitConverter.ToUInt32(_asset.Bytes, offset) :
                    componentType == 5123 ? BitConverter.ToUInt16(_asset.Bytes, offset) : _asset.Bytes[offset];
            }
            return indices;
        }

        private static int AccessorOffset(JObject accessor, out int stride)
        {
            JObject view = (JObject)_asset.BufferViews[(int)accessor["bufferView"]];
            int componentType = (int)accessor["componentType"];
            int componentSize = componentType == 5126 || componentType == 5125 ? 4 : componentType == 5123 ? 2 : 1;
            int dimensions = ((string)accessor["type"]) == "VEC4" ? 4 : ((string)accessor["type"]) == "VEC3" ? 3 : ((string)accessor["type"]) == "VEC2" ? 2 : 1;
            stride = (int?)view["byteStride"] ?? componentSize * dimensions;
            return _asset.BinaryOffset + ((int?)view["byteOffset"] ?? 0) + ((int?)accessor["byteOffset"] ?? 0);
        }

        private static Vector3 Vector(JArray source, Vector3 fallback)
        {
            return source == null ? fallback : new Vector3((float)source[0], (float)source[1], (float)source[2]);
        }

        private static byte[] ReadResource()
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName))
            {
                if (stream == null) throw new InvalidDataException("Embedded Karambit GLB resource is missing.");
                byte[] result = new byte[stream.Length];
                int offset = 0;
                while (offset < result.Length)
                {
                    int read = stream.Read(result, offset, result.Length - offset);
                    if (read == 0) throw new EndOfStreamException();
                    offset += read;
                }
                return result;
            }
        }

        private static ParsedAsset Parse(byte[] bytes)
        {
            if (Encoding.ASCII.GetString(bytes, 0, 4) != "glTF" || BitConverter.ToUInt32(bytes, 4) != 2)
                throw new InvalidDataException("Expected a GLB 2.0 Karambit asset.");
            int jsonLength = (int)BitConverter.ToUInt32(bytes, 12);
            JObject root = JObject.Parse(Encoding.UTF8.GetString(bytes, 20, jsonLength).TrimEnd('\0', ' '));
            JArray scenes = root["scenes"] as JArray;
            int activeScene = root["scene"] == null ? -1 : (int)root["scene"];
            JArray sceneRoots = null;
            if (scenes != null && activeScene >= 0 && activeScene < scenes.Count)
                sceneRoots = ((JObject)scenes[activeScene])["nodes"] as JArray;
            return new ParsedAsset
            {
                Bytes = bytes,
                BinaryOffset = 20 + jsonLength + 8,
                Nodes = (JArray)root["nodes"], Meshes = (JArray)root["meshes"], Materials = (JArray)root["materials"],
                TextureDefinitions = (JArray)root["textures"], Images = (JArray)root["images"], Accessors = (JArray)root["accessors"], BufferViews = (JArray)root["bufferViews"], SceneRoots = sceneRoots
            };
        }

        private sealed class ParsedAsset
        {
            public byte[] Bytes; public int BinaryOffset;
            public JArray Nodes; public JArray Meshes; public JArray Materials; public JArray TextureDefinitions; public JArray Images; public JArray Accessors; public JArray BufferViews; public JArray SceneRoots;
            public readonly Dictionary<int, Texture2D> Textures = new Dictionary<int, Texture2D>();
            public int NodeCount { get { return Nodes.Count; } } public int MeshCount { get { return Meshes.Count; } }
            public int MaterialCount { get { return Materials.Count; } } public int TextureCount { get { return TextureDefinitions.Count; } }
        }

    }
}
