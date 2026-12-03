using NavalCommand.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace NavalCommand.View
{
    public static class Lines
    {
        public static LineRenderer Create(Transform parent, string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.sharedMaterial = MaterialLibrary.White;
            lr.numCapVertices = 0;
            lr.numCornerVertices = 0;
            lr.sortingOrder = order;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.positionCount = 0;
            return lr;
        }

        public static void SetColor(LineRenderer lr, Color c)
        {
            lr.startColor = c;
            lr.endColor = c;
        }

        /// <summary>Окружность заданного радиуса на местности (геодезически, корректно на любых широтах).</summary>
        public static void GeoCircle(LineRenderer lr, GeoPoint center, double radiusM, int segments = 96)
        {
            lr.loop = true;
            lr.positionCount = segments;
            for (int i = 0; i < segments; i++)
                lr.SetPosition(i, MapProjection.ToWorld(Geo.Destination(center, 360.0 * i / segments, radiusM)));
        }
    }
}
