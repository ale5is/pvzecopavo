using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class CameraControl : MonoBehaviour
{
	public static CameraControl Instance;

	private MapBase currMap;
	public MapBase CurrMap
	{
		get => currMap;
		private set
		{
			currMap = value;
			MapFocusRegistry.SetFocusedMap(value);
		}
	}

	private Coroutine ShakeCoroutine;

	private float velocityX;

	private float velocityY;

	private Coroutine MoveCoroutine;

	public bool InAcvment;

	private float scrollSpeed = 10f;

	private float minY = -65f;

	private float maxY = -42f;

	public float targetY;

	private float velocity;

	private bool isDragging;

	private Vector2 lastTouchPosition;

	private void Awake()
	{
		Instance = this;
	}

	private void OnDestroy()
	{
		if (Instance == this)
			Instance = null;
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetInstance()
	{
		Instance = null;
	}

	public void MoveToAcvment()
	{
		MoveTo(new Vector2(0f, -42f), () =>
		{
			InAcvment = true;
			targetY = base.transform.position.y;
		});
	}

	private void Update()
	{
		if (!InAcvment || !(base.transform.position.y >= -66f) || !(base.transform.position.y <= -41f))
		{
			return;
		}
		float num = InputCompat.GetAxis("Mouse ScrollWheel");
		bool isMobile = Application.isMobilePlatform;
		int touchCount = InputCompat.touchCount;
		bool touchBegan = false;
		bool touchMoved = false;
		bool touchEndedOrCanceled = false;
		float touchY = lastTouchPosition.y;
		if (isMobile && touchCount == 1)
		{
			Touch touch = InputCompat.GetTouch(0);
			touchBegan = touch.phase == UnityEngine.TouchPhase.Began;
			touchMoved = touch.phase == UnityEngine.TouchPhase.Moved;
			touchEndedOrCanceled = touch.phase == UnityEngine.TouchPhase.Canceled ||
				touch.phase == UnityEngine.TouchPhase.Ended;
			touchY = touch.position.y;
		}
		num = CameraScrollPolicy.ResolveScrollDelta(
			num,
			isMobile,
			touchCount,
			touchBegan,
			touchMoved,
			touchEndedOrCanceled,
			touchY,
			ref isDragging,
			ref lastTouchPosition.y);
		if (num != 0f)
			targetY = CameraScrollPolicy.ApplyScroll(targetY, num, scrollSpeed, minY, maxY);
		Vector3 position = base.transform.position;
		position.y = Mathf.SmoothDamp(base.transform.position.y, targetY, ref velocity, 0.2f);
		base.transform.position = position;
	}

	private void OnDrawGizmosSelected()
	{
		Gizmos.color = Color.green;
		Vector3 vector = new Vector3(base.transform.position.x, minY, base.transform.position.z);
		Vector3 vector2 = new Vector3(base.transform.position.x, maxY, base.transform.position.z);
		Gizmos.DrawLine(vector, vector2);
		Gizmos.DrawSphere(vector, 0.5f);
		Gizmos.DrawSphere(vector2, 0.5f);
	}

	private void StopCameraMotion()
	{
		if (MoveCoroutine != null)
		{
			StopCoroutine(MoveCoroutine);
			MoveCoroutine = null;
		}

		if (ShakeCoroutine != null)
		{
			StopCoroutine(ShakeCoroutine);
			ShakeCoroutine = null;
		}

		velocityX = 0f;
		velocityY = 0f;
	}

	public void SetPosition(Vector2 pos)
	{
		StopCameraMotion();
		base.transform.position = new Vector3(pos.x, pos.y, -10f);
		CurrMap = MapManager.Instance != null
			? MapManager.Instance.GetCurrMap(base.transform.position)
			: null;
	}

	internal void ClearMapFocus()
	{
		StopCameraMotion();
		CurrMap = null;
	}

	public void MoveForLVStart(UnityAction action)
	{
		Vector3 position = new Vector3(-3.5f, 0f, -10f);
		if (MapManager.Instance != null &&
			MapManager.Instance.GetCurrMap(base.transform.position) != null)
		{
			position = new Vector3(position.x, base.transform.position.y, -10f);
		}
		base.transform.position = position;
		CurrMap = MapManager.Instance != null
			? MapManager.Instance.GetCurrMap(base.transform.position)
			: null;
		StopCameraMotion();
		MoveCoroutine = StartCoroutine(DoMove(new Vector2(3.5f, base.transform.position.y), 0.6f, 0.35f, action));
	}

	public void MoveBackForLVStart(UnityAction action)
	{
		StopCameraMotion();
		MoveCoroutine = StartCoroutine(DoMove(new Vector2(-3.5f, base.transform.position.y), 0.6f, 0.35f, action));
	}

	public void MoveTo(Vector2 pos, UnityAction action)
	{
		StopCameraMotion();
		MoveCoroutine = StartCoroutine(DoMove(pos, 0f, 0.15f, action));
	}

	private IEnumerator DoMove(Vector2 targetPos, float waitTime, float smoothTime, UnityAction action)
	{
		yield return new WaitForSeconds(waitTime);
		Vector3 target = new Vector3(targetPos.x, targetPos.y, -10f);
		do
		{
			yield return null;
			float x = Mathf.SmoothDamp(base.transform.position.x, target.x, ref velocityX, smoothTime);
			float y = Mathf.SmoothDamp(base.transform.position.y, target.y, ref velocityY, smoothTime);
			base.transform.position = new Vector3(x, y, -10f);
		}
		while (!(Vector2.Distance(target, base.transform.position) < 0.01f));
		base.transform.position = target;
		MoveCoroutine = null;
		action?.Invoke();
	}

	public bool GoOtherYard(int mapId)
	{
		if (MapManager.Instance == null ||
			MapManager.Instance.mapList == null ||
			mapId < 0 ||
			mapId >= MapManager.Instance.mapList.Count ||
			MapManager.Instance.mapList[mapId] == null ||
			MoveCoroutine != null)
		{
			return false;
		}

		base.transform.position = new Vector3(
			base.transform.position.x,
			MapManager.Instance.mapList[mapId].transform.position.y,
			-10f
		);
		CurrMap = MapManager.Instance.GetCurrMap(base.transform.position);

			MapFocusRegistry.NotifyMapFocused(CurrMap);

		if (ShakeCoroutine != null)
		{
			StopCoroutine(ShakeCoroutine);
			ShakeCoroutine = null;
		}
		return true;
	}

	public void ShakeCamera(Vector3 pos)
	{
		if (MapManager.Instance == null || ShakeCoroutine != null)
			return;

		if (MapManager.Instance.GetCurrMap(pos) == CurrMap)
			ShakeCoroutine = StartCoroutine(Shake());
	}

	private IEnumerator Shake()
	{
		float NormalX = base.transform.position.x + 0.08f;
		float NormalY = base.transform.position.y + 0.08f;
		while (base.transform.position.y < NormalY)
		{
			base.transform.position = Vector3.MoveTowards(base.transform.position, new Vector3(NormalX, NormalY, base.transform.position.z), 40f * Time.deltaTime);
			yield return null;
		}
		NormalX = base.transform.position.x - 0.08f;
		NormalY = base.transform.position.y - 0.08f;
		while (base.transform.position.y > NormalY)
		{
			base.transform.position = Vector3.MoveTowards(base.transform.position, new Vector3(NormalX, NormalY, base.transform.position.z), 40f * Time.deltaTime);
			yield return null;
		}
		ShakeCoroutine = null;
	}
}
