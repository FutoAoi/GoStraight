using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class CrystalPickupView : MonoBehaviour
{
    private CanvasGroup _group;
    private TextMeshProUGUI _label;
    private Sequence _animation;

    public static CrystalPickupView Create(Transform parent)
    {
        var root = new GameObject("Crystal Pickup HUD", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(CrystalPickupView));
        root.transform.SetParent(parent, false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 15;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = .5f;

        var view = root.GetComponent<CrystalPickupView>();
        var panel = new GameObject("Pickup Counter", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        var rect = (RectTransform)panel.transform;
        rect.SetParent(root.transform, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
        rect.anchoredPosition = new Vector2(-44f, -44f);
        rect.sizeDelta = new Vector2(315f, 66f);
        var backdrop = panel.GetComponent<Image>();
        backdrop.color = new Color(.045f, .055f, .07f, .9f);
        backdrop.raycastTarget = false;
        view._group = panel.GetComponent<CanvasGroup>();
        view._group.alpha = 0f;
        view._group.blocksRaycasts = false;
        view._group.interactable = false;

        var label = new GameObject("Count", typeof(RectTransform), typeof(TextMeshProUGUI));
        var labelRect = (RectTransform)label.transform;
        labelRect.SetParent(rect, false);
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(14f, 0f);
        labelRect.offsetMax = new Vector2(-14f, 0f);
        view._label = label.GetComponent<TextMeshProUGUI>();
        var font = Resources.Load<TMP_FontAsset>("UIFonts/Audiowide SDF");
        if (font != null) view._label.font = font;
        view._label.fontSize = 28f;
        view._label.enableAutoSizing = true;
        view._label.fontSizeMin = 16f;
        view._label.fontSizeMax = 28f;
        view._label.alignment = TextAlignmentOptions.Center;
        view._label.color = CollectibleCrystal.Gold;
        view._label.raycastTarget = false;
        return view;
    }

    public void Show(int collected, int total)
    {
        _animation?.Kill();
        _label.text = $"CRYSTAL  {collected} / {total}";
        _group.alpha = 1f;
        _group.transform.localScale = Vector3.one * 1.06f;
        _animation = DOTween.Sequence().SetUpdate(true);
        _animation.Append(_group.transform.DOScale(1f, .20f).SetEase(Ease.OutCubic));
        _animation.AppendInterval(1.65f);
        _animation.Append(_group.DOFade(0f, .3f));
    }

    private void OnDestroy() => _animation?.Kill();
}
