using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class OpeningAnnouncement
{
    public enum CrystalState { Warning, Restored, Gold }

    private const string CrystalStateKey = "Progress.ControlCrystal";
    private const string Header = "施設内放送";
    private const string Skip = "Enter / A でスキップ";
    private static readonly string[] Lines =
    {
        "システムがオーバーヒートしました。",
        "最深部にある制御装置を目指してください。",
        "クリスタルの再起動が必要です。"
    };
    private static readonly float[] RevealTimes = { 0.35f, 2.2f, 4.3f };
    private static readonly Color Warning = new(1f, .42f, .38f);
    private static readonly string[] ClearLines =
    {
        "システムを再起動しています……",
        "再起動完了。通常運転に切り替えます。",
        "あなたのおかげで、施設は復旧しました。"
    };
    private static readonly float[] ClearRevealTimes = { 0.25f, 1.6f, 2.7f };
    private static readonly Color Mint = new(.46f, 1f, .79f);

    public CrystalState TitleCrystalState { get; private set; }

    public OpeningAnnouncement()
    {
        int savedState = PlayerPrefs.GetInt(CrystalStateKey);
        if (savedState == (int)CrystalState.Restored || savedState == (int)CrystalState.Gold)
            TitleCrystalState = (CrystalState)savedState;
    }

    public void ResetCrystal()
    {
        TitleCrystalState = CrystalState.Warning;
        PlayerPrefs.DeleteKey(CrystalStateKey);
        PlayerPrefs.Save();
    }

    public IEnumerator Play(RectTransform parent) =>
        Play(parent, Header, Lines, RevealTimes, 6.65f, restoring: false);

    public IEnumerator PlayClear(RectTransform parent, int collected, int total)
    {
        string result = $"収集クリスタル   {collected} / {total}";
        bool complete = total > 0 && collected == total;
        if (complete) result += "   コンプリート";
        CrystalState unlocked = complete ? CrystalState.Gold : CrystalState.Restored;
        if (TitleCrystalState != CrystalState.Gold && TitleCrystalState != unlocked)
        {
            TitleCrystalState = unlocked;
            PlayerPrefs.SetInt(CrystalStateKey, (int)TitleCrystalState);
            PlayerPrefs.Save();
        }
        return Play(parent, "施設内放送  /  システム復旧", ClearLines, ClearRevealTimes,
            complete ? 6.2f : 5.3f, restoring: true, result: result, complete: complete);
    }

    private IEnumerator Play(RectTransform parent, string header, string[] lines,
        float[] revealTimes, float duration, bool restoring, string result = null, bool complete = false)
    {
        const string deviceName = "制御装置";
        var root = Rect("Facility Announcement", parent, Vector2.zero, Vector2.one, typeof(CanvasGroup));
        var group = root.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;
        ControlCrystalPreview preview = null;
        try
        {
            var font = Resources.Load<TMP_FontAsset>("UIFonts/ZenKakuGothicNew SDF");
            if (font != null && font.atlasPopulationMode == AtlasPopulationMode.Dynamic)
                font.TryAddCharacters(header + Skip + deviceName + string.Concat(lines) + result);

            var bar = Rect("Accent Line", root, new Vector2(.10f, .73f), new Vector2(.90f, .735f), typeof(Image))
                .GetComponent<Image>();
            bar.color = Warning;
            bar.raycastTarget = false;
            var heading = Label(root, font, header, .77f, 25f, Warning, .10f, .90f);

            var assets = ControlCrystalAssets.Load();
            bool showCrystal = assets != null && assets.Mesh != null && assets.PreviewShader != null
                && assets.PreviewShader.isSupported && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null;
            TextMeshProUGUI crystalLabel = null;
            if (showCrystal)
            {
                var panel = Rect("Crystal Panel", root, new Vector2(.64f, .27f), new Vector2(.90f, .71f));
                var crystal = Rect("Crystal", panel, Vector2.zero, Vector2.one, typeof(RawImage));
                var image = crystal.GetComponent<RawImage>();
                image.raycastTarget = false;
                var fit = crystal.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fit.aspectRatio = 1f;
                preview = new ControlCrystalPreview(assets, image);
                crystalLabel = Label(root, font, deviceName, .25f, 24f, Warning, .64f, .90f);
                crystalLabel.alignment = TextAlignmentOptions.Center;
            }

            var captions = new TextMeshProUGUI[lines.Length];
            for (int i = 0; i < captions.Length; i++)
            {
                captions[i] = Label(root, font, lines[i], .61f - i * .12f, 42f,
                    restoring && i == captions.Length - 1 ? Mint : Color.white,
                    .10f, showCrystal ? .64f : .90f);
                captions[i].alpha = 0f;
            }
            var hint = Label(root, font, Skip, .14f, 20f, new Color(.64f, .72f, .76f));
            hint.alignment = TextAlignmentOptions.BottomRight;
            var resultLabel = result != null
                ? Label(root, font, result, .22f, 35f, CollectibleCrystal.Gold, .10f, showCrystal ? .64f : .90f)
                : null;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (elapsed > .65f && SkipPressed()) break;
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(elapsed / .25f);
                float recovery = restoring ? Mathf.SmoothStep(0f, 1f, (elapsed - 1.1f) / .65f) : 0f;
                float gold = complete ? Mathf.SmoothStep(0f, 1f, (elapsed - 2.7f) / .8f) : 0f;
                Color accent = Color.Lerp(Color.Lerp(Warning, Mint, recovery), ControlCrystalAssets.GoldTint, gold);
                bar.color = heading.color = accent;
                if (crystalLabel != null) crystalLabel.color = accent;
                if (complete) resultLabel.alpha = gold;
                preview?.Render(elapsed, recovery, gold);
                for (int i = 0; i < captions.Length; i++)
                    captions[i].alpha = Mathf.Clamp01((elapsed - revealTimes[i]) / .3f);
                yield return null;
            }
            while (group.alpha > 0f)
            {
                group.alpha = Mathf.MoveTowards(group.alpha, 0f, Time.unscaledDeltaTime / .3f);
                yield return null;
            }
        }
        finally
        {
            if (root != null)
            {
                root.gameObject.SetActive(false);
                Object.Destroy(root.gameObject);
            }
            preview?.Dispose();
        }
    }

    private static bool SkipPressed() =>
        (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame) ||
        (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);

    private static TextMeshProUGUI Label(RectTransform parent, TMP_FontAsset font, string text,
        float y, float size, Color color, float left = .15f, float right = .85f)
    {
        var rect = Rect("Caption", parent, new Vector2(left, y - .047f), new Vector2(right, y + .047f),
            typeof(TextMeshProUGUI));
        var label = rect.GetComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.text = text;
        label.color = color;
        label.fontSize = size;
        label.enableAutoSizing = true;
        label.fontSizeMin = size * .55f;
        label.fontSizeMax = size;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;
        return label;
    }

    private static RectTransform Rect(string label, Transform parent, Vector2 min, Vector2 max,
        System.Type component = null)
    {
        var go = new GameObject(label, typeof(RectTransform));
        if (component != null) go.AddComponent(component);
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }
}
