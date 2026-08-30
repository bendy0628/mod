using System;
using System.Collections.Generic;
using UnityEngine;

namespace HowToFish.MoreKnives;

internal static class MeshBuilder
{
	public static Mesh Box2D(float xMin, float yMin, float xMax, float yMax, float thickness, string name)
	{
		return ExtrudePolygon(new Vector2[4]
		{
			new Vector2(xMin, yMin),
			new Vector2(xMax, yMin),
			new Vector2(xMax, yMax),
			new Vector2(xMin, yMax)
		}, thickness, name);
	}

	public static Mesh Ribbon(Vector2[] centerLine, float halfWidth, float thickness, string name)
	{
		List<Vector2> list = new List<Vector2>();
		Vector2[] array = new Vector2[centerLine.Length];
		Vector2[] array2 = new Vector2[centerLine.Length];
		for (int i = 0; i < centerLine.Length; i++)
		{
			Vector2 vector = ((i != 0) ? ((i != centerLine.Length - 1) ? (centerLine[i + 1] - centerLine[i - 1]) : (centerLine[i] - centerLine[i - 1])) : (centerLine[1] - centerLine[0]));
			vector.Normalize();
			Vector2 vector2 = new Vector2(0f - vector.y, vector.x);
			float num = Mathf.Lerp(1f, 0.12f, (float)i / (float)(centerLine.Length - 1));
			array[i] = centerLine[i] + vector2 * halfWidth * num;
			array2[i] = centerLine[i] - vector2 * halfWidth * num;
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
		List<Vector3> list = new List<Vector3>();
		List<int> list2 = new List<int>();
		for (int i = 0; i < segments; i++)
		{
			float f = (float)i / (float)segments * MathF.PI * 2f;
			float num = Mathf.Cos(f);
			float num2 = Mathf.Sin(f);
			for (int j = 0; j < sides; j++)
			{
				float f2 = (float)j / (float)sides * MathF.PI * 2f;
				float num3 = radius + tube * Mathf.Cos(f2);
				list.Add(new Vector3(num * num3, num2 * num3, tube * Mathf.Sin(f2)));
			}
		}
		for (int k = 0; k < segments; k++)
		{
			int num4 = (k + 1) % segments;
			for (int l = 0; l < sides; l++)
			{
				int num5 = (l + 1) % sides;
				int item = k * sides + l;
				int item2 = num4 * sides + l;
				int item3 = num4 * sides + num5;
				int item4 = k * sides + num5;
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
		sides = Mathf.Max(8, sides);
		List<Vector3> list = new List<Vector3>(sides * 2 + 2);
		List<int> list2 = new List<int>(sides * 12);
		float num = depth * 0.5f;
		list.Add(new Vector3(0f, 0f, 0f - num));
		list.Add(new Vector3(0f, 0f, num));
		for (int i = 0; i < sides; i++)
		{
			float f = (float)i / (float)sides * MathF.PI * 2f;
			float x = Mathf.Cos(f) * radius;
			float y = Mathf.Sin(f) * radius;
			list.Add(new Vector3(x, y, 0f - num));
			list.Add(new Vector3(x, y, num));
		}
		for (int j = 0; j < sides; j++)
		{
			int num2 = (j + 1) % sides;
			int num3 = 2 + j * 2;
			int num4 = 2 + num2 * 2;
			int item = num3 + 1;
			int item2 = num4 + 1;
			list2.Add(num3);
			list2.Add(num4);
			list2.Add(item2);
			list2.Add(num3);
			list2.Add(item2);
			list2.Add(item);
			list2.Add(0);
			list2.Add(num4);
			list2.Add(num3);
			list2.Add(1);
			list2.Add(item);
			list2.Add(item2);
		}
		return Finish(name, list, list2);
	}

	public static Mesh ExtrudePolygon(Vector2[] input, float thickness, string name)
	{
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
		Vector2 zero = Vector2.zero;
		foreach (Vector2 item in list)
		{
			zero += item;
		}
		zero /= (float)list.Count;
		int num4 = AddRing(vertices, list, zero, 1f, 0f - num);
		int num5 = AddRing(vertices, list, zero, 1f - num3, 0f - num + num2);
		int num6 = AddRing(vertices, list, zero, 1f - num3, num - num2);
		int num7 = AddRing(vertices, list, zero, 1f, num);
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
		int count = vertices.Count;
		foreach (Vector2 item in polygon)
		{
			Vector2 vector = centroid + (item - centroid) * scale;
			vertices.Add(new Vector3(vector.x, vector.y, z));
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
		Mesh mesh = new Mesh();
		mesh.name = "MoreKnives " + name;
		mesh.hideFlags = HideFlags.DontSave;
		mesh.SetVertices(vertices);
		mesh.SetTriangles(triangles, 0);
		List<Vector2> list = new List<Vector2>(vertices.Count);
		foreach (Vector3 vertex in vertices)
		{
			list.Add(new Vector2(vertex.x * 8f, vertex.y * 8f));
		}
		mesh.SetUVs(0, list);
		mesh.RecalculateNormals();
		mesh.RecalculateBounds();
		return mesh;
	}

	private static float SignedArea(List<Vector2> polygon)
	{
		float num = 0f;
		for (int i = 0; i < polygon.Count; i++)
		{
			Vector2 vector = polygon[i];
			Vector2 vector2 = polygon[(i + 1) % polygon.Count];
			num += vector.x * vector2.y - vector2.x * vector.y;
		}
		return num * 0.5f;
	}

	private static List<int> Triangulate(List<Vector2> polygon)
	{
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
		return Cross(b - a, c - b) > 1E-06f;
	}

	private static bool PointInTriangle(Vector2 point, Vector2 a, Vector2 b, Vector2 c)
	{
		float num = Cross(b - a, point - a);
		float num2 = Cross(c - b, point - b);
		float num3 = Cross(a - c, point - c);
		bool flag = num < 0f || num2 < 0f || num3 < 0f;
		bool flag2 = num > 0f || num2 > 0f || num3 > 0f;
		return !(flag && flag2);
	}

	private static float Cross(Vector2 a, Vector2 b)
	{
		return a.x * b.y - a.y * b.x;
	}
}
