using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using ParkinDance.Pose;

[RequireComponent(typeof(RawImage))]
public class WebCamView : MonoBehaviour
{
    public PoseRuntime pose;

    // ✅ 추가: 크기/모드
    public enum ViewMode { FixedSize, FitInsideParent, FillCrop }
    public ViewMode viewMode = ViewMode.FixedSize;
    public Vector2 fixedSize = new Vector2(480, 270); // 원하는 픽셀 크기
    public bool mirrorHorizontally = true;

    RawImage _img;
    AspectRatioFitter _fitter;

    void Awake()
    {
        _img = GetComponent<RawImage>();

        // 필요할 때만 AspectRatioFitter 사용
        if (viewMode != ViewMode.FixedSize)
        {
            _fitter = GetComponent<AspectRatioFitter>() ?? gameObject.AddComponent<AspectRatioFitter>();
            _fitter.aspectMode = (viewMode == ViewMode.FitInsideParent)
                ? AspectRatioFitter.AspectMode.FitInParent
                : AspectRatioFitter.AspectMode.EnvelopeParent; // FillCrop 느낌
        }
        else
        {
            var f = GetComponent<AspectRatioFitter>();
            if (f) Destroy(f); // FixedSize면 비활성화
        }
    }

    void OnEnable() { StartCoroutine(BindWhenReady()); }

    IEnumerator BindWhenReady()
    {
        if (!pose) pose = FindObjectOfType<PoseRuntime>(false);
        while (!pose || pose.Cam == null) { yield return null; pose = FindObjectOfType<PoseRuntime>(false); }
        var cam = pose.Cam;
        while (cam.width <= 16 || cam.height <= 16) yield return null;

        _img.texture = cam;
        _img.uvRect = mirrorHorizontally ? new Rect(1,0,-1,1) : new Rect(0,0,1,1);

        if (viewMode == ViewMode.FixedSize)
        {
            var rt = (RectTransform)transform;
            // ✅ 중앙 고정 앵커 & 피벗
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero; // 항상 중앙
            rt.sizeDelta = fixedSize;           // 원하는 크기 (예: 480x270)
        }
        else
        {
            if (_fitter) _fitter.aspectRatio = (float)cam.width / cam.height;
        }
    }
}
