using UnityEngine;
using TMPro;

public class Countdown : MonoBehaviour
{
    public MusicClock clock;
    public TextMeshProUGUI countdownText;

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

    // START가 끝난 뒤 true로 바뀌는 플래그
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

        if (countdownText != null)
            countdownText.text = "";
    }

    void Update()
    {
        if (done || clock == null || countdownText == null)
            return;

        float t = clock.SongTime;

        if (t < readyStartTime)
        {
            countdownText.text = "";
        }
        else if (t < threeShowTime)
        {
            countdownText.text = "READY";
        }
        else if (t < twoShowTime)
        {
            countdownText.text = "3";
        }
        else if (t < oneShowTime)
        {
            countdownText.text = "2";
        }
        else if (t < startShowTime)
        {
            countdownText.text = "1";
        }
        else if (t < startClearTime)
        {
            countdownText.text = "START";
        }
        else
        {
            countdownText.text = "";
            IsStarted = true;  // START 끝나면 본게임 시작
            done = true;
        }
    }
}
