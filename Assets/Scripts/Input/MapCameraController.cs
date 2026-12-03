using UnityEngine;

namespace NavalCommand.Input
{
    /// <summary>Ортографическая камера карты: плавный зум к курсору и панорамирование.</summary>
    public sealed class MapCameraController : MonoBehaviour
    {
        public const float MinSize = 0.02f, MaxSize = 85f;

        Camera cam;
        float targetSize;
        Vector2 anchor;

        public void Init(Camera camera)
        {
            cam = camera;
            targetSize = cam.orthographicSize;
        }

        public float WorldPerPixel => 2f * cam.orthographicSize / Mathf.Max(1, Screen.height);

        public void ZoomAt(Vector2 screen, float steps)
        {
            targetSize = Mathf.Clamp(targetSize * Mathf.Pow(0.8f, steps), MinSize, MaxSize);
            anchor = screen;
        }

        public void Pan(Vector2 screenDelta)
        {
            cam.transform.position -= (Vector3)(screenDelta * WorldPerPixel);
            Clamp();
        }

        public void CenterOn(Vector3 world)
        {
            var p = cam.transform.position;
            cam.transform.position = new Vector3(world.x, world.y, p.z);
            Clamp();
        }

        public void SetZoom(float size) => cam.orthographicSize = targetSize = Mathf.Clamp(size, MinSize, MaxSize);

        /// <summary>Вызывается из Update ввода — до LateUpdate отрисовки, чтобы знаки не отставали от карты.</summary>
        public void Tick(float dt)
        {
            if (Mathf.Abs(cam.orthographicSize - targetSize) < targetSize * 0.0005f) return;
            var a = new Vector3(anchor.x, anchor.y, 0f);
            var before = cam.ScreenToWorldPoint(a);
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetSize, 1f - Mathf.Exp(-dt * 14f));
            var after = cam.ScreenToWorldPoint(a);
            cam.transform.position += new Vector3(before.x - after.x, before.y - after.y, 0f);
            Clamp();
        }

        void Clamp()
        {
            var p = cam.transform.position;
            cam.transform.position = new Vector3(Mathf.Clamp(p.x, -200f, 200f), Mathf.Clamp(p.y, -180f, 180f), p.z);
        }
    }
}
