using UnityEngine;

public enum Gender { Unassigned, Male, Female }

public class AnimalGender : MonoBehaviour
{
    [Header("Automatically assigned unless changed manually")]
    public Gender gender = Gender.Unassigned;

    void Start()
    {
        if (gender == Gender.Unassigned)
            gender = (Random.value > 0.5f) ? Gender.Male : Gender.Female;

        SpawnGenderIndicator();
    }

    void SpawnGenderIndicator()
    {
        GameObject indicator = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        indicator.transform.SetParent(transform);
        indicator.transform.localPosition = new Vector3(0, 2f, 0);
        indicator.transform.localScale = new Vector3(0.2f, 0.2f, 0.2f);

        Color genderColor = (gender == Gender.Male) ? Color.red : Color.blue;
        indicator.GetComponent<Renderer>().material.color = genderColor;

        Destroy(indicator.GetComponent<Collider>());
    }
}
