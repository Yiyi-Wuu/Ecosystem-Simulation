using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class StatsDisplay : MonoBehaviour
{
    [SerializeField] Slider hungerBar;
    [SerializeField] Image genderImage;
    [SerializeField] TextMeshProUGUI stateText;

    [SerializeField] Sprite maleIcon;
    [SerializeField] Sprite femaleIcon;
    private Camera cam;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        cam = Camera.main;
    }

    // Update is called once per frame
    void Update()
    {
        transform.rotation = cam.transform.rotation;   
    }

    /// hunger is between 0 and 1
    public void SetHunger(float hunger) {
        hungerBar.value = hunger;
    }

    public void SetGender(Prey.Gender gender) {
        switch (gender) {
            case Prey.Gender.Male:
                genderImage.sprite = maleIcon;
                break;
            case Prey.Gender.Female:
                genderImage.sprite = femaleIcon;
                break;
        }
        genderImage.color = Color.white;
        genderImage.preserveAspect = true;
    }

    public void SetState(string state)
    {
        stateText.text = state;
    }
}
