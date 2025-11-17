using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class MusicSelectUI : MonoBehaviour
{
    [Header("UI References")]
    public Image[] musicImages;          // 왼쪽, 중앙, 오른쪽 곡 이미지
    public TMP_Text musicNameText;       // 현재 곡 이름
    public Button leftButton;            // <
    public Button rightButton;           // >
    public Button selectButton;          // 선택!
    public Button settingsButton;        // 톱니바퀴 버튼

    [Header("Music Data")]
    public Sprite[] musicSprites;        // 앨범 이미지 배열
    public string[] musicTitles;         // 곡 이름 배열

    private int currentIndex = 0;        // 현재 중앙 곡 인덱스

    void Start()
    {
        leftButton.onClick.AddListener(OnLeft);
        rightButton.onClick.AddListener(OnRight);
        selectButton.onClick.AddListener(OnSelect);
        settingsButton.onClick.AddListener(OnSettings);

        RefreshUI();
    }

    void OnLeft()
    {
        currentIndex = (currentIndex - 1 + musicSprites.Length) % musicSprites.Length;
        RefreshUI();
    }

    void OnRight()
    {
        currentIndex = (currentIndex + 1) % musicSprites.Length;
        RefreshUI();
    }

    void RefreshUI()
    {
        if (musicSprites.Length == 0) return;

        int leftIndex = (currentIndex - 1 + musicSprites.Length) % musicSprites.Length;
        int rightIndex = (currentIndex + 1) % musicSprites.Length;

        // 중앙 이미지
        musicImages[1].sprite = musicSprites[currentIndex];
        musicImages[1].material = null;  // 컬러 (기본 상태)

        // 좌우 이미지
        musicImages[0].sprite = musicSprites[leftIndex];
        musicImages[2].sprite = musicSprites[rightIndex];

        // 흑백 처리용 Material 적용
        ApplyGrayscale(musicImages[0], true);
        ApplyGrayscale(musicImages[1], false);
        ApplyGrayscale(musicImages[2], true);

        // 곡 이름 갱신
        musicNameText.text = musicTitles[currentIndex];
    }

    void ApplyGrayscale(Image img, bool isGray)
    {
        if (isGray)
        {
            if (grayMaterial == null)
            {
                Shader shader = Shader.Find("UI/GrayScale");
                if (shader != null)
                    grayMaterial = new Material(shader);
                else
                {
                    // Shader가 없을 경우 단순히 색만 어둡게 처리
                    img.color = Color.gray;
                    return;
                }
            }
            img.material = grayMaterial;
        }
        else
        {
            img.material = null;
            img.color = Color.white;
        }
    }

    private static Material grayMaterial;

    void OnSelect()
    {
        Debug.Log($"선택된 곡: {musicTitles[currentIndex]}");
        SceneManager.LoadScene("DanceScene");
    }

    void OnSettings()
    {
        Debug.Log("설정 버튼 클릭됨");
    }
}
