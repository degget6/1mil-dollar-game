using UnityEngine;

namespace Night
{
    // Simple blocks and streets, used by tests and until the real city grid exists.
    public static class TestMap
    {
        public static CityMap Make()
        {
            var m = new CityMap(500, 500, new Vector2(-125, -125)) { Spawn = Vector2.zero };
            m.Stamp(Vector2.zero, new Vector2(250, 250), 0, CityMap.Blocked | CityMap.Tall); m.Stamp(Vector2.zero, new Vector2(240, 240), 0, 0, CityMap.Blocked | CityMap.Tall);
            for (int x = -2; x <= 2; x++) for (int z = -2; z <= 2; z++) if (x != 0 || z != 0) m.Stamp(new Vector2(x * 44, z * 44), new Vector2(30, 30), 0, CityMap.Blocked | CityMap.Tall);
            for (int x = -2; x <= 2; x++) for (int z = -2; z <= 2; z++) m.Places.Add(new Vector2(x * 44 + 22, z * 44 + 22));
            return m;
        }
    }
}
