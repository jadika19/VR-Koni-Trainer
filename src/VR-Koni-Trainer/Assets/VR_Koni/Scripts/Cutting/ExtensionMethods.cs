using UnityEngine;

namespace VR_Koni.Cutting
{
    public static class ExtensionMethods
    {
        public static float[] To3DFloatArray(this Vector3 vector)
        {
            return new[]
            {
                vector.x, vector.y, vector.z
            };
        }

        public static float[] To3DFloatArray(this Vector2 vector)
        {
            return To3DFloatArray(new Vector3(vector.x, vector.y, 0));
        }
    }
}
