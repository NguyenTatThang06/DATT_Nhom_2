using UnityEngine;
using UnityEngine.InputSystem;

public class Sword : MonoBehaviour
{
    [SerializeField] private GameObject slashAnimPrefab;
    [SerializeField] private Transform slashAnimSpawnPoint;

    private PlayerController playerController;
    private ActiveWeapon activeWeapon;
    private Animator myAnimator;
    private GameObject slashAnim;

    private void Awake()
    {
        playerController = GetComponentInParent<PlayerController>();
        activeWeapon = GetComponentInParent<ActiveWeapon>();
        myAnimator = GetComponent<Animator>();
    }

    private void Update()
    {
        MouseFollowWithOffset();
    }

    // Gọi khi người chơi vuốt PERFECT
    public void PlaySlash()
    {
        if (myAnimator != null)
        {
            myAnimator.SetTrigger("Attack");
        }

        if (slashAnimPrefab == null || slashAnimSpawnPoint == null)
            return;

        slashAnim = Instantiate(
            slashAnimPrefab,
            slashAnimSpawnPoint.position,
            Quaternion.identity
        );

        slashAnim.transform.parent = transform.parent;
    }

    private void MouseFollowWithOffset()
    {
        if (playerController == null || activeWeapon == null)
            return;

        Vector3 mousePos = Mouse.current.position.ReadValue();

        Vector3 playerScreenPoint =
            Camera.main.WorldToScreenPoint(
                playerController.transform.position
            );

        float angle =
            Mathf.Atan2(
                mousePos.y - playerScreenPoint.y,
                mousePos.x - playerScreenPoint.x
            ) * Mathf.Rad2Deg;

        if (mousePos.x < playerScreenPoint.x)
        {
            activeWeapon.transform.rotation =
                Quaternion.Euler(0, -180, angle);
        }
        else
        {
            activeWeapon.transform.rotation =
                Quaternion.Euler(0, 0, angle);
        }
    }
    public void SwingDownFlipAnim()
    {
        if (slashAnim == null) return;

        slashAnim.transform.rotation = Quaternion.Euler(0, 0, 0);

        if (playerController.FacingLeft)
        {
            slashAnim.GetComponent<SpriteRenderer>().flipX = true;
        }
    }

    public void SwingUpFlipAnim()
    {
        if (slashAnim == null) return;

        slashAnim.transform.rotation = Quaternion.Euler(-180, 0, 0);

        if (playerController.FacingLeft)
        {
            slashAnim.GetComponent<SpriteRenderer>().flipX = true;
        }
    }
}