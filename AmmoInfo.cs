using UnityEngine;
using UnityEngine.UI;

public class AmmoInfo : MonoBehaviour
{
    [SerializeField]
    private Text weaponText;             // Active weapon
    [SerializeField]
    private Text ammoText;               // Ammo quantity of the active weapon

    public void AmmoUIUpdate(string weapon, int ammo, int currentAmmo)
    {
        // Update the ammo quantity of the weapon
        weaponText.text = weapon;

        // Show infinity symbol for reserve ammo (second number)
        if (currentAmmo == -1)
        {
            ammoText.text = ammo.ToString() + " / ∞";
        }
        else
        {
            ammoText.text = ammo.ToString() + " / " + currentAmmo.ToString();
        }
    }
}