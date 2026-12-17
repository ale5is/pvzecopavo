using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CodeUI : MonoBehaviour
{
    [SerializeField] private TMP_Text codeText;
    [SerializeField] private Button copyButton;
    [SerializeField] private string copiedText = "Copied";
    [SerializeField] private float copiedDuration = 1.5f;

    private string currentCode = "";
    private Coroutine restoreCoroutine;

    private void Awake()
    {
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

        if (codeText == null || string.IsNullOrEmpty(currentCode))
            return false;

        codeText.text =
            currentCode;
        return true;
    }

    public void CopyCode()
    {
        if (codeText == null)
            return;

        string code =
            currentCode;

        if (string.IsNullOrEmpty(code))
            code =
                codeText.text.Trim();

        if (string.IsNullOrEmpty(code))
            return;

        GUIUtility.systemCopyBuffer =
            code;

        CancelRestoreCoroutine();

        codeText.text =
            copiedText;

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

        if (codeText != null)
            codeText.text =
                code;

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
