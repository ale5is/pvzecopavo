using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class BootLoader : MonoBehaviour
{
    [SerializeField]
    private string firstScene = "level0";

    [SerializeField]
    private Slider progressSlider;

    [SerializeField]
    private TextMeshProUGUI progressText;

    [SerializeField]
    private float progressSpeed = 0.5f;

    [SerializeField]
    private float finalDelay = 0.25f;

    private float displayedProgress;

    private IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);

        displayedProgress = 0f;
        progressSpeed = Mathf.Max(0.01f, progressSpeed);
        finalDelay = Mathf.Max(0f, finalDelay);
        SetProgress(0f);

        AsyncOperation operation = null;
        try
        {
            if (!string.IsNullOrWhiteSpace(firstScene))
                operation = SceneManager.LoadSceneAsync(firstScene);
        }
        catch (System.Exception exception)
        {
            Debug.LogError(
                "[BootLoader] Could not start loading scene '" +
                firstScene + "': " + exception.Message
            );
        }

        if (operation == null)
        {
            Debug.LogError(
                "[BootLoader] Could not load the first scene: " + firstScene
            );
            SetProgress(1f);
            Destroy(gameObject);
            yield break;
        }

        operation.allowSceneActivation = true;

        while (!operation.isDone)
        {
            float sceneProgress =
                Mathf.Clamp01(operation.progress / 0.9f);

            float targetProgress =
                sceneProgress * 0.8f;

            displayedProgress = Mathf.MoveTowards(
                displayedProgress,
                targetProgress,
                progressSpeed * Time.unscaledDeltaTime
            );

            SetProgress(displayedProgress);

            yield return null;
        }

        while (displayedProgress < 0.8f)
        {
            displayedProgress = Mathf.MoveTowards(
                displayedProgress,
                0.8f,
                progressSpeed * Time.unscaledDeltaTime
            );

            SetProgress(displayedProgress);

            yield return null;
        }

        float managerWait = 0f;
        while (GameManager.Instance == null)
        {
            managerWait += Time.unscaledDeltaTime;
            if (managerWait >= 10f)
            {
                Debug.LogError(
                    "[BootLoader] GameManager did not initialize in the loaded scene."
                );
                SetProgress(1f);
                Destroy(gameObject);
                yield break;
            }

            yield return null;
        }

        while (!GameManager.Instance.IsStartupReady)
        {
            float startupProgress = Mathf.Clamp01(
                GameManager.Instance.StartupProgress
            );

            float targetProgress =
                0.8f + startupProgress * 0.2f;

            displayedProgress = Mathf.MoveTowards(
                displayedProgress,
                targetProgress,
                progressSpeed * Time.unscaledDeltaTime
            );

            SetProgress(displayedProgress);

            yield return null;
        }

        while (displayedProgress < 1f)
        {
            displayedProgress = Mathf.MoveTowards(
                displayedProgress,
                1f,
                progressSpeed * Time.unscaledDeltaTime
            );

            SetProgress(displayedProgress);

            yield return null;
        }

        SetProgress(1f);

        yield return new WaitForSecondsRealtime(finalDelay);

        Destroy(gameObject);
    }

    private void SetProgress(float progress)
    {
        progress = Mathf.Clamp01(progress);

        if (progressSlider != null)
            progressSlider.value = progress;

        if (progressText != null)
        {
            progressText.text =
                Mathf.RoundToInt(progress * 100f) + "%";
        }
    }
}