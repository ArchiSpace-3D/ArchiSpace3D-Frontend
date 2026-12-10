using System;

namespace ArchiSpace3D.Helpers;

/// <summary>
/// Utilidades matemáticas puras para fusión de sensores (acelerómetro + magnetómetro / vector de rotación)
/// y conversión a cuaterniones normalizados sin dependencias de UI para pruebas unitarias.
/// </summary>
public static class GyroMathHelper
{
    /// <summary>
    /// Convierte una matriz de rotación 3x3 row-major (longitud >= 9, formato Android SensorManager.GetRotationMatrix)
    /// en un cuaternión unitario (Qx, Qy, Qz, Qw).
    /// </summary>
    public static (float Qx, float Qy, float Qz, float Qw) RotationMatrixToQuaternion(ReadOnlySpan<float> m)
    {
        if (m.Length < 9)
            return (0f, 0f, 0f, 1f);

        double m00 = m[0], m01 = m[1], m02 = m[2];
        double m10 = m[3], m11 = m[4], m12 = m[5];
        double m20 = m[6], m21 = m[7], m22 = m[8];

        double trace = m00 + m11 + m22;
        double x, y, z, w;

        if (trace > 0.0)
        {
            double s = Math.Sqrt(trace + 1.0) * 2.0;
            w = 0.25 * s;
            x = (m21 - m12) / s;
            y = (m02 - m20) / s;
            z = (m10 - m01) / s;
        }
        else if (m00 > m11 && m00 > m22)
        {
            double s = Math.Sqrt(Math.Max(1e-12, 1.0 + m00 - m11 - m22)) * 2.0;
            w = (m21 - m12) / s;
            x = 0.25 * s;
            y = (m01 + m10) / s;
            z = (m02 + m20) / s;
        }
        else if (m11 > m22)
        {
            double s = Math.Sqrt(Math.Max(1e-12, 1.0 + m11 - m00 - m22)) * 2.0;
            w = (m02 - m20) / s;
            x = (m01 + m10) / s;
            y = 0.25 * s;
            z = (m12 + m21) / s;
        }
        else
        {
            double s = Math.Sqrt(Math.Max(1e-12, 1.0 + m22 - m00 - m11)) * 2.0;
            w = (m10 - m01) / s;
            x = (m02 + m20) / s;
            y = (m12 + m21) / s;
            z = 0.25 * s;
        }

        return NormalizeQuaternion((float)x, (float)y, (float)z, (float)w);
    }

    /// <summary>
    /// Convierte el vector de SensorEvent (3 o >=4 valores: [qx, qy, qz (, qw)]) a cuaternión unitario.
    /// </summary>
    public static (float Qx, float Qy, float Qz, float Qw) FromRotationVector(ReadOnlySpan<float> values)
    {
        if (values.Length < 3)
            return (0f, 0f, 0f, 1f);

        float qx = values[0];
        float qy = values[1];
        float qz = values[2];
        float qw;

        if (values.Length >= 4)
        {
            qw = values[3];
        }
        else
        {
            float t = 1f - (qx * qx + qy * qy + qz * qz);
            qw = t > 0f ? MathF.Sqrt(t) : 0f;
        }

        return NormalizeQuaternion(qx, qy, qz, qw);
    }

    /// <summary>
    /// Normaliza un cuaternión protegiendo contra valores no finitos o norma cercana a cero.
    /// </summary>
    public static (float Qx, float Qy, float Qz, float Qw) NormalizeQuaternion(float x, float y, float z, float w)
    {
        if (!float.IsFinite(x) || !float.IsFinite(y) || !float.IsFinite(z) || !float.IsFinite(w))
            return (0f, 0f, 0f, 1f);

        double lenSq = (double)x * x + (double)y * y + (double)z * z + (double)w * w;
        if (lenSq < 1e-10)
            return (0f, 0f, 0f, 1f);

        double inv = 1.0 / Math.Sqrt(lenSq);
        return ((float)(x * inv), (float)(y * inv), (float)(z * inv), (float)(w * inv));
    }

    /// <summary>
    /// Suaviza un vector 3D con filtro paso bajo exponente alpha y guarda contra NaN.
    /// </summary>
    public static void LowPassFilter3(Span<float> state, ReadOnlySpan<float> input, float alpha)
    {
        if (state.Length < 3 || input.Length < 3) return;
        float a = Math.Clamp(alpha, 0.02f, 1.0f);
        for (int i = 0; i < 3; i++)
        {
            float v = float.IsFinite(input[i]) ? input[i] : state[i];
            state[i] = state[i] + a * (v - state[i]);
        }
    }
}
