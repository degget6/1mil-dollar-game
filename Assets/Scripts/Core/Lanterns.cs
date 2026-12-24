using UnityEngine;

namespace Night
{
    // The street heaters of the winter square: big lanterns with a fire inside. The generator of the city puts their posts here, the game lights them and puts them out.
    public static class Lanterns
    {
        public const float Warm = 9, Post = 0.45f; // how far the light of a burning one reaches, half the width of the post
        public const int First = 3; // so many from the start of the list burn when she arrives
        public static readonly Vector2[] At =
        {
            new Vector2(-6, -112), new Vector2(7, -76), new Vector2(-7, -44), // the way in
            new Vector2(-34, -28), new Vector2(34, -28), new Vector2(-34, 32), new Vector2(34, 32), new Vector2(6, 62), // the square with the big tree and the way north
            new Vector2(-70, 0), new Vector2(-122, 32), new Vector2(-122, -32), // ice rink
            new Vector2(70, 0), new Vector2(122, 32), new Vector2(122, -32), // fair
            new Vector2(-94, 88), new Vector2(92, 86), new Vector2(-92, -90), new Vector2(92, -90), // slide, town hall, snowmen, gingerbread
            new Vector2(-7, 92), new Vector2(-20, 118), new Vector2(20, 118), // the gate
            new Vector2(-38, -124), new Vector2(38, -124),
        };
    }
}
