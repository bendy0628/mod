using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace HowToFish.MoreKnives;

internal static class EmbeddedKnifeMesh
{
	private const string ButterflyResourceName = "HowToFish.MoreKnives.ButterflyV4";

	private const string ButterflyIconResourceName = "HowToFish.MoreKnives.ButterflyV4Icon";

	private const int CurrentFormatVersion = 2;

	private const int LegacyFormatVersion = 1;

	public static bool TryLoadButterfly(List<KnifePart> parts, out KnifeMeshRigMetadata metadata, out string error)
	{
		//IL_0128: Unknown result type (might be due to invalid IL or missing references)
		//IL_012d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01be: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01de: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0236: Unknown result type (might be due to invalid IL or missing references)
		//IL_023d: Expected O, but got Unknown
		//IL_02b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c9: Unknown result type (might be due to invalid IL or missing references)
		error = null;
		metadata = null;
		if (parts == null)
		{
			error = "Destination part list is null.";
			return false;
		}
		try
		{
			using Stream stream = typeof(EmbeddedKnifeMesh).Assembly.GetManifestResourceStream("HowToFish.MoreKnives.ButterflyV4");
			if (stream == null)
			{
				error = "Embedded ButterflyV4 mesh resource is missing.";
				return false;
			}
			using BinaryReader binaryReader = new BinaryReader(stream);
			byte[] array = binaryReader.ReadBytes(4);
			if (array.Length != 4 || array[0] != 77 || array[1] != 75 || array[2] != 66 || array[3] != 70)
			{
				error = "ButterflyV4 mesh header is invalid.";
				return false;
			}
			int num = binaryReader.ReadInt32();
			int num2 = binaryReader.ReadInt32();
			if ((num != 2 && num != 1) || num2 <= 0 || num2 > 128)
			{
				error = "Unsupported ButterflyV4 mesh version or part count (" + num + ", " + num2 + ").";
				return false;
			}
			metadata = ReadRigMetadata(binaryReader, num);
			List<KnifePart> list = new List<KnifePart>(num2);
			bool flag = false;
			bool flag2 = false;
			bool flag3 = false;
			int num3 = 0;
			int num4 = 0;
			for (int i = 0; i < num2; i++)
			{
				string text = ReadString(binaryReader);
				string text2 = ReadString(binaryReader);
				int num5 = binaryReader.ReadInt32();
				Vector3 groupPivot = ReadVector3(binaryReader);
				int num6 = binaryReader.ReadInt32();
				int num7 = binaryReader.ReadInt32();
				if (num6 <= 0 || num6 > 500000 || num7 <= 0 || num7 > 2000000 || num7 % 3 != 0)
				{
					throw new InvalidDataException("Unsafe mesh counts in part " + text + ".");
				}
				if (num5 < 0 || num5 > 4)
				{
					throw new InvalidDataException("Unknown material ID in part " + text + ".");
				}
				Vector3[] array2 = (Vector3[])(object)new Vector3[num6];
				Vector3[] array3 = (Vector3[])(object)new Vector3[num6];
				int[] array4 = new int[num7];
				for (int j = 0; j < num6; j++)
				{
					array2[j] = ReadVector3(binaryReader);
				}
				for (int k = 0; k < num6; k++)
				{
					array3[k] = ReadVector3(binaryReader);
				}
				for (int l = 0; l < num7; l++)
				{
					int num8 = binaryReader.ReadInt32();
					if (num8 < 0 || num8 >= num6)
					{
						throw new InvalidDataException("Out-of-range triangle index in part " + text + ".");
					}
					array4[l] = num8;
				}
				Mesh val = new Mesh();
				((Object)val).name = "Butterfly V4 " + text;
				((Object)val).hideFlags = (HideFlags)52;
				if (num6 > 65535)
				{
					val.indexFormat = (IndexFormat)1;
				}
				val.vertices = array2;
				val.normals = array3;
				val.triangles = array4;
				val.RecalculateBounds();
				val.UploadMeshData(false);
				list.Add(new KnifePart
				{
					Name = text,
					Mesh = val,
					Material = (PartMaterial)num5,
					Position = Vector3.zero,
					AnimationGroup = text2,
					GroupPivot = groupPivot
				});
				flag |= text2 == "ButterflyBlade";
				flag2 |= text2 == "ButterflyHandleSafe";
				flag3 |= text2 == "ButterflyHandleBite";
				num3 += num6;
				num4 += num7 / 3;
			}
			if (!flag || !flag2 || !flag3 || stream.Position != stream.Length)
			{
				throw new InvalidDataException("ButterflyV4 hierarchy is incomplete or the payload has trailing data.");
			}
			parts.AddRange(list);
			MoreKnivesPlugin.Log.LogInfo((object)("Loaded Blender Butterfly V4: " + list.Count + " parts, " + num3 + " vertices, " + num4 + " triangles, MKBF v" + num + " physical pivots verified."));
			return true;
		}
		catch (Exception ex)
		{
			error = ex.GetType().Name + ": " + ex.Message;
			metadata = null;
			return false;
		}
	}

