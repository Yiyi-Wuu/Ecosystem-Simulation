using UnityEngine;

public enum Gender { Unassigned, Male, Female }

public class AnimalGender : MonoBehaviour
{
    [Header("Automatically assigned unless changed manually")]
    public Gender gender = Gender.Unassigned;

    private StatsDisplay statsDisplay;

    void Awake()
    {
        statsDisplay = GetComponentInChildren<StatsDisplay>();
    }

    void Start()
    {
        if (gender == Gender.Unassigned)
            gender = (Random.value > 0.5f) ? Gender.Male : Gender.Female;

        Prey.Gender g = gender == Gender.Male ? Prey.Gender.Male : Prey.Gender.Female;
        statsDisplay.SetGender(g);
    }
}
