using UnityEngine;
using UnityEngine.UI;

public class Countdown : MonoBehaviour
{
    public MusicClock clock;

    [Header("UI References")]
    public Image overlay;
    public Image beReadyImage;

    public Image threeImage;
    public Image twoImage;
    public Image oneImage;
    public Image startImage;

    [Header("Settings")]
    public float bpm = 134f;
    public float offset = 0.10f;

    public float readyStartBeat = 1f;
    public float threeShowBeat  = 12f;
    public float twoShowBeat    = 14f;
    public float oneShowBeat    = 16f;
    public float startShowBeat  = 18f;
    public float startClearBeat = 20f;

    private float beatSec;
    
    private float readyStartTime;
    private float threeShowTime;
    private float twoShowTime;
    private float oneShowTime;
    private float startShowTime;
    private float startClearTime;

    private bool done = false;
    public bool IsStarted { get; private set; } = false;

    void Start()
    {
        beatSec = 60f / bpm;

        readyStartTime = offset + readyStartBeat * beatSec;
        threeShowTime  = offset + threeShowBeat  * beatSec;
        twoShowTime    = offset + twoShowBeat    * beatSec;
        oneShowTime    = offset + oneShowBeat    * beatSec;
        startShowTime  = offset + startShowBeat  * beatSec;
        startClearTime = offset + startClearBeat * beatSec;

        // 초기화: 단순히 이미지만 끄는 게 아니라 GameObject를 꺼야 
        // 나중에 켰을 때 애니메이션(Play Automatically)이 발동합니다.
        overlay.gameObject.SetActive(false);
        beReadyImage.gameObject.SetActive(false);
        threeImage.gameObject.SetActive(false);
        twoImage.gameObject.SetActive(false);
        oneImage.gameObject.SetActive(false);
        startImage.gameObject.SetActive(false);
    }

    void Update()
    {
        if (done || clock == null) return;

        float t = clock.SongTime;

        // 1. Overlay 처리
        if (t >= readyStartTime && t < startClearTime)
            overlay.gameObject.SetActive(true);
        else
            overlay.gameObject.SetActive(false);

        // 2. BeReadyImage 처리 (독립적인 if문으로 분리)
        // 'Start!'가 뜨기 전까지(startShowTime) 계속 유지합니다.
        if (t >= readyStartTime && t < startShowTime)
        {
            if (!beReadyImage.gameObject.activeSelf) 
                beReadyImage.gameObject.SetActive(true);
        }
        else
        {
            if (beReadyImage.gameObject.activeSelf)
                beReadyImage.gameObject.SetActive(false);
        }

        // 3. 카운트다운 숫자 (3, 2, 1, Start) 처리
        // Image.enabled 대신 gameObject.SetActive를 사용하여 애니메이션 트리거
        
        // Three (3)
        if (t >= threeShowTime && t < twoShowTime)
        {
            if (!threeImage.gameObject.activeSelf) threeImage.gameObject.SetActive(true);
        }
        else
        {
            if (threeImage.gameObject.activeSelf) threeImage.gameObject.SetActive(false);
        }

        // Two (2)
        if (t >= twoShowTime && t < oneShowTime)
        {
            if (!twoImage.gameObject.activeSelf) twoImage.gameObject.SetActive(true);
        }
        else
        {
            if (twoImage.gameObject.activeSelf) twoImage.gameObject.SetActive(false);
        }

        // One (1)
        if (t >= oneShowTime && t < startShowTime)
        {
            if (!oneImage.gameObject.activeSelf) oneImage.gameObject.SetActive(true);
        }
        else
        {
            if (oneImage.gameObject.activeSelf) oneImage.gameObject.SetActive(false);
        }

        // Start!
        if (t >= startShowTime && t < startClearTime)
        {
            if (!startImage.gameObject.activeSelf) startImage.gameObject.SetActive(true);
        }
        else if (t >= startClearTime)
        {
            // 끝났을 때 정리
            startImage.gameObject.SetActive(false);
            overlay.gameObject.SetActive(false);
            IsStarted = true;
            done = true;
        }
    }
}