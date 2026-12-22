using UnityEngine;

namespace Night
{
    // The city without shops: their houses go, a place to sit appears instead. Call it right after a city scene is loaded; twice or in an old city it does nothing.
    public static class ShopHouses
    {
        public const string House = "Shop house ", Instead = "Shop rest "; // children of the city prefab, with the number of the shop after them
        public static void Hide()
        {
            foreach (var city in Object.FindObjectsByType<City.CityLight>(FindObjectsInactive.Exclude))
            {
                foreach (Transform t in city.transform) if (t.name.StartsWith(House)) t.gameObject.SetActive(false); else if (t.name.StartsWith(Instead)) t.gameObject.SetActive(true);
                city.Bare();
            }
        }
    }
}
