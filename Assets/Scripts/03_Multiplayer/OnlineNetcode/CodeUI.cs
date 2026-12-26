using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class CodeUI : MonoBehaviour
{
    [SerializeField] private Button copyButton;
    [SerializeField] private string copiedText = "Copied";
    [SerializeField] private float copiedDuration = 1.5f;

    private string currentCode = "";
    private Coroutine restoreCoroutine;
    private ICodeUIPresentation presentation;

    private void Awake()
    {
        ICodeUIPresentation[] providers = GetComponents<MonoBehaviour>()
            .OfType<ICodeUIPresentation>().ToArray();
        if (providers.Length == 1)
            presentation = providers[0];
        else
            Debug.LogError("[CodeUI] Expected exactly one same-object code presentation provider.", this);

        if (copyButton == null)
            copyButton = GetComponent<Button>();

        if (copyButton != null)
            copyButton.onClick.AddListener(CopyCode);
    }

    private void OnDestroy()
    {
        CancelRestoreCoroutine();

        if (copyButton != null)
            copyButton.onClick.RemoveListener(CopyCode);

        presentation = null;
    }

    private void OnDisable()
    {
        CancelRestoreCoroutine();
    }

    public bool Show(
        string code)
    {
        CancelRestoreCoroutine();

        currentCode =
            (code ?? "").Trim();

        if (presentation == null || !presentation.IsAvailable || string.IsNullOrEmpty(currentCode))
            return false;

        presentation.Text = currentCode;
        return true;
    }

    public void CopyCode()
    {
        if (presentation == null || !presentation.IsAvailable)
            return;

        string code =
            currentCode;

        if (string.IsNullOrEmpty(code))
            code =
                presentation.Text.Trim();

        if (string.IsNullOrEmpty(code))
            return;

        GUIUtility.systemCopyBuffer =
            code;

        CancelRestoreCoroutine();

        presentation.Text = copiedText;

        restoreCoroutine =
            StartCoroutine(
                RestoreCode(
                    code));
    }

    private IEnumerator RestoreCode(
        string code)
    {
        yield return new WaitForSeconds(
            copiedDuration);

        if (presentation != null && presentation.IsAvailable)
            presentation.Text = code;

        currentCode =
            code;

        restoreCoroutine = null;
    }

    private void CancelRestoreCoroutine()
    {
        if (restoreCoroutine == null)
            return;

        StopCoroutine(restoreCoroutine);
        restoreCoroutine = null;
    }
}
