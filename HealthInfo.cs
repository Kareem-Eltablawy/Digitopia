using UnityEngine;
using UnityEngine.UI;

public class HealthInfo : MonoBehaviour
{
    [SerializeField] private Text textHealth;
    [SerializeField] private Slider healthSlider;

    private AstroBot astroBot;

    private void Start()
    {
        astroBot = FindFirstObjectByType<AstroBot>();

        if (astroBot != null && healthSlider != null)
        {
            healthSlider.maxValue = astroBot.MaxHealth;
        }
    }

    private void Update()
    {
        if (astroBot != null)
        {
            // Directly update UI every frame (less efficient but reliable)
            healthSlider.value = astroBot.CurrentHealth;
            textHealth.text = astroBot.CurrentHealth.ToString();
        }
    }
}