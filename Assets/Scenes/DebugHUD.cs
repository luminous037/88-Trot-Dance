using UnityEngine;
using TMPro;
using ParkinDance.Core;
using ParkinDance.Pose;

public class DebugHUD : MonoBehaviour
{
    [Header("Refs (미지정 시 자동 탐색)")]
    public Conductor conductor;
    public PoseRuntime pose;
    public TextMeshProUGUI label;   // Text_Debug 할당 권장

    int _poseId = -1;
    float _nextLog;

    void Awake()
    {
        // 라벨 자동 찾기 (이름 우선)
        if (!label)
        {
            var go = GameObject.Find("Text_Debug");
            if (go) label = go.GetComponent<TextMeshProUGUI>();
        }
        if (!label)
        {
            // 씬 내 어떤 TMP라도 하나 가져오기 (최후의 보루)
            label = FindObjectOfType<TextMeshProUGUI>();
        }

        // 참조 자동 연결
        if (!pose)      pose = FindObjectOfType<PoseRuntime>(includeInactive: false);
        if (!conductor) conductor = FindObjectOfType<Conductor>(includeInactive: false);

        _poseId = pose ? pose.GetInstanceID() : -1;

        Debug.Log($"[DebugHUD] label={(label?label.name:"<null>")} | poseId={_poseId} | conductor={(conductor?conductor.name:"<null>")}");
    }

    void Update()
    {
        string gest  = (pose != null) ? pose.CurrentGesture.ToString() : "N/A";
        string sim   = (pose != null) ? pose.CurrentSim.ToString("F2") : "N/A";

        // 기존의 NowMs 제거
        string txt = $"Gesture={gest} | Sim={sim}";

        if (label) label.text = txt;
        else Debug.Log($"[DebugHUD/Fallback] {txt}");
    }
}
