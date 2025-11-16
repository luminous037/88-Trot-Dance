using UnityEngine;

public class NoteObject : MonoBehaviour
{
    private Vector3 startPos;
    private Vector3 endPos;
    private float hitTime;
    private float travelTime;
    private MusicClock clock;
    private int poseId;

    public SpriteRenderer spriteRenderer;
    public Sprite[] poseSprites;

    [Header("표시/정리 타이밍")]
    [Tooltip("히트 몇 초 전부터 보일지")]
    public float appearLeadTime = 1.0f;
    [Tooltip("히트 후 최대 몇 초 뒤에 안전정리(오버플로 방지)")]
    public float cleanupAfterHit = 2.0f;   // judgeWindow(0.3s)보다 넉넉히 큼

    [Header("크기 조절")]
    [Range(0.1f, 2f)]
    public float scale = 0.6f;

    public float HitTime => hitTime;

    void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            spriteRenderer.color = Color.white;
            spriteRenderer.enabled = false;   // 초기 비표시
            // 정렬 우선순위(겹침 이슈 방지: Note는 아래로)
            spriteRenderer.sortingLayerName = "Default"; // 필요시 "Notes" 같은 새 레이어 만들어 써도 됨
            spriteRenderer.sortingOrder = 0;             // 히트라인보다 낮게 유지
        }
    }

    public void Init(Vector3 start, Vector3 end, float hit, float travel, MusicClock clk, int pose)
    {
        startPos = start;
        endPos = end;
        hitTime = hit;
        travelTime = travel;
        clock = clk;
        poseId = pose;

        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (poseSprites != null &&
            poseId >= 0 && poseId < poseSprites.Length &&
            spriteRenderer != null)
        {
            spriteRenderer.sprite = poseSprites[poseId];
        }

        transform.localScale = Vector3.one * Mathf.Max(0.01f, scale);
    }

    void Update()
    {
        if (clock == null) return;

        float now = clock.SongTime;
        float remain = hitTime - now;

        // 이동
        float t = Mathf.Clamp01(1f - (remain / travelTime));
        transform.position = Vector3.Lerp(startPos, endPos, t);

        // 보이는 타이밍: 히트 appearLeadTime 초 전부터 보이기
        if (spriteRenderer != null)
            spriteRenderer.enabled = (remain <= appearLeadTime);

        // 안전 정리(아~주 늦게, MISS 판정 이후에)
        if (remain < -cleanupAfterHit)
            Destroy(gameObject);
    }
}
