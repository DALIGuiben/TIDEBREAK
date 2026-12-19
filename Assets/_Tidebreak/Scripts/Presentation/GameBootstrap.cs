using System.Collections.Generic;
using UnityEngine;

namespace Tidebreak
{
    [DefaultExecutionOrder(-100)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        enum AppScreen { Title, Campaign, Battle, Pause, Results, Tech, Intel, Settings }
        sealed class Actor
        {
            public Transform root;
            public SpriteRenderer body, shadow, wake, turret, healthBack, healthFill;
            public float bob;
        }
        sealed class MenuShip { public Actor actor; public float y, phase, speed; }
        sealed class Beacon { public LineRenderer line; public Vector2 origin; public float phase; }
        readonly Dictionary<Enemy, Actor> enemyActors = new Dictionary<Enemy, Actor>();
        readonly Dictionary<Tower, Actor> towerActors = new Dictionary<Tower, Actor>();
        readonly List<LineRenderer> laneLines = new List<LineRenderer>();
        readonly List<GameObject> mapObjects = new List<GameObject>();
        readonly List<SpriteRenderer> projectileActors = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> routeArrows = new List<SpriteRenderer>();
        readonly List<MenuShip> menuShips = new List<MenuShip>();
        readonly List<Beacon> beaconRays = new List<Beacon>();
        readonly List<Material> sceneMaterials = new List<Material>();
        SpriteRenderer rangePreview;
        SpriteRenderer suggestedSiteMarker;
        readonly Rect[] uiRects = new Rect[64];
        int uiRectCount, missionIndex, selectedSite = -1, selectedTower = -1, speed = 1, activeAbility = -1, intelTab;
        int pendingTower = -1;
        float time, bannerTimer, shake;
        Vector2 cameraCenter, lastCloseCenter, pointerStart, pointerPrevious;
        float cameraSize = 9.6f, lastCloseSize = 6f;
        bool cameraOverview, pointerOnUi, pointerDragged, pinchActive;
        int lastTouchFrame = -99;
        string banner = "";
        bool flagshipMoveMode;
        AppScreen screen = AppScreen.Title;
        bool introVisible;
        int tutorialStep;
        Battle battle;
        SaveService saves;
        SaveData save;
        Camera cam;
        ArtCache art;
        Audio sound;
        Fx fx;
        Material lineMat;
        GUIStyle title, heading, cardHeading, body, small, button, card;

        static readonly Color Gold = S.Hex("#f2c14e");
        static readonly Color Cyan = S.Hex("#46d8ed");
        static readonly Color Ink = S.Hex("#101d2c");
        static readonly Color White = S.Hex("#f0f5f9");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void EnsureBootstrap()
        {
            if (FindAnyObjectByType<GameBootstrap>()) return;
            new GameObject("TIDEBREAK Bootstrap").AddComponent<GameBootstrap>();
        }

        void Awake()
        {
            useGUILayout = false;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            saves = new SaveService(Application.persistentDataPath);
            save = saves.Load();
            art = GetComponent<ArtCache>();
            if (!art) art = gameObject.AddComponent<ArtCache>();
            sound = GetComponent<Audio>();
            if (!sound) sound = gameObject.AddComponent<Audio>();
            fx = GetComponent<Fx>();
            if (!fx) fx = gameObject.AddComponent<Fx>();
            cam = Camera.main;
            if (!cam) { cam = new GameObject("Tidebreak Camera").AddComponent<Camera>(); cam.tag = "MainCamera"; }
            cam.orthographic = true;
            cam.orthographicSize = cameraSize;
            cam.transform.position = new Vector3(0, 0, -20);
            cam.backgroundColor = ArtCache.ThemeWater(Theme.Tropical);
            lineMat = new Material(Shader.Find("Sprites/Default"));
            BuildMenuScene();
        }

        void Update()
        {
            time += Time.unscaledDeltaTime;
            if (screen == AppScreen.Title || screen == AppScreen.Campaign || screen == AppScreen.Tech || screen == AppScreen.Intel || screen == AppScreen.Settings)
            {
                if (menuShips.Count == 0) BuildMenuScene();
                AnimateMenuShips();
            }
            foreach(var beacon in beaconRays)if(beacon.line)
            {
                Vector2 dir=new Vector2(Mathf.Cos(time*.32f+beacon.phase),Mathf.Sin(time*.32f+beacon.phase));
                beacon.line.SetPosition(0,beacon.origin); beacon.line.SetPosition(1,beacon.origin+dir*5.5f);
            }
            if(fx) shake=Mathf.Max(shake,fx.Shake);
            if(fx) { fx.DamageNumbers=save.damageNumbers; fx.ScreenShake=save.screenShake; fx.ReducedMotion=!save.screenShake; }
            if(sound) { sound.sfxVolume=save.sfxVolume; sound.musicVolume=save.musicVolume; sound.SetMusic(screen==AppScreen.Battle||screen==AppScreen.Pause||screen==AppScreen.Results); }
            if (bannerTimer > 0) bannerTimer -= Time.unscaledDeltaTime;
            if (shake > 0) shake = Mathf.MoveTowards(shake, 0, Time.unscaledDeltaTime * 2.5f);
            if (screen == AppScreen.Battle && battle != null)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace)) { screen = AppScreen.Pause; Persist(); }
                if (Input.GetKeyDown(KeyCode.Alpha1)) speed = 1;
                if (Input.GetKeyDown(KeyCode.Alpha2)) speed = 2;
                HandleBattleInput();
                if (!battle.Over && !introVisible) battle.Tick(Time.deltaTime * speed);
                if (missionIndex == 0 && tutorialStep == 2 && battle.WavesCleared > 0) tutorialStep = 3;
                DrainEvents();
                SyncBattleView();
                if (battle.Over) CompleteBattle();
            }
            else if (Input.GetKeyDown(KeyCode.Escape) && screen != AppScreen.Title) screen = AppScreen.Title;
            if (suggestedSiteMarker)
            {
                bool show = battle != null && screen == AppScreen.Battle && !introVisible && missionIndex == 0 && tutorialStep == 0 && battle.towers[0] == null;
                suggestedSiteMarker.enabled = show;
                if (show) suggestedSiteMarker.transform.position = battle.map.sites[0] + Vector2.up * (.55f + Mathf.Sin(time * 3.2f) * .07f);
            }
            ApplyCameraPose();
        }

        void ApplyCameraPose()
        {
            if (!cam) return;
            bool battleView = battle != null && (screen == AppScreen.Battle || screen == AppScreen.Pause || screen == AppScreen.Results);
            cam.orthographicSize = battleView ? cameraSize : 9.6f;
            Vector2 center = battleView ? cameraCenter : Vector2.zero;
            if (battleView && screen == AppScreen.Battle && shake > 0)
                center += new Vector2(Mathf.Sin(time * 59), Mathf.Cos(time * 67)) * shake;
            cam.transform.position = new Vector3(center.x, center.y, -20);
        }

        void ZoomAt(Vector2 position, float size)
        {
            Vector2 before = cam.ScreenToWorldPoint(position);
            cameraSize = Mathf.Clamp(size, 4.8f, Mathf.Min(11.5f, 23.8f / Mathf.Max(1.2f, cam.aspect)));
            ApplyCameraPose();
            Vector2 after = cam.ScreenToWorldPoint(position);
            cameraCenter = ClampCameraCenter(cameraCenter + before - after);
            cameraOverview = false;
            ApplyCameraPose();
        }

        Vector2 ClampCameraCenter(Vector2 value)
        {
            float halfWidth = cameraSize * cam.aspect;
            float x = halfWidth >= 24 ? 0 : Mathf.Clamp(value.x, -24 + halfWidth, 24 - halfWidth);
            float y = cameraSize >= 13.5f ? 0 : Mathf.Clamp(value.y, -13.5f + cameraSize, 13.5f - cameraSize);
            return new Vector2(x, y);
        }

        void ToggleOverview()
        {
            if (cameraOverview) { cameraCenter = lastCloseCenter; cameraSize = lastCloseSize; cameraOverview = false; }
            else
            {
                lastCloseCenter = cameraCenter; lastCloseSize = cameraSize;
                Vector2 min = battle.map.harbor, max = battle.map.harbor;
                for (int i = 0; i < battle.map.sites.Length; i++) Encapsulate(battle.map.sites[i], ref min, ref max);
                for (int i = 0; i < battle.map.islands.Length; i++)
                {
                    Island island = battle.map.islands[i];
                    Encapsulate(island.center - new Vector2(island.rx, island.ry), ref min, ref max);
                    Encapsulate(island.center + new Vector2(island.rx, island.ry), ref min, ref max);
                }
                foreach (var lane in battle.map.Sea) foreach (var point in lane.points) Encapsulate(point, ref min, ref max);
                foreach (var lane in battle.map.Air) foreach (var point in lane.points) Encapsulate(point, ref min, ref max);
                const float margin = 1.4f;
                Vector2 half = (max - min) * .5f + Vector2.one * margin;
                cameraSize = Mathf.Clamp(Mathf.Max(half.y, half.x / Mathf.Max(1.1f, cam.aspect)), 6f, 11.5f);
                cameraCenter = (min + max) * .5f;
                cameraOverview = true;
            }
            ApplyCameraPose();
        }

        static void Encapsulate(Vector2 point, ref Vector2 min, ref Vector2 max)
        {
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }

        void HandleBattleInput()
        {
            if (Input.touchCount >= 2)
            {
                lastTouchFrame = Time.frameCount;
                pinchActive = true;
                Touch a = Input.GetTouch(0), b = Input.GetTouch(1);
                if (pointerOnUi || PointerOnUi(a.position) || PointerOnUi(b.position)) return;
                Vector2 center = (a.position + b.position) * .5f;
                float previous = Vector2.Distance(a.position - a.deltaPosition, b.position - b.deltaPosition);
                float current = Vector2.Distance(a.position, b.position);
                if (previous > 12 && current > 12) ZoomAt(center, cameraSize * previous / current);
                Vector2 move = (a.deltaPosition + b.deltaPosition) * .5f;
                cameraCenter = ClampCameraCenter(cameraCenter - move * (cameraSize * 2 / Screen.height));
                ApplyCameraPose();
                return;
            }
            if (Input.touchCount == 1)
            {
                lastTouchFrame = Time.frameCount;
                Touch touch = Input.GetTouch(0);
                if (pinchActive) return;
                if (touch.phase == TouchPhase.Began)
                { pointerStart = pointerPrevious = touch.position; pointerOnUi = PointerOnUi(touch.position); pointerDragged = false; }
                else if (touch.phase == TouchPhase.Moved && !pointerOnUi)
                {
                    if (Vector2.Distance(touch.position, pointerStart) > 18) pointerDragged = true;
                    if (pointerDragged) { cameraCenter = ClampCameraCenter(cameraCenter - (touch.position - pointerPrevious) * (cameraSize * 2 / Screen.height)); cameraOverview = false; ApplyCameraPose(); }
                    pointerPrevious = touch.position;
                }
                else if (touch.phase == TouchPhase.Ended && !pointerDragged && !pointerOnUi && Vector2.Distance(touch.position, pointerStart) < 18)
                    WorldTap(touch.position);
                return;
            }
            pinchActive = false;
            if (Time.frameCount - lastTouchFrame <= 2) return;
            if (Input.mouseScrollDelta.y != 0 && !PointerOnUi(Input.mousePosition))
                ZoomAt(Input.mousePosition, cameraSize * Mathf.Pow(.87f, Input.mouseScrollDelta.y));
            if (Input.GetMouseButtonDown(0))
            { pointerStart = pointerPrevious = Input.mousePosition; pointerOnUi = PointerOnUi(pointerStart); pointerDragged = false; }
            if (Input.GetMouseButton(0) && !pointerOnUi)
            {
                Vector2 p = Input.mousePosition;
                if (Vector2.Distance(p, pointerStart) > 12) pointerDragged = true;
                if (pointerDragged) { cameraCenter = ClampCameraCenter(cameraCenter - (p - pointerPrevious) * (cameraSize * 2 / Screen.height)); cameraOverview = false; ApplyCameraPose(); }
                pointerPrevious = p;
            }
            if (Input.GetMouseButtonUp(0) && !pointerDragged && !pointerOnUi) WorldTap(Input.mousePosition);
        }

        void StartMission(int index, bool endless = false)
        {
            missionIndex = Mathf.Clamp(index, 0, Campaign.Missions.Length - 1);
            var modifiers = Campaign.FromTech(save.tech);
            battle = new Battle(Campaign.Missions[missionIndex], modifiers, endless, 31415 + missionIndex);
            screen = AppScreen.Battle; selectedSite = selectedTower = -1; activeAbility = -1; pendingTower = -1; flagshipMoveMode = false;
            cameraCenter = missionIndex == 0 ? new Vector2(-7, 1.45f) : (battle.map.Sea[0].points[0] + battle.map.sites[0]) * .5f;
            cameraSize = 6f; cameraOverview = false; ApplyCameraPose();
            introVisible = (save.introsSeen & (1 << missionIndex)) == 0;
            tutorialStep = missionIndex == 0 ? 0 : 3;
            CreateBattlefield();
            banner = battle.mission.name; bannerTimer = 3f;
        }

        void ClearWorld()
        {
            foreach (var item in mapObjects) if (item) Destroy(item);
            foreach (var pair in enemyActors) if (pair.Value.root) Destroy(pair.Value.root.gameObject);
            foreach (var pair in towerActors) if (pair.Value.root) Destroy(pair.Value.root.gameObject);
            foreach (var item in projectileActors) if (item) Destroy(item.gameObject);
            mapObjects.Clear(); enemyActors.Clear(); towerActors.Clear(); laneLines.Clear(); projectileActors.Clear(); routeArrows.Clear(); menuShips.Clear(); beaconRays.Clear();
            foreach(var material in sceneMaterials)if(material)Destroy(material); sceneMaterials.Clear(); rangePreview=null; suggestedSiteMarker=null;
        }

        void BuildMenuScene()
        {
            ClearWorld();
            var map = Campaign.Missions[0].map;
            cam.backgroundColor = ArtCache.ThemeWater(map.theme);
            var ocean = new GameObject("TIDEBREAK title ocean"); ocean.transform.position = Vector3.forward * 8;
            ocean.transform.localScale = new Vector3(24,13.5f,1);
            var renderer = ocean.AddComponent<SpriteRenderer>(); renderer.sprite = art.OceanSurface(); renderer.sortingOrder = -20; mapObjects.Add(ocean);
            var shader = Resources.Load<Shader>("TidebreakOcean");
            if (shader && shader.isSupported)
            {
                var material = new Material(shader); material.SetTexture("_DepthTex", art.ShoreDepth(map)); material.SetTexture("_NoiseTex", art.CurrentNoise());
                material.SetColor("_Deep", ArtCache.ThemeWater(map.theme)); material.SetColor("_Shallow", S.Hex("#258c91")); material.SetColor("_Foam", S.Hex("#b9eee1")); renderer.sharedMaterial = material; sceneMaterials.Add(material);
            }
            foreach (var island in map.islands)
            {
                var go = new GameObject("Tropical island"); go.transform.position = island.center; go.transform.localScale = new Vector3(island.rx,island.ry,1);
                var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = art.Island(island,map.theme); sr.sortingOrder = -5; mapObjects.Add(go);
                AddIslandDecorations(island,map.theme,island.seed);
            }
            AddHarborBuildings(map.harbor);
            var positions = new[] { new Vector2(-13,-5.8f), new Vector2(12,5.5f), new Vector2(-14,3.8f) };
            var types = new[] { EnemyKind.Raider, EnemyKind.Frigate, EnemyKind.Drone };
            for (int n=0;n<positions.Length;n++)
            {
                var actor = MakeActor("Tidebreak title ship",positions[n],n==0?art.Flagship():art.Enemy(types[n]),n==0?Color.white:new Color(.86f,.46f,.39f),5,n==1?.72f:.56f,true);
                mapObjects.Add(actor.root.gameObject); menuShips.Add(new MenuShip { actor=actor,y=positions[n].y,phase=n*8.3f,speed=n==1?2.8f:2.1f });
            }
        }

        void AnimateMenuShips()
        {
            foreach (var ship in menuShips)
            {
                if (!ship.actor.root) continue;
                float x = Mathf.Repeat(time * ship.speed + ship.phase, 28) - 14;
                ship.actor.root.position = new Vector2(x,ship.y+Mathf.Sin(time*.62f+ship.phase)*.22f);
                ship.actor.root.rotation = Quaternion.identity;
            }
        }

        void CreateBattlefield()
        {
            ClearWorld();
            var map = battle.map;
            if(fx)fx.SetWeather(battle.mission.weather);
            cam.backgroundColor = ArtCache.ThemeWater(map.theme);
            var ocean = new GameObject("Animated ocean");
            ocean.transform.position = Vector3.forward * 8;
            ocean.transform.localScale = new Vector3(24, 13.5f, 1);
            var oceanRenderer = ocean.AddComponent<SpriteRenderer>();
            oceanRenderer.sprite = art.OceanSurface(); oceanRenderer.sortingOrder = -20;
            var oceanShader = Resources.Load<Shader>("TidebreakOcean");
            if (oceanShader && oceanShader.isSupported)
            {
                var oceanMaterial = new Material(oceanShader);
                oceanMaterial.SetTexture("_DepthTex", art.ShoreDepth(map));
                oceanMaterial.SetTexture("_NoiseTex", art.CurrentNoise());
                oceanMaterial.SetColor("_Deep", ArtCache.ThemeWater(map.theme));
                oceanMaterial.SetColor("_Shallow", Color.Lerp(ArtCache.ThemeWater(map.theme), S.Hex("#20b8b0"), .53f));
                oceanMaterial.SetColor("_Foam", S.Hex("#a3ede1"));
                oceanRenderer.sharedMaterial = oceanMaterial;
                sceneMaterials.Add(oceanMaterial);
                mapObjects.Add(ocean);
            }
            else
            {
                oceanRenderer.color = ArtCache.ThemeWater(map.theme);
                mapObjects.Add(ocean);
            }
            for (int i = 0; i < map.islands.Length; i++)
            {
                var island = map.islands[i];
                var root = new GameObject("Island " + (i + 1));
                root.transform.position = island.center;
                root.transform.localScale = new Vector3(island.rx, island.ry, 1);
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = art.Island(island, map.theme);
                sr.sortingOrder = -5;
                mapObjects.Add(root);
                AddIslandDecorations(island, map.theme, i);
            }
            foreach (var lane in map.Sea)
            {
                var entry = new GameObject("Enemy entrance buoy");
                entry.transform.position = lane.points[0] + Vector2.right * .55f;
                var marker = entry.AddComponent<SpriteRenderer>(); marker.sprite = art.Glyph(UiGlyph.Skull);
                marker.color = new Color(1f,.38f,.25f,.95f); marker.sortingOrder = 2;
                entry.transform.localScale = Vector3.one * .72f; mapObjects.Add(entry);
            }
            for (int i = 0; i < map.sites.Length; i++)
            {
                var root = new GameObject("Build Site " + (i + 1)); root.transform.position = map.sites[i];
                var sr = root.AddComponent<SpriteRenderer>(); sr.sprite = art.BuildPad(map.IsWater(map.sites[i])); sr.color = i == 0 && missionIndex == 0 ? new Color(1f,.96f,.72f) : Color.white; sr.sortingOrder = 1; root.transform.localScale = Vector3.one * 1.35f;
                mapObjects.Add(root);
            }
            if (missionIndex == 0)
            {
                var marker = new GameObject("Suggested build site pennant");
                marker.transform.position = map.sites[0] + Vector2.up * .55f;
                suggestedSiteMarker = marker.AddComponent<SpriteRenderer>();
                suggestedSiteMarker.sprite = art.Effect(FxArt.Chevron);
                suggestedSiteMarker.color = Gold;
                suggestedSiteMarker.sortingOrder = 6;
                marker.transform.localScale = Vector3.one * .72f;
                marker.transform.rotation = Quaternion.Euler(0, 0, -90);
                mapObjects.Add(marker);
            }
            var harbor = new GameObject("Port Azure"); harbor.transform.position = map.harbor;
            var hrs = harbor.AddComponent<SpriteRenderer>(); hrs.sprite = art.Glyph(UiGlyph.Shield); hrs.color = new Color(.98f,.77f,.36f); hrs.sortingOrder = 1; harbor.transform.localScale = Vector3.one * .72f;
            mapObjects.Add(harbor);
            var range = new GameObject("Selected defense range"); rangePreview = range.AddComponent<SpriteRenderer>();
            rangePreview.sprite = art.Effect(FxArt.Ring); rangePreview.color = new Color(.4f,.93f,1,.38f); rangePreview.sortingOrder = 3; rangePreview.enabled = false;
            mapObjects.Add(range);
            AddHarborBuildings(map.harbor);
            if (battle.flagship != null) CreateFlagship();
        }

        void AddIslandDecorations(Island island, Theme theme, int index)
        {
            var rng = new System.Random(island.seed * 911 + index * 71);
            DecorationArt[] kinds = theme == Theme.Arctic
                ? new[] { DecorationArt.Pine, DecorationArt.Rock, DecorationArt.Floe }
                : theme == Theme.Volcanic
                    ? new[] { DecorationArt.CharredTree, DecorationArt.Rock, DecorationArt.Lava }
                    : new[] { DecorationArt.Palm, DecorationArt.House, DecorationArt.Rock };
            int count = 4 + index % 3;
            for (int n = 0; n < count; n++)
            {
                float angle = (float)(rng.NextDouble() * Mathf.PI * 2);
                float radius = .18f + (float)rng.NextDouble() * .43f;
                var p = island.center + new Vector2(Mathf.Cos(angle) * island.rx * radius, Mathf.Sin(angle) * island.ry * radius);
                var go = new GameObject("Island detail"); go.transform.position = p;
                var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = art.Decoration(kinds[rng.Next(kinds.Length)]); sr.sortingOrder = -4;
                go.transform.localScale = Vector3.one * (.28f + (float)rng.NextDouble() * .2f);
                mapObjects.Add(go);
            }
        }

        void AddHarborBuildings(Vector2 harbor)
        {
            DecorationArt[] buildings = { DecorationArt.Warehouse, DecorationArt.House, DecorationArt.Lighthouse, DecorationArt.Pier };
            Vector2[] offsets = { new Vector2(-.72f,.32f), new Vector2(.48f,.68f), new Vector2(.68f,-.28f), new Vector2(-.48f,-.46f) };
            for (int i = 0; i < buildings.Length; i++)
            {
                var go = new GameObject("Harbor " + buildings[i]); go.transform.position = harbor + offsets[i];
                var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = art.Decoration(buildings[i]); sr.sortingOrder = 2 + i;
                go.transform.localScale = Vector3.one * (i == 2 ? .38f : .28f); mapObjects.Add(go);
            }
            Vector2 lighthouse=harbor+offsets[2]; var rayGo=new GameObject("Lighthouse beacon");
            var ray=rayGo.AddComponent<LineRenderer>(); ray.sharedMaterial=lineMat; ray.positionCount=2; ray.useWorldSpace=true;
            ray.startWidth=.025f; ray.endWidth=.24f; ray.startColor=new Color(1,.88f,.53f,.12f); ray.endColor=new Color(1,.88f,.53f,.34f); ray.sortingOrder=0;
            beaconRays.Add(new Beacon{line=ray,origin=lighthouse,phase=0}); mapObjects.Add(rayGo);
        }

        void AddRouteArrows(Lane[] lanes)
        {
            foreach (var lane in lanes)
            {
                for (float d = 1.2f; d < lane.length - .8f; d += 2.4f)
                {
                    var p = lane.Sample(d, out var direction);
                    var go = new GameObject("Lane direction marker");
                    var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = art.Effect(FxArt.Chevron); sr.color = new Color(.73f,.97f,.95f,.5f); sr.sortingOrder = -2;
                    sr.transform.position = p; sr.transform.rotation = Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
                    sr.transform.localScale = Vector3.one * .25f; routeArrows.Add(sr); mapObjects.Add(go);
                }
            }
        }

        LineRenderer CreateLane(Lane lane, Color color, float width, int order, string name)
        {
            var go = new GameObject(name); mapObjects.Add(go);
            var lr = go.AddComponent<LineRenderer>(); lr.sharedMaterial = lineMat; lr.useWorldSpace = true;
            lr.positionCount = lane.points.Length; lr.startWidth = lr.endWidth = width;
            lr.startColor = lr.endColor = color; lr.sortingOrder = order;
            for (int i = 0; i < lane.points.Length; i++) lr.SetPosition(i, lane.points[i]);
            return lr;
        }

        Actor MakeActor(string name, Vector2 pos, Sprite sprite, Color tint, int order, float scale, bool shadow)
        {
            var root = new GameObject(name).transform; root.position = pos;
            var actor = new Actor { root = root, bob = Random.value * 6.28f };
            if (shadow)
            {
                var sh = new GameObject("Water shadow").AddComponent<SpriteRenderer>(); sh.transform.SetParent(root, false); sh.transform.localPosition = new Vector3(.10f,-.13f,.1f);
                sh.sprite = sprite; sh.color = new Color(.015f,.035f,.06f,.4f); sh.sortingOrder = 4; sh.transform.localScale = new Vector3(scale*1.18f,scale*.86f,1); actor.shadow = sh;
            }
            var sr = new GameObject("Hull").AddComponent<SpriteRenderer>(); sr.transform.SetParent(root, false); sr.sprite = sprite; sr.color = tint; sr.sortingOrder = order; sr.transform.localScale = Vector3.one * scale; actor.body = sr;
            if (shadow)
            {
                var wake = new GameObject("Short foam wake").AddComponent<SpriteRenderer>(); wake.transform.SetParent(root, false);
                wake.sprite = art.Effect(FxArt.Wake); wake.sortingOrder = 3;
                wake.transform.localPosition = Vector3.left * (scale * .8f);
                wake.transform.localScale = Vector3.one * scale * 1.25f;
                wake.color = new Color(.68f,1f,.96f,.58f); actor.wake = wake;
            }
            return actor;
        }

        void CreateHealthBar(Actor actor, Enemy enemy)
        {
            var back = new GameObject("Health bar background"); back.transform.SetParent(actor.root, false);
            actor.healthBack = back.AddComponent<SpriteRenderer>(); actor.healthBack.sprite = art.OceanSurface();
            actor.healthBack.color = new Color(.035f,.055f,.065f,.9f); actor.healthBack.sortingOrder = 12;
            var fill = new GameObject("Health bar fill"); fill.transform.SetParent(actor.root, false);
            actor.healthFill = fill.AddComponent<SpriteRenderer>(); actor.healthFill.sprite = art.OceanSurface();
            actor.healthFill.sortingOrder = 13;
            float width = Mathf.Clamp(enemy.def.size * .72f, .48f, 1.3f);
            actor.healthBack.transform.localScale = new Vector3(width * .5f, .025f, 1);
            actor.healthFill.transform.localScale = new Vector3(width * .5f, .025f, 1);
            actor.healthBack.enabled = actor.healthFill.enabled = enemy.def.boss;
        }

        void CreateFlagship()
        {
            // Flagship is a friendly white and gold vessel in the map's harbor waters.
            var f = MakeActor("Allied Flagship", battle.flagship.pos, art.Flagship(), Color.white, 5, 1.65f, true);
            if (!art.HasAuthoredFlagship)
            {
                var gun = new GameObject("Flagship turret").AddComponent<SpriteRenderer>(); gun.transform.SetParent(f.root, false); gun.sprite = art.Get("flagship-turret", ArtUnits.FlagshipTurret(128)); gun.sortingOrder = 7; gun.transform.localScale = Vector3.one * .56f; f.turret = gun;
            }
            mapObjects.Add(f.root.gameObject);
        }

        void SyncBattleView()
        {
            foreach (var arrow in routeArrows) if (arrow) arrow.enabled = battle.State == BattleState.Preparing;
            UpdateRangePreview();
            var alive = new HashSet<Enemy>(battle.enemies);
            foreach (var enemy in battle.enemies)
            {
                if (!enemyActors.TryGetValue(enemy, out var a))
                {
                    a = MakeActor(enemy.def.name, enemy.pos, art.Enemy(enemy.def.kind), enemy.domain == Domain.Submerged ? new Color(.5f,.72f,.82f,.42f) : Color.white, 5, enemy.def.size * 1.18f, true);
                    CreateHealthBar(a, enemy);
                    enemyActors.Add(enemy, a);
                    if (enemy.domain == Domain.Air) a.shadow.color = new Color(.01f,.03f,.06f,.3f);
                    if (a.wake) a.wake.enabled = enemy.domain == Domain.Surface;
                }
                float bob = Mathf.Sin(time * 3.4f + a.bob) * (enemy.domain == Domain.Air ? .08f : .028f);
                a.root.position = enemy.pos + Vector2.up * bob;
                a.root.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(enemy.dir.y, enemy.dir.x) * Mathf.Rad2Deg);
                if (a.wake) a.wake.color = new Color(.72f,1f,.95f,.44f + .1f * Mathf.Sin(time * 5 + a.bob));
                if (enemy.domain == Domain.Submerged) a.body.color = enemy.Hidden ? new Color(.3f,.48f,.58f,.18f) : new Color(.74f,.94f,1,.95f);
                else a.body.color = enemy.hitFlash > 0 ? Color.Lerp(Color.white, new Color(.48f,.88f,1), Mathf.Clamp01(enemy.hitFlash * 9)) : Color.white;
                if (a.healthBack)
                {
                    float width = Mathf.Clamp(enemy.def.size * .72f, .48f, 1.3f), fill = Mathf.Clamp01(enemy.hp / Mathf.Max(1, enemy.maxHp));
                    Vector3 barPos = enemy.pos + Vector2.up * (enemy.def.size * .42f + .18f);
                    a.healthBack.transform.position = barPos; a.healthFill.transform.position = barPos + Vector3.left * (width * (1-fill) * .5f);
                    a.healthBack.transform.rotation = a.healthFill.transform.rotation = Quaternion.identity;
                    a.healthFill.transform.localScale = new Vector3(width * fill * .5f, .025f, 1);
                    a.healthBack.enabled = a.healthFill.enabled = fill < .999f || enemy.def.boss;
                    a.healthFill.color = enemy.def.boss ? Gold : fill < .35f ? new Color(1,.31f,.23f) : new Color(.39f,.91f,.58f);
                }
            }
            var dead = new List<Enemy>();
            foreach (var pair in enemyActors) if (!alive.Contains(pair.Key)) { if(pair.Value.root) Destroy(pair.Value.root.gameObject); dead.Add(pair.Key); }
            foreach (var e in dead) enemyActors.Remove(e);

            var towersNow = new HashSet<Tower>();
            for (int i = 0; i < battle.towers.Length; i++)
            {
                var tower = battle.towers[i]; if (tower == null) continue; towersNow.Add(tower);
                if (!towerActors.TryGetValue(tower, out var a))
                {
                    var baseGo = new GameObject(tower.def.name + " platform"); baseGo.transform.position = tower.pos;
                    var baseSr = baseGo.AddComponent<SpriteRenderer>(); baseSr.sprite = art.TowerBase(tower.level == tower.def.MaxLevel ? 2 : tower.level, battle.map.IsWater(tower.pos)); baseSr.sortingOrder = 2; baseSr.transform.localScale = Vector3.one * .9f;
                    var gun = new GameObject(tower.def.name + " turret").AddComponent<SpriteRenderer>(); gun.transform.SetParent(baseGo.transform, false); gun.sprite = art.Tower(tower.def.kind, Mathf.Min(tower.level, 2)); gun.sortingOrder = 4; gun.transform.localScale = Vector3.one * 1.1f;
                    a = new Actor { root = baseGo.transform, body = baseSr, turret = gun }; towerActors.Add(tower, a);
                }
                if (tower.target != null) a.turret.transform.rotation = Quaternion.Euler(0, 0, tower.aim);
                a.turret.sprite = art.Tower(tower.def.kind, Mathf.Min(tower.level, 2));
                a.turret.color = tower.level == 0 ? Color.white : tower.level == 1 ? new Color(.9f,.96f,1f) : new Color(1f,.88f,.68f);
                a.body.color = tower.disabled > 0 ? new Color(.38f,.42f,.44f,.8f) : battle.OverdriveTimer > 0 ? new Color(1,.84f,.47f,1) : Color.white;
                float recoil = tower.sinceShot < .12f ? Mathf.Sin((.12f-tower.sinceShot)/.12f*Mathf.PI)*.08f : 0;
                a.turret.transform.localPosition = Vector3.left * recoil;
            }
            var sold = new List<Tower>();
            foreach (var pair in towerActors) if (!towersNow.Contains(pair.Key)) { if(pair.Value.root) Destroy(pair.Value.root.gameObject); sold.Add(pair.Key); }
            foreach (var t in sold) towerActors.Remove(t);

            if (battle.flagship != null)
            {
                foreach (var go in mapObjects)
                {
                    if (!go || go.name != "Allied Flagship") continue;
                    go.transform.position = battle.flagship.pos;
                    if (battle.flagship.heading.sqrMagnitude > .01f) go.transform.rotation = Quaternion.Euler(0,0,Mathf.Atan2(battle.flagship.heading.y,battle.flagship.heading.x)*Mathf.Rad2Deg);
                    break;
                }
            }

            int iProjectile = 0;
            foreach (var p in battle.projectiles)
            {
                if (iProjectile >= projectileActors.Count)
                {
                    var sr = new GameObject("Projectile").AddComponent<SpriteRenderer>(); sr.sortingOrder = 9; projectileActors.Add(sr);
                }
                var actor = projectileActors[iProjectile++]; actor.gameObject.SetActive(true); actor.transform.position = p.pos;
                FxArt projectileArt=p.kind==ProjectileKind.Missile?FxArt.Missile:p.kind==ProjectileKind.Torpedo?FxArt.Torpedo:p.kind==ProjectileKind.Mortar?FxArt.Mortar:p.kind==ProjectileKind.Bomb?FxArt.Bomb:p.kind==ProjectileKind.Tracer||p.kind==ProjectileKind.Flak||p.kind==ProjectileKind.DeckGun?FxArt.Tracer:FxArt.Shell;
                actor.sprite=art.Effect(projectileArt); actor.color=p.kind==ProjectileKind.Torpedo?Cyan:p.kind==ProjectileKind.Missile?Color.white:Gold;
                Vector2 heading=p.kind==ProjectileKind.Missile||p.kind==ProjectileKind.Torpedo?p.vel:(p.aimPoint-p.origin);
                if(heading.sqrMagnitude>.001f)actor.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(heading.y,heading.x)*Mathf.Rad2Deg);
                float arc = p.kind==ProjectileKind.Mortar ? 1.25f : p.kind==ProjectileKind.Bomb ? .8f : p.kind==ProjectileKind.Shell ? .45f : 0;
                actor.transform.position=p.pos+Vector2.up*(Mathf.Sin(p.Progress*Mathf.PI)*arc);
                float scale = p.kind==ProjectileKind.Missile || p.kind==ProjectileKind.Torpedo ? .48f : p.kind==ProjectileKind.Mortar || p.kind==ProjectileKind.Bomb ? .4f : .28f;
                actor.transform.localScale=Vector3.one*scale;
            }
            while (iProjectile < projectileActors.Count) projectileActors[iProjectile++].gameObject.SetActive(false);
        }

        void UpdateRangePreview()
        {
            if (!rangePreview) return;
            Tower tower = selectedTower >= 0 && selectedTower < battle.towers.Length ? battle.towers[selectedTower] : null;
            bool site = tower == null && selectedSite >= 0 && selectedSite < battle.map.sites.Length;
            if (tower == null && !site) { rangePreview.enabled=false; return; }
            float range = tower != null ? tower.Stats.range * battle.RangeMul : pendingTower >= 0 ? Db.Tower((TowerKind)pendingTower).levels[0].range : Db.Tower(TowerKind.Cannon).levels[0].range;
            rangePreview.enabled=true; rangePreview.transform.position=tower!=null?tower.pos:battle.map.sites[selectedSite];
            rangePreview.transform.localScale=Vector3.one*(range/.4f);
        }

        void DrainEvents()
        {
            foreach (var e in battle.events)
            {
                if(fx)fx.Handle(e);
                switch (e.type)
                {
                    case EventType.WaveStart: banner = "INCOMING  /  WAVE " + (e.id + 1); bannerTimer = 2.1f; break;
                    case EventType.BossSpawn: banner = "HOSTILE FLAGSHIP DETECTED"; bannerTimer = 3; if(save.screenShake)shake=.32f; break;
                    case EventType.Leak: if(save.screenShake)shake=.48f; banner = "HARBOR HIT  /  -" + e.value; bannerTimer = 1.7f; break;
                    case EventType.Victory: banner = "HARBOR SECURED"; bannerTimer = 5; break;
                    case EventType.Defeat: banner = "HARBOR LOST"; bannerTimer = 5; break;
                    case EventType.FlagshipLevel: banner = "FLAGSHIP PROMOTED  /  LEVEL " + e.value; bannerTimer = 2.4f; break;
                    case EventType.Overdrive: banner = "OVERDRIVE  /  ALL BATTERIES OPEN"; bannerTimer = 2.2f; break;
                }
                if(sound)
                {
                    if(e.type==EventType.Fire)
                    {
                        var tower=e.obj as Tower;
                        string cue=tower==null?"cannon":tower.def.kind==TowerKind.Gatling?"gatling":tower.def.kind==TowerKind.Flak?"flak":tower.def.kind==TowerKind.Missile?"missile":tower.def.kind==TowerKind.Torpedo?"torpedo":tower.def.kind==TowerKind.Tesla?"zap":tower.def.kind==TowerKind.Mortar?"mortar":"cannon";
                        sound.Play(cue);
                    }
                    else if(e.type==EventType.FlagshipFire) sound.Play("gatling");
                    else if(e.type==EventType.Kill) sound.Play("explosion");
                    else if(e.type==EventType.Build) sound.Play("build");
                    else if(e.type==EventType.Upgrade) sound.Play("upgrade");
                    else if(e.type==EventType.WaveStart) sound.Play("horn");
                    else if(e.type==EventType.BossSpawn) sound.Play("boss");
                    else if(e.type==EventType.Leak) sound.Play("leak");
                    else if(e.type==EventType.Surge) sound.Play("splash");
                    else if(e.type==EventType.Coins) sound.Play("coin");
                    else if(e.type==EventType.TowerDisabled) sound.Play("error");
                    else if(e.type==EventType.Airstrike) sound.Play("mortar");
                    else if(e.type==EventType.Victory) sound.Play("victory");
                    else if(e.type==EventType.Defeat) sound.Play("defeat");
                }
                if(save.haptics && (e.type==EventType.Leak || e.type==EventType.BossSpawn || e.type==EventType.Victory || e.type==EventType.Defeat)) Handheld.Vibrate();
            }
            battle.events.Clear();
        }

        void CompleteBattle()
        {
            if (screen == AppScreen.Results) return;
            screen = AppScreen.Results;
            save.kills += battle.Kills;
            if (battle.endless)
            {
                save.endlessMedals = Mathf.Min(5, Mathf.Max(save.endlessMedals, battle.WavesCleared / 5));
                save.endlessBest = Mathf.Max(save.endlessBest, battle.WavesCleared);
            }
            else if (battle.State == BattleState.Won)
            {
                save.stars[missionIndex] = Mathf.Max(save.stars[missionIndex], battle.Stars);
            }
            Persist();
        }

        void WorldTap(Vector2 screenPoint)
        {
            Vector2 p = cam.ScreenToWorldPoint(screenPoint);
            if (activeAbility >= 0)
            {
                if ((AbilityKind)activeAbility == AbilityKind.Airstrike) battle.UseAbility(AbilityKind.Airstrike, p);
                activeAbility = -1; return;
            }
            int nearest = -1;
            float nearestDistance = Mathf.Max(.72f, cameraSize * 144 / Screen.height);
            for (int i = 0; i < battle.map.sites.Length; i++)
            {
                float distance = Vector2.Distance(p, battle.map.sites[i]);
                if (distance >= nearestDistance) continue;
                nearest = i; nearestDistance = distance;
            }
            if (nearest >= 0)
            {
                flagshipMoveMode=false; pendingTower=-1;
                if (battle.towers[nearest] != null) { selectedTower = nearest; selectedSite=-1; }
                else { selectedSite = nearest; selectedTower = -1; }
                return;
            }
            if (flagshipMoveMode)
            {
                if (battle.flagship != null && battle.IsWater(p)) battle.MoveFlagship(p);
                flagshipMoveMode=false; selectedSite=selectedTower=-1; return;
            }
            selectedSite=selectedTower=-1; pendingTower=-1;
        }

        void OnGUI()
        {
            if (title == null) BuildStyles();
            Rect safe = Screen.safeArea;
            float scale = UiScale(safe);
            float sx = safe.x + (safe.width - 1280 * scale) * .5f;
            float sy = Screen.height - safe.yMax + (safe.height - 720 * scale) * .5f;
            var old = GUI.matrix; GUI.matrix = Matrix4x4.TRS(new Vector3(sx, sy, 0), Quaternion.identity, new Vector3(scale, scale, 1));
            uiRectCount = 0;
            if (screen == AppScreen.Title) DrawTitle();
            else if (screen == AppScreen.Campaign) DrawCampaign();
            else if (screen == AppScreen.Tech) DrawTech();
            else if (screen == AppScreen.Intel) DrawIntel();
            else if (screen == AppScreen.Settings) DrawSettings();
            else DrawBattleUI();
            GUI.matrix = old;
        }

        void OnDrawGizmos()
        {
            if (Application.isPlaying) return;
            var missions = Campaign.Missions;
            if (missions == null || missions.Length == 0 || missions[0].map == null) return;
            var map = missions[0].map;
            Gizmos.color = new Color(.08f,.37f,.48f,.24f);
            Gizmos.DrawWireCube(new Vector3(0,0,0), new Vector3(32,18,0));
            foreach (var island in map.islands)
            {
                var old = Gizmos.matrix;
                Gizmos.matrix = Matrix4x4.TRS(new Vector3(island.center.x,island.center.y,0),Quaternion.identity,new Vector3(island.rx,island.ry,1));
                Gizmos.color = new Color(.25f,.48f,.34f,.72f); Gizmos.DrawSphere(Vector3.zero,.86f);
                Gizmos.color = new Color(.92f,.76f,.46f,.8f); Gizmos.DrawWireSphere(Vector3.zero,1f);
                Gizmos.matrix = old;
            }
            Gizmos.color = new Color(.35f,.88f,.92f,.9f);
            foreach (var lane in map.Sea)
                for (int i=1;i<lane.points.Length;i++)
                    Gizmos.DrawLine(lane.points[i-1],lane.points[i]);
            Gizmos.color = new Color(.78f,.9f,1f,.75f);
            foreach (var lane in map.Air)
                for (int i=1;i<lane.points.Length;i+=3)
                    Gizmos.DrawLine(lane.points[i-1],lane.points[i]);
            Gizmos.color = Gold;
            foreach (var site in map.sites) Gizmos.DrawSphere(site,.22f);
            Gizmos.color = new Color(1,.9f,.58f,1); Gizmos.DrawSphere(map.harbor,.38f);
        }

        void BuildStyles()
        {
            title = new GUIStyle(GUI.skin.label) { fontSize = 57, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft }; title.normal.textColor = White;
            heading = new GUIStyle(GUI.skin.label) { fontSize = 29, fontStyle = FontStyle.Bold }; heading.normal.textColor = White;
            cardHeading = new GUIStyle(heading) { fontSize = 23 }; cardHeading.normal.textColor = White;
            body = new GUIStyle(GUI.skin.label) { fontSize = 21, wordWrap = true }; body.normal.textColor = White;
            small = new GUIStyle(body) { fontSize = 16 }; small.normal.textColor = new Color(.78f,.86f,.9f);
            button = new GUIStyle(GUI.skin.button) { fontSize = 21, fontStyle = FontStyle.Bold, wordWrap = true, alignment = TextAnchor.MiddleCenter, padding = new RectOffset(14,14,10,10) };
            button.normal.textColor = White; button.normal.background = PanelTexture(new Color(.08f,.18f,.26f,.96f));
            button.hover.background = PanelTexture(new Color(.10f,.36f,.43f,1));
            card = new GUIStyle(GUI.skin.box) { padding = new RectOffset(18,18,16,16), alignment = TextAnchor.UpperLeft }; card.normal.background = PanelTexture(new Color(.035f,.09f,.15f,.94f));
        }

        Texture2D PanelTexture(Color color)
        {
            var tex = new Texture2D(1,1,TextureFormat.RGBA32,false); tex.SetPixel(0,0,color); tex.Apply(); return tex;
        }
        void Panel(Rect r, string text = null)
        {
            GUI.Box(r, GUIContent.none, card); RecordUi(r);
            if (!string.IsNullOrEmpty(text)) GUI.Label(new Rect(r.x+18,r.y+12,r.width-36,r.height-24),text,body);
        }
        void Label(float x,float y,float w,float h,string value,GUIStyle style=null) => GUI.Label(new Rect(x,y,w,h),value,style ?? body);
        bool Button(float x,float y,float w,float h,string value,bool enabled=true)
        {
            var r = new Rect(x,y,w,h); RecordUi(r); GUI.enabled=enabled; bool hit=GUI.Button(r,value,button); GUI.enabled=true; if(hit&&sound)sound.Play("click"); return hit;
        }
        void RecordUi(Rect r) { if(uiRectCount<uiRects.Length) uiRects[uiRectCount++]=r; }
        bool PointerOnUi(Vector2 p)
        {
            Rect safe=Screen.safeArea; float scale=UiScale(safe);
            Vector2 u=new Vector2((p.x-safe.x-(safe.width-1280*scale)*.5f)/scale,(Screen.height-p.y-(Screen.height-safe.yMax)-(safe.height-720*scale)*.5f)/scale);
            for(int i=0;i<uiRectCount;i++) if(uiRects[i].Contains(u)) return true;
            return false;
        }

        static float UiScale(Rect safe) => Mathf.Min(Mathf.Max(1, safe.width) / 1280f, Mathf.Max(1, safe.height) / 720f);

        void DrawTitle()
        {
            GUI.color=new Color(.012f,.045f,.075f,.48f); GUI.DrawTexture(new Rect(0,0,1280,720),Texture2D.whiteTexture); GUI.color=Color.white;
            Label(92,126,850,90,"TIDEBREAK",title);
            Label(98,220,740,40,"SEA & SKY   /   COMMAND THE OCEAN. CONTROL THE SKIES.",small);
            Panel(new Rect(92,330,550,190));
            Label(118,351,490,126,"The Iron Tide is closing on the island chain.\nBuild a defense. Hold the harbor.\nThe sea remembers every command.",body);
            if(Button(98,558,350,72,save.HighestUnlocked>0?"CONTINUE CAMPAIGN":"PLAY CAMPAIGN")) screen=AppScreen.Campaign;
            if(Button(468,558,170,72,"FLEET TECH")) screen=AppScreen.Tech;
            if(Button(650,558,160,72,"INTEL")) screen=AppScreen.Intel;
            if(Button(822,558,190,72,"SETTINGS")) screen=AppScreen.Settings;
            Label(96,655,700,30,"OFFLINE STRATEGY  |  " + save.TotalStars + " CAMPAIGN STARS",small);
        }

        void DrawCampaign()
        {
            GUI.color=new Color(.025f,.08f,.13f,.7f); GUI.DrawTexture(new Rect(0,0,1280,720),Texture2D.whiteTexture); GUI.color=Color.white;
            Label(54,28,650,55,"CAMPAIGN CHART",heading);
            Label(56,82,700,36,"Four waters. Eight operations. The Iron Tide advances.",small);
            for(int i=0;i<Campaign.Missions.Length;i++)
            {
                int col=i%4,row=i/4; float x=70+col*296,y=165+row*190;
                bool unlocked=save.Unlocked(i);
                Panel(new Rect(x,y,260,176));
                GUI.color=unlocked?Gold:new Color(.4f,.48f,.52f); GUI.DrawTexture(new Rect(x+12,y+13,46,46),Texture2D.whiteTexture); GUI.color=Color.white;
                Label(x+21,y+15,36,40,(i+1).ToString(),heading);
                Label(x+68,y+12,178,36,Campaign.Missions[i].name,cardHeading);
                Label(x+19,y+55,220,42,Campaign.Missions[i].region+"  /  "+Campaign.Missions[i].weather,small);
                Label(x+19,y+92,220,28,unlocked?"* "+save.stars[i]+" / 3":"LOCKED",small);
                if(Button(x+18,y+108,224,64,unlocked?"DEPLOY OPERATION":"LOCKED",unlocked)) { missionIndex=i; StartMission(i); }
            }
            Panel(new Rect(70,573,805,78));
            Label(94,588,750,50,"Select an unlocked operation. Earn stars to unlock later missions and permanent fleet technology.",body);
            if(Button(1000,584,210,64,"ENDLESS  /  BEST "+save.endlessBest,save.HighestUnlocked>=4)) StartMission(Mathf.Max(0,save.HighestUnlocked),true);
            if(Button(70,650,190,64,"BACK")) screen=AppScreen.Title;
            if(Button(1000,650,210,64,"TECH LAB")) screen=AppScreen.Tech;
        }

        void DrawTech()
        {
            GUI.color=new Color(.025f,.08f,.13f,.78f); GUI.DrawTexture(new Rect(0,0,1280,720),Texture2D.whiteTexture); GUI.color=Color.white;
            Label(72,36,700,55,"FLEET TECH LAB",heading);
            Label(74,95,450,38,"Available stars: "+save.AvailableStars,body);
            for(int i=0;i<Campaign.Techs.Length;i++)
            {
                int index=i; float y=151+i*76; var tech=Campaign.Techs[i]; int rank=save.tech[i]; int cost=rank<tech.costs.Length?tech.costs[rank]:int.MaxValue;
                Panel(new Rect(75,y,890,70));
                Label(94,y+7,270,42,tech.name+"  /  Rank "+rank,heading);
                Label(375,y+11,410,42,tech.description,small);
                if(Button(813,y+4,128,64,rank<3?"BUY  /  "+cost:"MAX",rank<3&&save.AvailableStars>=cost))
                {
                    save.tech[index]++; save.Sanitize(); Persist();
                }
            }
            if(Button(74,636,190,64,"BACK")) screen=AppScreen.Campaign;
        }

        void DrawIntel()
        {
            GUI.color=new Color(.02f,.07f,.11f,.76f); GUI.DrawTexture(new Rect(0,0,1280,720),Texture2D.whiteTexture); GUI.color=Color.white;
            Label(54,26,700,58,"FLEET INTELLIGENCE",heading);
            if(Button(58,91,210,64,"HOSTILE FLEETS")) intelTab=0;
            if(Button(278,91,210,64,"ALLIED DEFENSES")) intelTab=1;
            if(intelTab==0)
            {
                for(int i=0;i<Db.Enemies.Length;i++)
                {
                    var enemy=Db.Enemies[i]; float x=46+(i%4)*300,y=157+(i/4)*128;
                    Panel(new Rect(x,y,284,112)); var sprite=art.Enemy(enemy.kind,96);
                    GUI.DrawTexture(new Rect(x+12,y+17,76,76),sprite.texture,ScaleMode.ScaleToFit,true);
                    Label(x+94,y+10,178,31,enemy.name,heading);
                    Label(x+94,y+43,178,56,enemy.domain+"  /  "+enemy.health+" HP\nARMOR "+(enemy.armor*100).ToString("0")+"%  /  "+enemy.speed.ToString("0.0")+" SPD",small);
                    if(enemy.boss) Label(x+13,y+83,258,24,"BOSS SIGNATURE DETECTED",small);
                }
            }
            else
            {
                for(int i=0;i<Db.Towers.Length;i++)
                {
                    var tower=Db.Towers[i]; float x=54+(i%4)*300,y=165+(i/4)*220;
                    Panel(new Rect(x,y,278,196)); var sprite=art.Icon(tower.kind,96);
                    GUI.DrawTexture(new Rect(x+12,y+16,82,82),sprite.texture,ScaleMode.ScaleToFit,true);
                    Label(x+103,y+14,160,48,tower.name,heading);
                    Label(x+20,y+104,238,72,tower.role+"\n"+tower.description,small);
                    Label(x+20,y+170,238,22,"RANGE "+tower.levels[0].range.ToString("0.0")+"  /  "+tower.levels[0].damage+" DMG",small);
                }
            }
            if(Button(58,650,180,64,"BACK TO FLEET")) screen=AppScreen.Title;
            if(Button(1030,650,190,64,"SETTINGS")) screen=AppScreen.Settings;
        }

        void DrawSettings()
        {
            GUI.color=new Color(.02f,.07f,.11f,.8f); GUI.DrawTexture(new Rect(0,0,1280,720),Texture2D.whiteTexture); GUI.color=Color.white;
            Label(68,36,700,58,"COMMAND SETTINGS",heading);
            Panel(new Rect(72,126,850,420));
            Label(104,154,250,42,"MUSIC VOLUME",body);
            float music=GUI.HorizontalSlider(new Rect(370,164,490,28),save.musicVolume,0,1); RecordUi(new Rect(354,145,526,58));
            Label(104,228,250,42,"COMBAT AUDIO",body);
            float sfx=GUI.HorizontalSlider(new Rect(370,238,490,28),save.sfxVolume,0,1); RecordUi(new Rect(354,219,526,58));
            if(Mathf.Abs(music-save.musicVolume)>.001f) save.musicVolume=music;
            if(Mathf.Abs(sfx-save.sfxVolume)>.001f) save.sfxVolume=sfx;
            if(Button(105,306,365,64,"HAPTIC FEEDBACK   /   "+(save.haptics?"ON":"OFF"))) { save.haptics=!save.haptics; Persist(); }
            if(Button(502,306,365,64,"DAMAGE NUMBERS   /   "+(save.damageNumbers?"ON":"OFF"))) { save.damageNumbers=!save.damageNumbers; Persist(); }
            if(Button(105,382,365,64,"SCREEN SHAKE   /   "+(save.screenShake?"ON":"OFF"))) { save.screenShake=!save.screenShake; Persist(); }
            if(Button(502,382,365,64,"RESET MISSION BRIEFINGS")) { save.introsSeen=0; Persist(); }
            Label(105,470,720,48,"Offline save data stays on this device. Audio and accessibility preferences are saved automatically.",small);
            if(Button(74,612,190,64,"BACK TO FLEET")) { Persist(); screen=AppScreen.Title; }
            if(GUI.changed && Event.current.type==UnityEngine.EventType.MouseUp) Persist();
        }

        void DrawMissionIntro()
        {
            GUI.color=new Color(.015f,.04f,.08f,.72f); GUI.DrawTexture(new Rect(0,0,1280,720),Texture2D.whiteTexture); GUI.color=Color.white;
            Panel(new Rect(260,118,760,486));
            Label(318,150,650,48,"OPERATION  /  "+(missionIndex+1).ToString("00"),small);
            Label(318,194,650,70,battle.mission.name, title);
            Label(320,278,630,116,battle.mission.intro+"\n\n"+battle.mission.briefing,body);
            Label(320,403,625,42,"OBJECTIVE  /  Keep the harbor alive until every wave is cleared.",small);
            Label(320,447,625,48,"TOUCH  /  Tap a build site to choose a defense. Tap a tower to inspect it.",small);
            Label(320,495,625,36,"FUNDS  "+battle.Credits+"     HARBOR  "+battle.Lives+" / "+battle.MaxLives+"     WEATHER  "+battle.mission.weather,small);
            if(Button(452,548,376,64,"START MISSION"))
            {
                introVisible=false; save.introsSeen |= 1 << missionIndex; Persist();
            }
        }

        void DrawBattleUI()
        {
            if (battle == null) return;
            if (screen == AppScreen.Results) { DrawResults(); return; }
            if (introVisible) { DrawMissionIntro(); return; }
            if (screen == AppScreen.Pause) { DrawPause(); return; }
            GUI.color=new Color(.035f,.09f,.15f,.94f); GUI.DrawTexture(new Rect(0,0,1280,76),Texture2D.whiteTexture); GUI.color=Color.white; RecordUi(new Rect(0,0,1280,76));
            Label(22,13,345,52,battle.mission.map.name,heading);
            Label(370,8,520,29,"HARBOR  "+battle.Lives+" / "+battle.MaxLives+"     CREDITS  "+battle.Credits,body);
            Label(370,39,520,24,"WAVE  "+Mathf.Max(1,battle.WaveIndex)+" / "+battle.TotalWaves+"     "+EnemyCountLabel(),small);
            DrawBossHealth();
            if(Button(926,6,92,64,cameraOverview?"CLOSE MAP":"MAP")) ToggleOverview();
            if(Button(1024,6,108,64,speed+"X\nSPEED")) speed=speed==1?2:1;
            if(Button(1138,6,120,64,"PAUSE")) { screen=AppScreen.Pause; Persist(); }
            if(selectedSite>=0 && selectedSite<battle.towers.Length && battle.towers[selectedSite]==null) DrawBuildMenu(selectedSite);
            if(selectedTower>=0 && selectedTower<battle.towers.Length && battle.towers[selectedTower]!=null) DrawTowerMenu(selectedTower);
            if(selectedSite<0 && selectedTower<0) DrawHarborPointer();
            if(battle.flagship!=null) DrawFlagshipHint();
            if (selectedSite < 0 && selectedTower < 0) DrawAbilityBar();
            bool firstCannonRequired = missionIndex == 0 && tutorialStep == 0;
            if(battle.CanCallWave)
            {
                string next=firstCannonRequired?"BUILD A CANNON FIRST":battle.NextWave!=null&&battle.NextWave.HasBoss?"WARNING  /  BOSS WAVE":"CALL WAVE";
                if(Button(920,610,328,76,next+"\n+"+battle.EarlyBonus+" BONUS CREDITS",!firstCannonRequired))
                { battle.CallWave(); if(missionIndex==0&&tutorialStep==1)tutorialStep=2; selectedSite=selectedTower=-1; }
                Panel(new Rect(36,622,850,59));
                Label(54,632,800,38,"NEXT: "+WavePreview(battle.NextWave),small);
            }
            else
            {
                Panel(new Rect(36,622,850,59));
                Label(54,632,800,38,battle.enemies.Count > 0 ? "DEFEND THE HARBOR     "+EnemyCountLabel() : "WAVE "+battle.WavesCleared+" CLEARED",small);
            }
            if(bannerTimer>0 && !(missionIndex==0 && tutorialStep<4))
            {
                var r=new Rect(340,92,600,58); GUI.color=new Color(.42f,.08f,.07f,.9f); GUI.DrawTexture(r,Texture2D.whiteTexture); GUI.color=Color.white; RecordUi(r);
                Label(r.x+8,r.y+8,r.width-16,r.height-16,banner,heading);
            }
            if(missionIndex==0 && tutorialStep<4 && selectedSite<0 && selectedTower<0)
            {
                var tip=new Rect(326,88,580,84); Panel(tip);
                string message=tutorialStep==0?"1 / 4  BUILD  —  Tap a gold build site, then choose Coastal Cannon.":tutorialStep==1?"2 / 4  PREPARE  —  Your cannon is ready. Tap CALL WAVE when ready.":tutorialStep==2?"3 / 4  DEFEND  —  Watch the cannon engage. Tap it to inspect its range.":"4 / 4  IMPROVE  —  Wave cleared. Select your cannon and tap UPGRADE.";
                Label(tip.x+14,tip.y+8,tip.width-28,tip.height-16,message,small);
                if (tutorialStep == 0)
                {
                    Vector2 suggested = WorldToUi(battle.map.sites[0]);
                    Rect callout = new Rect(Mathf.Clamp(suggested.x - 85, 24, 1050), Mathf.Clamp(suggested.y + 62, 186, 532), 182, 42);
                    Panel(callout); Label(callout.x+12,callout.y+5,158,32,"BUILD HERE",small);
                }
            }
        }

        string WavePreview(WaveDef wave)
        {
            if(wave==null) return "FINAL WAVE";
            string s=""; int n=0; foreach(var g in wave.groups) { if(n++>0)s+="   |   "; s+=Db.Enemy(g.enemy).name+" x"+g.count; if(n==2)break; } return s;
        }
        string EnemyCountLabel() => battle.enemies.Count+" HOSTILES IN RANGE";
        void DrawBossHealth()
        {
            Enemy boss=null; foreach(var enemy in battle.enemies)if(enemy.alive&&enemy.def.boss){boss=enemy;break;}
            if(boss==null)return;
            Rect box=new Rect(392,86,496,46); Panel(box); Label(box.x+12,box.y+3,box.width-24,21,boss.def.name,small);
            Rect bar=new Rect(box.x+12,box.y+25,box.width-24,10); GUI.color=new Color(.13f,.08f,.1f,.95f); GUI.DrawTexture(bar,Texture2D.whiteTexture);
            GUI.color=new Color(.88f,.19f,.21f,1); GUI.DrawTexture(new Rect(bar.x,bar.y,bar.width*Mathf.Clamp01(boss.hp/Mathf.Max(1,boss.maxHp)),bar.height),Texture2D.whiteTexture); GUI.color=Color.white; RecordUi(box);
        }

        void DrawHarborPointer()
        {
            Vector3 viewport = cam.WorldToViewportPoint(battle.map.harbor);
            if (viewport.x >= .08f && viewport.x <= .92f && viewport.y >= .08f && viewport.y <= .92f) return;
            bool right = viewport.x > .5f;
            float x = right ? 1070 : 22;
            float y = Mathf.Clamp(WorldToUi(battle.map.harbor).y - 30, 170, 460);
            if (Button(x,y,188,60,right?"PORT AZURE   →":"←   PORT AZURE"))
            {
                cameraCenter = ClampCameraCenter(battle.map.harbor);
                cameraOverview = false;
            }
        }

        void DrawBuildMenu(int site)
        {
            int available=0;
            for(int i=0;i<Db.Towers.Length;i++)
                if(missionIndex>=Db.Towers[i].unlockMission && !(missionIndex==0&&tutorialStep==0&&Db.Towers[i].kind!=TowerKind.Cannon)) available++;
            int rows=(available+1)/2;
            float height=(pendingTower>=0?226:134)+rows*70;
            Vector2 focus = WorldToUi(battle.map.sites[site]);
            float x = focus.x < 650 ? focus.x + 72 : focus.x - 412;
            x = Mathf.Clamp(x, 18, 922);
            float y = Mathf.Clamp(focus.y - height * .35f, 82, 598 - height);
            Panel(new Rect(x,y,340,height));
            Label(x+18,y+10,304,36,"CHOOSE DEFENSE",heading);
            Label(x+18,y+46,304,26,"Credits  "+battle.Credits+"  •  Tap a unit to inspect",small);
            int visible=0;
            for(int i=0;i<Db.Towers.Length;i++)
            {
                var def=Db.Towers[i];
                if(missionIndex<def.unlockMission || (missionIndex==0&&tutorialStep==0&&def.kind!=TowerKind.Cannon)) continue;
                int col=visible%2,row=visible/2; visible++;
                var r=new Rect(x+12+col*158,y+78+row*70,154,64);
                Color previousButtonColor=GUI.backgroundColor;
                GUI.backgroundColor=pendingTower==(int)def.kind?Gold:Color.white;
                if(Button(r.x,r.y,r.width,r.height,"",true)) pendingTower=pendingTower==(int)def.kind?-1:(int)def.kind;
                GUI.backgroundColor=previousButtonColor;
                var icon=art.Icon(def.kind,64);
                GUI.DrawTexture(new Rect(r.x+6,r.y+7,52,52),icon.texture,ScaleMode.ScaleToFit,true);
                Label(r.x+60,r.y+5,90,28,BuildChoiceName(def.kind),small);
                Label(r.x+60,r.y+34,90,27,"C"+def.levels[0].cost+"  "+TargetSummary(def.targets),small);
            }
            float footerY=y+78+rows*70+6;
            if(pendingTower>=0)
            {
                var def=Db.Tower((TowerKind)pendingTower);
                Panel(new Rect(x+12,footerY,316,86));
                Label(x+22,footerY+5,296,24,def.name+"  /  "+def.role,small);
                Label(x+22,footerY+27,296,23,TargetSummary(def.targets)+"  •  RANGE "+def.levels[0].range.ToString("0.0")+"  •  COST C"+def.levels[0].cost,small);
                Label(x+22,footerY+49,296,32,def.description,small);
                float actionY=footerY+92;
                if(Button(x+12,actionY,208,42,"BUILD DEFENSE  /  C"+def.levels[0].cost,battle.Credits>=def.levels[0].cost))
                {
                    if(battle.Build(site,def.kind))
                    {
                        banner=def.name+" CONSTRUCTED";bannerTimer=1.4f;
                        if(missionIndex==0&&tutorialStep==0&&def.kind==TowerKind.Cannon)tutorialStep=1;
                        else if(missionIndex==0&&tutorialStep==3&&def.kind==TowerKind.Gatling)tutorialStep=4;
                    }
                    pendingTower=-1;selectedSite=-1;
                }
                if(Button(x+226,actionY,102,42,"BACK")) pendingTower=-1;
            }
            else if(Button(x+12,footerY,316,42,"CANCEL")) { pendingTower=-1; selectedSite=-1; }
        }
        static string TargetSummary(Domain targets)
        {
            string result="";
            if((targets&Domain.Surface)!=0) result="SEA";
            if((targets&Domain.Air)!=0) result+=result.Length==0?"AIR":" / AIR";
            if((targets&Domain.Submerged)!=0) result+=result.Length==0?"SUB":" / SUB";
            return result;
        }
        static string BuildChoiceName(TowerKind kind)
        {
            switch(kind)
            {
                case TowerKind.Cannon: return "CANNON";
                case TowerKind.Gatling: return "GATLING";
                case TowerKind.Flak: return "FLAK";
                case TowerKind.Missile: return "MISSILE";
                case TowerKind.Torpedo: return "TORPEDO";
                case TowerKind.Tesla: return "TESLA";
                case TowerKind.Mortar: return "MORTAR";
                default: return kind.ToString().ToUpperInvariant();
            }
        }
        void DrawTowerMenu(int site)
        {
            var t=battle.towers[site]; if(t==null)return;
            float x=930,y=112;
            Panel(new Rect(x,y,332,440));
            Label(x+18,y+12,290,42,t.Elite?t.def.eliteName:t.def.name,heading);
            Label(x+18,y+57,290,58,"TIER "+(t.level+1)+"  /  "+t.def.role,small);
            Label(x+18,y+115,290,108,t.Elite?t.def.eliteDescription:t.def.description,body);
            Label(x+18,y+228,290,50,"DMG "+t.Stats.damage+"   |   RANGE "+t.Stats.range.ToString("0.0")+"\nRATE "+t.Stats.interval.ToString("0.00")+"s   |   SINKS "+t.kills,small);
            if(Button(x+18,y+274,194,64,t.Elite?"ELITE":"UPGRADE  /  "+t.UpgradeCost,!t.Elite&&battle.Credits>=t.UpgradeCost))
            {
                bool upgraded=battle.Upgrade(site);
                if(upgraded&&missionIndex==0&&tutorialStep==3&&t.def.kind==TowerKind.Cannon)tutorialStep=4;
            }
            if(Button(x+220,y+274,94,64,"TARGET\n"+t.priority)) battle.CyclePriority(site);
            if(Button(x+18,y+350,145,64,"SELL  /  "+Db.Refund(t.invested))) { battle.Sell(site); selectedTower=-1; }
            if(Button(x+172,y+350,142,64,"CLOSE")) selectedTower=-1;
        }
        void DrawAbilityBar()
        {
            int visible=0;
            for(int i=0;i<Db.Abilities.Length;i++)
            {
                var a=Db.Abilities[i]; int j=i;
                bool unlocked=missionIndex>=a.unlockMission;
                if(!unlocked) continue;
                bool ready=battle.AbilityReady(a.kind);
                string status=ready?"READY":battle.abilityCooldown[i]>0?battle.abilityCooldown[i].ToString("0")+"s":"START A WAVE";
                if(Button(36+visible*190,533,174,64,a.name.ToUpper()+"\n"+status,ready))
                {
                    selectedSite=selectedTower=-1; pendingTower=-1; flagshipMoveMode=false;
                    if(a.targeted) activeAbility=activeAbility==j?-1:j;
                    else { activeAbility=-1; battle.UseAbility(a.kind,Vector2.zero); }
                }
                visible++;
            }
            if(activeAbility>=0 && activeAbility<Db.Abilities.Length)
                Label(620,543,400,48,"TARGET MODE  /  Tap water. Tap "+Db.Ability((AbilityKind)activeAbility).name+" again to cancel.",small);
        }
        void DrawFlagshipHint()
        {
            Panel(new Rect(20,85,300,64)); Label(34,90,270,24,"FLAGSHIP  /  LV "+battle.flagship.level,small);
            if(Button(32,115,274,30,flagshipMoveMode?"TAP WATER TO MOVE  •  CANCEL":"MOVE FLAGSHIP"))
            { flagshipMoveMode=!flagshipMoveMode; activeAbility=-1; selectedSite=selectedTower=-1; }
        }
        void DrawPause()
        {
            GUI.color=new Color(.015f,.04f,.08f,.78f); GUI.DrawTexture(new Rect(0,0,1280,720),Texture2D.whiteTexture); GUI.color=Color.white;
            Panel(new Rect(400,180,480,360)); Label(450,214,380,64,"PAUSED",title);
            if(Button(480,325,320,64,"RESUME")) screen=AppScreen.Battle;
            if(Button(480,405,320,64,"CAMPAIGN MAP")) { screen=AppScreen.Campaign; Persist(); }
        }
        void DrawResults()
        {
            GUI.color=new Color(.02f,.06f,.1f,.86f); GUI.DrawTexture(new Rect(0,0,1280,720),Texture2D.whiteTexture); GUI.color=Color.white;
            Panel(new Rect(280,126,720,470));
            Label(350,161,580,68,battle.State==BattleState.Won?"HARBOR SECURED":"HARBOR LOST",title);
            Label(365,250,550,130,"MISSION  "+battle.mission.name+"\nSTARS  "+new string('*',battle.Stars)+new string('-',3-battle.Stars)+"\nHOSTILES DEFEATED  "+battle.Kills+"\nINTEGRITY  "+battle.Lives+" / "+battle.MaxLives,body);
            if(Button(365,455,240,64,"REPLAY")) StartMission(missionIndex);
            if(Button(625,455,300,64,"NEXT OPERATION",battle.State==BattleState.Won&&missionIndex<7&&save.Unlocked(missionIndex+1))) StartMission(missionIndex+1);
            if(Button(365,530,560,64,"CAMPAIGN CHART")) screen=AppScreen.Campaign;
        }
        Vector2 WorldToUi(Vector2 world)
        {
            Vector3 p=cam.WorldToScreenPoint(world);
            Rect safe=Screen.safeArea; float scale=UiScale(safe);
            return new Vector2((p.x-safe.x-(safe.width-1280*scale)*.5f)/scale,(Screen.height-p.y-(Screen.height-safe.yMax)-(safe.height-720*scale)*.5f)/scale);
        }
        void Persist()
        {
            try { saves.Write(save); }
            catch(System.Exception e) { Debug.LogError("Tidebreak save failed: "+e.Message); }
        }
        void OnApplicationPause(bool paused) { if(paused)Persist(); }
        void OnApplicationFocus(bool focused) { if(!focused)Persist(); }
        void OnDestroy()
        {
            Persist();
            ClearWorld(); if(lineMat)Destroy(lineMat);
        }
    }
}
