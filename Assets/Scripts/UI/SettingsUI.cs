using UnityEngine;

public class SettingsUI : MonoBehaviour
{
    [Header("Panels")]
    public GameObject settingsPanel;   // 전체 패널

    void Start()
    {
        settingsPanel.SetActive(false); // 첫 시작은 숨김
    }

    public void OpenSettings()
    {
        settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        settingsPanel.SetActive(false);
    }

    public void GoToProfileSelect()
    {
        // 프로필 씬으로 이동 (씬 이름 변경 가능)
        UnityEngine.SceneManagement.SceneManager.LoadScene("SelectProfile");
    }

    public void QuitGame()
    {
        Debug.Log("게임 종료!");
        Application.Quit();
    }
}
