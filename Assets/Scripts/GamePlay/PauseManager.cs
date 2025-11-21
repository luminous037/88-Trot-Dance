using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseManager : MonoBehaviour
{
    public static PauseManager Instance;   // 다른 스크립트에서 쓸 수 있게

    [Header("UI")]
    public GameObject pausePanel;          // 일시정지 팝업 전체
    public GameObject gameplayUIRoot;      // (옵션) 게임 중 UI 루트 오브젝트

    [Header("음악")]
    public AudioSource bgm;                // 배경 음악 AudioSource (MusicManager에 있는 거 넣어도 됨)

    public bool IsPaused { get; private set; } = false;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        if (pausePanel != null)
            pausePanel.SetActive(false);
    }

    public void TogglePause()
    {
        if (IsPaused) Resume();
        else Pause();
    }

    public void Pause()
    {
        if (IsPaused) return;

        IsPaused = true;

        if (pausePanel != null) pausePanel.SetActive(true);
        if (gameplayUIRoot != null) gameplayUIRoot.SetActive(false);  // 필요 없으면 빼도 됨

        // 게임 로직 정지 (Time.timeScale은 물리/Update에 영향 줌)
        Time.timeScale = 0f;

        if (bgm != null) bgm.Pause();
    }

    public void Resume()
    {
        if (!IsPaused) return;

        IsPaused = false;

        if (pausePanel != null) pausePanel.SetActive(false);
        if (gameplayUIRoot != null) gameplayUIRoot.SetActive(true);

        Time.timeScale = 1f;

        if (bgm != null) bgm.UnPause();
    }

    public void OnClickChangeDifficulty()
    {
        Time.timeScale = 1f;
        // 난이도 선택 씬 이름으로 바꿔줘
        SceneManager.LoadScene("DifficultySelectScene");
    }

    public void OnClickQuit()
    {
        Time.timeScale = 1f;
        // 메인 화면 씬 이름으로 바꾸기
        SceneManager.LoadScene("MainMenuScene");
    }
}
