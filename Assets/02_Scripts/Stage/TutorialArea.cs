using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(BoxCollider))]
public sealed class TutorialArea : MonoBehaviour
{
    [SerializeField] private string _instruction = "ジャンプ";
    [Tooltip("キーボード・マウス操作の画像。配列の順番で左から表示します。")]
    [SerializeField] private Sprite[] _keyboardImages = System.Array.Empty<Sprite>();
    [Tooltip("ゲームパッド操作の画像。2個以上も設定できます。")]
    [SerializeField] private Sprite[] _gamepadImages = System.Array.Empty<Sprite>();
    [Tooltip("エリアが重なったとき、大きい値を上に表示。同じ値なら後から入ったエリアが上。")]
    [SerializeField] private int _priority;
    private readonly HashSet<Collider> _contacts = new();
    private static readonly List<TutorialArea> Active = new();
    private static long _sequence;
    private long _entered;
    public string Instruction => _instruction;
    public IReadOnlyList<Sprite> ButtonImages(bool gamepad) =>
        (gamepad ? _gamepadImages : _keyboardImages) ?? System.Array.Empty<Sprite>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRegistry() { Active.Clear(); _sequence = 0; }
    private void Reset()
    {
        _keyboardImages = new[] { Resources.Load<Sprite>("TutorialIcons/Space") };
        _gamepadImages = new[] { Resources.Load<Sprite>("TutorialIcons/B") };
        var box = GetComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(4, 3, 4);
        box.center = new Vector3(0, 1.5f, 0);
    }
    private void OnTriggerEnter(Collider other) => Register(other);
    private void OnTriggerStay(Collider other) => Register(other);
    private void Register(Collider other)
    {
        if (other.GetComponentInParent<PlayerMovement>() == null) return;
        if (!_contacts.Add(other) || _contacts.Count != 1) return;
        _entered = ++_sequence;
        if (!Active.Contains(this)) Active.Add(this);
    }
    private void OnTriggerExit(Collider other)
    {
        _contacts.Remove(other);
        if (_contacts.Count == 0) Active.Remove(this);
    }
    private void Update()
    {
        _contacts.RemoveWhere(c => c == null || !c.enabled || !c.gameObject.activeInHierarchy);
        if (!GetComponent<BoxCollider>().enabled) _contacts.Clear();
        if (_contacts.Count == 0) Active.Remove(this);
    }
    private void OnDisable() { _contacts.Clear(); Active.Remove(this); }

    public static void GetActiveAreas(List<TutorialArea> results)
    {
        results.Clear();
        foreach (var area in Active)
            if (area != null && area.isActiveAndEnabled) results.Add(area);
        results.Sort((left, right) =>
        {
            int priority = right._priority.CompareTo(left._priority);
            return priority != 0 ? priority : right._entered.CompareTo(left._entered);
        });
    }
    private void OnDrawGizmos()
    {
        var box = GetComponent<BoxCollider>();
        if (box == null) return;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(.2f, .8f, 1f, .12f);
        Gizmos.DrawCube(box.center, box.size);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(box.center, box.size);
    }
}
