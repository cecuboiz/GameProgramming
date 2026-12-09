using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// Editor tool: Unity menu  Tools > CoinDodge > Build Everything.
// Builds materials, prefabs, the hero list and both scenes inside Unity,
// so scene files are never edited from outside. Safe to run again.
public static class CoinDodgeSetup
{
    // Asset Store packs (imported by hand, not in git)
    const string MonsterPack = "Assets/RPG Monster DUO PBR Polyart/";
    const string SlimePrefab = MonsterPack + "Prefabs/PolyartDefault/SlimePolyart.prefab";
    const string TurtlePrefab = MonsterPack + "Prefabs/PolyartDefault/TurtleShellPolyart.prefab";
    const string SlimeMaterial =MonsterPack + "Materials/PolyartDefault.mat";
    const string PolyartAlbedo = MonsterPack + "Textures/Albedo.png";
    const string PolyartEmission = MonsterPack + "Textures/Emission.png";
    const string HeroPack = "Assets/BattleRoyaleDuoPAPBR/";
    const string MalePrefab = HeroPack + "Prefab/Character/DefaultMalePolyart.prefab";
    const string FemalePrefab = HeroPack + "Prefab/Character/DefaultFemalePolyart.prefab";
    const string WeaponDir = HeroPack + "Prefab/Weapon/";
    const string PistolAnimator = HeroPack + "Animator/PistolAnimator.controller";
    const string RifleAnimator = HeroPack + "Animator/AssaultRifleAnimator.controller";
    const string WeaponsPath = "Assets/Data/Weapons.asset";
    const string ZombiePack = "Assets/Supercyan Character Pack Zombie Sample/";
    const string ZombiePrefab = ZombiePack + "Prefabs/Base/High Quality/FreeZombie.prefab";
    const string ZombieAnimDir = ZombiePack + "Animations/";

    // Our own assets
    const string MaterialDir = "Assets/Materials";
    const string PrefabDir = "Assets/Prefabs";
    const string DataDir = "Assets/Data";
    const string RosterPath = DataDir + "/HeroRoster.asset";
    const string GameScene = "Assets/Scenes/Game.unity";
    const string MenuScene = "Assets/Scenes/MainMenu.unity";

    const string GameTitle = "UNCLE VOVA";          // game name (#27)
    const string ProductName = "Uncle Vova";        // window / build name

    static readonly Color MenuBackground = new Color(0.11f, 0.14f, 0.22f);
    static readonly Color TitleColor = new Color(1f, 0.85f, 0.2f);
    static readonly Color ButtonNormal = new Color(0.12f, 0.16f, 0.28f, 0.92f);
    static readonly Color ButtonHighlight = new Color(1f, 0.62f, 0.15f, 1f);
    static readonly Color ButtonPressed = new Color(0.8f, 0.45f, 0.1f, 1f);
    static readonly Color PanelColor = new Color(0.03f, 0.04f, 0.08f, 0.88f);

