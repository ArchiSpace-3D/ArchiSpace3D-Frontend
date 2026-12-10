using ArchiSpace3D.Helpers;

namespace ArchiSpace3D.Frontend.Tests;

public class GyroMathTests
{
    [Fact]
    public void RotationMatrixToQuaternion_IdentityMatrix_ReturnsIdentity()
    {
        float[] identity = [
            1f, 0f, 0f,
            0f, 1f, 0f,
            0f, 0f, 1f
        ];

        var (qx, qy, qz, qw) = GyroMathHelper.RotationMatrixToQuaternion(identity);

        Assert.Equal(0f, qx, 4);
        Assert.Equal(0f, qy, 4);
        Assert.Equal(0f, qz, 4);
        Assert.Equal(1f, qw, 4);
    }

    [Fact]
    public void RotationMatrixToQuaternion_UprightPortraitPhone_MatchesRxPlus90()
    {
        // Teléfono vertical frente al usuario: Xd=East(1,0,0), Yd=Up(0,0,1), Zd=South(0,-1,0)
        float[] upright = [
            1f, 0f,  0f,
            0f, 0f, -1f,
            0f, 1f,  0f
        ];

        var (qx, qy, qz, qw) = GyroMathHelper.RotationMatrixToQuaternion(upright);
        float expected = MathF.Sqrt(0.5f);

        Assert.Equal(expected, qx, 4);
        Assert.Equal(0f, qy, 4);
        Assert.Equal(0f, qz, 4);
        Assert.Equal(expected, qw, 4);
    }

    [Fact]
    public void RotationMatrixToQuaternion_Large180RotationBranches_ProducesNormalizedQuaternion()
    {
        // Rotación 180° alrededor de Y: diagonal [-1, 1, -1] (rama m11 > m00 && m11 > m22)
        float[] rotY180 = [
            -1f, 0f,  0f,
             0f, 1f,  0f,
             0f, 0f, -1f
        ];

        var (qx, qy, qz, qw) = GyroMathHelper.RotationMatrixToQuaternion(rotY180);
        double norm = Math.Sqrt(qx * qx + qy * qy + qz * qz + qw * qw);

        Assert.Equal(1.0, norm, 4);
        Assert.Equal(1f, MathF.Abs(qy), 4);
    }

    [Fact]
    public void FromRotationVector_ThreeAndFourComponents_NormalizesSafely()
    {
        float half = 0.5f;
        var q3 = GyroMathHelper.FromRotationVector([half, 0f, 0f]);
        Assert.Equal(half, q3.Qx, 4);
        Assert.Equal(MathF.Sqrt(0.75f), q3.Qw, 4);

        var q4 = GyroMathHelper.FromRotationVector([2f, 0f, 0f, 0f]);
        Assert.Equal(1f, q4.Qx, 4);
        Assert.Equal(0f, q4.Qw, 4);

        var invalid = GyroMathHelper.NormalizeQuaternion(float.NaN, 0f, 0f, 1f);
        Assert.Equal((0f, 0f, 0f, 1f), invalid);
    }

    [Fact]
    public void LowPassFilter3_SmoothsInputWithoutNan()
    {
        float[] state = [0f, 9.81f, 0f];
        float[] input = [2f, float.NaN, 4f];

        GyroMathHelper.LowPassFilter3(state, input, 0.25f);

        Assert.Equal(0.5f, state[0], 4);
        Assert.Equal(9.81f, state[1], 4);
        Assert.Equal(1.0f, state[2], 4);
    }
}
