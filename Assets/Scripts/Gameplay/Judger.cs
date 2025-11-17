using UnityEngine;

namespace ParkinDance.Gameplay {
  public enum JudgeResult { None, Perfect, Good, Miss }

  [System.Serializable]
  public struct JudgeWindow {
    public int perfectMs;  // |Δt| <= perfect
    public int goodMs;     // |Δt| <= good
    public float poseThreshold; // sim >= 이 값 (0~1)
  }

  [CreateAssetMenu(menuName="ParkinDance/JudgeParam", fileName="Judge_Relax")]
  public class JudgeParam : ScriptableObject {
    public JudgeWindow window = new JudgeWindow {
      perfectMs = 100, goodMs = 180, poseThreshold = 0.70f
    };
  }

  public static class Judger {
    public static JudgeResult Get(int deltaMsAbs, float sim, JudgeWindow w) {
      if (sim < w.poseThreshold) return JudgeResult.Miss;
      if (deltaMsAbs <= w.perfectMs) return JudgeResult.Perfect;
      if (deltaMsAbs <= w.goodMs)    return JudgeResult.Good;
      return JudgeResult.Miss;
    }
  }
}
