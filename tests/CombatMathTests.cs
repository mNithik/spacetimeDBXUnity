using System;
using Xunit;

namespace ArenaKnockout.Tests;

public class CombatMathTests
{
    private static (float kbX, float kbY) KnockbackVector(float angleDeg, float magnitude, float weight)
    {
        var radians = angleDeg * MathF.PI / 180f;
        var scaled = magnitude / MathF.Max(0.5f, weight);
        return (MathF.Cos(radians) * scaled, MathF.Sin(radians) * scaled);
    }

    private static float ComputeKnockback(float damage, float baseKb, float kbGrowth) =>
        baseKb + damage * kbGrowth * 0.01f;

    [Fact]
    public void Knockback_Grows_With_Damage()
    {
        var low = ComputeKnockback(0f, 0.5f, 0.06f);
        var high = ComputeKnockback(100f, 0.5f, 0.06f);
        Assert.True(high > low);
    }

    [Fact]
    public void Heavy_Weight_Reduces_Knockback_Velocity()
    {
        var (_, lightY) = KnockbackVector(45f, 1f, 0.85f);
        var (_, heavyY) = KnockbackVector(45f, 1f, 1.35f);
        Assert.True(MathF.Abs(lightY) > MathF.Abs(heavyY));
    }

    [Fact]
    public void BlastZone_Detects_Outside_Bounds()
    {
        const float left = -14f, right = 14f, bottom = -8f, top = 12f;
        bool Outside(float x, float y) => x < left || x > right || y < bottom || y > top;
        Assert.False(Outside(0f, 0f));
        Assert.True(Outside(-20f, 0f));
        Assert.True(Outside(0f, -20f));
    }
}
