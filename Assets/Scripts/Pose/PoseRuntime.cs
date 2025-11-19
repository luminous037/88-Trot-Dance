using System;
using UnityEngine;
using Unity.InferenceEngine;
using TMPro;

namespace ParkinDance.Pose
{
    public enum Gesture {
        None,
        LEFT_HAND_UP,
        RIGHT_HAND_UP,
        CLAP,
        AJA
    }


    public class PoseRuntime : MonoBehaviour
    {
        [Header("YOLO Model")]
        public ModelAsset yoloModel;

        [Header("Camera")]
        public int camWidth = 1280;
        public int camHeight = 720;
        public int camFPS = 30;

        [Header("HUD")]
        public TextMeshProUGUI hud;

        public WebCamTexture Cam => cam;
        private WebCamTexture cam;

        private Texture2D inputTex;
        private Model model;
        private Worker worker;

        private float prevWidth = -1f;
        private const int YOLO_SIZE = 640;

        private const int LS = 5, RS = 6, LE = 7, RE = 8, LW = 9, RW = 10;

        float sm_hL = 0, sm_hR = 0;
        const float SMOOTH = 0.25f;

        public Gesture CurrentGesture { get; private set; } = Gesture.None;
        public float CurrentSim { get; private set; } = 0;

        float debugT = 0;


        void Start()
        {
            cam = new WebCamTexture(camWidth, camHeight, camFPS);
            cam.Play();

            inputTex = new Texture2D(YOLO_SIZE, YOLO_SIZE, TextureFormat.RGB24, false);

            model = ModelLoader.Load(yoloModel);

            try { worker = new Worker(model, BackendType.GPUCompute); }
            catch { worker = new Worker(model, BackendType.CPU); }

            if (!hud)
                hud = GameObject.Find("PoseHUD")?.GetComponent<TextMeshProUGUI>();
        }


