using System;
using UnityEngine;
using Unity.InferenceEngine;
using TMPro;

namespace ParkinDance.Pose
{
    public enum Gesture { None, LEFT_HAND_UP, RIGHT_HAND_UP }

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

        private const int YOLO_SIZE = 640;

        private const int LS = 5, RS = 6, LE = 7, RE = 8, LW = 9, RW = 10;

        // smoothing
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

            // --- Resize webcam to 640 ---
            RenderTexture rt = RenderTexture.GetTemporary(YOLO_SIZE, YOLO_SIZE, 0);
            Graphics.Blit(cam, rt);
            RenderTexture.active = rt;
            inputTex.ReadPixels(new Rect(0, 0, YOLO_SIZE, YOLO_SIZE), 0, 0);
            inputTex.Apply();
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(rt);

            // --- Convert to tensor ---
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

            // ===== BEST DETECTION =====
            int best = -1;
            float bestConf = 0;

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

            // ===== KEYPOINTS =====
            Vector2[] kp = new Vector2[17];

            for (int k = 0; k < 17; k++)
            {
                int baseC = 5 + k * 3;
                float x = data[best + baseC * count];
                float y = data[best + (baseC + 1) * count];

                kp[k] = new Vector2(x / YOLO_SIZE, y / YOLO_SIZE);
            }

            Vector2 Ls = kp[LS], Rs = kp[RS], Le = kp[LE], Re = kp[RE];
            Vector2 Lw = kp[LW], Rw = kp[RW];

            // ========= Upper-arm length =========
            float upperL = Vector2.Distance(Ls, Le);
            float upperR = Vector2.Distance(Rs, Re);

            if (upperL < 1e-6f) upperL = 1e-6f;
            if (upperR < 1e-6f) upperR = 1e-6f;

            // ========= Height score =========
            // Shoulder.y ↓ when lifted → so (shoulderY - wristY) / upperArm
            float hL = (Ls.y - Lw.y) / upperL;
            float hR = (Rs.y - Rw.y) / upperR;

            // ========= Smoothing =========
            sm_hL = Mathf.Lerp(sm_hL, hL, SMOOTH);
            sm_hR = Mathf.Lerp(sm_hR, hR, SMOOTH);

            // ========= Wrist invisible check =========
            bool leftInvisible  = (Lw.y > 0.95f);
            bool rightInvisible = (Rw.y > 0.95f);

            // ========= Gesture Decision =========
            Gesture newGest = Gesture.None;
            float sim = 0f;

            bool leftUp  = (sm_hL >= 0.55f && sm_hR < 0.20f);
            bool rightUp = (sm_hR >= 0.55f && sm_hL < 0.20f);

            bool nonePosture =
                (sm_hL < 0.30f && sm_hR < 0.30f) ||
                (leftInvisible && rightInvisible);

            if (nonePosture)
            {
                newGest = Gesture.None;
                sim = 0f;
            }
            else if (leftUp)
            {
                newGest = Gesture.LEFT_HAND_UP;
                sim = Mathf.Clamp01(sm_hL / 1.2f);
            }
            else if (rightUp)
            {
                newGest = Gesture.RIGHT_HAND_UP;
                sim = Mathf.Clamp01(sm_hR / 1.2f);
            }
            else
            {
                newGest = Gesture.None;
                sim = 0f;
            }

            CurrentGesture = newGest;
            CurrentSim = sim;

            // ========= Debug log =========
            debugT += Time.deltaTime;
            if (debugT >= 1f)
            {
                debugT = 0f;
                Debug.Log(
                    $"[YOLO-Pose]" +
                    $"\nGesture={newGest}, Sim={sim:F2}" +
                    $"\nhL={sm_hL:F3}, hR={sm_hR:F3}" +
                    $"\nupperL={upperL:F3}, upperR={upperR:F3}" +
                    $"\nLs=({Ls.x:F2},{Ls.y:F2}) Rs=({Rs.x:F2},{Rs.y:F2})" +
                    $"\nLw=({Lw.x:F2},{Lw.y:F2}) Rw=({Rw.x:F2},{Rw.y:F2})" +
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
