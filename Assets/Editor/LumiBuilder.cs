using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Monta o jogo Lumi inteiro a partir do código: sprites provisórios, sons, animações,
/// prefabs e as cenas (menu, 3 fases, game over e vitória).
///
/// Menu da Unity:  Lumi > Reconstruir tudo
///
/// ATENÇÃO: reconstruir APAGA e recria as cenas e os assets da pasta Assets/Generated.
/// Depois que você começar a editar as fases à mão, não use mais o "Reconstruir tudo".
///
/// Para mudar o desenho das fases, edite os mapas em texto (LevelMaps) mais abaixo:
///   #  chão          H  escada         ^  espinho      o  fagulha (moeda)
///   G  cristal       +  coração        E  inimigo      F  morcego (voa)
///   C  checkpoint    X  farol (fim)    =  plataforma móvel    P  início do jogador
/// </summary>
public static class LumiBuilder
{
    const string Root = "Assets/Generated";
    const string SpriteDir = Root + "/Sprites";
    const string AudioDir = Root + "/Audio";
    const string AnimDir = Root + "/Animations";
    const string TileDir = Root + "/Tiles";
    const string PrefabDir = Root + "/Prefabs";
    const string SceneDir = "Assets/Scenes";
    const int GroundLayer = 6;
    const int PPU = 32;

    // ------------------------------------------------------------------ Mapas das fases

    class LevelDef
    {
        public string Scene, Title, Subtitle;
        public string[] Map;
        public Color32 Background, Dirt, Top, Speck;
        public int PlatformRange;
        public string MusicName;
        public (int x, int y, string text)[] Hints;
    }

    static readonly LevelDef[] Levels =
    {
        new LevelDef {
            Scene = "Level1", Title = "Fase 1 - Floresta Adormecida",
            Subtitle = "Lumi acorda na floresta escura.",
            Map = new[] {
                "                                                                                ",
                "                                                                                ",
                "                                                                                ",
                "                                                                                ",
                "                                                                                ",
                "                                         ooo                                    ",
                "               oo    ooo        oo                 oo     oGo          +        ",
                "      o o o         #####                ###             #####        ###       ",
                "  P                       ^  E      C    ###   E                ^^  E       X   ",
                "###############  ##############   #################  ###########################",
                "###############  ##############   #################  ###########################",
                "###############  ##############   #################  ###########################",
            },
            Background = new Color32(18, 28, 52, 255), Dirt = new Color32(92, 64, 46, 255),
            Top = new Color32(86, 168, 92, 255), Speck = new Color32(70, 48, 34, 255),
            PlatformRange = 5, MusicName = "music_forest",
            Hints = new[] {
                (4, 6, "← → para andar\nEspaço para pular"),
                (13, 6, "Segure Espaço\npara pular mais alto"),
                (27, 6, "Pule em cima\ndas sombras!"),
                (36, 6, "Checkpoint"),
            }
        },
        new LevelDef {
            Scene = "Level2", Title = "Fase 2 - Cavernas de Cristal",
            Subtitle = "Escale e corra para atravessar as cavernas.",
            Map = new[] {
                "##########################################################################################",
                "                                                                                          ",
                "                                                                                          ",
                "            ooo                                                                           ",
                "           H                                                                              ",
                "           H###                                                      H  o o o+            ",
                "           H###                                                      H#########           ",
                "           H###                   ooo                   o o o        H                    ",
                "           H###                  o   o          G                    H                    ",
                "           H###                                ###                   H                    ",
                "  P  o o o H###       E    oo           C    E       ==           C  H    E     ^^    X   ",
                "#################################     ###############          ###########################",
                "#################################     ###############          ###########################",
                "#################################     ###############          ###########################",
            },
            Background = new Color32(16, 12, 30, 255), Dirt = new Color32(70, 60, 96, 255),
            Top = new Color32(110, 200, 196, 255), Speck = new Color32(54, 46, 76, 255),
            PlatformRange = 6, MusicName = "music_cave",
            Hints = new[] {
                (6, 7, "↑ ↓ para escalar"),
                (30, 8, "Segure Shift para correr\ne pular mais longe"),
                (51, 8, "Plataformas se movem:\nespere o momento certo"),
            }
        },
        new LevelDef {
            Scene = "Level3", Title = "Fase 3 - Torre do Farol",
            Subtitle = "Suba a torre e reacenda o farol!",
            Map = new[] {
                "                                                                      ",
                "                                                                      ",
                "                                                                      ",
                "                                                                      ",
                "                                  F                                   ",
                "                                         G                            ",
                "                                                                      ",
                "                          H    o o oEo o                              ",
                "                          H################                           ",
                "             F            H###                                        ",
                "            o o o         H###                            F           ",
                "                          H###                                        ",
                "                          H###                         +              ",
                "           ==             H###                        ###             ",
                "  P                C   E  H###              ^^^ C  E        E     X   ",
                "###########^^^^^^#####################################################",
                "######################################################################",
                "######################################################################",
            },
            Background = new Color32(30, 18, 44, 255), Dirt = new Color32(96, 96, 118, 255),
            Top = new Color32(170, 170, 196, 255), Speck = new Color32(78, 78, 98, 255),
            PlatformRange = 4, MusicName = "music_tower",
            Hints = new[] {
                (6, 7, "Cuidado com os espinhos\ne com os morcegos!"),
                (22, 8, "Escale a torre"),
            }
        },
    };

    // ------------------------------------------------------------------ Assets gerados

    class Art
    {
        public Sprite[] lumiIdle, lumiWalk, lumiClimb;
        public Sprite lumiJump, lumiFall, lumiHurt;
        public Sprite[] shadowWalk; public Sprite shadowDie;
        public Sprite[] batFly;
        public Sprite ladder, spike, coin, gem, heart, flagOff, flagOn, beacon, platform, star, white, glow;
    }

    class Sfx
    {
        public AudioClip jump, coin, gem, hurt, fall, defeat, checkpoint, extraLife, levelComplete, gameOver, click, dawn;
        public Dictionary<string, AudioClip> music = new Dictionary<string, AudioClip>();
    }

    static Art art;
    static Sfx sfx;
    static PhysicsMaterial2D noFriction;
    static GameObject managersPrefab, pickupFxPrefab, defeatFxPrefab, gemFxPrefab;
    static RuntimeAnimatorController lumiController, shadowController, batController;
    static TMP_FontAsset font;

    // ================================================================== Entradas

    /// <summary>Passo 1 (só na primeira vez): importa os recursos do TextMeshPro e ajusta o projeto.</summary>
    public static void SetupProject()
    {
        string pkg = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";
        if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            AssetDatabase.ImportPackage(Path.GetFullPath(pkg), false);

        SetLayerName(GroundLayer, "Ground");

        PlayerSettings.companyName = "Lumi Team";
        PlayerSettings.productName = "Lumi";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.resizableWindow = true;
        AssetDatabase.SaveAssets();
        Debug.Log("[Lumi] Projeto configurado.");
    }

    [MenuItem("Lumi/Reconstruir tudo (apaga as cenas geradas)")]
    public static void BuildAllMenu()
    {
        if (!EditorUtility.DisplayDialog("Reconstruir Lumi",
                "Isto apaga e recria as cenas e os assets gerados (Assets/Scenes e Assets/Generated). Continuar?",
                "Reconstruir", "Cancelar"))
            return;
        BuildAll();
    }

    /// <summary>Passo 2: gera tudo e salva as cenas.</summary>
    public static void BuildAll()
    {
        font = TMP_Settings.defaultFontAsset;
        if (font == null) Debug.LogWarning("[Lumi] Fonte padrão do TMP não encontrada. Rode SetupProject antes.");

        EnsureFolder(Root); EnsureFolder(SpriteDir); EnsureFolder(AudioDir); EnsureFolder(AnimDir);
        EnsureFolder(TileDir); EnsureFolder(PrefabDir); EnsureFolder(SceneDir);
        SetLayerName(GroundLayer, "Ground");

        art = MakeArt();
        sfx = MakeAudio();
        noFriction = CreateOrReplace(new PhysicsMaterial2D("SemAtrito") { friction = 0f, bounciness = 0f }, Root + "/SemAtrito.physicsMaterial2D");
        MakeAnimators();
        MakePrefabs();

        var scenes = new List<EditorBuildSettingsScene>();
        scenes.Add(new EditorBuildSettingsScene(BuildMenuScene("MainMenu"), true));
        for (int i = 0; i < Levels.Length; i++)
            scenes.Add(new EditorBuildSettingsScene(BuildLevelScene(Levels[i], i), true));
        scenes.Add(new EditorBuildSettingsScene(BuildMenuScene("GameOver"), true));
        scenes.Add(new EditorBuildSettingsScene(BuildMenuScene("Victory"), true));
        EditorBuildSettings.scenes = scenes.ToArray();

        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(SceneDir + "/MainMenu.unity");
        Debug.Log("[Lumi] Jogo montado com sucesso.");
    }

