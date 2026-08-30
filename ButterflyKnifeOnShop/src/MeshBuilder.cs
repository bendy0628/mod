using System;
using System.Collections.Generic;
using UnityEngine;

namespace HowToFish.MoreKnives;

internal static class MeshBuilder
{
	public static Mesh Box2D(float xMin, float yMin, float xMax, float yMax, float thickness, string name)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		return ExtrudePolygon((Vector2[])(object)new Vector2[4]
		{
			new Vector2(xMin, yMin),
			new Vector2(xMax, yMin),
			new Vector2(xMax, yMax),
			new Vector2(xMin, yMax)
		}, thickness, name);
	}

	public static Mesh Ribbon(Vector2[] centerLine, float halfWidth, float thickness, string name)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		List<Vector2> list = new List<Vector2>();
		Vector2[] array = (Vector2[])(object)new Vector2[centerLine.Length];
		Vector2[] array2 = (Vector2[])(object)new Vector2[centerLine.Length];
		Vector2 val2 = default(Vector2);
		for (int i = 0; i < centerLine.Length; i++)
		{
			Vector2 val = ((i != 0) ? ((i != centerLine.Length - 1) ? (centerLine[i + 1] - centerLine[i - 1]) : (centerLine[i] - centerLine[i - 1])) : (centerLine[1] - centerLine[0]));
			((Vector2)(ref val)).Normalize();
			((Vector2)(ref val2))._002Ector(0f - val.y, val.x);
			float num = Mathf.Lerp(1f, 0.12f, (float)i / (float)(centerLine.Length - 1));
			array[i] = centerLine[i] + val2 * halfWidth * num;
			array2[i] = centerLine[i] - val2 * halfWidth * num;
		}
		list.AddRange(array);
		for (int num2 = array2.Length - 1; num2 >= 0; num2--)
		{
			list.Add(array2[num2]);
		}
		return ExtrudePolygon(list.ToArray(), thickness, name);
	}

	public static Mesh Torus(float radius, float tube, int segments, int sides, string name)
	{
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		List<Vector3> list = new List<Vector3>();
		List<int> list2 = new List<int>();
		for (int i = 0; i < segments; i++)
		{
			float num = (float)i / (float)segments * (float)Math.PI * 2f;
			float num2 = Mathf.Cos(num);
			float num3 = Mathf.Sin(num);
			for (int j = 0; j < sides; j++)
			{
				float num4 = (float)j / (float)sides * (float)Math.PI * 2f;
				float num5 = radius + tube * Mathf.Cos(num4);
				list.Add(new Vector3(num2 * num5, num3 * num5, tube * Mathf.Sin(num4)));
			}
		}
		for (int k = 0; k < segments; k++)
		{
			int num6 = (k + 1) % segments;
			for (int l = 0; l < sides; l++)
			{
				int num7 = (l + 1) % sides;
				int item = k * sides + l;
				int item2 = num6 * sides + l;
				int item3 = num6 * sides + num7;
				int item4 = k * sides + num7;
				list2.Add(item);
				list2.Add(item2);
				list2.Add(item3);
				list2.Add(item);
				list2.Add(item3);
				list2.Add(item4);
			}
		}
		return Finish(name, list, list2);
	}

	public static Mesh Cylinder(float radius, float depth, int sides, string name)
	{
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		sides = Mathf.Max(8, sides);
		List<Vector3> list = new List<Vector3>(sides * 2 + 2);
		List<int> list2 = new List<int>(sides * 12);
		float num = depth * 0.5f;
		list.Add(new Vector3(0f, 0f, 0f - num));
		list.Add(new Vector3(0f, 0f, num));
		for (int i = 0; i < sides; i++)
		{
			float num2 = (float)i / (float)sides * (float)Math.PI * 2f;
			float num3 = Mathf.Cos(num2) * radius;
			float num4 = Mathf.Sin(num2) * radius;
			list.Add(new Vector3(num3, num4, 0f - num));
			list.Add(new Vector3(num3, num4, num));
		}
		for (int j = 0; j < sides; j++)
		{
			int num5 = (j + 1) % sides;
			int num6 = 2 + j * 2;
			int num7 = 2 + num5 * 2;
			int item = num6 + 1;
			int item2 = num7 + 1;
			list2.Add(num6);
			list2.Add(num7);
			list2.Add(item2);
			list2.Add(num6);
			list2.Add(item2);
			list2.Add(item);
			list2.Add(0);
			list2.Add(num7);
			list2.Add(num6);
			list2.Add(1);
			list2.Add(item);
			list2.Add(item2);
		}
		return Finish(name, list, list2);
	}

	public static Mesh ExtrudePolygon(Vector2[] input, float thickness, string name)
	{
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		if (input == null || input.Length < 3)
		{
			throw new ArgumentException("A polygon needs at least three points.", "input");
		}
		List<Vector2> list = new List<Vector2>(input);
		if (SignedArea(list) < 0f)
		{
			list.Reverse();
		}
		List<int> list2 = Triangulate(list);
		List<Vector3> vertices = new List<Vector3>();
		List<int> list3 = new List<int>();
		float num = thickness * 0.5f;
		float num2 = Mathf.Clamp(thickness * 0.24f, 0.0025f, 0.018f);
		float num3 = Mathf.Clamp(Mathf.Max(0.006f, thickness * 0.42f), 0.004f, 0.02f);
		Vector2 val = Vector2.zero;
		foreach (Vector2 item in list)
		{
			val += item;
		}
		val /= (float)list.Count;
		int num4 = AddRing(vertices, list, val, 1f, 0f - num);
		int num5 = AddRing(vertices, list, val, 1f - num3, 0f - num + num2);
		int num6 = AddRing(vertices, list, val, 1f - num3, num - num2);
		int num7 = AddRing(vertices, list, val, 1f, num);
		for (int i = 0; i < list2.Count; i += 3)
		{
			int num8 = list2[i];
			int num9 = list2[i + 1];
			int num10 = list2[i + 2];
			list3.Add(num6 + num8);
			list3.Add(num6 + num10);
			list3.Add(num6 + num9);
			list3.Add(num5 + num8);
			list3.Add(num5 + num9);
			list3.Add(num5 + num10);
		}
		AddRingFaces(list3, num7, num6, list.Count, reverse: true);
		AddRingFaces(list3, num5, num4, list.Count, reverse: true);
		AddRingFaces(list3, num4, num7, list.Count, reverse: false);
		return Finish(name, vertices, list3);
	}

	private static int AddRing(List<Vector3> vertices, List<Vector2> polygon, Vector2 centroid, float scale, float z)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		int count = vertices.Count;
		foreach (Vector2 item in polygon)
		{
			Vector2 val = centroid + (item - centroid) * scale;
			vertices.Add(new Vector3(val.x, val.y, z));
		}
		return count;
	}

	private static void AddRingFaces(List<int> triangles, int first, int second, int count, bool reverse)
	{
		for (int i = 0; i < count; i++)
		{
			int num = (i + 1) % count;
			int item = first + i;
			int item2 = first + num;
			int item3 = second + num;
			int item4 = second + i;
			if (reverse)
			{
				triangles.Add(item);
				triangles.Add(item3);
				triangles.Add(item2);
				triangles.Add(item);
				triangles.Add(item4);
				triangles.Add(item3);
			}
			else
			{
				triangles.Add(item);
				triangles.Add(item2);
				triangles.Add(item3);
				triangles.Add(item);
				triangles.Add(item3);
				triangles.Add(item4);
			}
		}
	}

	private static Mesh Finish(string name, List<Vector3> vertices, List<int> triangles)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Expected O, but got Unknown
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		Mesh val = new Mesh();
		((Object)val).name = "MoreKnives " + name;
		((Object)val).hideFlags = (HideFlags)52;
		val.SetVertices(vertices);
		val.SetTriangles(triangles, 0);
		List<Vector2> list = new List<Vector2>(vertices.Count);
		foreach (Vector3 vertex in vertices)
		{
			list.Add(new Vector2(vertex.x * 8f, vertex.y * 8f));
		}
		val.SetUVs(0, list);
		val.RecalculateNormals();
		val.RecalculateBounds();
		return val;
	}

	private static float SignedArea(List<Vector2> polygon)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		float num = 0f;
		for (int i = 0; i < polygon.Count; i++)
		{
			Vector2 val = polygon[i];
			Vector2 val2 = polygon[(i + 1) % polygon.Count];
			num += val.x * val2.y - val2.x * val.y;
		}
		return num * 0.5f;
	}

	private static List<int> Triangulate(List<Vector2> polygon)
	{
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		List<int> list = new List<int>();
		for (int i = 0; i < polygon.Count; i++)
		{
			list.Add(i);
		}
		List<int> list2 = new List<int>();
		int num = polygon.Count * polygon.Count;
		while (list.Count > 3 && num-- > 0)
		{
			bool flag = false;
			for (int j = 0; j < list.Count; j++)
			{
				int num2 = list[(j + list.Count - 1) % list.Count];
				int num3 = list[j];
				int num4 = list[(j + 1) % list.Count];
				if (!IsConvex(polygon[num2], polygon[num3], polygon[num4]))
				{
					continue;
				}
				bool flag2 = false;
				for (int k = 0; k < list.Count; k++)
				{
					int num5 = list[k];
					if (num5 != num2 && num5 != num3 && num5 != num4 && PointInTriangle(polygon[num5], polygon[num2], polygon[num3], polygon[num4]))
					{
						flag2 = true;
						break;
					}
				}
				if (!flag2)
				{
					list2.Add(num2);
					list2.Add(num3);
					list2.Add(num4);
					list.RemoveAt(j);
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				break;
			}
		}
		if (list.Count == 3)
		{
			list2.Add(list[0]);
			list2.Add(list[1]);
			list2.Add(list[2]);
		}
		else if (list2.Count == 0)
		{
			for (int l = 1; l < polygon.Count - 1; l++)
			{
				list2.Add(0);
				list2.Add(l);
				list2.Add(l + 1);
			}
		}
		return list2;
	}

	private static bool IsConvex(Vector2 a, Vector2 b, Vector2 c)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		return Cross(b - a, c - b) > 1E-06f;
	}

	private static bool PointInTriangle(Vector2 point, Vector2 a, Vector2 b, Vector2 c)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		float num = Cross(b - a, point - a);
		float num2 = Cross(c - b, point - b);
		float num3 = Cross(a - c, point - c);
		bool flag = num < 0f || num2 < 0f || num3 < 0f;
		bool flag2 = num > 0f || num2 > 0f || num3 > 0f;
		return !(flag && flag2);
	}

	private static float Cross(Vector2 a, Vector2 b)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		return a.x * b.y - a.y * b.x;
	}
}
