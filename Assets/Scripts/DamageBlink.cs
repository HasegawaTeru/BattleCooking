using UnityEngine;

internal sealed class DamageBlink
{
    private const double BlinkInterval = 0.08;
    private const double BlinkDuration = BlinkInterval * 6;

    private readonly SpriteRenderer[] sprites;
    private readonly float[] originalAlpha;
    private double? startedAt;

    public DamageBlink(SpriteRenderer[] sprites)
    {
        this.sprites = sprites;
        originalAlpha = new float[sprites.Length];
    }

    public void Start(double now)
    {
        if (!startedAt.HasValue)
        {
            for (int i = 0; i < sprites.Length; i++)
            {
                if (sprites[i] != null)
                {
                    originalAlpha[i] = sprites[i].color.a;
                }
            }
        }

        startedAt = now;
        SetHidden(true);
    }

    public void Update(double now)
    {
        if (!startedAt.HasValue)
        {
            return;
        }

        double elapsed = now - startedAt.Value;
        if (elapsed >= BlinkDuration)
        {
            Stop();
            return;
        }

        SetHidden((int)(elapsed / BlinkInterval) % 2 == 0);
    }

    public void Stop()
    {
        if (startedAt.HasValue)
        {
            SetHidden(false);
            startedAt = null;
        }
    }

    private void SetHidden(bool hidden)
    {
        for (int i = 0; i < sprites.Length; i++)
        {
            if (sprites[i] != null)
            {
                Color color = sprites[i].color;
                color.a = hidden ? 0f : originalAlpha[i];
                sprites[i].color = color;
            }
        }
    }
}
