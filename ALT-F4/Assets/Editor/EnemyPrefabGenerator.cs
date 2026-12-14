using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class EnemyPrefabGenerator
{
    private const float PPU = 100f;
    private const float FRAME_RATE = 10f;

    [MenuItem("Tools/ALT-F4/Generate Enemy & Boss Prefabs")]
    public static void GenerateAll()
    {
        EnsureFolder("Assets/Prefabs");
        EnsureFolder("Assets/Prefabs/Enemies");
        EnsureFolder("Assets/Prefabs/Bosses");
        EnsureFolder("Assets/Animations");
        EnsureFolder("Assets/Animations/Generated");

        BuildMedievalWarrior();
        BuildBringerOfDeath();
        BuildEvilWizard2();
        BuildEvilWizard3();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[EnemyPrefabGenerator] All Enemy & Boss prefabs generated successfully!");
    }

    [MenuItem("Tools/ALT-F4/Generate All Characters & Mobs as Enemies")]
    public static void GenerateCharactersAndMobs()
    {
        EnsureFolder("Assets/Prefabs");
        EnsureFolder("Assets/Prefabs/Enemies");
        EnsureFolder("Assets/Animations");
        EnsureFolder("Assets/Animations/Generated");

        string root = "Assets/Sprites/Characters";
        var dirs = Directory.GetDirectories(root, "*", SearchOption.AllDirectories)
            .Where(d => !d.Contains("Projectile") && !d.Contains("VFX") && !d.Contains("NoneOutlined"))
            .ToList();

        int count = 0;
        foreach (string dir in dirs)
        {
            string[] pngs = Directory.GetFiles(dir, "*.png", SearchOption.TopDirectoryOnly);
            if (pngs.Length == 0) continue;

            string idle = FindSheet(pngs, "idle");
            string run = FindSheet(pngs, "run", "walk", "move");
            string atk = FindSheet(pngs, "attack1", "basicatk", "attack", "atk");
            string atk2 = FindSheet(pngs, "attack2", "atk2");
            string hurt = FindSheet(pngs, "hurt", "hit", "get hit", "take hit");
            string death = FindSheet(pngs, "death", "die");

            if (string.IsNullOrEmpty(idle) || string.IsNullOrEmpty(atk)) continue;

            string rawName = Path.GetFileName(dir);
            if (rawName.Equals("Sprites", System.StringComparison.OrdinalIgnoreCase) ||
                rawName.Equals("SpriteSheets", System.StringComparison.OrdinalIgnoreCase) ||
                rawName.Equals("SpriteSheet", System.StringComparison.OrdinalIgnoreCase))
            {
                rawName = Path.GetFileName(Path.GetDirectoryName(dir));
            }

            string cleanName = new string(rawName.Where(char.IsLetterOrDigit).ToArray());
            if (string.IsNullOrEmpty(cleanName)) continue;

            var sprites = new Dictionary<string, Sprite[]>
            {
                { "Idle", LoadAndSliceStrip(idle.Replace("\\", "/")) },
                { "Run", !string.IsNullOrEmpty(run) ? LoadAndSliceStrip(run.Replace("\\", "/")) : LoadAndSliceStrip(idle.Replace("\\", "/")) },
                { "Attack", LoadAndSliceStrip(atk.Replace("\\", "/")) },
                { "Hurt", !string.IsNullOrEmpty(hurt) ? LoadAndSliceStrip(hurt.Replace("\\", "/")) : LoadAndSliceStrip(idle.Replace("\\", "/")) },
                { "Death", !string.IsNullOrEmpty(death) ? LoadAndSliceStrip(death.Replace("\\", "/")) : LoadAndSliceStrip(idle.Replace("\\", "/")) }
            };
            if (!string.IsNullOrEmpty(atk2))
                sprites["Attack2"] = LoadAndSliceStrip(atk2.Replace("\\", "/"));

            if (sprites["Idle"].Length == 0) continue;

            var ctrl = CreateAnimator(cleanName, sprites);
            CreatePrefab("Assets/Prefabs/Enemies/" + cleanName + ".prefab", cleanName, sprites["Idle"][0], ctrl, d =>
            {
                d.maksimumCan = 100;
                d.kovalamaHizi = 3.2f;
                d.kilicHasari = 15;
                d.saldiriMenzili = 1.8f;
                d.saldiriBeklemeSuresi = 1.3f;
                d.ikinciSaldiriVarMi = sprites.ContainsKey("Attack2");
                d.saldiridaSersemlemez = true;
            });
            count++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[EnemyPrefabGenerator] Generated {count} enemy prefabs from Assets/Sprites/Characters!");
    }

    [MenuItem("Tools/ALT-F4/Fix ArchDemon Attack & Spell")]
    public static void FixArchDemonAttackAndSpell()
    {
        string folder = "Assets/Animations/Generated/DuskBorneArchDemon";
        string atkPath = folder + "/Attack.anim";
        AnimationClip atkClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(atkPath);
        if (atkClip == null) { Debug.LogError("Attack.anim not found!"); return; }

        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        var allKeys = AnimationUtility.GetObjectReferenceCurve(atkClip, binding);
        if (allKeys == null || allKeys.Length <= 12) { Debug.LogWarning("Attack.anim already split or too short."); return; }

        int splitIndex = 12;
        var demonKeys = allKeys.Take(splitIndex).ToArray();
        var spellKeys = allKeys.Skip(splitIndex).ToArray();
        for (int i = 0; i < spellKeys.Length; i++)
            spellKeys[i].time = i / FRAME_RATE;

        AnimationUtility.SetObjectReferenceCurve(atkClip, binding, demonKeys);
        int castFrame = Mathf.Clamp(8, 0, demonKeys.Length - 1);
        AnimationUtility.SetAnimationEvents(atkClip, new[]
        {
            new AnimationEvent { time = castFrame / FRAME_RATE, functionName = "BuyuFirlat" }
        });
        EditorUtility.SetDirty(atkClip);

        AnimationClip spellClip = new AnimationClip { frameRate = FRAME_RATE };
        var spellSettings = AnimationUtility.GetAnimationClipSettings(spellClip);
        spellSettings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(spellClip, spellSettings);
        AnimationUtility.SetObjectReferenceCurve(spellClip, binding, spellKeys);
        AssetDatabase.CreateAsset(spellClip, folder + "/ArchDemonSpell.anim");

        var spellCtrl = AnimatorController.CreateAnimatorControllerAtPath(folder + "/ArchDemonSpell.controller");
        var spellState = spellCtrl.layers[0].stateMachine.AddState("Spell");
        spellState.motion = spellClip;
        spellCtrl.layers[0].stateMachine.defaultState = spellState;

        GameObject spellGo = new GameObject("ArchDemonSpell");
        var sr = spellGo.AddComponent<SpriteRenderer>();
        sr.sprite = spellKeys[0].value as Sprite;
        sr.sortingOrder = 10;
        var anim = spellGo.AddComponent<Animator>();
        anim.runtimeAnimatorController = spellCtrl;
        var col = spellGo.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.4f;
        spellGo.AddComponent<ArchDemonSpell>();

        string spellPrefabPath = "Assets/Prefabs/ArchDemonSpell.prefab";
        GameObject savedSpell = PrefabUtility.SaveAsPrefabAsset(spellGo, spellPrefabPath);
        Object.DestroyImmediate(spellGo);

        string demonPrefabPath = "Assets/Prefabs/Enemies/DuskBorneArchDemon.prefab";
        GameObject demonRoot = PrefabUtility.LoadPrefabContents(demonPrefabPath);
        var dusman = demonRoot.GetComponent<Dusman>();
        if (dusman != null)
        {
            dusman.spellPrefab = savedSpell;
            Transform existingSpawn = demonRoot.transform.Find("SpellSpawnPoint");
            if (existingSpawn == null)
            {
                GameObject sp = new GameObject("SpellSpawnPoint");
                sp.transform.SetParent(demonRoot.transform, false);
                sp.transform.localPosition = new Vector3(0.9f, 0f, 0f);
                existingSpawn = sp.transform;
            }
            dusman.spellSpawnPoint = existingSpawn;
        }
        PrefabUtility.SaveAsPrefabAsset(demonRoot, demonPrefabPath);
        PrefabUtility.UnloadPrefabContents(demonRoot);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[EnemyPrefabGenerator] ArchDemon Attack split & ArchDemonSpell prefab wired!");
    }

    static string FindSheet(string[] files, params string[] keywords)
    {
        foreach (string kw in keywords)
        {
            var match = files.FirstOrDefault(f => Path.GetFileNameWithoutExtension(f).ToLowerInvariant().Contains(kw));
            if (match != null) return match;
        }
        return null;
    }

    static void BuildMedievalWarrior()
    {
        string baseDir = "Assets/Medieval Warrior Pack/Sprites";
        var sprites = new Dictionary<string, Sprite[]>
        {
            { "Idle", LoadAndSliceStrip(baseDir + "/Idle.png") },
            { "Run", LoadAndSliceStrip(baseDir + "/Run.png") },
            { "Attack", LoadAndSliceStrip(baseDir + "/Attack1.png") },
            { "Attack2", LoadAndSliceStrip(baseDir + "/Attack2.png") },
            { "Hurt", LoadAndSliceStrip(baseDir + "/Hit.png") },
            { "Death", LoadAndSliceStrip(baseDir + "/Death.png") }
        };

        var ctrl = CreateAnimator("MedievalWarrior", sprites);
        CreatePrefab("Assets/Prefabs/Enemies/MedievalWarrior.prefab", "MedievalWarrior", sprites["Idle"][0], ctrl, d =>
        {
            d.maksimumCan = 120;
            d.kovalamaHizi = 3.5f;
            d.kilicHasari = 18;
            d.saldiriMenzili = 1.8f;
            d.saldiriBeklemeSuresi = 1.1f;
            d.kalkanVarMi = true;
            d.ikinciSaldiriVarMi = true;
            d.saldiridaSersemlemez = true;
        });
    }

    static void BuildBringerOfDeath()
    {
        string sheetPath = "Assets/Bringer Of Death/Sprite Sheet/Bringer-of-Death-SpritSheet.png";
        Sprite[] all = LoadAndSliceGrid(sheetPath, 8, 8);
        // Bringer of Death 8x8 sheet: Row 0=Idle(0-7), Row 1=Walk(8-15), Row 2=Attack(16-23), Row 3=Hurt(24-27), Row 4=Death(28-37)
        var sprites = new Dictionary<string, Sprite[]>
        {
            { "Idle", SliceRange(all, 0, 8) },
            { "Run", SliceRange(all, 8, 8) },
            { "Attack", SliceRange(all, 16, 8) },
            { "Hurt", SliceRange(all, 24, 4) },
            { "Death", SliceRange(all, 28, 10) }
        };

        var ctrl = CreateAnimator("BringerOfDeath", sprites);
        CreatePrefab("Assets/Prefabs/Bosses/BringerOfDeath.prefab", "BringerOfDeath", sprites["Idle"][0], ctrl, d =>
        {
            d.maksimumCan = 350;
            d.kovalamaHizi = 2.4f;
            d.kilicHasari = 32;
            d.saldiriMenzili = 2.6f;
            d.saldiriBeklemeSuresi = 1.6f;
            d.kalkanVarMi = false;
            d.varsayilanSolaBakiyor = true;
            d.devriyeGezmesin = true;
            d.saldiridaSersemlemez = true;
        });
    }

    static void BuildEvilWizard2()
    {
        string baseDir = "Assets/Evil Wizard 2/Sprites";
        var sprites = new Dictionary<string, Sprite[]>
        {
            { "Idle", LoadAndSliceStrip(baseDir + "/Idle.png") },
            { "Run", LoadAndSliceStrip(baseDir + "/Run.png") },
            { "Attack", LoadAndSliceStrip(baseDir + "/Attack1.png") },
            { "Attack2", LoadAndSliceStrip(baseDir + "/Attack2.png") },
            { "Hurt", LoadAndSliceStrip(baseDir + "/Take hit.png") },
            { "Death", LoadAndSliceStrip(baseDir + "/Death.png") }
        };

        var ctrl = CreateAnimator("EvilWizard2", sprites);
        CreatePrefab("Assets/Prefabs/Bosses/EvilWizard2.prefab", "EvilWizard2", sprites["Idle"][0], ctrl, d =>
        {
            d.maksimumCan = 450;
            d.kovalamaHizi = 2.8f;
            d.kilicHasari = 28;
            d.saldiriMenzili = 2.4f;
            d.saldiriBeklemeSuresi = 1.4f;
            d.kalkanVarMi = false;
            d.ikinciSaldiriVarMi = true;
            d.devriyeGezmesin = true;
            d.saldiridaSersemlemez = true;
        });
    }

    static void BuildEvilWizard3()
    {
        string baseDir = "Assets/Evil Wizard 3/Sprites";
        var sprites = new Dictionary<string, Sprite[]>
        {
            { "Idle", LoadAndSliceStrip(baseDir + "/Idle.png") },
            { "Run", LoadAndSliceStrip(baseDir + "/Run.png") },
            { "Attack", LoadAndSliceStrip(baseDir + "/Attack.png") },
            { "Hurt", LoadAndSliceStrip(baseDir + "/Get hit.png") },
            { "Death", LoadAndSliceStrip(baseDir + "/Death.png") }
        };

        var ctrl = CreateAnimator("EvilWizard3", sprites);
        CreatePrefab("Assets/Prefabs/Bosses/EvilWizard3.prefab", "EvilWizard3", sprites["Idle"][0], ctrl, d =>
        {
            d.maksimumCan = 500;
            d.kovalamaHizi = 3.0f;
            d.kilicHasari = 30;
            d.saldiriMenzili = 2.5f;
            d.saldiriBeklemeSuresi = 1.3f;
            d.kalkanVarMi = false;
            d.devriyeGezmesin = true;
            d.saldiridaSersemlemez = true;
        });
    }

    static Sprite[] LoadAndSliceStrip(string path)
    {
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return new Sprite[0];

        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        int cols = Mathf.Max(1, tex.width / tex.height);
        return LoadAndSliceGrid(path, cols, 1);
    }

    static Sprite[] LoadAndSliceGrid(string path, int cols, int rows)
    {
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return new Sprite[0];

        bool dirty = false;
        if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; dirty = true; }
        if (ti.spriteImportMode != SpriteImportMode.Multiple) { ti.spriteImportMode = SpriteImportMode.Multiple; dirty = true; }
        if (ti.filterMode != FilterMode.Point) { ti.filterMode = FilterMode.Point; dirty = true; }
        if (!Mathf.Approximately(ti.spritePixelsToUnits, PPU)) { ti.spritePixelsToUnits = PPU; dirty = true; }

        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (ti.spritesheet == null || ti.spritesheet.Length <= 1)
        {
            int cellW = tex.width / cols;
            int cellH = tex.height / rows;
            var metas = new List<SpriteMetaData>();
            int idx = 0;
            for (int r = rows - 1; r >= 0; r--)
            {
                for (int c = 0; c < cols; c++)
                {
                    metas.Add(new SpriteMetaData
                    {
                        name = Path.GetFileNameWithoutExtension(path) + "_" + idx++,
                        rect = new Rect(c * cellW, r * cellH, cellW, cellH),
                        alignment = (int)SpriteAlignment.Center,
                        pivot = new Vector2(0.5f, 0.5f)
                    });
                }
            }
            ti.spritesheet = metas.ToArray();
            dirty = true;
        }

        if (dirty) ti.SaveAndReimport();

        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
    }

    static Sprite[] SliceRange(Sprite[] all, int start, int count)
    {
        if (all == null || all.Length == 0) return new Sprite[0];
        return all.Skip(start).Take(count).ToArray();
    }

    static AnimatorController CreateAnimator(string charName, Dictionary<string, Sprite[]> sprites)
    {
        string folder = "Assets/Animations/Generated/" + charName;
        EnsureFolder(folder);

        string ctrlPath = folder + "/" + charName + ".controller";
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);

        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Attack2", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("IsDead", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("IsBlocking", AnimatorControllerParameterType.Bool);

        var sm = ctrl.layers[0].stateMachine;

        var idleClip = CreateClip(folder + "/Idle.anim", sprites["Idle"], true, false);
        var runClip = CreateClip(folder + "/Run.anim", sprites["Run"], true, false);
        var atkClip = CreateClip(folder + "/Attack.anim", sprites["Attack"], false, true);
        var hurtClip = CreateClip(folder + "/Hurt.anim", sprites["Hurt"], false, false);
        var deathClip = CreateClip(folder + "/Death.anim", sprites["Death"], false, false);

        var idleState = sm.AddState("Idle"); idleState.motion = idleClip;
        var runState = sm.AddState("Run"); runState.motion = runClip;
        var atkState = sm.AddState("Attack"); atkState.motion = atkClip;
        var hurtState = sm.AddState("Hurt"); hurtState.motion = hurtClip;
        var deathState = sm.AddState("Death"); deathState.motion = deathClip;

        sm.defaultState = idleState;

        AddTransition(idleState, runState, false, 0f, AnimatorConditionMode.Greater, 0.1f, "Speed");
        AddTransition(runState, idleState, false, 0f, AnimatorConditionMode.Less, 0.1f, "Speed");

        AddAnyTransition(sm, atkState, "Attack", AnimatorConditionMode.If, 0f);
        AddTransition(atkState, idleState, true, 1f);

        if (sprites.ContainsKey("Attack2") && sprites["Attack2"].Length > 0)
        {
            var atk2Clip = CreateClip(folder + "/Attack2.anim", sprites["Attack2"], false, true);
            var atk2State = sm.AddState("Attack2"); atk2State.motion = atk2Clip;
            AddAnyTransition(sm, atk2State, "Attack2", AnimatorConditionMode.If, 0f);
            AddTransition(atk2State, idleState, true, 1f);
        }

        AddAnyTransition(sm, hurtState, "Hurt", AnimatorConditionMode.If, 0f);
        AddTransition(hurtState, idleState, true, 1f);

        AddAnyTransition(sm, deathState, "IsDead", AnimatorConditionMode.If, 0f);

        return ctrl;
    }

    static AnimationClip CreateClip(string path, Sprite[] frames, bool loop, bool addAttackEvent)
    {
        AnimationClip clip = new AnimationClip { frameRate = FRAME_RATE };
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        if (frames != null && frames.Length > 0)
        {
            var keyframes = new ObjectReferenceKeyframe[frames.Length];
            for (int i = 0; i < frames.Length; i++)
            {
                keyframes[i] = new ObjectReferenceKeyframe
                {
                    time = i / FRAME_RATE,
                    value = frames[i]
                };
            }
            var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

            if (addAttackEvent)
            {
                int hitFrame = Mathf.Clamp(Mathf.RoundToInt(frames.Length * 0.55f), 0, frames.Length - 1);
                AnimationUtility.SetAnimationEvents(clip, new[]
                {
                    new AnimationEvent
                    {
                        time = hitFrame / FRAME_RATE,
                        functionName = "DusmanVurusunuUygula"
                    }
                });
            }
        }

        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    static void AddTransition(AnimatorState from, AnimatorState to, bool hasExitTime, float exitTime, AnimatorConditionMode? mode = null, float threshold = 0f, string param = null)
    {
        var t = from.AddTransition(to);
        t.hasExitTime = hasExitTime;
        t.exitTime = exitTime;
        t.duration = 0f;
        if (mode.HasValue && !string.IsNullOrEmpty(param))
            t.AddCondition(mode.Value, threshold, param);
    }

    static void AddAnyTransition(AnimatorStateMachine sm, AnimatorState to, string param, AnimatorConditionMode mode, float threshold)
    {
        var t = sm.AddAnyStateTransition(to);
        t.hasExitTime = false;
        t.duration = 0f;
        t.canTransitionToSelf = false;
        t.AddCondition(mode, threshold, param);
    }

    static void CreatePrefab(string path, string name, Sprite defaultSprite, AnimatorController ctrl, System.Action<Dusman> configure)
    {
        GameObject go = new GameObject(name);
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        if (enemyLayer != -1) go.layer = enemyLayer;
        try { go.tag = "Enemy"; } catch { }

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = defaultSprite;

        var anim = go.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;

        var rb = go.AddComponent<Rigidbody2D>();
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var col = go.AddComponent<CapsuleCollider2D>();
        col.size = new Vector2(0.8f, 1.5f);

        var dusman = go.AddComponent<Dusman>();
        int playerLayer = LayerMask.NameToLayer("Player");
        dusman.oyuncuKatmani = playerLayer != -1 ? (1 << playerLayer) : ~0;
        int groundLayer = LayerMask.NameToLayer("Ground");
        if (groundLayer != -1) dusman.zeminKatmani = 1 << groundLayer;

        GameObject saldiriObj = new GameObject("SaldiriNoktasi");
        saldiriObj.transform.SetParent(go.transform, false);
        saldiriObj.transform.localPosition = new Vector3(0.9f, 0f, 0f);
        dusman.saldiriNoktasi = saldiriObj.transform;

        configure?.Invoke(dusman);

        if (dusman.varsayilanSolaBakiyor)
            saldiriObj.transform.localPosition = new Vector3(-0.9f, 0f, 0f);

        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
    }

    static void EnsureFolder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string name = Path.GetFileName(path);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
