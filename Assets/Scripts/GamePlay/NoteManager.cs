using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class NoteData
{
    public float beat;
    public int poseId;
}

[System.Serializable]
public class NoteChart
{
    public float bpm;
    public float offset;
    public List<NoteData> notes;
}

public class NoteManager : MonoBehaviour
{
    public GameObject notePrefab;

    // ✅ 노트가 매달릴 부모(캔버스 안의 빈 오브젝트)
    public Transform noteParent;

    public Transform laneStart;      // 시작(오른쪽)
    public Transform laneEnd;        // 히트라인 위치(왼쪽 세로선)
    public float travelTime = 6.0f;  // ← 더 길게/천천히 보이게 (예: 6~7 추천)
    public MusicClock clock;

    public Countdown countdown;

    [Header("화면 동시표시 제한")]
    [Range(1, 4)]
    public int maxVisibleNotes = 2;  // 화면에 보이는 노트 최대 개수

    private bool hasStarted = false;
    private NoteChart chart;
    private int spawnIndex = 0;
    private float beatToSec;

    void Start()
    {
        TextAsset file = Resources.Load<TextAsset>("notes_AmorFati");
        if (file == null) { Debug.LogError("notes_AmorFati.json 없음"); return; }

        chart = JsonUtility.FromJson<NoteChart>(file.text);
        if (chart == null) { Debug.LogError("노트 차트 파싱 실패"); return; }

        beatToSec = 60f / chart.bpm;
    }

    void Update()
    {
        if (chart == null || clock == null) return;
        if (countdown == null || !countdown.IsStarted) return;

        if (!hasStarted)
        {
            Debug.Log("▶ 노트 생성 시작 (Countdown START 후)");
            hasStarted = true;
        }

        float songTime = clock.SongTime;

        // 화면에 '보이는' 노트 수가 maxVisibleNotes 이상이면 스폰 중단
        if (GetVisibleNoteCount(songTime) >= maxVisibleNotes)
            return;

        // 노트 생성 루프
        while (spawnIndex < chart.notes.Count)
        {
            var n = chart.notes[spawnIndex];
            float hitTime = chart.offset + n.beat * beatToSec;

            // 스폰 타이밍: 히트에 딱 맞게 도착하도록 travelTime 이전에 생성
            if (hitTime - travelTime <= songTime)
            {
                SpawnNote(n.poseId, hitTime);
                spawnIndex++;

                // 스폰하고 나서도 '보이는 노트'가 2개 넘으면 멈춤
                if (GetVisibleNoteCount(songTime) >= maxVisibleNotes)
                    break;
            }
            else break;
        }
    }

    // ✅ 이 함수가 빠져서 CS0103 에러가 난 거야
    int GetVisibleNoteCount(float now)
    {
        var notes = Object.FindObjectsByType<NoteObject>(FindObjectsSortMode.None);
        int count = 0;
        foreach (var n in notes)
        {
            // appearLeadTime 안에 진입한 노트만 '보인다고' 간주
            if (n.HitTime - now <= n.appearLeadTime)
                count++;
        }
        return count;
    }

    void SpawnNote(int poseId, float hitTime)
    {
        if (notePrefab == null || laneStart == null || laneEnd == null || clock == null)
        {
            Debug.LogError("NoteManager: 필드 미설정");
            return;
        }

        // ✅ noteParent가 있으면 그 아래에 생성 → Canvas 안으로 들어감
        GameObject obj;
        if (noteParent != null)
        {
            obj = Instantiate(notePrefab, noteParent);

            // UI(RectTransform)끼리라면 anchoredPosition 맞추기
            RectTransform rt      = obj.GetComponent<RectTransform>();
            RectTransform startRT = laneStart.GetComponent<RectTransform>();

            if (rt != null && startRT != null)
            {
                rt.anchoredPosition = startRT.anchoredPosition;
            }
            else
            {
                // 혹시 RectTransform이 아니면 그냥 월드 좌표 사용
                obj.transform.position = laneStart.position;
            }
        }
        else
        {
            // 부모를 안 넣었으면 원래처럼 그냥 월드에 생성
            obj = Instantiate(notePrefab, laneStart.position, Quaternion.identity);
        }

        var note = obj.GetComponent<NoteObject>();
        if (note == null)
        {
            Debug.LogError("notePrefab에 NoteObject 없음");
            return;
        }

        // 이동 계산은 여전히 월드 좌표 기준
        note.Init(laneStart.position, laneEnd.position, hitTime, travelTime, clock, poseId);
    }
}
