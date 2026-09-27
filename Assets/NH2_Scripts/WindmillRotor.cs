using UnityEngine;

public class WindmillRotor : MonoBehaviour
{
    [SerializeField] private float rotationSpeed = 40f;

    private void Update()
    {
        transform.Rotate(
            0f,
            0f,
            rotationSpeed * Time.deltaTime
        );
    }
}