using System;
namespace SaveClass
{
	[Serializable]
	public class SettingSave
	{
		public string lastLoadSavePath;

		public float bgmVolume;

		public float soundVolume;

		public bool isFullScreen;

		public bool isF1080P;

		public int resolutionWidth = 1920;

		public int resolutionHeight = 1080;

		public int resolutionPreferenceVersion = 1;

		public int FrameType;

		public bool isDisFrame;

		public bool isVsync;

		public bool isRainFog;

		public bool isCardSelector;

		public bool isMaxPerformance;

		public int normalQualityLevel;
	}
}
