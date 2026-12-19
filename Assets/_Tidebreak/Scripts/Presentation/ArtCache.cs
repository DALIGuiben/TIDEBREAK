using System.Collections.Generic;
using UnityEngine;

namespace Tidebreak
{
    /// <summary>Converts procedural paint canvases into cached runtime sprites.</summary>
    public sealed class ArtCache : MonoBehaviour
    {
        readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        readonly HashSet<Texture2D> ownedTextures = new HashSet<Texture2D>();
        public bool HasAuthoredFlagship { get; private set; }
        Sprite Cached(string key) => sprites.TryGetValue(key, out var sprite) && sprite ? sprite : null;
        public Sprite Get(string key, Canvas canvas, float pixelsPerUnit = 128)
        {
            if (sprites.TryGetValue(key, out var sprite) && sprite) return sprite;
            var texture = new Texture2D(canvas.w, canvas.h, TextureFormat.RGBA32, false, true)
            { name = key, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            ownedTextures.Add(texture);
            texture.SetPixels(canvas.px);
            texture.Apply(false, true);
            sprite = Sprite.Create(texture, new Rect(0, 0, canvas.w, canvas.h), new Vector2(.5f, .5f), pixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = key;
            sprites[key] = sprite;
            return sprite;
        }
        public Sprite Enemy(EnemyKind kind, int size = 128)
        {
            string key = "enemy-" + kind + "-" + size;
            var sprite = Cached(key);
            return sprite ? sprite : Get(key, ArtUnits.Enemy(kind, size));
        }
        public Sprite TowerBase(int tier, bool water, int size = 128)
        {
            string key = "base-" + tier + "-" + water;
            var sprite = Cached(key);
            return sprite ? sprite : Get(key, ArtUnits.TowerBase(tier, water, size));
        }
        public Sprite Tower(TowerKind kind, int tier, int size = 128)
        {
            if (kind == TowerKind.Cannon)
            {
                const string key = "tower-cannon-turret-art-v2";
                if (sprites.TryGetValue(key, out var authored) && authored) return authored;
                var texture = Resources.Load<Texture2D>("TidebreakArt/tower-cannon-turret-v2");
                if (texture)
                {
                    authored = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), texture.width, 0, SpriteMeshType.Tight);
                    authored.name = key;
                    sprites[key] = authored;
                    return authored;
                }
            }
            var towerArt = AuthoredTower(kind);
            if (towerArt) return towerArt;
            string fallbackKey = "tower-" + kind + "-" + tier;
            var sprite = Cached(fallbackKey);
            return sprite ? sprite : Get(fallbackKey, ArtUnits.TowerTurret(kind, tier, size));
        }
        Sprite AuthoredTower(TowerKind kind)
        {
            string key = "tower-art-v2-" + kind;
            if (sprites.TryGetValue(key, out var sprite) && sprite) return sprite;
            var texture = Resources.Load<Texture2D>("TidebreakArt/tower-turrets-v2");
            if (!texture) return null;
            int cellWidth = texture.width / 4, cellHeight = texture.height / 2;
            int cell = Mathf.Min(cellWidth, cellHeight), index = (int)kind;
            int column = index % 4, row = index / 4;
            float x = column * cellWidth + (cellWidth - cell) * .5f;
            float y = (1 - row) * cellHeight + (cellHeight - cell) * .5f;
            sprite = Sprite.Create(texture, new Rect(x, y, cell, cell), new Vector2(.5f, .5f), cell, 0, SpriteMeshType.Tight);
            sprite.name = key;
            sprites[key] = sprite;
            return sprite;
        }
        public Sprite Flagship(int size = 128)
        {
            const string key = "flagship-art-v2";
            if (sprites.TryGetValue(key, out var authored) && authored) { HasAuthoredFlagship = true; return authored; }
            var texture = Resources.Load<Texture2D>("TidebreakArt/flagship-v2");
            if (texture)
            {
                authored = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), texture.width, 0, SpriteMeshType.Tight);
                authored.name = key;
                sprites[key] = authored;
                HasAuthoredFlagship = true;
                return authored;
            }
            return Get("flagship", ArtUnits.Flagship(size));
        }
        public Sprite Jet(int size = 128)
        {
            var sprite = Cached("jet");
            return sprite ? sprite : Get("jet", ArtUnits.Jet(size));
        }
        public Sprite Icon(TowerKind kind, int size = 128)
        {
            string key = "icon-" + kind;
            var sprite = Cached(key);
            return sprite ? sprite : Get(key, ArtUnits.TowerIcon(kind, size));
        }
        public Sprite Glyph(UiGlyph glyph, int size = 64)
        {
            string key = "glyph-" + glyph;
            var sprite = Cached(key);
            return sprite ? sprite : Get(key, ArtMisc.Icon(glyph, size), 64);
        }
        public Sprite Effect(FxArt effect, int size = 64)
        {
            string key = "effect-" + effect;
            var sprite = Cached(key);
            return sprite ? sprite : Get(key, ArtMisc.Effect(effect, size), 64);
        }
        public Sprite Decoration(DecorationArt item, int size = 128)
        {
            string key = "decoration-" + item;
            var sprite = Cached(key);
            return sprite ? sprite : Get(key, ArtMisc.Decoration(item, size), 64);
        }
        public Sprite BuildPad(bool water)
        {
            string key = water ? "build-pad-sea" : "build-pad-land";
            var sprite = Cached(key);
            return sprite ? sprite : Get(key, ArtMisc.BuildPad(water));
        }
        public Sprite Circle(string key, Color color, int size = 64)
        {
            var sprite = Cached(key);
            if (sprite) return sprite;
            var c = new Canvas(size); c.Fill((x, y) => S.Circle(x, y, 0, 0, .94f), color); return Get(key, c);
        }
        public Sprite Island(Island island, Theme theme, int size = 256)
        {
            string key = "island-" + theme + "-" + island.seed + "-" + size;
            if (sprites.TryGetValue(key, out var sprite) && sprite) return sprite;
            var c = new Canvas(size);
            Color sand = ThemeSand(theme), green = ThemeLand(theme);
            Color cliff = theme == Theme.Volcanic ? S.Hex("#382e2b") : theme == Theme.Arctic ? S.Hex("#8aaab0") : S.Hex("#8c6850");
            float bevel = .025f;
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                float nx = (x + .5f) / size * 2 - 1;
                float ny = (y + .5f) / size * 2 - 1;
                float d = island.Distance(island.center + new Vector2(nx * island.rx, ny * island.ry));
                float beach = Mathf.Max(.12f, Mathf.Min(island.rx, island.ry) * .12f);
                if (d > .035f) continue;
                Color col = d > -beach * .65f ? sand : d > -beach * 1.65f ? cliff : green;
                float noise = S.Fbm(nx * 7 + island.seed, ny * 7, island.seed, 3);
                col = Color.Lerp(col * .82f, col * 1.08f, noise);
                if (d < -beach*1.8f && S.Fbm(nx * 11 + island.seed * 3, ny * 11, island.seed + 5, 3) > .66f) col = Color.Lerp(col, ThemeForest(theme), .74f);
                if (d > -bevel && d < .01f) col = Color.Lerp(col, Color.white, .24f);
                c.px[y * size + x] = col;
            }
            return Get(key, c, 128);
        }
        public Texture2D ShoreDepth(MapDef map, int width = 384, int height = 216)
        {
            string key = "depth-" + map.name;
            if (textures.TryGetValue(key, out var cached) && cached) return cached;
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
            {
                var p = new Vector2((x + .5f) / width * 48 - 24, (y + .5f) / height * 27 - 13.5f);
                float depth = Mathf.Clamp01(Mathf.Max(0, map.Land(p)) / 3.5f);
                pixels[y * width + x] = new Color(depth, depth, depth, 1);
            }
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false, true)
            { name = key, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels(pixels); texture.Apply(false, true); textures[key] = texture; return texture;
        }
        public Texture2D CurrentNoise(int size = 128)
        {
            const string key = "current-noise";
            if (textures.TryGetValue(key, out var cached) && cached) return cached;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                float n = S.TileNoise(x / (float)size * 8, y / (float)size * 8, 8, 7421);
                pixels[y * size + x] = new Color(n, n, n, 1);
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
            { name = key, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Repeat };
            texture.SetPixels(pixels); texture.Apply(false, true); textures[key] = texture; return texture;
        }
        public Sprite OceanSurface()
        {
            var c = new Canvas(2); for(int i=0;i<c.px.Length;i++) c.px[i]=Color.white;
            return Get("ocean-surface", c, 1);
        }
        public static Color ThemeWater(Theme t)
        {
            switch (t) { case Theme.Arctic: return S.Hex("#397c96"); case Theme.Volcanic: return S.Hex("#173d49"); case Theme.Night: return S.Hex("#10293f"); case Theme.Storm: return S.Hex("#225064"); case Theme.Sunset: return S.Hex("#347b88"); default: return S.Hex("#126782"); }
        }
        static Color ThemeSand(Theme t) => t == Theme.Arctic ? S.Hex("#c8e3dc") : t == Theme.Volcanic ? S.Hex("#51483e") : S.Hex("#e8cf9b");
        static Color ThemeLand(Theme t) => t == Theme.Arctic ? S.Hex("#71958e") : t == Theme.Volcanic ? S.Hex("#3d514b") : S.Hex("#60896a");
        static Color ThemeForest(Theme t) => t == Theme.Arctic ? S.Hex("#3a6665") : t == Theme.Volcanic ? S.Hex("#252f32") : S.Hex("#315f4d");
        void OnDestroy() { foreach (var sprite in sprites.Values) if (sprite) Destroy(sprite); foreach (var tex in ownedTextures) if (tex) Destroy(tex); foreach (var tex in textures.Values) if (tex) Destroy(tex); sprites.Clear(); textures.Clear(); ownedTextures.Clear(); }
    }
}
