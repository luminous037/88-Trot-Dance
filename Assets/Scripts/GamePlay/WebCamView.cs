using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class WebcamView : MonoBehaviour
{
    public RawImage targetImage;   // 카메라 화면을 띄울 UI
    public bool useFrontCamera = true;  // 노트북이면 보통 0번이 전면

    private WebCamTexture webcamTexture;

    void Start()
    {
        if (targetImage == null)
        {
            targetImage = GetComponent<RawImage>();
        }

        var devices = WebCamTexture.devices;
        if (devices == null || devices.Length == 0)
        {
            Debug.LogError("WebcamView: 사용 가능한 카메라가 없습니다.");
            return;
        }

        // 맥북/노트북이면 보통 0번이 내 쪽 카메라
        int index = 0;
        if (!useFrontCamera && devices.Length > 1)
        {
            index = 1;
        }

        Debug.Log($"WebcamView: 사용 카메라 = {devices[index].name}");

        webcamTexture = new WebCamTexture(devices[index].name, 1280, 720, 30);
        targetImage.texture = webcamTexture;
        targetImage.material.mainTexture = webcamTexture;

        // 좌우 반전(거울 모드) 하고 싶으면
        targetImage.rectTransform.localScale = new Vector3(-1, 1, 1);

        webcamTexture.Play();

        StartCoroutine(AdjustCrop());
    }

    void OnDestroy()
    {
        if (webcamTexture != null && webcamTexture.isPlaying)
        {
            webcamTexture.Stop();
        }
    }

        IEnumerator AdjustCrop()
    {
        // 웹캠 초기화 기다리기
        yield return new WaitUntil(() => webcamTexture.width > 100);

        float originalAspect = (float)webcamTexture.width / webcamTexture.height;  // 보통 1.777 (16:9)
        float targetAspect = 3f / 4f;                                              // 원하는 3:4 비율

        // 크롭해야 할 가로 비율 계산
        float targetWidthRatio = targetAspect / originalAspect;  // 약 0.422
        float offsetX = (1f - targetWidthRatio) / 2f;            // 약 0.289

        // RawImage UV Rect 적용
        RawImage raw = targetImage.GetComponent<RawImage>();
        raw.uvRect = new Rect(offsetX, 0f, targetWidthRatio, 1f);
    }
}

