using System;
using UnityEngine;
using UnityEngine.UI;

namespace NewYearHustle
{
    internal sealed partial class RoomView
    {
        private enum HatView { Front, Profile, Back }

        private readonly struct HatPose
        {
            internal readonly HatView View;
            internal readonly Vector2 Brim;
            internal readonly float Width;
            internal readonly float Angle;
            internal readonly bool Mirror;

            internal HatPose(HatView view, float x, float y, float width, float angle = 0, bool mirror = false)
            {
                View = view;
                Brim = new Vector2(x, y);
                Width = width;
                Angle = angle;
                Mirror = mirror;
            }
        }

        // Brim anchors measured from the top left of each character frame.
        private static readonly HatPose[] FrameHats =
        {
            new HatPose(HatView.Profile, 83, 27, 113, -13),
            new HatPose(HatView.Profile, 89, 27, 110, -13),
            new HatPose(HatView.Front, 69, 26, 106),
            new HatPose(HatView.Front, 64, 26, 104),
            new HatPose(HatView.Back, 66, 28, 105),
            new HatPose(HatView.Back, 67, 27, 105),
            new HatPose(HatView.Profile, 76, 24, 110, -13, mirror: true),
            new HatPose(HatView.Profile, 63, 24, 108, -13, mirror: true),
            new HatPose(HatView.Profile, 85, 25, 116, -12),
            new HatPose(HatView.Profile, 87, 25, 116, -12),
            new HatPose(HatView.Front, 47, 34, 95, 47),
            new HatPose(HatView.Front, 64, 26, 106)
        };

        private static readonly HatPose SidePassingHat = new HatPose(HatView.Profile, 141, 56, 219, -13);

        private static readonly HatPose[,] VerticalWalkHats =
        {
            { new HatPose(HatView.Front, 107, 43, 151), new HatPose(HatView.Front, 103, 42, 150),
                new HatPose(HatView.Front, 103, 43, 151) },
            { new HatPose(HatView.Back, 105, 45, 151), new HatPose(HatView.Back, 101, 44, 151),
                new HatPose(HatView.Back, 104, 45, 151) }
        };

        private sealed class RoomDecorations : IDisposable
        {
            private const float HatScale = 0.7f;
            private const float GarlandBeat = 0.62f;
            private const string GarlandLine = "Огонёчки-огонькииии *_*";
            private const string SantaHeroLine = "Ура, скоро Новый год!";
            private static readonly Rect HatAtlasBounds = new Rect(0, 0, 2172, 724);
            private static readonly Rect[] HatFrames =
            {
                new Rect(38, 145, 569, 415), new Rect(783, 157, 602, 423), new Rect(1561, 144, 572, 437)
            };
            // Pivot on the brim, with coordinates measured from the bottom left of the hat frame.
            private static readonly Vector2[] HatPivots =
            {
                new Vector2(0.57f, 0.10f), new Vector2(0.63f, 0.27f), new Vector2(0.41f, 0.10f)
            };

            private readonly Decoration postcard;
            private readonly RawImage postcardOnOpenDoor;
            private readonly Decoration[] props;
            private readonly RawImage garlandWire;
            private readonly RawImage garlandLights;
            private readonly Texture2D lightsA;
            private readonly Texture2D lightsB;
            private readonly Texture2D garlandHitMask;
            private readonly RawImage hat;
            private readonly Image santaHeroHit;
            private Decoration hovered;
            private int day;
            private bool fridgeOpen;
            private float garlandTime;