        void Update()
        {
            if (!cam.isPlaying) return;

            // -------------------------------------------------
            //  A) Webcam → 640 input
            // -------------------------------------------------
            RenderTexture rt = RenderTexture.GetTemporary(YOLO_SIZE, YOLO_SIZE, 0);
            Graphics.Blit(cam, rt);
            RenderTexture.active = rt;
            inputTex.ReadPixels(new Rect(0, 0, YOLO_SIZE, YOLO_SIZE), 0, 0);
            inputTex.Apply();
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(rt);

            // -------------------------------------------------
            //  B) Tensor conversion
            // -------------------------------------------------
            var shape = new TensorShape(1, 3, YOLO_SIZE, YOLO_SIZE);
            using var input = new Tensor<float>(shape);
            TextureConverter.ToTensor(inputTex, input);

            worker.Schedule(input);

            using var output = worker.PeekOutput() as Tensor<float>;
            if (output == null)
            {
                UpdateHUD("NoOutput", Gesture.None, 0);
                return;
            }

            float[] data = output.DownloadToArray();
            int channels = 56;
            int count = data.Length / channels;


            // -------------------------------------------------
            //  C) Find best detection
            // -------------------------------------------------
            int best = -1;
            float bestConf = 0f;

            for (int i = 0; i < count; ++i)
            {
                float c = data[i + 4 * count];
                if (c > bestConf)
                {
                    bestConf = c;
                    best = i;
                }
            }

            if (best < 0 || bestConf < 0.3f)
            {
                CurrentGesture = Gesture.None;
                CurrentSim = 0;
                UpdateHUD("NoPerson", Gesture.None, 0);
                return;
            }


            // -------------------------------------------------
            //  D) Parse 17 keypoints
            // -------------------------------------------------
            Vector2[] kp = new Vector2[17];

            for (int k = 0; k < 17; k++)
            {
                int baseC = 5 + k * 3;
                float x = data[best + baseC * count];
                float y = data[best + (baseC + 1) * count];

                kp[k] = new Vector2(x / YOLO_SIZE, y / YOLO_SIZE);
            }

            Vector2 Ls = kp[LS], Rs = kp[RS];
            Vector2 Le = kp[LE], Re = kp[RE];
            Vector2 Lw = kp[LW], Rw = kp[RW];


            // -------------------------------------------------
            //  E) Arm-length normalization
            // -------------------------------------------------
            float upperL = Vector2.Distance(Ls, Le);
            float upperR = Vector2.Distance(Rs, Re);

            if (upperL < 1e-6f) upperL = 1e-6f;
            if (upperR < 1e-6f) upperR = 1e-6f;

            float hL = (Ls.y - Lw.y) / upperL;
            float hR = (Rs.y - Rw.y) / upperR;

            sm_hL = Mathf.Lerp(sm_hL, hL, SMOOTH);
            sm_hR = Mathf.Lerp(sm_hR, hR, SMOOTH);


            // -------------------------------------------------
            //  F) Real invisible check
            // -------------------------------------------------
            bool leftInvisible =
                (Lw.x < 0.01f || Lw.x > 0.99f || Lw.y < 0.01f || Lw.y > 0.99f);

            bool rightInvisible =
                (Rw.x < 0.01f || Rw.x > 0.99f || Rw.y < 0.01f || Rw.y > 0.99f);


            // -------------------------------------------------
            //  G) Basic up/down gestures
            // -------------------------------------------------
            bool leftUp  = (sm_hL >= 0.70f && sm_hR <= -0.20f);
            bool rightUp = (sm_hR >= 0.70f && sm_hL <= -0.20f);

            float distLR = Vector2.Distance(Lw, Rw);
            float midX = (Ls.x + Rs.x) * 0.5f;

            bool nonePosture =
                (sm_hL < 0.25f && sm_hR < 0.25f) ||
                (leftInvisible && rightInvisible);


            // -------------------------------------------------
            //  H) ★ CLAP (폭 수축 기반 – 최종 안정 버전)
            // -------------------------------------------------
            // 두 손 높이 차이 (거의 같은 y좌표인지 체크)
            float diffY = Mathf.Abs(Lw.y - Rw.y);

            // CLAP 조건
            bool isClap =
                distLR < 0.12f &&      // 두 손이 거의 붙었을 때
                diffY < 0.06f &&       // 높이가 거의 같음
                Lw.y > 0.80f && Rw.y > 0.80f;   // YOLO 기준 '가슴 앞' 위치


            // -------------------------------------------------
            //  I) ★ AJA (어깨 정렬 기반 – 최종 안정 버전)
            // -------------------------------------------------
            bool isAja =
                Mathf.Abs(Lw.x - Ls.x) < 0.15f &&   
                Mathf.Abs(Rw.x - Rs.x) < 0.15f &&
                Mathf.Abs(Lw.y - Ls.y) < 0.15f &&
                Mathf.Abs(Rw.y - Rs.y) < 0.15f &&
                distLR > 0.18f && distLR < 0.40f &&
                !isClap;


            // -------------------------------------------------
            //  J) Final Gesture Select
            // -------------------------------------------------
            Gesture newGest;
            float sim = 0f;

            if (isClap)
            {
                newGest = Gesture.CLAP;
                sim = 1f;
            }
            else if (isAja)
            {
                newGest = Gesture.AJA;
                sim = 1f;
            }
            else if (!isClap && !isAja && leftUp)
            {
                newGest = Gesture.LEFT_HAND_UP;
                sim = Mathf.Clamp01((sm_hL - 0.70f) / 0.50f);
            }
            else if (!isClap && !isAja && rightUp)
            {
                newGest = Gesture.RIGHT_HAND_UP;
                sim = Mathf.Clamp01((sm_hR - 0.70f) / 0.50f);
            }
            else
            {
                newGest = Gesture.None;
                sim = 0f;
            }


            CurrentGesture = newGest;
            CurrentSim = sim;


            // -------------------------------------------------
            //  K) Debug Log
            // -------------------------------------------------
            debugT += Time.deltaTime;
            if (debugT >= 1f)
            {
                debugT = 0f;
                Debug.Log(
                    $"[YOLO-Pose]" +
                    $"\nGesture={newGest}, Sim={sim:F2}" +
                    $"\nhL={sm_hL:F3}, hR={sm_hR:F3}" +
                    $"\nLs=({Ls.x:F2},{Ls.y:F2}) Rs=({Rs.x:F2},{Rs.y:F2})" +
                    $"\nLw=({Lw.x:F2},{Lw.y:F2}) Rw=({Rw.x:F2},{Rw.y:F2})" +
                    $"\ndistLR={distLR:F3}" +
                    $"\nisClap={isClap}, isAja={isAja}" +
                    $"\nInvisible L={leftInvisible}, R={rightInvisible}"
                );
            }

            UpdateHUD("OK", newGest, sim);
        }



        void UpdateHUD(string stat, Gesture g, float sim)
        {
            if (!hud) return;
            hud.text = $"[{stat}] Gesture={g} | Sim={sim:F2}";
        }


        void OnDestroy()
        {
            worker?.Dispose();
            cam?.Stop();
        }
    }
}