    [MenuItem("Tools/CoinDodge/Build Everything")]
    static void BuildEverything()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!CheckPacks()) return;
        ConfigureFont();

        EnsureFolder(MaterialDir);
        EnsureFolder(PrefabDir);
        EnsureFolder(DataDir);

        HeroRoster roster = BuildHeroRoster();
        WeaponRoster weapons = BuildWeaponRoster();
        GameObject coin = BuildCoinPrefab();
        Material redSlime = BuildRedSlimeMaterial();
        FxSet fx = BuildEffects();
        // Game: night city, colder and darker at the edges (horror), lamps and balls glow more.
        fx.gamePost = BuildPostProfile("PostFX_Game", bloom: 1.1f, vignette: 0.3f, saturation: -5f, contrast: 18f,
                                       tint: new Color(0.86f, 0.93f, 1f));
        fx.menuPost = BuildPostProfile("PostFX_Menu", bloom: 0.9f, vignette: 0.38f, saturation: 12f, contrast: 6f);
        // Speeds are for chasing the hero through the city (#29); the hero runs 6 m/s.
        GameObject blue = BuildMonsterPrefab("Monster_Blue", null, 1, 1, 3.2f, 1f, coin, fx.deathBlue);
        GameObject red = BuildMonsterPrefab("Monster_Red", redSlime, 2, 2, 2.7f, 1.25f, coin, fx.deathRed);
        GameObject turtle = BuildTurtleMonster(coin, fx.deathTurtle);
        GameObject boss = BuildBossPrefab(coin, fx.deathBoss, blue, redSlime);
        GameObject zombie = BuildZombieMonster(coin, fx.deathRed);
        AssetDatabase.SaveAssets();

        CardIcons icons = CardIconBuilder.Build(weapons);
        AssetDatabase.SaveAssets();

        BuildGameScene(roster, weapons, icons, blue, red, turtle, boss, zombie, fx);
        BuildMenuScene(roster, fx.menuPost);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MenuScene, true),
            new EditorBuildSettingsScene(GameScene, true),
        };

        PlayerSettings.productName = ProductName;   // window title and .exe name

        EditorSceneManager.OpenScene(MenuScene);
        EditorUtility.DisplayDialog(ProductName,
            "Done!\n\n- Heroes: " + RosterPath + "\n- Prefabs: " + PrefabDir +
            "\n- Scenes: MainMenu, Game\n\nPress Play on the MainMenu scene.", "OK");
    }

    static bool CheckPacks()
    {
        string[] needed = { SlimePrefab, SlimeMaterial, MalePrefab, FemalePrefab, ZombiePrefab };
        foreach (string path in needed)
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(path) == null)
            {
                EditorUtility.DisplayDialog("CoinDodge", "Missing asset:\n" + path +
                    "\n\nImport 'RPG Monster Duo PBR Polyart', 'Battle Royale Duo Polyart PBR' and " +
                    "'Character Pack: Zombie Sample' (Supercyan) from the Asset Store first.", "OK");
                return false;
            }
        }
        if (!CityBuilder.PacksPresent(out string missing))   // the city (#29)
        {
            EditorUtility.DisplayDialog("CoinDodge", "Missing asset:\n" + missing +
                "\n\nImport 'City Voxel Pack' and 'Free low poly car pack' (Nebula) from the Asset Store first.", "OK");
            return false;
        }
        return true;
    }

    // ------------------------------------------------------------------ data + prefabs

    static HeroRoster BuildHeroRoster()
    {
        var roster = AssetDatabase.LoadAssetAtPath<HeroRoster>(RosterPath);
        if (roster == null)
        {
            roster = ScriptableObject.CreateInstance<HeroRoster>();
            AssetDatabase.CreateAsset(roster, RosterPath);
        }

        // Keep the user's edits (names etc.) when the tool runs again.
        if (roster.heroes == null || roster.heroes.Length == 0)
        {
            roster.heroes = new[]
            {
                new HeroRoster.Hero
                {
                    displayName = "MAX",
                    prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MalePrefab),
                    idleState = "IdleBattle01_AR_Anim",
                    moveState = "RunFWD_AR_Anim",
                    hitState = "GetHit01_AR_Anim",
                    dieState = "Die_AR_Anim",
                    victoryState = "VictoryNormal_AR_Anim",
                },
                new HeroRoster.Hero
                {
                    displayName = "LUNA",
                    prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FemalePrefab),
                    idleState = "IdleBattle01_HG01_Anim",
                    moveState = "RunFWD_HG01_Anim",
                    hitState = "GetHit01_HG01_Anim",
                    dieState = "Die_HG01_Anim",
                    victoryState = "Victory_HG01_Anim",
                },
            };
        }
        EditorUtility.SetDirty(roster);
        return roster;
    }

    // ------------------------------------------------------------------ weapons (#24)

    // The 4 guns from the hero pack. Order = weapon cards in Upgrades (0 = starting pistol).
    static WeaponRoster BuildWeaponRoster()
    {
        var roster = AssetDatabase.LoadAssetAtPath<WeaponRoster>(WeaponsPath);
        if (roster == null)
        {
            roster = ScriptableObject.CreateInstance<WeaponRoster>();
            AssetDatabase.CreateAsset(roster, WeaponsPath);
        }

        roster.weapons = new[]
        {
            MakeWeapon("PISTOL", "PistolPolyart", pistol: true),
            MakeWeapon("RIFLE", "AssaultRiflePolyart", pistol: false, rate: 0.5f, size: 0.8f, speed: 1.15f, shake: 5f),
            MakeWeapon("HAND CANNON", "PistolPBR", pistol: true, rate: 2.2f, damage: 2, size: 1.8f, speed: 0.8f),
            MakeWeapon("SCATTER GUN", "AssaultRiflePBR", pistol: false, rate: 2f, size: 0.8f, pellets: 5, pelletSpread: 9f),
        };
        EditorUtility.SetDirty(roster);
        return roster;
    }

    static WeaponRoster.Weapon MakeWeapon(string title, string prefabName, bool pistol, float rate = 1f, int damage = 0,
                                          float size = 1f, float speed = 1f, int pellets = 1, float pelletSpread = 0f, float shake = 0f)
    {
        string stance = pistol ? "HG01" : "AR";
        return new WeaponRoster.Weapon
        {
            title = title,
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(WeaponDir + prefabName + ".prefab"),
            // Same grip the hero prefabs use for their built-in pistol.
            gripPosition = new Vector3(0.062f, -0.032f, -0.004f),
            gripRotation = new Quaternion(0.49885765f, 0.4993508f, 0.49930817f, 0.5024751f),
            controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(pistol ? PistolAnimator : RifleAnimator),
            idleState = "IdleBattle01_" + stance + "_Anim",
            moveState = "RunFWD_" + stance + "_Anim",
            hitState = "GetHit01_" + stance + "_Anim",
            dieState = "Die_" + stance + "_Anim",
            fireIntervalMultiplier = rate,
            bonusDamage = damage,
            sizeMultiplier = size,
            speedMultiplier = speed,
            pellets = pellets,
            pelletSpread = pelletSpread,
            randomSpread = shake,
        };
    }

    static GameObject BuildCoinPrefab()
    {
        var root = new GameObject("Coin");
        var col = root.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.35f;
        root.AddComponent<Coin>();

        var visual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        visual.name = "Visual";
        visual.transform.SetParent(root.transform, false);
        visual.transform.localRotation = Quaternion.Euler(90, 0, 0);
        visual.transform.localScale = new Vector3(0.5f, 0.04f, 0.5f);
        Object.DestroyImmediate(visual.GetComponent<Collider>());
        var gold = GetOrCreateMaterial(MaterialDir + "/Coin_Gold.mat", new Color(1f, 0.78f, 0.15f));
        gold.SetFloat("_Metallic", 0.6f);
        gold.SetFloat("_Smoothness", 0.75f);
        gold.EnableKeyword("_EMISSION");                          // glows with bloom (#16)
        gold.SetColor("_EmissionColor", new Color(1f, 0.7f, 0.1f) * 1.2f);
        gold.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        visual.GetComponent<Renderer>().sharedMaterial = gold;

        return SavePrefab(root, PrefabDir + "/Coin.prefab");
    }

    // Monsters light themselves a bit, so they are easy to see in the dark city.
    const float MonsterSelfLight = 0.45f;

    static GameObject BuildMonsterPrefab(string name, Material material, int hp, int coins, float speed, float scale, GameObject coinPrefab, GameObject deathEffect)
    {
        var root = new GameObject(name);
        var col = root.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.45f * scale;
        var rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        var look = root.AddComponent<CharacterModel>();
        look.modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SlimePrefab);
        look.modelScale = scale;
        look.materialOverride = material;
        look.selfLight = MonsterSelfLight;

        var monster = root.AddComponent<Monster>();
        monster.maxHp = hp;
        monster.coinDrop = coins;
        monster.speed = speed;
        monster.coinPrefab = coinPrefab;
        monster.deathEffect = deathEffect;
        monster.deathSound = material != null ? SoundFX.Sound.DeathRed : SoundFX.Sound.DeathBlue;

        return SavePrefab(root, PrefabDir + "/" + name + ".prefab");
    }

    // Turtle monster (#26): tougher, hides in its shell from time to time (ShellGuard).
    // #30: much bigger (1.7x), so more HP and coins, a little slower.
    static GameObject BuildTurtleMonster(GameObject coinPrefab, GameObject deathEffect)
    {
        const float scale = 1.7f;
        var root = new GameObject("Monster_Turtle");
        var col = root.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.5f * scale;
        var rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        var look = root.AddComponent<CharacterModel>();
        look.modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TurtlePrefab);
        look.modelScale = scale;
        look.selfLight = MonsterSelfLight;

        var monster = root.AddComponent<Monster>();
        monster.maxHp = 8;
        monster.coinDrop = 4;
        monster.speed = 2f;
        monster.coinPrefab = coinPrefab;
        monster.deathEffect = deathEffect;
        monster.deathSound = SoundFX.Sound.DeathRed;
        monster.knockbackScale = 0.5f;

        root.AddComponent<ShellGuard>();
        return SavePrefab(root, PrefabDir + "/Monster_Turtle.prefab");
    }

    // Zombie (night city): Supercyan's free zombie. Slow shuffle, 3 HP, 2 coins, groans in the dark.
    // The pack uses the old Standard shader (converted to URP here) and its own animator with
    // a speed blend tree; we make a simple one with Idle / Walk / Die states for CharacterModel.
    static GameObject BuildZombieMonster(GameObject coinPrefab, GameObject deathEffect)
    {
        CityBuilder.ConvertToUrp(ZombiePack);
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ZombiePrefab);

        var root = new GameObject("Monster_Zombie");
        var col = root.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.42f;
        var rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        var look = root.AddComponent<CharacterModel>();
        look.modelPrefab = model;
        look.modelScale = ScaleToHeight(model, 1.4f);   // a bit taller than the chibi heroes
        look.controllerOverride = BuildZombieAnimator();
        look.idleState = "Idle";
        look.moveState = "Walk";
        look.hitState = "Idle";    // a short stop when hit (the pack has no hit animation)
        look.dieState = "Die";
        look.turnSpeed = 6f;       // zombies turn slowly
        look.selfLight = MonsterSelfLight;

        var monster = root.AddComponent<Monster>();
        monster.maxHp = 3;
        monster.coinDrop = 2;
        monster.speed = 2.3f;
        monster.coinPrefab = coinPrefab;
        monster.deathEffect = deathEffect;
        monster.deathSound = SoundFX.Sound.ZombieGroan;

        root.AddComponent<ZombieGroan>();
        return SavePrefab(root, PrefabDir + "/Monster_Zombie.prefab");
    }

    // Model scale that makes the prefab this many meters tall.
    static float ScaleToHeight(GameObject prefab, float meters)
    {
        var temp = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        float height = 0f;
        foreach (Renderer r in temp.GetComponentsInChildren<Renderer>())
            height = Mathf.Max(height, r.bounds.max.y - temp.transform.position.y);
        Object.DestroyImmediate(temp);
        return height > 0.01f ? meters / height : 1f;
    }

    static RuntimeAnimatorController BuildZombieAnimator()
    {
        string path = DataDir + "/ZombieAnimator.controller";
        AssetDatabase.DeleteAsset(path);   // rebuild from scratch every time
        var controller = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(path);
        var machine = controller.layers[0].stateMachine;

        var idle = machine.AddState("Idle");
        idle.motion = LoadClip(ZombieAnimDir + "free_sample_zombie@zombie_idle.FBX");
        var walk = machine.AddState("Walk");
        walk.motion = LoadClip(ZombieAnimDir + "free_sample_zombie@zombie_walk_forward.FBX");
        var die = machine.AddState("Die");
        die.motion = LoadClip(ZombieAnimDir + "free_sample_zombie@zombie_death_standing.FBX");
        var attack = machine.AddState("Attack");
        attack.motion = LoadClip(ZombieAnimDir + "free_sample_zombie@zombie_attack.FBX");
        machine.defaultState = idle;

        EditorUtility.SetDirty(controller);
        return controller;
    }

    static AnimationClip LoadClip(string fbxPath)
    {
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            if (o is AnimationClip clip && !clip.name.StartsWith("__preview__")) return clip;
        Debug.LogWarning("No animation in " + fbxPath);
        return null;
    }

    // Boss (#23): a giant turtle (red shell, so it looks different from the blue turtle monster).
    // HP and coins are set by the spawner (later bosses are tougher).
    static GameObject BuildBossPrefab(GameObject coinPrefab, GameObject deathEffect, GameObject minion, Material redShell)
    {
        const float scale = 1.9f;
        var root = new GameObject("Monster_Boss_Turtle");
        var col = root.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.5f * scale;
        var rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        var look = root.AddComponent<CharacterModel>();
        look.modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TurtlePrefab);
        look.modelScale = scale;
        look.turnSpeed = 6f;
        look.materialOverride = redShell;   // same texture atlas as the slimes: blue parts turn red
        look.selfLight = MonsterSelfLight;

        var monster = root.AddComponent<Monster>();
        monster.maxHp = 40;
        monster.coinDrop = 12;
        monster.speed = 2.6f;
        monster.coinPrefab = coinPrefab;
        monster.deathEffect = deathEffect;
        monster.deathSound = SoundFX.Sound.DeathRed;
        monster.knockbackScale = 0.05f;   // balls barely push it
        monster.staggerOnHit = false;     // keeps walking while being hit

        var boss = root.AddComponent<Boss>();
        boss.minionPrefab = minion;

        return SavePrefab(root, PrefabDir + "/Monster_Boss_Turtle.prefab");
    }

    // ------------------------------------------------------------------ effects (#13)

    class FxSet
    {
        public GameObject hitSpark, coinSparkle, deathBlue, deathRed;
        public GameObject fireBurst, iceBurst, poisonBurst;   // ball types (#20)
        public GameObject deathBoss;                          // boss (#23)
        public GameObject deathTurtle;                        // turtle monster (#26)
        public Material flash;
        public VolumeProfile gamePost, menuPost;
    }

    // ------------------------------------------------------------------ post-processing (#16)

    // Bloom (bright things glow), vignette (darker edges), richer colors.
    static VolumeProfile BuildPostProfile(string name, float bloom, float vignette, float saturation, float contrast,
                                          Color? tint = null)
    {
        string path = DataDir + "/" + name + ".asset";
        AssetDatabase.DeleteAsset(path);   // rebuild from scratch every time
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);

        var b = profile.Add<Bloom>(true);
        b.threshold.Override(1f);
        b.intensity.Override(bloom);
        b.scatter.Override(0.7f);

        var v = profile.Add<Vignette>(true);
        v.intensity.Override(vignette);
        v.smoothness.Override(0.45f);

        var c = profile.Add<ColorAdjustments>(true);
        c.saturation.Override(saturation);
        c.contrast.Override(contrast);
        if (tint.HasValue) c.colorFilter.Override(tint.Value);

        var t = profile.Add<Tonemapping>(true);
        t.mode.Override(TonemappingMode.Neutral);

        // Volume components must be saved inside the profile asset.
        foreach (var component in profile.components)
        {
            component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(component, profile);
        }
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        return profile;
    }

    static void AddPostProcessing(Camera cam, VolumeProfile profile)
    {
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        var volume = new GameObject("Global Volume").AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 1f;
        volume.sharedProfile = profile;
    }

    static FxSet BuildEffects()
    {
        EnsureFolder(PrefabDir + "/FX");

        // Flat white for the hit flash.
        var flash = AssetDatabase.LoadAssetAtPath<Material>(MaterialDir + "/FX_Flash.mat");
        if (flash == null)
        {
            flash = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(flash, MaterialDir + "/FX_Flash.mat");
        }
        flash.SetColor("_BaseColor", Color.white);
        EditorUtility.SetDirty(flash);

        // Particles are small 3D cubes (low-poly debris); their color comes from the particle color.
        var particle = AssetDatabase.LoadAssetAtPath<Material>(MaterialDir + "/FX_Particle.mat");
        if (particle == null)
        {
            particle = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(particle, MaterialDir + "/FX_Particle.mat");
        }
        particle.SetColor("_BaseColor", Color.white);
        EditorUtility.SetDirty(particle);

        return new FxSet
        {
            flash = flash,
            hitSpark = BuildBurst("FX_HitSpark", new Color(1f, 1f, 0.85f), new Color(1f, 0.8f, 0.2f),
                count: 8, speed: new Vector2(3f, 6f), size: new Vector2(0.06f, 0.12f), life: 0.25f, gravity: 0.5f, material: particle),
            coinSparkle = BuildBurst("FX_CoinSparkle", new Color(1f, 0.95f, 0.4f), new Color(1f, 0.7f, 0.1f),
                count: 12, speed: new Vector2(1.5f, 3.5f), size: new Vector2(0.06f, 0.14f), life: 0.45f, gravity: -0.3f, material: particle),
            deathBlue = BuildBurst("FX_Death_Blue", new Color(0.3f, 0.6f, 1f), new Color(0.75f, 0.9f, 1f),
                count: 22, speed: new Vector2(2.5f, 6f), size: new Vector2(0.12f, 0.28f), life: 0.8f, gravity: 1.5f, material: particle),
            deathRed = BuildBurst("FX_Death_Red", new Color(1f, 0.25f, 0.2f), new Color(1f, 0.7f, 0.3f),
                count: 30, speed: new Vector2(3f, 7f), size: new Vector2(0.14f, 0.32f), life: 0.9f, gravity: 1.5f, material: particle),
            fireBurst = BuildBurst("FX_Fire", new Color(1f, 0.85f, 0.2f), new Color(1f, 0.3f, 0.05f),
                count: 26, speed: new Vector2(3f, 7f), size: new Vector2(0.12f, 0.3f), life: 0.45f, gravity: -0.4f, material: particle),
            iceBurst = BuildBurst("FX_Ice", new Color(0.85f, 0.97f, 1f), new Color(0.4f, 0.8f, 1f),
                count: 14, speed: new Vector2(1.5f, 4f), size: new Vector2(0.08f, 0.18f), life: 0.5f, gravity: 1f, material: particle),
            poisonBurst = BuildBurst("FX_Poison", new Color(0.55f, 1f, 0.25f), new Color(0.2f, 0.6f, 0.1f),
                count: 12, speed: new Vector2(0.8f, 2f), size: new Vector2(0.1f, 0.22f), life: 0.8f, gravity: -0.5f, material: particle),
            deathBoss = BuildBurst("FX_Death_Boss", new Color(0.45f, 0.75f, 0.3f), new Color(1f, 0.85f, 0.3f),
                count: 80, speed: new Vector2(4f, 11f), size: new Vector2(0.2f, 0.5f), life: 1.3f, gravity: 1.5f, material: particle),
            deathTurtle = BuildBurst("FX_Death_Turtle", new Color(0.25f, 0.55f, 1f), new Color(0.55f, 0.95f, 0.85f),
                count: 34, speed: new Vector2(3f, 7f), size: new Vector2(0.14f, 0.34f), life: 0.9f, gravity: 1.5f, material: particle),
        };
    }

    static GameObject BuildBurst(string name, Color colorA, Color colorB, int count, Vector2 speed, Vector2 size, float life, float gravity, Material material)
    {
        var go = new GameObject(name);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = life + 0.2f;
        main.loop = false;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
        main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
        main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = ParticleSystemStopAction.Destroy;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.15f;

        var sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true;
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        return SavePrefab(go, PrefabDir + "/FX/" + name + ".prefab");
    }

    // Copy of the slime material whose blue colors are turned red.
    static Material BuildRedSlimeMaterial()
    {
        Texture2D albedo = HueShiftedCopy(PolyartAlbedo, MaterialDir + "/SlimeRed_Albedo.png");
        Texture2D emission = HueShiftedCopy(PolyartEmission, MaterialDir + "/SlimeRed_Emission.png");

        var source = AssetDatabase.LoadAssetAtPath<Material>(SlimeMaterial);
        string path = MaterialDir + "/SlimeRed.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(source);
            AssetDatabase.CreateAsset(mat, path);
        }
        else mat.CopyPropertiesFromMaterial(source);

        mat.SetTexture("_BaseMap", albedo);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", albedo);
        if (emission != null && mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", emission);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Texture2D HueShiftedCopy(string sourcePath, string targetPath)
    {
        if (!File.Exists(sourcePath)) return null;
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.LoadImage(File.ReadAllBytes(sourcePath));

        Color[] pixels = tex.GetPixels();
        for (int i = 0; i < pixels.Length; i++)
        {
            Color c = pixels[i];
            Color.RGBToHSV(c, out float h, out float s, out float v);
            if (s > 0.3f && h > 0.5f && h < 0.8f)   // blue / violet
            {
                float newHue = Mathf.Repeat((h - 0.62f) * 0.4f, 1f); // -> red
                Color shifted = Color.HSVToRGB(newHue, Mathf.Min(1f, s * 1.1f), v);
                shifted.a = c.a;
                pixels[i] = shifted;
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes(targetPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(targetPath);
        var src = (TextureImporter)AssetImporter.GetAtPath(sourcePath);
        var dst = (TextureImporter)AssetImporter.GetAtPath(targetPath);
        if (src != null && dst != null)
        {
            dst.filterMode = src.filterMode;
            dst.mipmapEnabled = src.mipmapEnabled;
            dst.wrapMode = src.wrapMode;
            dst.sRGBTexture = src.sRGBTexture;
            dst.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(targetPath);
    }

    // ------------------------------------------------------------------ game scene

    static void BuildGameScene(HeroRoster roster, WeaponRoster weapons, CardIcons icons, GameObject blue, GameObject red,
                               GameObject turtle, GameObject boss, GameObject zombie, FxSet fx)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        var cam = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
        cam.farClipPlane = 250f;
        cam.transform.position = new Vector3(0, 2.2f, -4f);    // behind the hero (Fix #29), Stage moves it
        cam.transform.rotation = Quaternion.Euler(14, 0, 0);
        AddPostProcessing(cam, fx.gamePost);

        // Horror night: dark blue-gray mist, a dark sky the same color, pale moonlight.
        // Not pitch black: streets, monsters and the hero stay easy to see.
        Color night = new Color(0.1f, 0.11f, 0.15f);   // a bit lighter: monsters show against the mist
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = night;
        RenderSettings.fogStartDistance = 30f;    // monsters come out of the mist (spawn 22-30 m: already visible)
        RenderSettings.fogEndDistance = 130f;   // gun light beams still show from far away
        RenderSettings.skybox = null;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = night;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.3f, 0.34f, 0.46f);
        RenderSettings.ambientEquatorColor = new Color(0.2f, 0.2f, 0.25f);
        RenderSettings.ambientGroundColor = new Color(0.1f, 0.09f, 0.1f);

        var light = Object.FindAnyObjectByType<Light>();
        if (light != null)
        {
            light.name = "Moonlight";
            light.transform.rotation = Quaternion.Euler(40, -35, 0);
            light.color = new Color(0.62f, 0.7f, 0.95f);
            light.intensity = 0.8f;
            light.shadows = LightShadows.Soft;
        }

        // The city (#29): roads, buildings, parks, parked cars.
        CityBuilder.Result city = CityBuilder.Build();

        var stage = new GameObject("Stage").AddComponent<Stage>();
        stage.halfSize = CityBuilder.HalfSize;
        stage.followCamera = cam;
        var map = stage.gameObject.AddComponent<CityMap>();
        map.halfSize = CityBuilder.HalfSize;
        map.roadPitch = CityBuilder.Pitch;
        map.roadHalf = CityBuilder.RoadHalf;
        map.laneOffset = CityBuilder.LaneOffset;
        map.carPrefabs = city.carPrefabs;
        map.hiddenSpots = city.hiddenSpots;      // guns hidden in back alleys and parks (#30)
        map.weapons = weapons;
        map.beamMaterial = city.beamMaterial;

        var player = GameObject.CreatePrimitive(PrimitiveType.Cube);
        player.name = "Player";
        player.transform.position = new Vector3(0, 0.5f, 0);   // on the middle crossing
        player.GetComponent<Collider>().isTrigger = true;      // touches monsters / coins, walls are done by Mover
        var rb = player.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        player.AddComponent<CharacterModel>();          // model comes from the chosen hero
        player.AddComponent<PlayerController>().roster = roster;
        player.AddComponent<BallShooter>().weapons = weapons;

        // A small warm light around the hero, so you see who is close in the dark.
        var heroLight = new GameObject("Hero Light").AddComponent<Light>();
        heroLight.transform.SetParent(player.transform, false);
        heroLight.transform.localPosition = new Vector3(0f, 2.2f, 0f);
        heroLight.type = LightType.Point;
        heroLight.range = 13f;
        heroLight.intensity = 2.6f;
        heroLight.color = new Color(1f, 0.85f, 0.65f);
        heroLight.shadows = LightShadows.None;

        var spawner = new GameObject("Monster Spawner").AddComponent<MonsterSpawner>();
        spawner.blueMonster = blue;
        spawner.redMonster = red;
        spawner.boss = boss;
        spawner.turtleMonster = turtle;
        spawner.zombieMonster = zombie;

        var effects = new GameObject("Effects").AddComponent<Effects>();
        effects.hitSpark = fx.hitSpark;
        effects.coinSparkle = fx.coinSparkle;
        effects.flashMaterial = fx.flash;
        effects.fireBurst = fx.fireBurst;
        effects.iceBurst = fx.iceBurst;
        effects.poisonBurst = fx.poisonBurst;
        new GameObject("Sound FX").AddComponent<SoundFX>();
        new GameObject("Music").AddComponent<MusicPlayer>().track = MusicPlayer.Track.Game;

        // HUD
        var canvas = CreateCanvas("HUD Canvas");
        var hud = canvas.gameObject.AddComponent<HUD>();
        canvas.gameObject.AddComponent<DamageNumbers>();
        canvas.gameObject.AddComponent<ThreatIndicators>();   // red edge arrows: monsters you can't see
        hud.coinsText = CreateText(canvas, "Coins", "COINS  0", 54, TitleColor, Vector2.zero, new Vector2(600, 80));
        Anchor(hud.coinsText, new Vector2(0, 1), new Vector2(40, -30), TextAnchor.UpperLeft);
        hud.heartsText = CreateText(canvas, "Hearts", "♥ ♥ ♥", 64, new Color(1f, 0.3f, 0.3f), Vector2.zero, new Vector2(600, 90));
        Anchor(hud.heartsText, new Vector2(0, 1), new Vector2(40, -105), TextAnchor.UpperLeft);
        hud.heartsText.supportRichText = true;
        hud.timeText = CreateText(canvas, "Time", "0:00", 54, Color.white, Vector2.zero, new Vector2(600, 80));
        Anchor(hud.timeText, new Vector2(1, 1), new Vector2(-40, -30), TextAnchor.UpperRight);
        foreach (var t in new[] { hud.coinsText, hud.timeText }) { t.fontStyle = GameFont.Style; AddOutline(t); }

        // Car health + speed (while driving) and the "E  DRIVE" hint under the hero (#29)
        hud.carText = CreateText(canvas, "Car", "CAR", 40, Color.white, Vector2.zero, new Vector2(900, 60));
        Anchor(hud.carText, new Vector2(0.5f, 0f), new Vector2(0, 130), TextAnchor.LowerCenter);
        hud.carText.rectTransform.pivot = new Vector2(0.5f, 0f);
        hud.carText.supportRichText = true;
        hud.promptText = CreateText(canvas, "Prompt", "", 40, new Color(1f, 0.95f, 0.6f), new Vector2(0, -150), new Vector2(900, 60));

        // Found guns under the hearts + a hint at the start (#30)
        hud.gunsText = CreateText(canvas, "Guns", "GUNS  1/4", 40, new Color(0.75f, 0.9f, 1f), Vector2.zero, new Vector2(700, 60));
        Anchor(hud.gunsText, new Vector2(0, 1), new Vector2(40, -190), TextAnchor.UpperLeft);
        var gunHint = CreateText(canvas, "Gun Hint", "", 40, TitleColor, new Vector2(0, 245), new Vector2(1600, 70));   // under "GUNS 1/4", not on it
        AddPrompt(gunHint, "3 GUNS ARE HIDDEN IN THE BACK ALLEYS — FOLLOW THE LIGHT BEAMS!",
                           "3 GUNS ARE HIDDEN IN THE BACK ALLEYS — FOLLOW THE LIGHT BEAMS!", 9f);

        // Crosshair in the screen center: shots fly there (Fix #29)
        hud.crosshairText = CreateText(canvas, "Crosshair", "+", 64, Color.white, Vector2.zero, new Vector2(300, 100));
        hud.crosshairText.fontStyle = GameFont.Style;
        hud.crosshairText.raycastTarget = false;
        AddOutline(hud.crosshairText);

        BuildLevelUi(canvas, icons);
        BuildBossUi(canvas);
        BuildPauseUi(canvas);
        BuildGameOverUi(canvas);
        CreateEventSystem();   // card / menu buttons need it

        // Controls hint at the start of a run (fades out)
        var controls = CreateText(canvas, "Controls Hint", "", 30, new Color(1f, 1f, 1f, 0.9f), Vector2.zero, new Vector2(1100, 50));
        Anchor(controls, new Vector2(1, 1), new Vector2(-40, -115), TextAnchor.UpperRight);   // under the distance
        AddPrompt(controls, "WASD move  ·  MOUSE look  ·  CLICK shoot  ·  SHIFT run  ·  E car  ·  Q gun  ·  ESC pause",
                            "L-STICK move  ·  R-STICK look  ·  RT shoot  ·  LB run  ·  Y car  ·  X gun  ·  START pause", 10f);

        EditorSceneManager.SaveScene(scene, GameScene);
    }

    // Boss HP bar (top center) and the "BOSS INCOMING!" warning.
    static void BuildBossUi(Transform canvas)
    {
        var bar = canvas.gameObject.AddComponent<BossBar>();
        Sprite sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        var rootGo = new GameObject("Boss Bar", typeof(RectTransform));
        rootGo.transform.SetParent(canvas, false);
        var root = rootGo.GetComponent<RectTransform>();
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 1f);
        root.anchoredPosition = new Vector2(0, -25);
        root.sizeDelta = new Vector2(820, 120);
        bar.root = rootGo;

        bar.nameText = CreateText(rootGo.transform, "Name", "GIANT TURTLE", 44, new Color(1f, 0.45f, 0.35f), new Vector2(0, 30), new Vector2(800, 60));

        var backGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
        backGo.transform.SetParent(rootGo.transform, false);
        SetRect(backGo.GetComponent<RectTransform>(), new Vector2(0, -28), new Vector2(800, 36));
        var back = backGo.GetComponent<Image>();
        back.sprite = sprite;
        back.type = Image.Type.Sliced;
        back.color = new Color(0f, 0f, 0f, 0.7f);

        var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillGo.transform.SetParent(backGo.transform, false);
        var fill = fillGo.GetComponent<RectTransform>();
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.offsetMin = new Vector2(3, 3);
        fill.offsetMax = new Vector2(-3, -3);
        var fillImage = fillGo.GetComponent<Image>();
        fillImage.sprite = sprite;
        fillImage.type = Image.Type.Sliced;
        fillImage.color = new Color(0.95f, 0.25f, 0.2f);
        bar.fill = fill;

        bar.warningText = CreateText(canvas, "Boss Warning", "BOSS INCOMING!", 100, new Color(1f, 0.25f, 0.2f), new Vector2(0, 170), new Vector2(1400, 150));
    }

    // Hidden PAUSE menu (Esc / P): RESUME, RESTART, MAIN MENU and a volume slider.
    static void BuildPauseUi(Transform canvas)
    {
        var pause = canvas.gameObject.AddComponent<PauseMenu>();
        pause.menuSceneName = Path.GetFileNameWithoutExtension(MenuScene);

        var panel = CreateEmptyPanel(canvas, "Pause Panel");
        panel.gameObject.AddComponent<Image>().color = new Color(0.02f, 0.03f, 0.07f, 0.7f);
        pause.panel = panel.gameObject;

        var box = CreateBox(panel, new Vector2(0, 0), new Vector2(720, 760));
        CreateText(box, "Title", "PAUSED", 110, TitleColor, new Vector2(0, 280), new Vector2(700, 150));
        AddButton(box, "RESUME", new Vector2(0, 140), pause.Resume, new Vector2(500, 95));
        AddButton(box, "RESTART", new Vector2(0, 25), pause.Restart, new Vector2(500, 95));
        AddButton(box, "MAIN MENU", new Vector2(0, -90), pause.MainMenu, new Vector2(500, 95));

        CreateText(box, "Volume Label", "Volume", 38, Color.white, new Vector2(0, -190), new Vector2(500, 60));
        var sliderGo = DefaultControls.CreateSlider(UiResources());
        sliderGo.transform.SetParent(box, false);
        SetRect(sliderGo.GetComponent<RectTransform>(), new Vector2(0, -240), new Vector2(460, 30));
        var slider = sliderGo.GetComponent<Slider>();
        slider.minValue = 0; slider.maxValue = 1; slider.value = 1;
        pause.volumeSlider = slider;   // listener is added by PauseMenu at runtime

        AddPrompt(CreateText(box, "Keys", "ESC = resume", 28, new Color(0.75f, 0.78f, 0.85f), new Vector2(0, -330), new Vector2(600, 50)),
                  "ESC = resume", "START / B = resume");
        panel.gameObject.SetActive(false);
    }

    // Dark rounded box (child of a panel) that holds a menu's content.
    static Transform CreateBox(Transform parent, Vector2 position, Vector2 size)
    {
        var go = new GameObject("Box", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        SetRect(go.GetComponent<RectTransform>(), position, size);
        var image = go.GetComponent<Image>();
        image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        image.type = Image.Type.Sliced;
        image.color = PanelColor;
        return go.transform;
    }

    // Hidden GAME OVER screen: dark overlay, a box with stats, best distance and 2 buttons.
    static void BuildGameOverUi(Transform canvas)
    {
        var screen = canvas.gameObject.AddComponent<GameOverScreen>();
        screen.menuSceneName = Path.GetFileNameWithoutExtension(MenuScene);

        var panel = CreateEmptyPanel(canvas, "Game Over Panel");
        panel.gameObject.AddComponent<Image>().color = new Color(0.05f, 0.01f, 0.02f, 0.72f);
        panel.gameObject.AddComponent<CanvasGroup>();
        screen.panel = panel.gameObject;

        var box = CreateBox(panel, new Vector2(0, -20), new Vector2(940, 820));

        CreateText(box, "Title", "GAME OVER", 120, new Color(1f, 0.3f, 0.25f), new Vector2(0, 320), new Vector2(900, 160));
        screen.newBestText = CreateText(box, "New Best", "NEW BEST!", 58, TitleColor, new Vector2(0, 215), new Vector2(600, 80));
        screen.statsText = CreateText(box, "Stats", "SURVIVED   0:00", 48, Color.white, new Vector2(0, 40), new Vector2(800, 280));
        screen.statsText.supportRichText = true;
        screen.statsText.lineSpacing = 1.25f;
        screen.bestText = CreateText(box, "Best", "BEST   0:00", 40, new Color(0.7f, 0.85f, 1f), new Vector2(0, -150), new Vector2(800, 60));

        AddButton(box, "RETRY", new Vector2(-215, -265), screen.Retry, new Vector2(390, 95));
        AddButton(box, "MAIN MENU", new Vector2(215, -265), screen.MainMenu, new Vector2(390, 95));
        AddPrompt(CreateText(box, "Keys", "R = retry     ESC = main menu", 28, new Color(0.75f, 0.78f, 0.85f), new Vector2(0, -360), new Vector2(800, 50)),
                  "R = retry     ESC = main menu", "A = select     B = main menu");

        panel.gameObject.SetActive(false);
    }

    // XP bar + "LV n" at the bottom, and the hidden LEVEL UP panel with 3 card buttons.
    // UI input through the new Input System: mouse, keyboard and gamepad (#28).
    static void CreateEventSystem()
    {
        var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        go.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    // Makes a text switch between a keyboard and a gamepad hint (#28).
    static void AddPrompt(Text text, string keyboardMouse, string gamepad, float hideAfter = 0f)
    {
        var prompt = text.gameObject.AddComponent<InputPrompt>();
        prompt.keyboardMouse = keyboardMouse;
        prompt.gamepad = gamepad;
        prompt.hideAfter = hideAfter;
        text.text = keyboardMouse;
    }

    static Image CreateIcon(Transform parent, string name, Vector2 position, float size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        SetRect(go.GetComponent<RectTransform>(), position, new Vector2(size, size));
        var image = go.GetComponent<Image>();
        image.preserveAspect = true;
        image.raycastTarget = false;   // clicks go to the card button
        return image;
    }

    static void BuildLevelUi(Transform canvas, CardIcons icons)
    {
        var level = canvas.gameObject.AddComponent<LevelSystem>();
        Sprite sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        // XP bar
        var barGo = new GameObject("XP Bar", typeof(RectTransform), typeof(Image));
        barGo.transform.SetParent(canvas, false);
        var bar = barGo.GetComponent<RectTransform>();
        bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(0.5f, 0f);
        bar.anchoredPosition = new Vector2(0, 36);
        bar.sizeDelta = new Vector2(900, 30);
        var barImage = barGo.GetComponent<Image>();
        barImage.sprite = sprite;
        barImage.type = Image.Type.Sliced;
        barImage.color = new Color(0f, 0f, 0f, 0.65f);

        var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillGo.transform.SetParent(barGo.transform, false);
        var fill = fillGo.GetComponent<RectTransform>();
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(0f, 1f);
        fill.offsetMin = new Vector2(3, 3);
        fill.offsetMax = new Vector2(-3, -3);
        var fillImage = fillGo.GetComponent<Image>();
        fillImage.sprite = sprite;
        fillImage.type = Image.Type.Sliced;
        fillImage.color = new Color(0.35f, 0.85f, 1f);
        level.xpFill = fill;

        level.levelText = CreateText(canvas, "Level", "LV 1", 48, new Color(0.45f, 0.9f, 1f), Vector2.zero, new Vector2(400, 70));
        Anchor(level.levelText, new Vector2(0.5f, 0f), new Vector2(0, 72), TextAnchor.LowerCenter);
        level.levelText.rectTransform.pivot = new Vector2(0.5f, 0f);

        level.ballsText = CreateText(canvas, "Balls", "BALLS: NORMAL", 36, Color.white, Vector2.zero, new Vector2(900, 60));
        Anchor(level.ballsText, new Vector2(0, 0), new Vector2(40, 120), TextAnchor.LowerLeft);
        level.ballsText.supportRichText = true;

        // Bottom left: picture of the gun + owned ball types (#25)
        level.icons = icons;
        level.ownedIcons = new Image[5];
        for (int i = 0; i < level.ownedIcons.Length; i++)
        {
            var slot = CreateIcon(canvas, "Owned Icon " + (i + 1), Vector2.zero, 84f);
            var rt = slot.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(36 + 92 * i, 26);
            slot.enabled = false;
            level.ownedIcons[i] = slot;
        }

        // Level-up panel: dark overlay over the whole screen
        var panel = CreateEmptyPanel(canvas, "Level Up Panel");
        var overlay = panel.gameObject.AddComponent<Image>();
        overlay.color = new Color(0.02f, 0.03f, 0.07f, 0.78f);
        level.panel = panel.gameObject;

        CreateText(panel, "Header", "LEVEL UP!", 110, TitleColor, new Vector2(0, 400), new Vector2(1200, 150));
        AddPrompt(CreateText(panel, "Hint", "Choose an upgrade  (click or press 1 / 2 / 3)", 38, Color.white, new Vector2(0, 310), new Vector2(1400, 70)),
                  "Choose an upgrade  (click or press 1 / 2 / 3)", "Choose an upgrade  (D-pad + A)");

        level.cardButtons = new Button[3];
        level.cardTitles = new Text[3];
        level.cardDescriptions = new Text[3];
        level.cardLevels = new Text[3];
        level.cardIcons = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            var button = AddButton(panel, "Card " + (i + 1), new Vector2(-480 + 480 * i, -60), null, new Vector2(420, 560));
            Object.DestroyImmediate(button.GetComponentInChildren<Text>().gameObject);   // our own texts below
            UnityEventTools.AddIntPersistentListener(button.onClick, new UnityAction<int>(level.Choose), i);

            var card = button.transform;
            level.cardButtons[i] = button;
            level.cardTitles[i] = CreateText(card, "Title", "TITLE", 44, TitleColor, new Vector2(0, 218), new Vector2(380, 80));
            level.cardIcons[i] = CreateIcon(card, "Icon", new Vector2(0, 100), 160f);
            var desc = CreateText(card, "Description", "Description", 32, Color.white, new Vector2(0, -50), new Vector2(380, 130));
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            level.cardDescriptions[i] = desc;
            level.cardLevels[i] = CreateText(card, "Level", "NEW!", 36, new Color(0.5f, 1f, 0.6f), new Vector2(0, -165), new Vector2(380, 70));
            AddPrompt(CreateText(card, "Key", "[" + (i + 1) + "]", 30, new Color(0.75f, 0.78f, 0.85f), new Vector2(0, -232), new Vector2(200, 60)),
                      "[" + (i + 1) + "]", "");
        }

        panel.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------ main menu

    static void BuildMenuScene(HeroRoster roster, VolumeProfile post)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        camGo.AddComponent<AudioListener>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = MenuBackground;
        camGo.transform.position = new Vector3(0, 1.6f, -7f);
        camGo.transform.LookAt(new Vector3(0, 1.1f, 0));
        AddPostProcessing(cam, post);

        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.3f;
        light.shadows = LightShadows.Soft;
        lightGo.transform.rotation = Quaternion.Euler(45, 20, 0);

        // Both heroes side by side, each on its own round stage (#30). Click one to choose it.
        var stageMaterial = GetOrCreateMaterial(MaterialDir + "/MenuStage.mat", Color.white);
        var showcase = new GameObject("Hero Showcase").transform;
        int heroCount = roster.heroes.Length;
        var models = new GameObject[heroCount];
        var stages = new Renderer[heroCount];
        for (int i = 0; i < heroCount; i++)
        {
            var hero = roster.heroes[i];
            float x = heroCount == 1 ? -2.6f : Mathf.Lerp(-3.9f, -1.3f, i / (float)(heroCount - 1));
            var position = new Vector3(x, 0f, 0f);

            var stage = GameObject.CreatePrimitive(PrimitiveType.Cylinder);   // keeps its collider: clicking the stage works too
            stage.name = "Stage " + hero.displayName;
            stage.transform.SetParent(showcase, false);
            stage.transform.position = position + Vector3.down * 0.05f;
            stage.transform.localScale = new Vector3(2.1f, 0.05f, 2.1f);
            stages[i] = stage.GetComponent<Renderer>();
            stages[i].sharedMaterial = stageMaterial;

            var go = (GameObject)PrefabUtility.InstantiatePrefab(hero.prefab, showcase);
            go.name = "Hero " + hero.displayName;
            Vector3 toCamera = camGo.transform.position - position;
            toCamera.y = 0f;
            go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(toCamera));
            go.transform.localScale = Vector3.one * hero.menuScale;

            // A capsule around the hero so the mouse can click it.
            Bounds b = new Bounds(position, Vector3.one);
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0) { b = renderers[0].bounds; foreach (var r in renderers) b.Encapsulate(r.bounds); }
            var capsule = go.AddComponent<CapsuleCollider>();
            float s = hero.menuScale;
            capsule.height = b.size.y / s;
            capsule.radius = Mathf.Max(b.size.x, b.size.z) * 0.35f / s;
            capsule.center = new Vector3(0f, (b.center.y - position.y) / s, 0f);
            models[i] = go;
        }

        CreateEventSystem();
        new GameObject("Sound FX").AddComponent<SoundFX>();
        new GameObject("Music").AddComponent<MusicPlayer>().track = MusicPlayer.Track.Menu;
        var canvas = CreateCanvas("Canvas");
        var menu = canvas.gameObject.AddComponent<MainMenu>();
        menu.gameSceneName = Path.GetFileNameWithoutExtension(GameScene);
        menu.roster = roster;
        menu.showcaseModels = models;
        menu.heroStages = stages;

        var title = CreateText(canvas, "Title", GameTitle, 130, TitleColor, new Vector2(430, 340), new Vector2(1100, 180));
        title.fontStyle = GameFont.Style;
        AddOutline(title);

        // Main buttons + hero select
        var main = CreateEmptyPanel(canvas, "Main Panel");
        AddButton(main, "NEW GAME", new Vector2(430, 130), menu.NewGame);
        AddButton(main, "UNLOCK FULL GAME", new Vector2(430, 10), menu.OpenUnlock);
        AddButton(main, "SETTINGS", new Vector2(430, -110), menu.OpenSettings);
        AddButton(main, "CREDITS", new Vector2(430, -230), menu.OpenCredits);

        // Hero names: MainMenu keeps each one under its hero's feet (#30)
        menu.heroNameTexts = new Text[heroCount];
        for (int i = 0; i < heroCount; i++)
        {
            var heroName = CreateText(main, "Hero Name " + roster.heroes[i].displayName, roster.heroes[i].displayName, 56,
                                      Color.white, new Vector2(-560 + 500 * i, -330), new Vector2(360, 90));
            heroName.raycastTarget = false;
            menu.heroNameTexts[i] = heroName;
        }
        AddPrompt(CreateText(main, "Hero Hint", "CLICK A HERO TO CHOOSE", 34, new Color(1f, 0.95f, 0.8f), new Vector2(-400, -460), new Vector2(800, 50)),
                  "CLICK A HERO TO CHOOSE  ( ← → )", "CHOOSE YOUR HERO  ( LB / RB )");
        menu.mainPanel = main.gameObject;
        menu.bestText = CreateText(main, "Best", "", 40, TitleColor, new Vector2(430, -345), new Vector2(600, 60));

        // Unlock full game
        var unlock = CreateBoxPanel(canvas, "Unlock Panel", "FULL GAME", menu);
        CreateText(unlock, "Body",
            "More worlds, more monsters\nand new ball evolutions\nare coming in the full version!\n\nStay tuned.",
            40, Color.white, new Vector2(0, 10), new Vector2(740, 360));
        menu.unlockPanel = unlock.gameObject;

        // Settings
        var settings = CreateBoxPanel(canvas, "Settings Panel", "SETTINGS", menu);
        CreateText(settings, "Volume Label", "Master Volume", 40, Color.white, new Vector2(0, 120), new Vector2(600, 60));
        var res = UiResources();
        var sliderGo = DefaultControls.CreateSlider(res);
        sliderGo.transform.SetParent(settings, false);
        SetRect(sliderGo.GetComponent<RectTransform>(), new Vector2(0, 60), new Vector2(500, 30));
        var slider = sliderGo.GetComponent<Slider>();
        slider.minValue = 0; slider.maxValue = 1; slider.value = 1;
        UnityEventTools.AddPersistentListener(slider.onValueChanged, new UnityAction<float>(menu.SetVolume));
        menu.volumeSlider = slider;

        var toggleGo = DefaultControls.CreateToggle(res);
        toggleGo.name = "Fullscreen Toggle";
        toggleGo.transform.SetParent(settings, false);
        SetRect(toggleGo.GetComponent<RectTransform>(), new Vector2(0, -40), new Vector2(200, 25));
        toggleGo.transform.localScale = Vector3.one * 2f;
        var label = toggleGo.GetComponentInChildren<Text>();
        label.text = "Fullscreen";
        label.font = GameFont.Get();
        label.color = Color.white;
        label.fontSize = 20;
        label.fontStyle = GameFont.Style;
        AddOutline(label);
        var toggle = toggleGo.GetComponent<Toggle>();
        UnityEventTools.AddPersistentListener(toggle.onValueChanged, new UnityAction<bool>(menu.SetFullscreen));
        menu.fullscreenToggle = toggle;
        menu.settingsPanel = settings.gameObject;

        // Credits
        var credits = CreateBoxPanel(canvas, "Credits Panel", "CREDITS", menu);
        CreateText(credits, "Body",
            "Game Design & Development\nDAVAASUREN TSERENTOGTOKH\ngithub.com/cecuboiz\n\n" +
            "Heroes, slimes, turtles: Dungeon Mason\n" +
            "Zombie: Supercyan\n" +
            "City: City Voxel Pack  ·  Cars: Nebula\n" +
            "Font: Lilita One (Juan Montoreano)\n\n" +
            "Made with Unity 6  ·  AI assistant: Claude",
            30, Color.white, new Vector2(0, 5), new Vector2(760, 420));
        menu.creditsPanel = credits.gameObject;

        unlock.gameObject.SetActive(false);
        settings.gameObject.SetActive(false);
        credits.gameObject.SetActive(false);

        EditorSceneManager.SaveScene(scene, MenuScene);
    }

    // ------------------------------------------------------------------ helpers

    // The UI font (GameFont): keep it dynamic, and let missing characters (♥ ▲ ← →)
    // come from Unity's built-in font, or from Arial / Segoe UI Symbol on the PC.
    static void ConfigureFont()
    {
        string path = "Assets/Resources/" + GameFont.ResourcePath + ".ttf";
        var importer = AssetImporter.GetAtPath(path) as TrueTypeFontImporter;
        if (importer == null) { Debug.LogWarning("Font not found: " + path + " (using Unity's built-in font)"); return; }
        importer.fontTextureCase = FontTextureCase.Dynamic;
        importer.includeFontData = true;
        importer.fontNames = new[] { "Lilita One", "Arial", "Segoe UI Symbol" };
        importer.fontReferences = new[] { GameFont.Builtin };
        importer.SaveAndReimport();
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path));
    }

    static GameObject SavePrefab(GameObject root, string path)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    static Material GetOrCreateMaterial(string path, Color color)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static DefaultControls.Resources UiResources()
    {
        return new DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
            checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
        };
    }

    static Transform CreateCanvas(string name)
    {
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        return go.transform;
    }

    static void SetRect(RectTransform rt, Vector2 position, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    // Pins a text to a screen corner (anchor 0..1), e.g. (0,1) = top left.
    static void Anchor(Text text, Vector2 corner, Vector2 offset, TextAnchor alignment)
    {
        var rt = text.rectTransform;
        rt.anchorMin = rt.anchorMax = corner;
        rt.pivot = corner;
        rt.anchoredPosition = offset;
        text.alignment = alignment;
    }

    // Dark outline + drop shadow so text stays readable on any background.
    static void AddOutline(Text text)
    {
        if (text.GetComponent<Outline>() != null) return;
        var outline = text.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0, 0, 0, 1f);
        outline.effectDistance = new Vector2(2.5f, -2.5f);
        var shadow = text.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0, 0, 0, 0.6f);
        shadow.effectDistance = new Vector2(4f, -5f);
    }

    static Text CreateText(Transform parent, string name, string content, int size, Color color, Vector2 position, Vector2 box)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        SetRect(go.GetComponent<RectTransform>(), position, box);
        var text = go.GetComponent<Text>();
        text.font = GameFont.Get();
        text.text = content;
        text.fontSize = size;
        text.fontStyle = GameFont.Style;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.lineSpacing = 1.1f;
        AddOutline(text);
        return text;
    }

    static Transform CreateEmptyPanel(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return go.transform;
    }

    // Dark box on the right side with a header and a BACK button.
    static Transform CreateBoxPanel(Transform parent, string name, string header, MainMenu menu)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        SetRect(go.GetComponent<RectTransform>(), new Vector2(430, -80), new Vector2(820, 660));
        var img = go.GetComponent<Image>();
        img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        img.type = Image.Type.Sliced;
        img.color = PanelColor;

        CreateText(go.transform, "Header", header, 62, TitleColor, new Vector2(0, 268), new Vector2(740, 90));
        AddButton(go.transform, "BACK", new Vector2(0, -265), menu.ShowMain, new Vector2(300, 80));
        return go.transform;
    }

    static Button AddButton(Transform parent, string label, Vector2 position, UnityAction onClick, Vector2? size = null)
    {
        var go = DefaultControls.CreateButton(UiResources());
        go.name = label + " Button";
        go.transform.SetParent(parent, false);
        SetRect(go.GetComponent<RectTransform>(), position, size ?? new Vector2(580, 95));

        go.GetComponent<Image>().color = Color.white;
        var button = go.GetComponent<Button>();
        var colors = button.colors;
        colors.normalColor = ButtonNormal;
        colors.highlightedColor = ButtonHighlight;
        colors.selectedColor = Color.Lerp(ButtonNormal, ButtonHighlight, 0.65f);   // gamepad selection is visible
        colors.pressedColor = ButtonPressed;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        var text = go.GetComponentInChildren<Text>();
        text.text = label;
        text.font = GameFont.Get();
        text.fontSize = 42;
        text.fontStyle = GameFont.Style;
        text.color = Color.white;
        AddOutline(text);

        if (onClick != null) UnityEventTools.AddPersistentListener(button.onClick, onClick);
        return button;
    }
}
