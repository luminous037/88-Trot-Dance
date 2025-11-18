using UnityEngine;
using UnityEngine.UI;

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
    }

    void OnDestroy()
    {
        if (webcamTexture != null && webcamTexture.isPlaying)
        {
            webcamTexture.Stop();
        }
    }
}
