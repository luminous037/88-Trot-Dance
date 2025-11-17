using System;
using UnityEngine;

// Unity 6 / Sentis 2.x
using Unity.InferenceEngine;    // ModelAsset, Model, ModelLoader, BackendType, Worker, Tensor<T>, TensorShape, TextureConverter
using TMPro;

namespace ParkinDance.Pose
{
    public enum Gesture { None, RIGHT_HAND_UP, LEFT_HAND_UP }

    public class PoseRuntime : MonoBehaviour
    {
        [Header("Model (drag imported .onnx ModelAsset here)")]
        public ModelAsset bodyModelAsset;          // ONNX 임포트로 생성된 ModelAsset

        [Header("Camera")]
        public int camWidth = 1280, camHeight = 720, camFPS = 30;

        [Header("Judge / Debug")]
        [Tooltip("BlazePose가 y를 아래로 갈수록 키우면 false (일반 이미지 좌표). 위로 갈수록 키우면 true.")]
        public bool yUpMeansSmaller = false;

        [Tooltip("visibility(가시도) 임계 체크 무시할지 여부")]
        public bool ignoreScore = true;

        [Range(0f, 1f)] public float rightVisMin = 0.3f;
        [Range(0f, 1f)] public float leftVisMin  = 0.3f;

        [Header("Rule-based tolerance")]
        [Tooltip("위/아래를 판정할 때 필요한 최소 높이 차이 (정규화 좌표 기준, 0~1 사이)")]
        public float verticalMargin = 0.02f;

        [Header("Optional HUD (TMP)")]
        public TextMeshProUGUI hud;               // 없으면 이름 "PoseHUD" 자동 탐색

        // Runtime
        public WebCamTexture Cam => cam;  // 미리보기에서 재사용

        private WebCamTexture cam;
        private Texture2D inputTex;               // 256x256 RGB
        private Color32[] camBuffer;

        private Model  runtimeModel;
        private Worker worker;

        public Gesture CurrentGesture { get; private set; } = Gesture.None;
        public float   CurrentSim     { get; private set; } = 0f;

        // 상태/HUD
        int   _lastLen = -1;
        float _lastLogT;
        float _lastUpdateMs;

        void Start()
        {
            Application.runInBackground = true;

            // 0) 카메라
            cam = new WebCamTexture(camWidth, camHeight, camFPS);
            cam.Play();

            inputTex = new Texture2D(256, 256, TextureFormat.RGB24, false);

            // 1) 모델
            if (bodyModelAsset == null)
            {
                Debug.LogError("[PoseRuntime] Body ModelAsset is NULL.");
                enabled = false;
                return;
            }

            try
            {
                runtimeModel = ModelLoader.Load(bodyModelAsset);
            }
            catch (Exception e)
            {
                Debug.LogError($"[PoseRuntime] Model load failed: {e.Message}");
                enabled = false;
                return;
            }

            // 2) 워커
            try
            {
                worker = new Worker(runtimeModel, BackendType.GPUCompute);
            }
            catch
            {
                Debug.LogWarning("[PoseRuntime] GPUCompute not available. Fallback CPU.");
                worker = new Worker(runtimeModel, BackendType.CPU);
            }

            if (!hud)
                hud = GameObject.Find("PoseHUD")?.GetComponent<TextMeshProUGUI>();

            UpdateHUD("Init", 0, "—", "—");
        }

