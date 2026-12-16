using UnityEngine;

public class MouseFollow : MonoBehaviour
{
    private void Update()
    {
        var weapon = ActiveWeapon.Instance;
        if (weapon && weapon.transform == transform) weapon.PointWeapon(weapon.Direction);
        else transform.right = AimInput.GetAimDirection(transform.position);
    }
}
