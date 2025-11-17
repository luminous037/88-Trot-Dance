using System;
using System.Collections.Generic;
using UnityEngine;
using ParkinDance.Pose;

namespace ParkinDance.Gameplay {
  [Serializable]
  public class ChartEvent {
    public int timeMs;         // 이 시간에
    public Gesture gesture;    // 이 제스처를 요구
  }

  [CreateAssetMenu(menuName="ParkinDance/Chart", fileName="SampleChart")]
  public class Chart : ScriptableObject {
    public List<ChartEvent> events = new();

    // 에디터에서 만들기 귀찮으면 런타임에 임시 생성용:
    public static Chart MakeSample() {
      var c = ScriptableObject.CreateInstance<Chart>();
      c.events.Add(new ChartEvent{ timeMs=5000, gesture=Gesture.RIGHT_HAND_UP });
      c.events.Add(new ChartEvent{ timeMs=7000, gesture=Gesture.LEFT_HAND_UP  });
      c.events.Add(new ChartEvent{ timeMs=9000, gesture=Gesture.RIGHT_HAND_UP });
      return c;
    }
  }
}