            internal RoomDecorations(RectTransform scene, RectTransform shadow, RectTransform player,
                Action<string> inspect)
            {
                var wall = DesktopUi.Box(scene, "Decorations", 0, 0, ArtWidth, ArtHeight);
                wall.SetSiblingIndex(shadow.GetSiblingIndex());

                postcard = AddProp(wall, 26, "Postcard", new Rect(88, 267, 81, 114),
                    "Это мне родители отправили, приятно!", inspect);
                postcard.Shape.color = new Color32(178, 157, 202, 255);
                var openDoorCard = DesktopUi.Box(wall, "PostcardOnOpenDoor", 63, 301, 44, 176);
                postcardOnOpenDoor = openDoorCard.gameObject.AddComponent<RoomPostcardOnOpenDoor>();
                postcardOnOpenDoor.texture = postcard.Shape.sprite.texture;
                postcardOnOpenDoor.color = postcard.Shape.color;
                postcardOnOpenDoor.raycastTarget = false;
                var tinsel = AddProp(wall, 27, "WindowTinsel", new Rect(397, 79, 587, 56),
                    "Вроде добавляет новогодней атмосферы?", inspect);
                tinsel.Shape.color = new Color32(143, 123, 180, 255);
                var rain = AddProp(wall, 28, "PlantRain", new Rect(1002, 289, 187, 175),
                    "Ну, не ёлка, но уже что-то.", inspect);
                // The bases of the foreground gifts sit below the bottom of the room.
                var gifts = AddProp(scene, 29, "Gifts", new Rect(341, ArtHeight - 137, 486, 204),
                    "Друзья отправили гору подарков! Открою, как Новый год наступит!", inspect);
                gifts.Shape.color = new Color32(177, 150, 203, 255);

                var garlandBounds = new Rect(979, 82, 693, 178);
                Texture2D wire = Load("Holidays/GarlandWire");
                garlandWire = AddTexture(wall, "GarlandWire", garlandBounds, wire);
                lightsA = Load("Holidays/GarlandLightsA");
                lightsB = Load("Holidays/GarlandLightsB");
                garlandLights = AddTexture(wall, "GarlandLights", garlandBounds, lightsA);
                garlandHitMask = MakeGarlandHitMask(wire, lightsA, lightsB);
                var garland = AddProp(wall, 30, "GarlandHotspot", garlandBounds, GarlandLine, inspect, garlandHitMask);
                garland.Shape.color = Color.clear;
                garland.Shape.canvasRenderer.cullTransparentMesh = false;
                props = new[] { postcard, tinsel, rain, gifts, garland };

                var body = DesktopUi.Box(player, "SantaHeroHotspot", 0, 0, 0, 0);
                body.anchorMin = new Vector2(.19f, .05f);
                body.anchorMax = new Vector2(.81f, .91f);
                body.offsetMin = body.offsetMax = Vector2.zero;
                santaHeroHit = body.gameObject.AddComponent<Image>();
                santaHeroHit.color = Color.clear;
                santaHeroHit.canvasRenderer.cullTransparentMesh = false;
                body.gameObject.AddComponent<RoomHotspot>().Initialize(null, () => inspect(SantaHeroLine));

                hat = AddTexture(player, "SantaHat", Rect.zero, Load("Holidays/SantaHats"));
                hat.raycastTarget = true;
                hat.gameObject.AddComponent<RoomHotspot>().Initialize(null, () => inspect(SantaHeroLine));

                day = -1;
                SetDay(0);
            }

            internal bool HasHover => hovered != null;
            internal RectTransform HatBounds => hat.gameObject.activeSelf ? hat.rectTransform : null;

            internal void SetDay(int date)
            {
                if (day == date)
                    return;

                day = date;
                ClearHover();
                foreach (Decoration prop in props)
                    prop.Shape.gameObject.SetActive(date >= prop.FirstDay && (prop != postcard || !fridgeOpen));
                postcardOnOpenDoor.gameObject.SetActive(date >= postcard.FirstDay && fridgeOpen);

                garlandWire.gameObject.SetActive(date >= 30);
                garlandLights.gameObject.SetActive(date >= 30);
                garlandTime = 0;
                garlandLights.texture = lightsA;
                hat.gameObject.SetActive(date >= 31);
                santaHeroHit.gameObject.SetActive(date >= 31);
            }

            internal void SetFridgeOpen(bool open)
            {
                fridgeOpen = open;
                if (open && hovered == postcard)
                    ClearHover();
                bool hasPostcard = day >= postcard.FirstDay;
                postcard.Shape.gameObject.SetActive(hasPostcard && !open);
                postcardOnOpenDoor.gameObject.SetActive(hasPostcard && open);
            }

            internal void Tick(float seconds)
            {
                if (!garlandLights.gameObject.activeSelf)
                    return;

                garlandTime = Mathf.Repeat(garlandTime + seconds, 2 * GarlandBeat);
                Texture2D lights = garlandTime < GarlandBeat ? lightsA : lightsB;
                if (garlandLights.texture != lights)
                    garlandLights.texture = lights;
            }

