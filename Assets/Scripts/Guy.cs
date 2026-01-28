using UnityEngine;
using UnityEngine.InputSystem;

public class Guy : MonoBehaviour
{
    [SerializeField] private float _movementSpeed = 5f;

    public RopeVerlet Rope;
    public Transform GunTipTransform;
    public LayerMask _wallMask;
    private Rigidbody2D _rb;
    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
    }

    private void Update()
    {
        RotateTowardsMouse();

        if (Mouse.current.leftButton.wasPressedThisFrame && !Rope.gameObject.activeInHierarchy)
        {
            RaycastHit2D hit = Physics2D.Raycast(GunTipTransform.position, transform.right, 100f, _wallMask);
            if (hit.collider != null)
            {
                Rope.Init(GunTipTransform, hit.point);
            }
        }

        else if (Mouse.current.leftButton.wasPressedThisFrame && Rope.gameObject.activeInHierarchy)
        {
            Rope.RetractRope();
        }

        //movement
        _rb.linearVelocity = InputManager.Movement * _movementSpeed;
    }



    private void RotateTowardsMouse()
    {
        Vector2 mouseWorldPosition = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        Vector2 direction = (mouseWorldPosition - (Vector2)transform.position).normalized;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        Quaternion rot = Quaternion.Euler(new Vector3(0f, 0f, angle));
        transform.rotation = rot;
    }

}
