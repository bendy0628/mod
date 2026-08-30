using System;
using System.Collections.Generic;
namespace UnityEngine
{
    public class Object { public static implicit operator bool(Object value) { return value != null; } }
    public class Renderer : Object { public bool enabled; }
    public class Texture2D : Object { }
    public class Mesh : Object { }
    public class Material : Object { }
    public class GameObject : Object { public Transform transform = new Transform(); }
    public class Transform : Object { public Transform parent; }
    public static class Resources { public static T[] LoadAll<T>(string path) { return new T[0]; } }
    public struct Vector3
    {
        public float x, y, z; public Vector3(float x, float y, float z) { this.x=x; this.y=y; this.z=z; }
        public static Vector3 zero { get { return new Vector3(); } }
        public static bool operator ==(Vector3 a, Vector3 b) { return a.x==b.x && a.y==b.y && a.z==b.z; }
        public static bool operator !=(Vector3 a, Vector3 b) { return !(a==b); }
        public override bool Equals(object o) { return o is Vector3 && this == (Vector3)o; }
        public override int GetHashCode() { return x.GetHashCode() ^ y.GetHashCode() ^ z.GetHashCode(); }
    }
    public struct Quaternion
    {
        public float x,y,z,w; public Quaternion(float x, float y, float z, float w) { this.x=x; this.y=y; this.z=z; this.w=w; } public static Quaternion identity { get { return new Quaternion { w=1f }; } }
        public static bool operator ==(Quaternion a, Quaternion b) { return a.x==b.x && a.y==b.y && a.z==b.z && a.w==b.w; }
        public static bool operator !=(Quaternion a, Quaternion b) { return !(a==b); }
        public override bool Equals(object o) { return o is Quaternion && this == (Quaternion)o; }
        public override int GetHashCode() { return x.GetHashCode() ^ y.GetHashCode() ^ z.GetHashCode() ^ w.GetHashCode(); }
    }
}
public class Item : UnityEngine.Object { public byte ID; public byte CurSkin; public SkinPreset SkinPreset; }
public class SkinPreset { public IReadOnlyList<ItemSkin> Skins { get; set; } }
public class ItemSkin { }
