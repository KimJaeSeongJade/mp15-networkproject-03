using UnityEngine;

// 기본 공격(발차기)의 수치. 모든 캐릭터가 같은 에셋을 써서 판정을 똑같이 맞춘다.
[CreateAssetMenu(fileName = "BasicAttackData", menuName = "High-King/Basic Attack Data")]
public class BasicAttackData : ScriptableObject
{
    [Header("판정 범위")]
    [Tooltip("몸 중심에서 앞으로 닿는 거리(m)")]
    [Min(0f)]
    [SerializeField] private float _range = 1.2f;
    [Tooltip("부채꼴의 전체 각도(도). 60이면 정면에서 좌우로 30도씩이다")]
    [Range(0f, 180f)]
    [SerializeField] private float _angle = 60f;

    [Header("효과")]
    [Tooltip("상대가 밀려나기 시작하는 속도(m/s). 방망이보다 약하게 둔다")]
    [Min(0f)]
    [SerializeField] private float _strength = 3.5f;

    [Header("시간")]
    [Tooltip("버튼을 누르고 실제로 때리기까지의 시간(초). 애니메이션에서 발이 뻗는 순간에 맞춘다")]
    [Min(0f)]
    [SerializeField] private float _hitDelaySeconds = 0.15f;
    [Tooltip("다시 쓰기까지의 시간(초). 타격 시점보다 길게 둔다")]
    [Min(0f)]
    [SerializeField] private float _cooldownSeconds = 1f;
    [Tooltip("차는 동안 땅에서 이동과 점프를 막는 시간(초). 애니메이션에서 발이 바닥에 돌아오는 순간에 맞춘다")]
    [Min(0f)]
    [SerializeField] private float _moveStopSeconds = 0.6f;

    public float Range => _range;
    public float Angle => _angle;
    public float Strength => _strength;
    public float HitDelaySeconds => _hitDelaySeconds;
    public float CooldownSeconds => _cooldownSeconds;
    public float MoveStopSeconds => _moveStopSeconds;
}
