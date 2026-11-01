using UnityEngine;
using UnityEngine.InputSystem;

public class Sword : MonoBehaviour
{
    [SerializeField] private GameObject slashAnimPrefab;
    [SerializeField] private Transform slashAnimSpawnPoint;

    private PlayerController playerController;
    private ActiveWeapon activeWeapon;

    private void Awake()
    {
        playerController = GetComponentInParent<PlayerController>();
        activeWeapon = GetComponentInParent<ActiveWeapon>();
    }

    private void Update()
    {
        MouseFollowWithOffset();
    }

    // Gọi khi người chơi vuốt PERFECT
    public void PlaySlash()
    {
        if (slashAnimPrefab == null || slashAnimSpawnPoint == null)
            return;

        GameObject slashAnim = Instantiate(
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
}