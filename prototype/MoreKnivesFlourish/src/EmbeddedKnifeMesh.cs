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

	public const string KarambitResourceName = "HowToFish.MoreKnives.KarambitV1";

	private const string ButterflyIconResourceName = "HowToFish.MoreKnives.ButterflyV4Icon";

	private const int CurrentFormatVersion = 2;

	private const int LegacyFormatVersion = 1;

	public static bool TryLoadButterfly(List<KnifePart> parts, out KnifeMeshRigMetadata metadata, out string error)
	{
		// The butterfly is the one mesh with a mechanism, so it is the one that has to
		// arrive with all three animation groups present - a missing group would mean a
		// pivot with nothing on it.
		return TryLoad("HowToFish.MoreKnives.ButterflyV4", new string[3] { "ButterflyBlade", "ButterflyHandleSafe", "ButterflyHandleBite" }, parts, out metadata, out error);
	}

	// A knife with no moving parts, e.g. the karambit: same container, no groups to
	// require, every part welded to the model root.
	public static bool TryLoadRigid(string resourceName, List<KnifePart> parts, out KnifeMeshRigMetadata metadata, out string error)
	{
		return TryLoad(resourceName, null, parts, out metadata, out error);
	}

	private static bool TryLoad(string resourceName, string[] requiredGroups, List<KnifePart> parts, out KnifeMeshRigMetadata metadata, out string error)
	{
		error = null;
		metadata = null;
		if (parts == null)
		{
			error = "Destination part list is null.";
			return false;
		}
		try
		{
			using Stream stream = typeof(EmbeddedKnifeMesh).Assembly.GetManifestResourceStream(resourceName);
			if (stream == null)
			{
				error = "Embedded mesh resource is missing: " + resourceName;
				return false;
			}
			using BinaryReader binaryReader = new BinaryReader(stream);
			byte[] array = binaryReader.ReadBytes(4);
			if (array.Length != 4 || array[0] != 77 || array[1] != 75 || array[2] != 66 || array[3] != 70)
			{
				error = resourceName + ": mesh header is invalid.";
				return false;
			}
			int num = binaryReader.ReadInt32();
			int num2 = binaryReader.ReadInt32();
			if ((num != 2 && num != 1) || num2 <= 0 || num2 > 128)
			{
				error = resourceName + ": unsupported mesh version or part count (" + num + ", " + num2 + ").";
				return false;
			}
			metadata = ReadRigMetadata(binaryReader, num);
			List<KnifePart> list = new List<KnifePart>(num2);
			bool[] seen = ((requiredGroups == null) ? null : new bool[requiredGroups.Length]);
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
				Vector3[] array2 = new Vector3[num6];
				Vector3[] array3 = new Vector3[num6];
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
				Mesh mesh = new Mesh();
				mesh.name = resourceName + " " + text;
				mesh.hideFlags = HideFlags.DontSave;
				if (num6 > 65535)
				{
					mesh.indexFormat = IndexFormat.UInt32;
				}
				mesh.vertices = array2;
				mesh.normals = array3;
				mesh.triangles = array4;
				mesh.RecalculateBounds();
				mesh.UploadMeshData(markNoLongerReadable: false);
				list.Add(new KnifePart
				{
					Name = text,
					Mesh = mesh,
					Material = (PartMaterial)num5,
					Position = Vector3.zero,
					AnimationGroup = text2,
					GroupPivot = groupPivot
				});
				if (seen != null)
				{
					for (int g = 0; g < requiredGroups.Length; g++)
					{
						seen[g] |= text2 == requiredGroups[g];
					}
				}
				num3 += num6;
				num4 += num7 / 3;
			}
			if (seen != null)
			{
				for (int g = 0; g < seen.Length; g++)
				{
					if (!seen[g])
					{
						throw new InvalidDataException(resourceName + ": required animation group missing (" + requiredGroups[g] + ").");
					}
				}
			}
			// Trailing bytes mean the writer and this reader disagree about the layout,
			// which is worth failing on rather than rendering half a knife.
			if (stream.Position != stream.Length)
			{
				throw new InvalidDataException(resourceName + ": payload has trailing data.");
			}
			parts.AddRange(list);
			MoreKnivesPlugin.Log.LogInfo("Loaded " + resourceName + ": " + list.Count + " parts, " + num3 + " vertices, " + num4 + " triangles, MKBF v" + num + ".");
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
			Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
			texture2D.name = "More Knives Butterfly V4 Icon";
			texture2D.hideFlags = HideFlags.DontSave;
			texture2D.filterMode = FilterMode.Bilinear;
			if (!texture2D.LoadImage(array, markNonReadable: true))
			{
				UnityEngine.Object.Destroy(texture2D);
				return null;
			}
			return texture2D;
		}
		catch (Exception ex)
		{
			MoreKnivesPlugin.Log.LogWarning("Could not load Butterfly V4 icon: " + ex.Message);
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
		return new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
	}
}
