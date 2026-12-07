using UnityEngine;

public class DoorTemperature : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private float temperature = 20f;

    public float Temperature => temperature;

}
