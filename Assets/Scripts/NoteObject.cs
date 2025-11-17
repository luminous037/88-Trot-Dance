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
    public float appearLeadTime = 1.2f;
    [Tooltip("히트 후 몇 초 뒤에 안전 정리( judgeWindow보다 살짝 큼 )")]
    public float cleanupAfterHit = 0.4f;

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
            spriteRenderer.enabled = false; // 초기엔 숨김
            spriteRenderer.sortingLayerName = "Notes"; // 히트라인 위/아래 정렬용
            spriteRenderer.sortingOrder = 0;
        }
    }

    public void Init(Vector3 start, Vector3 end, float hit, float travel, MusicClock clk, int pose)
    {
        startPos = start;
        endPos   = end;
        hitTime  = hit;
        travelTime = travel;
        clock    = clk;
        poseId   = pose;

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

        float t = Mathf.Clamp01(1f - (remain / travelTime));
        transform.position = Vector3.Lerp(startPos, endPos, t);

        if (spriteRenderer != null)
            spriteRenderer.enabled = (remain <= appearLeadTime);

        if (remain < -cleanupAfterHit)
            Destroy(gameObject);
    }
}
