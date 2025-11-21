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

    [Header("Judge UI Objects")]
    // ⚠️ 변경: 스프라이트 교체 방식 -> 각각 별도의 GameObject 연결
    // Inspector에서 Perfect, Good, Miss에 해당하는 UI 오브젝트를 각각 연결해주세요.
    public GameObject perfectObject;
    public GameObject goodObject;
    public GameObject missObject;
    
    public float showDuration = 0.5f;
    private float showTimer = 0f;

    // 현재 화면에 떠 있는 판정 오브젝트를 기억하기 위한 변수
    private GameObject currentActiveObject;

    void Start()
    {
        // 시작할 때 모든 판정 이미지 숨기기
        HideAllJudgeObjects();
    }

    void Update()
    {
        if (countdown == null || !countdown.IsStarted)
            return;

        // 테스트용 (스페이스바)
        if (Input.GetKeyDown(KeyCode.Space))
        {
            JudgeHit();
        }

        AutoMiss();
        UpdateJudgeTimer();
    }

    void JudgeHit()
    {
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
            ShowJudgeObject("perfect");
            Destroy(target.gameObject);
        }
        else if (bestDiff <= goodWindow)
        {
            Debug.Log($"GOOD ({bestDiff:0.000}s)");
            ShowJudgeObject("good");
            Destroy(target.gameObject);
        }
        else
        {
            Debug.Log($"MISS (bad timing, {bestDiff:0.000}s)");
            ShowJudgeObject("miss");
            Destroy(target.gameObject);
        }
    }

    void AutoMiss()
    {
        var notes = Object.FindObjectsByType<NoteObject>(FindObjectsSortMode.None);
        if (notes == null || notes.Length == 0) return;

        float now = clock.SongTime;

        foreach (var n in notes)
        {
            float diff = now - n.HitTime;
            if (diff > judgeWindow)
            {
                Debug.Log($"MISS (no input, +{diff:0.000}s late)");
                ShowJudgeObject("miss");
                Destroy(n.gameObject);
            }
        }
    }

    // ⚠️ 변경: 이미지를 교체하는 대신 해당하는 오브젝트를 켜줍니다.
    void ShowJudgeObject(string type)
    {
        // 1. 먼저 떠있는게 있다면 끄기
        HideAllJudgeObjects();

        GameObject target = null;
        string animStateName = "";

        // 2. 타입에 따라 켤 오브젝트와 실행할 애니메이션 이름 결정
        switch (type)
        {
            case "perfect":
                target = perfectObject;
                animStateName = "PerfectPop";
                break;
            case "good":
                target = goodObject;
                animStateName = "GoodPop";
                break;
            case "miss":
                target = missObject;
                animStateName = "MissDown";
                break;
        }

        if (target != null)
        {
            // 오브젝트 활성화
            target.SetActive(true);
            currentActiveObject = target;
            showTimer = showDuration;

            // 3. 애니메이션 재생
            // 각 오브젝트(Perfect/Good/Miss)에 Animator 컴포넌트가 붙어있다면 해당 애니메이션 실행
            Animator anim = target.GetComponent<Animator>();
            if (anim != null)
            {
                // 애니메이션을 0초(처음)부터 강제로 다시 재생
                anim.Play(animStateName, -1, 0f);
            }
        }
    }

    void UpdateJudgeTimer()
    {
        // 타이머가 돌고 있고, 현재 켜진 오브젝트가 있다면 시간 감소
        if (showTimer > 0f && currentActiveObject != null)
        {
            showTimer -= Time.deltaTime;
            if (showTimer <= 0f)
            {
                HideAllJudgeObjects();
            }
        }
    }

    void HideAllJudgeObjects()
    {
        // 모든 참조된 오브젝트 비활성화
        if (perfectObject != null) perfectObject.SetActive(false);
        if (goodObject != null) goodObject.SetActive(false);
        if (missObject != null) missObject.SetActive(false);
        
        currentActiveObject = null;
    }
}