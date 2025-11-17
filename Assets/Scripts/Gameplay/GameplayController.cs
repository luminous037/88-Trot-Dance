using UnityEngine;
using TMPro;
using ParkinDance.Pose;
using ParkinDance.Core;

namespace ParkinDance.Gameplay {
  public class GameplayController : MonoBehaviour {
    [Header("Refs")]
    public Conductor conductor;
    public PoseRuntime pose;
    public TextMeshProUGUI textGesture;
    public TextMeshProUGUI textJudge;
    public TextMeshProUGUI textScore;

    [Header("Params")]
    public JudgeParam judgeParam;
    public Chart chartAsset; // 비워두면 런타임에 샘플 생성

    int currentIndex = 0;
    int score = 0;
    bool[] judged; // 이벤트별 판정 완료 여부

    void Start() {
      if (!pose) pose = FindObjectOfType<PoseRuntime>();
      Debug.Log($"[GC] pose ref id = {pose?.GetInstanceID()} | active={pose?.isActiveAndEnabled}");
      if (chartAsset == null) chartAsset = Chart.MakeSample();
      judged = new bool[chartAsset.events.Count];

      textScore.text = "Score: 0";
      textJudge.text = "";
      UpdateNextGestureText();
    }

    void Update()
    {
        // 0) 필수 참조/데이터 가드
        if (!conductor || !pose || chartAsset == null || chartAsset.events == null || chartAsset.events.Count == 0)
            return;

        // 모든 이벤트 처리 완료
        if (currentIndex >= chartAsset.events.Count)
        {
            textGesture.text = "All events done!";
            return;
        }

        // 1) 현재 이벤트/시간
        int now = conductor.NowMs;
        var ev  = chartAsset.events[currentIndex];

        // 다음 해야할 제스처 안내
        if (textGesture) textGesture.text = $"Next: {ev.gesture} @ {ev.timeMs / 1000f:0.0}s";

        // 2) 시간 차이
        int delta    = ev.timeMs - now;         // 음수면 이미 지나감
        int deltaAbs = Mathf.Abs(delta);

        // 3) 오버듀(지나침) → Miss 처리 (우선순위 1)
        const int overdueMs = 1200;             // 필요 시 600~1200 조절
        if (delta < -overdueMs && !judged[currentIndex])
        {
            judged[currentIndex] = true;
            if (textJudge) textJudge.text = "Miss (Overdue)";

            currentIndex++;                      // 인덱스 증가
            if (currentIndex >= chartAsset.events.Count) { textGesture.text = "All events done!"; }
            else UpdateNextGestureText();

            CancelInvoke(nameof(ClearJudge));
            Invoke(nameof(ClearJudge), 0.6f);
            return;                              // 같은 프레임에 더 처리하지 않음
        }

        // 4) 판정 허용창 (테스트는 넉넉하게 시작)
        const int judgeWindowMs = 1000;          // 먼저 넉넉히 → 나중에 줄이기
        if (deltaAbs <= judgeWindowMs && !judged[currentIndex])
        {
            var gNow = pose.CurrentGesture;
            var sim  = pose.CurrentSim;

            // ✨ 임계값을 넉넉히 시작(나중에 조여감)
            // JudgeParam이 너무 빡빡하다면 아래 fallback 사용:
            float poseThreshold = (judgeParam != null) ? judgeParam.window.poseThreshold : 0.60f;
            int   perfMs        = (judgeParam != null) ? judgeParam.window.perfectMs    : 120;
            int   goodMs        = (judgeParam != null) ? judgeParam.window.goodMs       : 220;

            JudgeResult jr;
            if (gNow == ev.gesture && sim >= poseThreshold)
            {
                // deltaAbs, sim을 이용해 판정
                // judgeParam이 있으면 그대로, 없으면 간단 룰 사용
                if (judgeParam != null)
                    jr = Judger.Get(deltaAbs, sim, judgeParam.window);
                else
                    jr = (deltaAbs <= perfMs) ? JudgeResult.Perfect :
                        (deltaAbs <= goodMs) ? JudgeResult.Good    : JudgeResult.Miss;
            }
            else
            {
                jr = JudgeResult.Miss;
            }

            int add = (jr == JudgeResult.Perfect) ? 100 : (jr == JudgeResult.Good ? 50 : 0);
            score += add;

            if (textScore) textScore.text = $"Score: {score}";
            if (textJudge) textJudge.text = jr.ToString();

            judged[currentIndex] = true;
            currentIndex++;

            if (currentIndex >= chartAsset.events.Count) { textGesture.text = "All events done!"; }
            else UpdateNextGestureText();

            CancelInvoke(nameof(ClearJudge));
            Invoke(nameof(ClearJudge), 0.6f);
            return;                               // 같은 프레임에 더 처리하지 않음
        }

        // 5) 아직 판정창에 안 들어왔거나, 이미 대기 중이면 아무것도 하지 않음
    }



    void ClearJudge() => textJudge.text = "";

    void UpdateNextGestureText()
    {
      if (currentIndex < chartAsset.events.Count)
      {
        var ev = chartAsset.events[currentIndex];
        textGesture.text = $"Next: {ev.gesture} @ {ev.timeMs / 1000f:0.0}s";
      }
      else
      {
        textGesture.text = "All events done!";
      }
    }
    
    void Awake()
    {
        if (!pose) pose = FindObjectOfType<PoseRuntime>();
        if (!conductor) conductor = FindObjectOfType<Conductor>();
        if (!textScore || !textJudge || !textGesture)
        {
            var tmps = FindObjectsOfType<TextMeshProUGUI>();
            foreach (var t in tmps)
            {
                if (!textScore   && t.name.Contains("Score"))   textScore   = t;
                if (!textJudge   && t.name.Contains("Judge"))   textJudge   = t;
                if (!textGesture && t.name.Contains("Gesture")) textGesture = t;
            }
        }
    }
  }
}
