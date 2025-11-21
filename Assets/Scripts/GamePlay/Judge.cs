using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class Judge : MonoBehaviour
{
    public MusicClock clock;
    public Countdown countdown;

    public float perfectWindow = 0.1f;
    public float goodWindow    = 0.2f;
    public float judgeWindow   = 0.3f;

    [Header("Judge UI")]
    // 캔버스 안에 있는 Image 컴포넌트 (예: JudgeImage 오브젝트)
    public Image judgeImage;
    public Sprite perfectSprite;
    public Sprite goodSprite;
    public Sprite missSprite;
    public float showDuration = 0.5f;
    private float showTimer = 0f;
    // public TextMeshProUGUI judgeText;
    // public float textShowTime = 0.5f;
    // private float textTimer = 0f;
    public Animator judgeAnimator;

    // 시작 기준값 저장용
    private Vector2 _originAnchoredPos;
    private Color _originColor;

    void Start()
        {
            if (judgeImage != null)
        {
            // 시작할 때 기준 위치/색 저장
            _originAnchoredPos = judgeImage.rectTransform.anchoredPosition;
            _originColor = judgeImage.color;
            HideJudgeImage();
        }
        }
    void Update()
    {
        if (countdown == null || !countdown.IsStarted)
            return;

        if (Input.GetKeyDown(KeyCode.Space))
        {
            JudgeHit();
        }

        AutoMiss();
        UpdateJudgeImageTimer();
        // UpdateJudgeText();
    }

    void JudgeHit()
    {
        // ⚠️ 변경: Deprecated API -> 신 API
        var notes = Object.FindObjectsByType<NoteObject>(FindObjectsSortMode.None);
        if (notes == null || notes.Length == 0) return;

        float now = clock.SongTime;
        NoteObject target = null;
        float bestDiff = judgeWindow;

        foreach (var n in notes)
        {
            float diff = Mathf.Abs(n.HitTime - now);
            if (diff <= bestDiff)
            {
                bestDiff = diff;
                target = n;
            }
        }

        if (target == null)
        {
            Debug.Log("Ignored input (no note in window)");
            return;
        }

        if (bestDiff <= perfectWindow)
        {
            Debug.Log($"PERFECT ({bestDiff:0.000}s)");
            //ShowText("PERFECT");
            ShowJudgeImage("perfect");
            Destroy(target.gameObject);
        }
        else if (bestDiff <= goodWindow)
        {
            Debug.Log($"GOOD ({bestDiff:0.000}s)");
            //ShowText("GOOD");
            ShowJudgeImage("good");
            Destroy(target.gameObject);
        }
        else
        {
            Debug.Log($"MISS (bad timing, {bestDiff:0.000}s)");
            //ShowText("MISS");
            ShowJudgeImage("miss");
            Destroy(target.gameObject);
        }
    }

    void AutoMiss()
    {
        // ⚠️ 변경: Deprecated API -> 신 API
        var notes = Object.FindObjectsByType<NoteObject>(FindObjectsSortMode.None);
        if (notes == null || notes.Length == 0) return;

        float now = clock.SongTime;

        foreach (var n in notes)
        {
            float diff = now - n.HitTime;
            if (diff > judgeWindow)
            {
                Debug.Log($"MISS (no input, +{diff:0.000}s late)");
                //ShowText("MISS");
                ShowJudgeImage("miss");
                Destroy(n.gameObject);
            }
        }
    }

    // void ShowText(string msg)
    // {
    //     if (judgeText == null) return;
    //     judgeText.text = msg;
    //     textTimer = textShowTime;
    // }

    // void UpdateJudgeText()
    // {
    //     if (judgeText == null) return;
    //     if (textTimer > 0f)
    //     {
    //         textTimer -= Time.deltaTime;
    //         if (textTimer <= 0f)
    //         {
    //             judgeText.text = "";
    //         }
    //     }
    // }
    // 타입별로 알맞은 스프라이트를 보여주기
        void ShowJudgeImage(string type)
    {
        if (judgeImage == null) return;

        // 1) 스프라이트 선택
        switch (type)
        {
            case "perfect":
                judgeImage.sprite = perfectSprite;
                break;
            case "good":
                judgeImage.sprite = goodSprite;
                break;
            case "miss":
                judgeImage.sprite = missSprite;
                break;
        }

        // 2) 항상 같은 위치/색에서 시작하도록 강제 리셋
        RectTransform rt = judgeImage.rectTransform;
        rt.anchoredPosition = _originAnchoredPos;

        Color c = _originColor;
        c.a = 1f;                 // 완전 불투명에서 시작
        judgeImage.color = c;

        judgeImage.enabled = true;
        showTimer = showDuration;

        // 3) 애니메이션을 “0초부터 강제로 다시 재생”
        if (judgeAnimator != null)
        {
            string stateName = "";

            switch (type)
            {
                case "perfect": stateName = "PerfectPop"; break;
                case "good":    stateName = "GoodPop";    break;
                case "miss":    stateName = "MissDown";   break;
            }

            if (!string.IsNullOrEmpty(stateName))
            {
                // ★ 이게 포인트: 이전 상태랑 안 섞고, 그냥 이 클립 0초부터!
                judgeAnimator.Play(stateName, -1, 0f);
            }
        }
    }


    void UpdateJudgeImageTimer()
    {
        if (!judgeImage || !judgeImage.enabled) return;

        if (showTimer > 0f)
        {
            showTimer -= Time.deltaTime;
            if (showTimer <= 0f)
            {
                HideJudgeImage();
            }
        }
    }

    void HideJudgeImage()
    {
        if (judgeImage != null)
            judgeImage.enabled = false;
    }
}
