using System.Collections.Generic;
using UnityEngine;

public class MusicLoader
{
    public List<MusicInfo> LoadAll()
    {
        List<MusicInfo> list = new List<MusicInfo>();

        Sprite[] sprites = Resources.LoadAll<Sprite>("Thumbnail");

        foreach (var s in sprites)
        {
            MusicInfo info = new MusicInfo();
            info.Title = s.name;
            info.Thumbnail = s;

            list.Add(info);
        }

        return list;
    }
}
