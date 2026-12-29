using UnityEngine;
using UnityEngine.UI;

namespace NewYearHustle
{
    internal sealed class TitleArtwork
    {
        internal const float Width = 1280;
        internal const float Height = 720;
        internal static readonly Vector2 MonitorCenter = new Vector2(-4, 86);

        private const float RaiseUntil = 0.075f;
        private const float StrikeUntil = 0.18f;
        private const float RestAt = 0.28f;
        private const float LeaveAt = 0.15f;

        private const float BlinkDuration = 0.16f;
        private const float CloseEyesFor = 0.045f;
        private const float OpenEyesFor = 0.065f;
        private static readonly Vector2 BackdropPixels = new Vector2(1672, 941);
        private static readonly Rect EyelidPixels = new Rect(1350, 348, 182, 115);
        private static readonly Rect LogoPixels = new Rect(66, 237, 2056, 226);

        private readonly RawImage cat;
        private readonly RawImage closedEyes;
        private readonly System.Random blinkIntervals = new();
        private int pose = -1;
        private float swatTime = RestAt;
        private float untilBlink;

        internal bool CanLeave => swatTime >= LeaveAt;

        internal TitleArtwork(RectTransform stage, DesktopUi ui)
        {
            var backdrop = ui.Picture(stage, "MenuBackdrop", new Rect(0, 0, Width, Height));
            backdrop.texture = Resources.Load<Texture2D>("Menu/MenuBackdrop");

            var backdropScale = new Vector2(Width / BackdropPixels.x, Height / BackdropPixels.y);
            Vector2 eyesPosition = Vector2.Scale(EyelidPixels.position, backdropScale);
            Vector2 eyesSize = Vector2.Scale(EyelidPixels.size, backdropScale);
            var eyelidMask = DesktopUi.Box(stage, "EyelidMask", eyesPosition.x, eyesPosition.y, eyesSize.x, eyesSize.y);
            eyelidMask.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(9, 8);
            closedEyes = ui.Picture(eyelidMask, "HeroBlink", new Rect(Vector2.zero, eyesSize));
            closedEyes.texture = Resources.Load<Texture2D>("Menu/HeroBlink");
            closedEyes.uvRect = Crop(EyelidPixels, BackdropPixels);
            ResetBlink();

            cat = ui.Picture(stage, "CatSwipe", new Rect(4, 262, 392, 392));
            cat.texture = Resources.Load<Texture2D>("Menu/CatSwipe");
            cat.color = new Color32(237, 211, 234, 255);
            SetPose(0);

            var logo = ui.Picture(stage, "GameLogo", new Rect(312, 613, 656, 72));
            logo.texture = Resources.Load<Texture2D>("Menu/GameLogo");
            logo.uvRect = Crop(LogoPixels, new Vector2(2172, 724));
        }

        internal void Swat()
        {
            swatTime = 0;
            SetPose(1);
        }

        internal void SwatIfIdle()
        {
            if (swatTime >= RestAt)
                Swat();
        }

        internal void Reset()
        {
            swatTime = RestAt;
            SetPose(0);
            ResetBlink();
        }

        internal void Tick(float seconds)
        {
            TickBlink(seconds);
            if (swatTime >= RestAt)
                return;

            swatTime += seconds;
            SetPose(swatTime >= RestAt ? 0 : swatTime < RaiseUntil || swatTime >= StrikeUntil ? 1 : 2);
        }

        private void TickBlink(float seconds)
        {
            untilBlink -= seconds;
            if (untilBlink > 0)
                return;

            float elapsed = -untilBlink;
            if (elapsed >= BlinkDuration)
            {
                ResetBlink();
                return;
            }

            float closing = Mathf.Clamp01(elapsed / CloseEyesFor);
            float reopening = Mathf.Clamp01((BlinkDuration - elapsed) / OpenEyesFor);
            closedEyes.color = new Color(1, 1, 1, Mathf.Min(closing, reopening));
            closedEyes.enabled = true;
        }

        private void ResetBlink()
        {
            untilBlink = 2.8f + 3.8f * (float)blinkIntervals.NextDouble();
            closedEyes.enabled = false;
        }

        private static Rect Crop(Rect pixels, Vector2 textureSize) => new Rect(
            pixels.xMin / textureSize.x, 1 - pixels.yMax / textureSize.y,
            pixels.width / textureSize.x, pixels.height / textureSize.y);

        private void SetPose(int frame)
        {
            if (pose == frame)
                return;

            pose = frame;
            cat.uvRect = new Rect(frame / 3f, 0, 1f / 3f, 1);
        }
    }
}
