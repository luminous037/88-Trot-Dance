using UnityEngine;
using UnityEngine.UI;

public class WebcamView : MonoBehaviour
{
    public RawImage targetImage;
    public bool useFrontCamera = true;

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

        int index = 0;
        if (!useFrontCamera && devices.Length > 1)
        {
            index = 1;
        }

        Debug.Log($"WebcamView: 사용 카메라 = {devices[index].name}");

        webcamTexture = new WebCamTexture(devices[index].name, 1280, 720, 30);
        targetImage.texture = webcamTexture;
        targetImage.material.mainTexture = webcamTexture;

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
