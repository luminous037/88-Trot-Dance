using UnityEngine;

namespace ParkinDance.Core {
    public class Conductor : MonoBehaviour {
        public AudioSource audioSrc;   // (없으면 null이어도 됨)
        public int offsetMs = 0;

        private double startRealtime;

        void Awake() {
            // 게임이 실행된 시점의 절대 시간 기록
            startRealtime = Time.realtimeSinceStartupAsDouble;
        }

        public int NowMs {
            get {
                // 오디오Source가 연결되어 있으면 그 시간 기준, 없으면 절대시간
                if (audioSrc != null && audioSrc.clip != null && audioSrc.isPlaying) {
                    return Mathf.FloorToInt(audioSrc.time * 1000f) + offsetMs;
                } else {
                    double elapsed = Time.realtimeSinceStartupAsDouble - startRealtime;
                    return Mathf.FloorToInt((float)(elapsed * 1000.0)) + offsetMs;
                }
            }
        }
    }
}
