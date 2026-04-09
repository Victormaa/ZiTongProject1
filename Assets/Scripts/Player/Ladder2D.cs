using UnityEngine;

/// <summary>
/// 挂在梯子物体上：需要 BoxCollider2D（Is Trigger）竖条区域，玩家进入后可攀爬。
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Ladder2D : MonoBehaviour
{
    [Tooltip("玩家水平方向允许偏离梯子中心的最大距离（世界单位），超过则视为不在梯子上")]
    [SerializeField] float mountHorizontalTolerance = 0.45f;

    public float MountHorizontalTolerance => mountHorizontalTolerance;

    public Vector2 Center => _col != null ? (Vector2)_col.bounds.center : (Vector2)transform.position;

    Collider2D _col;

    void Awake()
    {
        _col = GetComponent<Collider2D>();
        _col.isTrigger = true;
    }

    public bool IsWithinHorizontalMount(Vector2 worldPos)
    {
        return Mathf.Abs(worldPos.x - Center.x) <= mountHorizontalTolerance;
    }
}
