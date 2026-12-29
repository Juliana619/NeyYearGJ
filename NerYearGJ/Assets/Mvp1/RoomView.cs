using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NewYearHustle
{
    internal sealed partial class RoomView : IDisposable
    {
        private const float ArtWidth = 1672;
        private const float ArtHeight = 941;
        private const float WalkSpeed = 480;
        private const float WalkingSideMargin = 164;
        private const float StandingScale = 1.84f;
        private const float StepDuration = 0.23f;
        private const float PassingStart = 0.60f;
        private const int OutlineRadius = 3;
        private const float TooltipWidth = 340;
        private const float TooltipHeight = 75;
        private const float InteractionDistance = 130;
        private const string BossCallLine = "Надо ответить на звонок.";

        private static readonly Vector2 Doorstep = new Vector2(362, 777);
        private static readonly Vector2 Bedside = new Vector2(535, 759);
        private static readonly Vector2 Catside = new Vector2(784, 762);
        private static readonly Vector2 ComputerSeat = new Vector2(1450, 845);
        private static readonly Vector2 CatCorner = new Vector2(819, 444);
        private static readonly Vector2 MonitorCenter = new Vector2(1470, 246);
        private static readonly Rect BackdropBounds = new Rect(0, 0, ArtWidth, ArtHeight);
        private static readonly Rect FridgeBounds = new Rect(31, 148, 201, 613);
        // The extra height is the door projecting toward the viewer below the cabinet.
        private static readonly Rect OpenFridgeBounds = new Rect(30, 147, 204, 722);
        private static readonly Rect OpenFridgeFrame = new Rect(20, 110, 684, 1888);
        private static readonly Rect BedBounds = new Rect(289, 404, 781, 330);
        private static readonly Rect CatBounds = new Rect(CatCorner, new Vector2(185, 98));
        private static readonly Rect ComputerBounds = new Rect(1325, 151, 347, 281);
        private static readonly Color NightTint = new Color(0.86f, 0.84f, 0.96f);
        private static readonly Color FridgeTint = new Color(0.91f, 1, 1);
        private static readonly Color ShadowTint = new Color(0.01f, 0.02f, 0.06f, 0.64f);
        private static readonly Color HoverColor = new Color32(178, 224, 198, 226);
        private static readonly Color PanelColor = new Color32(24, 35, 44, 241);
        private static readonly Color TextColor = new Color32(232, 243, 234, 255);
        private static readonly Color DetailColor = new Color32(165, 215, 187, 255);

        // Top-left coordinates in the walking and activity atlas.
        private static readonly Rect[] Frames =
        {
            new Rect(103, 18, 174, 315), new Rect(462, 18, 164, 314),
            new Rect(839, 18, 130, 318), new Rect(1206, 18, 125, 318),
            new Rect(118, 380, 132, 319), new Rect(478, 380, 130, 319),
            new Rect(828, 381, 148, 318), new Rect(1206, 381, 132, 318),
            new Rect(93, 762, 178, 307), new Rect(455, 762, 211, 307),
            new Rect(752, 845, 306, 123), new Rect(1205, 741, 128, 327)
        };

        private static readonly Rect SidePassingFrame = new Rect(339, 22, 246, 674);

        // Front and back rows. Each row has a contact, passing pose and opposite contact.
        private static readonly Rect[,] VerticalWalkFrames =
        {
            { new Rect(196, 6, 201, 491), new Rect(672, 7, 194, 481), new Rect(1121, 6, 209, 491) },
            { new Rect(191, 521, 199, 484), new Rect(671, 522, 194, 476), new Rect(1130, 522, 205, 483) }
        };

        private readonly RectTransform root;
        private readonly RectTransform scene;
        private readonly RectTransform hud;
        private readonly CanvasGroup fade;
        private readonly Vector2 viewSize;
        private readonly Vector2 artScale;
        private readonly Action<RoomAction> applyAction;
        private readonly Action returnToDesktop;
        private readonly Action workMessage;
        private readonly GameAudio audio;
        private readonly GuideArrow introArrow;
        private readonly Button pauseButton;
        private readonly GameObject skipIntroButton;
        private readonly Prop fridge;
        private readonly Prop bed;
        private readonly Prop cat;
        private readonly Prop computer;
        private readonly Prop[] props;
        private readonly RectTransform fridgePlate;
        private readonly RectTransform catPlate;
        private readonly RawImage openFridge;
        private readonly RawImage movingCat;
        private readonly RawImage fridgeLight;
        private readonly RawImage shadow;
        private readonly RawImage player;
        private readonly RoomDecorations decorations;
        private readonly RectTransform scanLine;
        private readonly Image scanFlash;
        private readonly Image sleepShade;
        private readonly Texture2D glow;
        private readonly Texture2D atlas;
        private readonly Texture2D passingAtlas;
        private readonly Texture2D verticalWalkAtlas;
        private readonly RectTransform tooltip;
        private readonly TextMeshProUGUI tooltipTitle;
        private readonly TextMeshProUGUI tooltipCost;
        private readonly TextMeshProUGUI resources;
        private readonly RoomSpeech speech;

        private Shift shift;
        private Prop hovered;
        private IntroStep intro;
        private string introLine;
        private bool decorationSpeech;

        private const float ComputerGuideOffsetX = -64;
        private enum IntroStep { None, Breakfast, Cat, Computer, MorningCall, BossCall }
        private Prop destination;
        private RoomAction? doing;
        private Vector2 feet;
        private float clock;
        private float actionTime;
        private bool bitePlayed;
        private float nextFootstepAt;
        private float walkTime;
        private int walkFramePair = -1;
        private bool walkMirrored;
        private Prop highlighted;

        private sealed class Prop
        {
            internal RoomAction Action { get; }
            internal RoomActionInfo Info { get; }
            internal Vector2 Approach { get; }
            internal Image Shape { get; }
            internal RawImage Highlight { get; }

            internal Prop(RoomAction action, Vector2 approach, Image shape, RawImage highlight)
            {
                Action = action;
                Info = RoomActionInfo.For(action);
                Approach = approach;
                Shape = shape;
                Highlight = highlight;
            }
        }

        internal bool IsOpen => root.gameObject.activeSelf;
        private bool CanInteract => IsOpen && (shift.Phase == ShiftPhase.Playing || intro == IntroStep.BossCall);
        internal bool AwaitingWorkMessage => intro is IntroStep.Breakfast or IntroStep.Cat;
        internal bool FinishingIntro => intro == IntroStep.Computer;
        internal float ComputerCallPan => Mathf.Clamp((ComputerSeat.x - feet.x) / 600, -0.75f, 0.75f);

        internal RoomView(RectTransform desktop, DesktopUi ui, GameAudio audio, Action<RoomAction> apply,
            Action returnToDesktop, Action pauseGame, Action workMessage, Action skipIntro)
        {
            this.audio = audio;
            applyAction = apply;
            this.returnToDesktop = returnToDesktop;
            this.workMessage = workMessage;
            viewSize = desktop.sizeDelta;
            artScale = new Vector2(viewSize.x / ArtWidth, viewSize.y / ArtHeight);
            root = DesktopUi.Box(desktop, "Room", 0, 0, viewSize.x, viewSize.y);
            ui.Panel(root, Color.black, input: true);
            root.gameObject.AddComponent<RoomHotspot>().Initialize(null, TapRoom);
            fade = root.gameObject.AddComponent<CanvasGroup>();
            root.gameObject.AddComponent<RectMask2D>();

            scene = DesktopUi.Box(root, "RoomArt", 0, 0, ArtWidth, ArtHeight);
            AddTexture(scene, "FullRoom", BackdropBounds, Load("FullRoom"));
            Texture2D cleanBackdrop = Load("Backdrop");

            fridge = AddProp(ui, RoomAction.Snack, "Fridge", FridgeBounds, Doorstep);
            fridgePlate = MakePlate(ui, "BehindFridge", FridgeBounds, fridge.Shape.sprite, cleanBackdrop);
            openFridge = AddTexture(scene, "FridgeOpen", OpenFridgeBounds, Load("FridgeOpen"));
            openFridge.uvRect = SourceUv(OpenFridgeFrame, new Rect(0, 0, openFridge.texture.width, openFridge.texture.height));

            bed = AddProp(ui, RoomAction.Sleep, "Bed", BedBounds, Bedside);
            cat = AddProp(ui, RoomAction.Pet, "Cat", CatBounds, Catside);
            catPlate = MakePlate(ui, "BehindCat", CatBounds, cat.Shape.sprite, cleanBackdrop);
            var clearBlanket = AddTexture(catPlate, "Blanket", new Rect(Vector2.zero, CatBounds.size), bed.Shape.sprite.texture);
            clearBlanket.uvRect = SourceUv(CatBounds, BedBounds);
            movingCat = AddTexture(scene, "MovingCat", CatBounds, cat.Shape.sprite.texture);

            computer = AddProp(ui, RoomAction.Computer, "Computer", ComputerBounds, ComputerSeat);
            props = new[] { fridge, bed, cat, computer };

            var screen = DesktopUi.Box(scene, "MonitorGlass", 1349, 176, 241, 138);
            screen.gameObject.AddComponent<RectMask2D>();
            scanLine = DesktopUi.Box(screen, "ScanLine", 0, 0, 241, 2);
            ui.Panel(scanLine, new Color(0.75f, 1, 0.79f, 0.16f));
            scanFlash = ui.Panel(DesktopUi.Box(screen, "Signal", 0, 0, 100, 4), Color.clear);

            atlas = Load("Player");
            passingAtlas = Load("PlayerPassing");
            verticalWalkAtlas = Load("PlayerVerticalWalk");
            glow = MakeGlow();
            fridgeLight = AddTexture(scene, "FridgeLight", new Rect(120, 240, 460, 580), glow);
            shadow = AddTexture(scene, "FootShadow", Rect.zero, glow);
            player = AddTexture(scene, "Player", Rect.zero, atlas);
            decorations = new RoomDecorations(scene, shadow.rectTransform, player.rectTransform, InspectDecoration);
            sleepShade = ui.Panel(DesktopUi.Box(root, "SleepShade", 0, 0, viewSize.x, viewSize.y), Color.clear);

            hud = DesktopUi.Box(root, "RoomHUD", 0, 0, viewSize.x, viewSize.y);
            var controls = DesktopUi.Box(hud, "Controls", 16, 16, 230, 34);
            HudPanel(ui, controls);
            ui.Label(controls, "Keys", "WASD · Ходить   E · Действие", new Rect(10, 4, 210, 26),
                14, TextColor);

            var pause = DesktopUi.Box(hud, "Pause", 254, 16, 113, 34);
            pauseButton = ui.Button(pause, Palette.People, pauseGame, out _, clickSound: false);
            ui.Label(pause, "Caption", "Пауза · Esc", new Rect(4, 2, 105, 30), 14, Palette.Ink, true,
                TextAlignmentOptions.Center);

            var status = DesktopUi.Box(hud, "Resources", viewSize.x - 353, 16, 337, 34);
            HudPanel(ui, status);
            resources = ui.Label(status, "Caption", "", new Rect(11, 4, 315, 26), 14, TextColor, true,
                TextAlignmentOptions.MidlineRight);

            tooltip = DesktopUi.Box(hud, "RoomTooltip", 0, 0, TooltipWidth, TooltipHeight);
            HudPanel(ui, tooltip);
            tooltipTitle = ui.Label(tooltip, "Object", "", new Rect(10, 7, TooltipWidth - 20, 23), 17, TextColor, true);
            tooltipCost = ui.Label(tooltip, "Cost", "", new Rect(10, 31, TooltipWidth - 20, 37), 14, DetailColor);

            introArrow = new GuideArrow(hud, ui, "IntroArrow");
            var skip = DesktopUi.Box(hud, "SkipIntro", 376, 16, 197, 34);
            ui.Button(skip, Palette.Empty, skipIntro, out _);
            ui.ReadingLabel(skip, "Caption", "Пропустить обучение", new Rect(8, 3, 181, 28), 14, Palette.Ink,
                alignment: TextAlignmentOptions.Center);
            skipIntroButton = skip.gameObject;
            speech = new RoomSpeech(hud, ui);
            Close();
        }

        private static void HudPanel(DesktopUi ui, RectTransform rect)
        {
            ui.Panel(rect, PanelColor);
            ui.Panel(DesktopUi.Box(rect, "TopEdge", 0, 0, rect.sizeDelta.x, 1), DetailColor);
        }

        private Prop AddProp(DesktopUi ui, RoomAction action, string name, Rect bounds, Vector2 approach)
        {
            RectTransform rect = DesktopUi.Box(scene, name, bounds.x, bounds.y, bounds.width, bounds.height);
            Texture2D texture = Load(name);
            Image image = ui.Panel(rect, Color.clear, input: true);
            image.canvasRenderer.cullTransparentMesh = false;
            image.sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
            image.alphaHitTestMinimumThreshold = 0.30f;

            // The complete room image supplies the furniture pixels. This texture only adds a stroke.
            Vector2 pad = new Vector2(OutlineRadius * bounds.width / texture.width,
                OutlineRadius * bounds.height / texture.height);
            var highlight = AddTexture(rect, "Highlight", new Rect(-pad, bounds.size + 2 * pad),
                MakeOutline(texture));
            highlight.color = HoverColor;
            highlight.enabled = false;

            var prop = new Prop(action, approach, image, highlight);
            rect.gameObject.AddComponent<RoomHotspot>().Initialize(entered => Hover(prop, entered), () => Select(prop));
            return prop;
        }

        private static Texture2D MakeOutline(Texture2D source, int radius = OutlineRadius)
        {
            int width = source.width + 2 * radius;
            int height = source.height + 2 * radius;
            Color32[] input = source.GetPixels32();
            var pixels = new Color32[width * height];
            bool Solid(int x, int y) => x >= 0 && x < source.width && y >= 0 && y < source.height
                && input[y * source.width + x].a >= 128;

            for (int y = -radius; y < source.height + radius; y++)
            {
                for (int x = -radius; x < source.width + radius; x++)
                {
                    if (Solid(x, y))
                        continue;

                    int nearest = radius * radius + 1;
                    for (int dy = -radius; dy <= radius; dy++)
                    {
                        for (int dx = -radius; dx <= radius; dx++)
                        {
                            int distance = dx * dx + dy * dy;
                            if (distance < nearest && Solid(x + dx, y + dy))
                                nearest = distance;
                        }
                    }

                    if (nearest <= radius * radius)
                    {
                        byte alpha = nearest <= 4 ? (byte)230 : (byte)125;
                        pixels[(y + radius) * width + x + radius] = new Color32(255, 255, 255, alpha);
                    }
                }
            }

            var outline = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = source.name + " silhouette highlight",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            outline.SetPixels32(pixels);
            outline.Apply(false, true);
            return outline;
        }

        private RectTransform MakePlate(DesktopUi ui, string name, Rect bounds, Sprite silhouette, Texture2D backdrop)
        {
            var plate = DesktopUi.Box(scene, name, bounds.x, bounds.y, bounds.width, bounds.height);
            ui.Panel(plate, Color.white).sprite = silhouette;
            plate.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var crop = AddTexture(plate, "Backdrop", new Rect(Vector2.zero, bounds.size), backdrop);
            crop.uvRect = SourceUv(bounds, BackdropBounds);
            plate.gameObject.SetActive(false);
            return plate;
        }

        private static Rect SourceUv(Rect crop, Rect bounds) => new Rect((crop.xMin - bounds.xMin) / bounds.width,
            (bounds.yMax - crop.yMax) / bounds.height, crop.width / bounds.width, crop.height / bounds.height);

        private static RawImage AddTexture(RectTransform parent, string name, Rect bounds, Texture2D texture)
        {
            var rect = DesktopUi.Box(parent, name, bounds.x, bounds.y, bounds.width, bounds.height);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            return image;
        }

        internal static void AddWallpaper(RectTransform frame)
        {
            var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = ArtWidth / ArtHeight;
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            var layer = AddTexture(frame, "FullRoom", BackdropBounds, Load("FullRoom")).rectTransform;
            layer.anchorMin = Vector2.zero;
            layer.anchorMax = Vector2.one;
            layer.offsetMin = layer.offsetMax = Vector2.zero;
        }

        private static Texture2D Load(string name)
        {
            var texture = Resources.Load<Texture2D>("Room/" + name);
            if (texture == null)
                throw new InvalidOperationException($"Room artwork is missing: {name}.");
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            return texture;
        }

        private static Texture2D MakeGlow()
        {
            const int size = 48;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Room soft light",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float scale = 2f / (size - 1);
                    float strength = Mathf.Clamp01(1 - new Vector2(x * scale - 1, y * scale - 1).magnitude);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * strength * strength));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        internal void Open(Shift currentShift, bool tutorial = false, string greeting = null, bool morningCall = false)
        {
            root.gameObject.SetActive(true);
            feet = tutorial || greeting != null ? new Vector2(668, 829) : ComputerSeat + new Vector2(-32, 24);
            Refresh(currentShift);
            DisplayWalking(Vector2.zero, 0);
            if (morningCall)
                ShowIntro(IntroStep.MorningCall, greeting);
            else if (tutorial)
                ShowIntro(IntroStep.Breakfast, greeting);
            else if (greeting != null)
                Speak(greeting);
        }

        private void ShowIntro(IntroStep step, string greeting = null)
        {
            intro = step;
            skipIntroButton.SetActive(step is not (IntroStep.MorningCall or IntroStep.BossCall));
            var target = step switch
            {
                IntroStep.Breakfast => fridge,
                IntroStep.Cat => cat,
                _ => computer
            };
            RectTransform shape = target.Shape.rectTransform;
            float center = (shape.anchoredPosition.x + shape.rect.width / 2) * artScale.x;
            if (step is IntroStep.Computer or IntroStep.MorningCall or IntroStep.BossCall)
                center += ComputerGuideOffsetX;
            introArrow.Show(new Vector2(center - GuideArrow.Width / 2, -shape.anchoredPosition.y * artScale.y - 44));

            if (step == IntroStep.Breakfast)
                Speak(greeting ?? "Надо бы позавтракать.");
            else if (step == IntroStep.Cat)
                Speak("Без настроения и работать не хочется... Котик, я знаю, ты хочешь, чтобы я тебя погладила!");
            else if (greeting != null)
                Speak(greeting);
        }

        internal void WaitForBossCall()
        {
            if (doing == RoomAction.Computer)
                return;

            if (doing.HasValue)
            {
                doing = null;
                ClearPresentation();
                DisplayWalking(Vector2.zero, 0);
            }

            if (destination != computer)
                destination = null;
            SetBossCallInput(true);
            ShowIntro(IntroStep.BossCall, BossCallLine);
        }

        private void SetBossCallInput(bool waiting)
        {
            foreach (Prop prop in props)
                prop.Shape.raycastTarget = !waiting || prop == computer;
            decorations.SetInteractable(!waiting);
            pauseButton.targetGraphic.raycastTarget = !waiting;
            pauseButton.interactable = !waiting;
        }

        private void TapRoom()
        {
            if (intro == IntroStep.BossCall && !doing.HasValue && destination != computer)
                Speak(BossCallLine);
        }

        private Vector2 SpeechAnchorInHud()
        {
            RectTransform actor = decorations.HatBounds ?? player.rectTransform;
            Rect sprite = actor.rect;
            Vector3 aboveHead = actor.TransformPoint(new Vector3(sprite.center.x, sprite.yMax - sprite.height * 0.035f));
            Vector3 inHud = hud.InverseTransformPoint(aboveHead);
            return new Vector2(inHud.x, -inHud.y);
        }

        private void Speak(string message, bool fromDecoration = false)
        {
            decorationSpeech = fromDecoration;
            if (intro != IntroStep.None && !fromDecoration)
                introLine = message;

            ClearObjectFocus();
            speech.Show(message, SpeechAnchorInHud());
            skipIntroButton.transform.SetAsLastSibling();
        }

        private void InspectDecoration(string message)
        {
            if (!CanInteract || doing.HasValue || intro == IntroStep.BossCall)
                return;

            destination = null;
            Speak(message, fromDecoration: true);
        }

        private bool CheckIntroAction(RoomAction action)
        {
            if (intro == IntroStep.None)
                return true;

            var required = intro switch
            {
                IntroStep.Breakfast => RoomAction.Snack,
                IntroStep.Cat => RoomAction.Pet,
                _ => RoomAction.Computer
            };
            if (action == required)
                return true;

            Speak(intro switch
            {
                IntroStep.Breakfast => "Надо сначала поесть",
                IntroStep.Cat => "Хочу гладить котика!",
                IntroStep.MorningCall => "Сначала надо ответить на звонок.",
                IntroStep.BossCall => BossCallLine,
                _ => "Пора работать"
            });
            return false;
        }

        internal void Close()
        {
            if (intro == IntroStep.BossCall)
                SetBossCallInput(false);
            intro = IntroStep.None;
            introArrow.Hide();
            skipIntroButton.SetActive(false);
            hovered = null;
            destination = null;
            doing = null;
            actionTime = 0;
            ResetWalkCycle();
            ClearPresentation();
            root.gameObject.SetActive(false);
        }

        private void ClearPresentation()
        {
            audio.StopRoomSounds();
            scene.localScale = new Vector3(artScale.x, artScale.y, 1);
            scene.anchoredPosition = Vector2.zero;
            fade.alpha = 1;
            hud.gameObject.SetActive(true);
            speech.Hide();
            decorationSpeech = false;
            introLine = null;
            decorations.ClearHover();
            tooltip.gameObject.SetActive(false);
            sleepShade.color = Color.clear;
            shadow.color = ShadowTint;
            movingCat.rectTransform.anchoredPosition = new Vector2(CatCorner.x, -CatCorner.y);
            catPlate.gameObject.SetActive(false);
            movingCat.gameObject.SetActive(false);
            SetFridgeOpen(false, 0);
            SetHighlight(null);
        }

        internal void Refresh(Shift currentShift)
        {
            shift = currentShift;
            decorations.SetDay(shift.Day);
            resources.text = $"{Shift.Clock(shift.Minute)}    Энергия {shift.Energy}/{Shift.MaxEnergy}    Настроение {shift.Mood}/{Shift.MaxMood}";
        }

        internal void DismissSpeechOnInput()
        {
            if (intro == IntroStep.None)
                speech.DismissOnInput();
            else if (decorationSpeech && speech.DismissOnInput() && introLine != null)
                Speak(introLine);
        }

        internal void Tick(float seconds)
        {
            if (!CanInteract)
                return;

            clock += seconds;
            introArrow.Tick();
            AnimateMonitor();
            decorations.Tick(seconds);
            if (doing.HasValue)
            {
                actionTime += seconds;
                AnimateAction(doing.Value);
                return;
            }

            Keyboard keyboard = Keyboard.current;
            Vector2 input = ReadMovement(keyboard);
            Prop nearest = NearestProp();
            if (keyboard != null && keyboard.eKey.wasPressedThisFrame && nearest != null)
                Select(nearest);

            Vector2 previousFeet = feet;
            if (input.sqrMagnitude > 0)
            {
                destination = null;
                feet += new Vector2(input.x, input.y * 0.65f) * WalkSpeed * seconds;
                feet.x = Mathf.Clamp(feet.x, WalkingSideMargin, ArtWidth - WalkingSideMargin);
                feet.y = Mathf.Clamp(feet.y, 749, ArtHeight - 32);
                DisplayWalking(input, seconds);
            }
            else if (destination != null)
            {
                Vector2 difference = destination.Approach - feet;
                feet = Vector2.MoveTowards(feet, destination.Approach, WalkSpeed * seconds);
                DisplayWalking(difference, seconds);
                if (feet == destination.Approach)
                    StartActivity(destination);
            }
            else
            {
                DisplayWalking(Vector2.zero, seconds);
            }

            if (feet != previousFeet)
            {
                speech.Hide();
                if (!doing.HasValue && clock >= nextFootstepAt)
                {
                    audio.PlayFootstep();
                    nextFootstepAt = clock + StepDuration;
                }
            }

            if (speech.IsVisible)
                speech.Follow(SpeechAnchorInHud());
            if (doing.HasValue || destination == computer)
                return;

            Prop focus = decorations.HasHover ? null : hovered ?? nearest;
            SetHighlight(focus);
            DisplayTooltip(focus);
        }

        private static Vector2 ReadMovement(Keyboard keyboard)
        {
            if (keyboard == null)
                return Vector2.zero;

            float x = 0;
            float y = 0;
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
                x--;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
                x++;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
                y--;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
                y++;
            return new Vector2(x, y).normalized;
        }

        private Prop NearestProp()
        {
            Prop nearest = null;
            float best = InteractionDistance * InteractionDistance;
            foreach (Prop prop in props)
            {
                if (!prop.Shape.raycastTarget)
                    continue;

                float distance = (feet - prop.Approach).sqrMagnitude;
                if (distance < best)
                {
                    nearest = prop;
                    best = distance;
                }
            }

            return nearest;
        }

        private void Hover(Prop prop, bool entered)
        {
            if (entered)
                hovered = prop;
            else if (hovered == prop)
                hovered = null;
        }

        private void Select(Prop prop)
        {
            if (!CanInteract || doing.HasValue)
                return;

            if (!CheckIntroAction(prop.Action))
                return;

            speech.Hide();
            if (prop.Action != RoomAction.Computer && shift.RoomRecovery(prop.Info) == (0, 0))
            {
                destination = null;
                Speak(Shift.RoomRefusal(prop.Action));
                return;
            }
            destination = prop;
            if (prop.Action == RoomAction.Computer)
                ClearObjectFocus();
        }

        private void ClearObjectFocus()
        {
            hovered = null;
            SetHighlight(null);
            DisplayTooltip(null);
        }

        private void SetHighlight(Prop selected)
        {
            if (selected == highlighted)
                return;

            if (highlighted != null)
                highlighted.Highlight.enabled = false;
            highlighted = selected;
            if (highlighted != null)
                highlighted.Highlight.enabled = true;
        }

        private void DisplayTooltip(Prop prop)
        {
            tooltip.gameObject.SetActive(prop != null);
            if (prop == null)
                return;

            bool returning = prop.Action == RoomAction.Computer;
            float height = returning ? 37 : TooltipHeight;
            tooltip.sizeDelta = new Vector2(TooltipWidth, height);
            tooltipTitle.text = returning ? prop.Info.Verb : $"{prop.Info.Name} · {prop.Info.Verb}";
            tooltipCost.gameObject.SetActive(!returning);
            if (!returning)
            {
                var (energy, mood) = shift.RoomRecovery(prop.Info);
                bool restoresEnergy = prop.Info.Energy > 0;
                int gain = restoresEnergy ? energy : mood;
                string resource = restoresEnergy ? "Энергия" : "Настроение";
                tooltipCost.text = gain > 0
                    ? $"{resource} +{gain}\n{prop.Info.Minutes} игровых мин"
                    : restoresEnergy ? "Энергия уже заполнена" : "Настроение уже заполнено";
            }

            Vector2 topLeft = new Vector2(16, viewSize.y - 137);
            if (hovered == prop && Mouse.current != null &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root, Mouse.current.position.ReadValue(),
                    null, out Vector2 cursor))
            {
                topLeft = new Vector2(cursor.x + 15, -cursor.y + 17);
                if (topLeft.y + height > viewSize.y - 10)
                    topLeft.y = -cursor.y - height - 12;
            }

            topLeft.x = Mathf.Clamp(topLeft.x, 10, viewSize.x - TooltipWidth - 10);
            topLeft.y = Mathf.Clamp(topLeft.y, 10, viewSize.y - height - 10);
            tooltip.anchoredPosition = new Vector2(topLeft.x, -topLeft.y);
        }

        private void AnimateMonitor()
        {
            float scan = Mathf.Repeat(clock * 41, 138);
            scanLine.anchoredPosition = new Vector2(0, -Mathf.Floor(scan));
            float beat = Mathf.Repeat(clock, 2.9f);
            scanFlash.rectTransform.anchoredPosition = new Vector2(46, -23 - Mathf.Repeat(clock * 86, 100));
            scanFlash.color = new Color(0.71f, 1, 0.75f, beat < 0.11f ? 0.26f : 0);
        }

        private void DisplayWalking(Vector2 movement, float seconds)
        {
            shadow.gameObject.SetActive(true);
            DesktopUi.Place(shadow.rectTransform, new Rect(feet.x - 91, feet.y - 20, 182, 38));
            if (movement.sqrMagnitude < 0.01f)
            {
                ResetWalkCycle();
                DrawPlayer(11, feet, StandingScale, 0.5f);
                return;
            }

            bool horizontal = Mathf.Abs(movement.x) >= Mathf.Abs(movement.y);
            int framePair = horizontal ? 0 : (movement.y < 0 ? 4 : 2);
            bool mirrored = horizontal && movement.x < 0;
            if (framePair != walkFramePair || mirrored != walkMirrored)
            {
                walkFramePair = framePair;
                walkMirrored = mirrored;
                walkTime = 0;
            }
            else
            {
                walkTime += seconds;
            }

            int step = Mathf.FloorToInt(walkTime / StepDuration) % 2;
            float phase = Mathf.Repeat(walkTime, StepDuration) / StepDuration;
            bool passing = phase >= PassingStart;
            if (horizontal)
            {
                if (passing)
                    DrawWalkFrame(passingAtlas, SidePassingFrame, Frames[0].height, mirrored, SidePassingHat);
                else
                    DrawPlayer(step, feet, StandingScale, 0.5f, mirrored);
                return;
            }

            int row = framePair == 2 ? 0 : 1;
            int pose = passing ? 1 : step * 2;
            DrawWalkFrame(verticalWalkAtlas, VerticalWalkFrames[row, pose], Frames[framePair].height, false,
                VerticalWalkHats[row, pose]);
        }

        private void DrawWalkFrame(Texture2D texture, Rect frame, float standingHeight, bool mirrored, HatPose hat)
        {
            float scale = StandingScale * standingHeight / frame.height;
            DrawFrame(texture, frame, feet, scale, 0.5f, mirrored, 0, hat);
        }

        private void ResetWalkCycle()
        {
            walkFramePair = -1;
            nextFootstepAt = clock;
        }

        private void DrawPlayer(int index, Vector2 bottom, float scale, float center, bool flip = false, float turn = 0) =>
            DrawFrame(atlas, Frames[index], bottom, scale, center, flip, turn, FrameHats[index]);

        private void DrawFrame(Texture2D texture, Rect frame, Vector2 bottom, float scale, float center,
            bool flip, float turn, HatPose hat)
        {
            player.texture = texture;
            Rect uv = SourceUv(frame, new Rect(0, 0, texture.width, texture.height));
            player.uvRect = flip ? new Rect(uv.xMax, uv.y, -uv.width, uv.height) : uv;
            Vector2 size = frame.size * scale;
            DesktopUi.Place(player.rectTransform, new Rect(bottom.x - size.x * center, bottom.y - size.y,
                size.x, size.y));
            player.rectTransform.localRotation = Quaternion.Euler(0, 0, turn);
            decorations.PlaceHat(hat, frame.width, scale, flip);
            TintActor(NightTint);
        }

        private void TintActor(Color tint)
        {
            player.color = tint;
            decorations.TintHat(tint);
        }

        private void StartActivity(Prop prop)
        {
            doing = prop.Action;
            actionTime = 0;
            bitePlayed = false;
            destination = null;
            DisplayWalking(Vector2.zero, 0);
            ClearObjectFocus();
            decorations.ClearHover();
            introArrow.Hide();
            if (prop.Action == RoomAction.Computer)
            {
                hud.gameObject.SetActive(false);
                audio.PlayRoomActivity(GameSound.MonitorZoom);
            }
            else if (prop.Action == RoomAction.Sleep)
            {
                audio.PlayRoomActivity(GameSound.Bedding);
            }
        }

        private void AnimateAction(RoomAction action)
        {
            float duration = action switch
            {
                RoomAction.Snack => 1.75f,
                RoomAction.Pet => 1.48f,
                RoomAction.Sleep => 2.35f,
                _ => 0.56f
            };
            float progress = Mathf.Clamp01(actionTime / duration);
            switch (action)
            {
                case RoomAction.Snack:
                    AnimateSnack(progress);
                    break;
                case RoomAction.Pet:
                    AnimatePet(progress);
                    break;
                case RoomAction.Sleep:
                    AnimateSleep(progress);
                    break;
                case RoomAction.Computer:
                    ZoomToMonitor(progress);
                    break;
            }

            if (progress < 1)
                return;

            doing = null;
            if (action == RoomAction.Computer)
            {
                returnToDesktop();
                return;
            }

            ClearPresentation();
            DisplayWalking(Vector2.zero, 0);
            applyAction(action);
            if (!IsOpen)
                return;

            if (intro == IntroStep.Breakfast && action == RoomAction.Snack)
                ShowIntro(IntroStep.Cat);
            else if (intro == IntroStep.Cat && action == RoomAction.Pet)
            {
                ShowIntro(IntroStep.Computer);
                workMessage();
                Speak("Блин, уже на работе потеряли походу. Пора за комп.");
            }
        }

        private void AnimateSnack(float progress)
        {
            float light = Mathf.Clamp01(progress * 12) * Mathf.Clamp01((1 - progress) * 9);
            bool open = progress >= 0.06f && progress < 0.94f;
            if (open != openFridge.gameObject.activeSelf)
            {
                audio.Play(open ? GameSound.FridgeOpen : GameSound.FridgeClose);
                audio.SetFridgeRunning(open);
            }
            SetFridgeOpen(open, light);

            bool bite = progress > 0.23f && progress < 0.81f && Mathf.Repeat(progress * 4.1f, 1) > 0.23f;
            if (bite && !bitePlayed)
            {
                bitePlayed = true;
                audio.PlayRoomActivity(GameSound.Bite);
            }
            DrawPlayer(bite ? 7 : 6, feet, StandingScale, 0.6f);
            TintActor(Color.Lerp(NightTint, FridgeTint, light));
        }

        private void SetFridgeOpen(bool open, float light)
        {
            fridgePlate.gameObject.SetActive(open);
            openFridge.gameObject.SetActive(open);
            fridge.Shape.enabled = !open;
            decorations.SetFridgeOpen(open);
            fridgeLight.gameObject.SetActive(light > 0);
            fridgeLight.color = new Color(0.54f, 0.79f, 1, 0.55f * light);
        }

        private void AnimatePet(float progress)
        {
            audio.SetCatPurring(progress >= 0.12f && progress < 0.92f);
            shadow.gameObject.SetActive(false);
            bool stroke = progress > 0.14f && progress < 0.87f && Mathf.Repeat(progress * 3.5f, 1) < 0.58f;
            DrawPlayer(stroke ? 9 : 8, new Vector2(759, 725), 1.51f, stroke ? 0.58f : 0.69f);
            ShowMovingCat(new Vector2(stroke ? 3 : 0, stroke ? 3 : 0));
        }

        private void AnimateSleep(float progress)
        {
            shadow.gameObject.SetActive(false);
            float roll = Mathf.Sin(progress * Mathf.PI * 10) * Mathf.Clamp01((0.58f - progress) * 5);
            DrawPlayer(10, new Vector2(600 + roll * 6, 556), 1.90f, 0.5f, turn: roll * 1.8f);
            float moveCat = Mathf.SmoothStep(0, 1, Mathf.Clamp01(progress * 4));
            ShowMovingCat(new Vector2(68 * moveCat, 11 * moveCat + Mathf.Sin(progress * Mathf.PI * 5) * 2));
            float dim = Mathf.Sin(progress * Mathf.PI);
            sleepShade.color = new Color(0.04f, 0.05f, 0.17f, 0.5f * dim);
        }

        private void ShowMovingCat(Vector2 offset)
        {
            catPlate.gameObject.SetActive(true);
            movingCat.gameObject.SetActive(true);
            movingCat.rectTransform.anchoredPosition = new Vector2(CatCorner.x + offset.x, -CatCorner.y + offset.y);
        }

        private void ZoomToMonitor(float progress)
        {
            const float zoom = 7.1f;
            float ease = Mathf.SmoothStep(0, 1, progress);
            float scale = Mathf.Lerp(1, zoom, ease);
            scene.localScale = new Vector3(artScale.x * scale, artScale.y * scale, 1);
            var center = new Vector2(MonitorCenter.x * artScale.x * zoom, -MonitorCenter.y * artScale.y * zoom);
            var viewCenter = new Vector2(viewSize.x / 2, -viewSize.y / 2);
            scene.anchoredPosition = Vector2.Lerp(Vector2.zero, viewCenter - center, ease);

            float actorOpacity = 1 - Mathf.SmoothStep(0, 1, progress * 3);
            Color actorTint = NightTint;
            actorTint.a *= actorOpacity;
            TintActor(actorTint);
            Color shadowTint = ShadowTint;
            shadowTint.a *= actorOpacity;
            shadow.color = shadowTint;

            fade.alpha = 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((progress - 0.76f) * 4.2f));
        }

        public void Dispose()
        {
            decorations.Dispose();
            foreach (Prop prop in props)
            {
                UnityEngine.Object.Destroy(prop.Shape.sprite);
                UnityEngine.Object.Destroy(prop.Highlight.texture);
            }
            UnityEngine.Object.Destroy(glow);
        }
    }
}

