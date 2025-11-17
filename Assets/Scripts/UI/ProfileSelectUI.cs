using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections.Generic;

public class ProfileSelectUI : MonoBehaviour
{
    [Header("UI References")]
    public Transform gridParent;          // ScrollView → Viewport → Content
    public GameObject profileButtonPrefab;
    public Button addButton;              // 오른쪽 고정 AddButton

    void Start()
    {
        RefreshProfiles();
        addButton.onClick.AddListener(OnAddClicked);
    }

    void RefreshProfiles()
    {
        // 기존 버튼 제거
        foreach (Transform child in gridParent)
            Destroy(child.gameObject);

        // ProfileManager 확인
        if (ProfileManager.Instance == null)
        {
            Debug.LogError("ProfileManager 인스턴스가 존재하지 않습니다!");
            return;
        }

        List<ProfileData> profiles = ProfileManager.Instance.profiles;

        if (profiles == null || profiles.Count == 0)
        {
            Debug.Log("저장된 프로필이 없습니다. Add 버튼만 표시됩니다.");
            return;
        }

        // 프로필 버튼 생성
        foreach (var profile in profiles)
        {
            GameObject button = Instantiate(profileButtonPrefab, gridParent);

            // 이름 설정
            TMP_Text nameText = button.transform.Find("NameText")?.GetComponent<TMP_Text>();
            if (nameText != null)
                nameText.text = profile.user_name;
            else
                Debug.LogWarning("NameText 오브젝트를 찾을 수 없습니다.");

            // 아이콘 설정
            Transform iconTransform = button.transform.Find("Mask/Icon");
            if (iconTransform == null)
            {
                Debug.LogWarning("Mask/Icon 오브젝트를 찾을 수 없습니다.");
                continue;
            }

            Image icon = iconTransform.GetComponent<Image>();
            if (icon == null)
            {
                Debug.LogWarning("Icon 오브젝트에 Image 컴포넌트가 없습니다.");
                continue;
            }

            // DB에서 불러온 imageKey(user_profile)로 Sprite 로드
            Sprite loadedSprite = ProfileManager.Instance.GetProfileSprite(profile.user_profile);

            if (loadedSprite != null)
            {
                icon.sprite = loadedSprite;
                icon.color = Color.white;
            }
            else
            {
                icon.color = Color.gray;
                Debug.LogWarning($"'{profile.user_name}' 프로필의 아이콘을 불러오지 못했습니다. (imageKey: {profile.user_profile})");
            }

            // 클릭 이벤트 연결
            Button btn = button.GetComponent<Button>();
            if (btn != null)
                btn.onClick.AddListener(() => OnProfileClicked(profile.user_name));
            else
                Debug.LogWarning("ProfileButtonPrefab에 Button 컴포넌트가 없습니다.");
        }

        Debug.Log($"{profiles.Count}개의 프로필 로드 완료 및 버튼 생성 완료");
    }

    public void OnAddClicked()
    {
        Debug.Log("추가 버튼 클릭됨 → AddProfile 씬으로 이동");
        SceneManager.LoadScene("AddProfile");
    }

    void OnProfileClicked(string name)
    {
        Debug.Log($"{name} 프로필 선택됨");
        SceneManager.LoadScene("MainScene");
    }
}
