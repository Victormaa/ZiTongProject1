using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 横版 2D：左右移动、弱跳跃、梯子上下攀爬（跳不是核心能力）。
/// 需要：Rigidbody2D、Collider2D；地面用 Layer；梯子挂 Ladder2D + Trigger。
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class Platformer2DController : MonoBehaviour
{
    [Header("移动")]
    [SerializeField] float runSpeed = 6f;
    [SerializeField] float acceleration = 80f;

    [Header("跳跃（偏弱）")]
    [SerializeField] float jumpForce = 5.5f;
    [SerializeField] float fallGravityMultiplier = 1.15f;

    [Header("地面检测")]
    [SerializeField] LayerMask groundLayers;
    [SerializeField] Vector2 groundCheckSize = new Vector2(0.32f, 0.06f);
    [SerializeField] float groundCheckYOffset = -0.52f;

    [Header("梯子")]
    [SerializeField] float climbSpeed = 3.5f;
    [SerializeField] float climbHorizontalMultiplier = 0.65f;
    [Tooltip("在梯子范围内按上/下进入攀爬")]
    [SerializeField] float verticalDeadZone = 0.2f;

    Rigidbody2D _rb;
    readonly HashSet<Ladder2D> _laddersInRange = new HashSet<Ladder2D>();

    float _defaultGravityScale;
    bool _grounded;
    bool _climbing;
    Ladder2D _activeLadder;

    float _h;
    float _v;
    bool _jumpPressed;

    void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _rb.freezeRotation = true;
        _defaultGravityScale = _rb.gravityScale;
    }

    void Update()
    {
        _h = Input.GetAxisRaw("Horizontal");
        _v = Input.GetAxisRaw("Vertical");
        if (Input.GetButtonDown("Jump"))
            _jumpPressed = true;
    }

    void FixedUpdate()
    {
        _grounded = CheckGrounded();

        Ladder2D ladder = GetBestLadderInRange();
        bool canUseLadder = ladder != null && ladder.IsWithinHorizontalMount(transform.position);

        if (_climbing && _jumpPressed)
        {
            StopClimb();
            _rb.gravityScale = _defaultGravityScale;
            _rb.velocity = new Vector2(_rb.velocity.x, 0f);
            _rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);
            _jumpPressed = false;
            return;
        }

        if (!_climbing)
        {
            if (canUseLadder && Mathf.Abs(_v) > verticalDeadZone)
                StartClimb(ladder);
        }
        else
        {
            if (_activeLadder == null || !_laddersInRange.Contains(_activeLadder))
                StopClimb();
            else if (!_activeLadder.IsWithinHorizontalMount(transform.position))
                StopClimb();
        }

        if (_climbing && _activeLadder != null)
        {
            _rb.gravityScale = 0f;
            _rb.velocity = Vector2.zero;

            float vx = _h * runSpeed * climbHorizontalMultiplier;
            float vy = Mathf.Abs(_v) > verticalDeadZone ? Mathf.Sign(_v) * climbSpeed : 0f;
            Vector2 next = _rb.position + new Vector2(vx, vy) * Time.fixedDeltaTime;
            next.x = Mathf.MoveTowards(next.x, _activeLadder.Center.x, 12f * Time.fixedDeltaTime);
            _rb.MovePosition(next);
        }
        else
        {
            _rb.gravityScale = _defaultGravityScale;
            float targetVx = _h * runSpeed;
            float newVx = Mathf.MoveTowards(_rb.velocity.x, targetVx, acceleration * Time.fixedDeltaTime);
            _rb.velocity = new Vector2(newVx, _rb.velocity.y);

            if (_rb.velocity.y < -0.01f)
                _rb.gravityScale = _defaultGravityScale * fallGravityMultiplier;
            else
                _rb.gravityScale = _defaultGravityScale;

            if (_grounded && _jumpPressed)
            {
                _rb.velocity = new Vector2(_rb.velocity.x, 0f);
                _rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);
            }
        }

        _jumpPressed = false;
    }

    Ladder2D GetBestLadderInRange()
    {
        if (_laddersInRange.Count == 0)
            return null;

        Ladder2D best = null;
        float bestDist = float.MaxValue;
        Vector2 pos = transform.position;
        foreach (var l in _laddersInRange)
        {
            if (l == null)
                continue;
            float d = Mathf.Abs(pos.x - l.Center.x);
            if (d < bestDist)
            {
                bestDist = d;
                best = l;
            }
        }
        return best;
    }

    void StartClimb(Ladder2D ladder)
    {
        _climbing = true;
        _activeLadder = ladder;
        _rb.velocity = Vector2.zero;
    }

    void StopClimb()
    {
        _climbing = false;
        _activeLadder = null;
    }

    bool CheckGrounded()
    {
        Vector2 origin = (Vector2)transform.position + new Vector2(0f, groundCheckYOffset);
        return Physics2D.OverlapBox(origin, groundCheckSize, 0f, groundLayers);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        var ladder = other.GetComponent<Ladder2D>();
        if (ladder != null)
            _laddersInRange.Add(ladder);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        var ladder = other.GetComponent<Ladder2D>();
        if (ladder != null)
            _laddersInRange.Remove(ladder);
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Vector3 origin = transform.position + new Vector3(0f, groundCheckYOffset, 0f);
        Gizmos.DrawWireCube(origin, new Vector3(groundCheckSize.x, groundCheckSize.y, 0.01f));
    }
#endif
}
