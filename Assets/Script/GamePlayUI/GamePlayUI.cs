using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class GamePlayUI : MonoBehaviour
{
    public GameObject settingPanel;

    private bool isSettingOpen;

    private void Start()
    {
        if (settingPanel != null)
            settingPanel.SetActive(false);
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            ToggleSettingPanel();
        }
    }

    public void ToggleSettingPanel()
    {
        isSettingOpen = !isSettingOpen;

        if (settingPanel != null)
            settingPanel.SetActive(isSettingOpen);

        Time.timeScale = isSettingOpen ? 0f : 1f;

        Cursor.visible = isSettingOpen;
        Cursor.lockState = isSettingOpen ? CursorLockMode.None : CursorLockMode.Locked;
    }

    public void ReturnToStartScene()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(0);
    }
}
