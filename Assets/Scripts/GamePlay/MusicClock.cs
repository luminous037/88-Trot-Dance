using UnityEngine;

public class MusicClock : MonoBehaviour
{
    public AudioSource music;
    private double startDspTime;

    public float SongTime => (float)(AudioSettings.dspTime - startDspTime);

    void Start()
    {
        startDspTime = AudioSettings.dspTime + 0.2f;
        music.PlayScheduled(startDspTime);
    }
}