            internal void PlaceHat(HatPose pose, float characterWidth, float scale, bool mirrorCharacter)
            {
                RectTransform bounds = HatBounds;
                if (bounds == null)
                    return;

                int view = (int)pose.View;
                bool mirrored = mirrorCharacter ^ pose.Mirror;
                Rect frame = HatFrames[view];
                Rect uv = SourceUv(frame, HatAtlasBounds);
                hat.uvRect = mirrored ? new Rect(uv.xMax, uv.y, -uv.width, uv.height) : uv;
                Vector2 pivot = HatPivots[view];
                if (mirrored)
                    pivot.x = 1 - pivot.x;
                bounds.pivot = pivot;

                float x = mirrorCharacter ? characterWidth - pose.Brim.x : pose.Brim.x;
                float width = pose.Width * scale * HatScale;
                bounds.anchoredPosition = new Vector2(x, -pose.Brim.y) * scale;
                bounds.sizeDelta = new Vector2(width, width * frame.height / frame.width);
                bounds.localRotation = Quaternion.Euler(0, 0, mirrored ? -pose.Angle : pose.Angle);
            }

            internal void TintHat(Color tint) => hat.color = tint;

            internal void SetInteractable(bool interactable)
            {
                ClearHover();
                foreach (Decoration prop in props)
                    prop.Shape.raycastTarget = interactable;
                santaHeroHit.raycastTarget = interactable;
                hat.raycastTarget = interactable;
            }

            internal void ClearHover()
            {
                if (hovered == null)
                    return;

                hovered.Highlight.enabled = false;
                hovered = null;
            }

            private static Texture2D MakeGarlandHitMask(Texture2D wire, Texture2D lightsA, Texture2D lightsB)
            {
                Color32[] pixels = wire.GetPixels32();
                Color32[] first = lightsA.GetPixels32();
                Color32[] second = lightsB.GetPixels32();
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i].a = (byte)Mathf.Max(pixels[i].a, Mathf.Max(first[i].a, second[i].a));

                var hitMask = new Texture2D(wire.width, wire.height, TextureFormat.RGBA32, false)
                {
                    name = "Garland hit mask",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                hitMask.SetPixels32(pixels);
                hitMask.Apply();
                return hitMask;
            }

            private Decoration AddProp(RectTransform parent, int firstDay, string name, Rect bounds, string line,
                Action<string> inspect, Texture2D texture = null)
            {
                texture ??= Load("Holidays/" + name);
                var rect = DesktopUi.Box(parent, name, bounds.x, bounds.y, bounds.width, bounds.height);
                var image = rect.gameObject.AddComponent<Image>();
                image.sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
                image.alphaHitTestMinimumThreshold = 0.30f;
                int radius = Mathf.Max(1, Mathf.RoundToInt(OutlineRadius * texture.width / bounds.width));
                var pad = new Vector2(radius * bounds.width / texture.width, radius * bounds.height / texture.height);
                var highlight = AddTexture(rect, "Highlight", new Rect(-pad, bounds.size + 2 * pad),
                    MakeOutline(texture, radius));
                highlight.color = HoverColor;
                highlight.enabled = false;

                var prop = new Decoration(firstDay, image, highlight);
                rect.gameObject.AddComponent<RoomHotspot>()
                    .Initialize(entered => Hover(prop, entered), () => inspect(line));
                return prop;
            }

            private void Hover(Decoration prop, bool entered)
            {
                if (entered)
                {
                    ClearHover();
                    hovered = prop;
                    prop.Highlight.enabled = true;
                }
                else if (hovered == prop)
                {
                    ClearHover();
                }
            }

            public void Dispose()
            {
                foreach (Decoration prop in props)
                {
                    UnityEngine.Object.Destroy(prop.Shape.sprite);
                    UnityEngine.Object.Destroy(prop.Highlight.texture);
                }
                UnityEngine.Object.Destroy(garlandHitMask);
            }

            private sealed class Decoration
            {
                internal readonly int FirstDay;
                internal readonly Image Shape;
                internal readonly RawImage Highlight;

                internal Decoration(int firstDay, Image shape, RawImage highlight)
                {
                    FirstDay = firstDay;
                    Shape = shape;
                    Highlight = highlight;
                }
            }
        }
    }
}
