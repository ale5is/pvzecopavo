using System;
using System.Collections.Generic;
using FTRuntime.Internal;
using UnityEngine;

namespace FTRuntime
{
	[PreferBinarySerialization]
	public class SwfClipAsset : ScriptableObject
	{
		[Serializable]
		public class SubMeshData
		{
			public int StartVertex;

			public int IndexCount;
		}

		[Serializable]
		public class MeshData
		{
			public SubMeshData[] SubMeshes = new SubMeshData[0];

			public Vector2[] Vertices = new Vector2[0];

			public uint[] UVs = new uint[0];

			public uint[] AddColors = new uint[0];

			public uint[] MulColors = new uint[0];
		}

		[Serializable]
		public class Frame
		{
			public string[] Labels = new string[0];

			public MeshData MeshData = new MeshData();

			public Material[] Materials = new Material[0];

			private Mesh _cachedMesh;

			public Mesh CachedMesh
			{
				get
				{
					if (!_cachedMesh)
					{
						_cachedMesh = new Mesh();
						_cachedMesh.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
						SwfUtils.FillGeneratedMesh(_cachedMesh, MeshData);
					}
					return _cachedMesh;
				}
			}

				public void ReleaseCachedMesh()
				{
					if (!_cachedMesh)
					{
						_cachedMesh = null;
						return;
					}

					if (Application.isPlaying)
						UnityEngine.Object.Destroy(_cachedMesh);
					else
						UnityEngine.Object.DestroyImmediate(_cachedMesh);

					_cachedMesh = null;
				}

			public Frame()
			{
				Labels = new string[0];
				MeshData = new MeshData();
				Materials = new Material[0];
			}

			public Frame(string[] labels, MeshData mesh_data, Material[] materials)
			{
				Labels = labels;
				MeshData = mesh_data;
				Materials = materials;
			}
		}

		[Serializable]
		public class Sequence
		{
			public string Name = string.Empty;

			public List<Frame> Frames = new List<Frame>();
		}

		[SwfReadOnly]
		public string Name;

		public Sprite Sprite;

		[SwfReadOnly]
		public float FrameRate;

		[HideInInspector]
		public string AssetGUID;

		[HideInInspector]
		public List<Sequence> Sequences;

		private void Reset()
		{
			Name = string.Empty;
			Sprite = null;
			FrameRate = 1f;
			AssetGUID = string.Empty;
			Sequences = new List<Sequence>();
		}

			private void OnDestroy()
			{
				if (Sequences == null)
					return;

				foreach (Sequence sequence in Sequences)
				{
					if (sequence?.Frames == null)
						continue;

					foreach (Frame frame in sequence.Frames)
						frame?.ReleaseCachedMesh();
				}
			}
	}
}
