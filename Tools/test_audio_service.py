"""Guards AudioManager's BGM service extraction and facade compatibility."""
from pathlib import Path
import unittest
from audio_manager_source import read_audio_manager_source

ROOT = Path(__file__).resolve().parents[1]
CORE = ROOT / "Assets/Scripts/00_Core"
EDITOR = ROOT / "Assets/Editor"


class AudioServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.manager = read_audio_manager_source(ROOT)
        cls.service = (CORE / "AudioService.cs").read_text(encoding="utf-8")
        cls.settings = (CORE / "AudioSettingsAdapter.cs").read_text(encoding="utf-8")
        cls.migration = (EDITOR / "AudioServiceMigration.cs").read_text(encoding="utf-8")
        cls.runner = (EDITOR / "ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_audiomanager_keeps_its_mono_behaviour_and_public_facade(self):
        self.assertIn("public partial class AudioManager : MonoBehaviour, ISkyWeatherAudioCommands", self.manager)
        for field in (
            "public AudioSource windAudio", "public AudioSource windAudio2",
            "public AudioSource weatherAudio", "public AudioSource weatherAudio2",
            "public float BgmVolume = 1f", "public float SoundVolume = 1f",
            "public AudioSource currWeatherAudio",
        ):
            self.assertIn(field, self.manager)
        for call in (
            "audioService?.SetBgmSpeed(speed)", "audioService?.PlayBgAudio(GetMusic(type))",
            "audioService?.ResumeBgAudio()", "audioService?.FadeBgAndPlayNew(GetMusic(type), faster, BgmVolume)",
            "audioService?.StopBgAudio(BgmVolume)",
        ):
            self.assertIn(call, self.manager)
        self.assertIn("GameManager.Instance.AudioConf == null", self.manager)

    def test_weather_methods_remain_on_the_original_audio_manager_component(self):
        for method in (
            "SetRainVolume(bool isStart, bool needFade, int rainScale)",
            "SetHailVolume(bool isStart, bool needFade, int hailScale)",
            "SetWindVolume(", "DisableWeatherAudio()", "CrossFadeRoutine(", "AudioFade(",
        ):
            self.assertIn(method, self.manager)
        self.assertIn("AudioManager.Weather.cs", self.migration)
        self.assertIn("typeof(AudioManager).GetMethod(\"SetWindVolume\"", self.migration)

    def test_effect_audio_and_map_reset_remain_on_the_original_component(self):
        for method in ("RandomPlayEFAudio(", "PlayEFAudio(", "RemoveEFAudio(", "ChangeMapReset()"):
            self.assertIn(method, self.manager)
        self.assertIn("AudioManager.Effects.cs", self.migration)
        self.assertIn("typeof(AudioManager).GetMethod(\"PlayEFAudio\"", self.migration)

    def test_music_facade_and_volume_routing_remain_on_the_original_component(self):
        for method in ("GetMusic(BgmType type)", "SetVolume(float sound, float bgm)", "SetBgmSpeed(float speed)",
                       "PlayBgAudio(BgmType type)", "ResumeBgAudio()", "FadeBgAndPlayNew(", "StopBgAudio()"):
            self.assertIn(method, self.manager)
        self.assertIn("AudioManager.Music.cs", self.migration)
        self.assertIn("typeof(AudioManager).GetMethod(\"SetVolume\"", self.migration)

    def test_bgm_service_preserves_playback_fade_and_pause_semantics(self):
        self.assertIn("public sealed class AudioService", self.service)
        self.assertIn("private readonly MonoBehaviour coroutineHost", self.service)
        self.assertIn("private readonly AudioSource bgmSource", self.service)
        self.assertIn("bgmSource.pitch = Mathf.Clamp(speed, 0.1f, 3f)", self.service)
        self.assertIn("if (music == null)", self.service)
        self.assertIn("bgmSource.UnPause()", self.service)
        self.assertIn("bgmSource.Stop()", self.service)
        self.assertIn("yield return new WaitForSeconds(0.2f)", self.service)
        self.assertIn("faster ? 0.06f : 0.02f", self.service)
        self.assertIn("bgmSource.volume = targetVolume", self.service)
        self.assertIn("bgmSource.clip = clip", self.service)
        self.assertIn("bgmSource.Pause()", self.service)
        self.assertIn("coroutineHost.StopCoroutine(fadeCoroutine)", self.service)

    def test_settings_adapter_clamps_and_applies_only_active_sources(self):
        self.assertIn("soundVolume = Mathf.Clamp01(sound)", self.settings)
        self.assertIn("bgmVolume = Mathf.Clamp01(bgm)", self.settings)
        self.assertIn("windSource.volume = soundVolume", self.settings)
        self.assertIn("weatherSource.volume = soundVolume", self.settings)
        self.assertIn("bgmSource.volume = bgmVolume", self.settings)
        self.assertIn("AudioSettingsAdapter.Normalize(sound, bgm, out SoundVolume, out BgmVolume)", self.manager)
        self.assertIn("AudioSettingsAdapter.ApplyVolumes(", self.manager)

    def test_editor_migration_is_registered_and_catalog_remains_the_lookup(self):
        self.assertIn("AudioServiceMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("AudioClipCatalog.GetMusic(config, type)", self.manager)
        self.assertNotIn("BgmFadeCoroutine", self.manager)
        self.assertNotIn("private IEnumerator FadeBg(", self.manager)
        self.assertIn("AudioServiceMigration", self.migration)


if __name__ == "__main__":
    unittest.main()
