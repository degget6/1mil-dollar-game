using System;
using UnityEngine;

namespace Night
{
    // The whole story, as short as the owner wants it: a child was stolen, the hero follows from city to city. Resources/story.json holds one line for every moment.
    [Serializable] public class Story
    {
        [Serializable] public class City { public string arrive, wake, fall, lost; } // coming to the city, its boss wakes, its boss falls, the night ends here
        public string menu, won; public City[] cities;

        static Story it; public static Story I => it ??= JsonUtility.FromJson<Story>(Resources.Load<TextAsset>("story").text);
        public City Of(int place) => cities[Mathf.Clamp(place, 0, cities.Length - 1)]; // by place: the five cities, then the detours
        public string End(Sim s) => s.LastStage && s.BossDead ? won : Of(s.Place).lost;
    }
}
