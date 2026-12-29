using UnityEngine;

public class FpsDisplay : MonoBehaviour
{
	private float _updateInterval = 1f;

	private float _accum;

	private int _frames;

	private float _timeLeft;

	private string fpsFormat;

	[System.NonSerialized] private IFpsDisplayView view;

	private IFpsDisplayView View
	{
		get
		{
			if (view != null)
				return view;

			IFpsDisplayView resolved = null;
			MonoBehaviour[] components = GetComponents<MonoBehaviour>();
			for (int i = 0; i < components.Length; i++)
			{
				if (components[i] is IFpsDisplayView candidate)
				{
					if (resolved != null)
						throw new MissingComponentException("FpsDisplay has more than one IFpsDisplayView provider.");
					resolved = candidate;
				}
			}

			if (resolved == null)
				throw new MissingComponentException("FpsDisplay requires one same-object IFpsDisplayView provider.");

			view = resolved;
			return view;
		}
	}

	private void Start()
	{
		_timeLeft = _updateInterval;
		IFpsDisplayView currentView = View;
		currentView.ResolveText();
		if (!currentView.HasText)
			Debug.LogWarning("[FpsDisplay] Missing Text component; FPS output is disabled.");
	}

	private void Update()
	{
		IFpsDisplayView currentView = View;
		if (!currentView.HasText || Time.deltaTime <= 0f)
			return;

		_timeLeft -= Time.deltaTime;
		_accum += Time.timeScale / Time.deltaTime;
		_frames++;
		if (_timeLeft <= 0f)
		{
			float num = _accum / (float)_frames;
			if (!float.IsNaN(num) && !float.IsInfinity(num))
				fpsFormat = $"{num:F0}fps";

			currentView.SetText(fpsFormat + "\n" + PvzRunTelemetry.DisplayMetrics);
			_timeLeft = _updateInterval;
			_accum = 0f;
			_frames = 0;
		}
	}
}
