using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerProgression : MonoBehaviour
{
    [SerializeField, Min(1)] private int level = 1;
    [SerializeField, Min(0)] private int experience;
    [SerializeField, Min(1)] private int experiencePerLevel = 20;

    public void GainExperience(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        int threshold = Mathf.Max(1, experiencePerLevel);
        long totalExperience = (long)experience + amount;
        level = (int)Math.Min(int.MaxValue, level + totalExperience / threshold);
        experience = (int)(totalExperience % threshold);
    }
}
