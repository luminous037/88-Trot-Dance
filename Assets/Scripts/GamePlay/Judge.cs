using UnityEngine;
using TMPro;

public class Judge : MonoBehaviour
{
    public MusicClock clock;
    public Countdown countdown;

    public float perfectWindow = 0.1f;
    public float goodWindow    = 0.2f;
    public float judgeWindow   = 0.3f;

    public TextMeshProUGUI judgeText;
    public float textShowTime = 0.5f;
    private float textTimer = 0f;

    void Update()
    {
        if (countdown == null || !countdown.IsStarted)
            return;

        if (Input.GetKeyDown(KeyCode.Space))
        {
            JudgeHit();
        }

        AutoMiss();
        UpdateJudgeText();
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
            ShowText("PERFECT");
            Destroy(target.gameObject);
        }
        else if (bestDiff <= goodWindow)
        {
            Debug.Log($"GOOD ({bestDiff:0.000}s)");
            ShowText("GOOD");
            Destroy(target.gameObject);
        }
        else
        {
            Debug.Log($"MISS (bad timing, {bestDiff:0.000}s)");
            ShowText("MISS");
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
                ShowText("MISS");
                Destroy(n.gameObject);
            }
        }
    }

    void ShowText(string msg)
    {
        if (judgeText == null) return;
        judgeText.text = msg;
        textTimer = textShowTime;
    }

    void UpdateJudgeText()
    {
        if (judgeText == null) return;
        if (textTimer > 0f)
        {
            textTimer -= Time.deltaTime;
            if (textTimer <= 0f)
            {
                judgeText.text = "";
            }
        }
    }
}
