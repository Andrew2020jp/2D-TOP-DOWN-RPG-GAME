using Cinderport;
using UnityEngine;
using UnityEngine.InputSystem;

// Central aim helper so weapons and the player work with both mouse and gamepad.
// Priority: explicit target > recently-used right stick > currently-held left stick > mouse.
public static class AimInput
{
    private const float STICK_DEADZONE_SQ = 0.04f;
    private const float STICK_AIM_HOLD_SECONDS = 3f; // keep aiming where the stick last pointed

    private static Vector2 lastStickAim = Vector2.right;
    private static float lastStickTime = float.NegativeInfinity;

    // Acquire only when committing a strike. A held aim stick wins in free aim. The
    // mouse can pick a particular enemy in a group or aim a shot into open space.
    internal static Vector2 AttackDirection(Vector2 from, float reach, bool melee, bool pad)
    {
        HarborParty.ResumeCombat();
        if (HeroTargetLock.TryDirection(from, out var locked))
        {
            HarborParty.Assist(HeroTargetLock.Target, true);
            return locked;
        }
        Vector2 stick = pad && Gamepad.current != null ? Gamepad.current.rightStick.ReadValue() : Vector2.zero;
        bool manual = stick.sqrMagnitude > STICK_DEADZONE_SQ;
        Vector2 cursor = manual ? stick.normalized : Vector2.zero;
        if (!pad && Mouse.current != null && Camera.main)
            cursor = ((Vector2)Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue()) - from).normalized;

        bool offshore = !melee && HarborWorld.Current && HarborWorld.Current.RoomBoss && HarborWorld.Current.RoomBoss.IsBellmaw;
        float radius = offshore ? reach + 1.34f : Mathf.Min(8f, reach + (melee ? .55f : 0f));
        if (HarborCompanionCombat.FindTarget(from, from, radius, radius, true, out var target, out var point, cursor, melee))
        {
            Vector2 toFoe = (point - from).normalized;
            if (toFoe != Vector2.zero && ((!manual && melee) || cursor == Vector2.zero || Vector2.Dot(cursor,toFoe) > .985f))
            {
                HarborParty.Assist(target, true);
                if (!manual) return toFoe;
            }
        }
        return cursor != Vector2.zero ? cursor : GetAimDirection(from);
    }

    // world-space direction from the given origin toward where the player is aiming
    public static Vector2 GetAimDirection(Vector3 origin)
    {
        if (HeroTargetLock.TryDirection(origin, out var locked)) return locked;
        Gamepad gamepad = Gamepad.current;
        if (gamepad != null)
        {
            Vector2 rightStick = gamepad.rightStick.ReadValue();
            if (rightStick.sqrMagnitude > STICK_DEADZONE_SQ)
            {
                lastStickAim = rightStick.normalized;
                lastStickTime = Time.unscaledTime;
            }
            if (Time.unscaledTime - lastStickTime <= STICK_AIM_HOLD_SECONDS)
            {
                return lastStickAim;
            }

            // no recent right-stick input: aim along the movement stick if it is held
            Vector2 leftStick = gamepad.leftStick.ReadValue();
            if (leftStick.sqrMagnitude > STICK_DEADZONE_SQ)
            {
                return leftStick.normalized;
            }
        }

        var view = Camera.main;
        if (!view || Mouse.current == null) return Vector2.right;
        Vector3 mouseWorld = view.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        Vector2 direction = mouseWorld - origin;
        return direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
    }
}