        void Update()
        {
            string status = "";
            if (worker == null) status = "NoWorker";
            else if (bodyModelAsset == null) status = "NoModelAsset";

            // 카메라가 열렸는지만 확인(프레임 고착 방지: didUpdateThisFrame에 의존 X)
            bool camReady = (cam != null && cam.isPlaying && cam.width > 16 && cam.height > 16);
            if (!camReady)
            {
                UpdateHUD("CamNotReady", _lastLen, "None", "0.00");
                return;
            }

            // A) 새 프레임이면 복사, 아니면 직전 inputTex로 계속 추론
            if (camBuffer == null || camBuffer.Length != cam.width * cam.height)
                camBuffer = new Color32[cam.width * cam.height];

            if (cam.didUpdateThisFrame)
            {
                cam.GetPixels32(camBuffer);
                float sx = (float)cam.width / 256f;
                float sy = (float)cam.height / 256f;

                for (int y = 0; y < 256; y++)
                {
                    for (int x = 0; x < 256; x++)
                    {
                        int cx = Mathf.FloorToInt(x * sx);
                        int cy = Mathf.FloorToInt(y * sy);
                        var c  = camBuffer[cy * cam.width + cx];
                        inputTex.SetPixel(x, 255 - y, new Color(c.r / 255f, c.g / 255f, c.b / 255f));
                    }
                }
                inputTex.Apply(false);
            }

            // B) Texture → Tensor 변환 & 추론
            var nchwShape = new TensorShape(1, 3, 256, 256);
            using var nchwGpu = new Tensor<float>(nchwShape);
            TextureConverter.ToTensor(inputTex, nchwGpu);

            using var nchwCpu = nchwGpu.ReadbackAndClone() as Tensor<float>;
            var nhwcShape     = new TensorShape(1, 256, 256, 3);
            using var nhwcCpu = new Tensor<float>(nhwcShape);

            // NCHW → NHWC
            for (int y = 0; y < 256; y++)
            {
                for (int x = 0; x < 256; x++)
                {
                    for (int c = 0; c < 3; c++)
                    {
                        int src = ((0 * 3 + c) * 256 + y) * 256 + x;  // (n=0,c,y,x)
                        int dst = ((0 * 256 + y) * 256 + x) * 3 + c;  // (n=0,y,x,c)
                        nhwcCpu[dst] = nchwCpu[src];
                    }
                }
            }

            worker.Schedule(nhwcCpu);

            using var output = worker.PeekOutput() as Tensor<float>;
            if (output == null)
            {
                UpdateHUD("NoOutput", 0, CurrentGesture.ToString(), CurrentSim.ToString("F2"));
                return;
            }

            float[] data = output.DownloadToArray();
            _lastLen = data.Length;

            if (Time.time - _lastLogT > 1f)
            {
                _lastLogT = Time.time;
                Debug.Log($"[PoseRuntime] Output len={data.Length}");
            }

            if (data.Length == 0)
            {
                UpdateHUD("EmptyOutput", 0, CurrentGesture.ToString(), CurrentSim.ToString("F2"));
                return;
            }

            // ================== C) 랜드마크 파싱 & 규칙 기반 제스처 판정 ==================

            int K        = 33;
            int stride   = data.Length / K;   // 보통 6 (x,y,z,...,visibility)
            int yIndex   = 1;
            int visIndex = stride - 1;

            // 관절값 꺼내는 헬퍼
            float GetY(int lm)
            {
                int idx = lm * stride + yIndex;
                return (idx >= 0 && idx < data.Length) ? data[idx] : 0f;
            }
            float GetVis(int lm)
            {
                int idx = lm * stride + visIndex;
                return (idx >= 0 && idx < data.Length) ? data[idx] : 1f;
            }

            // y 방향 정규화:
            // - yUpMeansSmaller == false (이미지 좌표, 아래로 갈수록 커짐) → canonicalY = -y
            // - yUpMeansSmaller == true  (위로 갈수록 커짐)              → canonicalY =  y
            float CanonicalY(float y)
            {
                return yUpMeansSmaller ? y : -y;
            }

            bool AboveWithMargin(float a, float b)
            {
                // a가 b보다 위에 있는가? (여유 margin 포함)
                return CanonicalY(a) >= CanonicalY(b) + verticalMargin;
            }

            bool BelowWithMargin(float a, float b)
            {
                // a가 b보다 아래에 있는가? (여유 margin 포함)
                return CanonicalY(a) <= CanonicalY(b) - verticalMargin;
            }

            // 1) 필요한 관절 y좌표 & visibility (BlazePose 인덱스)
            // left_shoulder=11, right_shoulder=12, left_elbow=13, right_elbow=14, left_wrist=15, right_wrist=16
            float lShoulderY = GetY(11);
            float rShoulderY = GetY(12);
            float lElbowY    = GetY(13);
            float rElbowY    = GetY(14);
            float lWristY    = GetY(15);
            float rWristY    = GetY(16);

            float lShoulderVis = GetVis(11);
            float rShoulderVis = GetVis(12);
            float lElbowVis    = GetVis(13);
            float rElbowVis    = GetVis(14);
            float lWristVis    = GetVis(15);
            float rWristVis    = GetVis(16);

            // 2) visibility 조건 (팔 전체가 대략 보일 때만 true)
            bool visOkLeftArm =
                ignoreScore ||
                (lShoulderVis >= leftVisMin &&
                 lElbowVis    >= leftVisMin &&
                 lWristVis    >= leftVisMin);

            bool visOkRightArm =
                ignoreScore ||
                (rShoulderVis >= rightVisMin &&
                 rElbowVis    >= rightVisMin &&
                 rWristVis    >= rightVisMin);

            // 3) 규칙 구현 (위/아래 관계 + margin 사용)

            // 왼팔 올림 조건:
            // 왼손목 ↑ 왼팔꿈치, 왼팔꿈치 ↑ 왼어깨,
            // 오른팔꿈치 ↓ 오른어깨, 오른손목 ↓ 오른팔꿈치
            bool leftUpCond =
                visOkLeftArm && visOkRightArm &&
                AboveWithMargin(lWristY,   lElbowY)    &&
                AboveWithMargin(lElbowY,   lShoulderY) &&
                BelowWithMargin(rElbowY,   rShoulderY) &&
                BelowWithMargin(rWristY,   rElbowY);

            // 오른팔 올림 조건:
            // 오른손목 ↑ 오른팔꿈치, 오른팔꿈치 ↑ 오른어깨,
            // 왼팔꿈치 ↓ 왼어깨, 왼손목 ↓ 왼팔꿈치
            bool rightUpCond =
                visOkLeftArm && visOkRightArm &&
                AboveWithMargin(rWristY,   rElbowY)    &&
                AboveWithMargin(rElbowY,   rShoulderY) &&
                BelowWithMargin(lElbowY,   lShoulderY) &&
                BelowWithMargin(lWristY,   lElbowY);

            // 가만히(양팔 내림) 조건:
            // 왼어깨 ↑ 왼팔꿈치 ↑ 왼손목, 오른어깨 ↑ 오른팔꿈치 ↑ 오른손목
            bool idleCond =
                visOkLeftArm && visOkRightArm &&
                AboveWithMargin(lShoulderY, lElbowY)  &&
                AboveWithMargin(lElbowY,    lWristY)  &&
                AboveWithMargin(rShoulderY, rElbowY)  &&
                AboveWithMargin(rElbowY,    rWristY);

            // 4) 최종 제스처 결정 (우선순위: 왼팔 올림 → 오른팔 올림 → 가만히)
            Gesture newGesture = Gesture.None;
            float   newSim     = 0f;

            if (leftUpCond && !rightUpCond)
            {
                newGesture = Gesture.LEFT_HAND_UP;
                newSim     = 1.0f;
            }
            else if (rightUpCond && !leftUpCond)
            {
                newGesture = Gesture.RIGHT_HAND_UP;
                newSim     = 1.0f;
            }
            else if (idleCond)
            {
                newGesture = Gesture.None;   // "가만히" 상태
                newSim     = 0.0f;
            }
            else
            {
                // 어떤 규칙에도 확실히 안 맞는 애매한 자세 → 일단 None
                newGesture = Gesture.None;
                newSim     = 0.0f;
            }

            CurrentGesture = newGesture;
            CurrentSim     = newSim;

            _lastUpdateMs = Time.time * 1000f;
            UpdateHUD(string.IsNullOrEmpty(status) ? "OK" : status,
                      data.Length,
                      CurrentGesture.ToString(),
                      CurrentSim.ToString("F2"));
        }

        // ===== Helpers =====
        private void UpdateHUD(string status, int outLen, string gest, string sim)
        {
            if (!hud)
                hud = GameObject.Find("PoseHUD")?.GetComponent<TextMeshProUGUI>();

            string s = $"[{(string.IsNullOrEmpty(status) ? "OK" : status)}] Out={outLen} | Gesture={gest} | Sim={sim}";
            if (hud) hud.text = s;
            else Debug.Log($"[PoseRuntime/HUD] {s}");
        }

        void OnDestroy()
        {
            worker?.Dispose();
            cam?.Stop();
        }
    }
}