    /// <summary>Passo 3 (opcional): gera o executável em Build/Lumi.exe.</summary>
    public static void BuildWindows()
    {
        var options = new BuildPlayerOptions
        {
            scenes = Array.ConvertAll(EditorBuildSettings.scenes, s => s.path),
            locationPathName = "Build/Lumi.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(options);
        Debug.Log("[Lumi] Build: " + report.summary.result + " (" + report.summary.totalErrors + " erros)");
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }

    /// <summary>Gera a versão para navegador (WebGL) em WebBuild/, pronta para a Vercel.</summary>
    public static void BuildWebGL()
    {
        // Sem compressão: funciona em qualquer hospedagem estática sem configurar cabeçalhos.
        // A Vercel já comprime os arquivos na transferência.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = false;
        // Nomes de arquivo únicos a cada build: o navegador nunca mistura versões antigas e novas do cache
        PlayerSettings.WebGL.nameFilesAsHashes = true;
        PlayerSettings.WebGL.template = "APPLICATION:Default";
        PlayerSettings.defaultWebScreenWidth = 1280;
        PlayerSettings.defaultWebScreenHeight = 720;
        PlayerSettings.runInBackground = false;

        var options = new BuildPlayerOptions
        {
            scenes = Array.ConvertAll(EditorBuildSettings.scenes, s => s.path),
            locationPathName = "WebBuild",
            target = BuildTarget.WebGL,
            options = BuildOptions.CleanBuildCache   // evita restos de builds anteriores
        };
        var report = BuildPipeline.BuildPlayer(options);
        Debug.Log("[Lumi] Build WebGL: " + report.summary.result + " (" + report.summary.totalErrors + " erros)");

        // A build limpa apaga a pasta: recoloca a configuração da Vercel guardada em Deploy/
        if (Directory.Exists("Deploy"))
            foreach (string file in Directory.GetFiles("Deploy", "*", SearchOption.AllDirectories))
            {
                string target = Path.Combine("WebBuild", Path.GetRelativePath("Deploy", file));
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(file, target, true);
            }
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }

    /// <summary>
    /// Teste do final: gera um executável que começa a Fase 3 com a Lumi já no farol,
    /// para ver a comemoração e o amanhecer sem jogar a fase toda. Não altera a cena salva.
    /// </summary>
    public static void BuildFinaleTest()
    {
        var last = Levels[Levels.Length - 1];
        string scenePath = $"{SceneDir}/{last.Scene}.unity";
        string testPath = $"{SceneDir}/_FinaleTest.unity";
        AssetDatabase.CopyAsset(scenePath, testPath);
        var scene = EditorSceneManager.OpenScene(testPath);
        var player = Object.FindAnyObjectByType<PlayerController>();
        var goal = Object.FindAnyObjectByType<LevelGoal>();
        player.transform.position = goal.transform.position + new Vector3(-0.3f, 0f, 0f);
        Object.FindAnyObjectByType<Camera>().transform.position = new Vector3(goal.transform.position.x, 6f, -10f);
        EditorSceneManager.SaveScene(scene);

        var options = new BuildPlayerOptions
        {
            scenes = new[] { testPath, $"{SceneDir}/Victory.unity" },
            locationPathName = "Build_FinaleTest/Lumi.exe",
            target = BuildTarget.StandaloneWindows64
        };
        var report = BuildPipeline.BuildPlayer(options);
        AssetDatabase.DeleteAsset(testPath);
        Debug.Log("[Lumi] Teste do final: " + report.summary.result);
    }

    /// <summary>Versão WebGL de diagnóstico (com nomes das funções) em WebBuild_Debug/.</summary>
    public static void BuildWebGLDebug()
    {
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Embedded;
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = Array.ConvertAll(EditorBuildSettings.scenes, s => s.path),
            locationPathName = "WebBuild_Debug",
            target = BuildTarget.WebGL,
            options = BuildOptions.Development
        });
        PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off;
        Debug.Log("[Lumi] Build WebGL debug: " + report.summary.result);
    }

    /// <summary>Tira um print de cada fase inteira em Screenshots/ (útil para o README).</summary>
    public static void CaptureLevelPreviews()
    {
        Directory.CreateDirectory("Screenshots");
        foreach (var level in Levels)
        {
            EditorSceneManager.OpenScene($"{SceneDir}/{level.Scene}.unity");
            int w = level.Map[0].Length, h = level.Map.Length;
            var camGo = new GameObject("PreviewCam");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = h / 2f + 0.5f;
            cam.aspect = (w + 1f) / (h + 1f);
            cam.transform.position = new Vector3(w / 2f, h / 2f, -10f);
            cam.backgroundColor = level.Background;
            cam.clearFlags = CameraClearFlags.SolidColor;

            int pxW = (w + 1) * 16, pxH = (h + 1) * 16;
            var rt = new RenderTexture(pxW, pxH, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(pxW, pxH, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, pxW, pxH), 0, 0);
            tex.Apply();
            File.WriteAllBytes($"Screenshots/{level.Scene}.png", tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(camGo);
        }
        Debug.Log("[Lumi] Prints salvos em Screenshots/.");
    }

    // ================================================================== Arte (pixel art provisória)

    class Px
    {
        public readonly int W, H; public readonly Color32[] C;
        public Px(int w, int h) { W = w; H = h; C = new Color32[w * h]; }

        public void Set(int x, int y, Color32 c)
        {
            if (x < 0 || y < 0 || x >= W || y >= H || c.a == 0) return;
            int i = y * W + x;
            if (c.a == 255) { C[i] = c; return; }
            Color32 d = C[i];
            float a = c.a / 255f, da = d.a / 255f, oa = a + da * (1 - a);
            if (oa <= 0f) return;
            C[i] = new Color32(
                (byte)((c.r * a + d.r * da * (1 - a)) / oa),
                (byte)((c.g * a + d.g * da * (1 - a)) / oa),
                (byte)((c.b * a + d.b * da * (1 - a)) / oa),
                (byte)(oa * 255));
        }
        public void Rect(int x, int y, int w, int h, Color32 c)
        { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) Set(i, j, c); }
        public void Circle(float cx, float cy, float r, Color32 c)
        {
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                if (dx * dx + dy * dy <= r * r) Set(x, y, c);
            }
        }
        /// <summary>Brilho suave: transparência diminui do centro para a borda.</summary>
        public void Glow(float cx, float cy, float r, Color32 c, int maxAlpha)
        {
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy)) / r;
                if (d < 1f) Set(x, y, new Color32(c.r, c.g, c.b, (byte)(maxAlpha * (1f - d) * (1f - d))));
            }
        }
        public void Ellipse(float cx, float cy, float rx, float ry, Color32 c)
        {
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                if (dx * dx + dy * dy <= 1f) Set(x, y, c);
            }
        }
    }

    static Color32 Rgb(int r, int g, int b, int a = 255) => new Color32((byte)r, (byte)g, (byte)b, (byte)a);

    static Sprite SaveSprite(string name, Px px, Vector2? pivot = null, SpriteMeshType mesh = SpriteMeshType.Tight, FilterMode filter = FilterMode.Point)
    {
        string path = $"{SpriteDir}/{name}.png";
        var tex = new Texture2D(px.W, px.H, TextureFormat.RGBA32, false);
        tex.SetPixels32(px.C);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = PPU;
        ti.filterMode = filter;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.alphaIsTransparency = true;
        ti.mipmapEnabled = false;
        var settings = new TextureImporterSettings();
        ti.ReadTextureSettings(settings);
        settings.spriteMeshType = mesh;
        settings.spriteAlignment = pivot.HasValue ? (int)SpriteAlignment.Custom : (int)SpriteAlignment.Center;
        if (pivot.HasValue) settings.spritePivot = pivot.Value;
        ti.SetTextureSettings(settings);
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Px DrawLumi(int bodyDy, int footL, int footR, int armL, int armR, bool hurt, int lookUp)
    {
        var p = new Px(32, 32);
        p.Glow(16, 15 + bodyDy, 16, Rgb(255, 226, 120), 150);     // brilho
        p.Rect(9, 1 + footL, 5, 3, Rgb(214, 140, 40));            // pés
        p.Rect(18, 1 + footR, 5, 3, Rgb(214, 140, 40));
        p.Rect(4, 12 + bodyDy + armL, 3, 4, Rgb(240, 180, 60));   // braços
        p.Rect(25, 12 + bodyDy + armR, 3, 4, Rgb(240, 180, 60));
        Color32 body = hurt ? Rgb(255, 120, 110) : Rgb(255, 208, 84);
        p.Circle(16, 15 + bodyDy, 11, body);
        p.Circle(14, 18 + bodyDy, 6, hurt ? Rgb(255, 170, 160) : Rgb(255, 238, 168));
        Color32 eye = Rgb(56, 36, 80);
        int ey = 14 + bodyDy + lookUp;
        if (hurt)
        {
            for (int i = 0; i < 3; i++) { p.Set(11 + i, ey + i, eye); p.Set(13 - i, ey + i, eye); p.Set(18 + i, ey + i, eye); p.Set(20 - i, ey + i, eye); }
        }
        else
        {
            p.Rect(11, ey, 3, 4, eye); p.Rect(18, ey, 3, 4, eye);
            p.Set(12, ey + 3, Rgb(255, 255, 255)); p.Set(19, ey + 3, Rgb(255, 255, 255));
            p.Rect(14, ey - 3, 4, 1, eye);                              // sorriso
        }
        return p;
    }

    static Px DrawShadow(int step, bool flat)
    {
        var p = new Px(32, 32);
        Color32 dark = Rgb(66, 36, 104), mid = Rgb(104, 60, 150);
        if (flat)
        {
            p.Ellipse(16, 3, 14, 3, dark);
            p.Rect(10, 3, 3, 1, Rgb(255, 80, 90)); p.Rect(19, 3, 3, 1, Rgb(255, 80, 90));
            return p;
        }
        p.Rect(6 + step, 1, 5, 3, dark); p.Rect(21 - step, 1, 5, 3, dark);
        p.Ellipse(16, 11, 12, 10, dark);
        p.Ellipse(13, 14, 6, 5, mid);
        p.Rect(9, 10, 5, 5, Rgb(255, 255, 255)); p.Rect(18, 10, 5, 5, Rgb(255, 255, 255));
        p.Rect(9, 10, 3, 3, Rgb(230, 40, 60)); p.Rect(18, 10, 3, 3, Rgb(230, 40, 60));
        for (int i = 0; i < 8; i++) p.Set(12 + i, 20 + (i % 2), dark);   // "espinhos" em cima
        return p;
    }

    static Px DrawBat(bool wingsUp)
    {
        var p = new Px(32, 32);
        Color32 wing = Rgb(80, 40, 90), body = Rgb(50, 26, 60);
        for (int i = 0; i < 11; i++)
        {
            int h = wingsUp ? 10 - i : i - 2;      // asas em diagonal
            int y0 = 16, y1 = 16 + Mathf.Clamp(h, -6, 10);
            int lo = Mathf.Min(y0, y1), hi = Mathf.Max(y0, y1);
            for (int y = lo; y <= hi; y++) { p.Set(5 + i, y, wing); p.Set(26 - i, y, wing); }
        }
        p.Ellipse(16, 15, 6, 7, body);
        p.Rect(13, 21, 2, 3, body); p.Rect(17, 21, 2, 3, body);          // orelhas
        p.Rect(13, 16, 2, 2, Rgb(255, 220, 80)); p.Rect(17, 16, 2, 2, Rgb(255, 220, 80));
        return p;
    }

    static Art MakeArt()
    {
        var a = new Art();
        a.lumiIdle = new[] { SaveSprite("lumi_idle0", DrawLumi(0, 0, 0, 0, 0, false, 0)), SaveSprite("lumi_idle1", DrawLumi(1, 0, 0, 1, 1, false, 0)) };
        a.lumiWalk = new[] {
            SaveSprite("lumi_walk0", DrawLumi(1, 2, 0, 2, -1, false, 0)), SaveSprite("lumi_walk1", DrawLumi(0, 0, 0, 0, 0, false, 0)),
            SaveSprite("lumi_walk2", DrawLumi(1, 0, 2, -1, 2, false, 0)), SaveSprite("lumi_walk3", DrawLumi(0, 0, 0, 0, 0, false, 0)) };
        a.lumiJump = SaveSprite("lumi_jump", DrawLumi(1, 2, 2, 6, 6, false, 1));
        a.lumiFall = SaveSprite("lumi_fall", DrawLumi(0, 0, 0, 8, 8, false, -1));
        a.lumiClimb = new[] { SaveSprite("lumi_climb0", DrawLumi(0, 2, 0, 8, 0, false, 1)), SaveSprite("lumi_climb1", DrawLumi(0, 0, 2, 0, 8, false, 1)) };
        a.lumiHurt = SaveSprite("lumi_hurt", DrawLumi(0, 0, 0, 6, 6, true, 0));

        a.shadowWalk = new[] { SaveSprite("shadow_walk0", DrawShadow(0, false)), SaveSprite("shadow_walk1", DrawShadow(2, false)) };
        a.shadowDie = SaveSprite("shadow_die", DrawShadow(0, true));
        a.batFly = new[] { SaveSprite("bat_fly0", DrawBat(true)), SaveSprite("bat_fly1", DrawBat(false)) };

        var p = new Px(32, 32);                                       // escada
        p.Rect(5, 0, 3, 32, Rgb(150, 100, 60)); p.Rect(24, 0, 3, 32, Rgb(150, 100, 60));
        for (int y = 3; y < 32; y += 8) p.Rect(8, y, 16, 3, Rgb(180, 126, 76));
        a.ladder = SaveSprite("ladder", p);

        p = new Px(32, 32);                                           // espinhos
        for (int k = 0; k < 4; k++)
            for (int y = 0; y < 14; y++)
            {
                int hw = (14 - y) * 4 / 14;
                for (int x = -hw; x <= hw; x++) p.Set(k * 8 + 4 + x, y, x < 0 ? Rgb(200, 205, 220) : Rgb(150, 155, 175));
            }
        a.spike = SaveSprite("spike", p);

        p = new Px(32, 32);                                           // fagulha (moeda)
        p.Glow(16, 16, 15, Rgb(255, 226, 120), 140);
        p.Circle(16, 16, 7, Rgb(255, 200, 60));
        p.Circle(15, 17, 4, Rgb(255, 240, 170));
        p.Rect(14, 19, 2, 2, Rgb(255, 255, 255));
        a.coin = SaveSprite("coin", p);

        p = new Px(32, 32);                                           // cristal
        p.Glow(16, 16, 15, Rgb(120, 240, 255), 120);
        for (int y = 5; y < 28; y++) { int hw = 9 - Mathf.Abs(y - 16) * 9 / 11; p.Rect(16 - hw, y, hw * 2 + 1, 1, y > 16 ? Rgb(150, 245, 255) : Rgb(70, 190, 230)); }
        p.Rect(13, 18, 2, 4, Rgb(255, 255, 255));
        a.gem = SaveSprite("gem", p);

        p = new Px(32, 32);                                           // coração
        Color32 red = Rgb(240, 70, 90);
        p.Circle(11, 19, 6, red); p.Circle(21, 19, 6, red);
        for (int y = 4; y <= 19; y++) { int hw = (y - 4) * 11 / 15; p.Rect(16 - hw, y, hw * 2 + 1, 1, red); }
        p.Rect(9, 20, 3, 3, Rgb(255, 170, 180));
        a.heart = SaveSprite("heart", p);

        a.flagOff = SaveSprite("flag_off", DrawFlag(Rgb(110, 110, 130)));
        a.flagOn = SaveSprite("flag_on", DrawFlag(Rgb(120, 240, 230)));

        p = new Px(32, 64);                                           // farol (objetivo)
        p.Glow(16, 44, 16, Rgb(255, 226, 120), 170);
        p.Rect(13, 0, 6, 34, Rgb(120, 110, 130));
        p.Rect(8, 32, 16, 4, Rgb(90, 80, 100));
        p.Rect(10, 36, 12, 14, Rgb(255, 214, 90));
        p.Rect(12, 38, 8, 10, Rgb(255, 245, 200));
        p.Rect(8, 50, 16, 4, Rgb(90, 80, 100));
        p.Rect(12, 54, 8, 3, Rgb(90, 80, 100));
        a.beacon = SaveSprite("beacon", p);

        p = new Px(32, 32);                                           // plataforma móvel
        p.Rect(0, 4, 32, 26, Rgb(150, 100, 62));
        p.Rect(0, 26, 32, 4, Rgb(190, 136, 86));
        p.Rect(0, 4, 32, 2, Rgb(100, 66, 40));
        for (int x = 7; x < 32; x += 8) p.Rect(x, 6, 1, 20, Rgb(110, 72, 44));
        a.platform = SaveSprite("platform", p);

        p = new Px(8, 8);                                             // estrela de fundo
        p.Circle(4, 4, 3.5f, Rgb(255, 255, 255, 60)); p.Circle(4, 4, 1.5f, Rgb(255, 255, 255, 220));
        a.star = SaveSprite("star", p);

        p = new Px(4, 4); p.Rect(0, 0, 4, 4, Rgb(255, 255, 255));
        a.white = SaveSprite("white", p);

        p = new Px(128, 128);                                         // luz do farol (fim do jogo)
        p.Glow(64, 64, 64, Rgb(255, 255, 255), 255);
        a.glow = SaveSprite("light_glow", p, null, SpriteMeshType.FullRect, FilterMode.Bilinear);
        return a;
    }

    static Px DrawFlag(Color32 flag)
    {
        var p = new Px(32, 64);
        p.Rect(8, 0, 3, 50, Rgb(160, 160, 170));
        p.Rect(6, 0, 7, 3, Rgb(110, 110, 120));
        for (int y = 0; y < 14; y++) p.Rect(11, 34 + y, 16 - Mathf.Abs(y - 7), 1, flag);
        return p;
    }

    static Tile MakeTile(string name, Px px)
    {
        var tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = SaveSprite(name, px, null, SpriteMeshType.FullRect);
        tile.colliderType = Tile.ColliderType.Grid;
        return CreateOrReplace(tile, $"{TileDir}/{name}.asset");
    }

    static Px DrawGroundTile(LevelDef l, bool top, int seed)
    {
        var p = new Px(32, 32);
        var rnd = new System.Random(seed);
        p.Rect(0, 0, 32, 32, l.Dirt);
        for (int i = 0; i < 14; i++) p.Rect(rnd.Next(0, 30), rnd.Next(0, top ? 24 : 30), 2, 2, l.Speck);
        if (top)
        {
            p.Rect(0, 25, 32, 7, l.Top);
            for (int x = 0; x < 32; x += 3) p.Rect(x, 23 + rnd.Next(0, 2), 2, 2, l.Top);
            p.Rect(0, 30, 32, 2, Color32.Lerp(l.Top, Rgb(255, 255, 255), 0.3f));
        }
        return p;
    }

    // ================================================================== Áudio (sons de 8 bits provisórios)

    const int Rate = 22050;

    static AudioClip SaveWav(string name, float[] s)
    {
        string path = $"{AudioDir}/{name}.wav";
        using (var bw = new BinaryWriter(File.Create(path)))
        {
            int bytes = s.Length * 2;
            bw.Write(new[] { 'R', 'I', 'F', 'F' }); bw.Write(36 + bytes);
            bw.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
            bw.Write(16); bw.Write((short)1); bw.Write((short)1); bw.Write(Rate); bw.Write(Rate * 2); bw.Write((short)2); bw.Write((short)16);
            bw.Write(new[] { 'd', 'a', 't', 'a' }); bw.Write(bytes);
            foreach (float v in s) bw.Write((short)(Mathf.Clamp(v, -1f, 1f) * 32000));
        }
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }

    enum Wave { Square, Triangle, Sine, Noise }

    static float Osc(Wave w, double phase, System.Random rnd)
    {
        double f = phase - Math.Floor(phase);
        switch (w)
        {
            case Wave.Square: return f < 0.5 ? 0.5f : -0.5f;
            case Wave.Triangle: return (float)(f < 0.5 ? 4 * f - 1 : 3 - 4 * f) * 0.7f;
            case Wave.Sine: return (float)Math.Sin(phase * 2 * Math.PI) * 0.7f;
            default: return (float)(rnd.NextDouble() * 2 - 1) * 0.5f;
        }
    }

    /// <summary>Tom com frequência deslizando de f0 a f1, e volume caindo.</summary>
    static float[] Tone(Wave w, float f0, float f1, float dur, float vol = 0.6f)
    {
        int n = (int)(dur * Rate); var s = new float[n]; var rnd = new System.Random(1);
        double phase = 0;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            phase += Mathf.Lerp(f0, f1, t) / Rate;
            float env = Mathf.Min(1f, i / (0.005f * Rate)) * (1f - t);
            s[i] = Osc(w, phase, rnd) * env * vol;
        }
        return s;
    }

    static float[] Notes(Wave w, float[] freqs, float each, float lastHold = 0f, float vol = 0.5f)
    {
        var all = new List<float>();
        for (int k = 0; k < freqs.Length; k++)
            all.AddRange(Tone(w, freqs[k], freqs[k], k == freqs.Length - 1 && lastHold > 0 ? lastHold : each, vol));
        return all.ToArray();
    }

    static float[] Mix(float[] a, float[] b)
    {
        var s = new float[Math.Max(a.Length, b.Length)];
        for (int i = 0; i < s.Length; i++) s[i] = (i < a.Length ? a[i] : 0) + (i < b.Length ? b[i] : 0);
        return s;
    }

    static float Midi(int n) => 440f * Mathf.Pow(2f, (n - 69) / 12f);

    /// <summary>Música em loop: baixo + arpejo + melodia simples sobre uma sequência de acordes.</summary>
    static float[] Music(int[][] chords, float bpm, Wave lead, int seed, float vol)
    {
        float beat = 60f / bpm;
        int barSamples = (int)(beat * 4 * Rate);
        var s = new float[barSamples * chords.Length * 2];
        var rnd = new System.Random(seed);
        int[] melody = new int[chords.Length * 2 * 8];
        for (int i = 0; i < melody.Length; i++) melody[i] = rnd.Next(0, 5) == 0 ? -1 : rnd.Next(0, 3);

        for (int bar = 0; bar < chords.Length * 2; bar++)
        {
            int[] chord = chords[bar % chords.Length];
            for (int i = 0; i < barSamples; i++)
            {
                int idx = bar * barSamples + i;
                float tBar = (float)i / Rate;
                float tAbs = (float)idx / Rate;   // fase contínua: sem estalos entre compassos
                // baixo: semínimas
                float tb = tBar % beat;
                float bass = Osc(Wave.Triangle, tAbs * Midi(chord[0] - 12), null) * Mathf.Exp(-tb * 3f) * 0.45f;
                // arpejo: colcheias
                int eighth = (int)(tBar / (beat / 2)) % 8;
                float te = tBar % (beat / 2);
                float arp = Osc(Wave.Square, tAbs * Midi(chord[eighth % 3] + 12), null) * Mathf.Exp(-te * 9f) * 0.12f;
                // melodia
                int m = melody[bar * 8 + eighth];
                float mel = m < 0 ? 0f : Osc(lead, tAbs * Midi(chord[m] + 24), null) * Mathf.Exp(-te * 4f) * 0.14f;
                s[idx] = (bass + arp + mel) * vol;
            }
        }
        return s;
    }

    static Sfx MakeAudio()
    {
        var a = new Sfx();
        a.jump = SaveWav("sfx_jump", Tone(Wave.Square, 300, 720, 0.16f, 0.4f));
        a.coin = SaveWav("sfx_coin", Notes(Wave.Square, new[] { 988f, 1319f }, 0.06f, 0.18f, 0.35f));
        a.gem = SaveWav("sfx_gem", Notes(Wave.Square, new[] { 1047f, 1319f, 1568f, 2093f }, 0.05f, 0.2f, 0.3f));
        a.hurt = SaveWav("sfx_hurt", Mix(Tone(Wave.Square, 420, 110, 0.3f, 0.4f), Tone(Wave.Noise, 1, 1, 0.15f, 0.3f)));
        a.fall = SaveWav("sfx_fall", Tone(Wave.Triangle, 700, 90, 0.6f, 0.6f));
        a.defeat = SaveWav("sfx_defeat", Mix(Tone(Wave.Square, 240, 60, 0.18f, 0.4f), Tone(Wave.Noise, 1, 1, 0.1f, 0.25f)));
        a.checkpoint = SaveWav("sfx_checkpoint", Notes(Wave.Triangle, new[] { 523f, 659f, 784f }, 0.08f, 0.25f));
        a.extraLife = SaveWav("sfx_extralife", Notes(Wave.Square, new[] { 523f, 659f, 784f, 1047f, 1319f }, 0.07f, 0.3f, 0.35f));
        a.levelComplete = SaveWav("sfx_levelcomplete", Notes(Wave.Square, new[] { 523f, 659f, 784f, 1047f, 784f, 1047f }, 0.11f, 0.6f, 0.35f));
        a.gameOver = SaveWav("sfx_gameover", Notes(Wave.Triangle, new[] { 392f, 330f, 262f, 196f }, 0.28f, 0.7f, 0.6f));
        a.click = SaveWav("sfx_click", Tone(Wave.Square, 1200, 900, 0.04f, 0.3f));
        a.dawn = SaveWav("sfx_dawn", Mix(Notes(Wave.Triangle, new[] { 523f, 659f, 784f, 1047f, 1319f, 1568f, 2093f }, 0.16f, 1.6f, 0.45f),
                                         Tone(Wave.Sine, 262f, 262f, 2.6f, 0.35f)));

        // Acordes em notas MIDI (60 = Dó central)
        a.music["music_menu"] = SaveWav("music_menu", Music(new[] { new[] { 60, 64, 67 }, new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 55, 59, 62 } }, 84, Wave.Sine, 3, 0.8f));
        a.music["music_forest"] = SaveWav("music_forest", Music(new[] { new[] { 60, 64, 67 }, new[] { 55, 59, 62 }, new[] { 57, 60, 64 }, new[] { 53, 57, 60 } }, 120, Wave.Triangle, 7, 0.8f));
        a.music["music_cave"] = SaveWav("music_cave", Music(new[] { new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 60, 64, 67 }, new[] { 52, 56, 59 } }, 96, Wave.Sine, 11, 0.85f));
        a.music["music_tower"] = SaveWav("music_tower", Music(new[] { new[] { 62, 65, 69 }, new[] { 58, 62, 65 }, new[] { 60, 64, 67 }, new[] { 57, 61, 64 } }, 132, Wave.Square, 5, 0.7f));
        a.music["music_end"] = a.music["music_menu"];
        return a;
    }

    // ================================================================== Animações

    static AnimationClip SpriteClip(string name, Sprite[] frames, float fps, bool loop)
    {
        var clip = new AnimationClip { frameRate = fps };
        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        var keys = new ObjectReferenceKeyframe[frames.Length + 1];
        for (int i = 0; i < frames.Length; i++) keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
        keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length / fps, value = frames[frames.Length - 1] };
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        return CreateOrReplace(clip, $"{AnimDir}/{name}.anim");
    }

    static AnimatorStateTransition Go(AnimatorState from, AnimatorState to)
    {
        var t = from.AddTransition(to);
        t.hasExitTime = false; t.duration = 0f;
        return t;
    }

    static AnimatorStateTransition FromAny(AnimatorStateMachine sm, AnimatorState to)
    {
        var t = sm.AddAnyStateTransition(to);
        t.hasExitTime = false; t.duration = 0f; t.canTransitionToSelf = false;
        return t;
    }

    static void MakeAnimators()
    {
        // ---- Lumi
        string path = $"{AnimDir}/Lumi.controller";
        AssetDatabase.DeleteAsset(path);
        var c = AnimatorController.CreateAnimatorControllerAtPath(path);
        c.AddParameter("Speed", AnimatorControllerParameterType.Float);
        c.AddParameter("VerticalSpeed", AnimatorControllerParameterType.Float);
        c.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
        c.AddParameter("IsClimbing", AnimatorControllerParameterType.Bool);
        c.AddParameter("ClimbSpeed", AnimatorControllerParameterType.Float);
        c.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
        var sm = c.layers[0].stateMachine;

        var idle = sm.AddState("Idle"); idle.motion = SpriteClip("Lumi_Idle", art.lumiIdle, 3, true);
        var walk = sm.AddState("Walk"); walk.motion = SpriteClip("Lumi_Walk", art.lumiWalk, 10, true);
        var run = sm.AddState("Run"); run.motion = SpriteClip("Lumi_Run", art.lumiWalk, 16, true);
        var jump = sm.AddState("Jump"); jump.motion = SpriteClip("Lumi_Jump", new[] { art.lumiJump }, 10, false);
        var fall = sm.AddState("Fall"); fall.motion = SpriteClip("Lumi_Fall", new[] { art.lumiFall }, 10, false);
        var climb = sm.AddState("Climb"); climb.motion = SpriteClip("Lumi_Climb", art.lumiClimb, 6, true);
        climb.speedParameterActive = true; climb.speedParameter = "ClimbSpeed";
        var hurt = sm.AddState("Hurt"); hurt.motion = SpriteClip("Lumi_Hurt", new[] { art.lumiHurt, art.lumiHurt, art.lumiHurt }, 10, false);
        sm.defaultState = idle;

        Go(idle, walk).AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        Go(walk, idle).AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
        Go(walk, run).AddCondition(AnimatorConditionMode.Greater, 6.2f, "Speed");
        Go(run, walk).AddCondition(AnimatorConditionMode.Less, 6.2f, "Speed");

        var toJump = FromAny(sm, jump);
        toJump.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrounded");
        toJump.AddCondition(AnimatorConditionMode.IfNot, 0, "IsClimbing");
        toJump.AddCondition(AnimatorConditionMode.Greater, 0.5f, "VerticalSpeed");
        var toFall = FromAny(sm, fall);
        toFall.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrounded");
        toFall.AddCondition(AnimatorConditionMode.IfNot, 0, "IsClimbing");
        toFall.AddCondition(AnimatorConditionMode.Less, -1.5f, "VerticalSpeed");
        FromAny(sm, climb).AddCondition(AnimatorConditionMode.If, 0, "IsClimbing");
        FromAny(sm, hurt).AddCondition(AnimatorConditionMode.If, 0, "Hurt");

        foreach (var s in new[] { jump, fall })
            Go(s, idle).AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");
        Go(climb, idle).AddCondition(AnimatorConditionMode.IfNot, 0, "IsClimbing");
        var hurtOut = hurt.AddTransition(idle); hurtOut.hasExitTime = true; hurtOut.exitTime = 1f; hurtOut.duration = 0f;
        lumiController = c;

        // ---- Sombra (inimigo de chão)
        path = $"{AnimDir}/Sombra.controller";
        AssetDatabase.DeleteAsset(path);
        c = AnimatorController.CreateAnimatorControllerAtPath(path);
        c.AddParameter("Die", AnimatorControllerParameterType.Trigger);
        sm = c.layers[0].stateMachine;
        var sWalk = sm.AddState("Walk"); sWalk.motion = SpriteClip("Sombra_Walk", art.shadowWalk, 6, true);
        var sDie = sm.AddState("Die"); sDie.motion = SpriteClip("Sombra_Die", new[] { art.shadowDie }, 10, false);
        sm.defaultState = sWalk;
        FromAny(sm, sDie).AddCondition(AnimatorConditionMode.If, 0, "Die");
        shadowController = c;

        // ---- Morcego
        path = $"{AnimDir}/Morcego.controller";
        AssetDatabase.DeleteAsset(path);
        c = AnimatorController.CreateAnimatorControllerAtPath(path);
        sm = c.layers[0].stateMachine;
        var fly = sm.AddState("Fly"); fly.motion = SpriteClip("Morcego_Fly", art.batFly, 8, true);
        sm.defaultState = fly;
        batController = c;
    }

    // ================================================================== Prefabs

    static GameObject MakeParticles(string name, Color color, int count, float speed, float size, bool autoDestroy, Transform parent = null)
    {
        var go = new GameObject(name);
        if (parent != null) { go.transform.SetParent(parent, false); }
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = 0.5f; main.loop = false; main.playOnAwake = autoDestroy;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
        main.startColor = color;
        main.gravityModifier = 0.6f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = autoDestroy ? ParticleSystemStopAction.Destroy : ParticleSystemStopAction.None;
        var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = 0.15f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(color, 0), new GradientColorKey(color, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
        col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        r.sortingOrder = 20;
        return go;
    }

    static GameObject SavePrefab(GameObject go, string name)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/{name}.prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    static void MakePrefabs()
    {
        pickupFxPrefab = SavePrefab(MakeParticles("FX_Fagulha", new Color(1f, 0.85f, 0.3f), 14, 3f, 0.14f, true), "FX_Fagulha");
        gemFxPrefab = SavePrefab(MakeParticles("FX_Cristal", new Color(0.5f, 0.95f, 1f), 22, 4f, 0.16f, true), "FX_Cristal");
        defeatFxPrefab = SavePrefab(MakeParticles("FX_Sombra", new Color(0.55f, 0.3f, 0.8f), 18, 3.5f, 0.18f, true), "FX_Sombra");

        var m = new GameObject("_Managers");
        var gm = m.AddComponent<GameManager>();
        m.AddComponent<AudioManager>();
        var so = new SerializedObject(gm);
        so.FindProperty("extraLifeSound").objectReferenceValue = sfx.extraLife;
        so.FindProperty("gameOverSound").objectReferenceValue = sfx.gameOver;
        so.FindProperty("levelCompleteSound").objectReferenceValue = sfx.levelComplete;
        var levels = so.FindProperty("levelScenes");
        levels.arraySize = Levels.Length;
        for (int i = 0; i < Levels.Length; i++) levels.GetArrayElementAtIndex(i).stringValue = Levels[i].Scene;
        so.ApplyModifiedPropertiesWithoutUndo();
        managersPrefab = SavePrefab(m, "_Managers");
    }

    static void SetField(Object target, string field, object value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        if (p == null) { Debug.LogError($"[Lumi] Campo '{field}' não existe em {target.GetType().Name}"); return; }
        switch (value)
        {
            case Object o: p.objectReferenceValue = o; break;
            case int i when p.propertyType == SerializedPropertyType.LayerMask: p.intValue = i; break;
            case int i: p.intValue = i; break;
            case float f: p.floatValue = f; break;
            case bool b: p.boolValue = b; break;
            case string s: p.stringValue = s; break;
            case Vector2 v: p.vector2Value = v; break;
            case Color c: p.colorValue = c; break;
            default: Debug.LogError($"[Lumi] Tipo não suportado para {field}"); break;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ================================================================== Cena de fase

    static GameObject Spr(string name, Sprite sprite, Vector3 pos, int order, Transform parent = null)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent);
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite; sr.sortingOrder = order;
        return go;
    }

    static string BuildLevelScene(LevelDef level, int index)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        string[] map = level.Map;
        int h = map.Length, w = 0;
        foreach (var row in map) w = Mathf.Max(w, row.Length);
        char At(int x, int y) { if (y < 0 || y >= h) return ' '; string row = map[h - 1 - y]; return x >= 0 && x < row.Length ? row[x] : ' '; }
        Vector3 Cell(int x, int y) => new Vector3(x + 0.5f, y + 0.5f, 0f);

        PrefabUtility.InstantiatePrefab(managersPrefab);
        var levelMusic = new GameObject("Musica").AddComponent<LevelMusic>();
        SetField(levelMusic, "music", sfx.music[level.MusicName]);

        // Tiles
        var topTile = MakeTile($"{level.Scene}_chao_topo", DrawGroundTile(level, true, index * 10 + 1));
        var fillTile = MakeTile($"{level.Scene}_chao", DrawGroundTile(level, false, index * 10 + 2));
        var grid = new GameObject("Grid", typeof(Grid));
        var tmGo = new GameObject("Chao", typeof(Tilemap), typeof(TilemapRenderer));
        tmGo.transform.SetParent(grid.transform);
        tmGo.layer = GroundLayer;
        var tm = tmGo.GetComponent<Tilemap>();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (At(x, y) == '#')
                    tm.SetTile(new Vector3Int(x, y, 0), At(x, y + 1) == '#' ? fillTile : topTile);
        var tc = tmGo.AddComponent<TilemapCollider2D>();
        var composite = tmGo.AddComponent<CompositeCollider2D>();
        tmGo.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
        tc.compositeOperation = Collider2D.CompositeOperation.Merge;
        composite.geometryType = CompositeCollider2D.GeometryType.Polygons;

        var objects = new GameObject("Objetos").transform;
        var stars = new GameObject("Fundo").transform;
        var rnd = new System.Random(index + 42);
        for (int i = 0; i < w * h / 12; i++)
        {
            var s = Spr("estrela", art.star, new Vector3((float)rnd.NextDouble() * w, (float)rnd.NextDouble() * (h + 4), 5f), -20, stars);
            s.transform.localScale = Vector3.one * (0.5f + (float)rnd.NextDouble());
        }

        GameObject player = null;
        Vector3 spawn = Cell(2, 3);
        var platformsDone = new HashSet<Vector2Int>();

        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                char c = At(x, y);
                Vector3 p = Cell(x, y);
                switch (c)
                {
                    case 'P': spawn = p; break;
                    case 'o': MakeCollectible("Fagulha", art.coin, p, Collectible.CollectibleType.Coin, 1, sfx.coin, pickupFxPrefab, objects); break;
                    case 'G': MakeCollectible("Cristal", art.gem, p, Collectible.CollectibleType.Gem, 500, sfx.gem, gemFxPrefab, objects); break;
                    case '+': MakeCollectible("Coracao", art.heart, p, Collectible.CollectibleType.Heart, 1, sfx.extraLife, pickupFxPrefab, objects); break;
                    case '^': MakeSpike(p, objects); break;
                    case 'H': MakeLadder(p, objects); break;
                    case 'E': MakeShadow(p, objects); break;
                    case 'F': MakeBat(p, objects); break;
                    case 'C': MakeCheckpoint(p, objects); break;
                    case 'X': MakeGoal(p, objects, index == Levels.Length - 1 ? stars : null); break;
                    case '=':
                        if (platformsDone.Contains(new Vector2Int(x, y))) break;
                        int len = 0;
                        while (At(x + len, y) == '=') { platformsDone.Add(new Vector2Int(x + len, y)); len++; }
                        MakeMovingPlatform(x, y, len, level.PlatformRange, objects);
                        break;
                }
            }

        player = MakePlayer(spawn);

        // Dicas de tutorial no cenário
        foreach (var hint in level.Hints)
        {
            var t = new GameObject("Dica").AddComponent<TextMeshPro>();
            t.transform.SetParent(objects);
            t.transform.position = new Vector3(hint.x + 0.5f, hint.y + 0.5f, 0f);
            if (font != null) t.font = font;
            t.text = hint.text; t.fontSize = 3.2f; t.alignment = TextAlignmentOptions.Center;
            t.color = new Color(1f, 1f, 1f, 0.75f);
            t.rectTransform.sizeDelta = new Vector2(8f, 2f);
            t.sortingOrder = -5;
        }

        // Paredes invisíveis nas laterais e zona de queda
        var bounds = new GameObject("Limites").transform;
        foreach (float wx in new[] { -0.5f, w + 0.5f })
        {
            var wall = new GameObject("Parede", typeof(BoxCollider2D));
            wall.transform.SetParent(bounds);
            wall.transform.position = new Vector3(wx, h / 2f, 0f);
            wall.GetComponent<BoxCollider2D>().size = new Vector2(1f, h + 20f);
        }
        var kill = new GameObject("ZonaDeQueda", typeof(BoxCollider2D));
        kill.transform.SetParent(bounds);
        kill.transform.position = new Vector3(w / 2f, -3f, 0f);
        var kc = kill.GetComponent<BoxCollider2D>(); kc.isTrigger = true; kc.size = new Vector2(w + 40f, 2f);
        kill.AddComponent<KillZone>();

        MakeCamera(level, w, h, player.transform);
        MakeHud(level);

        string path = $"{SceneDir}/{level.Scene}.unity";
        EditorSceneManager.SaveScene(scene, path);
        return path;
    }

    static GameObject MakePlayer(Vector3 spawn)
    {
        var go = Spr("Lumi", art.lumiIdle[0], spawn, 10);
        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 3f; rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        var col = go.AddComponent<CapsuleCollider2D>();
        col.size = new Vector2(0.62f, 0.84f); col.offset = new Vector2(0f, -0.05f);
        col.sharedMaterial = noFriction;
        var anim = go.AddComponent<Animator>(); anim.runtimeAnimatorController = lumiController;

        var gc = new GameObject("GroundCheck").transform;
        gc.SetParent(go.transform, false); gc.localPosition = new Vector3(0f, -0.47f, 0f);

        var jumpDust = MakeParticles("PoeiraPulo", new Color(1f, 0.95f, 0.75f), 8, 1.5f, 0.1f, false, go.transform);
        jumpDust.transform.localPosition = new Vector3(0f, -0.45f, 0f);
        var landDust = MakeParticles("PoeiraPouso", new Color(1f, 0.95f, 0.75f), 6, 1.2f, 0.08f, false, go.transform);
        landDust.transform.localPosition = new Vector3(0f, -0.45f, 0f);

        var pc = go.AddComponent<PlayerController>();
        SetField(pc, "groundCheck", gc);
        SetField(pc, "groundCheckRadius", 0.14f);
        SetField(pc, "groundLayer", 1 << GroundLayer);
        SetField(pc, "jumpSound", sfx.jump);
        SetField(pc, "hurtSound", sfx.hurt);
        SetField(pc, "fallSound", sfx.fall);
        SetField(pc, "jumpDust", jumpDust.GetComponent<ParticleSystem>());
        SetField(pc, "landDust", landDust.GetComponent<ParticleSystem>());
        return go;
    }

    static void MakeCollectible(string name, Sprite sprite, Vector3 p, Collectible.CollectibleType type, int value, AudioClip clip, GameObject fx, Transform parent)
    {
        var go = Spr(name, sprite, p, 6, parent);
        var cc = go.AddComponent<CircleCollider2D>(); cc.isTrigger = true; cc.radius = 0.3f;
        var c = go.AddComponent<Collectible>();
        SetField(c, "type", (int)type);
        SetField(c, "value", value);
        SetField(c, "pickupSound", clip);
        SetField(c, "pickupEffect", fx);
    }

    static void MakeSpike(Vector3 p, Transform parent)
    {
        var go = Spr("Espinhos", art.spike, p, 4, parent);
        var bc = go.AddComponent<BoxCollider2D>(); bc.isTrigger = true;
        bc.size = new Vector2(0.85f, 0.32f); bc.offset = new Vector2(0f, -0.3f);
        go.AddComponent<Hazard>();
    }

    static void MakeLadder(Vector3 p, Transform parent)
    {
        var go = Spr("Escada", art.ladder, p, -2, parent);
        var bc = go.AddComponent<BoxCollider2D>(); bc.isTrigger = true; bc.size = new Vector2(0.6f, 1f);
        go.AddComponent<Ladder>();
    }

    static void MakeShadow(Vector3 p, Transform parent)
    {
        var go = Spr("Sombra", art.shadowWalk[0], p, 8, parent);
        var rb = go.AddComponent<Rigidbody2D>(); rb.gravityScale = 3f; rb.freezeRotation = true;
        var col = go.AddComponent<CapsuleCollider2D>();
        col.direction = CapsuleDirection2D.Horizontal;
        col.size = new Vector2(0.78f, 0.62f); col.offset = new Vector2(0f, -0.17f);
        col.sharedMaterial = noFriction;
        go.AddComponent<Animator>().runtimeAnimatorController = shadowController;
        var e = go.AddComponent<EnemyPatrol>();
        SetField(e, "groundLayer", 1 << GroundLayer);
        SetField(e, "defeatSound", sfx.defeat);
        SetField(e, "defeatEffect", defeatFxPrefab);
    }

    static void MakeBat(Vector3 p, Transform parent)
    {
        var go = Spr("Morcego", art.batFly[0], p, 8, parent);
        go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        var col = go.AddComponent<CircleCollider2D>(); col.radius = 0.3f;
        go.AddComponent<Animator>().runtimeAnimatorController = batController;
        var a = new GameObject("PontoA").transform; a.SetParent(go.transform, false);
        var b = new GameObject("PontoB").transform; b.SetParent(go.transform, false); b.localPosition = new Vector3(4f, 0f, 0f);
        var f = go.AddComponent<EnemyFlyer>();
        SetField(f, "pointA", a);
        SetField(f, "pointB", b);
        SetField(f, "defeatSound", sfx.defeat);
        SetField(f, "defeatEffect", defeatFxPrefab);
    }

    static void MakeCheckpoint(Vector3 p, Transform parent)
    {
        var go = Spr("Checkpoint", art.flagOff, p + new Vector3(0f, 0.5f, 0f), 3, parent);
        var bc = go.AddComponent<BoxCollider2D>(); bc.isTrigger = true; bc.size = new Vector2(0.8f, 2f);
        var cp = go.AddComponent<Checkpoint>();
        SetField(cp, "activateSound", sfx.checkpoint);
        SetField(cp, "activeSprite", art.flagOn);
        var spawn = new GameObject("PontoDeRenascer").transform;
        spawn.SetParent(go.transform, false); spawn.localPosition = new Vector3(0f, -0.4f, 0f);
        SetField(cp, "spawnPoint", spawn);
    }

    static void MakeGoal(Vector3 p, Transform parent, Transform finaleStars)
    {
        var go = Spr("Farol", art.beacon, p + new Vector3(0f, 0.5f, 0f), 3, parent);
        var bc = go.AddComponent<BoxCollider2D>(); bc.isTrigger = true; bc.size = new Vector2(1f, 2f);
        var fx = MakeParticles("Comemoracao", new Color(1f, 0.9f, 0.4f), 40, 6f, 0.2f, false, go.transform);
        fx.transform.localPosition = new Vector3(0f, 0.4f, 0f);
        var goal = go.AddComponent<LevelGoal>();
        SetField(goal, "celebrationEffect", fx.GetComponent<ParticleSystem>());

        // Último farol: luz que se espalha e céu que amanhece
        if (finaleStars != null)
        {
            var glow = Spr("LuzDoFarol", art.glow, go.transform.position + new Vector3(0f, 0.6f, 0f), -15, parent);
            glow.transform.localScale = Vector3.one * 0.5f;
            glow.SetActive(false);
            var finale = go.AddComponent<BeaconFinale>();
            SetField(finale, "lightGlow", glow.GetComponent<SpriteRenderer>());
            SetField(finale, "starsRoot", finaleStars);
            SetField(finale, "finaleSound", sfx.dawn);
            SetField(goal, "finale", finale);
        }
    }

    static void MakeMovingPlatform(int x, int y, int len, int range, Transform parent)
    {
        var go = new GameObject("PlataformaMovel");
        go.transform.SetParent(parent);
        go.transform.position = new Vector3(x + len / 2f, y + 0.5f, 0f);
        go.layer = GroundLayer;
        for (int i = 0; i < len; i++)
            Spr("tabua", art.platform, go.transform.position + new Vector3(i - (len - 1) / 2f, 0f, 0f), 2, go.transform);
        var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic;
        var bc = go.AddComponent<BoxCollider2D>(); bc.size = new Vector2(len, 0.85f); bc.offset = new Vector2(0f, -0.06f);
        var a = new GameObject("PlataformaPontoA").transform; a.SetParent(parent); a.position = go.transform.position;
        var b = new GameObject("PlataformaPontoB").transform; b.SetParent(parent); b.position = go.transform.position + new Vector3(range, 0f, 0f);
        var mp = go.AddComponent<MovingPlatform>();
        SetField(mp, "pointA", a);
        SetField(mp, "pointB", b);
    }

    static void MakeCamera(LevelDef level, int w, int h, Transform target)
    {
        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = 5.5f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = level.Background;
        go.transform.position = new Vector3(target.position.x, target.position.y, -10f);
        go.AddComponent<AudioListener>();
        go.AddComponent<CameraShake>();
        var follow = go.AddComponent<CameraFollow>();
        SetField(follow, "target", target);
        SetField(follow, "useBounds", true);
        SetField(follow, "minBounds", new Vector2(0f, -1f));
        SetField(follow, "maxBounds", new Vector2(w, Mathf.Max(h, 12f)));
    }

    // ================================================================== Interface

    static Canvas MakeCanvas(string name)
    {
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
        if (Object.FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        return canvas;
    }

    static RectTransform Place(GameObject go, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var rt = go.GetComponent<RectTransform>();
        if (rt == null) rt = go.AddComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = anchor;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        return rt;
    }

    static TextMeshProUGUI Label(Transform parent, string text, float size, Vector2 anchor, Vector2 pos, Vector2 box, TextAlignmentOptions align, Color? color = null)
    {
        var go = new GameObject("Texto", typeof(RectTransform));
        Place(go, parent, anchor, pos, box);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text; t.fontSize = size; t.alignment = align; t.color = color ?? Color.white;
        t.outlineWidth = 0.15f; t.outlineColor = new Color32(0, 0, 0, 160);
        return t;
    }

    static Image Icon(Transform parent, Sprite sprite, Vector2 anchor, Vector2 pos, float size)
    {
        var go = new GameObject("Icone", typeof(RectTransform));
        Place(go, parent, anchor, pos, new Vector2(size, size));
        var img = go.AddComponent<Image>(); img.sprite = sprite; img.preserveAspect = true;
        return img;
    }

    static Button MakeButton(Transform parent, string label, Vector2 pos, UnityAction action)
    {
        var go = new GameObject("Botao_" + label, typeof(RectTransform));
        Place(go, parent, new Vector2(0.5f, 0.5f), pos, new Vector2(420, 90));
        var img = go.AddComponent<Image>(); img.color = new Color32(255, 208, 84, 255);
        var btn = go.AddComponent<Button>();
        var colors = btn.colors; colors.highlightedColor = new Color32(255, 240, 170, 255); colors.pressedColor = new Color32(220, 160, 50, 255); btn.colors = colors;
        UnityEventTools.AddPersistentListener(btn.onClick, action);
        var t = Label(go.transform, label, 42, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420, 90), TextAlignmentOptions.Center, new Color32(56, 36, 80, 255));
        t.outlineWidth = 0f;
        return btn;
    }

    static void MakeHud(LevelDef level)
    {
        var canvas = MakeCanvas("HUD");
        var root = canvas.transform;
        var hud = canvas.gameObject.AddComponent<HUDController>();

        var hearts = new Image[5];
        for (int i = 0; i < hearts.Length; i++) hearts[i] = Icon(root, art.heart, new Vector2(0, 1), new Vector2(30 + i * 62, -24), 64);
        var lives = Label(root, "x 3", 40, new Vector2(0, 1), new Vector2(30, -92), new Vector2(200, 50), TextAlignmentOptions.Left);
        var levelText = Label(root, "Fase 1/3", 40, new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(600, 50), TextAlignmentOptions.Center);
        Label(root, level.Title.Substring(level.Title.IndexOf('-') + 2), 28, new Vector2(0.5f, 1), new Vector2(0, -66), new Vector2(700, 40), TextAlignmentOptions.Center, new Color(1, 1, 1, 0.7f));
        var score = Label(root, "000000", 44, new Vector2(1, 1), new Vector2(-30, -20), new Vector2(320, 54), TextAlignmentOptions.Right);
        Icon(root, art.coin, new Vector2(1, 1), new Vector2(-180, -80), 56);
        var coins = Label(root, "x 0", 40, new Vector2(1, 1), new Vector2(-30, -84), new Vector2(150, 50), TextAlignmentOptions.Right);

        SetField(hud, "livesText", lives);
        SetField(hud, "scoreText", score);
        SetField(hud, "coinsText", coins);
        SetField(hud, "levelText", levelText);
        var so = new SerializedObject(hud);
        var arr = so.FindProperty("heartIcons"); arr.arraySize = hearts.Length;
        for (int i = 0; i < hearts.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = hearts[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        // Painel de pausa
        var pause = canvas.gameObject.AddComponent<PauseMenu>();
        var panel = new GameObject("PainelPausa", typeof(RectTransform));
        var prt = Place(panel, root, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one; prt.sizeDelta = Vector2.zero;
        panel.AddComponent<Image>().color = new Color(0.05f, 0.03f, 0.1f, 0.8f);
        Label(panel.transform, "PAUSADO", 96, new Vector2(0.5f, 0.5f), new Vector2(0, 220), new Vector2(900, 140), TextAlignmentOptions.Center, new Color32(255, 208, 84, 255));
        MakeButton(panel.transform, "Continuar", new Vector2(0, 40), pause.Resume);
        MakeButton(panel.transform, "Menu", new Vector2(0, -80), pause.QuitToMenu);
        Label(panel.transform, "Esc ou P: pausar", 30, new Vector2(0.5f, 0.5f), new Vector2(0, -200), new Vector2(600, 50), TextAlignmentOptions.Center, new Color(1, 1, 1, 0.6f));
        SetField(pause, "pausePanel", panel);
        panel.SetActive(false);
    }

    static string BuildMenuScene(string name)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        PrefabUtility.InstantiatePrefab(managersPrefab);

        var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>(); cam.orthographic = true; cam.orthographicSize = 5.5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = name == "GameOver" ? new Color32(30, 10, 24, 255)
                          : name == "Victory" ? new Color32(140, 191, 242, 255)   // céu de amanhecer, igual ao fim da Fase 3
                          : new Color32(18, 24, 48, 255);
        camGo.transform.position = new Vector3(0, 0, -10);
        camGo.AddComponent<AudioListener>();

        var rnd = new System.Random(name.Length);
        int starCount = name == "Victory" ? 0 : 60;   // na vitória já é dia
        for (int i = 0; i < starCount; i++)
        {
            var s = Spr("estrela", art.star, new Vector3((float)rnd.NextDouble() * 22 - 11, (float)rnd.NextDouble() * 12 - 6, 5), -20);
            s.transform.localScale = Vector3.one * (0.5f + (float)rnd.NextDouble());
        }
        var lumi = Spr("Lumi", name == "GameOver" ? art.lumiHurt : art.lumiIdle[0], new Vector3(0f, 1.1f, 0f), 5);
        lumi.transform.localScale = Vector3.one * 3f;
        if (name != "GameOver") lumi.AddComponent<Animator>().runtimeAnimatorController = lumiController;

        var music = new GameObject("Musica").AddComponent<LevelMusic>();
        SetField(music, "music", sfx.music[name == "MainMenu" ? "music_menu" : "music_end"]);

        var canvas = MakeCanvas("Menu");
        var root = canvas.transform;
        var actions = canvas.gameObject.AddComponent<MenuActions>();
        SetField(actions, "firstLevelScene", Levels[0].Scene);
        SetField(actions, "clickSound", sfx.click);
        Color32 gold = new Color32(255, 208, 84, 255);

        if (name == "MainMenu")
        {
            Label(root, "LUMI", 180, new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(1200, 200), TextAlignmentOptions.Center, gold);
            Label(root, "O farol da floresta se apagou e as sombras tomaram conta.\nGuie Lumi, a última centelha de luz, até o topo da torre!", 32,
                new Vector2(0.5f, 1), new Vector2(0, -230), new Vector2(1400, 110), TextAlignmentOptions.Center, new Color(1, 1, 1, 0.85f));
            MakeButton(root, "Jogar", new Vector2(0, -180), actions.StartGame);
            var quit = MakeButton(root, "Sair", new Vector2(0, -300), actions.QuitGame);
            SetField(actions, "quitButton", quit.gameObject);
            Label(root, "← →  andar     Shift  correr     Espaço  pular     ↑ ↓  escalar     Esc  pausar", 28,
                new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(1600, 50), TextAlignmentOptions.Center, new Color(1, 1, 1, 0.6f));
        }
        else
        {
            bool win = name == "Victory";
            // Na vitória o céu é claro: textos escuros para dar contraste
            Color32 navy = new Color32(32, 40, 92, 255);
            var title = Label(root, win ? "O FAROL ACENDEU!" : "FIM DE JOGO", 120, new Vector2(0.5f, 1), new Vector2(0, -60), new Vector2(1600, 160), TextAlignmentOptions.Center,
                win ? (Color)Color.white : new Color32(240, 90, 110, 255));
            if (win) { title.outlineWidth = 0.25f; title.outlineColor = new Color32(214, 140, 40, 255); }
            var sub = Label(root, win ? "Lumi trouxe a luz de volta à floresta." : "As sombras venceram desta vez...", 36,
                new Vector2(0.5f, 1), new Vector2(0, -230), new Vector2(1400, 60), TextAlignmentOptions.Center, win ? (Color)navy : new Color(1, 1, 1, 0.85f));
            var final = Label(root, "Pontuação: 0", 44, new Vector2(0.5f, 0.5f), new Vector2(0, -110), new Vector2(900, 120), TextAlignmentOptions.Center,
                win ? (Color)navy : Color.white);
            if (win) { sub.outlineWidth = 0f; final.outlineWidth = 0f; }
            SetField(actions, "finalScoreText", final);
            MakeButton(root, win ? "Jogar de novo" : "Tentar de novo", new Vector2(0, -250), actions.StartGame);
            MakeButton(root, "Menu", new Vector2(0, -370), actions.BackToMenu);
        }

        string path = $"{SceneDir}/{name}.unity";
        EditorSceneManager.SaveScene(scene, path);
        return path;
    }

    // ================================================================== Utilidades

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static T CreateOrReplace<T>(T asset, string path) where T : Object
    {
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    static void SetLayerName(int index, string name)
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tagManager.FindProperty("layers");
        layers.GetArrayElementAtIndex(index).stringValue = name;
        tagManager.ApplyModifiedPropertiesWithoutUndo();
    }
}
