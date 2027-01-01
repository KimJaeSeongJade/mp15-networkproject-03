using UnityEngine;

// 제트팩처럼 자기에게 쓰는 아이템.
// 소유자가 자기 캐릭터만 움직이고, 바뀐 위치는 캐릭터의 NetworkTransform이 모두에게 보낸다.
[RequireComponent(typeof(Rigidbody))]
public class SelfItem : MonoBehaviour
{
    private Rigidbody _rigidbody;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();
    }

    // 캐릭터의 소유자가 쓰는 동안 FixedUpdate마다 부른다.
    public void Rise(float speed)
    {
        // 힘을 더하지 않고 속도를 정해, 떨어지는 중에 써도 바로 같은 속도로 올라가게 한다.
        Vector3 velocity = _rigidbody.linearVelocity;
        velocity.y = Mathf.Max(velocity.y, speed);
        _rigidbody.linearVelocity = velocity;
    }
}
