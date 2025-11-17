using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class AddProfileUI : MonoBehaviour
{
    [Header("UI References")]
    public Transform contentParent;         // 스크롤 내 사진 버튼 부모
    public Image selectedImage;             // 선택된 이미지 미리보기
    public TMP_InputField nameInputField;
    public Button addButton;
    public GameObject photoButtonPrefab;    // 각 사진 버튼 프리팹

    private Sprite selectedSprite;

    void Start()
    {
        if (addButton != null)
            addButton.onClick.AddListener(OnAddClicked);

        PopulatePhotos();
    }

    void PopulatePhotos()
    {
        if (contentParent == null)
        {
            Debug.LogError("contentParent가 연결되지 않았습니다.");
            return;
        }

        // Resources 폴더 내 모든 프로필 이미지 로드
        Sprite[] loadedSprites = Resources.LoadAll<Sprite>("Profiles");
        if (loadedSprites.Length == 0)
        {
            Debug.LogWarning("Profiles 폴더에서 불러온 Sprite가 없습니다. 경로를 확인하세요. (Assets/Resources/Profiles/)");
            return;
        }

        // 기존 버튼 정리
        foreach (Transform child in contentParent)
            Destroy(child.gameObject);

        // 이미지 버튼 생성
        foreach (var sprite in loadedSprites)
        {
            if (sprite == null) continue;

            GameObject photoBtn = Instantiate(photoButtonPrefab, contentParent);

            Image img = photoBtn.GetComponent<Image>();
            if (img == null)
                img = photoBtn.GetComponentInChildren<Image>(true);

            if (img != null)
                img.sprite = sprite;

            Button btn = photoBtn.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.AddListener(() =>
                {
                    selectedSprite = sprite;
                    if (selectedImage != null)
                        selectedImage.sprite = sprite;
                });
            }
        }

        Debug.Log($"{loadedSprites.Length}개의 프로필 이미지 로드 완료");
    }

    void OnAddClicked()
    {
        Debug.Log("추가하기 버튼 클릭됨");

        if (nameInputField == null || selectedSprite == null)
        {
            Debug.LogWarning("이름 또는 사진이 비어 있습니다.");
            return;
        }

        string name = nameInputField.text.Trim();
        if (string.IsNullOrEmpty(name))
        {
            Debug.LogWarning("이름이 입력되지 않았습니다.");
            return;
        }

        if (ProfileManager.Instance == null)
        {
            Debug.LogError("ProfileManager.Instance가 없습니다.");
            return;
        }

        // SQLite용 저장 (이미지 키 = Sprite 이름)
        string imageKey = selectedSprite.name;
        ProfileManager.Instance.AddProfile(name, imageKey);

        Debug.Log($"SQLite: '{name}' 프로필 저장 완료 (이미지 키: {imageKey})");

        SceneManager.LoadScene("SelectProfile");
    }
}
