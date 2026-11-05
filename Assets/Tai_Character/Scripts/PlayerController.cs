using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 1f;
    [SerializeField] private MobileJoystick joystick;

    private Vector2 movement;

    private Rigidbody2D rb;
    private Animator myAnimator;
    private SpriteRenderer mySpriteRender;

    public bool FacingLeft { get; private set; }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        myAnimator = GetComponent<Animator>();
        mySpriteRender = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        PlayerInput();
    }

    private void FixedUpdate()
    {
        AdjustPlayerFacingDirection();
        Move();
    }

    private void PlayerInput()
    {
        movement = joystick.Direction;

        myAnimator.SetFloat("moveX", movement.x);
        myAnimator.SetFloat("moveY", movement.y);
    }

    private void Move()
    {
        rb.MovePosition(
            rb.position +
            movement * (moveSpeed * Time.fixedDeltaTime)
        );
    }

    private void AdjustPlayerFacingDirection()
    {
        if (movement.x < -0.01f)
        {
            mySpriteRender.flipX = true;
            FacingLeft = true;
        }
        else if (movement.x > 0.01f)
        {
            mySpriteRender.flipX = false;
            FacingLeft = false;
        }
    }
}