using UnityEngine;

// 캐릭터 상태를 Animator 파라미터로 넘긴다. 클립과 전환 조건은 AC_Player 컨트롤러에서 정한다.
// 이미 모두에게 공유되는 이동 상태를 읽으므로, 모든 화면에서 각자 재생해도 같은 동작이 나온다.
public class PlayerAnimator : MonoBehaviour
{
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int VerticalSpeedHash = Animator.StringToHash("VerticalSpeed");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int KickHash = Animator.StringToHash("Kick");

    [SerializeField] private Animator _animator;
    [Header("대기와 달리기가 섞이며 바뀌는 시간(초)")]
    [Min(0f)]
    [SerializeField] private float _speedDampTime = 0.08f;

    private PlayerMovement _movement;

    private void Awake()
    {
        _movement = GetComponent<PlayerMovement>();
    }

    private void Update()
    {
        UpdateMoveAnimation();
    }

    // 모델을 바꾸면 Animator도 바뀌므로 새 모델의 것을 받는다.
    public void SetAnimator(Animator animator)
    {
        _animator = animator;
    }

    public void PlayKick()
    {
        _animator.SetTrigger(KickHash);
    }

    private void UpdateMoveAnimation()
    {
        Vector3 velocity = _movement.SharedVelocity;
        float verticalSpeed = velocity.y;
        velocity.y = 0f;

        _animator.SetFloat(SpeedHash, velocity.magnitude, _speedDampTime, Time.deltaTime);
        _animator.SetFloat(VerticalSpeedHash, verticalSpeed);
        _animator.SetBool(IsGroundedHash, _movement.IsGrounded);
    }
}
