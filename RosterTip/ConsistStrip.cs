using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Model;
using UI;
using UnityEngine;
using UnityEngine.UI;

namespace RosterTip
{
    // A row of car icons in the callout, drawn like Map Enhancer's map: an outlined box for
    // each car tinted by where it's going, engines pointed at their front, and a steam engine's
    // tender butted against it so the pair share one dividing line.
    internal sealed class ConsistStrip : MonoBehaviour
    {
        private const int PerRow = 12;
        private const float CarWidth = 24f;
        private const float CarHeight = 10f;
        private const float Gap = 3f;
        private const float RowGap = 4f;
        // Longer trains than this (two full rows) are drawn as small pips instead, like the game's
        // own train display under the engine's name.
        private const int CompactOver = PerRow * 2;
        private const int PipsPerRow = 34;
        private const float PipWidth = 7f, PipHeight = 10f, PipGap = 2f, PipRowGap = 3f;

        private static readonly AccessTools.FieldRef<TrainBrakeDisplay, Sprite> CarTile =
            AccessTools.FieldRefAccess<TrainBrakeDisplay, Sprite>("carTile");
        private static readonly AccessTools.FieldRef<TrainBrakeDisplay, Sprite> LocomotiveTile =
            AccessTools.FieldRefAccess<TrainBrakeDisplay, Sprite>("locomotiveTile");
        private static Sprite _carPip, _enginePip;
        private static bool _pipsFromGame;

        // Sprites are drawn at twice the icon size.
        private const int TexWidth = 48, TexHeight = 20, Border = 3, PointLength = 9;
        private const float Radius = 5f;
        // Engine and tender overlap by one border so their two outlines draw as one line.
        private const float JoinOverlap = Border * CarWidth / TexWidth;

        private enum End { Round, Square, Point }

        private static readonly Dictionary<(End, End), Sprite> Sprites = new Dictionary<(End, End), Sprite>();

        private RectTransform _rect;
        private LayoutElement _layout;
        private readonly List<Image> _icons = new List<Image>();

