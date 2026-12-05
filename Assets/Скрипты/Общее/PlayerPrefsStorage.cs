using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class PlayerPrefsProgressStorage : IProgressStorage
    {
        public const string UnlockedFragmentsKey = "epilogue_unlocked_fragments";

        public int LoadUnlockedFragments()
        {
            return Mathf.Max(0, PlayerPrefs.GetInt(UnlockedFragmentsKey, 0));
        }

        public void SaveUnlockedFragments(int count)
        {
            PlayerPrefs.SetInt(UnlockedFragmentsKey, Mathf.Max(0, count));
            PlayerPrefs.Save();
        }
    }

    public sealed class PlayerPrefsOptionsStorage : IOptionsStorage
    {
        public bool TryLoadFloat(string key, out float value)
        {
            if (PlayerPrefs.HasKey(key))
            {
                value = PlayerPrefs.GetFloat(key);
                return true;
            }
            value = 0f;
            return false;
        }

        public void SaveFloat(string key, float value)
        {
            PlayerPrefs.SetFloat(key, value);
            PlayerPrefs.Save();
        }
    }
}
