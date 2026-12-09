using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;

public static class MyTool
{
    private static EventSystem pointerEventSystem;
    private static PointerEventData pointerEventData;
    private static readonly List<RaycastResult> PointerRaycastResults =
        new List<RaycastResult>(16);

	public static Vector2 Bezier(float t, Vector2 start, Vector2 mid, Vector2 end)
	{
		Vector2 a = Vector2.Lerp(start, mid, t);
		Vector2 b = Vector2.Lerp(mid, end, t);
		return Vector2.Lerp(a, b, t);
	}

	public static Vector2 GetMiddlePosition(Vector2 start, Vector2 end)
	{
		Vector2 result = Vector2.Lerp(start, end, 0.5f);
		result.y += Mathf.Abs(start.x - end.x);
		if (result.y < start.y + 6.5f)
		{
			result.y = start.y + 6.5f;
		}
		return result;
	}

	public static Vector2 ReverseX(Vector2 vector)
	{
		return new Vector2(0f - vector.x, vector.y);
	}

	public static Vector3 ReverseX(Vector3 vector)
	{
		return new Vector3(0f - vector.x, vector.y);
	}

	public static void RandomOne(List<UnityAction> actions)
	{
		if (actions == null || actions.Count == 0)
			return;

		int index = UnityEngine.Random.Range(0, actions.Count);
		actions[index]?.Invoke();
	}

	public static void Shuffle<T>(this IList<T> list)
	{
		if (list == null || list.Count < 2)
			return;

		for (int i = 0; i < list.Count; i++)
		{
			int index = UnityEngine.Random.Range(i, list.Count);
			T value = list[i];
			list[i] = list[index];
			list[index] = value;
		}
	}

	public static void MoveFirstToLast<T>(List<T> list)
	{
		if (list != null && list.Count > 1)
		{
			T item = list[0];
			list.RemoveAt(0);
			list.Add(item);
		}
	}

	public static T[][] ToArray2D<T>(List<List<T>> nestedList)
	{
		if (nestedList == null)
			return null;

		return nestedList
			.Select(inner => inner != null ? inner.ToArray() : null)
			.ToArray();
	}

	public static List<List<T>> ToNestedList<T>(T[][] array2D)
	{
		if (array2D == null)
			return null;

		return array2D
			.Select(inner => inner != null ? inner.ToList() : null)
			.ToList();
	}

	public static bool TryParseJson<T>(string json, out T result) where T : class
	{
		result = null;
		if (string.IsNullOrEmpty(json))
		{
			Debug.LogWarning("JSON字符串为空");
			return false;
		}
		try
		{
			result = JsonUtility.FromJson<T>(json);
			if (result == null)
			{
				Debug.LogWarning("JsonUtility.FromJson返回null");
				return false;
			}
			return true;
		}
		catch (Exception ex)
		{
			Debug.LogError("JSON解析异常: " + ex.Message);
			return false;
		}
	}

	public static List<List<T>> SplitByNumberOfLists<T>(List<T> source, int numberOfLists)
	{
		if (source == null || numberOfLists <= 0)
		{
			return null;
		}
		List<List<T>> list = new List<List<T>>(numberOfLists);
		for (int i = 0; i < numberOfLists; i++)
		{
			list.Add(new List<T>());
		}
		int num = source.Count / numberOfLists;
		int num2 = source.Count % numberOfLists;
		int num3 = 0;
		for (int j = 0; j < numberOfLists; j++)
		{
			int num4 = num + ((j < num2) ? 1 : 0);
			if (num4 > 0)
			{
				list[j].AddRange(source.GetRange(num3, num4));
				num3 += num4;
			}
		}
		return list;
	}

	public static float Remap(float x, float in1, float in2, float out1, float out2)
	{
		if (Mathf.Approximately(in1, in2))
			return out1;

		return (out2 - out1) / (in2 - in1) * (x - in1) + out1;
	}

	public static Sprite MergeTex(Texture2D[] texs)
	{
		if (texs == null || texs.Length == 0)
			return null;

		Texture2D baseTexture = null;
		for (int i = 0; i < texs.Length; i++)
		{
			if (texs[i] != null && texs[i].isReadable)
			{
				baseTexture = texs[i];
				break;
			}
		}

		if (baseTexture == null ||
			baseTexture.width <= 0 ||
			baseTexture.height <= 0)
		{
			return null;
		}

		int width = baseTexture.width;
		int height = baseTexture.height;
		Texture2D mergedTexture = new Texture2D(
			width,
			height,
			TextureFormat.ARGB32,
			mipChain: true
		);
		Color[] pixels = new Color[width * height];

		for (int textureIndex = 0; textureIndex < texs.Length; textureIndex++)
		{
			Texture2D source = texs[textureIndex];
			if (source == null || !source.isReadable || source.width <= 0 || source.height <= 0)
				continue;

			for (int y = 0; y < height; y++)
			{
				int sourceY = Mathf.Clamp(
					Mathf.FloorToInt((float)y * source.height / height),
					0,
					source.height - 1
				);

				for (int x = 0; x < width; x++)
				{
					int sourceX = Mathf.Clamp(
						Mathf.FloorToInt((float)x * source.width / width),
						0,
						source.width - 1
					);
					Color pixel = source.GetPixel(sourceX, sourceY);

					// Transparent pixels in an upper layer must not erase
					// visible pixels already composed from lower layers.
					if (pixel.a > 0f)
						pixels[y * width + x] = pixel;
				}
			}
		}

		mergedTexture.SetPixels(pixels);
		mergedTexture.Apply();
		return Sprite.Create(
			mergedTexture,
			new Rect(0f, 0f, width, height),
			Vector2.zero
		);
	}

	public static bool IsPointerOverGameObject()
	{
		EventSystem eventSystem = EventSystem.current;
		if (eventSystem == null)
		{
			pointerEventSystem = null;
			pointerEventData = null;
			PointerRaycastResults.Clear();
			return false;
		}

		if (pointerEventSystem != eventSystem || pointerEventData == null)
		{
			pointerEventSystem = eventSystem;
			pointerEventData = new PointerEventData(eventSystem);
		}

		Vector2 position = InputCompat.mousePosition;
		pointerEventData.Reset();
		pointerEventData.pressPosition = position;
		pointerEventData.position = position;

		PointerRaycastResults.Clear();
		eventSystem.RaycastAll(pointerEventData, PointerRaycastResults);
		bool pointerOverUI = PointerRaycastResults.Count > 0;
		PointerRaycastResults.Clear();
		return pointerOverUI;
	}
}
