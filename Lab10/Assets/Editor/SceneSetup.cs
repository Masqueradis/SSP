using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SceneSetup
{
    public static void Setup()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Camera camera = new GameObject("Main Camera").AddComponent<Camera>();
        camera.transform.position = new Vector3(0f, 0f, -10f);
        camera.orthographic = true;
        camera.orthographicSize = 5f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.16f, 0.18f, 0.22f, 1f);
        camera.tag = "MainCamera";
        camera.gameObject.AddComponent<AudioListener>();

        Sprite squareSprite = CreateSolidSprite("SquareSprite", 64, 64, Color.white);
        Sprite circleSprite = CreateCircleSprite("CircleSprite", 64, new Color(1f, 0.45f, 0.35f, 1f));

        GameObject player = new GameObject("Player");
        SpriteRenderer playerRenderer = player.AddComponent<SpriteRenderer>();
        playerRenderer.sprite = squareSprite;
        playerRenderer.color = new Color(0.35f, 0.8f, 1f, 1f);
        player.transform.position = new Vector3(0f, 0f, 0f);

        Rigidbody2D playerRb = player.AddComponent<Rigidbody2D>();
        playerRb.gravityScale = 0f;
        playerRb.freezeRotation = true;
        playerRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        BoxCollider2D playerCollider = player.AddComponent<BoxCollider2D>();
        playerCollider.size = new Vector2(1f, 1f);

        PlayerController controller = player.AddComponent<PlayerController>();
        controller.moveSpeed = 5f;
        controller.rotateSpeed = 180f;

        CreatePulseAnimation(player);

        GameObject enemy = new GameObject("Enemy");
        SpriteRenderer enemyRenderer = enemy.AddComponent<SpriteRenderer>();
        enemyRenderer.sprite = circleSprite;
        enemyRenderer.color = new Color(1f, 0.45f, 0.35f, 1f);
        enemy.transform.position = new Vector3(4f, 2f, 0f);
        enemy.transform.localScale = new Vector3(1f, 1f, 1f);

        Rigidbody2D enemyRb = enemy.AddComponent<Rigidbody2D>();
        enemyRb.gravityScale = 0f;
        enemyRb.bodyType = RigidbodyType2D.Kinematic;

        CircleCollider2D enemyCollider = enemy.AddComponent<CircleCollider2D>();
        enemyCollider.radius = 0.5f;

        Follower follower = enemy.AddComponent<Follower>();
        follower.target = player.transform;
        follower.speed = 2.5f;

        CreateWall("WallTop", new Vector3(0f, 4.5f, 0f), new Vector3(12f, 0.5f, 1f));
        CreateWall("WallBottom", new Vector3(0f, -4.5f, 0f), new Vector3(12f, 0.5f, 1f));
        CreateWall("WallLeft", new Vector3(-6f, 0f, 0f), new Vector3(0.5f, 9f, 1f));
        CreateWall("WallRight", new Vector3(6f, 0f, 0f), new Vector3(0.5f, 9f, 1f));
        CreateWall("Obstacle", new Vector3(2f, -1.5f, 0f), new Vector3(1.5f, 0.6f, 1f));

        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
        {
            AssetDatabase.CreateFolder("Assets", "Scenes");
        }
        if (!AssetDatabase.IsValidFolder("Assets/Animations"))
        {
            AssetDatabase.CreateFolder("Assets", "Animations");
        }

        EditorSceneManager.SaveScene(scene, "Assets/Scenes/MainScene.unity");

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene("Assets/Scenes/MainScene.unity", true)
        };

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Scene setup complete.");
    }

    private static void CreateWall(string name, Vector3 position, Vector3 scale)
    {
        GameObject wall = new GameObject(name);
        wall.transform.position = position;
        wall.transform.localScale = scale;
        SpriteRenderer renderer = wall.AddComponent<SpriteRenderer>();
        renderer.sprite = CreateSolidSprite(name + "Sprite", 32, 32, new Color(0.6f, 0.6f, 0.65f, 1f));
        renderer.color = new Color(0.6f, 0.6f, 0.65f, 1f);
        BoxCollider2D collider = wall.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(1f, 1f);
    }

    private static Sprite CreateSolidSprite(string name, int width, int height, Color color)
    {
        string path = "Assets/Animations/" + name + ".asset";
        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing != null)
        {
            return existing;
        }

        Texture2D texture = new Texture2D(width, height);
        Color[] pixels = new Color[width * height];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = color;
        }
        texture.SetPixels(pixels);
        texture.Apply();
        texture.name = name + "Texture";
        texture.filterMode = FilterMode.Point;

        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), width);
        sprite.name = name;

        AssetDatabase.CreateAsset(texture, "Assets/Animations/" + name + "Texture.asset");
        AssetDatabase.CreateAsset(sprite, path);
        return sprite;
    }

    private static Sprite CreateCircleSprite(string name, int size, Color color)
    {
        string path = "Assets/Animations/" + name + ".asset";
        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing != null)
        {
            return existing;
        }

        Texture2D texture = new Texture2D(size, size);
        Color[] pixels = new Color[size * size];
        float radius = size / 2f;
        Vector2 center = new Vector2(radius - 0.5f, radius - 0.5f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                pixels[y * size + x] = distance <= radius ? color : Color.clear;
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        texture.name = name + "Texture";
        texture.filterMode = FilterMode.Bilinear;

        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        sprite.name = name;

        AssetDatabase.CreateAsset(texture, "Assets/Animations/" + name + "Texture.asset");
        AssetDatabase.CreateAsset(sprite, path);
        return sprite;
    }

    private static void CreatePulseAnimation(GameObject player)
    {
        AnimationClip clip = new AnimationClip();
        clip.name = "Pulse";

        AnimationCurve curveUp = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(0.5f, 1.5f),
            new Keyframe(1f, 1f));
        AnimationCurve curveUpY = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(0.5f, 1.5f),
            new Keyframe(1f, 1f));

        clip.SetCurve("", typeof(Transform), "localScale.x", curveUp);
        clip.SetCurve("", typeof(Transform), "localScale.y", curveUpY);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        string clipPath = "Assets/Animations/Pulse.anim";
        AssetDatabase.CreateAsset(clip, clipPath);

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath("Assets/Animations/PlayerAnimator.controller");
        controller.AddMotion(clip, 0);

        Animator animator = player.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
    }
}