	private static KnifeMeshRigMetadata ReadRigMetadata(BinaryReader reader, int version)
	{
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		if (version == 1)
		{
			return new KnifeMeshRigMetadata
			{
				FormatVersion = 1
			};
		}
		KnifeMeshRigMetadata knifeMeshRigMetadata = new KnifeMeshRigMetadata();
		knifeMeshRigMetadata.FormatVersion = version;
		knifeMeshRigMetadata.GripSocketPosition = ReadVector3(reader);
		knifeMeshRigMetadata.GripSocketEuler = ReadVector3(reader);
		knifeMeshRigMetadata.CanonicalBasisEuler = ReadVector3(reader);
		knifeMeshRigMetadata.IntendedScale = reader.ReadSingle();
		knifeMeshRigMetadata.MechanicalPivots = new ButterflyPivotDefinition(ReadVector3(reader), ReadVector3(reader), ReadVector3(reader));
		if (knifeMeshRigMetadata.IntendedScale <= 0f || knifeMeshRigMetadata.IntendedScale > 1000f)
		{
			throw new InvalidDataException("Unsafe MKBF intended scale.");
		}
		return knifeMeshRigMetadata;
	}

	public static Texture2D LoadButterflyIcon()
	{
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Expected O, but got Unknown
		try
		{
			using Stream stream = typeof(EmbeddedKnifeMesh).Assembly.GetManifestResourceStream("HowToFish.MoreKnives.ButterflyV4Icon");
			if (stream == null)
			{
				return null;
			}
			byte[] array = new byte[stream.Length];
			int num;
			for (int i = 0; i < array.Length; i += num)
			{
				num = stream.Read(array, i, array.Length - i);
				if (num <= 0)
				{
					return null;
				}
			}
			Texture2D val = new Texture2D(2, 2, (TextureFormat)4, false);
			((Object)val).name = "More Knives Butterfly V4 Icon";
			((Object)val).hideFlags = (HideFlags)52;
			((Texture)val).filterMode = (FilterMode)1;
			if (!ImageConversion.LoadImage(val, array, true))
			{
				Object.Destroy((Object)(object)val);
				return null;
			}
			return val;
		}
		catch (Exception ex)
		{
			MoreKnivesPlugin.Log.LogWarning((object)("Could not load Butterfly V4 icon: " + ex.Message));
			return null;
		}
	}

	private static string ReadString(BinaryReader reader)
	{
		int num = reader.ReadInt32();
		if (num < 0 || num > 1024)
		{
			throw new InvalidDataException("Unsafe string length in embedded mesh.");
		}
		byte[] array = reader.ReadBytes(num);
		if (array.Length != num)
		{
			throw new EndOfStreamException();
		}
		return Encoding.UTF8.GetString(array);
	}

	private static Vector3 ReadVector3(BinaryReader reader)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		return new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
	}
}
