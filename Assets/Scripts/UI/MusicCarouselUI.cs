using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class MusicCarouselUI : MonoBehaviour
{
    [Header("Image Slots")]
    public Image musicImageLeft;
    public Image musicImageCenter;
    public Image musicImageRight;

    [Header("UI Text")]
    public TMP_Text musicNameText;

    [Header("Buttons")]
    public Button leftButton;
    public Button rightButton;

    [Header("Materials")]
    public Material grayMaterial;       // 그레이스케일
    public Material defaultMaterial;    // 원래 UI 머티리얼

    private List<MusicInfo> musicList;
    private int currentIndex = 0;

    void Start()
    {
        MusicLoader loader = new MusicLoader();
        musicList = loader.LoadAll();

        leftButton.onClick.AddListener(PrevMusic);
        rightButton.onClick.AddListener(NextMusic);

        UpdateCarousel();
    }

    void PrevMusic()
    {
        currentIndex = (currentIndex - 1 + musicList.Count) % musicList.Count;
        UpdateCarousel();
    }

    void NextMusic()
    {
        currentIndex = (currentIndex + 1) % musicList.Count;
        UpdateCarousel();
    }

    void UpdateCarousel()
    {
        int leftIndex = (currentIndex - 1 + musicList.Count) % musicList.Count;
        int rightIndex = (currentIndex + 1) % musicList.Count;

        musicImageCenter.sprite = musicList[currentIndex].Thumbnail;
        musicImageLeft.sprite = musicList[leftIndex].Thumbnail;
        musicImageRight.sprite = musicList[rightIndex].Thumbnail;

        // 중앙은 컬러
        musicImageCenter.material = defaultMaterial;

        // 좌/우는 회색
        musicImageLeft.material = grayMaterial;
        musicImageRight.material = grayMaterial;

        musicNameText.text = musicList[currentIndex].Title;
    }
}
