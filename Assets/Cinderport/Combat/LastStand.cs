using UnityEngine;

namespace Cinderport
{
    // One committed attack per encounter. Keep the warning fixed in the arena
    // even if the caster lunges or the player rolls away.
    internal sealed class LastStand : MonoBehaviour
    {
        GameObject warnings;
        string advice;

        internal static bool Casting(Component owner) =>
            owner.TryGetComponent<LastStand>(out var stand) && stand.warnings;

        internal static string Cue(Component owner,string fallback)
        {
            if(!owner || !owner.TryGetComponent<LastStand>(out var stand) || !stand.warnings) return fallback;
            return "[ "+HarborSettings.MoveHint+" ]   "+stand.advice;
        }

        internal static void TryBegin(MonoBehaviour boss,int hp,int maximum,int pattern,Color color)
        {
            if(hp<=0 || hp*5>maximum || !boss.isActiveAndEnabled || boss.GetComponent<LastStand>() ||
                !InlandCombat.CanAct || !InlandCombat.TryGetPlayerPoint(out var at)) return;
            var attack=boss.gameObject.AddComponent<LastStand>();
            attack.warnings=new GameObject("Last stand");
            var root=attack.warnings.transform;
            var from=(Vector2)boss.transform.position;
            var ray=(at-from).normalized;
            if(ray.sqrMagnitude<.1f) ray=Vector2.up;
            InlandFade.Create(root,BossArt.Ring,from,Vector3.one*.55f,Vector3.one*3.8f,color,.95f,.63f,8);
            BossArt.Burst(root,from,color,Color.white,11,.9f,3,.05f,.13f,.52f,9);
            InlandCombat.Play("earth fall",.34f);
            switch(pattern%3)
            {
                case 0:
                    attack.advice="Step out of the ring.";
                    InlandStrike.Circle(root,null,at,1.83f,1.29f,3,color,falling:true);
                    break;
                case 1:
                    attack.advice="Move diagonally clear of both lines.";
                    float angle=Mathf.Atan2(ray.y,ray.x)*Mathf.Rad2Deg;
                    InlandStrike.Line(root,null,at-ray*4,angle,8,1.1f,1.3f,3,color);
                    InlandStrike.Line(root,null,at-Vector2.Perpendicular(ray)*4,angle+90,8,1.1f,1.66f,3,color);
                    break;
                default:
                    attack.advice="Move clear of all three circles.";
                    for(int i=-1;i<=1;i++)
                        InlandStrike.Circle(root,null,at+Vector2.Perpendicular(ray)*i*2.22f,1.08f,
                            1.22f+.24f*Mathf.Abs(i),3,color,falling:true);
                    break;
            }
            Destroy(attack.warnings,2.2f);
        }

        internal static void Cancel(Component owner)
        {
            if(owner.TryGetComponent<LastStand>(out var cast)) cast.Clear();
        }

        void OnDisable() => Clear();

        void Clear()
        {
            if(!warnings) return;
            warnings.SetActive(false);
            Destroy(warnings);
            warnings=null;
        }
    }
}
