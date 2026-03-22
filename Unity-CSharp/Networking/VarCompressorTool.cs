using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class VarCompressorTool
{
    public static byte FloatToByte(float value, float minFloatValue, float maxFloatValue)
    {
        // Normalize the value to a 0-1 range
        float normalized = Mathf.Clamp((value - minFloatValue) / (maxFloatValue - minFloatValue), 0f, 1f);
        // Convert to byte (0-255)
        return (byte)(normalized * 255);
    }

    public static float ByteToFloat(byte value, float minFloatValue, float maxFloatValue)
    {
        // Convert byte back to normalized float (0-1)
        float normalized = value / 255f;
        // Scale back to original range
        return normalized * (maxFloatValue - minFloatValue) + minFloatValue;
    }

    public static short IntToShort(int value)
    {
        if (value < 0 || value > 65535)
        {
            Debug.LogError("Value must be between 0 and 65535");
        }
        return (short)(value - 32768);
    }

    public static int ShortToInt(short value)
    {
        return (int)value + 32768;
    }


    public static float RotToFloat(Quaternion rotation)
    {
        // Convert Z-axis rotation to float (assuming 2D rotation around Z-axis)
        return rotation.eulerAngles.z;
    }

    public static Quaternion FloatToRot(float zRotation)
    {
        // Create Quaternion from Z-axis rotation
        return Quaternion.Euler(0f, 0f, zRotation);
    }
}
