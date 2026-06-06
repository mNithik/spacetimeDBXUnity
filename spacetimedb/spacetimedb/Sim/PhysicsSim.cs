namespace ArenaKnockout;

public static class PhysicsSim
{
    public const float FighterHalfWidth = 0.45f;
    public const float FighterHalfHeight = 0.8f;

    public static bool IsOutsideBlastZone(in StageDef stage, float x, float y) =>
        x < stage.BlastLeft || x > stage.BlastRight || y < stage.BlastBottom || y > stage.BlastTop;

    public static bool TryLandOnPlatforms(in StageDef stage, ref float x, ref float y, ref float velY, ref bool grounded)
    {
        grounded = false;
        var bestTop = float.MinValue;

        foreach (var platform in stage.Platforms)
        {
            var left = platform.X;
            var right = platform.X + platform.Width;
            var top = platform.Top;

            if (x < left + FighterHalfWidth || x > right - FighterHalfWidth)
            {
                continue;
            }

            if (velY <= 0f && y <= top && y >= top - 0.35f && top > bestTop)
            {
                bestTop = top;
            }
        }

        if (bestTop > float.MinValue)
        {
            y = bestTop;
            velY = 0f;
            grounded = true;
            return true;
        }

        return false;
    }

    public static bool OverlapsPlatform(in StageDef stage, float x, float y) =>
        stage.Platforms.Any(p =>
            x + FighterHalfWidth > p.X &&
            x - FighterHalfWidth < p.X + p.Width &&
            y - FighterHalfHeight < p.Top &&
            y + FighterHalfHeight > p.Y);

    public static bool BoxesOverlap(
        float ax,
        float ay,
        float aw,
        float ah,
        float bx,
        float by,
        float bw,
        float bh)
    {
        var aLeft = ax - aw * 0.5f;
        var aRight = ax + aw * 0.5f;
        var aBottom = ay - ah * 0.5f;
        var aTop = ay + ah * 0.5f;
        var bLeft = bx - bw * 0.5f;
        var bRight = bx + bw * 0.5f;
        var bBottom = by - bh * 0.5f;
        var bTop = by + bh * 0.5f;
        return aLeft < bRight && aRight > bLeft && aBottom < bTop && aTop > bBottom;
    }

    public static (float kbX, float kbY) KnockbackVector(float angleDeg, float magnitude, float weight)
    {
        var radians = angleDeg * MathF.PI / 180f;
        var scaled = magnitude / MathF.Max(0.5f, weight);
        return (MathF.Cos(radians) * scaled, MathF.Sin(radians) * scaled);
    }

    public static float ComputeKnockback(float damage, in MoveDef move) =>
        move.BaseKnockback + damage * move.KnockbackGrowth * 0.01f;
}