        public static ConsistStrip Create(Transform parent, int siblingIndex)
        {
            GameObject go = new GameObject("RosterTip Consist", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.transform.SetSiblingIndex(siblingIndex);
            ConsistStrip strip = go.AddComponent<ConsistStrip>();
            strip._rect = (RectTransform)go.transform;
            strip._layout = go.AddComponent<LayoutElement>();
            go.SetActive(false);
            return strip;
        }

        public void Show(List<Car> cars)
        {
            gameObject.SetActive(true);
            if (cars.Count > CompactOver)
            {
                ShowPips(cars);
                return;
            }
            End[] left = new End[cars.Count];
            End[] right = new End[cars.Count];
            for (int i = 0; i < cars.Count; i++)
                left[i] = right[i] = End.Round;
            for (int i = 0; i < cars.Count; i++)
            {
                Car car = cars[i];
                if (!car.IsLocomotive)
                    continue;
                bool frontRight = FrontIsRight(cars, i);
                if (frontRight)
                    right[i] = End.Point;
                else
                    left[i] = End.Point;
                // The tender sits behind the engine; square off the ends where they meet.
                if (frontRight && i > 0 && Consist.IsTenderOf(cars[i - 1], car))
                    left[i] = right[i - 1] = End.Square;
                else if (!frontRight && i + 1 < cars.Count && Consist.IsTenderOf(cars[i + 1], car))
                    right[i] = left[i + 1] = End.Square;
            }

            float x = 0f, width = 0f;
            int row = 0, inRow = 0;
            for (int i = 0; i < cars.Count; i++)
            {
                bool joined = i > 0 && right[i - 1] == End.Square && left[i] == End.Square;
                if (inRow >= PerRow && !joined)
                {
                    row++;
                    inRow = 0;
                    x = 0f;
                }
                else if (inRow > 0)
                {
                    x += joined ? -JoinOverlap : Gap;
                }
                Image icon = Icon(i);
                Car car = cars[i];
                RectTransform rt = icon.rectTransform;
                rt.anchoredPosition = new Vector2(x + CarWidth / 2f, -(row * (CarHeight + RowGap) + CarHeight / 2f));
                rt.sizeDelta = new Vector2(CarWidth, CarHeight);
                icon.sprite = CarSprite(left[i], right[i]);
                icon.color = !car.IsLocomotive && ConsistInfo.TryGetDestination(car, out _, out Color color, out _) ? color : Color.white;
                icon.gameObject.SetActive(true);
                x += CarWidth;
                width = Mathf.Max(width, x);
                inRow++;
            }
            for (int i = cars.Count; i < _icons.Count; i++)
                _icons[i].gameObject.SetActive(false);

            float height = cars.Count > 0 ? (row + 1) * (CarHeight + RowGap) - RowGap : 0f;
            _layout.minWidth = _layout.preferredWidth = width;
            _layout.minHeight = _layout.preferredHeight = height;
            _rect.sizeDelta = new Vector2(width, height);
        }

        // A long train as rows of small pips: the game's own car and engine tiles, cars tinted by
        // where they're going.
        private void ShowPips(List<Car> cars)
        {
            FindPipSprites();
            int rows = (cars.Count + PipsPerRow - 1) / PipsPerRow;
            float width = 0f;
            for (int i = 0; i < cars.Count; i++)
            {
                int row = i / PipsPerRow, col = i % PipsPerRow;
                Car car = cars[i];
                Image icon = Icon(i);
                RectTransform rt = icon.rectTransform;
                float x = col * (PipWidth + PipGap);
                rt.anchoredPosition = new Vector2(x + PipWidth / 2f, -(row * (PipHeight + PipRowGap) + PipHeight / 2f));
                rt.sizeDelta = new Vector2(PipWidth, PipHeight);
                bool engine = car.IsLocomotive || car.CarType.IsTender;
                icon.sprite = engine ? _enginePip ?? _carPip : _carPip;
                icon.color = !engine && ConsistInfo.TryGetDestination(car, out _, out Color color, out _) ? color : Color.white;
                icon.gameObject.SetActive(true);
                width = Mathf.Max(width, x + PipWidth);
            }
            for (int i = cars.Count; i < _icons.Count; i++)
                _icons[i].gameObject.SetActive(false);
            float height = rows * (PipHeight + PipRowGap) - PipRowGap;
            _layout.minWidth = _layout.preferredWidth = width;
            _layout.minHeight = _layout.preferredHeight = height;
            _rect.sizeDelta = new Vector2(width, height);
        }

        // The game's tiles from its train display, or a plain rounded pip if it can't be found.
        private static void FindPipSprites()
        {
            if (_pipsFromGame && _carPip != null)
                return;
            TrainBrakeDisplay display = FindObjectsByType<TrainBrakeDisplay>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
            if (display != null && CarTile(display) != null)
            {
                _carPip = CarTile(display);
                _enginePip = LocomotiveTile(display);
                _pipsFromGame = true;
                return;
            }
            // Not made yet: draw our own for now and look again next time.
            _carPip = CarSprite(End.Round, End.Round);
            _enginePip = null;
        }

        // Whether the engine at index i faces toward the end of the list. Its front is whichever
        // logical end FrontIsA names; see which neighbor, if any, is coupled there.
        private static bool FrontIsRight(List<Car> cars, int i)
        {
            Car engine = cars[i];
            Car atFront = engine.CoupledTo(engine.FrontIsA ? Car.LogicalEnd.A : Car.LogicalEnd.B);
            if (atFront != null)
                return i + 1 < cars.Count && atFront == cars[i + 1];
            // Nothing on the front: it faces the open end of the train.
            return i == cars.Count - 1 && i > 0;
        }

        public void Hide() => gameObject.SetActive(false);

        private Image Icon(int index)
        {
            while (_icons.Count <= index)
            {
                GameObject go = new GameObject("Car", typeof(RectTransform));
                go.transform.SetParent(transform, false);
                Image image = go.AddComponent<Image>();
                image.raycastTarget = false;
                image.preserveAspect = false;
                RectTransform rt = image.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                _icons.Add(image);
            }
            return _icons[index];
        }

        // A white outline, tinted per car, with each end rounded, square or pointed.
        private static Sprite CarSprite(End left, End right)
        {
            if (Sprites.TryGetValue((left, right), out Sprite cached) && cached != null)
                return cached;
            const int samples = 4;
            Texture2D texture = new Texture2D(TexWidth, TexHeight, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[TexWidth * TexHeight];
            for (int y = 0; y < TexHeight; y++)
            {
                for (int x = 0; x < TexWidth; x++)
                {
                    int hits = 0;
                    for (int sy = 0; sy < samples; sy++)
                    {
                        for (int sx = 0; sx < samples; sx++)
                        {
                            float px = x + (sx + 0.5f) / samples;
                            float py = y + (sy + 0.5f) / samples;
                            if (Inside(px, py, left, right, 0f) && !Inside(px, py, left, right, Border))
                                hits++;
                        }
                    }
                    pixels[y * TexWidth + x] = new Color(1f, 1f, 1f, hits / (float)(samples * samples));
                }
            }
            texture.SetPixels(pixels);
            texture.Apply();
            texture.hideFlags = HideFlags.HideAndDontSave;
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, TexWidth, TexHeight), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            Sprites[(left, right)] = sprite;
            return sprite;
        }

        // Whether (px, py) is inside the shape shrunk by inset on every side.
        private static bool Inside(float px, float py, End left, End right, float inset)
        {
            float x0 = inset, x1 = TexWidth - inset, y0 = inset, y1 = TexHeight - inset;
            if (px < x0 || px > x1 || py < y0 || py > y1)
                return false;
            return InsideEnd(px - x0, py, left, inset) && InsideEnd(x1 - px, py, right, inset);
        }

        // d is the distance in from this end's (inset) edge.
        private static bool InsideEnd(float d, float py, End end, float inset)
        {
            float half = TexHeight / 2f;
            float fromMid = Mathf.Abs(py - half);
            switch (end)
            {
                case End.Point:
                    // Sides of the point meet at the tip; shrinking moves them in by inset, which
                    // along x is inset / sin of the half-angle.
                    float slope = PointLength / half;
                    float shift = inset * (Mathf.Sqrt(1f + slope * slope) - 1f);
                    return d - shift >= slope * fromMid - 0.0001f || fromMid > half;
                case End.Round:
                    float r = Mathf.Max(Radius - inset, 0.5f);
                    float edge = half - inset;
                    if (d >= r || fromMid <= edge - r)
                        return true;
                    float dx = r - d, dy = fromMid - (edge - r);
                    return dx * dx + dy * dy <= r * r;
                default:
                    return true;
            }
        }

        public static void ReleaseSprite()
        {
            _carPip = _enginePip = null;
            _pipsFromGame = false;
            foreach (Sprite sprite in Sprites.Values)
            {
                if (sprite == null)
                    continue;
                Destroy(sprite.texture);
                Destroy(sprite);
            }
            Sprites.Clear();
        }
    }
}
