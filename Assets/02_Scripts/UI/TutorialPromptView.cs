using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using VContainer;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class TutorialPromptView : MonoBehaviour
{
    private UnityUiSession _session;

    [Inject]
    private void Construct(UnityUiSession session) => _session = session;

    [SerializeField] private CanvasGroup _group;
    [SerializeField] private TMP_Text _instruction;
    [SerializeField] private RectTransform _buttonContainer;
    [SerializeField, Min(0f)] private float _imageSpacing = 8f;
    [SerializeField, Min(0f)] private float _rowSpacing = 8f;
    [SerializeField, Min(.01f)] private float _fadeDuration = .15f;

    private sealed class Row
    {
        public CanvasGroup Group;
        public TMP_Text Instruction;
        public RectTransform Buttons;
        public readonly List<Image> Images = new();
        public TutorialArea Area;
        public bool Gamepad;
        public Vector2 ButtonSize;
    }

    private readonly List<Row> _rows = new();
    private readonly List<TutorialArea> _areas = new();
    private RectTransform _panel;
    private bool _gamepad;
    private bool _visible;
    private float _alpha;
    private Tween _fade;

    public void Configure(CanvasGroup group, TMP_Text instruction, RectTransform buttonContainer)
    {
        _group = group;
        _instruction = instruction;
        _buttonContainer = buttonContainer;
    }

    private void Awake()
    {
        if (_group == null) return;
        _panel = _group.transform as RectTransform;
        PrepareGroup(_group);
        _rows.Add(new Row { Group = _group, Instruction = _instruction, Buttons = _buttonContainer });
    }

    private static void PrepareGroup(CanvasGroup group)
    {
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
    }

    private void OnEnable() => InputSystem.onActionChange += OnAction;

    private void OnAction(object source, InputActionChange change)
    {
        if (change != InputActionChange.ActionPerformed || source is not InputAction action) return;
        var device = action.activeControl?.device;
        if (device is Gamepad) _gamepad = true;
        else if (device is Keyboard || device is Mouse) _gamepad = false;
    }

    private void Update()
    {
        if (_rows.Count == 0) return;
        TutorialArea.GetActiveAreas(_areas);
        int count = _areas.Count;
        if (_panel == null || _panel == transform) count = Mathf.Min(count, 1);
        while (_rows.Count < count) AddRow();

        if (count > 0)
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                Row row = _rows[i];
                if (i > 0) row.Group.gameObject.SetActive(i < count);
                if (i >= count) continue;
                if (i > 0)
                {
                    var rect = (RectTransform)row.Group.transform;
                    rect.anchoredPosition = _panel.anchoredPosition +
                        Vector2.down * (i * (_panel.rect.height * Mathf.Abs(_panel.localScale.y) + _rowSpacing));
                }
                UpdateRow(row, _areas[i]);
            }
        }

        bool show = count > 0 && _session?.IsPaused != true && _session?.IsGameOver != true;
        if (show == _visible) return;
        _visible = show;
        _fade?.Kill();
        _fade = DOTween.To(() => _alpha, SetAlpha, show ? 1f : 0f, _fadeDuration).SetUpdate(true);
    }

    private void AddRow()
    {
        // Duplicate the scene's panel so every row inherits its background, fonts and icon layout.
        Row first = _rows[0];
        var copy = Instantiate(_group, _panel.parent, false);
        var row = new Row
        {
            Group = copy,
            Instruction = FindInCopy(first.Instruction, _panel, copy.transform),
            Buttons = FindInCopy(first.Buttons, _panel, copy.transform)
        };
        foreach (var image in first.Images)
            row.Images.Add(FindInCopy(image, _panel, copy.transform));
        PrepareGroup(copy);
        copy.alpha = _alpha;
        _rows.Add(row);
    }

    private static T FindInCopy<T>(T component, Transform original, Transform copy) where T : Component
    {
        if (component == null || !component.transform.IsChildOf(original)) return null;
        return FindInCopy(component.transform, original, copy).GetComponent<T>();
    }

    private static Transform FindInCopy(Transform item, Transform original, Transform copy)
    {
        if (item == original) return copy;
        return FindInCopy(item.parent, original, copy).GetChild(item.GetSiblingIndex());
    }

    private void UpdateRow(Row row, TutorialArea area)
    {
        if (row.Instruction != null && row.Area != area) row.Instruction.text = area.Instruction;
        if (row.Buttons == null) return;
        Vector2 size = row.Buttons.rect.size;
        if (row.Area == area && row.Gamepad == _gamepad && row.ButtonSize == size) return;
        row.Area = area;
        row.Gamepad = _gamepad;
        row.ButtonSize = size;
        RefreshImages(row, area.ButtonImages(_gamepad));
    }

    private void RefreshImages(Row row, IReadOnlyList<Sprite> sprites)
    {
        int count = 0;
        float totalWidth = 0f;
        float height = Mathf.Max(0f, row.ButtonSize.y);
        foreach (var sprite in sprites)
        {
            if (sprite == null) continue;
            if (count == row.Images.Count)
            {
                var go = new GameObject("Button Image " + (count + 1), typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(row.Buttons, false);
                var image = go.GetComponent<Image>();
                image.raycastTarget = false;
                image.preserveAspect = true;
                row.Images.Add(image);
            }
            var slot = row.Images[count++];
            slot.sprite = sprite;
            slot.gameObject.SetActive(true);
            float width = height * sprite.rect.width / Mathf.Max(1f, sprite.rect.height);
            slot.rectTransform.sizeDelta = new Vector2(width, height);
            totalWidth += width;
        }
        for (int i = count; i < row.Images.Count; i++) row.Images[i].gameObject.SetActive(false);
        if (count == 0) return;
        totalWidth += _imageSpacing * (count - 1);
        float scale = Mathf.Min(1f, Mathf.Max(0f, row.ButtonSize.x) / Mathf.Max(1f, totalWidth));
        float x = -totalWidth * scale * .5f;
        for (int i = 0; i < count; i++)
        {
            var rect = row.Images[i].rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta *= scale;
            rect.anchoredPosition = new Vector2(x + rect.sizeDelta.x * .5f, 0f);
            x += rect.sizeDelta.x + _imageSpacing * scale;
        }
    }

    private void SetAlpha(float value)
    {
        _alpha = value;
        foreach (Row row in _rows) row.Group.alpha = value;
    }

    private void OnDisable()
    {
        InputSystem.onActionChange -= OnAction;
        _fade?.Kill();
        _visible = false;
        SetAlpha(0f);
    }

    private void OnDestroy()
    {
        for (int i = 1; i < _rows.Count; i++)
            if (_rows[i].Group != null) Destroy(_rows[i].Group.gameObject);
    }
}
