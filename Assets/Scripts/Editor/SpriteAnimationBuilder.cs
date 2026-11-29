#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Outil : Tools > Animations > Créer Idle / Move / Sprint
/// Découpe 3 spritesheets en bande horizontale (1 rangée, N frames de même largeur),
/// crée les 3 clips en boucle et un Animator Controller avec les transitions
/// pilotées par "Speed" (float) et "IsSprinting" (bool).
/// </summary>
public class SpriteAnimationBuilder : EditorWindow
{
    [System.Serializable]
    private class Anim
    {
        public string name;
        public Texture2D sheet;
        public int frames;
        public float fps;
        public Anim(string n, int f, float s) { name = n; frames = f; fps = s; }
    }

    private string characterName = "Ghost";
    private readonly Anim idle = new Anim("Idle", 4, 6f);
    private readonly Anim move = new Anim("Move", 4, 10f);
    private readonly Anim sprint = new Anim("Sprint", 6, 14f);
    private float pixelsPerUnit = 300f;
    private DefaultAsset outputFolder;

    [MenuItem("Tools/Animations/Créer Idle - Move - Sprint")]
    private static void Open() => GetWindow<SpriteAnimationBuilder>("Animations perso");

    private void OnGUI()
    {
        characterName = EditorGUILayout.TextField("Nom du perso", characterName);
        pixelsPerUnit = EditorGUILayout.FloatField(new GUIContent("Pixels Per Unit", "300 px = 1 unité ≈ hauteur de la capsule"), pixelsPerUnit);
        outputFolder = (DefaultAsset)EditorGUILayout.ObjectField("Dossier de sortie", outputFolder, typeof(DefaultAsset), false);
        EditorGUILayout.Space();
        DrawAnim(idle); DrawAnim(move); DrawAnim(sprint);
        EditorGUILayout.Space();

        bool ready = idle.sheet && move.sheet && sprint.sheet;
        using (new EditorGUI.DisabledScope(!ready))
            if (GUILayout.Button("Créer", GUILayout.Height(30))) Build();
        if (!ready) EditorGUILayout.HelpBox("Glisse les 3 spritesheets (ghost_idle, ghost_move, ghost_sprint).", MessageType.Info);
    }

    private static void DrawAnim(Anim a)
    {
        EditorGUILayout.LabelField(a.name, EditorStyles.boldLabel);
        a.sheet = (Texture2D)EditorGUILayout.ObjectField("Spritesheet", a.sheet, typeof(Texture2D), false);
        a.frames = Mathf.Max(1, EditorGUILayout.IntField("Frames", a.frames));
        a.fps = Mathf.Max(1f, EditorGUILayout.FloatField("Images / seconde", a.fps));
    }

    private void Build()
    {
        string folder = outputFolder ? AssetDatabase.GetAssetPath(outputFolder)
                                     : Path.GetDirectoryName(AssetDatabase.GetAssetPath(idle.sheet)).Replace('\\', '/');

        var clips = new Dictionary<string, AnimationClip>();
        foreach (var a in new[] { idle, move, sprint })
        {
            Sprite[] sprites = Slice(a);
            clips[a.name] = CreateClip(a, sprites, $"{folder}/{characterName}_{a.name}.anim");
        }
        var controller = CreateController(clips, $"{folder}/{characterName}.controller");

        AssetDatabase.SaveAssets();
        Selection.activeObject = controller;
        EditorGUIUtility.PingObject(controller);
        Debug.Log($"[Animations] {characterName} : 3 clips + Animator Controller créés dans {folder}");
    }

    private Sprite[] Slice(Anim a)
    {
        string path = AssetDatabase.GetAssetPath(a.sheet);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Multiple;
        imp.spritePixelsPerUnit = pixelsPerUnit;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.filterMode = FilterMode.Bilinear;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.maxTextureSize = 4096;

        // Taille réelle du PNG (a.sheet.width peut être une version redimensionnée à l'import,
        // ex. 1437 px ramené à 1024 en mode Default -> découpe fausse et aucun sprite).
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.GetSourceTextureWidthAndHeight(out int srcW, out int srcH);
        int w = srcW / a.frames, h = srcH;
        var metas = new SpriteMetaData[a.frames];
        for (int i = 0; i < a.frames; i++)
            metas[i] = new SpriteMetaData
            {
                name = $"{characterName}_{a.name}_{i}",
                rect = new Rect(i * w, 0, w, h),
                alignment = (int)SpriteAlignment.BottomCenter,
                pivot = new Vector2(0.5f, 0f)
            };
#pragma warning disable 618
        imp.spritesheet = metas;
#pragma warning restore 618
        imp.SaveAndReimport();

        var prefix = $"{characterName}_{a.name}_";
        var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
            .Where(s => s.name.StartsWith(prefix))
            .OrderBy(s => int.Parse(s.name.Substring(prefix.Length))).ToArray();
        if (sprites.Length != a.frames)
            throw new System.Exception($"[Animations] {a.name} : {sprites.Length} sprites trouvés au lieu de {a.frames} dans {path} ({srcW}x{srcH}).");
        return sprites;
    }

    private static AnimationClip CreateClip(Anim a, Sprite[] sprites, string path)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, path); }
        clip.frameRate = a.fps;

        float step = 1f / a.fps;
        var keys = new ObjectReferenceKeyframe[sprites.Length + 1];
        for (int i = 0; i < sprites.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i * step, value = sprites[i] };
        // clé finale = dernière image, pour qu'elle dure autant que les autres avant la boucle
        keys[sprites.Length] = new ObjectReferenceKeyframe { time = sprites.Length * step, value = sprites[sprites.Length - 1] };

        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static AnimatorController CreateController(Dictionary<string, AnimationClip> clips, string path)
    {
        AssetDatabase.DeleteAsset(path);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("IsSprinting", AnimatorControllerParameterType.Bool);

        var sm = ctrl.layers[0].stateMachine;
        var sIdle = sm.AddState("Idle", new Vector3(300, 0));
        var sMove = sm.AddState("Move", new Vector3(300, 120));
        var sSprint = sm.AddState("Sprint", new Vector3(300, 240));
        sIdle.motion = clips["Idle"]; sMove.motion = clips["Move"]; sSprint.motion = clips["Sprint"];
        sm.defaultState = sIdle;

        const float t = 0.1f;
        Link(sIdle, sMove).AddCondition(AnimatorConditionMode.Greater, t, "Speed");
        Link(sMove, sIdle).AddCondition(AnimatorConditionMode.Less, t, "Speed");
        Link(sMove, sSprint).AddCondition(AnimatorConditionMode.If, 0, "IsSprinting");
        Link(sSprint, sMove).AddCondition(AnimatorConditionMode.IfNot, 0, "IsSprinting");
        var idleToSprint = Link(sIdle, sSprint);
        idleToSprint.AddCondition(AnimatorConditionMode.If, 0, "IsSprinting");
        idleToSprint.AddCondition(AnimatorConditionMode.Greater, t, "Speed");
        Link(sSprint, sIdle).AddCondition(AnimatorConditionMode.Less, t, "Speed");
        return ctrl;
    }

    // Animation image par image : pas de fondu, pas d'attente de fin de clip.
    private static AnimatorStateTransition Link(AnimatorState from, AnimatorState to)
    {
        var tr = from.AddTransition(to);
        tr.hasExitTime = false;
        tr.duration = 0f;
        tr.canTransitionToSelf = false;
        return tr;
    }
}
#endif
